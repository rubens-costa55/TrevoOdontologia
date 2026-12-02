using System;
using System.Diagnostics;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Services
{
    /// <summary>
    /// Abre arquivos, pastas e endereços em outros programas (leitor de PDF,
    /// navegador, Explorer), com uma mensagem clara se não der certo.
    /// </summary>
    public static class Externo
    {
        /// <summary>
        /// Usado pelos testes automáticos: quando definido, recebe o que seria aberto
        /// em vez de abrir outro programa.
        /// </summary>
        public static Action<string>? Interceptar { get; set; }

        /// <summary>Abre o arquivo ou endereço no programa padrão do Windows.</summary>
        public static bool Abrir(string alvo, string descricao)
        {
            if (Interceptar != null) { Interceptar(alvo); return true; }
            try
            {
                Process.Start(new ProcessStartInfo(alvo) { UseShellExecute = true });
                return true;
            }
            catch (Exception ex)
            {
                Tema.Erro($"Não foi possível abrir {descricao}. Verifique se o computador tem um programa para isso.", ex);
                return false;
            }
        }

        /// <summary>Abre o Explorer com o arquivo selecionado.</summary>
        public static void MostrarNaPasta(string arquivo)
        {
            if (Interceptar != null) { Interceptar("explorer:" + arquivo); return; }
            try { Process.Start("explorer.exe", $"/select,\"{arquivo}\""); }
            catch (Exception ex) { Tema.Erro("Não foi possível abrir a pasta.", ex); }
        }
    }
}
