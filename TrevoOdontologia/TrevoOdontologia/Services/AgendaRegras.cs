using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using TrevoOdontologia.Data;

namespace TrevoOdontologia.Services
{
    /// <summary>Regras de horário da agenda, usadas ao agendar e ao arrastar consultas.</summary>
    public static class AgendaRegras
    {
        /// <summary>A agenda vai das 6h à meia-noite.</summary>
        public const int PrimeiraHora = 6;
        public const int UltimaHora = 24;

        /// <summary>Horários de 15 em 15 minutos, das 6:00 às 23:45.</summary>
        public static string[] HorariosDoDia()
            => Enumerable.Range(PrimeiraHora * 4, (UltimaHora - PrimeiraHora) * 4).Select(i => Hora(i * 15)).ToArray();

        public static readonly string[] DiasSemana = { "Domingo", "Segunda", "Terça", "Quarta", "Quinta", "Sexta", "Sábado" };

        public static int Minutos(string? hora)
            => TimeSpan.TryParse(hora, out TimeSpan t) ? (int)t.TotalMinutes : 0;

        public static string Hora(int minutos) => $"{minutos / 60:00}:{minutos % 60:00}";

        /// <summary>Conflito com outra consulta do mesmo profissional, cadeira ou paciente.</summary>
        public static string? Conflito(int consultaId, DateTime data, int inicio, int duracao, int profissionalId, string? cadeira, int pacienteId)
            => ConflitoDetalhado(consultaId, data, inicio, duracao, profissionalId, cadeira, pacienteId).mensagem;

        /// <summary>
        /// Igual a <see cref="Conflito"/>, mas diz se dá para encaixar mesmo assim:
        /// dentista ou cadeira ocupados podem ser encaixados; o mesmo paciente em
        /// dois lugares ao mesmo tempo, não.
        /// </summary>
        public static (string? mensagem, bool encaixavel) ConflitoDetalhado(int consultaId, DateTime data, int inicio, int duracao,
            int profissionalId, string? cadeira, int pacienteId)
        {
            if (inicio + duracao > UltimaHora * 60)
                return ("A consulta precisa terminar até a meia-noite.", false);

            object[] p =
            {
                "$data", Db.Data(data), "$id", consultaId, "$inicio", inicio, "$fim", inicio + duracao,
                "$prof", profissionalId, "$cad", cadeira ?? "", "$pac", pacienteId
            };

            // Primeira consulta que se sobrepõe ao horário, filtrada por profissional,
            // cadeira ou paciente; devolve "hora com paciente" para a mensagem.
            string? Ocupado(string filtro)
            {
                var t = Db.Tabela(@"
                    SELECT A.Hora, P.NomeCompleto
                    FROM Agendamentos A JOIN Pacientes P ON P.Id = A.PacienteId
                    WHERE " + filtro + @"
                      AND A.DataConsulta = $data AND A.Id <> $id AND A.Status NOT IN ('Cancelada', 'Faltou')
                      AND (CAST(substr(A.Hora,1,2) AS INTEGER) * 60 + CAST(substr(A.Hora,4,2) AS INTEGER)) < $fim
                      AND (CAST(substr(A.Hora,1,2) AS INTEGER) * 60 + CAST(substr(A.Hora,4,2) AS INTEGER) + A.DuracaoMinutos) > $inicio
                    ORDER BY A.Hora LIMIT 1;", p);
                return t.Rows.Count == 0 ? null : $"{t.Rows[0]["Hora"]} com {t.Rows[0]["NomeCompleto"]}";
            }

            if (pacienteId > 0 && Ocupado("A.PacienteId = $pac") is { } mesmoPaciente)
                return ($"Esse paciente já tem outra consulta nesse horário ({mesmoPaciente}).", false);
            if (profissionalId > 0 && Ocupado("A.ProfissionalId = $prof") is { } profOcupado)
                return ($"Esse profissional já tem uma consulta nesse horário ({profOcupado}).", true);
            if (!string.IsNullOrEmpty(cadeira) && Ocupado("A.Cadeira = $cad") is { } cadOcupada)
                return ($"{cadeira} já está ocupada nesse horário ({cadOcupada}).", true);
            return (null, false);
        }

        /// <summary>Se o recurso estiver ligado, informa o bloqueio que cai nesse horário.</summary>
        public static string? Bloqueado(DateTime data, int inicio, int fim, int profissionalId)
        {
            if (!Clinica.UsarBloqueios) return null;
            var t = Db.Tabela(@"
                SELECT B.Motivo, B.HoraInicio, B.HoraFim, COALESCE(P.Nome, 'toda a clínica') AS Quem
                FROM Bloqueios B LEFT JOIN Profissionais P ON P.Id = B.ProfissionalId
                WHERE $d BETWEEN B.DataInicio AND B.DataFim
                  AND (B.ProfissionalId IS NULL OR B.ProfissionalId = $p);", "$d", Db.Data(data), "$p", profissionalId);
            foreach (DataRow r in t.Rows)
            {
                int bi = Minutos(r["HoraInicio"] as string), bf = Minutos(r["HoraFim"] as string);
                if (inicio < bf && fim > bi)
                    return $"Horário bloqueado: {r["Motivo"]} ({r["HoraInicio"]} às {r["HoraFim"]}, {r["Quem"]}).";
            }
            return null;
        }

        /// <summary>Horários de atendimento do profissional (dia da semana → início e fim).</summary>
        public static Dictionary<int, (string inicio, string fim)> Horarios(int profissionalId)
            => Db.Tabela("SELECT DiaSemana, Inicio, Fim FROM HorariosProfissional WHERE ProfissionalId = $p;", "$p", profissionalId)
                .AsEnumerable()
                .ToDictionary(r => Convert.ToInt32(r["DiaSemana"]), r => ((string)r["Inicio"], (string)r["Fim"]));

        /// <summary>
        /// Descreve o problema quando a consulta cai fora do horário configurado
        /// do profissional. Sem horários configurados, não restringe nada.
        /// </summary>
        public static string? ForaDoHorario(int profissionalId, DateTime data, int inicio, int fim)
        {
            if (profissionalId <= 0) return null;
            var horarios = Horarios(profissionalId);
            if (horarios.Count == 0) return null;

            int dia = (int)data.DayOfWeek;
            if (!horarios.TryGetValue(dia, out var h))
                return $"O profissional não atende às {DiasSemana[dia].ToLowerInvariant()}s.";
            if (inicio < Minutos(h.inicio) || fim > Minutos(h.fim))
                return $"Fora do horário de atendimento do profissional ({DiasSemana[dia]}: {h.inicio} às {h.fim}).";
            return null;
        }

        public static void SalvarHorarios(int profissionalId, IEnumerable<(int dia, string inicio, string fim)> horarios)
        {
            Db.Executar("DELETE FROM HorariosProfissional WHERE ProfissionalId = $p;", "$p", profissionalId);
            foreach (var (dia, inicio, fim) in horarios)
                Db.Executar("INSERT INTO HorariosProfissional (ProfissionalId, DiaSemana, Inicio, Fim) VALUES ($p, $d, $i, $f);",
                    "$p", profissionalId, "$d", dia, "$i", inicio, "$f", fim);
        }
    }
}
