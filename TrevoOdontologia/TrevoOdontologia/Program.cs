
using System;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Services;
using TrevoOdontologia.Forms;

namespace TrevoOdontologia
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Erros inesperados: mensagem em português e registro em erros.log.
            RegistroErros.Instalar();

            try
            {
                // Cria o banco e as tabelas necessárias.
                Database.Inicializar();

                // Garante que exista um administrador inicial.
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
