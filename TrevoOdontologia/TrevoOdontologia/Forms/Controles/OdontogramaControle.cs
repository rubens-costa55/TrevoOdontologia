using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms.Controles
{
    /// <summary>
    /// Arcadas superior e inferior (numeração FDI, adulto) desenhadas dente a
    /// dente. Cada dente é pintado com a cor da sua situação; clique seleciona.
    /// </summary>
    public class OdontogramaControle : Control
    {
        public static readonly int[] Superior = { 18, 17, 16, 15, 14, 13, 12, 11, 21, 22, 23, 24, 25, 26, 27, 28 };
        public static readonly int[] Inferior = { 48, 47, 46, 45, 44, 43, 42, 41, 31, 32, 33, 34, 35, 36, 37, 38 };

        // Dentes decíduos (de leite), numeração FDI 51-55, 61-65, 71-75, 81-85.
        public static readonly int[] SuperiorInfantil = { 55, 54, 53, 52, 51, 61, 62, 63, 64, 65 };
        public static readonly int[] InferiorInfantil = { 85, 84, 83, 82, 81, 71, 72, 73, 74, 75 };

        private bool infantil;

        /// <summary>Mostra os dentes de leite em vez dos permanentes.</summary>
        public bool Infantil
        {
            get => infantil;
            set { infantil = value; selecionado = 0; Invalidate(); }
        }

        /// <summary>Situações possíveis e a cor de cada uma.</summary>
        public static readonly (string Nome, Color Cor)[] Situacoes =
        {
            ("Hígido", Color.White),
            ("Cárie", Color.FromArgb(235, 140, 40)),
            ("Restauração", Color.FromArgb(50, 110, 200)),
            ("Fratura", Color.FromArgb(140, 95, 50)),
            ("Extração indicada", Color.FromArgb(205, 55, 55)),
            ("Implante", Color.FromArgb(21, 94, 72)),
            ("Coroa", Color.FromArgb(225, 185, 30)),
            ("Canal", Color.FromArgb(150, 80, 190)),
            ("Prótese", Color.FromArgb(30, 150, 160)),
            ("Ausente", Color.FromArgb(170, 175, 172)),
            ("Dente incluso", Color.FromArgb(175, 190, 215))
        };

        public static Color CorDa(string situacao)
        {
            foreach (var s in Situacoes) if (s.Nome == situacao) return s.Cor;
            return Color.White;
        }

        private readonly Dictionary<int, string> situacoes = new();
        private readonly Dictionary<int, RectangleF> areas = new();
        private int selecionado;
        private int sobMouse;

        public event Action<int>? DenteSelecionado;

        public OdontogramaControle()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
            Font = Tema.Fonte(8.5F, FontStyle.Bold);
            MinimumSize = new Size(640, 300);
        }

        public int Selecionado
        {
            get => selecionado;
            set { selecionado = value; Invalidate(); }
        }

        public void Definir(IDictionary<int, string> valores)
        {
            situacoes.Clear();
            foreach (var kv in valores) situacoes[kv.Key] = kv.Value;
            Invalidate();
        }

        public string SituacaoDe(int dente) => situacoes.TryGetValue(dente, out var s) ? s : "Hígido";

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            areas.Clear();

            float margem = 20;
            const float vaoCentral = 18;
            int[] superior = infantil ? SuperiorInfantil : Superior;
            int[] inferior = infantil ? InferiorInfantil : Inferior;
            // Dentes de leite ficam um pouco menores, mas centralizados na mesma largura.
            float larguraDente = (Width - 2 * margem - vaoCentral) / (infantil ? 13f : 16f);
            margem += (Width - 2 * margem - vaoCentral - larguraDente * superior.Length) / 2;
            float alturaArcada = Math.Min((Height - 90) / 2f, larguraDente * 2.3f);
            float topoSuperior = 30;
            float topoInferior = Height - 30 - alturaArcada;

            // Linha divisória entre as arcadas e entre os lados.
            using (var tracejado = new Pen(Tema.Borda) { DashStyle = DashStyle.Dash })
            {
                float meioY = (topoSuperior + alturaArcada + topoInferior) / 2;
                g.DrawLine(tracejado, margem, meioY, Width - margem, meioY);
                g.DrawLine(tracejado, Width / 2f, topoSuperior - 6, Width / 2f, topoInferior + alturaArcada + 6);
            }

            Desenhar(g, superior, topoSuperior, alturaArcada, larguraDente, margem, vaoCentral, true);
            Desenhar(g, inferior, topoInferior, alturaArcada, larguraDente, margem, vaoCentral, false);
        }

        private void Desenhar(Graphics g, int[] dentes, float topo, float altura, float largura, float margem, float vao, bool superior)
        {
            for (int i = 0; i < dentes.Length; i++)
            {
                int numero = dentes[i];
                float x = margem + i * largura + (i >= dentes.Length / 2 ? vao : 0);
                var area = new RectangleF(x + 3, topo, largura - 6, altura);
                areas[numero] = area;

                string situacao = SituacaoDe(numero);
                Color cor = CorDa(situacao);
                bool ausente = situacao == "Ausente";

                // Número do dente fora da arcada.
                var rotulo = new Rectangle((int)x, (int)(superior ? topo - 24 : topo + altura + 4), (int)largura, 20);
                TextRenderer.DrawText(g, numero.ToString(), Font, rotulo,
                    numero == selecionado ? Tema.Verde : Tema.TextoSuave, TextFormatFlags.HorizontalCenter);

                if (numero == selecionado || numero == sobMouse)
                {
                    using var destaque = new SolidBrush(numero == selecionado ? Tema.VerdeClaro : Color.FromArgb(244, 248, 246));
                    g.FillRectangle(destaque, x + 1, topo - 2, largura - 2, altura + 4);
                }

                using GraphicsPath coroa = Coroa(area, superior, numero);
                using GraphicsPath raizes = Raizes(area, superior, numero);

                Color corRaiz = situacao is "Canal" or "Implante" ? cor : Color.White;
                using (var pincelRaiz = new SolidBrush(ausente ? Color.Transparent : corRaiz))
                    g.FillPath(pincelRaiz, raizes);
                using (var pincelCoroa = new SolidBrush(ausente ? Color.Transparent : (situacao == "Hígido" ? Color.White : cor)))
                    g.FillPath(pincelCoroa, coroa);

                using var contorno = new Pen(numero == selecionado ? Tema.Verde : Color.FromArgb(150, 160, 155), numero == selecionado ? 2f : 1.2f);
                if (ausente) contorno.DashStyle = DashStyle.Dash;
                g.DrawPath(contorno, raizes);
                g.DrawPath(contorno, coroa);

                if (ausente || situacao == "Extração indicada")
                {
                    RectangleF c = coroa.GetBounds();
                    using var x1 = new Pen(ausente ? Tema.Cinza : Color.FromArgb(205, 55, 55), 2f);
                    g.DrawLine(x1, c.Left + 3, c.Top + 3, c.Right - 3, c.Bottom - 3);
                    g.DrawLine(x1, c.Right - 3, c.Top + 3, c.Left + 3, c.Bottom - 3);
                }
            }
        }

        // Permanentes: 1-2 incisivos, 3 canino, 4-5 pré-molares, 6-8 molares.
        // Decíduos (quadrantes 5 a 8): 4 e 5 são molares de leite.
        private static int Tipo(int dente) => dente / 10 >= 5 && dente % 10 >= 4 ? 6 : dente % 10;

        private static GraphicsPath Coroa(RectangleF a, bool superior, int dente)
        {
            float altura = a.Height * 0.44f;
            float largura = a.Width * (Tipo(dente) >= 6 ? 1f : Tipo(dente) >= 4 ? 0.86f : 0.74f);
            float x = a.X + (a.Width - largura) / 2;
            float y = superior ? a.Bottom - altura : a.Y;
            var r = new RectangleF(x, y, largura, altura);

            var p = new GraphicsPath();
            float raio = Math.Min(r.Width, r.Height) * 0.38f;
            float d = raio * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private static GraphicsPath Raizes(RectangleF a, bool superior, int dente)
        {
            int tipo = Tipo(dente);
            int quantidade = tipo >= 6 ? (superior ? 3 : 2) : tipo == 4 && superior ? 2 : 1;
            float alturaCoroa = a.Height * 0.44f;
            float alturaRaiz = a.Height - alturaCoroa + 4;
            float larguraTotal = a.Width * (tipo >= 6 ? 0.86f : tipo >= 4 ? 0.62f : 0.5f);
            float inicioX = a.X + (a.Width - larguraTotal) / 2;
            float larguraRaiz = larguraTotal / quantidade;

            var p = new GraphicsPath();
            for (int i = 0; i < quantidade; i++)
            {
                float x0 = inicioX + i * larguraRaiz + 1;
                float x1 = x0 + larguraRaiz - 2;
                float ponta = (x0 + x1) / 2 + (quantidade > 1 ? (i - (quantidade - 1) / 2f) * larguraRaiz * 0.25f : 0);
                float baseY = superior ? a.Bottom - alturaCoroa + 4 : a.Y + alturaCoroa - 4;
                float pontaY = superior ? baseY - alturaRaiz : baseY + alturaRaiz;
                float meioY = (baseY + pontaY) / 2;
                p.StartFigure();
                p.AddBezier(new PointF(x0, baseY), new PointF(x0, meioY), new PointF(ponta - 2, pontaY), new PointF(ponta, pontaY));
                p.AddBezier(new PointF(ponta, pontaY), new PointF(ponta + 2, pontaY), new PointF(x1, meioY), new PointF(x1, baseY));
                p.CloseFigure();
            }
            return p;
        }

        private int DenteEm(Point p)
        {
            foreach (var kv in areas)
            {
                var r = kv.Value;
                if (new RectangleF(r.X - 3, r.Y - 24, r.Width + 6, r.Height + 48).Contains(p)) return kv.Key;
            }
            return 0;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int dente = DenteEm(e.Location);
            Cursor = dente > 0 ? Cursors.Hand : Cursors.Default;
            if (dente != sobMouse) { sobMouse = dente; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            sobMouse = 0;
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            int dente = DenteEm(e.Location);
            if (dente == 0) return;
            Selecionado = dente;
            DenteSelecionado?.Invoke(dente);
        }
    }
}
