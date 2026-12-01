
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

        private Panel? barraProgresso;

        private void CarregarLogo()
        {
            // Logo original recortada, sem o quadrado cinza do JPEG.
            // Ela já traz o nome, então o título em texto fica oculto.
            picLogo.Image = Helpers.Logo.Completa() is { } logo ? new Bitmap(logo) : null;
            lblNomeClinica.Visible = picLogo.Image == null;
            Icon = Helpers.Logo.Icone() ?? Icon;

            // Barra de progresso verde e fina no lugar da azul do Windows.
            if (barraProgresso == null && prgCarregamento.Parent is TableLayoutPanel tabela)
            {
                var celula = tabela.GetCellPosition(prgCarregamento);
                prgCarregamento.Visible = false;
                barraProgresso = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
                barraProgresso.Paint += (_, e) =>
                {
                    var g = e.Graphics;
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    int altura = Math.Max(2, Math.Min(8, barraProgresso.Height - 1)), y = (barraProgresso.Height - altura) / 2, largura = barraProgresso.Width - 1;
                    using var trilho = new SolidBrush(Helpers.Tema.VerdeClaro);
                    using var preenchido = new SolidBrush(Helpers.Tema.Verde);
                    Arredondado(g, trilho, 0, y, largura, altura);
                    int w = (int)(largura * progresso / 100.0);
                    if (w >= altura) Arredondado(g, preenchido, 0, y, w, altura);
                };
                tabela.Controls.Add(barraProgresso, celula.Column, celula.Row);
            }
        }

        private static void Arredondado(Graphics g, Brush pincel, int x, int y, int w, int h)
        {
            using var caminho = new System.Drawing.Drawing2D.GraphicsPath();
            caminho.AddArc(x, y, h, h, 90, 180);
            caminho.AddArc(x + w - h, y, h, h, 270, 180);
            caminho.CloseFigure();
            g.FillPath(pincel, caminho);
        }

        private void TimerCarregamento_Tick(object? sender, EventArgs e)
        {
            if (progresso < 100)
            {
                progresso = Math.Min(progresso + 2, 100);
                prgCarregamento.Value = progresso;
                barraProgresso?.Invalidate();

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
