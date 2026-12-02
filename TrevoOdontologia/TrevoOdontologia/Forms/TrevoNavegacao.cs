using System;
using System.Windows.Forms;

namespace TrevoOdontologia.Forms
{
    /// <summary>
    /// Troca de telas dentro da janela única (<see cref="FrmJanela"/>).
    /// As telas não abrem janelas próprias: são encaixadas no lugar da anterior.
    /// </summary>
    internal static class TrevoNavegacao
    {
        private static FrmJanela? _janela;
        private static bool _trocandoTela;

        public static void RegistrarJanela(FrmJanela janela) { _janela = janela; }

        /// <summary>Abre o prontuário de um paciente já na aba indicada.</summary>
        public static void AbrirProntuario(Form origem, int pacienteId, string aba = "Resumo")
            => Abrir(origem, "Prontuários", () => new FrmProntuarios("Prontuários", aba, pacienteId));

        public static void Abrir(Form origem, string destino) => Abrir(origem, destino, null);

        private static void Abrir(Form origem, string destino, Func<Form?>? fabrica)
        {
            if (_trocandoTela) return;
            var janela = _janela;
            if (janela == null || janela.IsDisposed) return;   // tela aberta fora da janela (testes)

            if (string.Equals(destino, "Dashboard", StringComparison.OrdinalIgnoreCase))
            {
                Trocar(janela, janela.Dashboard, destino);
                return;
            }

            if (!Perfis.Pode(destino))
            {
                MessageBox.Show("Seu perfil não tem acesso a " + destino + ".",
                    "Trevo Odontologia", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Form? novaTela;
            try { novaTela = fabrica != null ? fabrica() : CriarTela(destino); }
            catch (Exception ex)
            {
                MessageBox.Show("Não foi possível abrir " + destino + ".\n\n" + ex.Message,
                    "Trevo Odontologia", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (novaTela == null) return;

            Trocar(janela, novaTela, destino);
        }

        private static void Trocar(FrmJanela janela, Form tela, string destino)
        {
            _trocandoTela = true;
            try { janela.Mostrar(tela); }
            catch (Exception ex)
            {
                if (!ReferenceEquals(tela, janela.Dashboard) && !tela.IsDisposed) tela.Dispose();
                MessageBox.Show("Erro ao abrir " + destino + ".\n\n" + ex.Message,
                    "Trevo Odontologia", MessageBoxButtons.OK, MessageBoxIcon.Error);
                janela.Mostrar(janela.Dashboard);
            }
            finally { _trocandoTela = false; }
        }

        private static Form? CriarTela(string destino)
        {
            switch (destino)
            {
                case "Agendamentos":
                case "Agenda": return new FrmAgendamentos();
                case "Pacientes": return new FrmPacientes();
                case "Prontuários":
                case "Prontuario": return new FrmProntuarios("Prontuários", "Resumo");
                case "Odontograma": return new FrmProntuarios("Odontograma", "Odontograma");
                case "Tratamentos": return new FrmProntuarios("Tratamentos", "Tratamentos");
                case "Profissionais": return new FrmProfissionais();
                case "Financeiro": return new FrmFinanceiro();
                case "Estoque": return new FrmEstoque();
                case "Documentos": return new FrmProntuarios("Documentos", "Documentos");
                case "Comunicação": return new FrmComunicacao();
                case "Relatórios": return new FrmRelatorios();
                case "Configurações": return new FrmConfiguracoes();
                default: return null;
            }
        }
    }
}
