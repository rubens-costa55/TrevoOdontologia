using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;
using TrevoOdontologia.Services;

namespace TrevoOdontologia.Forms.Prontuario
{
    /// <summary>Monta um orçamento com itens do plano de tratamento, desconto e parcelamento.</summary>
    public class FrmOrcamento : Form
    {
        private readonly int pacienteId;
        private readonly int orcamentoId;
        private readonly DataGridView grade;
        private readonly ComboBox cboProfissional;
        private readonly DateTimePicker dtpData;
        private readonly ComboBox cboValidade;
        private readonly TextBox txtDesconto;
        private readonly ComboBox cboTipoDesconto;
        private readonly ComboBox cboForma;
        private readonly TextBox txtEntrada;
        private readonly NumericUpDown numParcelas;
        private readonly DateTimePicker dtpPrimeiro;
        private readonly TextBox txtObs;
        private readonly Label lblResumo;

        public int OrcamentoSalvo { get; private set; }

        public FrmOrcamento(int pacienteId, int orcamentoId = 0)
        {
            this.pacienteId = pacienteId;
            this.orcamentoId = orcamentoId;

            Text = "Trevo Odontologia - " + (orcamentoId == 0 ? "Novo orçamento" : $"Orçamento nº {orcamentoId}");
            Icon = Logo.Icone() ?? Icon;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(900, 720);
            MinimumSize = new Size(820, 640);
            BackColor = Color.White;
            Font = Tema.Fonte(9.5F);
            ShowInTaskbar = false;
            MinimizeBox = false;

            var topo = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Tema.Verde };
            topo.Controls.Add(new Label
            {
                Text = orcamentoId == 0 ? "Novo orçamento" : $"Orçamento nº {orcamentoId}",
                AutoSize = true,
                Location = new Point(20, 15),
                Font = Tema.Fonte(14F, FontStyle.Bold),
                ForeColor = Color.White
            });

            // ---------- Dados gerais ----------
            var gerais = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 64, Padding = new Padding(16, 8, 16, 0), WrapContents = false };
            cboProfissional = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
            dtpData = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Width = 115 };
            cboValidade = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
            cboValidade.Items.AddRange(new object[] { "15 dias", "30 dias", "60 dias", "90 dias" });
            cboValidade.SelectedIndex = 1;
            Campo(gerais, "Profissional responsável", cboProfissional);
            Campo(gerais, "Data", dtpData);
            Campo(gerais, "Validade", cboValidade);

            // ---------- Itens ----------
            var rotuloItens = new Label
            {
                Dock = DockStyle.Top,
                Height = 30,
                Text = "   Itens do plano de tratamento (marque os que entram no orçamento)",
                Font = Tema.Fonte(10F, FontStyle.Bold),
                ForeColor = Tema.VerdeEscuro,
                TextAlign = ContentAlignment.BottomLeft
            };
            var areaGrade = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 4, 16, 4) };
            grade = new DataGridView { Dock = DockStyle.Fill };
            Tema.EstilizarGrade(grade);
            grade.ReadOnly = false;
            grade.EditMode = DataGridViewEditMode.EditOnEnter;
            grade.CurrentCellDirtyStateChanged += (_, _) => { if (grade.IsCurrentCellDirty) grade.CommitEdit(DataGridViewDataErrorContexts.Commit); };
            grade.CellValueChanged += (_, _) => AtualizarResumo();
            areaGrade.Controls.Add(grade);
            var btnNovoItem = Tema.Botao("+  Adicionar procedimento ao plano", false);
            btnNovoItem.Dock = DockStyle.Bottom;
            btnNovoItem.Click += (_, _) =>
            {
                if (AbaTratamentos.EditarItem(this, pacienteId, 0)) CarregarItens(MarcadosAtuais().Append(UltimoItemDoPlano()).ToArray());
            };
            areaGrade.Controls.Add(btnNovoItem);

            // ---------- Pagamento ----------
            var pagamento = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 196, ColumnCount = 2, Padding = new Padding(16, 6, 16, 0) };
            pagamento.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            pagamento.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

            var campos = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true };
            txtDesconto = new TextBox { Width = 90, Text = "0,00" };
            cboTipoDesconto = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 55 };
            cboTipoDesconto.Items.AddRange(new object[] { "R$", "%" });
            cboTipoDesconto.SelectedIndex = 0;
            var desconto = new FlowLayoutPanel { AutoSize = true, Margin = Padding.Empty };
            desconto.Controls.Add(txtDesconto);
            desconto.Controls.Add(cboTipoDesconto);
            Campo(campos, "Desconto", desconto);
            cboForma = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
            cboForma.Items.AddRange(Financas.Formas.Cast<object>().ToArray());
            cboForma.SelectedItem = "PIX";
            Campo(campos, "Forma de pagamento", cboForma);
            txtEntrada = new TextBox { Width = 110, Text = "0,00" };
            Campo(campos, "Entrada (R$)", txtEntrada);
            numParcelas = new NumericUpDown { Minimum = 1, Maximum = 24, Value = 1, Width = 70 };
            Campo(campos, "Parcelas", numParcelas);
            dtpPrimeiro = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Width = 115, Value = DateTime.Today };
            Campo(campos, "1º vencimento", dtpPrimeiro);
            txtObs = new TextBox { Multiline = true, Width = 440, Height = 44, ScrollBars = ScrollBars.Vertical };
            Campo(campos, "Observações", txtObs);
            pagamento.Controls.Add(campos, 0, 0);

            lblResumo = new Label
            {
                Dock = DockStyle.Fill,
                Font = Tema.Fonte(10F),
                ForeColor = Tema.Texto,
                BackColor = Tema.Fundo,
                Padding = new Padding(14),
                Margin = new Padding(10, 6, 0, 6)
            };
            pagamento.Controls.Add(lblResumo, 1, 0);

            foreach (Control c in new Control[] { txtDesconto, txtEntrada })
                c.TextChanged += (_, _) => AtualizarResumo();
            cboTipoDesconto.SelectedIndexChanged += (_, _) => AtualizarResumo();
            numParcelas.ValueChanged += (_, _) => AtualizarResumo();
            cboForma.SelectedIndexChanged += (_, _) => AtualizarResumo();
            dtpPrimeiro.ValueChanged += (_, _) => { if (!ajustandoData) dataEscolhida = true; AtualizarResumo(); };
            // Enquanto a pessoa não escolher a data: à vista vence hoje; com entrada, a 1ª parcela vai para o mês seguinte.
            txtEntrada.TextChanged += (_, _) => SugerirVencimento();
            numParcelas.ValueChanged += (_, _) => SugerirVencimento();

            // ---------- Rodapé ----------
            var rodape = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 60, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(16, 12, 16, 12), BackColor = Tema.Fundo };
            var btnSalvar = Tema.Botao("Salvar orçamento", true, 160);
            btnSalvar.Click += (_, _) => Salvar();
            var btnCancelar = Tema.Botao("Cancelar", false, 110);
            btnCancelar.DialogResult = DialogResult.Cancel;
            rodape.Controls.Add(btnSalvar);
            rodape.Controls.Add(btnCancelar);
            CancelButton = btnCancelar;

            Controls.Add(areaGrade);
            Controls.Add(rotuloItens);
            Controls.Add(gerais);
            Controls.Add(topo);
            Controls.Add(pagamento);
            Controls.Add(rodape);
            areaGrade.BringToFront();

            Load += (_, _) => Carregar();
        }

        private bool dataEscolhida, ajustandoData;

        private void SugerirVencimento()
        {
            if (dataEscolhida || orcamentoId != 0) return;
            Tema.LerMoeda(txtEntrada.Text, out decimal entrada);
            ajustandoData = true;
            dtpPrimeiro.Value = entrada > 0 ? DateTime.Today.AddMonths(1) : DateTime.Today;
            ajustandoData = false;
        }

        private static void Campo(Control destino, string rotulo, Control controle)
        {
            var caixa = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 18, 4) };
            caixa.Controls.Add(new Label { Text = rotulo, AutoSize = true, ForeColor = Tema.TextoSuave, Margin = new Padding(0, 0, 0, 2) });
            caixa.Controls.Add(controle);
            destino.Controls.Add(caixa);
        }

        // ================= Dados =================

        private void Carregar()
        {
            DataRow? o = orcamentoId == 0 ? null : Db.Tabela("SELECT * FROM Orcamentos WHERE Id = $id;", "$id", orcamentoId).Rows[0];
            var profs = Db.Tabela("SELECT Id, Nome FROM Profissionais WHERE (Ativo = 1 AND Funcao = 'Dentista') OR Id = $p ORDER BY Nome;",
                "$p", o?["ProfissionalId"] ?? DBNull.Value);
            DataRow vazio = profs.NewRow();
            vazio["Id"] = 0m;
            vazio["Nome"] = "—";
            profs.Rows.InsertAt(vazio, 0);
            cboProfissional.DataSource = profs;
            cboProfissional.DisplayMember = "Nome";
            cboProfissional.ValueMember = "Id";

            int[] marcados;
            if (o != null)
            {
                if (o["ProfissionalId"] != DBNull.Value) cboProfissional.SelectedValue = Convert.ToDecimal(o["ProfissionalId"]);
                dtpData.Value = Tema.DataIso(o["Data"]) ?? DateTime.Today;
                int dias = ((Tema.DataIso(o["Validade"]) ?? DateTime.Today) - dtpData.Value.Date).Days;
                cboValidade.SelectedItem = cboValidade.Items.Cast<string>().FirstOrDefault(v => v.StartsWith(dias + " ")) ?? "30 dias";
                txtDesconto.Text = Convert.ToDecimal(o["Desconto"]).ToString("N2", Tema.Br);
                cboForma.SelectedItem = o["FormaPagamento"] as string ?? "PIX";
                txtEntrada.Text = Convert.ToDecimal(o["Entrada"]).ToString("N2", Tema.Br);
                numParcelas.Value = Math.Clamp(Convert.ToInt32(o["Parcelas"]), 1, 24);
                dtpPrimeiro.Value = Tema.DataIso(o["PrimeiroVencimento"]) ?? DateTime.Today;
                txtObs.Text = o["Observacoes"] as string ?? "";
                marcados = Db.Tabela("SELECT TratamentoItemId FROM OrcamentoItens WHERE OrcamentoId = $id AND TratamentoItemId IS NOT NULL;", "$id", orcamentoId)
                    .AsEnumerable().Select(r => Convert.ToInt32(r[0])).ToArray();
            }
            else
            {
                // Novo: já vem com todos os itens pendentes marcados.
                marcados = Array.Empty<int>();
            }
            CarregarItens(marcados, o == null);
        }

        private int UltimoItemDoPlano()
            => (int)Db.Numero("SELECT COALESCE(MAX(Id), 0) FROM TratamentoItens WHERE PacienteId = $p;", "$p", pacienteId);

        private int[] MarcadosAtuais()
            => grade.Rows.Cast<DataGridViewRow>().Where(r => Convert.ToBoolean(r.Cells["Incluir"].Value))
                .Select(r => Convert.ToInt32(r.Cells["Id"].Value)).ToArray();

        private void CarregarItens(int[] marcados, bool marcarTodos = false)
        {
            // Itens ainda não realizados, que não estão em outro orçamento aprovado.
            DataTable t = Db.Tabela(@"
                SELECT T.Id, T.Procedimento, COALESCE(T.Dente, '') AS Dente, T.Valor, T.Status
                FROM TratamentoItens T
                WHERE T.PacienteId = $p AND T.Status <> 'Cancelado'
                  AND (T.Status <> 'Realizado' OR T.Id IN (SELECT TratamentoItemId FROM OrcamentoItens WHERE OrcamentoId = $o))
                  AND NOT EXISTS (SELECT 1 FROM OrcamentoItens I JOIN Orcamentos O ON O.Id = I.OrcamentoId
                                  WHERE I.TratamentoItemId = T.Id AND O.Status = 'Aprovado' AND O.Id <> $o)
                ORDER BY T.Id;", "$p", pacienteId, "$o", orcamentoId);
            t.Columns.Add("Incluir", typeof(bool)).SetOrdinal(0);
            foreach (DataRow r in t.Rows)
                r["Incluir"] = marcarTodos || marcados.Contains(Convert.ToInt32(r["Id"]));

            grade.DataSource = t;
            Tema.Colunas(grade, ("Incluir", "Incluir"), ("Procedimento", "Procedimento"), ("Dente", "Dente"), ("Valor", "Valor"), ("Status", "Status no plano"));
            foreach (DataGridViewColumn c in grade.Columns) c.ReadOnly = c.Name != "Incluir";
            grade.Columns["Incluir"]!.FillWeight = 20;
            grade.Columns["Valor"]!.DefaultCellStyle.Format = "C2";
            grade.Columns["Valor"]!.DefaultCellStyle.FormatProvider = Tema.Br;
            AtualizarResumo();
        }

        private decimal Subtotal()
            => grade.Rows.Cast<DataGridViewRow>()
                .Where(r => Convert.ToBoolean(r.Cells["Incluir"].Value))
                .Sum(r => Convert.ToDecimal(r.Cells["Valor"].Value));

        private decimal Desconto(decimal subtotal)
        {
            if (!Tema.LerMoeda(txtDesconto.Text, out decimal d)) return 0;
            decimal valor = cboTipoDesconto.Text == "%" ? Math.Round(subtotal * Math.Min(d, 100) / 100, 2) : d;
            return Math.Min(valor, subtotal);
        }

        private void AtualizarResumo()
        {
            if (grade.DataSource == null) return;
            decimal subtotal = Subtotal(), desconto = Desconto(subtotal), total = subtotal - desconto;
            Tema.LerMoeda(txtEntrada.Text, out decimal entrada);
            lblResumo.Text =
                $"Subtotal:  {Tema.Moeda(subtotal)}\n" +
                $"Desconto:  {Tema.Moeda(desconto)}\n" +
                $"TOTAL:  {Tema.Moeda(total)}\n\n" +
                Impressao.DescreverPagamento(total, Math.Min(entrada, total), (int)numParcelas.Value, cboForma.Text, dtpPrimeiro.Value);
        }

        private void Salvar()
        {
            var itens = grade.Rows.Cast<DataGridViewRow>().Where(r => Convert.ToBoolean(r.Cells["Incluir"].Value)).ToList();
            if (itens.Count == 0)
            {
                Tema.Aviso("Marque ao menos um item do plano de tratamento.");
                return;
            }
            if (!Tema.LerMoeda(txtDesconto.Text, out _) || !Tema.LerMoeda(txtEntrada.Text, out decimal entrada))
            {
                Tema.Aviso("Confira os valores de desconto e entrada (ex.: 150,00).");
                return;
            }

            decimal subtotal = Subtotal(), desconto = Desconto(subtotal), total = subtotal - desconto;
            if (entrada > total)
            {
                Tema.Aviso("A entrada não pode ser maior que o total.");
                return;
            }
            if (entrada == total && numParcelas.Value > 1)
            {
                Tema.Aviso("Com entrada igual ao total, não há parcelas. Use 1 parcela.");
                return;
            }

            int dias = int.Parse(cboValidade.Text.Split(' ')[0]);
            object[] p =
            {
                "$pac", pacienteId, "$prof", Db.Nulo(DialogoCadastro.IdSelecionado(cboProfissional)),
                "$data", Db.Data(dtpData.Value), "$val", Db.Data(dtpData.Value.AddDays(dias)),
                "$sub", subtotal, "$desc", desconto, "$tot", total, "$ent", entrada, "$parc", (int)numParcelas.Value,
                "$pv", Db.Data(dtpPrimeiro.Value), "$forma", cboForma.Text, "$obs", Db.Nulo(txtObs.Text), "$id", orcamentoId
            };

            try
            {
                int id = orcamentoId;
                if (id == 0)
                    id = (int)Db.Inserir(@"INSERT INTO Orcamentos (PacienteId, ProfissionalId, Data, Validade, Subtotal, Desconto, Total,
                            Entrada, Parcelas, PrimeiroVencimento, FormaPagamento, Observacoes)
                        VALUES ($pac, $prof, $data, $val, $sub, $desc, $tot, $ent, $parc, $pv, $forma, $obs);", p);
                else
                    Db.Executar(@"UPDATE Orcamentos SET ProfissionalId = $prof, Data = $data, Validade = $val, Subtotal = $sub,
                            Desconto = $desc, Total = $tot, Entrada = $ent, Parcelas = $parc, PrimeiroVencimento = $pv,
                            FormaPagamento = $forma, Observacoes = $obs WHERE Id = $id;", p);

                Db.Executar("DELETE FROM OrcamentoItens WHERE OrcamentoId = $id;", "$id", id);
                foreach (var r in itens)
                    Db.Executar(@"INSERT INTO OrcamentoItens (OrcamentoId, TratamentoItemId, Procedimento, Dente, Valor)
                                  VALUES ($o, $t, $p, $d, $v);",
                        "$o", id, "$t", Convert.ToInt32(r.Cells["Id"].Value), "$p", r.Cells["Procedimento"].Value,
                        "$d", Db.Nulo(Convert.ToString(r.Cells["Dente"].Value)), "$v", Convert.ToDecimal(r.Cells["Valor"].Value));

                OrcamentoSalvo = id;
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível salvar o orçamento.", ex);
            }
        }
    }
}
