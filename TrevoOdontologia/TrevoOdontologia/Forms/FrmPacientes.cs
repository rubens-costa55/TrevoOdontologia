
using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using TrevoOdontologia.Data;

namespace TrevoOdontologia.Forms
{
    public partial class FrmPacientes : Form
    {
        private int pacienteSelecionadoId;
        // Id do paciente carregado pelo botão Editar. Só ele decide se
        // o Salvar faz UPDATE; clicar em outra linha não muda a edição.
        private int pacienteEmEdicaoId;
        private Button btnEditar = null!;
        private Button btnVerTodos = null!;
        private bool carregandoSelecao;

        private static readonly Color VerdeTrevo =
            Color.FromArgb(21, 94, 72);

        private static readonly Color VerdeSelecao =
            Color.FromArgb(35, 115, 88);

        private static readonly Color VerdeAlternado =
            Color.FromArgb(244, 248, 246);

        public FrmPacientes()
        {
            InitializeComponent();
            TrevoMenuLateral.Aplicar(this, "Pacientes");
            ConfigurarTela();
            CarregarPacientes();
        }

        private void ConfigurarTela()
        {
            dgvPacientes.ReadOnly = true;
            dgvPacientes.AllowUserToAddRows = false;
            dgvPacientes.AllowUserToDeleteRows = false;
            dgvPacientes.AllowUserToOrderColumns = false;
            dgvPacientes.MultiSelect = false;
            dgvPacientes.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;
            dgvPacientes.EditMode =
                DataGridViewEditMode.EditProgrammatically;
            dgvPacientes.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;
            dgvPacientes.RowHeadersVisible = false;

            dgvPacientes.EnableHeadersVisualStyles = false;
            dgvPacientes.BackgroundColor = Color.White;
            dgvPacientes.BorderStyle = BorderStyle.None;
            dgvPacientes.GridColor = Color.FromArgb(225, 232, 228);
            dgvPacientes.CellBorderStyle =
                DataGridViewCellBorderStyle.SingleHorizontal;

            dgvPacientes.ColumnHeadersDefaultCellStyle.BackColor =
                VerdeTrevo;
            dgvPacientes.ColumnHeadersDefaultCellStyle.ForeColor =
                Color.White;
            dgvPacientes.ColumnHeadersDefaultCellStyle.SelectionBackColor =
                VerdeTrevo;
            dgvPacientes.ColumnHeadersDefaultCellStyle.SelectionForeColor =
                Color.White;
            dgvPacientes.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 9F, FontStyle.Bold);
            dgvPacientes.ColumnHeadersHeight = 40;
            dgvPacientes.ColumnHeadersHeightSizeMode =
                DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

            dgvPacientes.DefaultCellStyle.BackColor = Color.White;
            dgvPacientes.DefaultCellStyle.ForeColor =
                Color.FromArgb(45, 55, 50);
            dgvPacientes.DefaultCellStyle.SelectionBackColor =
                VerdeSelecao;
            dgvPacientes.DefaultCellStyle.SelectionForeColor = Color.White;
            dgvPacientes.DefaultCellStyle.Font =
                new Font("Segoe UI", 9F);

            dgvPacientes.RowsDefaultCellStyle.BackColor = Color.White;
            dgvPacientes.RowsDefaultCellStyle.ForeColor =
                Color.FromArgb(45, 55, 50);
            dgvPacientes.RowsDefaultCellStyle.SelectionBackColor =
                VerdeSelecao;
            dgvPacientes.RowsDefaultCellStyle.SelectionForeColor =
                Color.White;

            dgvPacientes.AlternatingRowsDefaultCellStyle.BackColor =
                VerdeAlternado;
            dgvPacientes.AlternatingRowsDefaultCellStyle.SelectionBackColor =
                VerdeSelecao;
            dgvPacientes.AlternatingRowsDefaultCellStyle.SelectionForeColor =
                Color.White;

            dgvPacientes.RowTemplate.Height = 34;

            // Botão Editar
            btnEditar = new Button
            {
                Name = "btnEditar",
                Text = "Editar paciente",
                Width = 125,
                Height = 36,
                BackColor = VerdeTrevo,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 10, 0)
            };

            btnEditar.FlatAppearance.BorderSize = 0;
            btnEditar.Click += btnEditar_Click;

            if (!pnlBotoes.Controls.Contains(btnEditar))
            {
                pnlBotoes.Controls.Add(btnEditar);
                pnlBotoes.Controls.SetChildIndex(btnEditar, 0);
            }

            // Novo botão: Ver todos os dados
            btnVerTodos = new Button
            {
                Name = "btnVerTodos",
                Text = "Ver todos os dados",
                Width = 145,
                Height = 36,
                BackColor = Color.FromArgb(49, 128, 100),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 10, 0)
            };

            btnVerTodos.FlatAppearance.BorderSize = 0;
            btnVerTodos.Click += btnVerTodos_Click;

            pnlBotoes.Controls.Add(btnVerTodos);
            pnlBotoes.Controls.SetChildIndex(btnVerTodos, 1);

            // Abre a ficha completa (prontuário, odontograma, tratamentos...).
            var btnProntuario = new Button
            {
                Name = "btnProntuario",
                Text = "Abrir prontuário",
                Width = 140,
                Height = 36,
                BackColor = VerdeTrevo,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 10, 0)
            };
            btnProntuario.FlatAppearance.BorderSize = 0;
            btnProntuario.Click += (_, _) => AbrirProntuario();
            pnlBotoes.Controls.Add(btnProntuario);
            pnlBotoes.Controls.SetChildIndex(btnProntuario, 2);
            dgvPacientes.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) AbrirProntuario(); };

            btnNovo.BackColor = Color.FromArgb(230, 238, 234);
            btnNovo.ForeColor = VerdeTrevo;
            btnNovo.FlatStyle = FlatStyle.Flat;
            btnNovo.FlatAppearance.BorderSize = 0;

            btnSalvar.BackColor = VerdeTrevo;
            btnSalvar.ForeColor = Color.White;
            btnSalvar.FlatStyle = FlatStyle.Flat;
            btnSalvar.FlatAppearance.BorderSize = 0;

            btnExcluir.BackColor = Color.FromArgb(180, 55, 55);
            btnExcluir.ForeColor = Color.White;
            btnExcluir.FlatStyle = FlatStyle.Flat;
            btnExcluir.FlatAppearance.BorderSize = 0;

            btnPesquisar.BackColor = VerdeTrevo;
            btnPesquisar.ForeColor = Color.White;
            btnPesquisar.FlatStyle = FlatStyle.Flat;
            btnPesquisar.FlatAppearance.BorderSize = 0;

            lblTotalPacientes.Text = "Pacientes encontrados: 0";
        }

        private void CarregarPacientes(string pesquisa = "")
        {
            try
            {
                using SqliteConnection conexao = Database.ObterConexao();
                conexao.Open();

                using SqliteCommand comando = conexao.CreateCommand();

                comando.CommandText = @"
                    SELECT
                        Id,
                        NomeCompleto AS Nome,
                        CPF,
                        DataNascimento AS Nascimento,
                        Telefone
                    FROM Pacientes
                    WHERE Ativo = 1
                      AND (
                            $pesquisa = ''
                            OR NomeCompleto LIKE $filtro
                            OR CPF LIKE $filtro
                          )
                    ORDER BY NomeCompleto;";

                string termo = pesquisa?.Trim() ?? string.Empty;

                comando.Parameters.AddWithValue("$pesquisa", termo);
                comando.Parameters.AddWithValue("$filtro", "%" + termo + "%");

                DataTable tabela = new DataTable();
                tabela.Columns.Add("Id", typeof(long));
                tabela.Columns.Add("Nome", typeof(string));
                tabela.Columns.Add("CPF", typeof(string));
                tabela.Columns.Add("Nascimento", typeof(string));
                tabela.Columns.Add("Telefone", typeof(string));

                using (SqliteDataReader leitor = comando.ExecuteReader())
                {
                    while (leitor.Read())
                    {
                        DataRow linha = tabela.NewRow();

                        linha["Id"] = leitor.IsDBNull(0)
                            ? 0L
                            : Convert.ToInt64(leitor.GetValue(0));

                        linha["Nome"] = ValorLeitor(leitor, 1);
                        linha["CPF"] = Helpers.Tema.FormatarCpf(ValorLeitor(leitor, 2));
                        linha["Nascimento"] = Helpers.Tema.DataBr(ValorLeitor(leitor, 3));
                        linha["Telefone"] = ValorLeitor(leitor, 4);

                        tabela.Rows.Add(linha);
                    }
                }

                carregandoSelecao = true;

                dgvPacientes.DataSource = null;
                dgvPacientes.DataSource = tabela;

                if (dgvPacientes.Columns["Id"] != null)
                    dgvPacientes.Columns["Id"].Visible = false;

                if (dgvPacientes.Columns["Nome"] != null)
                    dgvPacientes.Columns["Nome"].HeaderText = "Nome";

                if (dgvPacientes.Columns["CPF"] != null)
                    dgvPacientes.Columns["CPF"].HeaderText = "CPF";

                if (dgvPacientes.Columns["Nascimento"] != null)
                    dgvPacientes.Columns["Nascimento"].HeaderText = "Nascimento";

                if (dgvPacientes.Columns["Telefone"] != null)
                    dgvPacientes.Columns["Telefone"].HeaderText = "Telefone";

                lblTotalPacientes.Text =
                    $"Pacientes encontrados: {tabela.Rows.Count}";

                dgvPacientes.ClearSelection();
                dgvPacientes.CurrentCell = null;

                pacienteSelecionadoId = 0;
                carregandoSelecao = false;
            }
            catch (Exception ex)
            {
                carregandoSelecao = false;

                MessageBox.Show(
                    "Não foi possível carregar os pacientes.\n\n" + ex.Message,
                    "Trevo Odontologia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private static string ValorLeitor(
            SqliteDataReader leitor,
            int indice)
        {
            return leitor.IsDBNull(indice)
                ? string.Empty
                : Convert.ToString(leitor.GetValue(indice)) ?? string.Empty;
        }

        private void dgvPacientes_CellClick(
            object? sender,
            DataGridViewCellEventArgs e)
        {
            if (carregandoSelecao || e.RowIndex < 0)
                return;

            object? valor =
                dgvPacientes.Rows[e.RowIndex].Cells["Id"].Value;

            if (valor == null || valor == DBNull.Value)
                return;

            pacienteSelecionadoId = Convert.ToInt32(valor);
        }

        private int ObterPacienteSelecionado()
        {
            if (dgvPacientes.CurrentRow != null &&
                dgvPacientes.CurrentRow.Cells["Id"].Value != null)
            {
                pacienteSelecionadoId = Convert.ToInt32(
                    dgvPacientes.CurrentRow.Cells["Id"].Value);
            }

            return pacienteSelecionadoId;
        }

        private void btnVerTodos_Click(object? sender, EventArgs e)
        {
            int id = ObterPacienteSelecionado();

            if (id <= 0)
            {
                MessageBox.Show(
                    "Selecione um paciente na tabela para visualizar os dados.",
                    "Trevo Odontologia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            try
            {
                using SqliteConnection conexao = Database.ObterConexao();
                conexao.Open();

                using SqliteCommand comando = conexao.CreateCommand();

                comando.CommandText = @"
                    SELECT
                        NomeCompleto,
                        CPF,
                        DataNascimento,
                        Telefone,
                        Email,
                        CEP,
                        Logradouro,
                        Numero,
                        Complemento,
                        Bairro,
                        Cidade,
                        UF,
                        Observacoes
                    FROM Pacientes
                    WHERE Id = $id
                      AND Ativo = 1;";

                comando.Parameters.AddWithValue("$id", id);

                using SqliteDataReader leitor = comando.ExecuteReader();

                if (!leitor.Read())
                {
                    MessageBox.Show(
                        "Paciente não encontrado ou já excluído.",
                        "Trevo Odontologia",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    return;
                }

                string nascimento = TextoColuna(leitor, "DataNascimento");

                if (DateTime.TryParse(nascimento, out DateTime data))
                    nascimento = data.ToString("dd/MM/yyyy");

                StringBuilder dados = new StringBuilder();

                dados.AppendLine("DADOS COMPLETOS DO PACIENTE");
                dados.AppendLine(new string('─', 45));
                dados.AppendLine();
                dados.AppendLine("Nome completo: " +
                    TextoColuna(leitor, "NomeCompleto"));
                dados.AppendLine("CPF: " +
                    TextoColuna(leitor, "CPF"));
                dados.AppendLine("Data de nascimento: " + nascimento);
                dados.AppendLine("Telefone: " +
                    TextoColuna(leitor, "Telefone"));
                dados.AppendLine("E-mail: " +
                    TextoColuna(leitor, "Email"));
                dados.AppendLine();
                dados.AppendLine("ENDEREÇO");
                dados.AppendLine(new string('─', 45));
                dados.AppendLine("CEP: " +
                    TextoColuna(leitor, "CEP"));
                dados.AppendLine("Logradouro: " +
                    TextoColuna(leitor, "Logradouro"));
                dados.AppendLine("Número: " +
                    TextoColuna(leitor, "Numero"));
                dados.AppendLine("Complemento: " +
                    TextoColuna(leitor, "Complemento"));
                dados.AppendLine("Bairro: " +
                    TextoColuna(leitor, "Bairro"));
                dados.AppendLine("Cidade: " +
                    TextoColuna(leitor, "Cidade"));
                dados.AppendLine("UF: " +
                    TextoColuna(leitor, "UF"));
                dados.AppendLine();
                dados.AppendLine("OBSERVAÇÕES");
                dados.AppendLine(new string('─', 45));
                dados.AppendLine(
                    TextoColuna(leitor, "Observacoes") is string observacoes &&
                    !string.IsNullOrWhiteSpace(observacoes)
                        ? observacoes
                        : "Nenhuma observação cadastrada.");

                using Form telaDetalhes = new Form
                {
                    Text = "Trevo Odontologia - Dados do paciente",
                    StartPosition = FormStartPosition.CenterParent,
                    Size = new Size(650, 650),
                    MinimumSize = new Size(500, 450),
                    BackColor = Color.White,
                    Font = new Font("Segoe UI", 10F),
                    ShowInTaskbar = false
                };

                Panel topo = new Panel
                {
                    Dock = DockStyle.Top,
                    Height = 78,
                    BackColor = VerdeTrevo
                };

                Label titulo = new Label
                {
                    Text = "Dados do paciente",
                    Font = new Font("Segoe UI", 17F, FontStyle.Bold),
                    ForeColor = Color.White,
                    AutoSize = true,
                    Location = new Point(22, 12)
                };

                Label subtitulo = new Label
                {
                    Text = "Visualização completa do cadastro",
                    Font = new Font("Segoe UI", 9F),
                    ForeColor = Color.White,
                    AutoSize = true,
                    Location = new Point(24, 46)
                };

                topo.Controls.Add(titulo);
                topo.Controls.Add(subtitulo);

                TextBox txtDados = new TextBox
                {
                    Multiline = true,
                    ReadOnly = true,
                    ScrollBars = ScrollBars.Vertical,
                    WordWrap = true,
                    Dock = DockStyle.Fill,
                    BorderStyle = BorderStyle.FixedSingle,
                    BackColor = Color.White,
                    ForeColor = Color.FromArgb(45, 55, 50),
                    Font = new Font("Segoe UI", 10F),
                    Text = dados.ToString(),
                    TabStop = true
                };

                Panel painelTexto = new Panel
                {
                    Dock = DockStyle.Fill,
                    Padding = new Padding(20),
                    BackColor = Color.White
                };

                painelTexto.Controls.Add(txtDados);

                Panel rodape = new Panel
                {
                    Dock = DockStyle.Bottom,
                    Height = 62,
                    BackColor = Color.FromArgb(244, 248, 246)
                };

                Button btnFechar = new Button
                {
                    Text = "Fechar",
                    Width = 110,
                    Height = 36,
                    BackColor = VerdeTrevo,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Anchor = AnchorStyles.Right | AnchorStyles.Top,
                    Location = new Point(510, 13),
                    DialogResult = DialogResult.OK,
                    Cursor = Cursors.Hand
                };

                btnFechar.FlatAppearance.BorderSize = 0;
                btnFechar.Click += (s, args) => telaDetalhes.Close();

                rodape.Controls.Add(btnFechar);

                telaDetalhes.Controls.Add(painelTexto);
                telaDetalhes.Controls.Add(rodape);
                telaDetalhes.Controls.Add(topo);

                telaDetalhes.Shown += (s, args) =>
                {
                    btnFechar.Location = new Point(
                        rodape.ClientSize.Width - btnFechar.Width - 20,
                        13);
                };

                rodape.Resize += (s, args) =>
                {
                    btnFechar.Location = new Point(
                        rodape.ClientSize.Width - btnFechar.Width - 20,
                        13);
                };

                telaDetalhes.AcceptButton = btnFechar;

                telaDetalhes.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Não foi possível visualizar os dados do paciente.\n\n" +
                    ex.Message,
                    "Trevo Odontologia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void AbrirProntuario()
        {
            int id = ObterPacienteSelecionado();
            if (id <= 0)
            {
                MessageBox.Show("Selecione um paciente na tabela.", "Trevo Odontologia",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            TrevoNavegacao.AbrirProntuario(this, id);
        }

        private void btnEditar_Click(object? sender, EventArgs e)
        {
            int id = ObterPacienteSelecionado();

            if (id <= 0)
            {
                MessageBox.Show(
                    "Selecione um paciente na tabela para editar.",
                    "Trevo Odontologia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using SqliteConnection conexao = Database.ObterConexao();
                conexao.Open();

                using SqliteCommand comando = conexao.CreateCommand();

                comando.CommandText = @"
                    SELECT *
                    FROM Pacientes
                    WHERE Id = $id
                      AND Ativo = 1;";

                comando.Parameters.AddWithValue("$id", id);

                using SqliteDataReader leitor = comando.ExecuteReader();

                if (!leitor.Read())
                {
                    MessageBox.Show(
                        "Paciente não encontrado ou já excluído.",
                        "Trevo Odontologia",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);

                    LimparCampos();
                    CarregarPacientes(txtPesquisa.Text);
                    return;
                }

                pacienteEmEdicaoId = id;
                txtNome.Text = TextoColuna(leitor, "NomeCompleto");
                txtCPF.Text = TextoColuna(leitor, "CPF");
                txtTelefone.Text = TextoColuna(leitor, "Telefone");
                txtEmail.Text = TextoColuna(leitor, "Email");
                txtCEP.Text = TextoColuna(leitor, "CEP");
                txtLogradouro.Text = TextoColuna(leitor, "Logradouro");
                txtNumero.Text = TextoColuna(leitor, "Numero");
                txtComplemento.Text = TextoColuna(leitor, "Complemento");
                txtBairro.Text = TextoColuna(leitor, "Bairro");
                txtCidade.Text = TextoColuna(leitor, "Cidade");
                txtUF.Text = TextoColuna(leitor, "UF");
                txtObservacoes.Text = TextoColuna(leitor, "Observacoes");

                string nascimento = TextoColuna(leitor, "DataNascimento");

                if (DateTime.TryParse(nascimento, out DateTime data))
                {
                    dtpNascimento.Value = data;
                    dtpNascimento.Checked = true;
                }
                else
                {
                    dtpNascimento.Value = DateTime.Today;
                    dtpNascimento.Checked = false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Não foi possível carregar o paciente para edição.\n\n" +
                    ex.Message,
                    "Trevo Odontologia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private static string TextoColuna(
            SqliteDataReader leitor,
            string coluna)
        {
            int indice = leitor.GetOrdinal(coluna);

            return leitor.IsDBNull(indice)
                ? string.Empty
                : Convert.ToString(leitor.GetValue(indice)) ?? string.Empty;
        }

        private void btnSalvar_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtNome.Text))
            {
                MessageBox.Show(
                    "Informe o nome completo do paciente.",
                    "Validação",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                txtNome.Focus();
                return;
            }

            string cpf = ApenasNumeros(txtCPF.Text);

            if (!string.IsNullOrWhiteSpace(cpf) && !ValidarCPF(cpf))
            {
                MessageBox.Show(
                    "O CPF informado não é válido.",
                    "Validação",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                txtCPF.Focus();
                return;
            }

            if (dtpNascimento.Checked &&
                dtpNascimento.Value.Date > DateTime.Today)
            {
                MessageBox.Show(
                    "A data de nascimento não pode ser futura.",
                    "Validação",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using SqliteConnection conexao = Database.ObterConexao();
                conexao.Open();

                if (!string.IsNullOrWhiteSpace(cpf))
                {
                    using SqliteCommand verificar = conexao.CreateCommand();

                    verificar.CommandText = @"
                        SELECT COUNT(*)
                        FROM Pacientes
                        WHERE REPLACE(
                                  REPLACE(
                                      REPLACE(
                                          REPLACE(CPF, '.', ''),
                                      '-', ''),
                                  ' ', ''),
                              '/', '') = $cpf
                          AND Id <> $id
                          AND Ativo = 1
                          AND CPF IS NOT NULL
                          AND TRIM(CPF) <> '';";

                    verificar.Parameters.AddWithValue("$cpf", cpf);
                    verificar.Parameters.AddWithValue("$id", pacienteEmEdicaoId);

                    if (Convert.ToInt64(verificar.ExecuteScalar()) > 0)
                    {
                        MessageBox.Show(
                            "Já existe um paciente ativo cadastrado com esse CPF.",
                            "Cadastro de pacientes",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                        return;
                    }
                }

                using SqliteCommand comando = conexao.CreateCommand();

                if (pacienteEmEdicaoId == 0)
                {
                    comando.CommandText = @"
                        INSERT INTO Pacientes
                        (
                            NomeCompleto, CPF, DataNascimento, Telefone,
                            Email, CEP, Logradouro, Numero, Complemento,
                            Bairro, Cidade, UF, Observacoes
                        )
                        VALUES
                        (
                            $nome, $cpf, $nascimento, $telefone,
                            $email, $cep, $logradouro, $numero, $complemento,
                            $bairro, $cidade, $uf, $observacoes
                        );";
                }
                else
                {
                    comando.CommandText = @"
                        UPDATE Pacientes SET
                            NomeCompleto = $nome,
                            CPF = $cpf,
                            DataNascimento = $nascimento,
                            Telefone = $telefone,
                            Email = $email,
                            CEP = $cep,
                            Logradouro = $logradouro,
                            Numero = $numero,
                            Complemento = $complemento,
                            Bairro = $bairro,
                            Cidade = $cidade,
                            UF = $uf,
                            Observacoes = $observacoes,
                            AtualizadoEm = CURRENT_TIMESTAMP
                        WHERE Id = $id
                          AND Ativo = 1;";

                    comando.Parameters.AddWithValue("$id", pacienteEmEdicaoId);
                }

                comando.Parameters.AddWithValue("$nome", txtNome.Text.Trim());

                comando.Parameters.AddWithValue(
                    "$cpf",
                    string.IsNullOrWhiteSpace(cpf)
                        ? DBNull.Value
                        : cpf);

                comando.Parameters.AddWithValue(
                    "$nascimento",
                    dtpNascimento.Checked
                        ? dtpNascimento.Value.ToString("yyyy-MM-dd")
                        : DBNull.Value);

                comando.Parameters.AddWithValue("$telefone", ValorOuNulo(txtTelefone.Text));
                comando.Parameters.AddWithValue("$email", ValorOuNulo(txtEmail.Text));
                comando.Parameters.AddWithValue("$cep", ValorOuNulo(txtCEP.Text));
                comando.Parameters.AddWithValue("$logradouro", ValorOuNulo(txtLogradouro.Text));
                comando.Parameters.AddWithValue("$numero", ValorOuNulo(txtNumero.Text));
                comando.Parameters.AddWithValue("$complemento", ValorOuNulo(txtComplemento.Text));
                comando.Parameters.AddWithValue("$bairro", ValorOuNulo(txtBairro.Text));
                comando.Parameters.AddWithValue("$cidade", ValorOuNulo(txtCidade.Text));
                comando.Parameters.AddWithValue("$uf", ValorOuNulo(txtUF.Text.ToUpperInvariant()));
                comando.Parameters.AddWithValue("$observacoes", ValorOuNulo(txtObservacoes.Text));

                int afetadas = comando.ExecuteNonQuery();

                if (pacienteEmEdicaoId != 0 && afetadas == 0)
                {
                    MessageBox.Show(
                        "O paciente não foi atualizado. Verifique se ele ainda está ativo.",
                        "Trevo Odontologia",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                MessageBox.Show(
                    pacienteEmEdicaoId == 0
                        ? "Paciente cadastrado com sucesso."
                        : "Cadastro do paciente atualizado com sucesso.",
                    "Trevo Odontologia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                LimparCampos();
                CarregarPacientes(txtPesquisa.Text);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Não foi possível salvar o paciente.\n\n" + ex.Message,
                    "Trevo Odontologia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void btnExcluir_Click(object? sender, EventArgs e)
        {
            int id = ObterPacienteSelecionado();

            if (id <= 0)
            {
                MessageBox.Show(
                    "Selecione um paciente na tabela.",
                    "Trevo Odontologia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show(
                "Deseja realmente remover este paciente da listagem?",
                "Confirmar exclusão",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                using SqliteConnection conexao = Database.ObterConexao();
                conexao.Open();

                using SqliteCommand comando = conexao.CreateCommand();

                comando.CommandText = @"
                    UPDATE Pacientes
                    SET Ativo = 0,
                        AtualizadoEm = CURRENT_TIMESTAMP
                    WHERE Id = $id
                      AND Ativo = 1;";

                comando.Parameters.AddWithValue("$id", id);

                int afetadas = comando.ExecuteNonQuery();

                if (afetadas == 0)
                {
                    MessageBox.Show(
                        "O paciente não foi encontrado como ativo.",
                        "Trevo Odontologia",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
                else
                {
                    MessageBox.Show(
                        "Paciente removido da listagem.",
                        "Trevo Odontologia",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }

                LimparCampos();
                CarregarPacientes(txtPesquisa.Text);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Não foi possível remover o paciente.\n\n" + ex.Message,
                    "Trevo Odontologia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void btnNovo_Click(object? sender, EventArgs e)
        {
            LimparCampos();
            txtNome.Focus();
        }

        private void btnPesquisar_Click(object? sender, EventArgs e)
        {
            CarregarPacientes(txtPesquisa.Text);
        }

        private void txtPesquisa_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                CarregarPacientes(txtPesquisa.Text);
            }
        }

        private void btnVoltar_Click(object? sender, EventArgs e)
        {
            Close();
        }

        private void LimparCampos()
        {
            pacienteSelecionadoId = 0;
            pacienteEmEdicaoId = 0;

            txtNome.Clear();
            txtCPF.Clear();
            txtTelefone.Clear();
            txtEmail.Clear();
            txtCEP.Clear();
            txtLogradouro.Clear();
            txtNumero.Clear();
            txtComplemento.Clear();
            txtBairro.Clear();
            txtCidade.Clear();
            txtUF.Clear();
            txtObservacoes.Clear();

            dtpNascimento.Value = DateTime.Today;
            dtpNascimento.Checked = false;

            dgvPacientes.ClearSelection();
            dgvPacientes.CurrentCell = null;
        }

        private static object ValorOuNulo(string texto)
        {
            return string.IsNullOrWhiteSpace(texto)
                ? DBNull.Value
                : texto.Trim();
        }

        private static string ApenasNumeros(string texto)
        {
            return System.Text.RegularExpressions.Regex.Replace(
                texto ?? string.Empty, @"\D", string.Empty);
        }

        private static bool ValidarCPF(string cpf)
        {
            if (cpf.Length != 11 || cpf.Distinct().Count() == 1)
                return false;

            int soma = 0;

            for (int i = 0; i < 9; i++)
                soma += (cpf[i] - '0') * (10 - i);

            int resto = soma % 11;
            int digito1 = resto < 2 ? 0 : 11 - resto;

            if (digito1 != cpf[9] - '0')
                return false;

            soma = 0;

            for (int i = 0; i < 10; i++)
                soma += (cpf[i] - '0') * (11 - i);

            resto = soma % 11;
            int digito2 = resto < 2 ? 0 : 11 - resto;

            return digito2 == cpf[10] - '0';
        }
    }
}
