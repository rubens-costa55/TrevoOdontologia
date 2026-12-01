
using System;
using System.Drawing;
using System.Windows.Forms;

namespace TrevoOdontologia.Forms
{
    public partial class FrmPrincipal : Form
    {
        private readonly Color verdePrincipal = Color.FromArgb(21, 94, 72);
        private bool configurandoDashboard;

        /// <summary>
        /// Verdadeiro quando o usuário escolheu "Sair" (encerrar a sessão).
        /// O login usa isso para reaparecer em vez de fechar o sistema.
        /// </summary>
        public bool VoltarParaLogin { get; private set; }

        public FrmPrincipal()
        {
            InitializeComponent();
            TrevoNavegacao.RegistrarDashboard(this);

            lblData.Text = DateTime.Now.ToString("dd/MM/yyyy");
            pnlConteudo.Resize += pnlConteudo_Resize;
            Shown += FrmPrincipal_Shown;

            ConfigurarDashboard();
        }

        private void FrmPrincipal_Shown(object sender, EventArgs e)
        {
            ConfigurarDashboard();
        }

        private void pnlConteudo_Resize(object sender, EventArgs e)
        {
            ConfigurarDashboard();
        }

        private void ConfigurarDashboard()
        {
            if (configurandoDashboard ||
                pnlConteudo.ClientSize.Width <= 0)
                return;

            configurandoDashboard = true;
            pnlConteudo.SuspendLayout();

            try
            {
                int largura = pnlConteudo.ClientSize.Width;
                int margem = 25;
                int espacamento = 12;
                int larguraDisponivel = Math.Max(
                    300, largura - margem * 2 - espacamento * 2);

                int larguraCartao = larguraDisponivel / 3;
                int alturaCartao = 112;
                int posicaoY = 112;

                lblBoasVindas.Location = new Point(margem, 20);
                lblBoasVindas.Size = new Size(
                    Math.Max(200, largura - margem * 2), 40);
                lblBoasVindas.Anchor =
                    AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

                lblDescricaoDashboard.Location = new Point(margem + 3, 62);
                lblDescricaoDashboard.Size = new Size(
                    Math.Max(200, largura - margem * 2 - 6), 30);
                lblDescricaoDashboard.Anchor =
                    AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

                ConfigurarCartao(
                    pnlIndicadorAgendamentos,
                    lblAgendamentos,
                    lblValorAgendamentos,
                    "Agendamentos de hoje",
                    "0",
                    margem,
                    posicaoY,
                    larguraCartao,
                    alturaCartao);

                ConfigurarCartao(
                    pnlIndicadorPacientes,
                    lblPacientes,
                    lblValorPacientes,
                    "Pacientes cadastrados",
                    "0",
                    margem + larguraCartao + espacamento,
                    posicaoY,
                    larguraCartao,
                    alturaCartao);

                ConfigurarCartao(
                    pnlIndicadorFinanceiro,
                    lblFinanceiro,
                    lblValorFinanceiro,
                    "Resumo financeiro",
                    "R$ 0,00",
                    margem + (larguraCartao + espacamento) * 2,
                    posicaoY,
                    larguraCartao,
                    alturaCartao);

                lblMensagemInicial.Location = new Point(
                    margem, posicaoY + alturaCartao + 18);

                lblMensagemInicial.Size = new Size(
                    Math.Max(200, largura - margem * 2), 76);

                lblMensagemInicial.Anchor =
                    AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

                lblMensagemInicial.BackColor = Color.White;
                lblMensagemInicial.Padding = new Padding(15);
                lblMensagemInicial.TextAlign = ContentAlignment.MiddleLeft;

                // Mantém a ordem visual correta dos elementos.
                lblBoasVindas.BringToFront();
                lblDescricaoDashboard.BringToFront();
                pnlIndicadorAgendamentos.BringToFront();
                pnlIndicadorPacientes.BringToFront();
                pnlIndicadorFinanceiro.BringToFront();
                lblMensagemInicial.BringToFront();
            }
            finally
            {
                pnlConteudo.ResumeLayout(true);
                configurandoDashboard = false;
            }
        }

        private void ConfigurarCartao(
            Panel painel,
            Label titulo,
            Label valor,
            string textoTitulo,
            string textoValor,
            int x,
            int y,
            int largura,
            int altura)
        {
            painel.Dock = DockStyle.None;
            painel.Location = new Point(x, y);
            painel.Size = new Size(largura, altura);
            painel.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            painel.BackColor = Color.White;
            painel.BorderStyle = BorderStyle.FixedSingle;

            titulo.Dock = DockStyle.None;
            titulo.Location = new Point(12, 12);
            titulo.Size = new Size(Math.Max(80, largura - 24), 30);
            titulo.Text = textoTitulo;
            titulo.Font = new Font("Segoe UI", 9F);
            titulo.ForeColor = Color.FromArgb(85, 100, 95);
            titulo.AutoEllipsis = true;

            valor.Dock = DockStyle.None;
            valor.Location = new Point(12, 48);
            valor.Size = new Size(Math.Max(80, largura - 24), 42);
            valor.Text = textoValor;
            valor.Font = new Font("Segoe UI", 17F, FontStyle.Bold);
            valor.ForeColor = verdePrincipal;
            valor.AutoEllipsis = true;
        }

        private void MostrarPagina(string titulo, string mensagem)
        {
            lblTituloPagina.Text = titulo;
            lblMensagemInicial.Text = mensagem;
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            TrevoNavegacao.Abrir(this, "Dashboard");
        }

        private void btnAgendamentos_Click(object sender, EventArgs e)
        {
            TrevoNavegacao.Abrir(this, "Agendamentos");
        }

        private void btnPacientes_Click(object sender, EventArgs e)
        {
            TrevoNavegacao.Abrir(this, "Pacientes");
        }

        private void btnProntuarios_Click(object sender, EventArgs e)
        {
            TrevoNavegacao.Abrir(this, "Prontuários");
        }

        private void btnOdontograma_Click(object sender, EventArgs e)
        {
            TrevoNavegacao.Abrir(this, "Odontograma");
        }

        private void btnFinanceiro_Click(object sender, EventArgs e)
        {
            TrevoNavegacao.Abrir(this, "Financeiro");
        }

        private void btnConfiguracoes_Click(object sender, EventArgs e)
        {
            TrevoNavegacao.Abrir(this, "Configurações");
        }

        private void OcultarIndicadores()
        {
            lblBoasVindas.Visible = false;
            lblDescricaoDashboard.Visible = false;
            pnlIndicadorAgendamentos.Visible = false;
            pnlIndicadorPacientes.Visible = false;
            pnlIndicadorFinanceiro.Visible = false;
        }

        private void btnSair_Click(object sender, EventArgs e)
        {
            DialogResult resposta = MessageBox.Show(
                "Deseja sair da sessão e voltar para a tela de login?",
                "Trevo Odontologia",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (resposta == DialogResult.Yes)
            {
                VoltarParaLogin = true;
                Close();
            }
        }
    }
}
