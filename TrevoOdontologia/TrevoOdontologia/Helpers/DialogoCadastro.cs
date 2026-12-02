using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace TrevoOdontologia.Helpers
{
    /// <summary>
    /// Janela de cadastro montada por código: cada chamada adiciona um campo.
    /// Exemplo:
    ///   using var d = new DialogoCadastro("Novo profissional");
    ///   var nome = d.Texto("Nome", "");
    ///   d.Validar = () => nome.Text.Trim() == "" ? "Informe o nome." : null;
    ///   if (d.ShowDialog(this) == DialogResult.OK) { ... }
    /// </summary>
    public class DialogoCadastro : Form
    {
        private readonly TableLayoutPanel campos;
        private readonly Button btnSalvar;

        /// <summary>Devolve a mensagem de erro, ou null quando está tudo certo.</summary>
        public Func<string?>? Validar { get; set; }

        public DialogoCadastro(string titulo, int largura = 520)
        {
            Text = "Trevo Odontologia - " + titulo;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Font = Tema.Fonte(9.5F);
            Icon = Logo.Icone() ?? Icon;
            AutoScaleMode = AutoScaleMode.Dpi;
            Width = largura;

            var topo = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Tema.Verde };
            topo.Controls.Add(new Label
            {
                Text = titulo,
                AutoSize = true,
                Location = new Point(20, 15),
                Font = Tema.Fonte(14F, FontStyle.Bold),
                ForeColor = Color.White
            });

            campos = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                Padding = new Padding(20, 16, 20, 8),
                BackColor = Color.White
            };
            campos.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            campos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            var rodape = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(16, 12, 16, 12),
                BackColor = Tema.Fundo
            };
            btnSalvar = Tema.Botao("Salvar", true, 110);
            var btnCancelar = Tema.Botao("Cancelar", false, 110);
            btnCancelar.DialogResult = DialogResult.Cancel;
            btnSalvar.Click += (_, _) =>
            {
                string? erro = Validar?.Invoke();
                if (erro != null)
                {
                    Tema.Aviso(erro);
                    return;
                }
                DialogResult = DialogResult.OK;
            };
            rodape.Controls.Add(btnSalvar);
            rodape.Controls.Add(btnCancelar);

            Controls.Add(campos);
            Controls.Add(topo);
            Controls.Add(rodape);
            AcceptButton = btnSalvar;
            CancelButton = btnCancelar;

            Shown += (_, _) =>
            {
                // Ajusta a altura ao conteúdo, sem passar da tela (se faltar espaço, os campos rolam),
                // e centraliza de novo, já que a janela cresceu depois de aparecer.
                // O dono pode ser uma tela encaixada na janela do sistema: usa a janela de verdade.
                Form? dono = Owner?.TopLevelControl as Form ?? Owner;
                Rectangle tela = Screen.FromControl(dono ?? (Control)this).WorkingArea;
                int bordas = Height - ClientSize.Height;
                int desejada = topo.Height + campos.Height + rodape.Height;
                if (desejada + bordas > tela.Height)
                {
                    campos.AutoSize = false;
                    campos.Dock = DockStyle.Fill;
                    campos.AutoScroll = true;
                    campos.BringToFront();
                    desejada = tela.Height - bordas;
                }
                ClientSize = new Size(ClientSize.Width, desejada);
                Rectangle referencia = dono != null && dono.WindowState != FormWindowState.Minimized ? dono.Bounds : tela;
                int x = referencia.Left + (referencia.Width - Width) / 2;
                int y = referencia.Top + (referencia.Height - Height) / 2;
                Location = new Point(Math.Clamp(x, tela.Left, Math.Max(tela.Left, tela.Right - Width)),
                                     Math.Clamp(y, tela.Top, Math.Max(tela.Top, tela.Bottom - Height)));
                if (campos.Controls.Count > 1) campos.Controls[1].Focus();
            };
        }

        public string TextoBotaoSalvar { set => btnSalvar.Text = value; }

        private T Adicionar<T>(string rotulo, T controle, int altura = 30) where T : Control
        {
            int linha = campos.RowCount++;
            campos.RowStyles.Add(new RowStyle(SizeType.Absolute, altura + 10));
            campos.Controls.Add(new Label
            {
                Text = rotulo,
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Tema.TextoSuave
            }, 0, linha);
            controle.Dock = DockStyle.Fill;
            controle.Margin = new Padding(3, 5, 3, 5);
            campos.Controls.Add(controle, 1, linha);
            return controle;
        }

        public TextBox Texto(string rotulo, string? valor = "", int maximo = 200)
            => Adicionar(rotulo, new TextBox { Text = valor ?? "", MaxLength = maximo });

        public TextBox Senha(string rotulo)
            => Adicionar(rotulo, new TextBox { UseSystemPasswordChar = true, MaxLength = 100 });

        public TextBox TextoLongo(string rotulo, string? valor = "", int altura = 80)
            => Adicionar(rotulo, new TextBox { Text = valor ?? "", Multiline = true, ScrollBars = ScrollBars.Vertical }, altura);

        public ComboBox Lista(string rotulo, IEnumerable<string> itens, string? valor = null, bool editavel = false)
        {
            var combo = new ComboBox { DropDownStyle = editavel ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList };
            foreach (string item in itens) combo.Items.Add(item);
            if (valor != null)
            {
                if (!combo.Items.Contains(valor) && editavel) combo.Text = valor;
                else combo.SelectedItem = valor;
            }
            if (combo.SelectedIndex < 0 && !editavel && combo.Items.Count > 0) combo.SelectedIndex = 0;
            return Adicionar(rotulo, combo);
        }

        /// <summary>Lista ligada a uma tabela (ex.: pacientes, profissionais).</summary>
        public ComboBox ListaTabela(string rotulo, DataTable tabela, string exibir, string valor, object? selecionado, bool permitirVazio = false)
        {
            if (permitirVazio)
            {
                DataRow vazio = tabela.NewRow();
                vazio[exibir] = "—";
                vazio[valor] = 0m;
                tabela.Rows.InsertAt(vazio, 0);
            }

            var combo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                DataSource = tabela,
                DisplayMember = exibir,
                ValueMember = valor
            };
            Adicionar(rotulo, combo);
            // A seleção só funciona depois que a lista está ligada ao formulário.
            Load += (_, _) =>
            {
                if (selecionado != null && selecionado != DBNull.Value)
                    combo.SelectedValue = Convert.ToDecimal(selecionado);
            };
            return combo;
        }

        public DateTimePicker Data(string rotulo, DateTime? valor, bool opcional = false)
            => Adicionar(rotulo, new DateTimePicker
            {
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd/MM/yyyy",
                Value = valor ?? DateTime.Today,
                ShowCheckBox = opcional,
                Checked = !opcional || valor.HasValue
            });

        /// <summary>
        /// Data digitada no formato dd/mm/aaaa (ex.: nascimento). Vazio = sem data.
        /// Mais rápido que escolher o ano no calendário e sem caixinha para marcar.
        /// </summary>
        public MaskedTextBox DataDigitada(string rotulo, DateTime? valor)
        {
            var caixa = new MaskedTextBox
            {
                Mask = "00/00/0000",
                PromptChar = '_',
                TextMaskFormat = MaskFormat.IncludeLiterals,
                Text = valor?.ToString("dd/MM/yyyy") ?? ""
            };
            // Ao clicar numa caixa vazia, o cursor vai para o começo.
            caixa.Enter += (_, _) => caixa.BeginInvoke(() =>
            {
                if (!caixa.Text.Any(char.IsDigit)) caixa.Select(0, 0);
            });
            caixa.MouseUp += (_, _) => { if (!caixa.Text.Any(char.IsDigit)) caixa.Select(0, 0); };
            return Adicionar(rotulo, caixa);
        }

        /// <summary>Lê uma <see cref="DataDigitada"/>: true se vazia ou válida (data fica nula se vazia).</summary>
        public static bool LerData(MaskedTextBox caixa, out DateTime? data)
        {
            data = null;
            if (!caixa.Text.Any(char.IsDigit)) return true;
            if (DateTime.TryParseExact(caixa.Text, "dd/MM/yyyy", Tema.Br, System.Globalization.DateTimeStyles.None, out DateTime d)
                && d.Year >= 1900)
            {
                data = d;
                return true;
            }
            return false;
        }

        public CheckBox Opcao(string rotulo, string texto, bool marcado)
            => Adicionar(rotulo, new CheckBox { Text = texto, Checked = marcado });

        /// <summary>Lê o Id selecionado num ListaTabela (0 quando vazio).</summary>
        public static int IdSelecionado(ComboBox combo)
            => combo.SelectedValue == null || combo.SelectedValue is DataRowView
                ? 0
                : Convert.ToInt32(combo.SelectedValue);
    }
}
