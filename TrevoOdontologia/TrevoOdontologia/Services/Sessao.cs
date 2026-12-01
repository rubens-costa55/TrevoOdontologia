using TrevoOdontologia.Models;

namespace TrevoOdontologia.Services
{
    /// <summary>Usuário que está logado no momento.</summary>
    public static class Sessao
    {
        public static Usuario? Usuario { get; private set; }

        public static void Iniciar(Usuario usuario)
        {
            Usuario = usuario;
            Perfis.LimparCache();
        }

        public static void Encerrar()
        {
            Usuario = null;
            Perfis.LimparCache();
        }
    }
}
