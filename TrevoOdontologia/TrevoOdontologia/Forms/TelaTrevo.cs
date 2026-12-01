using System.Drawing;
using System.Windows.Forms;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms
{
    /// <summary>
    /// Base das telas de módulo: menu lateral, cabeçalho com título e área
    /// de botões à direita, e o painel <see cref="Corpo"/> para o conteúdo.
    /// </summary>
    public class TelaTrevo : Form
    {
        protected readonly Panel Corpo;
        protected readonly FlowLayoutPanel Acoes;
        protected readonly Label LblTitulo;
        protected readonly Label LblSubtitulo;

        // Construtor sem parâmetros só para o Designer do Visual Studio.
        public TelaTrevo() : this("Trevo", "") { }

        public TelaTrevo(string modulo, string descricao)
        {
            Text = "Trevo Odontologia - " + modulo;
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            BackColor = Tema.Fundo;
            Font = Tema.Fonte(9F);
            Icon = Logo.Icone() ?? Icon;
            ClientSize = new Size(1180, 720);

            var cabecalho = new Panel { Dock = DockStyle.Top, Height = 84, BackColor = Tema.Fundo, Padding = new Padding(26, 18, 26, 0) };
            LblTitulo = new Label
            {
                Text = modulo,
                AutoSize = true,
                Location = new Point(24, 14),
                Font = Tema.Fonte(19F, FontStyle.Bold),
                ForeColor = Tema.VerdeEscuro
            };
            LblSubtitulo = new Label
            {
                Text = descricao,
                AutoSize = true,
                Location = new Point(27, 52),
                Font = Tema.Fonte(9.5F),
                ForeColor = Tema.TextoSuave
            };
            Acoes = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(0, 6, 0, 0),
                BackColor = Tema.Fundo
            };
            cabecalho.Controls.Add(LblTitulo);
            cabecalho.Controls.Add(LblSubtitulo);
            cabecalho.Controls.Add(Acoes);

            Corpo = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Fundo, Padding = new Padding(24, 6, 24, 22) };

            Controls.Add(cabecalho);
            Controls.Add(Corpo);
            Corpo.BringToFront();

            TrevoMenuLateral.Aplicar(this, modulo);

            // Ctrl+F em qualquer tela: busca rápida de paciente.
            KeyPreview = true;
            KeyDown += (_, e) =>
            {
                if (e.Control && e.KeyCode == Keys.F && Perfis.Pode("Prontuários"))
                {
                    e.SuppressKeyPress = true;
                    BuscaRapida.Abrir(this);
                }
            };
        }

        /// <summary>Adiciona um botão no canto superior direito.</summary>
        protected Button AdicionarAcao(string texto, System.EventHandler clique, bool primario = true)
        {
            Button botao = Tema.Botao(texto, primario);
            botao.Click += clique;
            Acoes.Controls.Add(botao);
            return botao;
        }

        /// <summary>Linha de filtros (pesquisa, abas-filtro...) acima do conteúdo.</summary>
        protected FlowLayoutPanel CriarBarraFiltros()
        {
            var barra = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 46,
                WrapContents = false,
                BackColor = Tema.Fundo,
                Padding = new Padding(0, 4, 0, 6)
            };
            Corpo.Controls.Add(barra);
            return barra;
        }

        /// <summary>Caixa de pesquisa que dispara <paramref name="pesquisar"/> ao digitar.</summary>
        protected TextBox CriarPesquisa(Control destino, string dica, System.Action pesquisar, int largura = 340)
        {
            var caixa = new TextBox
            {
                Width = largura,
                Font = Tema.Fonte(10F),
                PlaceholderText = dica,
                Margin = new Padding(0, 4, 12, 0)
            };
            var timer = new System.Windows.Forms.Timer { Interval = 300 };
            timer.Tick += (_, _) => { timer.Stop(); pesquisar(); };
            caixa.TextChanged += (_, _) => { timer.Stop(); timer.Start(); };
            caixa.Disposed += (_, _) => timer.Dispose();
            destino.Controls.Add(caixa);
            return caixa;
        }

        /// <summary>Botões de filtro que funcionam como abas (Todos / Ativos / ...).</summary>
        protected void CriarFiltrosAba(Control destino, string[] opcoes, System.Action<string> selecionar)
        {
            var botoes = new System.Collections.Generic.List<Button>();
            foreach (string opcao in opcoes)
            {
                var b = Tema.Botao(opcao, false);
                b.Height = 30;
                b.Margin = new Padding(0, 4, 4, 0);
                b.Font = Tema.Fonte(8.5F);
                b.Click += (_, _) =>
                {
                    foreach (var outro in botoes) MarcarFiltro(outro, outro == b);
                    selecionar(opcao);
                };
                botoes.Add(b);
                destino.Controls.Add(b);
            }
            if (botoes.Count > 0) MarcarFiltro(botoes[0], true);
        }

        private static void MarcarFiltro(Button b, bool ativo)
        {
            b.BackColor = ativo ? Tema.Verde : Color.White;
            b.ForeColor = ativo ? Color.White : Tema.Verde;
        }

        /// <summary>Grade com o estilo padrão, dentro de um cartão branco.</summary>
        protected DataGridView CriarGrade(Control destino)
        {
            var cartao = Tema.Cartao(new Padding(10));
            cartao.Dock = DockStyle.Fill;
            var grade = new DataGridView { Dock = DockStyle.Fill };
            Tema.EstilizarGrade(grade);
            cartao.Controls.Add(grade);
            destino.Controls.Add(cartao);
            cartao.BringToFront();
            return grade;
        }
    }
}
