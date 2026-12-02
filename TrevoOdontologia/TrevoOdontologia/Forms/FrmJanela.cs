using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms
{
    /// <summary>
    /// Janela única do sistema. Fica aberta o tempo todo e as telas (Dashboard,
    /// Pacientes, Agenda...) são encaixadas dentro dela; trocar de tela troca só
    /// o conteúdo, sem fechar e abrir janelas.
    /// </summary>
    public class FrmJanela : Form
    {
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        private const int WM_SETREDRAW = 0x000B;

        private readonly Panel area;
        private Form? atual;

        public FrmPrincipal Dashboard { get; }

        /// <summary>Verdadeiro quando o usuário escolheu "Sair" no Dashboard.</summary>
        public bool VoltarParaLogin => Dashboard.VoltarParaLogin;

        public FrmJanela()
        {
            Text = "Trevo Odontologia";
            Icon = Logo.Icone() ?? Icon;
            BackColor = Tema.Fundo;
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1100, 680);
            ClientSize = new Size(1280, 760);
            KeyPreview = true;

            area = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Fundo };
            Controls.Add(area);

            TrevoNavegacao.RegistrarJanela(this);
            Dashboard = new FrmPrincipal();
            Mostrar(Dashboard);

            // Ctrl+F mesmo quando o foco não está dentro da tela (a tela trata antes, se estiver).
            KeyDown += (_, e) =>
            {
                if (e.Control && e.KeyCode == Keys.F && Perfis.Pode("Prontuários") && atual != null)
                {
                    e.SuppressKeyPress = true;
                    BuscaRapida.Abrir(atual);
                }
            };

            // Primeiro uso e backup diário: só depois que a janela aparece.
            Shown += (_, _) => Dashboard.AoAbrirSistema();
        }

        /// <summary>A tela que está aparecendo agora.</summary>
        public Form? Atual => atual;

        /// <summary>Encaixa a tela na janela e tira a anterior, sem piscar.</summary>
        public void Mostrar(Form tela)
        {
            if (ReferenceEquals(tela, atual)) return;

            Form? anterior = atual;
            bool redesenhoPausado = IsHandleCreated && Visible;
            if (redesenhoPausado) SendMessage(Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
            try
            {
                if (tela.Parent != area)
                {
                    tela.TopLevel = false;
                    tela.FormBorderStyle = FormBorderStyle.None;
                    tela.WindowState = FormWindowState.Normal;
                    tela.Dock = DockStyle.Fill;
                    area.Controls.Add(tela);
                }
                atual = tela;
                tela.Show();
                tela.BringToFront();
                Text = tela.Text;

                if (anterior != null && !anterior.IsDisposed)
                {
                    if (ReferenceEquals(anterior, Dashboard))
                        anterior.Hide();   // o Dashboard fica guardado para voltar rápido
                    else
                    {
                        area.Controls.Remove(anterior);
                        anterior.Dispose();
                    }
                }
            }
            finally
            {
                if (redesenhoPausado)
                {
                    SendMessage(Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero);
                    Refresh();
                }
            }
            tela.Focus();
        }
    }
}
