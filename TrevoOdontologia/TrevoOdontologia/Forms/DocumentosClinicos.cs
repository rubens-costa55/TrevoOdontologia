using System;
using System.Data;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;
using TrevoOdontologia.Services;

namespace TrevoOdontologia.Forms
{
    /// <summary>Janelas para emitir receita, atestado e recibo em PDF.</summary>
    public static class DocumentosClinicos
    {
        private static DataTable Dentistas()
            => Db.Tabela("SELECT Id, Nome FROM Profissionais WHERE Ativo = 1 AND Funcao = 'Dentista' ORDER BY Nome;");

        /// <summary>Dentista da consulta de hoje do paciente, se houver (para já vir selecionado).</summary>
        private static (object? prof, string? inicio, string? fim) ConsultaDeHoje(int pacienteId)
        {
            var t = Db.Tabela(@"SELECT ProfissionalId, Hora, DuracaoMinutos FROM Agendamentos
                WHERE PacienteId = $p AND DataConsulta = $d AND Status NOT IN ('Cancelada', 'Faltou')
                ORDER BY Hora LIMIT 1;", "$p", pacienteId, "$d", Db.Data(DateTime.Today));
            if (t.Rows.Count == 0) return (null, null, null);
            DataRow r = t.Rows[0];
            string inicio = (string)r["Hora"];
            string fim = TimeSpan.TryParse(inicio, out var h) ? h.Add(TimeSpan.FromMinutes(Convert.ToInt32(r["DuracaoMinutos"]))).ToString(@"hh\:mm") : inicio;
            return (r["ProfissionalId"], inicio, fim);
        }

        public static void Receita(IWin32Window dono, int pacienteId)
        {
            var dentistas = Dentistas();
            if (dentistas.Rows.Count == 0) { Tema.Aviso("Cadastre um dentista em Profissionais primeiro."); return; }
            var hoje = ConsultaDeHoje(pacienteId);

            using var d = new DialogoCadastro("Receita", 640);
            var prof = d.ListaTabela("Dentista *", dentistas, "Nome", "Id", hoje.prof);
            var data = d.Data("Data *", DateTime.Today);
            var texto = d.TextoLongo("Prescrição *", "USO ORAL\r\n\r\n1. ", 260);
            d.TextoBotaoSalvar = "Gerar PDF";
            d.Validar = () => texto.Text.Trim().Length < 12 ? "Escreva a prescrição." : null;
            if (d.ShowDialog(dono) != DialogResult.OK) return;

            Gerar(() => Impressao.Receita(pacienteId, DialogoCadastro.IdSelecionado(prof), data.Value, texto.Text.Trim()),
                pacienteId, $"Receita {data.Value:dd-MM-yyyy}", "Receitas");
        }

        public static void Atestado(IWin32Window dono, int pacienteId)
        {
            var dentistas = Dentistas();
            if (dentistas.Rows.Count == 0) { Tema.Aviso("Cadastre um dentista em Profissionais primeiro."); return; }
            var hoje = ConsultaDeHoje(pacienteId);

            using var d = new DialogoCadastro("Atestado");
            var prof = d.ListaTabela("Dentista *", dentistas, "Nome", "Id", hoje.prof);
            var tipo = d.Lista("Tipo *", new[] { "Comparecimento", "Afastamento" }, "Comparecimento");
            var data = d.Data("Data do atendimento *", DateTime.Today);
            var inicio = d.Texto("Hora de início *", hoje.inicio ?? DateTime.Now.AddHours(-1).ToString("HH:00"), 5);
            var fim = d.Texto("Hora de término *", hoje.fim ?? DateTime.Now.ToString("HH:mm"), 5);
            var dias = d.Texto("Dias de afastamento", "1", 3);
            var cid = d.Texto("CID (opcional)", "", 10);
            void AtualizarDias() => dias.Enabled = tipo.Text == "Afastamento";
            tipo.SelectedIndexChanged += (_, _) => AtualizarDias();
            AtualizarDias();
            d.TextoBotaoSalvar = "Gerar PDF";

            int numeroDias = 0;
            d.Validar = () =>
            {
                if (!Regex.IsMatch(inicio.Text.Trim(), @"^\d{2}:\d{2}$") || !Regex.IsMatch(fim.Text.Trim(), @"^\d{2}:\d{2}$"))
                    return "Informe os horários no formato 00:00.";
                if (tipo.Text == "Afastamento" && (!int.TryParse(dias.Text, out numeroDias) || numeroDias < 1 || numeroDias > 365))
                    return "Informe a quantidade de dias de afastamento.";
                return null;
            };
            if (d.ShowDialog(dono) != DialogResult.OK) return;

            int afastamento = tipo.Text == "Afastamento" ? numeroDias : 0;
            Gerar(() => Impressao.Atestado(pacienteId, DialogoCadastro.IdSelecionado(prof), data.Value,
                    inicio.Text.Trim(), fim.Text.Trim(), afastamento, cid.Text),
                pacienteId, $"Atestado {data.Value:dd-MM-yyyy}", "Termos");
        }

        /// <summary>Recibo de um lançamento já pago.</summary>
        public static void Recibo(int lancamentoId)
        {
            var t = Db.Tabela("SELECT Status, Tipo, PacienteId FROM Lancamentos WHERE Id = $id;", "$id", lancamentoId);
            if (t.Rows.Count == 0) return;
            DataRow l = t.Rows[0];
            if ((string)l["Tipo"] != "Receita" || (string)l["Status"] != "Pago")
            {
                Tema.Aviso("O recibo só pode ser emitido para receitas já recebidas.");
                return;
            }
            int? paciente = l["PacienteId"] == DBNull.Value ? null : Convert.ToInt32(l["PacienteId"]);
            Gerar(() => Impressao.Recibo(lancamentoId), paciente, $"Recibo nº {lancamentoId}", "Receitas");
        }

        private static void Gerar(Func<byte[]> pdf, int? pacienteId, string nome, string categoria)
        {
            try
            {
                Cursor.Current = Cursors.WaitCursor;
                Impressao.GuardarEAbrir(pacienteId, nome, categoria, pdf());
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível gerar o PDF.", ex);
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }
        }
    }
}
