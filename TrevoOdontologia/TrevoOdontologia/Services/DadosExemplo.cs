using System;
using System.Linq;
using TrevoOdontologia.Data;

namespace TrevoOdontologia.Services
{
    /// <summary>
    /// Dados fictícios para testar o sistema: 5 pacientes, 3 dentistas e
    /// consultas, tratamentos e lançamentos com datas próximas de hoje.
    /// </summary>
    public static class DadosExemplo
    {
        // Marca usada para não carregar os exemplos duas vezes.
        private const string Marcador = "[dados de exemplo]";

        private static bool PacientesCarregados()
            => Db.Numero("SELECT COUNT(*) FROM Pacientes WHERE Observacoes = $m;", "$m", Marcador) > 0;

        private static bool TemMateriais() => Db.Numero("SELECT COUNT(*) FROM Materiais;") > 0;

        public static bool JaCarregados() => PacientesCarregados() && TemMateriais();

        public static string Carregar()
        {
            if (JaCarregados())
                return "Os dados de exemplo já foram carregados antes.";

            // Quem carregou os exemplos antes do módulo de estoque recebe só os materiais.
            if (PacientesCarregados())
            {
                Materiais();
                return "Materiais de exemplo adicionados ao Estoque.";
            }

            DateTime hoje = DateTime.Today;

            // ---------- Profissionais ----------
            int barbara = Profissional("Dra. Bárbara Souza", "SP-123456", "Clínica Geral", "(11) 98765-1001", "barbara@trevo.com.br");
            int ana = Profissional("Dra. Ana Lima", "SP-234567", "Endodontia", "(11) 98765-1002", "ana@trevo.com.br");
            int felipe = Profissional("Dr. Felipe Alves", "SP-345678", "Implantodontia", "(11) 98765-1003", "felipe@trevo.com.br");

            // ---------- Pacientes ----------
            int anaClara = Paciente("Ana Clara Oliveira", "123456789", hoje.AddYears(-28).AddDays(-40), "(11) 98765-4321", "anaclara@email.com", "Particular", "Rua das Flores", "120", "Jardim Paulista", "São Paulo");
            int carlos = Paciente("Carlos Eduardo Silva", "987654321", hoje.AddYears(-41).AddDays(-100), "(11) 91234-5678", "carlos.silva@email.com", "Amil", "Av. Paulista", "1500", "Bela Vista", "São Paulo");
            int juliana = Paciente("Juliana Ferreira Santos", "456789123", hoje.AddYears(-35).AddDays(12), "(11) 99876-5432", "juliana.f@email.com", "Bradesco Saúde", "Rua Augusta", "455", "Consolação", "São Paulo");
            int pedro = Paciente("Pedro Henrique Costa", "321654987", hoje.AddYears(-19).AddDays(-200), "(11) 90123-4567", "pedro.hc@email.com", "Particular", "Rua Vergueiro", "2100", "Vila Mariana", "São Paulo");
            int mariana = Paciente("Mariana Lima Rocha", "654321987", hoje.AddYears(-52).AddDays(-5), "(11) 93210-9876", "mariana.rocha@email.com", "SulAmérica", "Rua Oscar Freire", "88", "Pinheiros", "São Paulo");

            // ---------- Anamnese ----------
            Anamnese(anaClara, "Paciente saudável", "Nenhuma", null, "Dipirona");
            Anamnese(carlos, "Hipertensão controlada", "Hipertensão", "Losartana 50 mg", "Nenhuma");
            Anamnese(juliana, "Saudável, gestante (5º mês)", "Nenhuma", "Ácido fólico", "Nenhuma");
            Anamnese(mariana, "Diabetes tipo 2", "Diabetes", "Metformina", "Penicilina");

            // ---------- Agenda (semana atual) ----------
            Consulta(anaClara, barbara, hoje, "08:00", 60, "Avaliação", "Cadeira 1", "Realizada");
            Consulta(carlos, ana, hoje, "10:00", 90, "Canal", "Cadeira 2", "Confirmada");
            Consulta(juliana, barbara, hoje, "14:00", 60, "Limpeza", "Cadeira 1", "Agendada");
            Consulta(pedro, felipe, hoje, "16:00", 60, "Avaliação", "Cadeira 3", "Agendada");
            Consulta(mariana, felipe, hoje.AddDays(1), "09:00", 120, "Implante", "Cadeira 3", "Agendada");
            Consulta(anaClara, barbara, hoje.AddDays(1), "11:00", 60, "Restauração", "Cadeira 1", "Agendada");
            Consulta(carlos, ana, hoje.AddDays(7), "10:00", 60, "Canal", "Cadeira 2", "Agendada");
            Consulta(mariana, barbara, hoje.AddDays(-7), "15:00", 60, "Avaliação", "Cadeira 1", "Realizada");
            Consulta(pedro, barbara, hoje.AddDays(-3), "09:30", 60, "Limpeza", "Cadeira 1", "Faltou");

            // ---------- Odontograma ----------
            Dente(anaClara, 16, "Cárie", barbara);
            Dente(anaClara, 26, "Restauração", barbara);
            Dente(carlos, 36, "Canal", ana);
            Dente(carlos, 46, "Coroa", ana);
            Dente(mariana, 18, "Ausente", felipe);
            Dente(mariana, 46, "Implante", felipe);
            Dente(mariana, 38, "Extração indicada", felipe);

            // ---------- Planos de tratamento ----------
            int avaliacaoAna = Tratamento(anaClara, "Avaliação", null, 150, barbara, "Realizado", hoje);
            Tratamento(anaClara, "Restauração", "16", 350, barbara, "Pendente", null);
            int canalCarlos = Tratamento(carlos, "Canal", "36", 1200, ana, "Em andamento", null);
            Tratamento(carlos, "Coroa", "36", 1500, ana, "Pendente", null);
            int avaliacaoMariana = Tratamento(mariana, "Avaliação", null, 150, barbara, "Realizado", hoje.AddDays(-7));
            Tratamento(mariana, "Implante", "46", 3500, felipe, "Pendente", null);
            Tratamento(mariana, "Extração", "38", 300, felipe, "Pendente", null);

            // ---------- Financeiro ----------
            Receita("Avaliação", anaClara, 150, hoje, "PIX", avaliacaoAna);
            Receita("Avaliação", mariana, 150, hoje.AddDays(-7), "Cartão de débito", avaliacaoMariana);
            Receita("Canal (dente 36) - entrada", carlos, 600, hoje.AddDays(-2), "Cartão de crédito", canalCarlos);
            Receita("Clareamento", juliana, 900, hoje.AddDays(-12), "Dinheiro", null);
            Db.Executar(@"INSERT INTO Lancamentos (Tipo, Descricao, PacienteId, Categoria, Valor, Vencimento, Status)
                          VALUES ('Receita', 'Canal (dente 36) - restante', $p, 'Tratamento', 600, $v, 'Pendente');",
                "$p", carlos, "$v", Db.Data(hoje.AddDays(15)));
            Db.Executar(@"INSERT INTO Lancamentos (Tipo, Descricao, PacienteId, Categoria, Valor, Vencimento, Status)
                          VALUES ('Receita', 'Limpeza', $p, 'Tratamento', 250, $v, 'Pendente');",
                "$p", pedro, "$v", Db.Data(hoje.AddDays(-10)));
            Despesa("Materiais odontológicos", "Materiais", 780, hoje.AddDays(-5));
            Despesa("Laboratório de prótese", "Laboratório", 450, hoje.AddDays(-1));

            if (!TemMateriais()) Materiais();

            return "Dados de exemplo carregados: 5 pacientes, 3 dentistas, 9 consultas, " +
                   "planos de tratamento, odontograma, lançamentos financeiros e materiais no estoque.";
        }

        private static void Materiais()
        {
            (string nome, string categoria, string unidade, double quantidade, double minimo)[] itens =
            {
                ("Luvas de procedimento (M)", "Descartáveis", "caixa", 12, 5),
                ("Máscaras descartáveis", "Descartáveis", "caixa", 3, 4),
                ("Sugadores descartáveis", "Descartáveis", "pacote", 8, 3),
                ("Anestésico lidocaína 2%", "Anestésicos", "caixa", 2, 3),
                ("Resina composta A2", "Resinas e restauradores", "tubo", 6, 2),
                ("Limas endodônticas K #15-40", "Endodontia", "kit", 0, 1),
                ("Fio dental", "Higiene e limpeza", "un", 40, 10),
                ("Álcool 70%", "Higiene e limpeza", "frasco", 5, 2)
            };
            foreach (var m in itens)
            {
                long id = Db.Inserir("INSERT INTO Materiais (Nome, Categoria, Unidade, Quantidade, Minimo) VALUES ($n, $c, $u, $q, $m);",
                    "$n", m.nome, "$c", m.categoria, "$u", m.unidade, "$q", m.quantidade, "$m", m.minimo);
                if (m.quantidade > 0)
                    Db.Executar(@"INSERT INTO MovimentacoesEstoque (MaterialId, Data, Tipo, Quantidade, Observacao, Usuario)
                                  VALUES ($id, $d, 'Entrada', $q, 'Estoque inicial (exemplo)', 'Sistema');",
                        "$id", id, "$d", Db.Data(DateTime.Today.AddDays(-10)), "$q", m.quantidade);
            }
        }

        // ================= Auxiliares =================

        private static int Profissional(string nome, string cro, string especialidade, string telefone, string email)
            => (int)Db.Inserir(@"INSERT INTO Profissionais (Nome, CRO, Especialidade, Funcao, Telefone, Email)
                                 VALUES ($n, $c, $e, 'Dentista', $t, $m);",
                "$n", nome, "$c", cro, "$e", especialidade, "$t", telefone, "$m", email);

        private static int Paciente(string nome, string baseCpf, DateTime nascimento, string telefone, string email,
            string convenio, string rua, string numero, string bairro, string cidade)
            => (int)Db.Inserir(@"INSERT INTO Pacientes
                    (NomeCompleto, CPF, DataNascimento, Telefone, Email, Convenio, CEP, Logradouro, Numero, Bairro, Cidade, UF, Observacoes)
                    VALUES ($n, $cpf, $d, $t, $e, $c, '01310-100', $r, $num, $b, $cid, 'SP', $obs);",
                // Se o CPF já existir num paciente ativo, cadastra sem CPF.
                "$n", nome, "$cpf", Db.Numero("SELECT COUNT(*) FROM Pacientes WHERE CPF = $c AND Ativo = 1;", "$c", Cpf(baseCpf)) > 0
                    ? DBNull.Value : Cpf(baseCpf), "$d", Db.Data(nascimento), "$t", telefone, "$e", email,
                "$c", convenio, "$r", rua, "$num", numero, "$b", bairro, "$cid", cidade, "$obs", Marcador);

        /// <summary>Completa 9 dígitos com os dígitos verificadores para formar um CPF válido.</summary>
        private static string Cpf(string nove)
        {
            string cpf = nove;
            for (int t = 9; t <= 10; t++)
            {
                int soma = cpf.Select((c, i) => (c - '0') * (t + 1 - i)).Sum();
                int resto = soma % 11;
                cpf += resto < 2 ? "0" : (11 - resto).ToString();
            }
            return cpf;
        }

        private static void Anamnese(int paciente, string condicao, string doencas, string? medicamentos, string alergias)
            => Db.Executar(@"INSERT OR REPLACE INTO Anamneses (PacienteId, CondicaoSaude, Doencas, UsaMedicamentos, Medicamentos, Alergias)
                             VALUES ($p, $c, $d, $u, $m, $a);",
                "$p", paciente, "$c", condicao, "$d", doencas, "$u", medicamentos == null ? 0 : 1,
                "$m", Db.Nulo(medicamentos), "$a", alergias);

        private static void Consulta(int paciente, int profissional, DateTime data, string hora, int duracao,
            string procedimento, string cadeira, string status)
        {
            string nome = Convert.ToString(Db.Escalar("SELECT Nome FROM Profissionais WHERE Id = $id;", "$id", profissional)) ?? "";
            Db.Executar(@"INSERT INTO Agendamentos (PacienteId, DataConsulta, Hora, DuracaoMinutos, Procedimento, ProfissionalId, Profissional, Cadeira, Status)
                          VALUES ($p, $d, $h, $du, $pr, $pf, $nome, $c, $s);",
                "$p", paciente, "$d", Db.Data(data), "$h", hora, "$du", duracao, "$pr", procedimento,
                "$pf", profissional, "$nome", nome, "$c", cadeira, "$s", status);
        }

        private static void Dente(int paciente, int dente, string situacao, int profissional)
            => Db.Executar(@"INSERT OR REPLACE INTO Odontograma (PacienteId, Dente, Situacao, ProfissionalId, Data)
                             VALUES ($p, $d, $s, $pr, $dt);",
                "$p", paciente, "$d", dente, "$s", situacao, "$pr", profissional, "$dt", Db.Data(DateTime.Today.AddDays(-7)));

        private static int Tratamento(int paciente, string procedimento, string? dente, decimal valor, int profissional,
            string status, DateTime? realizado)
            => (int)Db.Inserir(@"INSERT INTO TratamentoItens (PacienteId, Procedimento, Dente, Valor, ProfissionalId, Status, RealizadoEm)
                                 VALUES ($p, $pr, $d, $v, $pf, $s, $r);",
                "$p", paciente, "$pr", procedimento, "$d", Db.Nulo(dente), "$v", valor, "$pf", profissional,
                "$s", status, "$r", realizado.HasValue ? (object)Db.Data(realizado.Value) : DBNull.Value);

        private static void Receita(string descricao, int paciente, decimal valor, DateTime pago, string forma, int? tratamento)
            => Db.Executar(@"INSERT INTO Lancamentos (Tipo, Descricao, PacienteId, Categoria, Valor, Vencimento, DataPagamento, FormaPagamento, Status, TratamentoItemId)
                             VALUES ('Receita', $d, $p, 'Tratamento', $v, $dt, $dt, $f, 'Pago', $t);",
                "$d", descricao, "$p", paciente, "$v", valor, "$dt", Db.Data(pago), "$f", forma,
                "$t", tratamento.HasValue ? (object)tratamento.Value : DBNull.Value);

        private static void Despesa(string descricao, string categoria, decimal valor, DateTime pago)
            => Db.Executar(@"INSERT INTO Lancamentos (Tipo, Descricao, Categoria, Valor, Vencimento, DataPagamento, FormaPagamento, Status)
                             VALUES ('Despesa', $d, $c, $v, $dt, $dt, 'PIX', 'Pago');",
                "$d", descricao, "$c", categoria, "$v", valor, "$dt", Db.Data(pago));
    }
}
