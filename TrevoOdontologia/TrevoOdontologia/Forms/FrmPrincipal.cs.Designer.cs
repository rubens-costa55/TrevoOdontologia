
namespace TrevoOdontologia.Forms
{
    partial class FrmPrincipal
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
            pnlMenu = new System.Windows.Forms.Panel();
            lblNomeClinica = new System.Windows.Forms.Label();
            lblSubtituloMarca = new System.Windows.Forms.Label();
            btnDashboard = new System.Windows.Forms.Button();
            btnAgendamentos = new System.Windows.Forms.Button();
            btnPacientes = new System.Windows.Forms.Button();
            btnProntuarios = new System.Windows.Forms.Button();
            btnOdontograma = new System.Windows.Forms.Button();
            btnFinanceiro = new System.Windows.Forms.Button();
            btnConfiguracoes = new System.Windows.Forms.Button();
            lblUsuarioLogado = new System.Windows.Forms.Label();
            btnSair = new System.Windows.Forms.Button();

            pnlCabecalho = new System.Windows.Forms.Panel();
            lblTituloPagina = new System.Windows.Forms.Label();
            lblData = new System.Windows.Forms.Label();

            pnlConteudo = new System.Windows.Forms.Panel();
            lblBoasVindas = new System.Windows.Forms.Label();
            lblDescricaoDashboard = new System.Windows.Forms.Label();

            pnlIndicadorAgendamentos = new System.Windows.Forms.Panel();
            lblAgendamentos = new System.Windows.Forms.Label();
            lblValorAgendamentos = new System.Windows.Forms.Label();

            pnlIndicadorPacientes = new System.Windows.Forms.Panel();
            lblPacientes = new System.Windows.Forms.Label();
            lblValorPacientes = new System.Windows.Forms.Label();

            pnlIndicadorFinanceiro = new System.Windows.Forms.Panel();
            lblFinanceiro = new System.Windows.Forms.Label();
            lblValorFinanceiro = new System.Windows.Forms.Label();

            lblMensagemInicial = new System.Windows.Forms.Label();

            pnlMenu.SuspendLayout();
            pnlCabecalho.SuspendLayout();
            pnlConteudo.SuspendLayout();
            pnlIndicadorAgendamentos.SuspendLayout();
            pnlIndicadorPacientes.SuspendLayout();
            pnlIndicadorFinanceiro.SuspendLayout();
            SuspendLayout();

            // Formulário principal
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            BackColor = System.Drawing.Color.FromArgb(244, 248, 246);
            ClientSize = new System.Drawing.Size(1100, 720);
            MinimumSize = new System.Drawing.Size(900, 650);
            Name = "FrmPrincipal";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = "Trevo Odontologia";

            // Menu lateral
            pnlMenu.BackColor = System.Drawing.Color.FromArgb(21, 94, 72);
            pnlMenu.Dock = System.Windows.Forms.DockStyle.Left;
            pnlMenu.Name = "pnlMenu";
            pnlMenu.Size = new System.Drawing.Size(207, 720);
            pnlMenu.Controls.Add(btnSair);
            pnlMenu.Controls.Add(lblUsuarioLogado);
            pnlMenu.Controls.Add(btnConfiguracoes);
            pnlMenu.Controls.Add(btnFinanceiro);
            pnlMenu.Controls.Add(btnOdontograma);
            pnlMenu.Controls.Add(btnProntuarios);
            pnlMenu.Controls.Add(btnPacientes);
            pnlMenu.Controls.Add(btnAgendamentos);
            pnlMenu.Controls.Add(btnDashboard);
            pnlMenu.Controls.Add(lblSubtituloMarca);
            pnlMenu.Controls.Add(lblNomeClinica);

            lblNomeClinica.Dock = System.Windows.Forms.DockStyle.Top;
            lblNomeClinica.Font = new System.Drawing.Font(
                "Segoe UI", 15F, System.Drawing.FontStyle.Bold);
            lblNomeClinica.ForeColor = System.Drawing.Color.White;
            lblNomeClinica.Location = new System.Drawing.Point(0, 0);
            lblNomeClinica.Name = "lblNomeClinica";
            lblNomeClinica.Padding = new System.Windows.Forms.Padding(15, 15, 0, 0);
            lblNomeClinica.Size = new System.Drawing.Size(207, 75);
            lblNomeClinica.Text = "Trevo Odontologia";

            lblSubtituloMarca.Dock = System.Windows.Forms.DockStyle.Top;
            lblSubtituloMarca.Font = new System.Drawing.Font("Segoe UI", 9F);
            lblSubtituloMarca.ForeColor = System.Drawing.Color.White;
            lblSubtituloMarca.Location = new System.Drawing.Point(0, 75);
            lblSubtituloMarca.Name = "lblSubtituloMarca";
            lblSubtituloMarca.Padding = new System.Windows.Forms.Padding(15, 0, 0, 0);
            lblSubtituloMarca.Size = new System.Drawing.Size(207, 80);
            lblSubtituloMarca.Text = "GESTÃO ODONTOLÓGICA";

            ConfigurarBotaoMenu(btnDashboard, "Dashboard", 2);
            btnDashboard.Click += btnDashboard_Click;

            ConfigurarBotaoMenu(btnAgendamentos, "Agendamentos", 3);
            btnAgendamentos.Click += btnAgendamentos_Click;

            ConfigurarBotaoMenu(btnPacientes, "Pacientes", 4);
            btnPacientes.Click += btnPacientes_Click;

            ConfigurarBotaoMenu(btnProntuarios, "Prontuários", 5);
            btnProntuarios.Click += btnProntuarios_Click;

            ConfigurarBotaoMenu(btnOdontograma, "Odontograma", 6);
            btnOdontograma.Click += btnOdontograma_Click;

            ConfigurarBotaoMenu(btnFinanceiro, "Financeiro", 7);
            btnFinanceiro.Click += btnFinanceiro_Click;

            ConfigurarBotaoMenu(btnConfiguracoes, "Configurações", 8);
            btnConfiguracoes.Click += btnConfiguracoes_Click;

            btnDashboard.BackColor = System.Drawing.Color.FromArgb(40, 125, 96);

            lblUsuarioLogado.Dock = System.Windows.Forms.DockStyle.Bottom;
            lblUsuarioLogado.Font = new System.Drawing.Font("Segoe UI", 9F);
            lblUsuarioLogado.ForeColor = System.Drawing.Color.White;
            lblUsuarioLogado.Location = new System.Drawing.Point(0, 623);
            lblUsuarioLogado.Name = "lblUsuarioLogado";
            lblUsuarioLogado.Size = new System.Drawing.Size(207, 37);
            lblUsuarioLogado.Text = "Usuário: Administrador";
            lblUsuarioLogado.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;

            btnSair.BackColor = System.Drawing.Color.FromArgb(21, 94, 72);
            btnSair.Cursor = System.Windows.Forms.Cursors.Hand;
            btnSair.Dock = System.Windows.Forms.DockStyle.Bottom;
            btnSair.FlatAppearance.BorderSize = 0;
            btnSair.FlatAppearance.MouseOverBackColor =
                System.Drawing.Color.FromArgb(150, 55, 55);
            btnSair.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            btnSair.Font = new System.Drawing.Font("Segoe UI", 10F);
            btnSair.ForeColor = System.Drawing.Color.White;
            btnSair.Location = new System.Drawing.Point(0, 660);
            btnSair.Name = "btnSair";
            btnSair.Padding = new System.Windows.Forms.Padding(15, 0, 0, 0);
            btnSair.Size = new System.Drawing.Size(207, 60);
            btnSair.Text = "Sair";
            btnSair.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            btnSair.UseVisualStyleBackColor = false;
            btnSair.Click += btnSair_Click;

            // Cabeçalho
            pnlCabecalho.BackColor = System.Drawing.Color.White;
            pnlCabecalho.Dock = System.Windows.Forms.DockStyle.Top;
            pnlCabecalho.Name = "pnlCabecalho";
            pnlCabecalho.Size = new System.Drawing.Size(893, 73);
            pnlCabecalho.Padding = new System.Windows.Forms.Padding(30, 0, 25, 0);
            pnlCabecalho.Controls.Add(lblData);
            pnlCabecalho.Controls.Add(lblTituloPagina);

            lblTituloPagina.Dock = System.Windows.Forms.DockStyle.Left;
            lblTituloPagina.Font = new System.Drawing.Font(
                "Segoe UI", 18F, System.Drawing.FontStyle.Bold);
            lblTituloPagina.ForeColor = System.Drawing.Color.FromArgb(35, 65, 55);
            lblTituloPagina.Location = new System.Drawing.Point(30, 0);
            lblTituloPagina.Name = "lblTituloPagina";
            lblTituloPagina.Size = new System.Drawing.Size(300, 73);
            lblTituloPagina.Text = "Dashboard";
            lblTituloPagina.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            lblData.Dock = System.Windows.Forms.DockStyle.Right;
            lblData.Font = new System.Drawing.Font("Segoe UI", 9F);
            lblData.ForeColor = System.Drawing.Color.Gray;
            lblData.Name = "lblData";
            lblData.Size = new System.Drawing.Size(120, 73);
            lblData.Text = "00/00/0000";
            lblData.TextAlign = System.Drawing.ContentAlignment.MiddleRight;

            // Conteúdo principal
            pnlConteudo.BackColor = System.Drawing.Color.FromArgb(244, 248, 246);
            pnlConteudo.Dock = System.Windows.Forms.DockStyle.Fill;
            pnlConteudo.Name = "pnlConteudo";
            pnlConteudo.Padding = new System.Windows.Forms.Padding(25);
            pnlConteudo.Controls.Add(lblMensagemInicial);
            pnlConteudo.Controls.Add(pnlIndicadorFinanceiro);
            pnlConteudo.Controls.Add(pnlIndicadorPacientes);
            pnlConteudo.Controls.Add(pnlIndicadorAgendamentos);
            pnlConteudo.Controls.Add(lblDescricaoDashboard);
            pnlConteudo.Controls.Add(lblBoasVindas);

            lblBoasVindas.Font = new System.Drawing.Font(
                "Segoe UI", 16F, System.Drawing.FontStyle.Bold);
            lblBoasVindas.ForeColor = System.Drawing.Color.FromArgb(21, 94, 72);
            lblBoasVindas.Location = new System.Drawing.Point(25, 20);
            lblBoasVindas.Name = "lblBoasVindas";
            lblBoasVindas.Size = new System.Drawing.Size(820, 40);
            lblBoasVindas.Text = "Bem-vindo ao Trevo Odontologia!";

            lblDescricaoDashboard.Font = new System.Drawing.Font("Segoe UI", 9F);
            lblDescricaoDashboard.ForeColor = System.Drawing.Color.Gray;
            lblDescricaoDashboard.Location = new System.Drawing.Point(28, 62);
            lblDescricaoDashboard.Name = "lblDescricaoDashboard";
            lblDescricaoDashboard.Size = new System.Drawing.Size(820, 30);
            lblDescricaoDashboard.Text =
                "Acompanhe as informações e gerencie seu consultório.";

            // Cartão de agendamentos
            ConfigurarPainelIndicador(
                pnlIndicadorAgendamentos, 25, 112, 250, 112);

            pnlIndicadorAgendamentos.Controls.Add(lblValorAgendamentos);
            pnlIndicadorAgendamentos.Controls.Add(lblAgendamentos);

            ConfigurarTituloIndicador(
                lblAgendamentos, "Agendamentos de hoje", 150);

            ConfigurarValorIndicador(lblValorAgendamentos);

            // Cartão de pacientes
            ConfigurarPainelIndicador(
                pnlIndicadorPacientes, 287, 112, 250, 112);

            pnlIndicadorPacientes.Controls.Add(lblValorPacientes);
            pnlIndicadorPacientes.Controls.Add(lblPacientes);

            ConfigurarTituloIndicador(
                lblPacientes, "Pacientes cadastrados", 220);

            ConfigurarValorIndicador(lblValorPacientes);

            // Cartão financeiro
            ConfigurarPainelIndicador(
                pnlIndicadorFinanceiro, 549, 112, 250, 112);

            pnlIndicadorFinanceiro.Controls.Add(lblValorFinanceiro);
            pnlIndicadorFinanceiro.Controls.Add(lblFinanceiro);

            ConfigurarTituloIndicador(
                lblFinanceiro, "Resumo financeiro", 150);

            ConfigurarValorIndicador(lblValorFinanceiro);

            // Mensagem informativa
            lblMensagemInicial.BackColor = System.Drawing.Color.White;
            lblMensagemInicial.Font = new System.Drawing.Font("Segoe UI", 9F);
            lblMensagemInicial.ForeColor = System.Drawing.Color.FromArgb(75, 90, 85);
            lblMensagemInicial.Location = new System.Drawing.Point(25, 242);
            lblMensagemInicial.Name = "lblMensagemInicial";
            lblMensagemInicial.Padding = new System.Windows.Forms.Padding(15);
            lblMensagemInicial.Size = new System.Drawing.Size(820, 76);
            lblMensagemInicial.Text =
                "Bem-vindo ao painel de gestão.\r\n" +
                "Utilize o menu lateral para acessar os módulos do consultório.";
            lblMensagemInicial.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

            // Ordem dos painéis no formulário
            Controls.Add(pnlConteudo);
            Controls.Add(pnlCabecalho);
            Controls.Add(pnlMenu);

            pnlMenu.ResumeLayout(false);
            pnlCabecalho.ResumeLayout(false);
            pnlConteudo.ResumeLayout(false);
            pnlIndicadorAgendamentos.ResumeLayout(false);
            pnlIndicadorPacientes.ResumeLayout(false);
            pnlIndicadorFinanceiro.ResumeLayout(false);
            ResumeLayout(false);
        }

        private void ConfigurarBotaoMenu(
            System.Windows.Forms.Button botao,
            string texto,
            int indice)
        {
            botao.BackColor = System.Drawing.Color.FromArgb(21, 94, 72);
            botao.Cursor = System.Windows.Forms.Cursors.Hand;
            botao.Dock = System.Windows.Forms.DockStyle.Top;
            botao.FlatAppearance.BorderSize = 0;
            botao.FlatAppearance.MouseOverBackColor =
                System.Drawing.Color.FromArgb(40, 125, 96);
            botao.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            botao.Font = new System.Drawing.Font("Segoe UI", 10F);
            botao.ForeColor = System.Drawing.Color.White;
            botao.Name = "btn" + texto.Replace(" ", "");
            botao.Padding = new System.Windows.Forms.Padding(15, 0, 0, 0);
            botao.Size = new System.Drawing.Size(207, 50);
            botao.Text = texto;
            botao.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            botao.UseVisualStyleBackColor = false;
        }

        private void ConfigurarPainelIndicador(
            System.Windows.Forms.Panel painel,
            int x,
            int y,
            int largura,
            int altura)
        {
            painel.BackColor = System.Drawing.Color.White;
            painel.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            painel.Location = new System.Drawing.Point(x, y);
            painel.Name = "pnlIndicador";
            painel.Size = new System.Drawing.Size(largura, altura);
        }

        private void ConfigurarTituloIndicador(
            System.Windows.Forms.Label label,
            string texto,
            int largura)
        {
            label.Font = new System.Drawing.Font("Segoe UI", 9F);
            label.ForeColor = System.Drawing.Color.Gray;
            label.Location = new System.Drawing.Point(12, 12);
            label.Size = new System.Drawing.Size(largura, 30);
            label.Text = texto;
            label.AutoEllipsis = true;
        }

        private void ConfigurarValorIndicador(
            System.Windows.Forms.Label label)
        {
            label.Font = new System.Drawing.Font(
                "Segoe UI", 17F, System.Drawing.FontStyle.Bold);
            label.ForeColor = System.Drawing.Color.FromArgb(21, 94, 72);
            label.Location = new System.Drawing.Point(12, 48);
            label.Size = new System.Drawing.Size(210, 42);
            label.Text = "0";
            label.AutoEllipsis = true;
        }

        private System.Windows.Forms.Panel pnlMenu;
        private System.Windows.Forms.Label lblUsuarioLogado;
        private System.Windows.Forms.Button btnSair;
        private System.Windows.Forms.Button btnConfiguracoes;
        private System.Windows.Forms.Button btnFinanceiro;
        private System.Windows.Forms.Button btnOdontograma;
        private System.Windows.Forms.Button btnProntuarios;
        private System.Windows.Forms.Button btnPacientes;
        private System.Windows.Forms.Button btnAgendamentos;
        private System.Windows.Forms.Button btnDashboard;
        private System.Windows.Forms.Label lblSubtituloMarca;
        private System.Windows.Forms.Label lblNomeClinica;

        private System.Windows.Forms.Panel pnlCabecalho;
        private System.Windows.Forms.Label lblData;
        private System.Windows.Forms.Label lblTituloPagina;

        private System.Windows.Forms.Panel pnlConteudo;
        private System.Windows.Forms.Label lblMensagemInicial;

        private System.Windows.Forms.Panel pnlIndicadorFinanceiro;
        private System.Windows.Forms.Label lblValorFinanceiro;
        private System.Windows.Forms.Label lblFinanceiro;

        private System.Windows.Forms.Panel pnlIndicadorPacientes;
        private System.Windows.Forms.Label lblValorPacientes;
        private System.Windows.Forms.Label lblPacientes;

        private System.Windows.Forms.Panel pnlIndicadorAgendamentos;
        private System.Windows.Forms.Label lblValorAgendamentos;
        private System.Windows.Forms.Label lblAgendamentos;

        private System.Windows.Forms.Label lblBoasVindas;
        private System.Windows.Forms.Label lblDescricaoDashboard;
    }
}
