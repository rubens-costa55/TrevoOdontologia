
namespace TrevoOdontologia.Forms
{
    partial class FrmAgendamentos
    {
        private System.ComponentModel.IContainer components = null!;

        private System.Windows.Forms.Label lblTituloFormulario = null!;
        private System.Windows.Forms.Label lblTotal = null!;
        private System.Windows.Forms.PictureBox picLogo = null!;
        private System.Windows.Forms.ComboBox cboPaciente = null!;
        private System.Windows.Forms.ComboBox cboHorario = null!;
        private System.Windows.Forms.ComboBox cboDuracao = null!;
        private System.Windows.Forms.ComboBox cboStatus = null!;
        private System.Windows.Forms.ComboBox cboFiltroStatus = null!;
        private System.Windows.Forms.DateTimePicker dtpData = null!;
        private System.Windows.Forms.DateTimePicker dtpFiltroData = null!;
        private System.Windows.Forms.CheckBox chkTodasDatas = null!;
        private System.Windows.Forms.TextBox txtProcedimento = null!;
        private System.Windows.Forms.TextBox txtProfissional = null!;
        private System.Windows.Forms.TextBox txtObservacoes = null!;
        private System.Windows.Forms.TextBox txtPesquisa = null!;
        private System.Windows.Forms.DataGridView dgvConsultas = null!;
        private System.Windows.Forms.Button btnSalvar = null!;
        private System.Windows.Forms.Button btnNovo = null!;
        private System.Windows.Forms.Button btnAtualizar = null!;
        private System.Windows.Forms.Button btnCancelarConsulta = null!;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.lblTituloFormulario = new System.Windows.Forms.Label();
            this.lblTotal = new System.Windows.Forms.Label();
            this.picLogo = new System.Windows.Forms.PictureBox();
            this.cboPaciente = new System.Windows.Forms.ComboBox();
            this.cboHorario = new System.Windows.Forms.ComboBox();
            this.cboDuracao = new System.Windows.Forms.ComboBox();
            this.cboStatus = new System.Windows.Forms.ComboBox();
            this.cboFiltroStatus = new System.Windows.Forms.ComboBox();
            this.dtpData = new System.Windows.Forms.DateTimePicker();
            this.dtpFiltroData = new System.Windows.Forms.DateTimePicker();
            this.chkTodasDatas = new System.Windows.Forms.CheckBox();
            this.txtProcedimento = new System.Windows.Forms.TextBox();
            this.txtProfissional = new System.Windows.Forms.TextBox();
            this.txtObservacoes = new System.Windows.Forms.TextBox();
            this.txtPesquisa = new System.Windows.Forms.TextBox();
            this.dgvConsultas = new System.Windows.Forms.DataGridView();
            this.btnSalvar = new System.Windows.Forms.Button();
            this.btnNovo = new System.Windows.Forms.Button();
            this.btnAtualizar = new System.Windows.Forms.Button();
            this.btnCancelarConsulta = new System.Windows.Forms.Button();

            ((System.ComponentModel.ISupportInitialize)(this.picLogo)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvConsultas)).BeginInit();
            this.SuspendLayout();

            this.Text = "Trevo Odontologia - Agendamento de consultas";
            this.BackColor = System.Drawing.Color.FromArgb(247, 249, 247);
            this.ClientSize = new System.Drawing.Size(1150, 720);
            this.MinimumSize = new System.Drawing.Size(950, 650);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;

            // Logo provisória
            this.picLogo.Location = new System.Drawing.Point(20, 15);
            this.picLogo.Size = new System.Drawing.Size(55, 55);
            this.picLogo.BackColor = System.Drawing.Color.FromArgb(232, 245, 239);
            this.picLogo.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picLogo.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;

            this.lblTituloFormulario.Text = "Agendamento de consultas";
            this.lblTituloFormulario.Location = new System.Drawing.Point(90, 25);
            this.lblTituloFormulario.AutoSize = true;
            this.lblTituloFormulario.Font = new System.Drawing.Font("Segoe UI", 18F, System.Drawing.FontStyle.Bold);
            this.lblTituloFormulario.ForeColor = System.Drawing.Color.FromArgb(21, 94, 72);

            AdicionarLabel("Paciente", 20, 85);
            AdicionarLabel("Data", 390, 85);
            AdicionarLabel("Horário", 560, 85);
            AdicionarLabel("Duração", 700, 85);
            AdicionarLabel("Procedimento", 20, 145);
            AdicionarLabel("Profissional", 390, 145);
            AdicionarLabel("Status", 700, 145);
            AdicionarLabel("Observações", 20, 205);

            ConfigurarCombo(this.cboPaciente, 20, 107, 350);
            ConfigurarCombo(this.cboHorario, 560, 107, 120);
            ConfigurarCombo(this.cboDuracao, 700, 107, 130);
            ConfigurarCombo(this.cboStatus, 700, 167, 180);

            this.cboDuracao.Items.AddRange(new object[] {
                "15 minutos", "30 minutos", "45 minutos",
                "60 minutos", "90 minutos", "120 minutos"
            });
            this.cboStatus.Items.AddRange(new object[] {
                "Agendada", "Confirmada", "Concluída", "Cancelada"
            });

            this.dtpData.Location = new System.Drawing.Point(390, 107);
            this.dtpData.Size = new System.Drawing.Size(150, 25);
            this.dtpData.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpData.CustomFormat = "dd/MM/yyyy";
            this.dtpData.MinDate = System.DateTime.Today;

            this.txtProcedimento.Location = new System.Drawing.Point(20, 167);
            this.txtProcedimento.Size = new System.Drawing.Size(350, 25);

            this.txtProfissional.Location = new System.Drawing.Point(390, 167);
            this.txtProfissional.Size = new System.Drawing.Size(290, 25);

            this.txtObservacoes.Location = new System.Drawing.Point(20, 227);
            this.txtObservacoes.Size = new System.Drawing.Size(500, 55);
            this.txtObservacoes.Multiline = true;
            this.txtObservacoes.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;

            ConfigurarBotao(this.btnSalvar, "Salvar consulta", 550, 235, 145);
            ConfigurarBotao(this.btnNovo, "Nova / Limpar", 705, 235, 130);
            this.btnSalvar.Click += BtnSalvar_Click;
            this.btnNovo.Click += BtnNovo_Click;

            this.txtPesquisa.Location = new System.Drawing.Point(20, 305);
            this.txtPesquisa.Size = new System.Drawing.Size(245, 25);
            this.txtPesquisa.PlaceholderText = "Pesquisar paciente/procedimento";
            this.txtPesquisa.TextChanged += FiltrosAlterados;

            this.dtpFiltroData.Location = new System.Drawing.Point(275, 305);
            this.dtpFiltroData.Size = new System.Drawing.Size(125, 25);
            this.dtpFiltroData.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
            this.dtpFiltroData.CustomFormat = "dd/MM/yyyy";
            this.dtpFiltroData.ValueChanged += FiltrosAlterados;

            this.chkTodasDatas.Text = "Todas as datas";
            this.chkTodasDatas.Location = new System.Drawing.Point(410, 308);
            this.chkTodasDatas.AutoSize = true;
            this.chkTodasDatas.CheckedChanged += FiltrosAlterados;

            ConfigurarCombo(this.cboFiltroStatus, 540, 305, 145);
            this.cboFiltroStatus.Items.AddRange(new object[] {
                "Todos", "Agendada", "Confirmada", "Concluída", "Cancelada"
            });
            this.cboFiltroStatus.SelectedIndex = 0;
            this.cboFiltroStatus.SelectedIndexChanged += FiltrosAlterados;

            ConfigurarBotao(this.btnAtualizar, "Atualizar", 700, 300, 110);
            ConfigurarBotao(this.btnCancelarConsulta, "Cancelar consulta", 820, 300, 155);
            this.btnAtualizar.Click += BtnAtualizar_Click;
            this.btnCancelarConsulta.Click += BtnCancelar_Click;

            this.lblTotal.Location = new System.Drawing.Point(20, 340);
            this.lblTotal.AutoSize = true;
            this.lblTotal.ForeColor = System.Drawing.Color.FromArgb(21, 94, 72);
            this.lblTotal.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);

            this.dgvConsultas.Location = new System.Drawing.Point(20, 365);
            this.dgvConsultas.Size = new System.Drawing.Size(1090, 325);
            this.dgvConsultas.Anchor =
                System.Windows.Forms.AnchorStyles.Top |
                System.Windows.Forms.AnchorStyles.Bottom |
                System.Windows.Forms.AnchorStyles.Left |
                System.Windows.Forms.AnchorStyles.Right;

            this.Controls.Add(this.picLogo);
            this.Controls.Add(this.lblTituloFormulario);
            this.Controls.Add(this.cboPaciente);
            this.Controls.Add(this.cboHorario);
            this.Controls.Add(this.cboDuracao);
            this.Controls.Add(this.cboStatus);
            this.Controls.Add(this.dtpData);
            this.Controls.Add(this.txtProcedimento);
            this.Controls.Add(this.txtProfissional);
            this.Controls.Add(this.txtObservacoes);
            this.Controls.Add(this.btnSalvar);
            this.Controls.Add(this.btnNovo);
            this.Controls.Add(this.txtPesquisa);
            this.Controls.Add(this.dtpFiltroData);
            this.Controls.Add(this.chkTodasDatas);
            this.Controls.Add(this.cboFiltroStatus);
            this.Controls.Add(this.btnAtualizar);
            this.Controls.Add(this.btnCancelarConsulta);
            this.Controls.Add(this.lblTotal);
            this.Controls.Add(this.dgvConsultas);

            ((System.ComponentModel.ISupportInitialize)(this.picLogo)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dgvConsultas)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private void AdicionarLabel(string texto, int x, int y)
        {
            var label = new System.Windows.Forms.Label
            {
                Text = texto,
                Location = new System.Drawing.Point(x, y),
                AutoSize = true,
                ForeColor = System.Drawing.Color.FromArgb(45, 55, 50),
                Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold)
            };

            this.Controls.Add(label);
            label.BringToFront();
        }

        private void ConfigurarCombo(
            System.Windows.Forms.ComboBox combo, int x, int y, int largura)
        {
            combo.Location = new System.Drawing.Point(x, y);
            combo.Size = new System.Drawing.Size(largura, 25);
            combo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            combo.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
        }

        private void ConfigurarBotao(
            System.Windows.Forms.Button botao,
            string texto, int x, int y, int largura)
        {
            botao.Text = texto;
            botao.Location = new System.Drawing.Point(x, y);
            botao.Size = new System.Drawing.Size(largura, 36);
            botao.BackColor = System.Drawing.Color.FromArgb(21, 94, 72);
            botao.ForeColor = System.Drawing.Color.White;
            botao.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            botao.FlatAppearance.BorderSize = 0;
            botao.Cursor = System.Windows.Forms.Cursors.Hand;
        }
    }
}
