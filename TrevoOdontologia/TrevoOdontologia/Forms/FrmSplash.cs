
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace TrevoOdontologia.Forms
{
    public partial class FrmSplash : Form
    {
        private readonly System.Windows.Forms.Timer timerCarregamento;

        private int progresso;
        private bool abrindoLogin;

        public FrmSplash()
        {
            InitializeComponent();

            timerCarregamento = new System.Windows.Forms.Timer();
            timerCarregamento.Interval = 35;
            timerCarregamento.Tick += TimerCarregamento_Tick;

            Load += FrmSplash_Load;
            FormClosed += FrmSplash_FormClosed;
        }

        private void FrmSplash_Load(object? sender, EventArgs e)
        {
            CarregarLogo();

            progresso = 0;
            abrindoLogin = false;

            prgCarregamento.Value = 0;
            lblMensagem.Text = "Cuidando do seu sorriso...";
            lblStatus.Text = "Preparando o sistema...";

            timerCarregamento.Start();
        }

        private void CarregarLogo()
        {
            string caminhoLogo = Path.Combine(
                AppContext.BaseDirectory,
                "Assets",
                "TrevoLogo.jpeg");

            if (!File.Exists(caminhoLogo))
                return;

            try
            {
                using (Image imagemOriginal = Image.FromFile(caminhoLogo))
                {
                    picLogo.Image = new Bitmap(imagemOriginal);
                }
            }
            catch (Exception)
            {
                // A tela continua funcionando se a logo não carregar.
            }
        }

        private void TimerCarregamento_Tick(object? sender, EventArgs e)
        {
            if (progresso < 100)
            {
                progresso = Math.Min(progresso + 2, 100);
                prgCarregamento.Value = progresso;

                if (progresso < 30)
                {
                    lblStatus.Text = "Preparando o ambiente...";
                }
                else if (progresso < 60)
                {
                    lblStatus.Text = "Carregando componentes...";
                }
                else if (progresso < 90)
                {
                    lblStatus.Text = "Finalizando inicialização...";
                }
                else
                {
                    lblStatus.Text = "Quase pronto...";
                }

                return;
            }

            if (abrindoLogin)
                return;

            abrindoLogin = true;
            timerCarregamento.Stop();

            AbrirLogin();
        }

        private void AbrirLogin()
        {
            Hide();

            // O login é aberto como janela normal (não ShowDialog): ele se
            // esconde enquanto o Dashboard está aberto, e esconder uma janela
            // modal a encerra, o que fechava o sistema logo após o login.
            // A splash continua sendo a janela principal (oculta) e só fecha,
            // encerrando o programa, quando o login for fechado.
            var frmLogin = new FrmLogin();
            frmLogin.FormClosed += (_, _) =>
            {
                frmLogin.Dispose();
                Close();
            };
            frmLogin.Show();
        }

        private void FrmSplash_FormClosed(
            object? sender, FormClosedEventArgs e)
        {
            timerCarregamento.Stop();
            timerCarregamento.Dispose();

            if (picLogo.Image != null)
            {
                picLogo.Image.Dispose();
                picLogo.Image = null;
            }
        }
    }
}
