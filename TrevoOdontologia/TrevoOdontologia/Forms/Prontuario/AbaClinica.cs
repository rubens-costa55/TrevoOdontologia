using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms.Prontuario
{
    /// <summary>Aba "Prontuário": anamnese, evoluções clínicas e consultas realizadas.</summary>
    public class AbaClinica : AbaPaciente
    {
        public override string Titulo => "Prontuário";

        private readonly Panel conteudo;
        private readonly Panel painelAnamnese;
        private readonly Panel painelEvolucoes;
        private readonly Panel painelConsultas;
        private readonly List<Button> menu = new();

        private readonly TextBox txtCondicao, txtDoencas, txtMedicamentos, txtAlergias, txtObservacoes;
        private readonly RadioButton rbSim, rbNao;
        private readonly Label lblAtualizado;
        private readonly DataGridView gradeEvolucoes;
        private readonly DataGridView gradeConsultas;

        public AbaClinica()
        {
            // ---------- Menu à esquerda ----------
            var lateral = Tema.Cartao(new Padding(8));
            lateral.Dock = DockStyle.Left;
            lateral.Width = 210;
            var fluxo = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            lateral.Controls.Add(fluxo);

            conteudo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14, 0, 0, 0) };

            // ---------- Anamnese ----------
            painelAnamnese = Tema.Cartao(new Padding(20, 16, 20, 16));
            painelAnamnese.Dock = DockStyle.Fill;
            painelAnamnese.AutoScroll = true;
            var form = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            var titulo = Tema.Rotulo("Anamnese", 13F, FontStyle.Bold, Tema.VerdeEscuro);
            titulo.Margin = new Padding(0, 0, 0, 12);
            form.Controls.Add(titulo, 0, 0);
            form.SetColumnSpan(titulo, 2);
            form.RowCount = 1;

            txtCondicao = Campo(form, "Condição de saúde geral");
            txtDoencas = Campo(form, "Doenças pré-existentes");

            var medicamentos = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(3, 6, 3, 6) };
            rbSim = new RadioButton { Text = "Sim", AutoSize = true };
            rbNao = new RadioButton { Text = "Não", AutoSize = true, Checked = true, Margin = new Padding(16, 3, 3, 3) };
            medicamentos.Controls.Add(rbSim);
            medicamentos.Controls.Add(rbNao);
            Linha(form, "Faz uso de medicamentos?", medicamentos);
            txtMedicamentos = Campo(form, "Quais medicamentos?");
            rbSim.CheckedChanged += (_, _) => txtMedicamentos.Enabled = rbSim.Checked;
            txtMedicamentos.Enabled = false;

            txtAlergias = Campo(form, "Alergias");
            txtObservacoes = Campo(form, "Observações", 90);

            var rodape = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, Margin = new Padding(0, 12, 0, 0) };
            var btnSalvar = Tema.Botao("Salvar anamnese", true, 150);
            btnSalvar.Click += (_, _) => SalvarAnamnese();
            rodape.Controls.Add(btnSalvar);
            lblAtualizado = Tema.Rotulo("", 8.5F, cor: Tema.TextoSuave);
            lblAtualizado.Margin = new Padding(0, 10, 16, 0);
            rodape.Controls.Add(lblAtualizado);
            form.Controls.Add(rodape, 0, form.RowCount++);
            form.SetColumnSpan(rodape, 2);
            painelAnamnese.Controls.Add(form);

            // ---------- Evoluções ----------
            painelEvolucoes = new Panel { Dock = DockStyle.Fill };
            var barra = BarraBotoes(painelEvolucoes);
            Botao(barra, "+  Nova evolução", true, () => EditarEvolucao(0));
            Botao(barra, "Editar", false, () => { int id = IdSelecionado(gradeEvolucoes!); if (id > 0) EditarEvolucao(id); });
            gradeEvolucoes = Grade(painelEvolucoes);
            gradeEvolucoes.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            gradeEvolucoes.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            gradeEvolucoes.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditarEvolucao(IdSelecionado(gradeEvolucoes)); };

            // ---------- Consultas realizadas ----------
            painelConsultas = new Panel { Dock = DockStyle.Fill };
            gradeConsultas = Grade(painelConsultas);

            conteudo.Controls.Add(painelAnamnese);
            conteudo.Controls.Add(painelEvolucoes);
            conteudo.Controls.Add(painelConsultas);

            ItemMenu(fluxo, "Anamnese", painelAnamnese);
            ItemMenu(fluxo, "Evoluções clínicas", painelEvolucoes);
            ItemMenu(fluxo, "Consultas realizadas", painelConsultas);

            Controls.Add(conteudo);
            Controls.Add(lateral);
            conteudo.BringToFront();
            Selecionar(painelAnamnese);
        }

        private void ItemMenu(Control destino, string texto, Panel alvo)
        {
            var b = new Button
            {
                Text = texto,
                Width = 192,
                Height = 38,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = Tema.Fonte(9.5F),
                Tag = alvo,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 0, 4),
                Padding = new Padding(10, 0, 0, 0)
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += (_, _) => Selecionar(alvo);
            menu.Add(b);
            destino.Controls.Add(b);
        }

        private void Selecionar(Panel alvo)
        {
            foreach (var b in menu)
            {
                bool ativo = b.Tag == alvo;
                b.BackColor = ativo ? Tema.VerdeClaro : Color.White;
                b.ForeColor = ativo ? Tema.Verde : Tema.Texto;
                b.Font = Tema.Fonte(9.5F, ativo ? FontStyle.Bold : FontStyle.Regular);
            }
            painelAnamnese.Visible = alvo == painelAnamnese;
            painelEvolucoes.Visible = alvo == painelEvolucoes;
            painelConsultas.Visible = alvo == painelConsultas;
        }

        private static void Linha(TableLayoutPanel form, string rotulo, Control controle)
        {
            int linha = form.RowCount++;
            form.Controls.Add(new Label
            {
                Text = rotulo,
                AutoSize = true,
                ForeColor = Tema.TextoSuave,
                Margin = new Padding(0, 10, 10, 0)
            }, 0, linha);
            form.Controls.Add(controle, 1, linha);
        }

        private static TextBox Campo(TableLayoutPanel form, string rotulo, int altura = 0)
        {
            var caixa = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = altura > 0,
                Height = altura > 0 ? altura : 27,
                ScrollBars = altura > 0 ? ScrollBars.Vertical : ScrollBars.None,
                Margin = new Padding(3, 6, 3, 6),
                MaxLength = 2000
            };
            Linha(form, rotulo, caixa);
            return caixa;
        }

        // ================= Dados =================

        protected override void Carregar()
        {
            DataTable a = Db.Tabela("SELECT *, datetime(AtualizadoEm, 'localtime') AS AtualizadoLocal FROM Anamneses WHERE PacienteId = $p;", "$p", PacienteId);
            if (a.Rows.Count > 0)
            {
                DataRow r = a.Rows[0];
                txtCondicao.Text = r["CondicaoSaude"] as string ?? "";
                txtDoencas.Text = r["Doencas"] as string ?? "";
                bool usa = Convert.ToInt32(r["UsaMedicamentos"]) == 1;
                rbSim.Checked = usa;
                rbNao.Checked = !usa;
                txtMedicamentos.Text = r["Medicamentos"] as string ?? "";
                txtAlergias.Text = r["Alergias"] as string ?? "";
                txtObservacoes.Text = r["Observacoes"] as string ?? "";
                lblAtualizado.Text = "Atualizada em " + Tema.DataBr(r["AtualizadoLocal"]);
            }
            else
            {
                lblAtualizado.Text = "Anamnese ainda não preenchida.";
            }

            DataTable ev = Db.Tabela(@"
                SELECT E.Id, E.Data, COALESCE(Pr.Nome, '') AS Profissional, E.Texto
                FROM Evolucoes E LEFT JOIN Profissionais Pr ON Pr.Id = E.ProfissionalId
                WHERE E.PacienteId = $p ORDER BY E.Data DESC, E.Id DESC;", "$p", PacienteId);
            ev.Columns.Add("DataBr", typeof(string));
            foreach (DataRow r in ev.Rows) r["DataBr"] = Tema.DataBr(r["Data"]);
            gradeEvolucoes.DataSource = ev;
            Tema.Colunas(gradeEvolucoes, ("DataBr", "Data"), ("Profissional", "Profissional"), ("Texto", "Evolução"));
            gradeEvolucoes.Columns["DataBr"]!.FillWeight = 15;
            gradeEvolucoes.Columns["Profissional"]!.FillWeight = 22;
            gradeEvolucoes.Columns["Texto"]!.FillWeight = 63;
            gradeEvolucoes.ClearSelection();

            DataTable cs = Db.Tabela(@"
                SELECT A.Id, A.DataConsulta, A.Hora, A.Procedimento, COALESCE(Pr.Nome, A.Profissional) AS Profissional,
                       COALESCE(A.Observacoes, '') AS Observacoes
                FROM Agendamentos A LEFT JOIN Profissionais Pr ON Pr.Id = A.ProfissionalId
                WHERE A.PacienteId = $p AND A.Status = 'Realizada'
                ORDER BY A.DataConsulta DESC;", "$p", PacienteId);
            cs.Columns.Add("Data", typeof(string));
            foreach (DataRow r in cs.Rows) r["Data"] = Tema.DataBr(r["DataConsulta"]);
            gradeConsultas.DataSource = cs;
            Tema.Colunas(gradeConsultas, ("Data", "Data"), ("Hora", "Horário"), ("Procedimento", "Procedimento"),
                ("Profissional", "Profissional"), ("Observacoes", "Observações"));
            gradeConsultas.ClearSelection();
        }

        private void SalvarAnamnese()
        {
            try
            {
                Db.Executar(@"
                    INSERT INTO Anamneses (PacienteId, CondicaoSaude, Doencas, UsaMedicamentos, Medicamentos, Alergias, Observacoes, AtualizadoEm)
                    VALUES ($p, $c, $d, $u, $m, $a, $o, CURRENT_TIMESTAMP)
                    ON CONFLICT (PacienteId) DO UPDATE SET
                        CondicaoSaude = excluded.CondicaoSaude, Doencas = excluded.Doencas,
                        UsaMedicamentos = excluded.UsaMedicamentos, Medicamentos = excluded.Medicamentos,
                        Alergias = excluded.Alergias, Observacoes = excluded.Observacoes,
                        AtualizadoEm = CURRENT_TIMESTAMP;",
                    "$p", PacienteId, "$c", Db.Nulo(txtCondicao.Text), "$d", Db.Nulo(txtDoencas.Text),
                    "$u", rbSim.Checked ? 1 : 0, "$m", rbSim.Checked ? Db.Nulo(txtMedicamentos.Text) : DBNull.Value,
                    "$a", Db.Nulo(txtAlergias.Text), "$o", Db.Nulo(txtObservacoes.Text));
                lblAtualizado.Text = "Atualizada em " + DateTime.Today.ToString("dd/MM/yyyy");
                Notificar();
                Tema.Info("Anamnese salva.");
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível salvar a anamnese.", ex);
            }
        }

        private void EditarEvolucao(int id)
        {
            DataRow? atual = id == 0 ? null : Db.Tabela("SELECT * FROM Evolucoes WHERE Id = $id;", "$id", id).Rows[0];
            var profs = Db.Tabela("SELECT Id, Nome FROM Profissionais WHERE (Ativo = 1 AND Funcao = 'Dentista') OR Id = $p ORDER BY Nome;",
                "$p", atual?["ProfissionalId"] ?? DBNull.Value);

            using var d = new DialogoCadastro(id == 0 ? "Nova evolução" : "Editar evolução", 620);
            var data = d.Data("Data *", Tema.DataIso(atual?["Data"]) ?? DateTime.Today);
            var prof = d.ListaTabela("Profissional", profs, "Nome", "Id", atual?["ProfissionalId"], permitirVazio: true);
            var texto = d.TextoLongo("Evolução *", atual?["Texto"] as string, 160);
            d.Validar = () => texto.Text.Trim().Length < 3 ? "Descreva a evolução." : null;
            if (Dono == null || d.ShowDialog(Dono) != DialogResult.OK) return;

            object[] p =
            {
                "$p", PacienteId, "$d", Db.Data(data.Value), "$pr", Db.Nulo(DialogoCadastro.IdSelecionado(prof)),
                "$t", texto.Text.Trim(), "$id", id
            };
            if (id == 0)
                Db.Executar("INSERT INTO Evolucoes (PacienteId, Data, ProfissionalId, Texto) VALUES ($p, $d, $pr, $t);", p);
            else
                Db.Executar("UPDATE Evolucoes SET Data = $d, ProfissionalId = $pr, Texto = $t WHERE Id = $id;", p);
            Recarregar();
        }
    }
}
