
namespace TrevoOdontologia.Forms
{
    partial class FrmPacientes
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            pnlTopo = new System.Windows.Forms.Panel();
            lblTitulo = new System.Windows.Forms.Label();
            lblSubtitulo = new System.Windows.Forms.Label();
            btnVoltar = new System.Windows.Forms.Button();

            pnlFormulario = new System.Windows.Forms.Panel();
            lblNome = new System.Windows.Forms.Label();
            txtNome = new System.Windows.Forms.TextBox();
            lblCPF = new System.Windows.Forms.Label();
            txtCPF = new System.Windows.Forms.TextBox();
            lblNascimento = new System.Windows.Forms.Label();
            dtpNascimento = new System.Windows.Forms.DateTimePicker();
            lblTelefone = new System.Windows.Forms.Label();
            txtTelefone = new System.Windows.Forms.TextBox();

            lblEmail = new System.Windows.Forms.Label();
            txtEmail = new System.Windows.Forms.TextBox();
            lblCEP = new System.Windows.Forms.Label();
            txtCEP = new System.Windows.Forms.TextBox();
            lblLogradouro = new System.Windows.Forms.Label();
            txtLogradouro = new System.Windows.Forms.TextBox();

            lblNumero = new System.Windows.Forms.Label();
            txtNumero = new System.Windows.Forms.TextBox();
            lblComplemento = new System.Windows.Forms.Label();
            txtComplemento = new System.Windows.Forms.TextBox();
            lblBairro = new System.Windows.Forms.Label();
            txtBairro = new System.Windows.Forms.TextBox();
            lblCidade = new System.Windows.Forms.Label();
            txtCidade = new System.Windows.Forms.TextBox();
            lblUF = new System.Windows.Forms.Label();
            txtUF = new System.Windows.Forms.TextBox();

            lblObservacoes = new System.Windows.Forms.Label();
            txtObservacoes = new System.Windows.Forms.TextBox();

            pnlBotoes = new System.Windows.Forms.FlowLayoutPanel();
            btnNovo = new System.Windows.Forms.Button();
            btnSalvar = new System.Windows.Forms.Button();
            btnExcluir = new System.Windows.Forms.Button();

            pnlLista = new System.Windows.Forms.Panel();
            lblLista = new System.Windows.Forms.Label();
            pnlPesquisa = new System.Windows.Forms.Panel();
            txtPesquisa = new System.Windows.Forms.TextBox();
            btnPesquisar = new System.Windows.Forms.Button();
            lblTotalPacientes = new System.Windows.Forms.Label();
            dgvPacientes = new System.Windows.Forms.DataGridView();

            pnlTopo.SuspendLayout();
            pnlFormulario.SuspendLayout();
            pnlBotoes.SuspendLayout();
            pnlLista.SuspendLayout();
            pnlPesquisa.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvPacientes).BeginInit();
            SuspendLayout();

            // FORMULÁRIO PRINCIPAL
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            BackColor = System.Drawing.Color.FromArgb(244, 248, 246);
            ClientSize = new System.Drawing.Size(1200, 800);
            MinimumSize = new System.Drawing.Size(1000, 700);
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Name = "FrmPacientes";
            Text = "Trevo Odontologia - Pacientes";

            // CABEÇALHO
            pnlTopo.BackColor = System.Drawing.Color.FromArgb(21, 94, 72);
            pnlTopo.Dock = System.Windows.Forms.DockStyle.Top;
            pnlTopo.Height = 90;
            pnlTopo.Name = "pnlTopo";

            lblTitulo.AutoSize = true;
            lblTitulo.Font = new System.Drawing.Font(
                "Segoe UI", 21F, System.Drawing.FontStyle.Bold);
            lblTitulo.ForeColor = System.Drawing.Color.White;
            lblTitulo.Location = new System.Drawing.Point(28, 10);
            lblTitulo.Name = "lblTitulo";
            lblTitulo.Text = "Pacientes";

            lblSubtitulo.AutoSize = true;
            lblSubtitulo.Font = new System.Drawing.Font("Segoe UI", 10F);
            lblSubtitulo.ForeColor = System.Drawing.Color.White;
            lblSubtitulo.Location = new System.Drawing.Point(31, 56);
            lblSubtitulo.Name = "lblSubtitulo";
            lblSubtitulo.Text = "Cadastro e gerenciamento de pacientes";

            btnVoltar.BackColor = System.Drawing.Color.White;
            btnVoltar.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnVoltar.FlatAppearance.BorderSize = 0;
            btnVoltar.ForeColor = System.Drawing.Color.FromArgb(21, 94, 72);
            btnVoltar.Font = new System.Drawing.Font(
                "Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            btnVoltar.Location = new System.Drawing.Point(1050, 25);
            btnVoltar.Size = new System.Drawing.Size(120, 38);
            btnVoltar.Name = "btnVoltar";
            btnVoltar.Text = "Voltar";
            btnVoltar.Anchor =
                System.Windows.Forms.AnchorStyles.Top |
                System.Windows.Forms.AnchorStyles.Right;
            btnVoltar.Click += new System.EventHandler(btnVoltar_Click);

            pnlTopo.Controls.Add(lblTitulo);
            pnlTopo.Controls.Add(lblSubtitulo);
            pnlTopo.Controls.Add(btnVoltar);

            // PAINEL DE CADASTRO
            pnlFormulario.BackColor = System.Drawing.Color.White;
            pnlFormulario.Dock = System.Windows.Forms.DockStyle.Top;
            pnlFormulario.Height = 360;
            pnlFormulario.Name = "pnlFormulario";

            // LINHA 1
            CriarLabel(lblNome, "Nome completo", 28, 15);
            CriarTextBox(txtNome, 28, 35, 390);

            CriarLabel(lblCPF, "CPF", 435, 15);
            CriarTextBox(txtCPF, 435, 35, 150);

            CriarLabel(lblNascimento, "Data de nascimento", 600, 15);
            dtpNascimento.Format =
                System.Windows.Forms.DateTimePickerFormat.Custom;
            dtpNascimento.CustomFormat = "dd/MM/yyyy";
            dtpNascimento.ShowCheckBox = true;
            dtpNascimento.Checked = false;
            dtpNascimento.Location = new System.Drawing.Point(600, 35);
            dtpNascimento.Size = new System.Drawing.Size(175, 27);
            dtpNascimento.Name = "dtpNascimento";

            CriarLabel(lblTelefone, "Telefone", 790, 15);
            CriarTextBox(txtTelefone, 790, 35, 220);

            // LINHA 2
            CriarLabel(lblEmail, "E-mail", 28, 78);
            CriarTextBox(txtEmail, 28, 98, 310);

            CriarLabel(lblCEP, "CEP", 355, 78);
            CriarTextBox(txtCEP, 355, 98, 110);

            CriarLabel(lblLogradouro, "Logradouro", 482, 78);
            CriarTextBox(txtLogradouro, 482, 98, 528);

            // LINHA 3
            CriarLabel(lblNumero, "Número", 28, 141);
            CriarTextBox(txtNumero, 28, 161, 90);

            CriarLabel(lblComplemento, "Complemento", 135, 141);
            CriarTextBox(txtComplemento, 135, 161, 180);

            CriarLabel(lblBairro, "Bairro", 332, 141);
            CriarTextBox(txtBairro, 332, 161, 180);

            CriarLabel(lblCidade, "Cidade", 529, 141);
            CriarTextBox(txtCidade, 529, 161, 250);

            CriarLabel(lblUF, "UF", 796, 141);
            CriarTextBox(txtUF, 796, 161, 55);

            // OBSERVAÇÕES
            CriarLabel(lblObservacoes, "Observações", 28, 204);

            txtObservacoes.Location = new System.Drawing.Point(28, 225);
            txtObservacoes.Size = new System.Drawing.Size(982, 55);
            txtObservacoes.Multiline = true;
            txtObservacoes.ScrollBars =
                System.Windows.Forms.ScrollBars.Vertical;
            txtObservacoes.Name = "txtObservacoes";
            txtObservacoes.Anchor =
                System.Windows.Forms.AnchorStyles.Top |
                System.Windows.Forms.AnchorStyles.Left |
                System.Windows.Forms.AnchorStyles.Right;

            // BOTÕES
            pnlBotoes.Location = new System.Drawing.Point(28, 295);
            pnlBotoes.Size = new System.Drawing.Size(800, 42);
            pnlBotoes.Name = "pnlBotoes";
            pnlBotoes.FlowDirection =
                System.Windows.Forms.FlowDirection.LeftToRight;
            pnlBotoes.WrapContents = false;

            ConfigurarBotao(btnNovo, "Novo / Limpar",
                System.Drawing.Color.FromArgb(230, 238, 234),
                System.Drawing.Color.FromArgb(21, 94, 72), 125);
            btnNovo.Name = "btnNovo";
            btnNovo.Click += new System.EventHandler(btnNovo_Click);

            ConfigurarBotao(btnSalvar, "Salvar",
                System.Drawing.Color.FromArgb(21, 94, 72),
                System.Drawing.Color.White, 110);
            btnSalvar.Name = "btnSalvar";
            btnSalvar.Click += new System.EventHandler(btnSalvar_Click);

            ConfigurarBotao(btnExcluir, "Excluir",
                System.Drawing.Color.FromArgb(180, 55, 55),
                System.Drawing.Color.White, 110);
            btnExcluir.Name = "btnExcluir";
            btnExcluir.Click += new System.EventHandler(btnExcluir_Click);

            pnlBotoes.Controls.Add(btnNovo);
            pnlBotoes.Controls.Add(btnSalvar);
            pnlBotoes.Controls.Add(btnExcluir);

            pnlFormulario.Controls.Add(lblNome);
            pnlFormulario.Controls.Add(txtNome);
            pnlFormulario.Controls.Add(lblCPF);
            pnlFormulario.Controls.Add(txtCPF);
            pnlFormulario.Controls.Add(lblNascimento);
            pnlFormulario.Controls.Add(dtpNascimento);
            pnlFormulario.Controls.Add(lblTelefone);
            pnlFormulario.Controls.Add(txtTelefone);

            pnlFormulario.Controls.Add(lblEmail);
            pnlFormulario.Controls.Add(txtEmail);
            pnlFormulario.Controls.Add(lblCEP);
            pnlFormulario.Controls.Add(txtCEP);
            pnlFormulario.Controls.Add(lblLogradouro);
            pnlFormulario.Controls.Add(txtLogradouro);

            pnlFormulario.Controls.Add(lblNumero);
            pnlFormulario.Controls.Add(txtNumero);
            pnlFormulario.Controls.Add(lblComplemento);
            pnlFormulario.Controls.Add(txtComplemento);
            pnlFormulario.Controls.Add(lblBairro);
            pnlFormulario.Controls.Add(txtBairro);
            pnlFormulario.Controls.Add(lblCidade);
            pnlFormulario.Controls.Add(txtCidade);
            pnlFormulario.Controls.Add(lblUF);
            pnlFormulario.Controls.Add(txtUF);

            pnlFormulario.Controls.Add(lblObservacoes);
            pnlFormulario.Controls.Add(txtObservacoes);
            pnlFormulario.Controls.Add(pnlBotoes);

            // LISTA DE PACIENTES
            pnlLista.BackColor = System.Drawing.Color.White;
            pnlLista.Dock = System.Windows.Forms.DockStyle.Fill;
            pnlLista.Name = "pnlLista";

            lblLista.AutoSize = true;
            lblLista.Font = new System.Drawing.Font(
                "Segoe UI", 13F, System.Drawing.FontStyle.Bold);
            lblLista.ForeColor = System.Drawing.Color.FromArgb(21, 94, 72);
            lblLista.Location = new System.Drawing.Point(28, 12);
            lblLista.Name = "lblLista";
            lblLista.Text = "Pacientes cadastrados";

            // PESQUISA
            pnlPesquisa.Location = new System.Drawing.Point(28, 48);
            pnlPesquisa.Size = new System.Drawing.Size(700, 38);
            pnlPesquisa.Name = "pnlPesquisa";
            pnlPesquisa.Anchor =
                System.Windows.Forms.AnchorStyles.Top |
                System.Windows.Forms.AnchorStyles.Left |
                System.Windows.Forms.AnchorStyles.Right;

            txtPesquisa.Location = new System.Drawing.Point(0, 5);
            txtPesquisa.Size = new System.Drawing.Size(350, 27);
            txtPesquisa.Name = "txtPesquisa";
            txtPesquisa.PlaceholderText = "Pesquisar por nome ou CPF";
            txtPesquisa.Anchor =
                System.Windows.Forms.AnchorStyles.Top |
                System.Windows.Forms.AnchorStyles.Left |
                System.Windows.Forms.AnchorStyles.Right;
            txtPesquisa.KeyDown +=
                new System.Windows.Forms.KeyEventHandler(txtPesquisa_KeyDown);

            ConfigurarBotao(btnPesquisar, "Pesquisar",
                System.Drawing.Color.FromArgb(21, 94, 72),
                System.Drawing.Color.White, 120);
            btnPesquisar.Location = new System.Drawing.Point(360, 2);
            btnPesquisar.Size = new System.Drawing.Size(120, 32);
            btnPesquisar.Name = "btnPesquisar";
            btnPesquisar.Anchor =
                System.Windows.Forms.AnchorStyles.Top |
                System.Windows.Forms.AnchorStyles.Right;
            btnPesquisar.Click +=
                new System.EventHandler(btnPesquisar_Click);

            pnlPesquisa.Controls.Add(txtPesquisa);
            pnlPesquisa.Controls.Add(btnPesquisar);

            lblTotalPacientes.AutoSize = true;
            lblTotalPacientes.Font = new System.Drawing.Font("Segoe UI", 9F);
            lblTotalPacientes.ForeColor =
                System.Drawing.Color.FromArgb(80, 90, 85);
            lblTotalPacientes.Location = new System.Drawing.Point(850, 55);
            lblTotalPacientes.Name = "lblTotalPacientes";
            lblTotalPacientes.Text = "Pacientes encontrados: 0";
            lblTotalPacientes.Anchor =
                System.Windows.Forms.AnchorStyles.Top |
                System.Windows.Forms.AnchorStyles.Right;

            // TABELA
            dgvPacientes.BackgroundColor = System.Drawing.Color.White;
            dgvPacientes.BorderStyle =
                System.Windows.Forms.BorderStyle.None;
            dgvPacientes.CellBorderStyle =
                System.Windows.Forms.DataGridViewCellBorderStyle.SingleHorizontal;
            dgvPacientes.ColumnHeadersBorderStyle =
                System.Windows.Forms.DataGridViewHeaderBorderStyle.None;
            dgvPacientes.ColumnHeadersHeight = 40;
            dgvPacientes.ColumnHeadersHeightSizeMode =
                System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvPacientes.EnableHeadersVisualStyles = false;

            dgvPacientes.ColumnHeadersDefaultCellStyle.BackColor =
                System.Drawing.Color.FromArgb(21, 94, 72);
            dgvPacientes.ColumnHeadersDefaultCellStyle.ForeColor =
                System.Drawing.Color.White;
            dgvPacientes.ColumnHeadersDefaultCellStyle.Font =
                new System.Drawing.Font(
                    "Segoe UI", 9F, System.Drawing.FontStyle.Bold);

            dgvPacientes.DefaultCellStyle.Font =
                new System.Drawing.Font("Segoe UI", 9F);
            dgvPacientes.DefaultCellStyle.ForeColor =
                System.Drawing.Color.FromArgb(45, 55, 50);
            dgvPacientes.DefaultCellStyle.SelectionBackColor =
                System.Drawing.Color.FromArgb(21, 94, 72);
            dgvPacientes.DefaultCellStyle.SelectionForeColor =
                System.Drawing.Color.White;

            dgvPacientes.RowTemplate.Height = 34;
            dgvPacientes.Location = new System.Drawing.Point(28, 92);
            dgvPacientes.Size = new System.Drawing.Size(982, 260);
            dgvPacientes.Name = "dgvPacientes";
            dgvPacientes.Anchor =
                System.Windows.Forms.AnchorStyles.Top |
                System.Windows.Forms.AnchorStyles.Bottom |
                System.Windows.Forms.AnchorStyles.Left |
                System.Windows.Forms.AnchorStyles.Right;

            dgvPacientes.ReadOnly = true;
            dgvPacientes.AllowUserToAddRows = false;
            dgvPacientes.AllowUserToDeleteRows = false;
            dgvPacientes.MultiSelect = false;
            dgvPacientes.SelectionMode =
                System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            dgvPacientes.AutoSizeColumnsMode =
                System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            dgvPacientes.RowHeadersVisible = false;
            dgvPacientes.CellClick +=
                new System.Windows.Forms.DataGridViewCellEventHandler(
                    dgvPacientes_CellClick);

            pnlLista.Controls.Add(lblLista);
            pnlLista.Controls.Add(pnlPesquisa);
            pnlLista.Controls.Add(lblTotalPacientes);
            pnlLista.Controls.Add(dgvPacientes);

            // ORDEM DOS PAINÉIS
            Controls.Add(pnlLista);
            Controls.Add(pnlFormulario);
            Controls.Add(pnlTopo);

            pnlTopo.ResumeLayout(false);
            pnlTopo.PerformLayout();
            pnlFormulario.ResumeLayout(false);
            pnlFormulario.PerformLayout();
            pnlBotoes.ResumeLayout(false);
            pnlLista.ResumeLayout(false);
            pnlLista.PerformLayout();
            pnlPesquisa.ResumeLayout(false);
            pnlPesquisa.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)dgvPacientes).EndInit();
            ResumeLayout(false);
        }

        private void CriarLabel(
            System.Windows.Forms.Label label,
            string texto,
            int x,
            int y)
        {
            label.AutoSize = true;
            label.Location = new System.Drawing.Point(x, y);
            label.Text = texto;
        }

        private void CriarTextBox(
            System.Windows.Forms.TextBox textBox,
            int x,
            int y,
            int largura)
        {
            textBox.Location = new System.Drawing.Point(x, y);
            textBox.Size = new System.Drawing.Size(largura, 27);
        }

        private void ConfigurarBotao(
            System.Windows.Forms.Button botao,
            string texto,
            System.Drawing.Color fundo,
            System.Drawing.Color textoCor,
            int largura)
        {
            botao.BackColor = fundo;
            botao.ForeColor = textoCor;
            botao.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            botao.FlatAppearance.BorderSize = 0;
            botao.Font = new System.Drawing.Font("Segoe UI", 9F);
            botao.Size = new System.Drawing.Size(largura, 36);
            botao.Margin = new System.Windows.Forms.Padding(0, 0, 10, 0);
            botao.Text = texto;
            botao.UseVisualStyleBackColor = false;
            botao.Cursor = System.Windows.Forms.Cursors.Hand;
        }

        private System.Windows.Forms.Panel pnlTopo;
        private System.Windows.Forms.Label lblTitulo;
        private System.Windows.Forms.Label lblSubtitulo;
        private System.Windows.Forms.Button btnVoltar;

        private System.Windows.Forms.Panel pnlFormulario;
        private System.Windows.Forms.Label lblNome;
        private System.Windows.Forms.TextBox txtNome;
        private System.Windows.Forms.Label lblCPF;
        private System.Windows.Forms.TextBox txtCPF;
        private System.Windows.Forms.Label lblNascimento;
        private System.Windows.Forms.DateTimePicker dtpNascimento;
        private System.Windows.Forms.Label lblTelefone;
        private System.Windows.Forms.TextBox txtTelefone;

        private System.Windows.Forms.Label lblEmail;
        private System.Windows.Forms.TextBox txtEmail;
        private System.Windows.Forms.Label lblCEP;
        private System.Windows.Forms.TextBox txtCEP;
        private System.Windows.Forms.Label lblLogradouro;
        private System.Windows.Forms.TextBox txtLogradouro;

        private System.Windows.Forms.Label lblNumero;
        private System.Windows.Forms.TextBox txtNumero;
        private System.Windows.Forms.Label lblComplemento;
        private System.Windows.Forms.TextBox txtComplemento;
        private System.Windows.Forms.Label lblBairro;
        private System.Windows.Forms.TextBox txtBairro;
        private System.Windows.Forms.Label lblCidade;
        private System.Windows.Forms.TextBox txtCidade;
        private System.Windows.Forms.Label lblUF;
        private System.Windows.Forms.TextBox txtUF;

        private System.Windows.Forms.Label lblObservacoes;
        private System.Windows.Forms.TextBox txtObservacoes;

        private System.Windows.Forms.FlowLayoutPanel pnlBotoes;
        private System.Windows.Forms.Button btnNovo;
        private System.Windows.Forms.Button btnSalvar;
        private System.Windows.Forms.Button btnExcluir;

        private System.Windows.Forms.Panel pnlLista;
        private System.Windows.Forms.Label lblLista;
        private System.Windows.Forms.Panel pnlPesquisa;
        private System.Windows.Forms.TextBox txtPesquisa;
        private System.Windows.Forms.Button btnPesquisar;
        private System.Windows.Forms.Label lblTotalPacientes;
        private System.Windows.Forms.DataGridView dgvPacientes;
    }
}
