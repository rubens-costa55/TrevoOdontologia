
namespace TrevoOdontologia.Models
{
    public class Usuario
    {
        public int Id { get; set; }

        public string Nome { get; set; } = string.Empty;

        public string UsuarioLogin { get; set; } = string.Empty;

        public string Perfil { get; set; } = Perfis.Administrador;

        public bool Ativo { get; set; } = true;
    }
}
