using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace TrevoOdontologia.Forms
{
    internal static class TrevoMenuLateral
    {
        private const int LarguraMenu = 190;
        private static readonly Color Verde = Color.FromArgb(13, 76, 59);
        private static readonly Color VerdeAtivo = Color.FromArgb(35, 125, 91);

        public static void Aplicar(Form formulario, string moduloAtivo)
        {
            if (formulario.Controls["tlpTrevoLayout"] != null) return;

            formulario.SuspendLayout();
            try
            {
                int larguraOriginal = formulario.ClientSize.Width;
                int alturaOriginal = formulario.ClientSize.Height;

                Control[] controlesOriginais = new Control[formulario.Controls.Count];
                formulario.Controls.CopyTo(controlesOriginais, 0);

                var areaConteudo = new Panel
                {
                    Name = "pnlTrevoConteudo",
                    Dock = DockStyle.Fill,
                    BackColor = Color.White,
                    Margin = Padding.Empty,
                    Padding = Padding.Empty,
                    AutoScroll = true
                };

                foreach (Control controle in controlesOriginais)
                {
                    formulario.Controls.Remove(controle);
                    areaConteudo.Controls.Add(controle);
                }

                var layout = new TableLayoutPanel
                {
                    Name = "tlpTrevoLayout",
                    Dock = DockStyle.Fill,
                    Margin = Padding.Empty,
                    Padding = Padding.Empty,
                    ColumnCount = 2,
                    RowCount = 1,
                    BackColor = Color.White
                };
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LarguraMenu));
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

                var menu = CriarMenu(moduloAtivo);
                menu.Dock = DockStyle.Fill;
                layout.Controls.Add(menu, 0, 0);
                layout.Controls.Add(areaConteudo, 1, 0);

                formulario.Controls.Add(layout);
                formulario.ClientSize = new Size(larguraOriginal + LarguraMenu, Math.Max(alturaOriginal, 700));
                formulario.MinimumSize = new Size(1180 + LarguraMenu, 740);
                formulario.BackColor = Color.White;
                layout.BringToFront();
            }
            finally
            {
                formulario.ResumeLayout(true);
                formulario.PerformLayout();
            }
        }

        private static Panel CriarMenu(string moduloAtivo)
        {
            var menu = new Panel
            {
                Name = "pnlTrevoMenu",
                Dock = DockStyle.Fill,
                BackColor = Verde,
                Padding = new Padding(8, 12, 8, 10)
            };

            var marca = new Panel { Dock = DockStyle.Top, Height = 124, BackColor = Verde };
            var logo = new PictureBox
            {
                Size = new Size(64, 58),
                Location = new Point((LarguraMenu - 16 - 64) / 2, 0),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Transparent,
                // Só o trevo, em branco, para ficar legível sobre o verde.
                Image = Helpers.Logo.TrevoBranco()
            };
            marca.Controls.Add(logo);
            marca.Controls.Add(new Label
            {
                Text = "TREVO",
                Dock = DockStyle.Bottom,
                Height = 34,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.White,
                Font = new Font("Georgia", 17F, FontStyle.Bold)
            });
            marca.Controls.Add(new Label
            {
                Text = "ODONTOLOGIA ESPECIALIZADA",
                Dock = DockStyle.Bottom,
                Height = 19,
                TextAlign = ContentAlignment.TopCenter,
                ForeColor = Color.FromArgb(205, 230, 218),
                Font = new Font("Segoe UI", 7F)
            });
            menu.Controls.Add(marca);

            var rodape = new Label
            {
                Text = "Sistema de Gestão",
                Dock = DockStyle.Bottom,
                Height = 25,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(190, 218, 205),
                Font = new Font("Segoe UI", 8F)
            };
            menu.Controls.Add(rodape);

            var navegacao = new FlowLayoutPanel
            {
                Name = "flpTrevoNavegacao",
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Verde,
                Padding = new Padding(0, 13, 0, 0),
                Margin = Padding.Empty
            };
            // Só rolagem vertical (evita a barra horizontal embaixo do menu).
            navegacao.AutoScroll = false;
            navegacao.HorizontalScroll.Enabled = false;
            navegacao.HorizontalScroll.Visible = false;
            navegacao.HorizontalScroll.Maximum = 0;
            navegacao.AutoScroll = true;
            menu.Controls.Add(navegacao);
            menu.Controls.SetChildIndex(navegacao, 0);

            foreach (string item in Perfis.Modulos)
            {
                // Esconde os módulos que o perfil do usuário não pode abrir.
                if (!Perfis.Pode(item))
                    continue;

                var botao = new Button
                {
                    Text = item,
                    Tag = item,
                    Width = LarguraMenu - 24,
                    Height = 38,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(12, 0, 0, 0),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = string.Equals(item, moduloAtivo, StringComparison.OrdinalIgnoreCase) ? VerdeAtivo : Verde,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9F),
                    Cursor = Cursors.Hand,
                    TabStop = false,
                    Margin = new Padding(0, 2, 0, 2)
                };
                botao.FlatAppearance.BorderSize = 0;
                botao.FlatAppearance.MouseOverBackColor = VerdeAtivo;
                botao.Click += (s, e) =>
                {
                    if (s is Control c && c.FindForm() is Form f)
                        TrevoNavegacao.Abrir(f, item);
                };
                navegacao.Controls.Add(botao);
            }

            return menu;
        }
    }
}
