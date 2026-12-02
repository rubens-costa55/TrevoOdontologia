using System;
using System.IO;
using System.Windows.Forms;
using TrevoOdontologia.Data;

namespace TrevoOdontologia.Services
{
    /// <summary>
    /// Rede de proteção para erros inesperados: em vez da tela técnica do Windows,
    /// mostra uma mensagem em português e grava os detalhes em "erros.log",
    /// na pasta de dados do sistema, para o suporte investigar.
    /// </summary>
    public static class RegistroErros
    {
        public static string Arquivo
        {
            get
            {
                try { return Path.Combine(Path.GetDirectoryName(Database.CaminhoBanco)!, "erros.log"); }
                catch { return Path.Combine(Path.GetTempPath(), "TrevoOdontologia-erros.log"); }
            }
        }

        /// <summary>Usado pelos testes automáticos para saber de qualquer erro inesperado.</summary>
        public static event Action<Exception>? ErroRegistrado;

        public static void Instalar()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, e) => Mostrar(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                if (e.ExceptionObject is Exception ex) Registrar(ex);
            };
        }

        public static void Registrar(Exception ex)
        {
            try
            {
                string tela = Form.ActiveForm?.Text ?? "";
                string usuario = Sessao.Usuario?.UsuarioLogin ?? "";
                File.AppendAllText(Arquivo,
                    $"===== {DateTime.Now:dd/MM/yyyy HH:mm:ss} | usuário: {usuario} | tela: {tela}{Environment.NewLine}" +
                    ex + Environment.NewLine + Environment.NewLine);
            }
            catch { /* sem como gravar: não piora a situação */ }
            ErroRegistrado?.Invoke(ex);
        }

        public static void Mostrar(Exception ex)
        {
            Registrar(ex);
            MessageBox.Show(
                "Ocorreu um erro inesperado nesta ação, mas o sistema continua funcionando " +
                "e nenhum dado já salvo foi perdido.\n\n" +
                "Se o problema se repetir, informe o suporte. Os detalhes foram registrados em:\n" + Arquivo +
                "\n\nErro: " + ex.GetBaseException().Message,
                "Trevo Odontologia", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
