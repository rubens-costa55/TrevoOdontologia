using System;
using System.Drawing;
using System.Windows.Forms;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms.Prontuario
{
    /// <summary>
    /// Base de cada aba da ficha do paciente. A interface é montada no
    /// construtor; os dados só são lidos quando a aba fica visível.
    /// </summary>
    public abstract class AbaPaciente : Panel
    {
        private bool carregado;

        protected int PacienteId { get; private set; }

        public abstract string Titulo { get; }

        /// <summary>Avisa as outras abas que algo mudou (ex.: um pagamento).</summary>
        public event Action? DadosAlterados;

        protected AbaPaciente()
        {
            BackColor = Tema.Fundo;
            Font = Tema.Fonte(9F);
        }

        public void Iniciar(int pacienteId) => PacienteId = pacienteId;

        public void Mostrar()
        {
            if (carregado) return;
            carregado = true;
            try
            {
                Carregar();
            }
            catch (Exception ex)
            {
                Tema.Erro($"Não foi possível carregar {Titulo.ToLowerInvariant()}.", ex);
            }
        }

        /// <summary>Marca para recarregar; se a aba estiver aberta, recarrega já.</summary>
        public void Invalidar()
        {
            carregado = false;
            if (Parent is TabPage pagina && pagina.Parent is TabControl abas && abas.SelectedTab == pagina)
                Mostrar();
        }

        protected abstract void Carregar();

        protected void Recarregar()
        {
            carregado = false;
            Mostrar();
        }

        protected void Notificar() => DadosAlterados?.Invoke();

        protected IWin32Window? Dono => FindForm();

        // ---------- Atalhos de layout ----------

        protected static FlowLayoutPanel BarraBotoes(Control destino)
        {
            var barra = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = Tema.Fundo,
                Padding = new Padding(0, 0, 0, 8),
                WrapContents = false
            };
            destino.Controls.Add(barra);
            return barra;
        }

        protected static Button Botao(Control destino, string texto, bool primario, Action clique)
        {
            var b = Tema.Botao(texto, primario);
            b.Margin = new Padding(0, 0, 8, 0);
            b.Click += (_, _) => clique();
            destino.Controls.Add(b);
            return b;
        }

        protected static DataGridView Grade(Control destino)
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

        protected static Label Rodape(Control destino)
        {
            var rotulo = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 34,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = Tema.Fonte(10F, FontStyle.Bold),
                ForeColor = Tema.VerdeEscuro,
                Padding = new Padding(4, 0, 0, 0)
            };
            destino.Controls.Add(rotulo);
            return rotulo;
        }

        protected static int IdSelecionado(DataGridView grade)
            => grade.CurrentRow == null || grade.SelectedRows.Count == 0
                ? 0
                : Convert.ToInt32(grade.CurrentRow.Cells["Id"].Value);
    }
}
