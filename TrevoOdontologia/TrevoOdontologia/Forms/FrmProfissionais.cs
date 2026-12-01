using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;
using TrevoOdontologia.Services;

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
            AdicionarAcao("Horários de atendimento", (_, _) =>
            {
                if (IdSelecionado() == 0) Tema.Aviso("Selecione um profissional na tabela.");
                else EditarHorarios(IdSelecionado());
            }, false);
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

        /// <summary>Janela com os dias da semana e o horário de atendimento de cada dia.</summary>
        private void EditarHorarios(int id)
        {
            string nome = Convert.ToString(Db.Escalar("SELECT Nome FROM Profissionais WHERE Id = $id;", "$id", id)) ?? "";
            var atuais = AgendaRegras.Horarios(id);
            var horas = Enumerable.Range(6 * 4, (22 - 6) * 4 + 1).Select(i => AgendaRegras.Hora(i * 15)).ToArray();

            using var f = new Form
            {
                Text = "Trevo Odontologia - Horários de atendimento",
                Icon = Logo.Icone() ?? Icon,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false,
                BackColor = Color.White,
                Font = Tema.Fonte(9.5F),
                ClientSize = new Size(470, 470)
            };
            var topo = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Tema.Verde };
            topo.Controls.Add(new Label { Text = "Horários de " + nome, AutoSize = true, Location = new Point(20, 15), Font = Tema.Fonte(13F, FontStyle.Bold), ForeColor = Color.White });

            var tabela = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, Padding = new Padding(20, 12, 20, 0) };
            tabela.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            tabela.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            tabela.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40));
            tabela.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            tabela.Controls.Add(new Label { Text = "Deixe tudo desmarcado para não restringir a agenda.", AutoSize = true, ForeColor = Tema.TextoSuave, Margin = new Padding(0, 0, 0, 10) }, 0, 0);
            tabela.SetColumnSpan(tabela.Controls[0], 4);

            var linhas = new List<(CheckBox dia, ComboBox ini, ComboBox fim)>();
            // Segunda a sábado e, por último, domingo.
            foreach (int dia in new[] { 1, 2, 3, 4, 5, 6, 0 })
            {
                bool atende = atuais.TryGetValue(dia, out var h);
                var chk = new CheckBox { Text = AgendaRegras.DiasSemana[dia], AutoSize = true, Checked = atende, Margin = new Padding(0, 8, 0, 0), Tag = dia };
                var ini = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 90 };
                var fim = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 90 };
                ini.Items.AddRange(horas);
                fim.Items.AddRange(horas);
                ini.SelectedItem = atende ? h.inicio : (dia == 6 ? "08:00" : "08:00");
                fim.SelectedItem = atende ? h.fim : (dia == 6 ? "12:00" : "18:00");
                if (ini.SelectedIndex < 0) ini.SelectedItem = "08:00";
                if (fim.SelectedIndex < 0) fim.SelectedItem = "18:00";
                void Habilitar() => ini.Enabled = fim.Enabled = chk.Checked;
                chk.CheckedChanged += (_, _) => Habilitar();
                Habilitar();

                int linha = tabela.RowCount++;
                tabela.Controls.Add(chk, 0, linha + 1);
                tabela.Controls.Add(ini, 1, linha + 1);
                tabela.Controls.Add(new Label { Text = "às", AutoSize = true, Margin = new Padding(8, 8, 0, 0), ForeColor = Tema.TextoSuave }, 2, linha + 1);
                tabela.Controls.Add(fim, 3, linha + 1);
                linhas.Add((chk, ini, fim));
            }

            var rodape = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 60, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(16, 12, 16, 12), BackColor = Tema.Fundo };
            var salvar = Tema.Botao("Salvar", true, 110);
            var cancelar = Tema.Botao("Cancelar", false, 110);
            cancelar.DialogResult = DialogResult.Cancel;
            salvar.Click += (_, _) =>
            {
                foreach (var (dia, ini, fim) in linhas)
                    if (dia.Checked && AgendaRegras.Minutos(fim.Text) <= AgendaRegras.Minutos(ini.Text))
                    {
                        Tema.Aviso($"{dia.Text}: o horário final precisa ser depois do inicial.");
                        return;
                    }
                f.DialogResult = DialogResult.OK;
            };
            rodape.Controls.Add(salvar);
            rodape.Controls.Add(cancelar);
            f.Controls.Add(tabela);
            f.Controls.Add(topo);
            f.Controls.Add(rodape);
            f.CancelButton = cancelar;

            if (f.ShowDialog(this) != DialogResult.OK) return;
            AgendaRegras.SalvarHorarios(id, linhas.Where(l => l.dia.Checked)
                .Select(l => ((int)l.dia.Tag!, l.ini.Text, l.fim.Text)));
            Tema.Info("Horários salvos. A agenda vai avisar quando uma consulta for marcada fora deles.");
        }

        /// <summary>Profissionais ativos para listas de seleção (Id, Nome).</summary>
        public static DataTable ListaAtivos(bool somenteDentistas = false)
            => Db.Tabela(@"SELECT Id, Nome FROM Profissionais
                           WHERE Ativo = 1 AND ($d = 0 OR Funcao = 'Dentista')
                           ORDER BY Nome;", "$d", somenteDentistas ? 1 : 0);
    }
}
