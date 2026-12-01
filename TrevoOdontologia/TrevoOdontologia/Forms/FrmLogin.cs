
using System;
using System.Windows.Forms;
using TrevoOdontologia.Services;

namespace TrevoOdontologia.Forms
{
    public partial class FrmLogin : Form
    {
        public FrmLogin()
        {
            InitializeComponent();
            AplicarVisual();
        }

        private void btnEntrar_Click(object sender, EventArgs e)
        {
            string usuario = txtUsuario.Text.Trim();
            string senha = txtSenha.Text;

            if (string.IsNullOrWhiteSpace(usuario))
            {
                MessageBox.Show(
                    "Digite seu usuário.",
                    "Trevo Odontologia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                txtUsuario.Focus();
                return;
            }

            if (string.IsNullOrEmpty(senha))
            {
                MessageBox.Show(
                    "Digite sua senha.",
                    "Trevo Odontologia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                txtSenha.Focus();
                return;
            }

            try
            {
                bool loginValido = AutenticacaoService.ValidarLogin(
                    usuario,
                    senha,
                    out var usuarioAutenticado);

                if (loginValido && usuarioAutenticado != null)
                {
                    // Mantém o Login oculto durante a sessão.
                    // O Dashboard é aberto sem ShowDialog para manter o loop de mensagens
                    // ativo enquanto os módulos são alternados.
                    Hide();
                    Sessao.Iniciar(usuarioAutenticado);

                    FrmPrincipal frmPrincipal = new FrmPrincipal();
                    frmPrincipal.FormClosed += (s, args) =>
                    {
                        Sessao.Encerrar();

                        if (IsDisposed)
                            return;

                        if (frmPrincipal.VoltarParaLogin)
                        {
                            // Encerrou a sessão: volta para o login.
                            txtSenha.Clear();
                            Show();
                            Activate();
                            txtUsuario.Focus();
                        }
                        else
                        {
                            // Fechou a janela principal: encerra o sistema.
                            Close();
                        }
                    };

                    frmPrincipal.StartPosition = FormStartPosition.CenterScreen;
                    frmPrincipal.WindowState = FormWindowState.Maximized;
                    frmPrincipal.Show();
                    frmPrincipal.Activate();
                }
                else
                {
                    MessageBox.Show(
                        "Usuário ou senha inválidos, ou usuário inativo.",
                        "Falha no login",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    txtSenha.Clear();
                    txtSenha.Focus();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Não foi possível validar o login.\n\n" + ex.Message,
                    "Erro de autenticação",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void txtSenha_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                btnEntrar.PerformClick();
            }
        }

        private void chkMostrarSenha_CheckedChanged(object sender, EventArgs e)
        {
            txtSenha.UseSystemPasswordChar = !chkMostrarSenha.Checked;
        }

        private void lnkEsqueciSenha_LinkClicked(
            object sender,
            LinkLabelLinkClickedEventArgs e)
        {
            MessageBox.Show(
                "Entre em contato com o administrador do sistema para redefinir sua senha.",
                "Recuperação de senha",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void btnSair_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
