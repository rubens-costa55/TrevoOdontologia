using System;
using System.Windows.Forms;

namespace TrevoOdontologia.Forms
{
    internal static class TrevoNavegacao
    {
        private static FrmPrincipal? _dashboard;
        private static Form? _paginaAtual;
        private static bool _trocandoTela;

        public static void RegistrarDashboard(FrmPrincipal dashboard) { _dashboard = dashboard; }

        public static void Abrir(Form origem, string destino)
        {
            if (origem == null || origem.IsDisposed || _trocandoTela) return;
            if (origem is FrmPrincipal principal) _dashboard = principal;

            if (string.Equals(destino, "Dashboard", StringComparison.OrdinalIgnoreCase))
            {
                RetornarAoDashboard(origem);
                return;
            }

            if (!Perfis.Pode(destino))
            {
                MessageBox.Show("Seu perfil não tem acesso a " + destino + ".",
                    "Trevo Odontologia", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Form? novaTela;
            try { novaTela = CriarTela(destino); }
            catch (Exception ex)
            {
                MessageBox.Show("Não foi possível criar " + destino + ".\n\n" + ex.Message,
                    "Trevo Odontologia", MessageBoxButtons.OK, MessageBoxIcon.Error);
                MostrarDashboard();
                return;
            }
            if (novaTela == null) return;

            _trocandoTela = true;
            Form? anterior = _paginaAtual;
            try
            {
                _paginaAtual = novaTela;
                novaTela.FormClosed += (s, e) =>
                {
                    if (ReferenceEquals(_paginaAtual, novaTela))
                    {
                        _paginaAtual = null;
                        MostrarDashboard();
                    }
                };

                if (_dashboard != null && !_dashboard.IsDisposed) _dashboard.Hide();

                if (anterior != null && !anterior.IsDisposed && !ReferenceEquals(anterior, origem))
                    anterior.Close();

                if (!(origem is FrmPrincipal) && !ReferenceEquals(origem, _dashboard) && !origem.IsDisposed)
                    origem.Close();

                novaTela.StartPosition = FormStartPosition.CenterScreen;
                novaTela.WindowState = FormWindowState.Maximized;
                novaTela.Show();
                novaTela.Activate();
            }
            catch (Exception ex)
            {
                if (!novaTela.IsDisposed) novaTela.Close();
                if (ReferenceEquals(_paginaAtual, novaTela)) _paginaAtual = null;
                MessageBox.Show("Erro ao abrir " + destino + ".\n\n" + ex.Message,
                    "Trevo Odontologia", MessageBoxButtons.OK, MessageBoxIcon.Error);
                MostrarDashboard();
            }
            finally { _trocandoTela = false; }
        }

        private static void RetornarAoDashboard(Form origem)
        {
            _trocandoTela = true;
            try
            {
                _paginaAtual = null;
                if (origem != null && !origem.IsDisposed && !(origem is FrmPrincipal))
                    origem.Close();
                MostrarDashboard();
            }
            finally { _trocandoTela = false; }
        }

        private static void MostrarDashboard()
        {
            if (_dashboard == null || _dashboard.IsDisposed) return;
            _dashboard.Show();
            _dashboard.WindowState = FormWindowState.Maximized;
            _dashboard.Activate();
        }

        private static Form? CriarTela(string destino)
        {
            switch (destino)
            {
                case "Agendamentos":
                case "Agenda": return new FrmAgendamentos();
                case "Pacientes": return new FrmPacientes();
                case "Prontuários":
                case "Prontuario": return new FrmProntuarios();
                case "Odontograma": return new FrmOdontograma();
                case "Tratamentos": return new FrmTratamentos();
                case "Profissionais": return new FrmProfissionais();
                case "Financeiro": return new FrmFinanceiro();
                case "Documentos": return new FrmDocumentos();
                case "Comunicação": return new FrmComunicacao();
                case "Relatórios": return new FrmRelatorios();
                case "Configurações": return new FrmConfiguracoes();
                default: return null;
            }
        }
    }
}
