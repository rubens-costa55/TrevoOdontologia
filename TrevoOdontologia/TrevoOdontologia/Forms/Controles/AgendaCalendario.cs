using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms.Controles
{
    /// <summary>Uma consulta desenhada na grade da agenda.</summary>
    public class ItemAgenda
    {
        public int Id { get; set; }
        public DateTime Data { get; set; }
        public int InicioMinutos { get; set; }
        public int Duracao { get; set; }
        public string Titulo { get; set; } = "";
        public string Detalhe { get; set; } = "";
        public Color Cor { get; set; }
        public string Status { get; set; } = "";

        internal int Faixa;
        internal int TotalFaixas = 1;
        internal RectangleF Area;

        /// <summary>Consultas já realizadas, canceladas ou faltas não podem ser arrastadas.</summary>
        public bool Movel => Status is not ("Realizada" or "Cancelada" or "Faltou");
    }

    /// <summary>Período bloqueado na agenda (almoço, folga, férias).</summary>
    public class BloqueioAgenda
    {
        public int Id { get; set; }
        public DateTime Data { get; set; }
        public int Inicio { get; set; }
        public int Fim { get; set; }
        public string Texto { get; set; } = "";
        internal RectangleF Area;
    }

    /// <summary>
    /// Grade de horários (dia ou semana) com as consultas em blocos coloridos.
    /// Clique num bloco abre a consulta; clique num horário vazio cria uma nova.
    /// </summary>
    public class AgendaCalendario : Control
    {
        private const int AlturaCabecalho = 46;
        private const int LarguraHoras = 58;

        public int HoraInicial { get; set; } = TrevoOdontologia.Services.AgendaRegras.PrimeiraHora;
        public int HoraFinal { get; set; } = TrevoOdontologia.Services.AgendaRegras.UltimaHora;
        public int AlturaHora { get; set; } = 64;

        public DateTime Inicio { get; private set; } = DateTime.Today;
        public int Dias { get; private set; } = 6;

        private List<ItemAgenda> itens = new();
        private ItemAgenda? itemSobMouse;
        private List<BloqueioAgenda> bloqueios = new();

        // Arrastar para remarcar.
        private ItemAgenda? candidato;
        private Point pontoInicial;
        private int deslocamento;
        private bool arrastando, ignorarClique;
        private (int dia, int minutos)? fantasma;

        public event Action<int>? ItemClicado;
        public event Action<DateTime>? HorarioClicado;
        public event Action<int>? BloqueioClicado;
        /// <summary>Consulta arrastada para outro dia/horário (id, novo início).</summary>
        public event Action<int, DateTime>? ItemMovido;

        public AgendaCalendario()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
            Font = Tema.Fonte(8.5F);
            Height = AlturaCabecalho + (HoraFinal - HoraInicial) * AlturaHora + 1;
        }

        public void Exibir(DateTime inicio, int dias, IEnumerable<ItemAgenda> consultas, IEnumerable<BloqueioAgenda>? periodosBloqueados = null)
        {
            bloqueios = periodosBloqueados?.ToList() ?? new List<BloqueioAgenda>();
            Inicio = inicio.Date;
            Dias = dias;
            itens = consultas.ToList();
            DistribuirFaixas();
            Height = AlturaCabecalho + (HoraFinal - HoraInicial) * AlturaHora + 1;
            Invalidate();
        }

        /// <summary>Consultas no mesmo horário ficam lado a lado.</summary>
        private void DistribuirFaixas()
        {
            foreach (var dia in itens.GroupBy(i => i.Data.Date))
            {
                var ordenados = dia.OrderBy(i => i.InicioMinutos).ThenByDescending(i => i.Duracao).ToList();
                var grupo = new List<ItemAgenda>();
                int fimGrupo = -1;
                var fimFaixas = new List<int>();

                void FecharGrupo()
                {
                    int total = Math.Max(1, fimFaixas.Count);
                    foreach (var g in grupo) g.TotalFaixas = total;
                    grupo.Clear();
                    fimFaixas.Clear();
                }

                foreach (var item in ordenados)
                {
                    if (item.InicioMinutos >= fimGrupo && grupo.Count > 0) FecharGrupo();

                    int faixa = fimFaixas.FindIndex(f => f <= item.InicioMinutos);
                    if (faixa < 0) { faixa = fimFaixas.Count; fimFaixas.Add(0); }
                    fimFaixas[faixa] = item.InicioMinutos + item.Duracao;
                    item.Faixa = faixa;
                    grupo.Add(item);
                    fimGrupo = Math.Max(fimGrupo, item.InicioMinutos + item.Duracao);
                }
                FecharGrupo();
            }
        }

        /// <summary>Primeira linha visível quando a grade está dentro de um painel com rolagem.</summary>
        private float TopoVisivel => Math.Max(0, -Top);

        protected override void OnLocationChanged(EventArgs e)
        {
            base.OnLocationChanged(e);
            Invalidate(); // a rolagem move o controle: redesenha o cabeçalho fixo
        }

        private float LarguraDia => Math.Max(60, (Width - LarguraHoras - 1f) / Dias);

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using var linhaForte = new Pen(Tema.Borda);
            using var linhaFraca = new Pen(Color.FromArgb(242, 245, 243));
            using var textoSuave = new SolidBrush(Tema.TextoSuave);
            using var fonteDia = Tema.Fonte(9F, FontStyle.Bold);
            using var fonteHora = Tema.Fonte(8F);
            float largura = LarguraDia;

            // Linhas verticais entre os dias.
            for (int d = 0; d <= Dias; d++)
                g.DrawLine(linhaForte, LarguraHoras + d * largura, 0, LarguraHoras + d * largura, Height);

            // Linhas das horas e meias-horas.
            for (int h = HoraInicial; h <= HoraFinal; h++)
            {
                float y = AlturaCabecalho + (h - HoraInicial) * AlturaHora;
                g.DrawLine(linhaForte, LarguraHoras, y, Width, y);
                if (h < HoraFinal)
                {
                    g.DrawLine(linhaFraca, LarguraHoras, y + AlturaHora / 2f, Width, y + AlturaHora / 2f);
                    g.DrawString($"{h:00}:00", fonteHora, textoSuave, 10, y + 3);
                }
            }

            // Linha vermelha da hora atual.
            int dHoje = (DateTime.Today - Inicio).Days;
            if (dHoje >= 0 && dHoje < Dias)
            {
                double minutos = DateTime.Now.TimeOfDay.TotalMinutes - HoraInicial * 60;
                if (minutos >= 0 && minutos <= (HoraFinal - HoraInicial) * 60)
                {
                    float y = AlturaCabecalho + (float)(minutos / 60 * AlturaHora);
                    float x = LarguraHoras + dHoje * largura;
                    using var agora = new Pen(Tema.Vermelho, 2);
                    g.DrawLine(agora, x, y, x + largura, y);
                    g.FillEllipse(Brushes.Red, x - 4, y - 4, 8, 8);
                }
            }

            // Bloqueios (almoço, folga...): faixa cinza listrada atrás das consultas.
            using (var listras = new HatchBrush(HatchStyle.BackwardDiagonal, Color.FromArgb(215, 220, 217), Color.FromArgb(244, 246, 245)))
            using (var fonteBloqueio = Tema.Fonte(8F, FontStyle.Italic))
            {
                foreach (var b in bloqueios)
                {
                    int d = (b.Data.Date - Inicio).Days;
                    if (d < 0 || d >= Dias) continue;
                    float y0 = AlturaCabecalho + (Math.Max(b.Inicio, HoraInicial * 60) - HoraInicial * 60) / 60f * AlturaHora;
                    float y1 = AlturaCabecalho + (Math.Min(b.Fim, HoraFinal * 60) - HoraInicial * 60) / 60f * AlturaHora;
                    if (y1 <= y0) continue;
                    b.Area = new RectangleF(LarguraHoras + d * largura + 1, y0, largura - 2, y1 - y0);
                    g.FillRectangle(listras, b.Area);
                    TextRenderer.DrawText(g, "Bloqueado: " + b.Texto, fonteBloqueio, Rectangle.Round(new RectangleF(b.Area.X + 6, b.Area.Y + 3, b.Area.Width - 8, Math.Min(18, b.Area.Height))),
                        Tema.TextoSuave, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                }
            }

            // Consultas.
            using var fonteTitulo = Tema.Fonte(8.5F, FontStyle.Bold);
            foreach (var item in itens)
            {
                int d = (item.Data.Date - Inicio).Days;
                if (d < 0 || d >= Dias) continue;

                float colunaX = LarguraHoras + d * largura + 3;
                float colunaL = largura - 6;
                float faixaL = colunaL / item.TotalFaixas;
                float y = AlturaCabecalho + (item.InicioMinutos - HoraInicial * 60) / 60f * AlturaHora + 1;
                float h = Math.Max(20, item.Duracao / 60f * AlturaHora - 2);
                item.Area = new RectangleF(colunaX + item.Faixa * faixaL, y, faixaL - 2, h);

                bool cancelada = item.Status is "Cancelada" or "Faltou";
                Color cor = cancelada ? Tema.Cinza : item.Cor;
                Color fundo = Color.FromArgb(item == itemSobMouse ? 70 : 40, cor);

                using (var caminho = Arredondado(item.Area, 5))
                using (var pincel = new SolidBrush(Color.White))
                using (var pincelCor = new SolidBrush(fundo))
                {
                    g.FillPath(pincel, caminho);
                    g.FillPath(pincelCor, caminho);
                }
                using (var barra = new SolidBrush(cor))
                    g.FillRectangle(barra, item.Area.X, item.Area.Y + 2, 4, item.Area.Height - 4);

                var areaTexto = Rectangle.Round(new RectangleF(item.Area.X + 8, item.Area.Y + 3, item.Area.Width - 10, item.Area.Height - 4));
                var flags = TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
                Color corTexto = ControlPaint.Dark(cor, 0.25f);
                TextRenderer.DrawText(g, item.Titulo, fonteTitulo, areaTexto, corTexto, flags);
                if (item.Area.Height >= 34)
                {
                    areaTexto.Y += 16;
                    areaTexto.Height -= 16;
                    TextRenderer.DrawText(g, item.Detalhe, Font, areaTexto, corTexto, flags | TextFormatFlags.WordBreak);
                }
            }

            // Contorno de onde a consulta vai cair enquanto é arrastada.
            if (arrastando && candidato != null && fantasma is { } alvo)
            {
                float fy = AlturaCabecalho + (alvo.minutos - HoraInicial * 60) / 60f * AlturaHora + 1;
                var area = new RectangleF(LarguraHoras + alvo.dia * largura + 3, fy, largura - 6, Math.Max(20, candidato.Duracao / 60f * AlturaHora - 2));
                using var fundoFantasma = new SolidBrush(Color.FromArgb(60, candidato.Cor));
                using var contornoFantasma = new Pen(candidato.Cor, 2) { DashStyle = DashStyle.Dash };
                g.FillRectangle(fundoFantasma, area);
                g.DrawRectangle(contornoFantasma, area.X, area.Y, area.Width, area.Height);
                TextRenderer.DrawText(g, $"{Inicio.AddDays(alvo.dia):ddd dd/MM} às {alvo.minutos / 60:00}:{alvo.minutos % 60:00}",
                    fonteTitulo, Rectangle.Round(new RectangleF(area.X + 6, area.Y + 3, area.Width - 8, 18)),
                    ControlPaint.Dark(candidato.Cor, 0.3f), TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            }

            // Cabeçalho com os dias: desenhado por último e sempre no topo visível,
            // para continuar aparecendo quando a grade rola.
            float topo = TopoVisivel;
            using (var fundoCab = new SolidBrush(Color.White))
                g.FillRectangle(fundoCab, 0, topo, Width, AlturaCabecalho);
            for (int d = 0; d < Dias; d++)
            {
                DateTime dia = Inicio.AddDays(d);
                float x = LarguraHoras + d * largura;
                bool hoje = dia == DateTime.Today;
                if (hoje)
                {
                    using var fundoHoje = new SolidBrush(Tema.VerdeClaro);
                    g.FillRectangle(fundoHoje, x, topo, largura, AlturaCabecalho);
                }
                string texto = Tema.Br.DateTimeFormat.GetAbbreviatedDayName(dia.DayOfWeek);
                texto = char.ToUpper(texto[0]) + texto[1..].TrimEnd('.') + " " + dia.ToString("dd/MM");
                TextRenderer.DrawText(g, texto, fonteDia, new Rectangle((int)x, (int)topo, (int)largura, AlturaCabecalho),
                    hoje ? Tema.Verde : Tema.Texto, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                g.DrawLine(linhaForte, x, topo, x, topo + AlturaCabecalho);
            }
            g.DrawLine(linhaForte, 0, topo + AlturaCabecalho, Width, topo + AlturaCabecalho);
        }

        private static GraphicsPath Arredondado(RectangleF r, float raio)
        {
            var p = new GraphicsPath();
            float d = raio * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private ItemAgenda? ItemEm(Point p)
            => p.Y <= TopoVisivel + AlturaCabecalho ? null : itens.LastOrDefault(i => i.Area.Contains(p));

        private BloqueioAgenda? BloqueioEm(Point p)
            => p.Y <= TopoVisivel + AlturaCabecalho ? null : bloqueios.LastOrDefault(b => b.Area.Contains(p));

        /// <summary>Dia e minuto (de 15 em 15) correspondentes a um ponto da grade.</summary>
        private (int dia, int minutos)? Posicao(Point p, int deslocamentoMinutos = 0)
        {
            if (p.X <= LarguraHoras) return null;
            int dia = (int)((p.X - LarguraHoras) / LarguraDia);
            if (dia < 0 || dia >= Dias) return null;
            int minutos = HoraInicial * 60 + (int)((p.Y - AlturaCabecalho) / (float)AlturaHora * 60) - deslocamentoMinutos;
            minutos = (int)Math.Round(minutos / 15.0) * 15;
            return (dia, Math.Clamp(minutos, HoraInicial * 60, HoraFinal * 60 - 15));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            var item = ItemEm(e.Location);
            if (item == null || !item.Movel) return;

            // Guarda onde o bloco foi "pego" para ele não pular ao arrastar.
            candidato = item;
            pontoInicial = e.Location;
            deslocamento = (int)((e.Y - item.Area.Y) / AlturaHora * 60);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (candidato != null && e.Button == MouseButtons.Left)
            {
                if (!arrastando && (Math.Abs(e.X - pontoInicial.X) > 6 || Math.Abs(e.Y - pontoInicial.Y) > 6))
                    arrastando = true;
                if (arrastando)
                {
                    fantasma = Posicao(e.Location, deslocamento);
                    Cursor = Cursors.SizeAll;
                    Invalidate();
                    return;
                }
            }

            var item = ItemEm(e.Location);
            Cursor = item != null || (e.Y > AlturaCabecalho && e.X > LarguraHoras) ? Cursors.Hand : Cursors.Default;
            if (item != itemSobMouse)
            {
                itemSobMouse = item;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (arrastando && candidato != null && fantasma is { } destino)
            {
                ignorarClique = true;
                DateTime novo = Inicio.AddDays(destino.dia).AddMinutes(destino.minutos);
                bool mudou = novo.Date != candidato.Data.Date || destino.minutos != candidato.InicioMinutos;
                int id = candidato.Id;
                LimparArraste();
                if (mudou) ItemMovido?.Invoke(id, novo);
                return;
            }
            LimparArraste();
        }

        private void LimparArraste()
        {
            candidato = null;
            arrastando = false;
            fantasma = null;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (itemSobMouse != null) { itemSobMouse = null; Invalidate(); }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (ignorarClique) { ignorarClique = false; return; }
            if (e.Button != MouseButtons.Left) return;

            var item = ItemEm(e.Location);
            if (item != null)
            {
                ItemClicado?.Invoke(item.Id);
                return;
            }

            if (e.Y <= TopoVisivel + AlturaCabecalho || e.Y <= AlturaCabecalho) return;

            var bloqueio = BloqueioEm(e.Location);
            if (bloqueio != null)
            {
                BloqueioClicado?.Invoke(bloqueio.Id);
                return;
            }

            // Arredonda para o quarto de hora clicado.
            if (Posicao(e.Location) is not { } pos) return;
            int minutos = HoraInicial * 60 + (int)((e.Y - AlturaCabecalho) / (float)AlturaHora * 60) / 15 * 15;
            HorarioClicado?.Invoke(Inicio.AddDays(pos.dia).AddMinutes(minutos));
        }
    }
}
