
using System;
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
                    (Nome, Usuario, SenhaHash, SenhaSalt, Ativo)
                VALUES
                    ($nome, $usuario, $hash, $salt, 1);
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
                SELECT Id, Nome, Usuario, SenhaHash, SenhaSalt, Ativo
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

            if (!ativo)
                return false;

            if (!SegurancaSenha.VerificarSenha(senha, hash, salt))
                return false;

            usuarioAutenticado = new Usuario
            {
                Id = id,
                Nome = nome,
                UsuarioLogin = usuarioBanco,
                Ativo = ativo
            };

            return true;
        }
    }
}
