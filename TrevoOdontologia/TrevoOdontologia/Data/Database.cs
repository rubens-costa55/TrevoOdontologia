using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace TrevoOdontologia.Data
{
    public static class Database
    {
        // TREVO_DADOS permite usar outra pasta (por exemplo, um banco de testes).
        private static readonly string PastaBanco =
            Environment.GetEnvironmentVariable("TREVO_DADOS") is { Length: > 0 } pasta
                ? pasta
                : Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "TrevoOdontologia");

        public static readonly string CaminhoBanco = Path.Combine(
            PastaBanco,
            "trevo.db");

        /// <summary>Pasta onde ficam as cópias dos documentos anexados.</summary>
        public static string PastaDocumentos => Path.Combine(PastaBanco, "Documentos");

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

        public static string? LerConfiguracao(string chave)
            => Db.Escalar("SELECT Valor FROM Configuracoes WHERE Chave = $c;", "$c", chave) as string;

        public static void GravarConfiguracao(string chave, string? valor)
            => Db.Executar(@"INSERT INTO Configuracoes (Chave, Valor) VALUES ($c, $v)
                             ON CONFLICT (Chave) DO UPDATE SET Valor = excluded.Valor;", "$c", chave, "$v", valor);

        public static void Inicializar()
        {
            Directory.CreateDirectory(PastaBanco);
            Directory.CreateDirectory(PastaDocumentos);

            using SqliteConnection conexao = ObterConexao();
            conexao.Open();

            using SqliteTransaction transacao = conexao.BeginTransaction();

            try
            {
                Executar(conexao, transacao, Esquema);

                // Colunas adicionadas depois da primeira versão do banco.
                AdicionarColuna(conexao, transacao, "Usuarios", "Perfil", "TEXT NOT NULL DEFAULT 'Administrador'");
                AdicionarColuna(conexao, transacao, "Usuarios", "Email", "TEXT NULL");
                AdicionarColuna(conexao, transacao, "Usuarios", "TrocarSenha", "INTEGER NOT NULL DEFAULT 0");
                AdicionarColuna(conexao, transacao, "Pacientes", "Convenio", "TEXT NULL");
                AdicionarColuna(conexao, transacao, "Agendamentos", "ProfissionalId", "INTEGER NULL REFERENCES Profissionais(Id)");
                AdicionarColuna(conexao, transacao, "Agendamentos", "Cadeira", "TEXT NULL");
                AdicionarColuna(conexao, transacao, "Lancamentos", "OrcamentoId", "INTEGER NULL REFERENCES Orcamentos(Id)");

                DadosIniciais(conexao, transacao);

                transacao.Commit();
            }
            catch
            {
                transacao.Rollback();
                throw;
            }
        }

        private const string Esquema = @"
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

            CREATE TABLE IF NOT EXISTS PerfilPermissoes
            (
                Perfil TEXT NOT NULL,
                Modulo TEXT NOT NULL,
                PRIMARY KEY (Perfil, Modulo)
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

            CREATE TABLE IF NOT EXISTS Profissionais
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Nome TEXT NOT NULL,
                CRO TEXT NULL,
                Especialidade TEXT NULL,
                Funcao TEXT NOT NULL DEFAULT 'Dentista',
                Telefone TEXT NULL,
                Email TEXT NULL,
                Cor TEXT NULL,
                Ativo INTEGER NOT NULL DEFAULT 1,
                CriadoEm TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS Agendamentos
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PacienteId INTEGER NOT NULL,
                DataConsulta TEXT NOT NULL,
                Hora TEXT NOT NULL,
                DuracaoMinutos INTEGER NOT NULL DEFAULT 60,
                Procedimento TEXT NOT NULL,
                Profissional TEXT NOT NULL,
                Status TEXT NOT NULL DEFAULT 'Agendada',
                Observacoes TEXT,
                CriadoEm TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                AtualizadoEm TEXT,
                FOREIGN KEY (PacienteId) REFERENCES Pacientes(Id)
            );

            CREATE INDEX IF NOT EXISTS IX_Agendamentos_Data
            ON Agendamentos(DataConsulta);

            -- Catálogo de procedimentos com valor de referência.
            CREATE TABLE IF NOT EXISTS Procedimentos
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Nome TEXT NOT NULL COLLATE NOCASE UNIQUE,
                ValorPadrao REAL NOT NULL DEFAULT 0,
                Ativo INTEGER NOT NULL DEFAULT 1
            );

            -- Itens do plano de tratamento de cada paciente.
            CREATE TABLE IF NOT EXISTS TratamentoItens
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PacienteId INTEGER NOT NULL REFERENCES Pacientes(Id),
                Procedimento TEXT NOT NULL,
                Dente TEXT NULL,
                Valor REAL NOT NULL DEFAULT 0,
                ProfissionalId INTEGER NULL REFERENCES Profissionais(Id),
                Status TEXT NOT NULL DEFAULT 'Pendente',
                Observacoes TEXT NULL,
                CriadoEm TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                RealizadoEm TEXT NULL
            );

            CREATE INDEX IF NOT EXISTS IX_TratamentoItens_Paciente
            ON TratamentoItens(PacienteId);

            -- Situação atual de cada dente (numeração FDI).
            CREATE TABLE IF NOT EXISTS Odontograma
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PacienteId INTEGER NOT NULL REFERENCES Pacientes(Id),
                Dente INTEGER NOT NULL,
                Situacao TEXT NOT NULL,
                ProfissionalId INTEGER NULL REFERENCES Profissionais(Id),
                Data TEXT NOT NULL,
                Observacoes TEXT NULL,
                UNIQUE (PacienteId, Dente)
            );

            CREATE TABLE IF NOT EXISTS Anamneses
            (
                PacienteId INTEGER PRIMARY KEY REFERENCES Pacientes(Id),
                CondicaoSaude TEXT NULL,
                Doencas TEXT NULL,
                UsaMedicamentos INTEGER NOT NULL DEFAULT 0,
                Medicamentos TEXT NULL,
                Alergias TEXT NULL,
                Observacoes TEXT NULL,
                AtualizadoEm TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );

            -- Evoluções clínicas (histórico do prontuário).
            CREATE TABLE IF NOT EXISTS Evolucoes
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PacienteId INTEGER NOT NULL REFERENCES Pacientes(Id),
                Data TEXT NOT NULL,
                ProfissionalId INTEGER NULL REFERENCES Profissionais(Id),
                Texto TEXT NOT NULL,
                CriadoEm TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );

            -- Receitas e despesas da clínica.
            CREATE TABLE IF NOT EXISTS Lancamentos
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Tipo TEXT NOT NULL CHECK (Tipo IN ('Receita', 'Despesa')),
                Descricao TEXT NOT NULL,
                PacienteId INTEGER NULL REFERENCES Pacientes(Id),
                Categoria TEXT NULL,
                Valor REAL NOT NULL,
                Vencimento TEXT NOT NULL,
                DataPagamento TEXT NULL,
                FormaPagamento TEXT NULL,
                Status TEXT NOT NULL DEFAULT 'Pendente',
                TratamentoItemId INTEGER NULL REFERENCES TratamentoItens(Id),
                CriadoEm TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );

            CREATE INDEX IF NOT EXISTS IX_Lancamentos_Vencimento
            ON Lancamentos(Vencimento);

            CREATE TABLE IF NOT EXISTS Documentos
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PacienteId INTEGER NOT NULL REFERENCES Pacientes(Id),
                Nome TEXT NOT NULL,
                Categoria TEXT NOT NULL,
                Arquivo TEXT NOT NULL,
                DataDocumento TEXT NOT NULL,
                CriadoEm TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS ModelosMensagem
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Nome TEXT NOT NULL UNIQUE,
                Texto TEXT NOT NULL
            );

            -- Orçamentos (proposta de tratamento com forma de pagamento).
            CREATE TABLE IF NOT EXISTS Orcamentos
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PacienteId INTEGER NOT NULL REFERENCES Pacientes(Id),
                ProfissionalId INTEGER NULL REFERENCES Profissionais(Id),
                Data TEXT NOT NULL,
                Validade TEXT NOT NULL,
                Subtotal REAL NOT NULL DEFAULT 0,
                Desconto REAL NOT NULL DEFAULT 0,
                Total REAL NOT NULL DEFAULT 0,
                Entrada REAL NOT NULL DEFAULT 0,
                Parcelas INTEGER NOT NULL DEFAULT 1,
                PrimeiroVencimento TEXT NOT NULL,
                FormaPagamento TEXT NULL,
                Status TEXT NOT NULL DEFAULT 'Em aberto',
                Observacoes TEXT NULL,
                AprovadoEm TEXT NULL,
                CriadoEm TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS OrcamentoItens
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                OrcamentoId INTEGER NOT NULL REFERENCES Orcamentos(Id) ON DELETE CASCADE,
                TratamentoItemId INTEGER NULL REFERENCES TratamentoItens(Id),
                Procedimento TEXT NOT NULL,
                Dente TEXT NULL,
                Valor REAL NOT NULL
            );

            -- Horário de atendimento de cada profissional por dia da semana (0 = domingo).
            CREATE TABLE IF NOT EXISTS HorariosProfissional
            (
                ProfissionalId INTEGER NOT NULL REFERENCES Profissionais(Id),
                DiaSemana INTEGER NOT NULL,
                Inicio TEXT NOT NULL,
                Fim TEXT NOT NULL,
                PRIMARY KEY (ProfissionalId, DiaSemana)
            );

            -- Bloqueios da agenda (almoço, folga, férias). Profissional nulo = clínica toda.
            CREATE TABLE IF NOT EXISTS Bloqueios
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                ProfissionalId INTEGER NULL REFERENCES Profissionais(Id),
                DataInicio TEXT NOT NULL,
                DataFim TEXT NOT NULL,
                HoraInicio TEXT NOT NULL,
                HoraFim TEXT NOT NULL,
                Motivo TEXT NOT NULL
            );

            -- Estoque de materiais.
            CREATE TABLE IF NOT EXISTS Materiais
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Nome TEXT NOT NULL COLLATE NOCASE UNIQUE,
                Categoria TEXT NULL,
                Unidade TEXT NOT NULL DEFAULT 'un',
                Quantidade REAL NOT NULL DEFAULT 0,
                Minimo REAL NOT NULL DEFAULT 0,
                Ativo INTEGER NOT NULL DEFAULT 1,
                CriadoEm TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );

            CREATE TABLE IF NOT EXISTS MovimentacoesEstoque
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                MaterialId INTEGER NOT NULL REFERENCES Materiais(Id),
                Data TEXT NOT NULL,
                Tipo TEXT NOT NULL CHECK (Tipo IN ('Entrada', 'Saída', 'Ajuste')),
                Quantidade REAL NOT NULL,
                Observacao TEXT NULL,
                Usuario TEXT NULL,
                CriadoEm TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );

            -- Preferências do sistema (pasta de backup, último backup...).
            CREATE TABLE IF NOT EXISTS Configuracoes
            (
                Chave TEXT PRIMARY KEY,
                Valor TEXT NULL
            );

            CREATE TABLE IF NOT EXISTS MensagensEnviadas
            (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PacienteId INTEGER NULL REFERENCES Pacientes(Id),
                Modelo TEXT NULL,
                Telefone TEXT NOT NULL,
                Texto TEXT NOT NULL,
                EnviadaEm TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
            );
        ";

        private static void DadosIniciais(SqliteConnection conexao, SqliteTransaction transacao)
        {
            if (Contar(conexao, transacao, "Procedimentos") == 0)
            {
                (string Nome, double Valor)[] procedimentos =
                {
                    ("Avaliação", 150), ("Limpeza", 250), ("Restauração", 350),
                    ("Canal", 1200), ("Coroa", 1500), ("Extração", 300),
                    ("Clareamento", 900), ("Implante", 3500), ("Prótese", 2200),
                    ("Aparelho ortodôntico", 2500), ("Manutenção ortodôntica", 200)
                };

                foreach (var p in procedimentos)
                {
                    using var cmd = Comando(conexao, transacao,
                        "INSERT INTO Procedimentos (Nome, ValorPadrao) VALUES ($n, $v);");
                    cmd.Parameters.AddWithValue("$n", p.Nome);
                    cmd.Parameters.AddWithValue("$v", p.Valor);
                    cmd.ExecuteNonQuery();
                }
            }

            if (Contar(conexao, transacao, "ModelosMensagem") == 0)
            {
                (string Nome, string Texto)[] modelos =
                {
                    ("Confirmação de consulta",
                     "Olá, {nome}! 😊\nA Trevo Odontologia Especializada confirma sua consulta para {data} às {horario} com {profissional}.\nQualquer dúvida, estamos à disposição.\nAté logo!"),
                    ("Lembrete de consulta",
                     "Olá, {nome}! Passando para lembrar da sua consulta amanhã, {data}, às {horario}. Por favor, responda para confirmar. Trevo Odontologia."),
                    ("Retorno",
                     "Olá, {nome}! Já está na hora do seu retorno na Trevo Odontologia. Vamos agendar? Responda esta mensagem com o melhor dia para você."),
                    ("Aniversário",
                     "Feliz aniversário, {nome}! 🎉 Toda a equipe da Trevo Odontologia deseja um ano cheio de sorrisos."),
                    ("Cobrança",
                     "Olá, {nome}. Identificamos uma pendência referente a {procedimento}. Entre em contato conosco para regularizar. Trevo Odontologia."),
                    ("Pós-atendimento",
                     "Olá, {nome}! Como você está após o procedimento de {procedimento}? Qualquer desconforto, fale com a gente. Trevo Odontologia.")
                };

                foreach (var m in modelos)
                {
                    using var cmd = Comando(conexao, transacao,
                        "INSERT INTO ModelosMensagem (Nome, Texto) VALUES ($n, $t);");
                    cmd.Parameters.AddWithValue("$n", m.Nome);
                    cmd.Parameters.AddWithValue("$t", m.Texto);
                    cmd.ExecuteNonQuery();
                }
            }

            // Módulo Estoque, criado depois: libera uma única vez para Recepção e Auxiliar.
            if (Contar(conexao, transacao, "PerfilPermissoes") > 0 &&
                Contar(conexao, transacao, "Configuracoes WHERE Chave = 'MigracaoEstoque'") == 0)
            {
                Executar(conexao, transacao, @"
                    INSERT OR IGNORE INTO PerfilPermissoes (Perfil, Modulo) VALUES ('Recepção', 'Estoque'), ('Auxiliar', 'Estoque');
                    INSERT INTO Configuracoes (Chave, Valor) VALUES ('MigracaoEstoque', '1');");
            }

            if (Contar(conexao, transacao, "PerfilPermissoes") == 0)
            {
                foreach (string perfil in Perfis.Todos)
                {
                    foreach (string modulo in Perfis.ModulosPadrao(perfil))
                    {
                        using var cmd = Comando(conexao, transacao,
                            "INSERT INTO PerfilPermissoes (Perfil, Modulo) VALUES ($p, $m);");
                        cmd.Parameters.AddWithValue("$p", perfil);
                        cmd.Parameters.AddWithValue("$m", modulo);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        private static long Contar(SqliteConnection conexao, SqliteTransaction transacao, string tabela)
        {
            using var cmd = Comando(conexao, transacao, $"SELECT COUNT(*) FROM {tabela};");
            return (long)cmd.ExecuteScalar()!;
        }

        private static void AdicionarColuna(
            SqliteConnection conexao,
            SqliteTransaction transacao,
            string tabela,
            string coluna,
            string definicao)
        {
            using (var info = Comando(conexao, transacao, $"PRAGMA table_info({tabela});"))
            using (var leitor = info.ExecuteReader())
            {
                while (leitor.Read())
                {
                    if (string.Equals(leitor.GetString(1), coluna, StringComparison.OrdinalIgnoreCase))
                        return;
                }
            }

            Executar(conexao, transacao, $"ALTER TABLE {tabela} ADD COLUMN {coluna} {definicao};");
        }

        private static void Executar(SqliteConnection conexao, SqliteTransaction transacao, string sql)
        {
            using var cmd = Comando(conexao, transacao, sql);
            cmd.ExecuteNonQuery();
        }

        private static SqliteCommand Comando(SqliteConnection conexao, SqliteTransaction transacao, string sql)
        {
            SqliteCommand cmd = conexao.CreateCommand();
            cmd.Transaction = transacao;
            cmd.CommandText = sql;
            return cmd;
        }
    }
}
