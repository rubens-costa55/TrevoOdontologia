using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ScottPlot;
using Label = System.Windows.Forms.Label;
using FontStyle = System.Drawing.FontStyle;
using ScottPlot.WinForms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms
{
    public class FrmFinanceiro : TelaTrevo
    {
        private static readonly string[] Abas = { "Visão geral", "Receitas", "Despesas", "A receber", "Em atraso" };

        private string aba = "Visão geral";
        private readonly ComboBox cboMes;
        private readonly TextBox txtPesquisa;

        private readonly Panel painelVisao;
        private readonly Label valHoje, valMes, valReceber, valAtraso;
        private readonly Label lblVariacao;
        private readonly FormsPlot graficoBarras;
        private readonly FormsPlot graficoFormas;
        private readonly Label lblTotalFormas;

        private readonly Panel painelLista;
        private readonly FlowLayoutPanel barraLista;
        private readonly DataGridView grade;
        private readonly Label lblTotais;

        public FrmFinanceiro() : base("Financeiro", "Receitas, despesas, contas a receber e formas de pagamento.")
        {
            AdicionarAcao("+  Nova despesa", (_, _) => { if (Financas.EditarLancamento(this, 0, "Despesa")) Recarregar(); }, false);
            AdicionarAcao("+  Nova receita", (_, _) => { if (Financas.EditarLancamento(this, 0, "Receita")) Recarregar(); });

            var barra = CriarBarraFiltros();
            CriarFiltrosAba(barra, Abas, a => { aba = a; Recarregar(); });
            cboMes = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170, Font = Tema.Fonte(9.5F), Margin = new Padding(18, 6, 0, 0) };
            for (int i = 0; i < 24; i++)
            {
                DateTime mes = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-i);
                cboMes.Items.Add(new ItemMes(mes));
            }
            cboMes.SelectedIndex = 0;
            cboMes.SelectedIndexChanged += (_, _) => Recarregar();
            barra.Controls.Add(cboMes);
            txtPesquisa = CriarPesquisa(barra, "Descrição ou paciente...", Recarregar, 220);
            txtPesquisa.Margin = new Padding(12, 6, 0, 0);

            // ---------- Visão geral ----------
            painelVisao = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Fundo };
            var cards = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 104, WrapContents = false, Padding = new Padding(0, 6, 0, 0) };
            cards.Controls.Add(Tema.Indicador("$", "Recebido hoje", Tema.Verde, Tema.VerdeClaro, out valHoje, 250));
            var cardMes = Tema.Indicador("↗", "Recebido no mês", Tema.Azul, Tema.AzulClaro, out valMes, 250);
            lblVariacao = new Label { AutoSize = true, Font = Tema.Fonte(8F, FontStyle.Bold), Location = new Point(170, 56) };
            cardMes.Controls.Add(lblVariacao);
            lblVariacao.BringToFront();
            cards.Controls.Add(cardMes);
            cards.Controls.Add(Tema.Indicador("◷", "A receber", Tema.Laranja, Tema.LaranjaClaro, out valReceber, 250));
            cards.Controls.Add(Tema.Indicador("!", "Em atraso", Tema.Vermelho, Tema.VermelhoClaro, out valAtraso, 250));

            var graficos = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(0, 4, 0, 0) };
            graficos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            graficos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            graficos.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            graficoBarras = NovoGrafico();
            graficoFormas = NovoGrafico();
            lblTotalFormas = Tema.Rotulo("", 9F, cor: Tema.TextoSuave);
            graficos.Controls.Add(CartaoGrafico("Receitas x Despesas (pagas no mês)", graficoBarras, null), 0, 0);
            graficos.Controls.Add(CartaoGrafico("Formas de pagamento (mês)", graficoFormas, lblTotalFormas), 1, 0);

            painelVisao.Controls.Add(graficos);
            painelVisao.Controls.Add(cards);

            // ---------- Listas ----------
            painelLista = new Panel { Dock = DockStyle.Fill, Visible = false, BackColor = Tema.Fundo };
            barraLista = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 0, 0, 8) };
            BotaoLista("✔  Registrar pagamento", true, id => Financas.RegistrarPagamento(this, id));
            BotaoLista("Editar", false, id => Financas.EditarLancamento(this, id));
            BotaoLista("Recibo (PDF)", false, id => { DocumentosClinicos.Recibo(id); return false; });
            BotaoLista("Desfazer baixa", false, Financas.Estornar);
            BotaoLista("Excluir", false, Financas.Excluir);
            lblTotais = new Label { Dock = DockStyle.Bottom, Height = 34, Font = Tema.Fonte(10F, FontStyle.Bold), ForeColor = Tema.VerdeEscuro, TextAlign = ContentAlignment.MiddleLeft };
            painelLista.Controls.Add(barraLista);
            painelLista.Controls.Add(lblTotais);
            grade = CriarGrade(painelLista);
            grade.CellPainting += (_, e) => Tema.PintarStatus(grade, e, "Situacao");
            grade.CellDoubleClick += (_, e) =>
            {
                if (e.RowIndex >= 0 && Financas.EditarLancamento(this, Convert.ToInt32(grade.Rows[e.RowIndex].Cells["Id"].Value)))
                    Recarregar();
            };

            Corpo.Controls.Add(painelVisao);
            Corpo.Controls.Add(painelLista);
            painelVisao.BringToFront();
            painelLista.BringToFront();

            Load += (_, _) => Recarregar();
        }

        private sealed class ItemMes
        {
            public DateTime Inicio { get; }
            public ItemMes(DateTime inicio) => Inicio = inicio;
            public override string ToString()
            {
                string texto = Inicio.ToString("MMMM 'de' yyyy", Tema.Br);
                return char.ToUpper(texto[0]) + texto[1..];
            }
        }

        private DateTime InicioMes => ((ItemMes)cboMes.SelectedItem!).Inicio;

        private static FormsPlot NovoGrafico()
        {
            var g = new FormsPlot { Dock = DockStyle.Fill, BackColor = System.Drawing.Color.White };
            g.UserInputProcessor.Disable(); // gráfico só para leitura (sem zoom/arrastar)
            g.Plot.FigureBackground.Color = ScottPlot.Colors.White;
            g.Plot.DataBackground.Color = ScottPlot.Colors.White;
            g.Plot.Font.Set("Segoe UI");
            return g;
        }

        private static Control CartaoGrafico(string titulo, Control grafico, Label? rodape)
        {
            var cartao = Tema.Cartao(new Padding(14, 10, 14, 10));
            cartao.Dock = DockStyle.Fill;
            cartao.Margin = new Padding(0, 0, 12, 0);
            var t = Tema.Rotulo(titulo, 11F, FontStyle.Bold, Tema.VerdeEscuro);
            t.Dock = DockStyle.Top;
            cartao.Controls.Add(grafico);
            if (rodape != null)
            {
                rodape.Dock = DockStyle.Bottom;
                rodape.AutoSize = false;
                rodape.Height = 24;
                cartao.Controls.Add(rodape);
            }
            cartao.Controls.Add(t);
            return cartao;
        }

        private void BotaoLista(string texto, bool primario, Func<int, bool> acao)
        {
            var b = Tema.Botao(texto, primario);
            b.Margin = new Padding(0, 0, 8, 0);
            b.Click += (_, _) =>
            {
                if (grade.CurrentRow == null || grade.SelectedRows.Count == 0)
                {
                    Tema.Aviso("Selecione um lançamento na tabela.");
                    return;
                }
                if (acao(Convert.ToInt32(grade.CurrentRow.Cells["Id"].Value))) Recarregar();
            };
            barraLista.Controls.Add(b);
        }

        // ================= Dados =================

        private void Recarregar()
        {
            if (cboMes.SelectedItem == null) return;
            bool visao = aba == "Visão geral";
            painelVisao.Visible = visao;
            painelLista.Visible = !visao;
            txtPesquisa.Visible = !visao;
            cboMes.Enabled = aba is "Visão geral" or "Receitas" or "Despesas";

            try
            {
                if (visao) CarregarVisao();
                else CarregarLista();
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível carregar o financeiro.", ex);
            }
        }

        private void CarregarVisao()
        {
            DateTime ini = InicioMes, fim = ini.AddMonths(1).AddDays(-1);
            string hoje = Db.Data(DateTime.Today);

            valHoje.Text = Tema.Moeda(Db.Valor(@"SELECT COALESCE(SUM(Valor), 0) FROM Lancamentos
                WHERE Tipo = 'Receita' AND Status = 'Pago' AND DataPagamento = $h;", "$h", hoje));

            decimal mes = RecebidoEntre(ini, fim);
            decimal anterior = RecebidoEntre(ini.AddMonths(-1), ini.AddDays(-1));
            valMes.Text = Tema.Moeda(mes);
            if (anterior > 0)
            {
                decimal pct = (mes - anterior) / anterior * 100;
                lblVariacao.Text = (pct >= 0 ? "▲ " : "▼ ") + Math.Abs(pct).ToString("N0") + "%";
                lblVariacao.ForeColor = pct >= 0 ? Tema.Verde : Tema.Vermelho;
            }
            else lblVariacao.Text = "";

            valReceber.Text = Tema.Moeda(Db.Valor(@"SELECT COALESCE(SUM(Valor), 0) FROM Lancamentos
                WHERE Tipo = 'Receita' AND Status = 'Pendente' AND Vencimento >= $h;", "$h", hoje));
            valAtraso.Text = Tema.Moeda(Db.Valor(@"SELECT COALESCE(SUM(Valor), 0) FROM Lancamentos
                WHERE Tipo = 'Receita' AND Status = 'Pendente' AND Vencimento < $h;", "$h", hoje));

            DesenharBarras(ini, fim);
            DesenharFormas(ini, fim);
        }

        private bool legendaBarras, legendaFormas;

        private static void EstiloLegenda(Plot plot)
        {
            plot.Legend.FontName = "Segoe UI";
            plot.Legend.OutlineWidth = 0;
            plot.Legend.ShadowColor = ScottPlot.Colors.Transparent;
        }

        private static decimal RecebidoEntre(DateTime ini, DateTime fim)
            => Db.Valor(@"SELECT COALESCE(SUM(Valor), 0) FROM Lancamentos
                WHERE Tipo = 'Receita' AND Status = 'Pago' AND DataPagamento BETWEEN $i AND $f;",
                "$i", Db.Data(ini), "$f", Db.Data(fim));

        private void DesenharBarras(DateTime ini, DateTime fim)
        {
            var porDia = Db.Tabela(@"
                SELECT DataPagamento AS Dia,
                       SUM(CASE WHEN Tipo = 'Receita' THEN Valor ELSE 0 END) AS Receitas,
                       SUM(CASE WHEN Tipo = 'Despesa' THEN Valor ELSE 0 END) AS Despesas
                FROM Lancamentos
                WHERE Status = 'Pago' AND DataPagamento BETWEEN $i AND $f
                GROUP BY DataPagamento;", "$i", Db.Data(ini), "$f", Db.Data(fim))
                .AsEnumerable()
                .ToDictionary(r => r.Field<string>("Dia")!, r => (rec: Convert.ToDouble(r["Receitas"]), desp: Convert.ToDouble(r["Despesas"])));

            var plot = graficoBarras.Plot;
            plot.Clear();
            var verde = ScottPlot.Color.FromHex("#2E8B57");
            var vermelho = ScottPlot.Color.FromHex("#D24B4B");
            var barras = new List<Bar>();
            int dias = (fim - ini).Days + 1;
            for (int d = 0; d < dias; d++)
            {
                string chave = Db.Data(ini.AddDays(d));
                porDia.TryGetValue(chave, out var v);
                barras.Add(new Bar { Position = d + 1 - 0.2, Value = v.rec, FillColor = verde, Size = 0.4, LineWidth = 0 });
                barras.Add(new Bar { Position = d + 1 + 0.2, Value = v.desp, FillColor = vermelho, Size = 0.4, LineWidth = 0 });
            }
            plot.Add.Bars(barras);

            // Legenda manual (duas entradas).
            plot.Legend.ManualItems.Clear();
            plot.Legend.ManualItems.Add(new LegendItem { LabelText = "Receitas", FillColor = verde });
            plot.Legend.ManualItems.Add(new LegendItem { LabelText = "Despesas", FillColor = vermelho });
            if (!legendaBarras)
            {
                // ShowLegend(Edge) cria um painel novo a cada chamada: só uma vez.
                legendaBarras = true;
                plot.ShowLegend(Edge.Top);
                EstiloLegenda(plot);
            }

            // Eixo X com o dia do mês; eixo Y em reais.
            var marcas = Enumerable.Range(0, dias).Where(d => d % 4 == 0 || (d == dias - 1 && d % 4 >= 2))
                .Select(d => new Tick(d + 1, ini.AddDays(d).ToString("dd/MM"))).ToArray();
            plot.Axes.Bottom.TickGenerator = new ScottPlot.TickGenerators.NumericManual(marcas);
            plot.Axes.Left.TickGenerator = new ScottPlot.TickGenerators.NumericAutomatic
            {
                LabelFormatter = v => v >= 1000 ? "R$ " + (v / 1000).ToString("0.#", Tema.Br) + " mil" : "R$ " + v.ToString("N0", Tema.Br)
            };
            double maximo = porDia.Values.Select(v => Math.Max(v.rec, v.desp)).DefaultIfEmpty(0).Max();
            plot.Axes.SetLimitsY(0, maximo > 0 ? maximo * 1.18 : 1000);
            plot.Axes.SetLimitsX(0.3, dias + 0.7);
            plot.Axes.Left.MinorTickStyle.Length = 0;
            plot.Axes.Bottom.MinorTickStyle.Length = 0;
            plot.Grid.XAxisStyle.MajorLineStyle.Width = 0;
            plot.Grid.MajorLineColor = ScottPlot.Color.FromHex("#EEF2EF");
            plot.Axes.Frame(false);
            plot.Axes.Left.FrameLineStyle.Width = 0;
            graficoBarras.Refresh();
        }

        private void DesenharFormas(DateTime ini, DateTime fim)
        {
            var formas = Db.Tabela(@"
                SELECT COALESCE(FormaPagamento, 'Outros') AS Forma, SUM(Valor) AS Total
                FROM Lancamentos
                WHERE Tipo = 'Receita' AND Status = 'Pago' AND DataPagamento BETWEEN $i AND $f
                GROUP BY COALESCE(FormaPagamento, 'Outros') ORDER BY Total DESC;",
                "$i", Db.Data(ini), "$f", Db.Data(fim));

            string[] cores = { "#155E48", "#2E8B57", "#64B98C", "#9BD2B4", "#3C6E9E", "#E68C28", "#8C968F" };
            double total = formas.AsEnumerable().Sum(r => Convert.ToDouble(r["Total"]));

            var plot = graficoFormas.Plot;
            plot.Clear();
            if (total <= 0)
            {
                plot.Add.Text("Sem recebimentos no mês", 0, 0).LabelFontColor = ScottPlot.Color.FromHex("#69766E");
                plot.Axes.SetLimits(-1, 1, -1, 1);
            }
            else
            {
                var fatias = formas.AsEnumerable().Select((r, i) =>
                {
                    double valor = Convert.ToDouble(r["Total"]);
                    return new PieSlice
                    {
                        Value = valor,
                        FillColor = ScottPlot.Color.FromHex(cores[i % cores.Length]),
                        LegendText = $"{r["Forma"]}  {valor / total:P0}"
                    };
                }).ToList();
                var pizza = plot.Add.Pie(fatias);
                pizza.DonutFraction = 0.62;
                pizza.LineColor = ScottPlot.Colors.White;
                pizza.LineWidth = 2;
                plot.Axes.SetLimits(-1.15, 1.15, -1.15, 1.15);
                plot.Axes.SquareUnits(); // mantém a rosca redonda
                if (!legendaFormas)
                {
                    legendaFormas = true;
                    plot.ShowLegend(Edge.Right);
                    EstiloLegenda(plot);
                }
            }
            plot.Axes.Frameless();
            plot.HideGrid();
            graficoFormas.Refresh();
            lblTotalFormas.Text = "Total recebido no mês: " + Tema.Moeda((decimal)total);
        }

        private void CarregarLista()
        {
            DateTime ini = InicioMes, fim = ini.AddMonths(1).AddDays(-1);
            string filtro = aba switch
            {
                "Receitas" => "L.Tipo = 'Receita' AND COALESCE(L.DataPagamento, L.Vencimento) BETWEEN $i AND $f",
                "Despesas" => "L.Tipo = 'Despesa' AND COALESCE(L.DataPagamento, L.Vencimento) BETWEEN $i AND $f",
                "A receber" => "L.Tipo = 'Receita' AND L.Status = 'Pendente' AND L.Vencimento >= $h",
                _ => "L.Status = 'Pendente' AND L.Vencimento < $h"
            };
            string termo = txtPesquisa.Text.Trim();

            DataTable t = Db.Tabela($@"
                SELECT L.Id, L.Tipo, L.Descricao, COALESCE(P.NomeCompleto, '') AS Paciente,
                       COALESCE(L.Categoria, '') AS Categoria, L.Valor, L.Vencimento, L.DataPagamento,
                       COALESCE(L.FormaPagamento, '') AS Forma, L.Status
                FROM Lancamentos L LEFT JOIN Pacientes P ON P.Id = L.PacienteId
                WHERE {filtro}
                  AND ($t = '' OR L.Descricao LIKE $l OR P.NomeCompleto LIKE $l OR L.Categoria LIKE $l)
                ORDER BY L.Vencimento DESC, L.Id DESC;",
                "$i", Db.Data(ini), "$f", Db.Data(fim), "$h", Db.Data(DateTime.Today), "$t", termo, "$l", "%" + termo + "%");

            t.Columns.Add("VencimentoBr", typeof(string));
            t.Columns.Add("PagamentoBr", typeof(string));
            t.Columns.Add("Situacao", typeof(string));
            decimal pago = 0, aberto = 0;
            foreach (DataRow r in t.Rows)
            {
                r["VencimentoBr"] = Tema.DataBr(r["Vencimento"]);
                r["PagamentoBr"] = Tema.DataBr(r["DataPagamento"]);
                r["Situacao"] = Financas.StatusExibicao((string)r["Tipo"], r["Status"], r["Vencimento"]);
                decimal valor = Convert.ToDecimal(r["Valor"]);
                if ((string)r["Status"] == "Pago") pago += valor; else aberto += valor;
            }

            grade.DataSource = t;
            var colunas = new List<(string, string)> { ("VencimentoBr", "Vencimento"), ("Descricao", "Descrição") };
            if (aba == "Em atraso") colunas.Add(("Tipo", "Tipo"));
            if (aba != "Despesas") colunas.Add(("Paciente", "Paciente"));
            colunas.AddRange(new[] { ("Categoria", "Categoria"), ("Valor", "Valor"), ("Forma", "Forma"), ("PagamentoBr", "Pago em"), ("Situacao", "Status") });
            Tema.Colunas(grade, colunas.ToArray());
            grade.Columns["Valor"]!.DefaultCellStyle.Format = "C2";
            grade.Columns["Valor"]!.DefaultCellStyle.FormatProvider = Tema.Br;
            grade.ClearSelection();

            string palavraPago = aba == "Despesas" ? "Pago" : "Recebido";
            lblTotais.Text = $"{t.Rows.Count} lançamento(s)     ·     {palavraPago}: {Tema.Moeda(pago)}     ·     Em aberto: {Tema.Moeda(aberto)}";
        }
    }
}
