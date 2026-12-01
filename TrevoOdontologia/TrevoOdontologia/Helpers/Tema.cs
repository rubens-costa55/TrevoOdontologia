using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace TrevoOdontologia.Helpers
{
    /// <summary>Cores, fontes e componentes com o visual da Trevo.</summary>
    public static class Tema
    {
        public static readonly CultureInfo Br = new("pt-BR");

        public static readonly Color Verde = Color.FromArgb(21, 94, 72);
        public static readonly Color VerdeEscuro = Color.FromArgb(13, 76, 59);
        public static readonly Color VerdeMedio = Color.FromArgb(35, 125, 91);
        public static readonly Color VerdeClaro = Color.FromArgb(222, 240, 230);
        public static readonly Color Fundo = Color.FromArgb(246, 249, 247);
        public static readonly Color Texto = Color.FromArgb(45, 55, 50);
        public static readonly Color TextoSuave = Color.FromArgb(105, 118, 110);
        public static readonly Color Borda = Color.FromArgb(225, 232, 228);
        public static readonly Color Vermelho = Color.FromArgb(200, 60, 60);
        public static readonly Color VermelhoClaro = Color.FromArgb(252, 228, 228);
        public static readonly Color Laranja = Color.FromArgb(230, 140, 40);
        public static readonly Color LaranjaClaro = Color.FromArgb(253, 238, 220);
        public static readonly Color Azul = Color.FromArgb(50, 110, 200);
        public static readonly Color AzulClaro = Color.FromArgb(225, 236, 252);
        public static readonly Color Cinza = Color.FromArgb(140, 150, 145);
        public static readonly Color CinzaClaro = Color.FromArgb(236, 239, 237);

        public static Font Fonte(float tamanho, FontStyle estilo = FontStyle.Regular)
            => new("Segoe UI", tamanho, estilo);

        // ---------- Formatação ----------

        public static string Moeda(decimal valor) => valor.ToString("C2", Br);

        public static string Moeda(object? valor)
            => valor == null || valor == DBNull.Value ? Moeda(0m) : Moeda(Convert.ToDecimal(valor, CultureInfo.InvariantCulture));

        /// <summary>Converte "2026-09-30" em "30/09/2026".</summary>
        public static string DataBr(object? iso)
        {
            string texto = Convert.ToString(iso, CultureInfo.InvariantCulture) ?? "";
            return DateTime.TryParseExact(texto.Length >= 10 ? texto[..10] : texto, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime data)
                ? data.ToString("dd/MM/yyyy", Br)
                : texto;
        }

        public static DateTime? DataIso(object? iso)
        {
            string texto = Convert.ToString(iso, CultureInfo.InvariantCulture) ?? "";
            return DateTime.TryParseExact(texto.Length >= 10 ? texto[..10] : texto, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime data) ? data : null;
        }

        public static int Idade(object? nascimentoIso)
        {
            DateTime? nasc = DataIso(nascimentoIso);
            if (nasc == null) return -1;
            int idade = DateTime.Today.Year - nasc.Value.Year;
            if (nasc.Value.Date > DateTime.Today.AddYears(-idade)) idade--;
            return idade;
        }

        /// <summary>Lê um valor em reais digitado pelo usuário ("1.200,50", "R$ 300").</summary>
        public static bool LerMoeda(string texto, out decimal valor)
        {
            texto = (texto ?? "").Replace("R$", "").Trim();
            return decimal.TryParse(texto, NumberStyles.Number, Br, out valor) && valor >= 0;
        }

        public static string FormatarCpf(object? cpf)
        {
            string s = Convert.ToString(cpf) ?? "";
            return s.Length == 11 ? $"{s[..3]}.{s[3..6]}.{s[6..9]}-{s[9..]}" : s;
        }

        // ---------- Componentes ----------

        public static Button Botao(string texto, bool primario = true, int largura = 0)
        {
            var botao = new Button
            {
                Text = texto,
                Height = 36,
                AutoSize = largura == 0,
                AutoSizeMode = AutoSizeMode.GrowOnly,
                Width = largura == 0 ? 110 : largura,
                Padding = new Padding(10, 0, 10, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = primario ? Verde : Color.White,
                ForeColor = primario ? Color.White : Verde,
                Font = Fonte(9F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(6, 0, 0, 0)
            };
            botao.FlatAppearance.BorderColor = Verde;
            botao.FlatAppearance.BorderSize = primario ? 0 : 1;
            botao.FlatAppearance.MouseOverBackColor = primario ? VerdeMedio : VerdeClaro;
            return botao;
        }

        public static Button BotaoPerigo(string texto)
        {
            var botao = Botao(texto, false);
            botao.ForeColor = Vermelho;
            botao.FlatAppearance.BorderColor = Vermelho;
            botao.FlatAppearance.MouseOverBackColor = VermelhoClaro;
            return botao;
        }

        public static Label Rotulo(string texto, float tamanho = 9F, FontStyle estilo = FontStyle.Regular, Color? cor = null)
            => new()
            {
                Text = texto,
                AutoSize = true,
                Font = Fonte(tamanho, estilo),
                ForeColor = cor ?? Texto,
                BackColor = Color.Transparent
            };

        /// <summary>Painel branco com borda suave, usado como "cartão".</summary>
        public static Panel Cartao(Padding? padding = null)
        {
            var painel = new Panel
            {
                BackColor = Color.White,
                Padding = padding ?? new Padding(16),
                Margin = new Padding(0, 0, 14, 14)
            };
            painel.Paint += (s, e) =>
            {
                var p = (Panel)s!;
                using var caneta = new Pen(Borda);
                e.Graphics.DrawRectangle(caneta, 0, 0, p.Width - 1, p.Height - 1);
            };
            return painel;
        }

        /// <summary>Cartão de indicador: ícone colorido, número grande e legenda.</summary>
        public static Panel Indicador(string icone, string legenda, Color cor, Color corFundo, out Label valor, int largura = 230)
        {
            var cartao = Cartao(new Padding(14));
            cartao.Size = new Size(largura, 86);

            var circulo = new Label
            {
                Text = icone,
                Size = new Size(46, 46),
                Location = new Point(14, 20),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI Symbol", 16F),
                ForeColor = cor,
                BackColor = corFundo
            };

            valor = new Label
            {
                Text = "0",
                AutoSize = false,
                Location = new Point(70, 14),
                Size = new Size(largura - 80, 32),
                Font = Fonte(16F, FontStyle.Bold),
                ForeColor = Texto,
                AutoEllipsis = true
            };

            var texto = new Label
            {
                Text = legenda,
                AutoSize = false,
                Location = new Point(71, 48),
                Size = new Size(largura - 80, 30),
                Font = Fonte(8.5F),
                ForeColor = TextoSuave,
                AutoEllipsis = true
            };

            cartao.Controls.Add(circulo);
            cartao.Controls.Add(valor);
            cartao.Controls.Add(texto);
            return cartao;
        }

        public static void EstilizarGrade(DataGridView grade)
        {
            grade.ReadOnly = true;
            grade.AllowUserToAddRows = false;
            grade.AllowUserToDeleteRows = false;
            grade.AllowUserToResizeRows = false;
            grade.MultiSelect = false;
            grade.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grade.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grade.RowHeadersVisible = false;
            grade.BackgroundColor = Color.White;
            grade.BorderStyle = BorderStyle.None;
            grade.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grade.GridColor = Borda;
            grade.EnableHeadersVisualStyles = false;
            grade.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grade.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grade.ColumnHeadersHeight = 38;
            grade.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
            grade.ColumnHeadersDefaultCellStyle.ForeColor = TextoSuave;
            grade.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.White;
            grade.ColumnHeadersDefaultCellStyle.SelectionForeColor = TextoSuave;
            grade.ColumnHeadersDefaultCellStyle.Font = Fonte(9F, FontStyle.Bold);
            grade.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 0, 0);
            grade.DefaultCellStyle.Font = Fonte(9F);
            grade.DefaultCellStyle.ForeColor = Texto;
            grade.DefaultCellStyle.SelectionBackColor = VerdeClaro;
            grade.DefaultCellStyle.SelectionForeColor = Texto;
            grade.DefaultCellStyle.Padding = new Padding(6, 0, 0, 0);
            grade.RowTemplate.Height = 36;
        }

        /// <summary>Esconde colunas técnicas (Id, chaves) e ajusta títulos.</summary>
        public static void Colunas(DataGridView grade, params (string coluna, string titulo)[] titulos)
        {
            foreach (DataGridViewColumn c in grade.Columns)
                c.Visible = false;

            int ordem = 0;
            foreach (var (coluna, titulo) in titulos)
            {
                var c = grade.Columns[coluna];
                if (c == null) continue;
                c.Visible = true;
                c.HeaderText = titulo;
                c.DisplayIndex = ordem++;
                c.SortMode = DataGridViewColumnSortMode.Automatic;
            }
        }

        /// <summary>
        /// Pinta a célula de status como "etiqueta" colorida (Ativo, Pago, Pendente...).
        /// Ligue com: grade.CellPainting += (s, e) => Tema.PintarStatus(grade, e, "Status");
        /// </summary>
        public static void PintarStatus(DataGridView grade, DataGridViewCellPaintingEventArgs e, string coluna)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || grade.Columns[e.ColumnIndex].Name != coluna || e.Graphics == null)
                return;

            string texto = Convert.ToString(e.Value) ?? "";
            if (texto.Length == 0) return;

            (Color frente, Color fundo) = CoresStatus(texto);

            e.PaintBackground(e.CellBounds, true);
            using var fonte = Fonte(8.5F, FontStyle.Bold);
            Size tamanho = TextRenderer.MeasureText(texto, fonte);
            var etiqueta = new Rectangle(
                e.CellBounds.X + 8,
                e.CellBounds.Y + (e.CellBounds.Height - 22) / 2,
                tamanho.Width + 12,
                22);
            using (var pincel = new SolidBrush(fundo))
                e.Graphics.FillRectangle(pincel, etiqueta);
            TextRenderer.DrawText(e.Graphics, texto, fonte, etiqueta, frente,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            e.Handled = true;
        }

        public static (Color frente, Color fundo) CoresStatus(string status) => status switch
        {
            "Ativo" or "Pago" or "Realizado" or "Realizada" or "Concluída" or "Confirmada" or "Recebido" or "Aprovado" or "OK" => (Verde, VerdeClaro),
            "Pendente" or "Agendada" or "A receber" or "A pagar" or "Em aberto" or "Baixo" => (Laranja, LaranjaClaro),
            "Em andamento" => (Azul, AzulClaro),
            "Cancelada" or "Cancelado" or "Em atraso" or "Atrasado" or "Faltou" or "Recusado" or "Zerado" => (Vermelho, VermelhoClaro),
            _ => (TextoSuave, CinzaClaro)
        };

        public static void Erro(string mensagem, Exception ex)
            => MessageBox.Show(mensagem + "\n\n" + ex.Message, "Trevo Odontologia",
                MessageBoxButtons.OK, MessageBoxIcon.Error);

        public static void Aviso(string mensagem)
            => MessageBox.Show(mensagem, "Trevo Odontologia", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static void Info(string mensagem)
            => MessageBox.Show(mensagem, "Trevo Odontologia", MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static bool Confirmar(string mensagem)
            => MessageBox.Show(mensagem, "Trevo Odontologia", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) == DialogResult.Yes;
    }
}
