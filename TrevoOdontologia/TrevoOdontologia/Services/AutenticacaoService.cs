
using System;
using System.Linq;
using Microsoft.Data.Sqlite;
using TrevoOdontologia.Data;
using TrevoOdontologia.Models;

namespace TrevoOdontologia.Services
{
    public static class AutenticacaoService
    {
        private const string UsuarioAdministrador = "trevoadmin";
        private const string SenhaAdministradorInicial = "Trevo@8520";

        public static void GarantirAdministradorInicial()
        {
            using SqliteConnection conexao = Database.ObterConexao();
            conexao.Open();

            using SqliteCommand verificar = conexao.CreateCommand();

            verificar.CommandText = @"
                SELECT COUNT(*)
                FROM Usuarios
                WHERE Usuario = $usuario;
            ";

            verificar.Parameters.AddWithValue(
                "$usuario", UsuarioAdministrador);

            long quantidade = (long)verificar.ExecuteScalar()!;

            if (quantidade > 0)
                return;

            var credenciais =
                SegurancaSenha.GerarHash(SenhaAdministradorInicial);

            using SqliteCommand inserir = conexao.CreateCommand();

            inserir.CommandText = @"
                INSERT INTO Usuarios
                    (Nome, Usuario, SenhaHash, SenhaSalt, Ativo, Perfil)
                VALUES
                    ($nome, $usuario, $hash, $salt, 1, 'Administrador');
            ";

            inserir.Parameters.AddWithValue("$nome", "Administrador");
            inserir.Parameters.AddWithValue(
                "$usuario", UsuarioAdministrador);
            inserir.Parameters.AddWithValue("$hash", credenciais.Hash);
            inserir.Parameters.AddWithValue("$salt", credenciais.Salt);

            inserir.ExecuteNonQuery();
        }

        public static bool ValidarLogin(
            string usuario,
            string senha,
            out Usuario? usuarioAutenticado)
        {
            usuarioAutenticado = null;

            if (string.IsNullOrWhiteSpace(usuario) ||
                string.IsNullOrEmpty(senha))
            {
                return false;
            }

            using SqliteConnection conexao = Database.ObterConexao();
            conexao.Open();

            using SqliteCommand comando = conexao.CreateCommand();

            comando.CommandText = @"
                SELECT Id, Nome, Usuario, SenhaHash, SenhaSalt, Ativo, Perfil
                FROM Usuarios
                WHERE Usuario = $usuario
                LIMIT 1;
            ";

            comando.Parameters.AddWithValue("$usuario", usuario.Trim());

            using SqliteDataReader leitor = comando.ExecuteReader();

            if (!leitor.Read())
                return false;

            int id = leitor.GetInt32(0);
            string nome = leitor.GetString(1);
            string usuarioBanco = leitor.GetString(2);
            string hash = leitor.GetString(3);
            string salt = leitor.GetString(4);
            bool ativo = leitor.GetInt32(5) == 1;
            string perfil = leitor.IsDBNull(6) ? Perfis.Administrador : leitor.GetString(6);

            if (!ativo)
                return false;

            if (!SegurancaSenha.VerificarSenha(senha, hash, salt))
                return false;

            usuarioAutenticado = new Usuario
            {
                Id = id,
                Nome = nome,
                UsuarioLogin = usuarioBanco,
                Perfil = perfil,
                Ativo = ativo
            };

            return true;
        }
        /// <summary>Cria um usuário novo com a senha informada.</summary>
        public static void CriarUsuario(string nome, string login, string? email, string perfil, string senha)
        {
            var credenciais = SegurancaSenha.GerarHash(senha);
            Db.Executar(@"
                INSERT INTO Usuarios (Nome, Usuario, Email, Perfil, SenhaHash, SenhaSalt, Ativo)
                VALUES ($nome, $usuario, $email, $perfil, $hash, $salt, 1);",
                "$nome", nome.Trim(), "$usuario", login.Trim(), "$email", Db.Nulo(email),
                "$perfil", perfil, "$hash", credenciais.Hash, "$salt", credenciais.Salt);
        }

        /// <summary>Troca a senha de um usuário.</summary>
        public static void DefinirSenha(int usuarioId, string novaSenha)
        {
            var credenciais = SegurancaSenha.GerarHash(novaSenha);
            Db.Executar("UPDATE Usuarios SET SenhaHash = $hash, SenhaSalt = $salt WHERE Id = $id;",
                "$hash", credenciais.Hash, "$salt", credenciais.Salt, "$id", usuarioId);
        }

        /// <summary>Regra mínima de senha: 8 caracteres, com letra e número.</summary>
        public static string? ValidarForcaSenha(string senha)
        {
            if (senha.Length < 8) return "A senha precisa ter pelo menos 8 caracteres.";
            if (!senha.Any(char.IsLetter) || !senha.Any(char.IsDigit))
                return "A senha precisa ter letras e números.";
            return null;
        }
    }
}
