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
        public static readonly string[] DiasSemana = { "Domingo", "Segunda", "Terça", "Quarta", "Quinta", "Sexta", "Sábado" };

        public static int Minutos(string? hora)
            => TimeSpan.TryParse(hora, out TimeSpan t) ? (int)t.TotalMinutes : 0;

        public static string Hora(int minutos) => $"{minutos / 60:00}:{minutos % 60:00}";

        /// <summary>Conflito com outra consulta do mesmo profissional, cadeira ou paciente.</summary>
        public static string? Conflito(int consultaId, DateTime data, int inicio, int duracao, int profissionalId, string? cadeira, int pacienteId)
        {
            const string sobreposicao = @"
                AND DataConsulta = $data AND Id <> $id AND Status NOT IN ('Cancelada', 'Faltou')
                AND (CAST(substr(Hora,1,2) AS INTEGER) * 60 + CAST(substr(Hora,4,2) AS INTEGER)) < $fim
                AND (CAST(substr(Hora,1,2) AS INTEGER) * 60 + CAST(substr(Hora,4,2) AS INTEGER) + DuracaoMinutos) > $inicio;";
            object[] p =
            {
                "$data", Db.Data(data), "$id", consultaId, "$inicio", inicio, "$fim", inicio + duracao,
                "$prof", profissionalId, "$cad", cadeira ?? "", "$pac", pacienteId
            };

            if (profissionalId > 0 && Db.Numero("SELECT COUNT(*) FROM Agendamentos WHERE ProfissionalId = $prof" + sobreposicao, p) > 0)
                return "Esse profissional já tem uma consulta nesse horário.";
            if (!string.IsNullOrEmpty(cadeira) && Db.Numero("SELECT COUNT(*) FROM Agendamentos WHERE Cadeira = $cad" + sobreposicao, p) > 0)
                return cadeira + " já está ocupada nesse horário.";
            if (pacienteId > 0 && Db.Numero("SELECT COUNT(*) FROM Agendamentos WHERE PacienteId = $pac" + sobreposicao, p) > 0)
                return "Esse paciente já tem outra consulta nesse horário.";
            return null;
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
