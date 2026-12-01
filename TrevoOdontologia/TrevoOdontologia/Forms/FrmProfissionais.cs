using System;
using System.Data;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms
{
    public class FrmProfissionais : TelaTrevo
    {
        public static readonly string[] Funcoes = { "Dentista", "Auxiliar", "Recepção", "Administrativo" };

        public static readonly string[] Especialidades =
        {
            "Clínica Geral", "Endodontia", "Ortodontia", "Implantodontia", "Periodontia",
            "Odontopediatria", "Prótese", "Cirurgia", "Estética", "Radiologia"
        };

        private readonly DataGridView grade;
        private readonly TextBox txtPesquisa;
        private readonly Label lblTotal;
        private string filtro = "Todos";

        public FrmProfissionais() : base("Profissionais", "Cadastro da equipe clínica e administrativa.")
        {
            AdicionarAcao("+  Novo profissional", (_, _) => Editar(0));
            AdicionarAcao("Ativar / Inativar", (_, _) => AlternarAtivo(), false);
            AdicionarAcao("Editar", (_, _) =>
            {
                if (IdSelecionado() == 0) Tema.Aviso("Selecione um profissional na tabela.");
                else Editar(IdSelecionado());
            }, false);

            var barra = CriarBarraFiltros();
            txtPesquisa = CriarPesquisa(barra, "Pesquisar por nome, CRO ou especialidade...", Carregar);
            CriarFiltrosAba(barra, new[] { "Todos", "Ativos", "Inativos" }, f => { filtro = f; Carregar(); });

            lblTotal = Tema.Rotulo("", 9F, cor: Tema.TextoSuave);
            lblTotal.Dock = DockStyle.Bottom;
            lblTotal.Padding = new Padding(2, 8, 0, 0);
            Corpo.Controls.Add(lblTotal);

            grade = CriarGrade(Corpo);
            grade.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Editar(IdSelecionado()); };
            grade.CellPainting += (_, e) => Tema.PintarStatus(grade, e, "Status");

            Load += (_, _) => Carregar();
        }

        private void Carregar()
        {
            try
            {
                string termo = txtPesquisa.Text.Trim();
                DataTable tabela = Db.Tabela(@"
                    SELECT Id, Nome,
                           COALESCE(CRO, '—') AS CRO,
                           COALESCE(Especialidade, '—') AS Especialidade,
                           Funcao,
                           COALESCE(Telefone, '') AS Telefone,
                           COALESCE(Email, '') AS Email,
                           CASE Ativo WHEN 1 THEN 'Ativo' ELSE 'Inativo' END AS Status
                    FROM Profissionais
                    WHERE ($termo = '' OR Nome LIKE $like OR CRO LIKE $like OR Especialidade LIKE $like)
                      AND ($filtro = 'Todos'
                           OR ($filtro = 'Ativos' AND Ativo = 1)
                           OR ($filtro = 'Inativos' AND Ativo = 0))
                    ORDER BY Ativo DESC, Nome;",
                    "$termo", termo, "$like", "%" + termo + "%", "$filtro", filtro);

                grade.DataSource = tabela;
                Tema.Colunas(grade,
                    ("Nome", "Nome"), ("CRO", "CRO"), ("Especialidade", "Especialidade"),
                    ("Funcao", "Função"), ("Telefone", "Telefone"), ("Email", "E-mail"), ("Status", "Status"));
                grade.ClearSelection();
                lblTotal.Text = $"{tabela.Rows.Count} profissional(is)";
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível carregar os profissionais.", ex);
            }
        }

        private int IdSelecionado()
            => grade.CurrentRow == null || grade.SelectedRows.Count == 0
                ? 0
                : Convert.ToInt32(grade.CurrentRow.Cells["Id"].Value);

        private void Editar(int id)
        {
            DataRow? atual = null;
            if (id > 0)
            {
                DataTable t = Db.Tabela("SELECT * FROM Profissionais WHERE Id = $id;", "$id", id);
                if (t.Rows.Count == 0) return;
                atual = t.Rows[0];
            }

            using var d = new DialogoCadastro(id == 0 ? "Novo profissional" : "Editar profissional");
            var nome = d.Texto("Nome *", atual?["Nome"] as string, 120);
            var funcao = d.Lista("Função *", Funcoes, atual?["Funcao"] as string ?? "Dentista");
            var cro = d.Texto("CRO", atual?["CRO"] as string, 20);
            var especialidade = d.Lista("Especialidade", Especialidades, atual?["Especialidade"] as string, editavel: true);
            var telefone = d.Texto("Telefone", atual?["Telefone"] as string, 20);
            var email = d.Texto("E-mail", atual?["Email"] as string, 120);

            d.Validar = () =>
            {
                if (nome.Text.Trim().Length < 3) return "Informe o nome do profissional.";
                if (funcao.Text == "Dentista" && cro.Text.Trim() == "") return "Informe o CRO do dentista.";
                if (email.Text.Trim() != "" && !Regex.IsMatch(email.Text.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                    return "O e-mail informado não é válido.";
                return null;
            };

            if (d.ShowDialog(this) != DialogResult.OK) return;

            object[] parametros =
            {
                "$nome", nome.Text.Trim(), "$funcao", funcao.Text, "$cro", Db.Nulo(cro.Text),
                "$esp", Db.Nulo(especialidade.Text), "$tel", Db.Nulo(telefone.Text),
                "$email", Db.Nulo(email.Text), "$id", id
            };

            try
            {
                if (id == 0)
                    Db.Executar(@"INSERT INTO Profissionais (Nome, Funcao, CRO, Especialidade, Telefone, Email)
                                  VALUES ($nome, $funcao, $cro, $esp, $tel, $email);", parametros);
                else
                    Db.Executar(@"UPDATE Profissionais SET Nome = $nome, Funcao = $funcao, CRO = $cro,
                                  Especialidade = $esp, Telefone = $tel, Email = $email WHERE Id = $id;", parametros);
                Carregar();
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível salvar o profissional.", ex);
            }
        }

        private void AlternarAtivo()
        {
            int id = IdSelecionado();
            if (id == 0)
            {
                Tema.Aviso("Selecione um profissional na tabela.");
                return;
            }

            bool ativo = Convert.ToString(grade.CurrentRow!.Cells["Status"].Value) == "Ativo";
            string nome = Convert.ToString(grade.CurrentRow.Cells["Nome"].Value) ?? "";
            if (!Tema.Confirmar(ativo
                    ? $"Inativar {nome}? Ele deixa de aparecer na agenda, mas o histórico é mantido."
                    : $"Reativar {nome}?"))
                return;

            Db.Executar("UPDATE Profissionais SET Ativo = $a WHERE Id = $id;", "$a", ativo ? 0 : 1, "$id", id);
            Carregar();
        }

        /// <summary>Profissionais ativos para listas de seleção (Id, Nome).</summary>
        public static DataTable ListaAtivos(bool somenteDentistas = false)
            => Db.Tabela(@"SELECT Id, Nome FROM Profissionais
                           WHERE Ativo = 1 AND ($d = 0 OR Funcao = 'Dentista')
                           ORDER BY Nome;", "$d", somenteDentistas ? 1 : 0);
    }
}
