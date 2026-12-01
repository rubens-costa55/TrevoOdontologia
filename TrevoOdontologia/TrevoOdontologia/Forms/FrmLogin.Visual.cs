using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms
{
    /// <summary>
    /// Acabamento visual do login: logo do trevo, nome em serifa como na
    /// marca, cartão com borda suave e botões no padrão das outras telas.
    /// O layout do Designer continua o mesmo.
    /// </summary>
    public partial class FrmLogin
    {
        private void AplicarVisual()
        {
            Font = Tema.Fonte(9F);
            Icon = Logo.Icone() ?? Icon;
            ShowIcon = true;

            // ---------- Lado da marca ----------
            pnlMarca.BackColor = Tema.VerdeEscuro;
            // A logo original, com as cores da marca, num cartão branco arredondado.
            picLogo.SizeMode = PictureBoxSizeMode.Zoom;
            picLogo.Height = 300;
            picLogo.Image = CartaoDaLogo();

            // O nome já faz parte da logo.
            lblNomeClinica.Visible = false;
            lblNomeClinica.Height = 0;

            lblDescricaoMarca.Text = "Cuidado, organização e confiança\nem um só lugar.";
            lblDescricaoMarca.Font = Tema.Fonte(10.5F);
            lblDescricaoMarca.Height = 70;
            lblDescricaoMarca.Padding = new Padding(0, 18, 0, 0);
            lblDescricaoMarca.TextAlign = ContentAlignment.TopCenter;

            lblVersao.ForeColor = Color.FromArgb(170, 205, 188);

            // Centraliza o bloco logo + nome + frase na altura do painel.
            pnlMarca.Resize += (_, _) => CentralizarMarca();
            CentralizarMarca();

            // Trevo grande e bem suave no canto, como marca d'água.
            pnlMarca.Paint += DesenharMarcaDagua;

            // ---------- Cartão de login ----------
            tlpConteudo.BackColor = Tema.Fundo;
            pnlLogin.BorderStyle = BorderStyle.None;
            pnlLogin.Padding = new Padding(30, 26, 30, 22);
            pnlLogin.Paint += (_, e) =>
            {
                using var borda = new Pen(Tema.Borda);
                e.Graphics.DrawRectangle(borda, 0, 0, pnlLogin.Width - 1, pnlLogin.Height - 1);
                using var faixa = new SolidBrush(Tema.Verde);
                e.Graphics.FillRectangle(faixa, 0, 0, pnlLogin.Width, 4);
            };

            lblTitulo.ForeColor = Tema.VerdeEscuro;
            lblTitulo.Font = Tema.Fonte(22F, FontStyle.Bold);
            lblSubtitulo.ForeColor = Tema.TextoSuave;
            lblUsuario.ForeColor = lblSenha.ForeColor = Tema.Texto;
            lblUsuario.Font = lblSenha.Font = Tema.Fonte(9.5F, FontStyle.Bold);
            lblUsuario.TextAlign = lblSenha.TextAlign = ContentAlignment.BottomLeft;

            foreach (var caixa in new[] { txtUsuario, txtSenha })
            {
                caixa.Font = Tema.Fonte(12F);
                caixa.BackColor = Color.White;
            }
            txtUsuario.PlaceholderText = "Digite seu usuário";
            txtSenha.PlaceholderText = "Digite sua senha";

            chkMostrarSenha.ForeColor = Tema.TextoSuave;
            lnkEsqueciSenha.LinkColor = Tema.Verde;
            lnkEsqueciSenha.ActiveLinkColor = Tema.VerdeMedio;
            lnkEsqueciSenha.LinkBehavior = LinkBehavior.HoverUnderline;

            // Os dois botões com a mesma altura.
            btnEntrar.Margin = btnSair.Margin = new Padding(0, 6, 0, 6);
            btnEntrar.FlatStyle = btnSair.FlatStyle = FlatStyle.Flat;
            btnEntrar.Cursor = btnSair.Cursor = Cursors.Hand;

            btnEntrar.BackColor = Tema.Verde;
            btnEntrar.ForeColor = Color.White;
            btnEntrar.FlatAppearance.BorderSize = 0;
            btnEntrar.FlatAppearance.MouseOverBackColor = Tema.VerdeMedio;

            btnSair.BackColor = Color.White;
            btnSair.ForeColor = Tema.Verde;
            btnSair.Font = Tema.Fonte(10F, FontStyle.Bold);
            btnSair.FlatAppearance.BorderColor = Tema.Verde;
            btnSair.FlatAppearance.BorderSize = 1;
            btnSair.FlatAppearance.MouseOverBackColor = Tema.VerdeClaro;

            lblRodape.ForeColor = Tema.TextoSuave;
            AcceptButton = btnEntrar;
            Shown += (_, _) => (txtUsuario.Text == "" ? txtUsuario : txtSenha).Focus();
        }

        /// <summary>Desenha a logo completa dentro de um cartão branco com cantos arredondados.</summary>
        private static Image? CartaoDaLogo()
        {
            if (Logo.Completa() is not { } logo) return null;

            const int folga = 28, raio = 22;
            var cartao = new Bitmap(logo.Width + folga * 2, logo.Height + folga * 2, PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(cartao);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            using var caminho = new GraphicsPath();
            int d = raio * 2, w = cartao.Width - 1, h = cartao.Height - 1;
            caminho.AddArc(0, 0, d, d, 180, 90);
            caminho.AddArc(w - d, 0, d, d, 270, 90);
            caminho.AddArc(w - d, h - d, d, d, 0, 90);
            caminho.AddArc(0, h - d, d, d, 90, 90);
            caminho.CloseFigure();
            g.FillPath(Brushes.White, caminho);
            g.DrawImage(logo, folga, folga, logo.Width, logo.Height);
            return cartao;
        }

        private void CentralizarMarca()
        {
            int bloco = picLogo.Height + lblNomeClinica.Height + lblDescricaoMarca.Height;
            int topo = Math.Max(24, (pnlMarca.ClientSize.Height - bloco) / 2 - 30);
            pnlMarca.Padding = new Padding(24, topo, 24, 24);
        }

        private void DesenharMarcaDagua(object? sender, PaintEventArgs e)
        {
            if (Logo.TrevoBranco() is not { } trevo) return;

            int lado = (int)(pnlMarca.Width * 0.75);
            var destino = new Rectangle(pnlMarca.Width - lado * 2 / 3, pnlMarca.Height - lado * 2 / 3, lado, lado * trevo.Height / trevo.Width);

            using var atributos = new ImageAttributes();
            atributos.SetColorMatrix(new ColorMatrix { Matrix33 = 0.06f });
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            e.Graphics.DrawImage(trevo, destino, 0, 0, trevo.Width, trevo.Height, GraphicsUnit.Pixel, atributos);
        }
    }
}
