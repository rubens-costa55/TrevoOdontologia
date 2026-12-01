using System;
using System.Data;
using System.Globalization;
using Microsoft.Data.Sqlite;

namespace TrevoOdontologia.Data
{
    /// <summary>
    /// Atalhos para consultas simples. Os parâmetros são passados em pares:
    /// Db.Tabela("SELECT * FROM X WHERE Id = $id", "$id", 5).
    /// </summary>
    public static class Db
    {
        public static DataTable Tabela(string sql, params object?[] parametros)
        {
            using SqliteConnection conexao = Database.ObterConexao();
            conexao.Open();
            using SqliteCommand cmd = Criar(conexao, sql, parametros);
            using SqliteDataReader leitor = cmd.ExecuteReader();

            // Carrega tudo como texto/número sem as restrições de esquema do
            // DataTable.Load (que falha com colunas NULL em alguns casos).
            var tabela = new DataTable();
            for (int i = 0; i < leitor.FieldCount; i++)
                tabela.Columns.Add(leitor.GetName(i), TipoColuna(leitor, i));

            while (leitor.Read())
            {
                DataRow linha = tabela.NewRow();
                for (int i = 0; i < leitor.FieldCount; i++)
                {
                    if (leitor.IsDBNull(i))
                    {
                        linha[i] = DBNull.Value;
                        continue;
                    }

                    object valor = leitor.GetValue(i);
                    Type tipo = tabela.Columns[i].DataType;
                    linha[i] = tipo == typeof(string)
                        ? Convert.ToString(valor, CultureInfo.InvariantCulture)
                        : Convert.ChangeType(valor, tipo, CultureInfo.InvariantCulture);
                }
                tabela.Rows.Add(linha);
            }

            return tabela;
        }

        public static int Executar(string sql, params object?[] parametros)
        {
            using SqliteConnection conexao = Database.ObterConexao();
            conexao.Open();
            using SqliteCommand cmd = Criar(conexao, sql, parametros);
            return cmd.ExecuteNonQuery();
        }

        /// <summary>Executa um INSERT e devolve o Id gerado.</summary>
        public static long Inserir(string sql, params object?[] parametros)
        {
            using SqliteConnection conexao = Database.ObterConexao();
            conexao.Open();
            using SqliteCommand cmd = Criar(conexao, sql.TrimEnd().TrimEnd(';') + "; SELECT last_insert_rowid();", parametros);
            return Convert.ToInt64(cmd.ExecuteScalar());
        }

        public static object? Escalar(string sql, params object?[] parametros)
        {
            using SqliteConnection conexao = Database.ObterConexao();
            conexao.Open();
            using SqliteCommand cmd = Criar(conexao, sql, parametros);
            object? valor = cmd.ExecuteScalar();
            return valor == DBNull.Value ? null : valor;
        }

        public static long Numero(string sql, params object?[] parametros)
            => Convert.ToInt64(Escalar(sql, parametros) ?? 0L);

        public static decimal Valor(string sql, params object?[] parametros)
            => Convert.ToDecimal(Escalar(sql, parametros) ?? 0m, CultureInfo.InvariantCulture);

        /// <summary>Converte texto vazio em NULL do banco.</summary>
        public static object Nulo(string? texto)
            => string.IsNullOrWhiteSpace(texto) ? DBNull.Value : texto.Trim();

        public static object Nulo(int? numero)
            => numero.HasValue && numero.Value > 0 ? numero.Value : DBNull.Value;

        public static string Data(DateTime data) => data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static SqliteCommand Criar(SqliteConnection conexao, string sql, object?[] parametros)
        {
            if (parametros.Length % 2 != 0)
                throw new ArgumentException("Os parâmetros devem vir em pares nome/valor.");

            SqliteCommand cmd = conexao.CreateCommand();
            cmd.CommandText = sql;
            for (int i = 0; i < parametros.Length; i += 2)
            {
                object valor = parametros[i + 1] ?? DBNull.Value;
                // O provedor grava decimal como texto; como REAL a soma e a
                // ordenação no SQLite funcionam direto.
                if (valor is decimal d) valor = (double)d;
                cmd.Parameters.AddWithValue((string)parametros[i]!, valor);
            }
            return cmd;
        }

        private static Type TipoColuna(SqliteDataReader leitor, int indice)
        {
            // Para colunas calculadas (SUM, COUNT...) o SQLite informa o tipo do
            // primeiro valor, que pode mudar entre linhas. Por isso todo número
            // vira decimal: não perde casas e Convert.ToInt32 continua funcionando.
            string tipo;
            try { tipo = leitor.GetDataTypeName(indice).ToUpperInvariant(); }
            catch { return typeof(string); }

            if (tipo.Contains("INT") || tipo.Contains("REAL") ||
                tipo.Contains("FLOA") || tipo.Contains("DOUB") || tipo.Contains("NUM"))
                return typeof(decimal);
            return typeof(string);
        }
    }
}
