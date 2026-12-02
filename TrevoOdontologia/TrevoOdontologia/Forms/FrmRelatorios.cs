using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms
{
    public class FrmRelatorios : TelaTrevo
    {
        private static readonly string[] Abas = { "Consultas", "Financeiro", "Tratamentos", "Pacientes", "Profissionais" };

        private string aba = "Consultas";
        private readonly DateTimePicker dtpInicio, dtpFim;
        private readonly Label[] valores = new Label[4];
        private readonly Label[] legendas = new Label[4];
        private readonly Label lblTituloTabela;
        private readonly DataGridView grade;

        public FrmRelatorios() : base("Relatórios", "Indicadores e relatórios gerenciais por período.")
        {
            AdicionarAcao("Exportar para Excel (CSV)", (_, _) => Exportar());

            var barra = CriarBarraFiltros();
            CriarFiltrosAba(barra, Abas, a => { aba = a; Gerar(); });
            barra.Controls.Add(new Label { Text = "Período:", AutoSize = true, Margin = new Padding(18, 10, 6, 0) });
            DateTime hoje = DateTime.Today;
            dtpInicio = Data(barra, new DateTime(hoje.Year, hoje.Month, 1));
            barra.Controls.Add(new Label { Text = "até", AutoSize = true, Margin = new Padding(4, 10, 4, 0) });
            dtpFim = Data(barra, hoje);
            foreach (var (texto, ini, fim) in new[]
            {
                ("Este mês", new DateTime(hoje.Year, hoje.Month, 1), hoje),
                ("Mês passado", new DateTime(hoje.Year, hoje.Month, 1).AddMonths(-1), new DateTime(hoje.Year, hoje.Month, 1).AddDays(-1)),
                ("Este ano", new DateTime(hoje.Year, 1, 1), hoje)
            })
            {
                var link = new LinkLabel { Text = texto, AutoSize = true, LinkColor = Tema.Verde, Margin = new Padding(10, 10, 0, 0) };
                link.LinkClicked += (_, _) => { dtpInicio.Value = ini; dtpFim.Value = fim; };
                barra.Controls.Add(link);
            }

            var cards = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 104, WrapContents = false, Padding = new Padding(0, 6, 0, 0) };
            (string icone, Color cor, Color fundo)[] estilos =
            {
                ("▦", Tema.Verde, Tema.VerdeClaro), ("✕", Tema.Vermelho, Tema.VermelhoClaro),
                ("◷", Tema.Laranja, Tema.LaranjaClaro), ("$", Tema.Azul, Tema.AzulClaro)
            };
            for (int i = 0; i < 4; i++)
            {
                var card = Tema.Indicador(estilos[i].icone, "", estilos[i].cor, estilos[i].fundo, out valores[i], 250);
                legendas[i] = card.Controls.OfType<Label>().Last();
                cards.Controls.Add(card);
            }

            lblTituloTabela = Tema.Rotulo("", 11.5F, FontStyle.Bold, Tema.VerdeEscuro);
            lblTituloTabela.AutoSize = false;
            lblTituloTabela.Dock = DockStyle.Top;
            lblTituloTabela.Height = 36;
            lblTituloTabela.TextAlign = ContentAlignment.BottomLeft;

            grade = CriarGrade(Corpo);
            Corpo.Controls.Add(lblTituloTabela);
            Corpo.Controls.Add(cards);
            barra.SendToBack();

            Load += (_, _) => Gerar();
        }

        private DateTimePicker Data(Control destino, DateTime valor)
        {
            var d = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Width = 115, Value = valor, Margin = new Padding(0, 6, 0, 0) };
            d.ValueChanged += (_, _) => Gerar();
            destino.Controls.Add(d);
            return d;
        }

        private void Cartao(int i, string legenda, string valor)
        {
            legendas[i].Text = legenda;
            valores[i].Text = valor;
            valores[i].ForeColor = Tema.Texto;
            valores[i].Parent!.Visible = legenda != "";
        }

        private void Gerar()
        {
            if (dtpFim == null || dtpInicio == null) return;
            if (dtpFim.Value.Date < dtpInicio.Value.Date)
            {
                lblTituloTabela.Text = "A data final é anterior à inicial.";
                grade.DataSource = null;
                return;
            }

            string ini = Db.Data(dtpInicio.Value), fim = Db.Data(dtpFim.Value);
            try
            {
                switch (aba)
                {
                    case "Consultas": Consultas(ini, fim); break;
                    case "Financeiro": Financeiro(ini, fim); break;
                    case "Tratamentos": Tratamentos(ini, fim); break;
                    case "Pacientes": Pacientes(ini, fim); break;
                    default: Profissionais(ini, fim); break;
                }
                foreach (DataGridViewColumn c in grade.Columns)
                {
                    if (c.ValueType == typeof(decimal) && c.Name.StartsWith("Valor"))
                    {
                        c.DefaultCellStyle.Format = "C2";
                        c.DefaultCellStyle.FormatProvider = Tema.Br;
                    }
                    if (c.ValueType == typeof(decimal))
                    {
                        c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                        c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                        c.DefaultCellStyle.Padding = new Padding(0, 0, 14, 0);
                        c.HeaderCell.Style.Padding = new Padding(0, 0, 14, 0);
                    }
                }
                grade.ClearSelection();
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível gerar o relatório.", ex);
            }
        }

        // ================= Relatórios =================

        private void Consultas(string ini, string fim)
        {
            long Contar(string status) => Db.Numero(
                "SELECT COUNT(*) FROM Agendamentos WHERE DataConsulta BETWEEN $i AND $f AND Status = $s;",
                "$i", ini, "$f", fim, "$s", status);

            Cartao(0, "Consultas realizadas", Contar("Realizada").ToString());
            Cartao(1, "Consultas canceladas", Contar("Cancelada").ToString());
            Cartao(2, "Faltas", Contar("Faltou").ToString());
            Cartao(3, "Valor recebido no período", Tema.Moeda(Db.Valor(@"SELECT COALESCE(SUM(Valor), 0) FROM Lancamentos
                WHERE Tipo = 'Receita' AND Status = 'Pago' AND DataPagamento BETWEEN $i AND $f;", "$i", ini, "$f", fim)));

            lblTituloTabela.Text = "Consultas por profissional";
            grade.DataSource = Db.Tabela(@"
                SELECT COALESCE(Pr.Nome, A.Profissional, '—') AS Profissional,
                       SUM(A.Status = 'Realizada') AS Realizadas,
                       SUM(A.Status = 'Cancelada') AS Canceladas,
                       SUM(A.Status = 'Faltou') AS Faltas,
                       SUM(A.Status IN ('Agendada', 'Confirmada', 'Em andamento')) AS Agendadas,
                       COUNT(*) AS Total
                FROM Agendamentos A LEFT JOIN Profissionais Pr ON Pr.Id = A.ProfissionalId
                WHERE A.DataConsulta BETWEEN $i AND $f
                GROUP BY COALESCE(Pr.Nome, A.Profissional, '—')
                ORDER BY Realizadas DESC;", "$i", ini, "$f", fim);
        }

        private void Financeiro(string ini, string fim)
        {
            decimal Somar(string tipo) => Db.Valor(@"SELECT COALESCE(SUM(Valor), 0) FROM Lancamentos
                WHERE Tipo = $t AND Status = 'Pago' AND DataPagamento BETWEEN $i AND $f;", "$t", tipo, "$i", ini, "$f", fim);
            decimal receitas = Somar("Receita"), despesas = Somar("Despesa");

            Cartao(0, "Receitas recebidas", Tema.Moeda(receitas));
            Cartao(1, "Despesas pagas", Tema.Moeda(despesas));
            Cartao(2, "Em aberto (vencimento no período)", Tema.Moeda(Db.Valor(@"SELECT COALESCE(SUM(Valor), 0) FROM Lancamentos
                WHERE Tipo = 'Receita' AND Status = 'Pendente' AND Vencimento BETWEEN $i AND $f;", "$i", ini, "$f", fim)));
            Cartao(3, "Saldo do período", Tema.Moeda(receitas - despesas));
            valores[3].ForeColor = receitas >= despesas ? Tema.Verde : Tema.Vermelho;

            lblTituloTabela.Text = "Resultado por categoria (pagamentos no período)";
            grade.DataSource = Db.Tabela(@"
                SELECT Tipo, COALESCE(Categoria, 'Sem categoria') AS Categoria, COUNT(*) AS Lancamentos,
                       SUM(Valor) AS ValorTotal
                FROM Lancamentos
                WHERE Status = 'Pago' AND DataPagamento BETWEEN $i AND $f
                GROUP BY Tipo, COALESCE(Categoria, 'Sem categoria')
                ORDER BY Tipo DESC, ValorTotal DESC;", "$i", ini, "$f", fim);
            Titulos(("Lancamentos", "Lançamentos"), ("ValorTotal", "Valor total"));
        }

        private void Tratamentos(string ini, string fim)
        {
            Cartao(0, "Procedimentos realizados", Db.Numero(@"SELECT COUNT(*) FROM TratamentoItens
                WHERE Status = 'Realizado' AND RealizadoEm BETWEEN $i AND $f;", "$i", ini, "$f", fim).ToString());
            Cartao(1, "Valor produzido", Tema.Moeda(Db.Valor(@"SELECT COALESCE(SUM(Valor), 0) FROM TratamentoItens
                WHERE Status = 'Realizado' AND RealizadoEm BETWEEN $i AND $f;", "$i", ini, "$f", fim)));
            Cartao(2, "A realizar (todos os planos)", Tema.Moeda(Db.Valor(@"SELECT COALESCE(SUM(Valor), 0) FROM TratamentoItens
                WHERE Status IN ('Pendente', 'Em andamento');")));
            Cartao(3, "Pacientes em tratamento", Db.Numero(@"SELECT COUNT(DISTINCT PacienteId) FROM TratamentoItens
                WHERE Status IN ('Pendente', 'Em andamento');").ToString());

            lblTituloTabela.Text = "Procedimentos realizados no período";
            grade.DataSource = Db.Tabela(@"
                SELECT Procedimento, COUNT(*) AS Quantidade, SUM(Valor) AS ValorTotal, AVG(Valor) AS ValorMedio
                FROM TratamentoItens
                WHERE Status = 'Realizado' AND RealizadoEm BETWEEN $i AND $f
                GROUP BY Procedimento ORDER BY ValorTotal DESC;", "$i", ini, "$f", fim);
            Titulos(("ValorTotal", "Valor total"), ("ValorMedio", "Valor médio"));
        }

        private void Pacientes(string ini, string fim)
        {
            Cartao(0, "Pacientes ativos", Db.Numero("SELECT COUNT(*) FROM Pacientes WHERE Ativo = 1;").ToString());
            Cartao(1, "Novos no período", Db.Numero(@"SELECT COUNT(*) FROM Pacientes
                WHERE Ativo = 1 AND date(CriadoEm, 'localtime') BETWEEN $i AND $f;", "$i", ini, "$f", fim).ToString());
            Cartao(2, "Sem consulta há 6 meses", Db.Numero(@"SELECT COUNT(*) FROM Pacientes P WHERE P.Ativo = 1 AND NOT EXISTS
                (SELECT 1 FROM Agendamentos A WHERE A.PacienteId = P.Id AND A.Status = 'Realizada'
                   AND A.DataConsulta >= date('now', 'localtime', '-6 months'));").ToString());
            Cartao(3, "Aniversariantes do mês", Db.Numero(@"SELECT COUNT(*) FROM Pacientes
                WHERE Ativo = 1 AND strftime('%m', DataNascimento) = strftime('%m', 'now', 'localtime');").ToString());

            lblTituloTabela.Text = "Pacientes para retorno (sem consulta realizada há mais de 6 meses)";
            var t = Db.Tabela(@"
                SELECT P.NomeCompleto AS Paciente, COALESCE(P.Telefone, '') AS Telefone,
                       (SELECT MAX(A.DataConsulta) FROM Agendamentos A WHERE A.PacienteId = P.Id AND A.Status = 'Realizada') AS Ultima
                FROM Pacientes P
                WHERE P.Ativo = 1 AND NOT EXISTS
                    (SELECT 1 FROM Agendamentos A WHERE A.PacienteId = P.Id AND A.Status = 'Realizada'
                       AND A.DataConsulta >= date('now', 'localtime', '-6 months'))
                ORDER BY Ultima;");
            t.Columns.Add("UltimaConsulta", typeof(string));
            foreach (DataRow r in t.Rows)
                r["UltimaConsulta"] = r["Ultima"] == DBNull.Value ? "Nunca realizou" : Tema.DataBr(r["Ultima"]);
            grade.DataSource = t;
            Tema.Colunas(grade, ("Paciente", "Paciente"), ("Telefone", "Telefone"), ("UltimaConsulta", "Última consulta realizada"));
        }

        private void Profissionais(string ini, string fim)
        {
            var t = Db.Tabela(@"
                SELECT Pr.Nome AS Profissional, COALESCE(Pr.Especialidade, '') AS Especialidade,
                       (SELECT COUNT(*) FROM Agendamentos A WHERE A.ProfissionalId = Pr.Id
                          AND A.Status = 'Realizada' AND A.DataConsulta BETWEEN $i AND $f) AS Consultas,
                       (SELECT COUNT(*) FROM TratamentoItens T WHERE T.ProfissionalId = Pr.Id
                          AND T.Status = 'Realizado' AND T.RealizadoEm BETWEEN $i AND $f) AS Procedimentos,
                       (SELECT COALESCE(SUM(T.Valor), 0) FROM TratamentoItens T WHERE T.ProfissionalId = Pr.Id
                          AND T.Status = 'Realizado' AND T.RealizadoEm BETWEEN $i AND $f) AS ValorProduzido
                FROM Profissionais Pr
                WHERE Pr.Funcao = 'Dentista'
                ORDER BY ValorProduzido DESC, Consultas DESC;", "$i", ini, "$f", fim);

            Cartao(0, "Dentistas ativos", Db.Numero("SELECT COUNT(*) FROM Profissionais WHERE Ativo = 1 AND Funcao = 'Dentista';").ToString());
            Cartao(1, "Consultas realizadas", t.AsEnumerable().Sum(r => Convert.ToInt64(r["Consultas"])).ToString());
            Cartao(2, "Procedimentos realizados", t.AsEnumerable().Sum(r => Convert.ToInt64(r["Procedimentos"])).ToString());
            Cartao(3, "Valor produzido", Tema.Moeda(t.AsEnumerable().Sum(r => Convert.ToDecimal(r["ValorProduzido"]))));

            lblTituloTabela.Text = "Produção por profissional";
            grade.DataSource = t;
            Titulos(("ValorProduzido", "Valor produzido"));
        }

        private void Titulos(params (string coluna, string titulo)[] titulos)
        {
            foreach (var (coluna, titulo) in titulos)
                if (grade.Columns[coluna] is { } c) c.HeaderText = titulo;
        }

        // ================= Exportação =================

        private void Exportar()
        {
            if (grade.DataSource is not DataTable)
            {
                Tema.Aviso("Gere um relatório antes de exportar.");
                return;
            }

            using var salvar = new SaveFileDialog
            {
                Filter = "Planilha CSV (*.csv)|*.csv",
                FileName = $"Trevo - {aba} {dtpInicio.Value:dd-MM-yyyy} a {dtpFim.Value:dd-MM-yyyy}.csv"
            };
            if (salvar.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                var colunas = grade.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).OrderBy(c => c.DisplayIndex).ToList();
                var csv = new StringBuilder();
                csv.AppendLine($"Trevo Odontologia - Relatório de {aba};Período: {dtpInicio.Value:dd/MM/yyyy} a {dtpFim.Value:dd/MM/yyyy}");
                for (int i = 0; i < 4; i++)
                    if (valores[i].Parent!.Visible) csv.AppendLine($"{Celula(legendas[i].Text)};{Celula(valores[i].Text)}");
                csv.AppendLine();
                csv.AppendLine(string.Join(";", colunas.Select(c => Celula(c.HeaderText))));
                foreach (DataGridViewRow linha in grade.Rows)
                    csv.AppendLine(string.Join(";", colunas.Select(c => Celula(linha.Cells[c.Index].FormattedValue?.ToString()))));

                // UTF-8 com BOM e ";" para o Excel em português abrir direto.
                File.WriteAllText(salvar.FileName, csv.ToString(), new UTF8Encoding(true));
                Tema.Info("Relatório exportado.");
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível exportar.", ex);
            }
        }

        private static string Celula(string? texto)
        {
            texto ??= "";
            return texto.Contains(';') || texto.Contains('"') || texto.Contains('\n')
                ? "\"" + texto.Replace("\"", "\"\"") + "\""
                : texto;
        }
    }
}
