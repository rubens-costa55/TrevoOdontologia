using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Microsoft.Data.Sqlite;
using TrevoOdontologia.Data;

namespace TrevoOdontologia.Services
{
    /// <summary>
    /// Backup do sistema: um .zip com o banco de dados e a pasta de documentos.
    /// Feito automaticamente uma vez por dia e guardando os últimos 30.
    /// </summary>
    public static class BackupService
    {
        public const int QuantidadeGuardada = 30;
        private const string Prefixo = "Trevo_backup_";
        private const string ChavePasta = "BackupPasta";
        private const string ChaveUltimo = "BackupUltimo";

        public static string PastaPadrao => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Trevo Odontologia - Backups");

        public static string Pasta
        {
            get => Database.LerConfiguracao(ChavePasta) is { Length: > 0 } p ? p : PastaPadrao;
            set => Database.GravarConfiguracao(ChavePasta, value);
        }

        /// <summary>Data e hora do último backup feito com sucesso.</summary>
        public static DateTime? Ultimo
            => DateTime.TryParse(Database.LerConfiguracao(ChaveUltimo), CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime d) ? d : null;

        public static bool FeitoHoje => Ultimo?.Date == DateTime.Today;

        /// <summary>Faz o backup e devolve o caminho do arquivo criado.</summary>
        public static string Fazer(string? sufixo = null)
        {
            string pasta = Pasta;
            Directory.CreateDirectory(pasta);

            DateTime agora = DateTime.Now;
            string nome = $"{Prefixo}{agora:yyyy-MM-dd_HH-mm-ss}{sufixo}.zip";
            string destino = Path.Combine(pasta, nome);
            string temporario = Path.Combine(Path.GetTempPath(), $"trevo_{Guid.NewGuid():N}.db");

            try
            {
                // Cópia consistente do banco mesmo com o sistema aberto (API de backup do SQLite).
                using (var origem = Database.ObterConexao())
                using (var copia = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = temporario, Pooling = false }.ToString()))
                {
                    origem.Open();
                    copia.Open();
                    origem.BackupDatabase(copia);
                }

                string parcial = destino + ".parcial";
                using (var zip = ZipFile.Open(parcial, ZipArchiveMode.Create))
                {
                    zip.CreateEntryFromFile(temporario, "trevo.db", CompressionLevel.Optimal);

                    string docs = Database.PastaDocumentos;
                    if (Directory.Exists(docs))
                    {
                        foreach (string arquivo in Directory.EnumerateFiles(docs, "*", SearchOption.AllDirectories))
                        {
                            string relativo = Path.GetRelativePath(docs, arquivo).Replace('\\', '/');
                            zip.CreateEntryFromFile(arquivo, "Documentos/" + relativo, CompressionLevel.Optimal);
                        }
                    }

                    var info = zip.CreateEntry("LEIA-ME.txt");
                    using var escrita = new StreamWriter(info.Open());
                    escrita.WriteLine("Backup do Trevo Odontologia");
                    escrita.WriteLine($"Criado em: {agora:dd/MM/yyyy HH:mm:ss} no computador {Environment.MachineName}");
                    escrita.WriteLine("Para restaurar: Configurações > Backup > Restaurar de arquivo.");
                    escrita.WriteLine("ATENÇÃO: contém dados de saúde de pacientes. Guarde em local seguro.");
                }
                // Só aparece com o nome final quando está completo.
                File.Move(parcial, destino, true);

                Database.GravarConfiguracao(ChaveUltimo, agora.ToString("s", CultureInfo.InvariantCulture));
                ApagarAntigos(pasta);
                return destino;
            }
            finally
            {
                try { File.Delete(temporario); } catch { /* arquivo temporário */ }
            }
        }

        /// <summary>Backups existentes na pasta, do mais novo para o mais antigo.</summary>
        public static List<FileInfo> Listar()
        {
            var pasta = new DirectoryInfo(Pasta);
            return pasta.Exists
                ? pasta.GetFiles(Prefixo + "*.zip").OrderByDescending(f => f.Name).ToList()
                : new List<FileInfo>();
        }

        private static void ApagarAntigos(string pasta)
        {
            // Os backups feitos antes de uma restauração não entram na conta.
            var automaticos = new DirectoryInfo(pasta).GetFiles(Prefixo + "*.zip")
                .Where(f => !f.Name.Contains("_antes_"))
                .OrderByDescending(f => f.Name)
                .Skip(QuantidadeGuardada);
            foreach (var antigo in automaticos)
            {
                try { antigo.Delete(); } catch { /* tenta de novo no próximo backup */ }
            }
        }

        /// <summary>
        /// Substitui os dados atuais pelos do backup. Antes, guarda uma cópia
        /// dos dados atuais. Depois disso o programa precisa ser reiniciado.
        /// </summary>
        public static void Restaurar(string arquivoZip)
        {
            string extraido = Path.Combine(Path.GetTempPath(), $"trevo_restaurar_{Guid.NewGuid():N}");
            Directory.CreateDirectory(extraido);
            try
            {
                using (var zip = ZipFile.OpenRead(arquivoZip))
                {
                    if (zip.GetEntry("trevo.db") == null)
                        throw new InvalidDataException("Este arquivo não é um backup do Trevo Odontologia.");

                    string raiz = Path.GetFullPath(extraido) + Path.DirectorySeparatorChar;
                    foreach (var entrada in zip.Entries)
                    {
                        if (string.IsNullOrEmpty(entrada.Name)) continue;
                        string caminho = Path.GetFullPath(Path.Combine(extraido, entrada.FullName));
                        if (!caminho.StartsWith(raiz, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("O arquivo de backup está corrompido.");
                        Directory.CreateDirectory(Path.GetDirectoryName(caminho)!);
                        entrada.ExtractToFile(caminho, true);
                    }
                }

                // Confere se o banco do backup abre e está íntegro antes de trocar.
                string bancoNovo = Path.Combine(extraido, "trevo.db");
                using (var teste = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = bancoNovo, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString()))
                {
                    teste.Open();
                    using var cmd = teste.CreateCommand();
                    cmd.CommandText = "PRAGMA integrity_check;";
                    if (!string.Equals(cmd.ExecuteScalar() as string, "ok", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("O banco de dados deste backup está danificado.");
                }

                // Segurança: guarda como estava antes de restaurar.
                Fazer("_antes_restauracao");

                SqliteConnection.ClearAllPools();
                foreach (string extra in new[] { "-wal", "-shm" })
                    if (File.Exists(Database.CaminhoBanco + extra)) File.Delete(Database.CaminhoBanco + extra);
                File.Copy(bancoNovo, Database.CaminhoBanco, true);

                string docsAtuais = Database.PastaDocumentos;
                string docsBackup = Path.Combine(extraido, "Documentos");
                if (Directory.Exists(docsAtuais)) Directory.Delete(docsAtuais, true);
                Directory.CreateDirectory(docsAtuais);
                if (Directory.Exists(docsBackup))
                {
                    foreach (string arquivo in Directory.EnumerateFiles(docsBackup, "*", SearchOption.AllDirectories))
                    {
                        string destino = Path.Combine(docsAtuais, Path.GetRelativePath(docsBackup, arquivo));
                        Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
                        File.Copy(arquivo, destino, true);
                    }
                }
            }
            finally
            {
                try { Directory.Delete(extraido, true); } catch { /* pasta temporária */ }
            }
        }
    }
}
