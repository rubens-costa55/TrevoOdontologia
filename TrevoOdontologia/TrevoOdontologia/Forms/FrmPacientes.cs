using System;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms
{
    public class FrmPacientes : TelaTrevo
    {
        public static readonly string[] Convenios =
            { "Particular", "Amil", "Bradesco Saúde", "SulAmérica", "Unimed", "OdontoPrev", "Porto Seguro", "Hapvida" };

        public static readonly string[] Ufs =
        {
            "", "AC", "AL", "AP", "AM", "BA", "CE", "DF", "ES", "GO", "MA", "MT", "MS", "MG", "PA", "PB",
            "PR", "PE", "PI", "RJ", "RN", "RS", "RO", "RR", "SC", "SP", "SE", "TO"
        };

        private readonly DataGridView grade;
        private readonly TextBox txtPesquisa;
        private readonly Label lblTotal;
        private string filtro = "Ativos";

        public FrmPacientes() : base("Pacientes", "Cadastro e acompanhamento dos pacientes.")
        {
            AdicionarAcao("+  Novo paciente", (_, _) => { if (EditarPaciente(this, 0)) Carregar(); });
            AdicionarAcao("Inativar / Reativar", (_, _) => ComPaciente(AlternarAtivo), false);
            AdicionarAcao("Editar", (_, _) => ComPaciente(id => { if (EditarPaciente(this, id)) Carregar(); }), false);
            AdicionarAcao("Abrir prontuário", (_, _) => ComPaciente(id => TrevoNavegacao.AbrirProntuario(this, id)), false);

            var barra = CriarBarraFiltros();
            txtPesquisa = CriarPesquisa(barra, "Pesquisar por nome, CPF ou telefone...", Carregar, 340);
            CriarFiltrosAba(barra, new[] { "Ativos", "Particular", "Convênio", "Inativos", "Todos" }, f => { filtro = f; Carregar(); });

            lblTotal = Tema.Rotulo("", 9F, cor: Tema.TextoSuave);
            lblTotal.Dock = DockStyle.Bottom;
            lblTotal.Padding = new Padding(2, 8, 0, 0);
            Corpo.Controls.Add(lblTotal);

            grade = CriarGrade(Corpo);
            grade.CellPainting += (_, e) => Tema.PintarStatus(grade, e, "Status");
            grade.CellDoubleClick += (_, e) =>
            {
                if (e.RowIndex >= 0) TrevoNavegacao.AbrirProntuario(this, Convert.ToInt32(grade.Rows[e.RowIndex].Cells["Id"].Value));
            };
            grade.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; ComPaciente(id => TrevoNavegacao.AbrirProntuario(this, id)); }
            };

            Load += (_, _) => { Carregar(); txtPesquisa.Focus(); };
        }

        private void ComPaciente(Action<int> acao)
        {
            if (grade.CurrentRow == null || grade.SelectedRows.Count == 0)
            {
                Tema.Aviso("Selecione um paciente na tabela.");
                return;
            }
            acao(Convert.ToInt32(grade.CurrentRow.Cells["Id"].Value));
        }

        private void Carregar()
        {
            try
            {
                string termo = txtPesquisa.Text.Trim();
                string numeros = Regex.Replace(termo, @"\D", "");
                DataTable t = Db.Tabela(@"
                    SELECT P.Id, P.NomeCompleto AS Nome, COALESCE(P.CPF, '') AS CPF, P.DataNascimento,
                           COALESCE(P.Telefone, '') AS Telefone,
                           COALESCE(NULLIF(P.Convenio, ''), 'Particular') AS Convenio,
                           (SELECT MAX(A.DataConsulta) FROM Agendamentos A
                             WHERE A.PacienteId = P.Id AND A.Status = 'Realizada') AS Ultima,
                           CASE P.Ativo WHEN 1 THEN 'Ativo' ELSE 'Inativo' END AS Status
                    FROM Pacientes P
                    WHERE ($t = '' OR P.NomeCompleto LIKE $l OR P.Telefone LIKE $l
                           OR ($n <> '' AND (P.CPF LIKE $ln OR REPLACE(REPLACE(REPLACE(P.Telefone, '(', ''), ')', ''), '-', '') LIKE $ln)))
                      AND CASE $f
                            WHEN 'Ativos' THEN P.Ativo = 1
                            WHEN 'Inativos' THEN P.Ativo = 0
                            WHEN 'Particular' THEN P.Ativo = 1 AND COALESCE(NULLIF(P.Convenio, ''), 'Particular') = 'Particular'
                            WHEN 'Convênio' THEN P.Ativo = 1 AND COALESCE(NULLIF(P.Convenio, ''), 'Particular') <> 'Particular'
                            ELSE 1 END
                    ORDER BY P.Ativo DESC, P.NomeCompleto;",
                    "$t", termo, "$l", "%" + termo + "%", "$n", numeros, "$ln", "%" + numeros + "%", "$f", filtro);

                t.Columns.Add("Idade", typeof(string));
                t.Columns.Add("UltimaBr", typeof(string));
                foreach (DataRow r in t.Rows)
                {
                    int idade = Tema.Idade(r["DataNascimento"]);
                    r["Idade"] = idade < 0 ? "" : idade + " anos";
                    r["CPF"] = Tema.FormatarCpf(r["CPF"]);
                    r["UltimaBr"] = Tema.DataBr(r["Ultima"]);
                }

                grade.DataSource = t;
                Tema.Colunas(grade, ("Nome", "Nome"), ("Idade", "Idade"), ("CPF", "CPF"), ("Telefone", "Telefone"),
                    ("Convenio", "Convênio"), ("UltimaBr", "Última consulta"), ("Status", "Status"));
                grade.Columns["Nome"]!.FillWeight = 180;
                grade.ClearSelection();
                lblTotal.Text = $"{t.Rows.Count} paciente(s)  ·  Dê dois cliques para abrir o prontuário.";
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível carregar os pacientes.", ex);
            }
        }

        private void AlternarAtivo(int id)
        {
            var linha = grade.CurrentRow!;
            bool ativo = Convert.ToString(linha.Cells["Status"].Value) == "Ativo";
            string nome = Convert.ToString(linha.Cells["Nome"].Value) ?? "";

            if (ativo)
            {
                if (!Tema.Confirmar($"Inativar {nome}? O histórico é mantido e ele pode ser reativado depois.")) return;
            }
            else
            {
                // CPF é único entre ativos: confere antes de reativar.
                string cpf = Convert.ToString(Db.Escalar("SELECT CPF FROM Pacientes WHERE Id = $id;", "$id", id)) ?? "";
                if (cpf != "" && Db.Numero("SELECT COUNT(*) FROM Pacientes WHERE CPF = $c AND Ativo = 1 AND Id <> $id;",
                        "$c", cpf, "$id", id) > 0)
                {
                    Tema.Aviso("Já existe outro paciente ativo com o mesmo CPF.");
                    return;
                }
                if (!Tema.Confirmar($"Reativar {nome}?")) return;
            }

            Db.Executar("UPDATE Pacientes SET Ativo = $a, AtualizadoEm = CURRENT_TIMESTAMP WHERE Id = $id;",
                "$a", ativo ? 0 : 1, "$id", id);
            Carregar();
        }

        // ================= Janela de cadastro (usada também pela ficha) =================

        public static bool EditarPaciente(IWin32Window dono, int id)
        {
            DataRow? p = null;
            if (id > 0)
            {
                var t = Db.Tabela("SELECT * FROM Pacientes WHERE Id = $id;", "$id", id);
                if (t.Rows.Count == 0) return false;
                p = t.Rows[0];
            }
            string Texto(string coluna) => p?[coluna] as string ?? "";

            using var d = new DialogoCadastro(id == 0 ? "Novo paciente" : "Editar paciente", 620);
            var nome = d.Texto("Nome completo *", Texto("NomeCompleto"), 150);
            var cpf = d.Texto("CPF", Tema.FormatarCpf(Texto("CPF")), 14);
            var nascimento = d.DataDigitada("Nascimento", Tema.DataIso(p?["DataNascimento"]));
            var telefone = d.Texto("Telefone (com DDD)", Texto("Telefone"), 20);
            var email = d.Texto("E-mail", Texto("Email"), 120);
            var convenio = d.Lista("Convênio", Convenios, Texto("Convenio") == "" ? "Particular" : Texto("Convenio"), editavel: true);
            var cep = d.Texto("CEP", Texto("CEP"), 9);
            var logradouro = d.Texto("Logradouro", Texto("Logradouro"), 150);
            var numero = d.Texto("Número", Texto("Numero"), 15);
            var complemento = d.Texto("Complemento", Texto("Complemento"), 80);
            var bairro = d.Texto("Bairro", Texto("Bairro"), 80);
            var cidade = d.Texto("Cidade", Texto("Cidade"), 80);
            var uf = d.Lista("UF", Ufs, Texto("UF"));
            var obs = d.TextoLongo("Observações", Texto("Observacoes"), 60);

            // Máscaras simples enquanto digita.
            cpf.Leave += (_, _) => cpf.Text = Tema.FormatarCpf(Regex.Replace(cpf.Text, @"\D", ""));
            telefone.Leave += (_, _) => telefone.Text = FormatarTelefone(telefone.Text);
            cep.Leave += (_, _) =>
            {
                string n = Regex.Replace(cep.Text, @"\D", "");
                if (n.Length == 8) cep.Text = n[..5] + "-" + n[5..];
            };

            string cpfNumeros = "";
            d.Validar = () =>
            {
                if (nome.Text.Trim().Length < 3) return "Informe o nome completo do paciente.";
                cpfNumeros = Regex.Replace(cpf.Text, @"\D", "");
                if (cpfNumeros != "" && !ValidarCpf(cpfNumeros)) return "O CPF informado não é válido.";
                if (cpfNumeros != "" && Db.Numero(@"SELECT COUNT(*) FROM Pacientes
                        WHERE Ativo = 1 AND Id <> $id AND REPLACE(REPLACE(CPF, '.', ''), '-', '') = $c;",
                        "$id", id, "$c", cpfNumeros) > 0)
                    return "Já existe um paciente ativo com esse CPF.";
                if (!DialogoCadastro.LerData(nascimento, out DateTime? nasc))
                    return "Data de nascimento inválida. Digite no formato dia/mês/ano, por exemplo 15/03/1990.";
                if (nasc > DateTime.Today) return "A data de nascimento não pode ser futura.";
                string fone = Regex.Replace(telefone.Text, @"\D", "");
                if (fone != "" && fone.Length is < 10 or > 11) return "Informe o telefone com DDD, por exemplo (11) 98765-4321.";
                if (email.Text.Trim() != "" && !Regex.IsMatch(email.Text.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                    return "O e-mail informado não é válido.";
                return null;
            };

            if (d.ShowDialog(dono) != DialogResult.OK) return false;

            object[] parametros =
            {
                "$nome", nome.Text.Trim(), "$cpf", Db.Nulo(cpfNumeros),
                "$nasc", DialogoCadastro.LerData(nascimento, out DateTime? dataNasc) && dataNasc.HasValue ? (object)Db.Data(dataNasc.Value) : DBNull.Value,
                "$tel", Db.Nulo(FormatarTelefone(telefone.Text)), "$email", Db.Nulo(email.Text),
                "$conv", Db.Nulo(convenio.Text), "$cep", Db.Nulo(cep.Text), "$log", Db.Nulo(logradouro.Text),
                "$num", Db.Nulo(numero.Text), "$comp", Db.Nulo(complemento.Text), "$bairro", Db.Nulo(bairro.Text),
                "$cid", Db.Nulo(cidade.Text), "$uf", Db.Nulo(uf.Text), "$obs", Db.Nulo(obs.Text), "$id", id
            };

            try
            {
                if (id == 0)
                    Db.Executar(@"INSERT INTO Pacientes
                        (NomeCompleto, CPF, DataNascimento, Telefone, Email, Convenio, CEP, Logradouro, Numero,
                         Complemento, Bairro, Cidade, UF, Observacoes)
                        VALUES ($nome, $cpf, $nasc, $tel, $email, $conv, $cep, $log, $num, $comp, $bairro, $cid, $uf, $obs);", parametros);
                else
                    Db.Executar(@"UPDATE Pacientes SET NomeCompleto = $nome, CPF = $cpf, DataNascimento = $nasc,
                        Telefone = $tel, Email = $email, Convenio = $conv, CEP = $cep, Logradouro = $log, Numero = $num,
                        Complemento = $comp, Bairro = $bairro, Cidade = $cid, UF = $uf, Observacoes = $obs,
                        AtualizadoEm = CURRENT_TIMESTAMP
                        WHERE Id = $id;", parametros);
                return true;
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível salvar o paciente.", ex);
                return false;
            }
        }

        private static string FormatarTelefone(string texto)
        {
            string n = Regex.Replace(texto ?? "", @"\D", "");
            return n.Length switch
            {
                11 => $"({n[..2]}) {n[2..7]}-{n[7..]}",
                10 => $"({n[..2]}) {n[2..6]}-{n[6..]}",
                _ => (texto ?? "").Trim()
            };
        }

        private static bool ValidarCpf(string cpf)
        {
            if (cpf.Length != 11 || cpf.Distinct().Count() == 1) return false;

            int soma = 0;
            for (int i = 0; i < 9; i++) soma += (cpf[i] - '0') * (10 - i);
            int resto = soma % 11;
            if ((resto < 2 ? 0 : 11 - resto) != cpf[9] - '0') return false;

            soma = 0;
            for (int i = 0; i < 10; i++) soma += (cpf[i] - '0') * (11 - i);
            resto = soma % 11;
            return (resto < 2 ? 0 : 11 - resto) == cpf[10] - '0';
        }
    }
}
