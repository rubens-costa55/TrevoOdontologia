
namespace TrevoOdontologia.Models
{
    public class Usuario
    {
        public int Id { get; set; }

        public string Nome { get; set; } = string.Empty;

        public string UsuarioLogin { get; set; } = string.Empty;

        public string Perfil { get; set; } = Perfis.Administrador;

        public bool Ativo { get; set; } = true;

        /// <summary>Senha provisória (inicial ou redefinida pelo administrador): trocar ao entrar.</summary>
        public bool TrocarSenha { get; set; }
    }
}
