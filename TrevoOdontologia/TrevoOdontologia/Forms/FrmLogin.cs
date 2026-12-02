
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
                    if (usuarioAutenticado.TrocarSenha && !CriarSenhaPropria(usuarioAutenticado, senha))
                    {
                        txtSenha.Clear();
                        txtSenha.Focus();
                        return;
                    }

                    // Mantém o Login oculto durante a sessão.
                    // O Dashboard é aberto sem ShowDialog para manter o loop de mensagens
                    // ativo enquanto os módulos são alternados.
                    Hide();
                    Sessao.Iniciar(usuarioAutenticado);

                    FrmJanela frmPrincipal = new FrmJanela();
                    frmPrincipal.FormClosed += (s, args) =>
                    {
                        Sessao.Encerrar();

                        if (IsDisposed)
                            return;

                        // Fechar a janela do sistema (no X ou em "Sair") encerra a sessão e volta
                        // para o login; o programa só fecha pelo login. Se o Windows estiver
                        // desligando ou o programa estiver sendo encerrado, fecha direto.
                        bool encerrandoTudo = args.CloseReason is CloseReason.WindowsShutDown
                            or CloseReason.TaskManagerClosing or CloseReason.ApplicationExitCall;
                        if (!encerrandoTudo)
                        {
                            // Encerrou a sessão: volta para o login.
                            txtSenha.Clear();
                            Show();
                            Activate();
                            txtUsuario.Focus();
                        }
                        else
                        {
                            // Windows desligando ou programa sendo encerrado: fecha tudo.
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

        /// <summary>
        /// Primeiro acesso (ou senha redefinida pelo administrador): obriga a criar uma
        /// senha pessoal antes de entrar. Cancelar volta para o login.
        /// </summary>
        private bool CriarSenhaPropria(Models.Usuario usuario, string senhaProvisoria)
        {
            MessageBox.Show(
                "Bem-vindo(a) ao Trevo Odontologia!\n\n" +
                "Por segurança, crie agora uma senha pessoal para o usuário \"" + usuario.UsuarioLogin + "\".\n" +
                "Ela precisa ter pelo menos 8 caracteres, com letras e números.\n\n" +
                "Anote a nova senha em um lugar seguro.",
                "Criar nova senha",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            using var d = new Helpers.DialogoCadastro("Criar nova senha");
            var nova = d.Senha("Nova senha *");
            var confirmar = d.Senha("Confirmar nova senha *");
            d.TextoBotaoSalvar = "Entrar";
            d.Validar = () =>
            {
                if (nova.Text == senhaProvisoria) return "A nova senha precisa ser diferente da senha atual.";
                return AutenticacaoService.ValidarForcaSenha(nova.Text)
                       ?? (nova.Text != confirmar.Text ? "As senhas não conferem." : null);
            };
            if (d.ShowDialog(this) != DialogResult.OK) return false;

            AutenticacaoService.DefinirSenha(usuario.Id, nova.Text);
            usuario.TrocarSenha = false;
            return true;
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
