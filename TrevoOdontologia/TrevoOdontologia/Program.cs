
using System;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Forms;
using TrevoOdontologia.Services;

namespace TrevoOdontologia
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            try
            {
                // Cria o banco e as tabelas necessárias.
                Database.Inicializar();

                // Cadastra o administrador apenas se ele não existir.
                AutenticacaoService.GarantirAdministradorInicial();

                // Abre a tela de carregamento.
                Application.Run(new FrmSplash());
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Não foi possível iniciar o Trevo Odontologia.\n\n" +
                    ex.Message,
                    "Erro de inicialização",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
