using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;
using TrevoOdontologia.Services;

namespace TrevoOdontologia.Forms
{
    /// <summary>Estoque de materiais: cadastro, entradas, saídas e alerta de estoque baixo.</summary>
    public class FrmEstoque : TelaTrevo
    {
        public static readonly string[] Categorias =
        {
            "Descartáveis", "Anestésicos", "Resinas e restauradores", "Endodontia", "Ortodontia", "Prótese",
            "Higiene e limpeza", "Instrumentais", "Medicamentos", "Escritório", "Outros"
        };

        public static readonly string[] Unidades = { "un", "caixa", "pacote", "frasco", "tubo", "ml", "g", "par", "rolo", "kit" };

        private readonly DataGridView grade;
        private readonly TextBox txtPesquisa;
        private readonly Label valTotal, valBaixo, valZerado;
        private string filtro = "Ativos";

        public FrmEstoque() : base("Estoque", "Materiais da clínica, entradas, saídas e alerta de estoque baixo.")
        {
            AdicionarAcao("+  Novo material", (_, _) => Editar(0));
            AdicionarAcao("Histórico", (_, _) => ComMaterial(Historico), false);
            AdicionarAcao("Editar", (_, _) => ComMaterial(Editar), false);
            AdicionarAcao("–  Saída", (_, _) => ComMaterial(id => Movimentar(id, "Saída")), false);
            AdicionarAcao("+  Entrada", (_, _) => ComMaterial(id => Movimentar(id, "Entrada")), false);

            var cards = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 100, WrapContents = false, Padding = new Padding(0, 2, 0, 0) };
            cards.Controls.Add(Tema.Indicador("▤", "Materiais ativos", Tema.Verde, Tema.VerdeClaro, out valTotal));
            cards.Controls.Add(Tema.Indicador("!", "Abaixo do mínimo", Tema.Laranja, Tema.LaranjaClaro, out valBaixo));
            cards.Controls.Add(Tema.Indicador("✕", "Zerados", Tema.Vermelho, Tema.VermelhoClaro, out valZerado));

            var barra = CriarBarraFiltros();
            txtPesquisa = CriarPesquisa(barra, "Pesquisar material ou categoria...", Carregar);
            CriarFiltrosAba(barra, new[] { "Ativos", "Abaixo do mínimo", "Inativos" }, f => { filtro = f; Carregar(); });
            var btnAtivo = Tema.Botao("Ativar / Inativar", false);
            btnAtivo.Height = 30;
            btnAtivo.Margin = new Padding(16, 4, 0, 0);
            btnAtivo.Font = Tema.Fonte(8.5F);
            btnAtivo.Click += (_, _) => ComMaterial(AlternarAtivo);
            barra.Controls.Add(btnAtivo);

            grade = CriarGrade(Corpo);
            grade.CellPainting += (_, e) => Tema.PintarStatus(grade, e, "Situacao");
            grade.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) ComMaterial(Editar); };
            Corpo.Controls.Add(cards);
            cards.SendToBack();

            Load += (_, _) => Carregar();
        }

        private void ComMaterial(Action<int> acao)
        {
            if (grade.CurrentRow == null || grade.SelectedRows.Count == 0)
            {
                Tema.Aviso("Selecione um material na tabela.");
                return;
            }
            acao(Convert.ToInt32(grade.CurrentRow.Cells["Id"].Value));
        }

        private static string Numero(decimal valor) => valor.ToString(valor % 1 == 0 ? "N0" : "N2", Tema.Br);

        private static bool LerNumero(string texto, out decimal valor)
            => decimal.TryParse(texto.Trim(), NumberStyles.Number, Tema.Br, out valor) && valor >= 0;

        private void Carregar()
        {
            try
            {
                valTotal.Text = Db.Numero("SELECT COUNT(*) FROM Materiais WHERE Ativo = 1;").ToString();
                valBaixo.Text = Db.Numero("SELECT COUNT(*) FROM Materiais WHERE Ativo = 1 AND Minimo > 0 AND Quantidade <= Minimo AND Quantidade > 0;").ToString();
                valZerado.Text = Db.Numero("SELECT COUNT(*) FROM Materiais WHERE Ativo = 1 AND Quantidade <= 0;").ToString();

                string termo = txtPesquisa.Text.Trim();
                DataTable t = Db.Tabela(@"
                    SELECT M.Id, M.Nome, COALESCE(M.Categoria, '') AS Categoria, M.Unidade, M.Quantidade, M.Minimo, M.Ativo,
                           (SELECT MAX(Data) FROM MovimentacoesEstoque V WHERE V.MaterialId = M.Id) AS UltimaMov
                    FROM Materiais M
                    WHERE ($t = '' OR M.Nome LIKE $l OR M.Categoria LIKE $l)
                      AND CASE $f
                            WHEN 'Ativos' THEN M.Ativo = 1
                            WHEN 'Inativos' THEN M.Ativo = 0
                            ELSE M.Ativo = 1 AND M.Quantidade <= M.Minimo
                          END
                    ORDER BY CASE WHEN M.Quantidade <= 0 THEN 0 WHEN M.Quantidade <= M.Minimo THEN 1 ELSE 2 END, M.Nome;",
                    "$t", termo, "$l", "%" + termo + "%", "$f", filtro);

                t.Columns.Add("QtdTexto", typeof(string));
                t.Columns.Add("MinTexto", typeof(string));
                t.Columns.Add("UltimaBr", typeof(string));
                t.Columns.Add("Situacao", typeof(string));
                foreach (DataRow r in t.Rows)
                {
                    decimal qtd = Convert.ToDecimal(r["Quantidade"]), min = Convert.ToDecimal(r["Minimo"]);
                    r["QtdTexto"] = $"{Numero(qtd)} {r["Unidade"]}";
                    r["MinTexto"] = min > 0 ? $"{Numero(min)} {r["Unidade"]}" : "—";
                    r["UltimaBr"] = Tema.DataBr(r["UltimaMov"]);
                    r["Situacao"] = Convert.ToInt32(r["Ativo"]) == 0 ? "Inativo" : qtd <= 0 ? "Zerado" : min > 0 && qtd <= min ? "Baixo" : "OK";
                }

                grade.DataSource = t;
                Tema.Colunas(grade, ("Nome", "Material"), ("Categoria", "Categoria"), ("QtdTexto", "Em estoque"),
                    ("MinTexto", "Mínimo"), ("UltimaBr", "Última movimentação"), ("Situacao", "Situação"));
                grade.Columns["Nome"]!.FillWeight = 180;
                grade.ClearSelection();
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível carregar o estoque.", ex);
            }
        }

        private void Editar(int id)
        {
            DataRow? m = id == 0 ? null : Db.Tabela("SELECT * FROM Materiais WHERE Id = $id;", "$id", id).Rows[0];

            using var d = new DialogoCadastro(id == 0 ? "Novo material" : "Editar material");
            var nome = d.Texto("Material *", m?["Nome"] as string, 100);
            var categoria = d.Lista("Categoria", Categorias, m?["Categoria"] as string ?? "Descartáveis", editavel: true);
            var unidade = d.Lista("Unidade *", Unidades, m?["Unidade"] as string ?? "un", editavel: true);
            var minimo = d.Texto("Estoque mínimo", m == null ? "0" : Numero(Convert.ToDecimal(m["Minimo"])), 10);
            TextBox? inicial = id == 0 ? d.Texto("Quantidade inicial", "0", 10) : null;

            decimal valorMinimo = 0, valorInicial = 0;
            d.Validar = () =>
            {
                if (nome.Text.Trim().Length < 2) return "Informe o nome do material.";
                if (unidade.Text.Trim() == "") return "Informe a unidade.";
                if (!LerNumero(minimo.Text, out valorMinimo)) return "Estoque mínimo inválido.";
                if (inicial != null && !LerNumero(inicial.Text, out valorInicial)) return "Quantidade inicial inválida.";
                if (Db.Numero("SELECT COUNT(*) FROM Materiais WHERE Nome = $n AND Id <> $id;", "$n", nome.Text.Trim(), "$id", id) > 0)
                    return "Já existe um material com esse nome.";
                return null;
            };
            if (d.ShowDialog(this) != DialogResult.OK) return;

            if (id == 0)
            {
                long novo = Db.Inserir("INSERT INTO Materiais (Nome, Categoria, Unidade, Minimo, Quantidade) VALUES ($n, $c, $u, $m, 0);",
                    "$n", nome.Text.Trim(), "$c", Db.Nulo(categoria.Text), "$u", unidade.Text.Trim(), "$m", valorMinimo);
                if (valorInicial > 0) RegistrarMovimento((int)novo, "Entrada", valorInicial, DateTime.Today, "Estoque inicial");
            }
            else
            {
                Db.Executar("UPDATE Materiais SET Nome = $n, Categoria = $c, Unidade = $u, Minimo = $m WHERE Id = $id;",
                    "$n", nome.Text.Trim(), "$c", Db.Nulo(categoria.Text), "$u", unidade.Text.Trim(), "$m", valorMinimo, "$id", id);
            }
            Carregar();
        }

        private void Movimentar(int id, string tipo)
        {
            DataRow m = Db.Tabela("SELECT * FROM Materiais WHERE Id = $id;", "$id", id).Rows[0];
            decimal atual = Convert.ToDecimal(m["Quantidade"]);
            string unidade = (string)m["Unidade"];

            using var d = new DialogoCadastro($"{tipo} de material");
            d.Texto("Material", $"{m["Nome"]}  (em estoque: {Numero(atual)} {unidade})").ReadOnly = true;
            var qtd = d.Texto($"Quantidade ({unidade}) *", "", 10);
            var data = d.Data("Data *", DateTime.Today);
            var obs = d.Texto(tipo == "Entrada" ? "Fornecedor / nota" : "Uso / motivo", "", 150);
            d.TextoBotaoSalvar = "Registrar " + tipo.ToLowerInvariant();

            decimal quantidade = 0;
            d.Validar = () =>
            {
                if (!LerNumero(qtd.Text, out quantidade) || quantidade <= 0) return "Informe uma quantidade maior que zero.";
                if (tipo == "Saída" && quantidade > atual)
                    return $"Só há {Numero(atual)} {unidade} em estoque.";
                return null;
            };
            if (d.ShowDialog(this) != DialogResult.OK) return;

            RegistrarMovimento(id, tipo, quantidade, data.Value, obs.Text);
            Carregar();

            decimal novo = tipo == "Entrada" ? atual + quantidade : atual - quantidade;
            decimal minimo = Convert.ToDecimal(m["Minimo"]);
            if (tipo == "Saída" && minimo > 0 && novo <= minimo)
                Tema.Aviso($"{m["Nome"]} ficou com {Numero(novo)} {unidade}, no limite ou abaixo do mínimo ({Numero(minimo)}). Hora de repor.");
        }

        /// <summary>Grava a movimentação e atualiza a quantidade, numa transação.</summary>
        private static void RegistrarMovimento(int materialId, string tipo, decimal quantidade, DateTime data, string? observacao)
        {
            using var conexao = Database.ObterConexao();
            conexao.Open();
            using var transacao = conexao.BeginTransaction();

            using (var mov = conexao.CreateCommand())
            {
                mov.Transaction = transacao;
                mov.CommandText = @"INSERT INTO MovimentacoesEstoque (MaterialId, Data, Tipo, Quantidade, Observacao, Usuario)
                                    VALUES ($m, $d, $t, $q, $o, $u);";
                mov.Parameters.AddWithValue("$m", materialId);
                mov.Parameters.AddWithValue("$d", Db.Data(data));
                mov.Parameters.AddWithValue("$t", tipo);
                mov.Parameters.AddWithValue("$q", (double)quantidade);
                mov.Parameters.AddWithValue("$o", Db.Nulo(observacao));
                mov.Parameters.AddWithValue("$u", (object?)Sessao.Usuario?.Nome ?? DBNull.Value);
                mov.ExecuteNonQuery();
            }
            using (var upd = conexao.CreateCommand())
            {
                upd.Transaction = transacao;
                upd.CommandText = "UPDATE Materiais SET Quantidade = Quantidade + $q WHERE Id = $m;";
                upd.Parameters.AddWithValue("$q", (double)(tipo == "Saída" ? -quantidade : quantidade));
                upd.Parameters.AddWithValue("$m", materialId);
                upd.ExecuteNonQuery();
            }
            transacao.Commit();
        }

        private void Historico(int id)
        {
            DataRow m = Db.Tabela("SELECT Nome, Unidade FROM Materiais WHERE Id = $id;", "$id", id).Rows[0];
            DataTable t = Db.Tabela(@"SELECT Id, Data, Tipo, Quantidade, COALESCE(Observacao, '') AS Observacao, COALESCE(Usuario, '') AS Usuario
                                      FROM MovimentacoesEstoque WHERE MaterialId = $id ORDER BY Data DESC, Id DESC;", "$id", id);
            t.Columns.Add("DataBr", typeof(string));
            t.Columns.Add("Qtd", typeof(string));
            foreach (DataRow r in t.Rows)
            {
                r["DataBr"] = Tema.DataBr(r["Data"]);
                r["Qtd"] = (r["Tipo"] as string == "Saída" ? "– " : "+ ") + Numero(Convert.ToDecimal(r["Quantidade"])) + " " + m["Unidade"];
            }

            using var f = new Form
            {
                Text = "Trevo Odontologia - Histórico de " + m["Nome"],
                Icon = Logo.Icone() ?? Icon,
                StartPosition = FormStartPosition.CenterParent,
                Size = new Size(760, 480),
                ShowInTaskbar = false,
                BackColor = Tema.Fundo,
                Padding = new Padding(12)
            };
            var g = new DataGridView { Dock = DockStyle.Fill };
            Tema.EstilizarGrade(g);
            f.Controls.Add(g);
            f.Shown += (_, _) =>
            {
                g.DataSource = t;
                Tema.Colunas(g, ("DataBr", "Data"), ("Tipo", "Tipo"), ("Qtd", "Quantidade"), ("Observacao", "Observação"), ("Usuario", "Usuário"));
                g.ClearSelection();
            };
            f.ShowDialog(this);
        }

        private void AlternarAtivo(int id)
        {
            bool ativo = Convert.ToInt32(Db.Escalar("SELECT Ativo FROM Materiais WHERE Id = $id;", "$id", id)) == 1;
            Db.Executar("UPDATE Materiais SET Ativo = $a WHERE Id = $id;", "$a", ativo ? 0 : 1, "$id", id);
            Carregar();
        }
    }
}
