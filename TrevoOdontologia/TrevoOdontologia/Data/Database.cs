
using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace TrevoOdontologia.Data
{
    public static class Database
    {
        private static readonly string PastaBanco = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "TrevoOdontologia");

        private static readonly string CaminhoBanco = Path.Combine(
            PastaBanco,
            "trevo.db");

        private static readonly string StringConexao =
            new SqliteConnectionStringBuilder
            {
                DataSource = CaminhoBanco,
                Mode = SqliteOpenMode.ReadWriteCreate,
                ForeignKeys = true
            }.ToString();

        public static SqliteConnection ObterConexao()
        {
            Directory.CreateDirectory(PastaBanco);
            return new SqliteConnection(StringConexao);
        }

        public static void Inicializar()
        {
            Directory.CreateDirectory(PastaBanco);

            using SqliteConnection conexao = ObterConexao();
            conexao.Open();

            using SqliteTransaction transacao = conexao.BeginTransaction();

            try
            {
                using SqliteCommand comando = conexao.CreateCommand();
                comando.Transaction = transacao;

                comando.CommandText = @"
                    CREATE TABLE IF NOT EXISTS Usuarios
                    (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Nome TEXT NOT NULL,
                        Usuario TEXT NOT NULL COLLATE NOCASE UNIQUE,
                        SenhaHash TEXT NOT NULL,
                        SenhaSalt TEXT NOT NULL,
                        Ativo INTEGER NOT NULL DEFAULT 1,
                        CriadoEm TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
                    );

                    CREATE TABLE IF NOT EXISTS Pacientes
                    (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        NomeCompleto TEXT NOT NULL,
                        CPF TEXT NULL,
                        DataNascimento TEXT NULL,
                        Telefone TEXT NULL,
                        Email TEXT NULL,
                        CEP TEXT NULL,
                        Logradouro TEXT NULL,
                        Numero TEXT NULL,
                        Complemento TEXT NULL,
                        Bairro TEXT NULL,
                        Cidade TEXT NULL,
                        UF TEXT NULL,
                        Observacoes TEXT NULL,
                        Ativo INTEGER NOT NULL DEFAULT 1,
                        CriadoEm TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        AtualizadoEm TEXT NULL
                    );

                    -- Remove o índice antigo, que também bloqueava
                    -- CPFs de pacientes já excluídos.
                    DROP INDEX IF EXISTS IX_Pacientes_CPF;

                    -- Garante CPF único somente entre pacientes ativos.
                    CREATE UNIQUE INDEX IX_Pacientes_CPF
                    ON Pacientes(CPF)
                    WHERE Ativo = 1
                      AND CPF IS NOT NULL
                      AND TRIM(CPF) <> '';
                ";

                comando.ExecuteNonQuery();
                transacao.Commit();
            }
            catch
            {
                transacao.Rollback();
                throw;
            }
        }
    }
}
