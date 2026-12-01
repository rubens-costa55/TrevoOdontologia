using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Forms.Prontuario;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms
{
    /// <summary>
    /// Lista de pacientes e, ao escolher um, a ficha com abas: Resumo,
    /// Prontuário, Odontograma, Tratamentos, Documentos e Financeiro.
    /// Os módulos Odontograma, Tratamentos e Documentos abrem esta mesma tela
    /// já na aba correspondente.
    /// </summary>
    public class FrmProntuarios : TelaTrevo
    {
        private readonly string abaInicial;
        private readonly Panel painelLista;
        private readonly Panel painelFicha;
        private readonly DataGridView grade;
        private readonly TextBox txtPesquisa;
        private readonly Button btnVoltar;
        private readonly Button btnAgendar;
        private int pacienteId;

        public FrmProntuarios() : this("Prontuários", "Resumo") { }

        public FrmProntuarios(string modulo, string abaInicial, int pacienteId = 0)
            : base(modulo, modulo == "Prontuários"
                ? "Escolha um paciente para ver o prontuário completo."
                : $"Escolha um paciente para abrir {modulo.ToLowerInvariant()}.")
        {
            this.abaInicial = abaInicial;

            btnAgendar = AdicionarAcao("Agendar consulta", (_, _) =>
            {
                if (FrmAgendamentos.EditarConsulta(this, 0, null, this.pacienteId)) AbrirFicha(this.pacienteId, AbaAtual());
            });
            btnVoltar = AdicionarAcao("←  Voltar à lista", (_, _) => MostrarLista(), false);

            // ---------- Lista ----------
            painelLista = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Fundo };
            var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, BackColor = Tema.Fundo, Padding = new Padding(0, 4, 0, 6) };
            txtPesquisa = CriarPesquisa(barra, "Pesquisar por nome, CPF ou telefone...", CarregarLista, 380);
            var btnAbrir = Tema.Botao("Abrir", true, 100);
            btnAbrir.Click += (_, _) => AbrirSelecionado();
            barra.Controls.Add(btnAbrir);
            painelLista.Controls.Add(barra);
            grade = CriarGrade(painelLista);
            grade.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) AbrirSelecionado(); };
            grade.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; AbrirSelecionado(); } };

            painelFicha = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Fundo, Visible = false };

            Corpo.Controls.Add(painelLista);
            Corpo.Controls.Add(painelFicha);

            Load += (_, _) =>
            {
                if (pacienteId > 0) AbrirFicha(pacienteId, abaInicial);
                else MostrarLista();
            };
        }

        // ================= Lista =================

        private void MostrarLista()
        {
            pacienteId = 0;
            painelFicha.Visible = false;
            painelLista.Visible = true;
            btnVoltar.Visible = btnAgendar.Visible = false;
            LblSubtitulo.Text = LblTitulo.Text == "Prontuários"
                ? "Escolha um paciente para ver o prontuário completo."
                : $"Escolha um paciente para abrir {LblTitulo.Text.ToLowerInvariant()}.";
            CarregarLista();
            txtPesquisa.Focus();
        }

        private void CarregarLista()
        {
            try
            {
                string termo = txtPesquisa.Text.Trim();
                DataTable t = Db.Tabela(@"
                    SELECT P.Id, P.NomeCompleto AS Nome, COALESCE(P.CPF, '') AS CPF, P.DataNascimento,
                           COALESCE(P.Telefone, '') AS Telefone,
                           (SELECT MAX(A.DataConsulta) FROM Agendamentos A
                             WHERE A.PacienteId = P.Id AND A.Status = 'Realizada') AS Ultima,
                           (SELECT MIN(A.DataConsulta || ' ' || A.Hora) FROM Agendamentos A
                             WHERE A.PacienteId = P.Id AND A.DataConsulta >= date('now', 'localtime')
                               AND A.Status IN ('Agendada', 'Confirmada')) AS Proxima
                    FROM Pacientes P
                    WHERE P.Ativo = 1
                      AND ($t = '' OR P.NomeCompleto LIKE $l OR P.CPF LIKE $l OR P.Telefone LIKE $l)
                    ORDER BY P.NomeCompleto;", "$t", termo, "$l", "%" + termo + "%");

                t.Columns.Add("Idade", typeof(string));
                t.Columns.Add("UltimaBr", typeof(string));
                t.Columns.Add("ProximaBr", typeof(string));
                foreach (DataRow r in t.Rows)
                {
                    int idade = Tema.Idade(r["DataNascimento"]);
                    r["Idade"] = idade < 0 ? "" : idade + " anos";
                    r["CPF"] = Tema.FormatarCpf(r["CPF"]);
                    r["UltimaBr"] = Tema.DataBr(r["Ultima"]);
                    string prox = Convert.ToString(r["Proxima"]) ?? "";
                    r["ProximaBr"] = prox.Length >= 16 ? Tema.DataBr(prox[..10]) + " " + prox[11..16] : "";
                }

                grade.DataSource = t;
                Tema.Colunas(grade, ("Nome", "Paciente"), ("Idade", "Idade"), ("CPF", "CPF"), ("Telefone", "Telefone"),
                    ("UltimaBr", "Última consulta"), ("ProximaBr", "Próxima consulta"));
                grade.ClearSelection();
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível carregar os pacientes.", ex);
            }
        }

        private void AbrirSelecionado()
        {
            if (grade.CurrentRow == null || grade.SelectedRows.Count == 0)
            {
                Tema.Aviso("Selecione um paciente na lista.");
                return;
            }
            AbrirFicha(Convert.ToInt32(grade.CurrentRow.Cells["Id"].Value), abaInicial);
        }

        // ================= Ficha =================

        private TabControl? abas;

        private string AbaAtual() => abas?.SelectedTab?.Text ?? abaInicial;

        private void AbrirFicha(int id, string aba)
        {
            DataTable t = Db.Tabela("SELECT * FROM Pacientes WHERE Id = $id;", "$id", id);
            if (t.Rows.Count == 0)
            {
                Tema.Aviso("Paciente não encontrado.");
                MostrarLista();
                return;
            }
            DataRow p = t.Rows[0];
            pacienteId = id;

            SuspendLayout();
            foreach (Control c in painelFicha.Controls.Cast<Control>().ToList()) c.Dispose();
            painelFicha.Controls.Clear();

            abas = new TabControl { Dock = DockStyle.Fill, Font = Tema.Fonte(9.5F), Padding = new Point(18, 6) };
            AbaPaciente[] conteudo =
            {
                new AbaResumo(), new AbaClinica(), new AbaOdontograma(),
                new AbaTratamentos(), new AbaOrcamentos(), new AbaDocumentos(), new AbaFinanceiroPaciente()
            };
            foreach (var c in conteudo)
            {
                var pagina = new TabPage(c.Titulo) { BackColor = Tema.Fundo, Padding = new Padding(12) };
                c.Dock = DockStyle.Fill;
                c.Iniciar(id);
                c.DadosAlterados += () => { foreach (var outra in conteudo) if (outra != c) outra.Invalidar(); };
                pagina.Controls.Add(c);
                abas.TabPages.Add(pagina);
            }
            // Cada aba só busca os dados quando é aberta.
            abas.SelectedIndexChanged += (_, _) => (abas.SelectedTab?.Controls[0] as AbaPaciente)?.Mostrar();

            painelFicha.Controls.Add(abas);
            painelFicha.Controls.Add(CriarCabecalho(p));

            painelLista.Visible = false;
            painelFicha.Visible = true;
            btnVoltar.Visible = btnAgendar.Visible = true;
            LblSubtitulo.Text = "Prontuário do paciente";
            ResumeLayout(true);

            var inicial = abas.TabPages.Cast<TabPage>().FirstOrDefault(tp => tp.Text == aba) ?? abas.TabPages[0];
            if (abas.SelectedTab == inicial) (inicial.Controls[0] as AbaPaciente)?.Mostrar();
            else abas.SelectedTab = inicial;
        }

        /// <summary>Receitas e atestados gerados vão para a aba Documentos.</summary>
        private void AtualizarDocumentos()
        {
            if (abas == null) return;
            foreach (TabPage pagina in abas.TabPages)
                if (pagina.Controls.Count > 0 && pagina.Controls[0] is AbaDocumentos docs) docs.Invalidar();
        }

        private Control CriarCabecalho(DataRow p)
        {
            var cartao = Tema.Cartao(new Padding(16, 12, 16, 12));
            cartao.Dock = DockStyle.Top;
            cartao.Height = 86;

            string nome = Convert.ToString(p["NomeCompleto"]) ?? "";
            string iniciais = string.Concat(nome.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Where(x => x.Length > 2).Take(2).Select(x => char.ToUpper(x[0])));

            var avatar = new Panel { Size = new Size(58, 58), Location = new Point(16, 14) };
            avatar.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var fundo = new SolidBrush(Tema.VerdeClaro);
                e.Graphics.FillEllipse(fundo, 0, 0, 57, 57);
                using var fonte = Tema.Fonte(16F, FontStyle.Bold);
                TextRenderer.DrawText(e.Graphics, iniciais, fonte, new Rectangle(0, 0, 58, 58), Tema.Verde,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            cartao.Controls.Add(avatar);

            var lblNome = Tema.Rotulo(nome, 15F, FontStyle.Bold, Tema.VerdeEscuro);
            lblNome.Location = new Point(88, 14);
            cartao.Controls.Add(lblNome);

            int idade = Tema.Idade(p["DataNascimento"]);
            string[] partes =
            {
                idade >= 0 ? idade + " anos" : "",
                Tema.FormatarCpf(p["CPF"]),
                Convert.ToString(p["Telefone"]) ?? "",
                Convert.ToString(p["Email"]) ?? ""
            };
            var lblDados = Tema.Rotulo(string.Join("   •   ", partes.Where(x => x != "")), 9.5F, cor: Tema.TextoSuave);
            lblDados.Location = new Point(90, 48);
            cartao.Controls.Add(lblDados);

            string convenio = Convert.ToString(p["Convenio"]) is { Length: > 0 } c ? c : "Particular";
            var etiqueta = Tema.Rotulo(" " + convenio + " ", 8.5F, FontStyle.Bold, Tema.Azul);
            etiqueta.BackColor = Tema.AzulClaro;
            etiqueta.Padding = new Padding(4, 3, 4, 3);
            cartao.Controls.Add(etiqueta);
            lblNome.SizeChanged += (_, _) => etiqueta.Location = new Point(lblNome.Right + 12, 20);
            etiqueta.Location = new Point(lblNome.Right + 12, 20);

            // Botões à direita: documentos rápidos e edição do cadastro.
            var botoes = new FlowLayoutPanel { AutoSize = true, WrapContents = false, FlowDirection = FlowDirection.RightToLeft, BackColor = Color.White };
            var btnCadastro = Tema.Botao("Editar cadastro", false, 130);
            btnCadastro.Click += (_, _) => { if (FrmPacientes.EditarPaciente(this, pacienteId)) AbrirFicha(pacienteId, AbaAtual()); };
            var btnAtestado = Tema.Botao("Atestado", false, 100);
            btnAtestado.Click += (_, _) => { DocumentosClinicos.Atestado(this, pacienteId); AtualizarDocumentos(); };
            var btnReceita = Tema.Botao("Receita", false, 100);
            btnReceita.Click += (_, _) => { DocumentosClinicos.Receita(this, pacienteId); AtualizarDocumentos(); };
            botoes.Controls.AddRange(new Control[] { btnCadastro, btnAtestado, btnReceita });
            cartao.Controls.Add(botoes);
            cartao.Resize += (_, _) => botoes.Location = new Point(cartao.Width - botoes.Width - 18, 24);
            return cartao;
        }
    }
}
