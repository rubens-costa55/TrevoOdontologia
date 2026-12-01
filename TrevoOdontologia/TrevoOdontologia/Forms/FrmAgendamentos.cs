
using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using TrevoOdontologia.Data;

namespace TrevoOdontologia.Forms
{
    public partial class FrmAgendamentos : Form
    {
        private readonly Color verde = Color.FromArgb(21, 94, 72);
        private int consultaId;
        private bool carregando;

        public FrmAgendamentos()
        {
            InitializeComponent();
            TrevoMenuLateral.Aplicar(this, "Agendamentos");
            ConfigurarTabela();
            InicializarBanco();
            CarregarPacientes();
            PrepararHorarios();
            LimparFormulario();
            CarregarConsultas();
        }

        private void InicializarBanco()
        {
            using var conexao = Database.ObterConexao();
            conexao.Open();

            using var cmd = conexao.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS Agendamentos (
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
                ON Agendamentos(DataConsulta);";

            cmd.ExecuteNonQuery();
        }

        private void ConfigurarTabela()
        {
            dgvConsultas.ReadOnly = true;
            dgvConsultas.AllowUserToAddRows = false;
            dgvConsultas.AllowUserToDeleteRows = false;
            dgvConsultas.MultiSelect = false;
            dgvConsultas.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;
            dgvConsultas.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;
            dgvConsultas.RowHeadersVisible = false;
            dgvConsultas.BackgroundColor = Color.White;
            dgvConsultas.EnableHeadersVisualStyles = false;

            dgvConsultas.ColumnHeadersDefaultCellStyle.BackColor = verde;
            dgvConsultas.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvConsultas.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 9F, FontStyle.Bold);

            dgvConsultas.DefaultCellStyle.SelectionBackColor =
                Color.FromArgb(210, 235, 220);
            dgvConsultas.DefaultCellStyle.SelectionForeColor = Color.Black;

            dgvConsultas.CellDoubleClick +=
                DgvConsultas_CellDoubleClick;
        }

        private void InicializarDados()
        {
            // Reservado para futuras inicializações.
        }

        private void CarregarPacientes()
        {
            using var conexao = Database.ObterConexao();
            conexao.Open();

            using var cmd = conexao.CreateCommand();
            cmd.CommandText = @"
                SELECT Id, NomeCompleto
                FROM Pacientes
                WHERE Ativo = 1
                ORDER BY NomeCompleto;";

            using var leitor = cmd.ExecuteReader();
            var tabela = new DataTable();
            tabela.Load(leitor);

            cboPaciente.DataSource = tabela;
            cboPaciente.DisplayMember = "NomeCompleto";
            cboPaciente.ValueMember = "Id";
            cboPaciente.SelectedIndex = -1;
        }

        private void PrepararHorarios()
        {
            cboHorario.Items.Clear();

            for (int minutos = 7 * 60;
                 minutos <= 20 * 60 + 45;
                 minutos += 15)
            {
                cboHorario.Items.Add(
                    $"{minutos / 60:00}:{minutos % 60:00}");
            }

            cboHorario.SelectedItem = "08:00";
        }

        private void CarregarConsultas()
        {
            if (dgvConsultas == null)
                return;

            try
            {
                carregando = true;

                using var conexao = Database.ObterConexao();
                conexao.Open();

                using var cmd = conexao.CreateCommand();
                cmd.CommandText = @"
                    SELECT
                        A.Id,
                        A.DataConsulta AS Data,
                        A.Hora AS Horario,
                        P.NomeCompleto AS Paciente,
                        A.Procedimento,
                        A.Profissional,
                        A.DuracaoMinutos AS Duracao,
                        A.Status
                    FROM Agendamentos A
                    INNER JOIN Pacientes P
                        ON P.Id = A.PacienteId
                    WHERE
                        ($pesquisa = ''
                         OR P.NomeCompleto LIKE $termo
                         OR A.Procedimento LIKE $termo
                         OR A.Profissional LIKE $termo)
                        AND ($todas = 1 OR A.DataConsulta = $data)
                        AND ($status = 'Todos'
                             OR A.Status = $status)
                    ORDER BY A.DataConsulta, A.Hora;";

                string pesquisa = txtPesquisa.Text.Trim();

                cmd.Parameters.AddWithValue("$pesquisa", pesquisa);
                cmd.Parameters.AddWithValue("$termo", "%" + pesquisa + "%");
                cmd.Parameters.AddWithValue(
                    "$todas", chkTodasDatas.Checked ? 1 : 0);
                cmd.Parameters.AddWithValue(
                    "$data", dtpFiltroData.Value.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue(
                    "$status",
                    cboFiltroStatus.SelectedItem?.ToString() ?? "Todos");

                using var leitor = cmd.ExecuteReader();
                var tabela = new DataTable();
                tabela.Load(leitor);

                dgvConsultas.DataSource = tabela;

                if (dgvConsultas.Columns["Id"] != null)
                    dgvConsultas.Columns["Id"].Visible = false;

                lblTotal.Text =
                    $"Consultas encontradas: {tabela.Rows.Count}";

                dgvConsultas.ClearSelection();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Erro ao carregar consultas:\n" + ex.Message,
                    "Trevo Odontologia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                carregando = false;
            }
        }

        private void BtnSalvar_Click(object? sender, EventArgs e)
        {
            if (cboPaciente.SelectedIndex < 0 ||
                cboPaciente.SelectedValue == null ||
                cboPaciente.SelectedValue is DataRowView)
            {
                MessageBox.Show("Selecione um paciente cadastrado.");
                return;
            }

            if (string.IsNullOrWhiteSpace(txtProcedimento.Text) ||
                string.IsNullOrWhiteSpace(txtProfissional.Text))
            {
                MessageBox.Show(
                    "Informe o procedimento e o profissional.");
                return;
            }

            if (cboHorario.SelectedItem == null ||
                cboDuracao.SelectedItem == null ||
                cboStatus.SelectedItem == null)
            {
                MessageBox.Show(
                    "Confira o horário, a duração e o status.");
                return;
            }

            string data = dtpData.Value.ToString("yyyy-MM-dd");
            string hora = cboHorario.SelectedItem.ToString()!;
            int duracao = int.Parse(
                cboDuracao.SelectedItem.ToString()!.Split(' ')[0]);
            string profissional = txtProfissional.Text.Trim();
            string status = cboStatus.SelectedItem.ToString()!;
            int paciente = Convert.ToInt32(cboPaciente.SelectedValue);

            try
            {
                using var conexao = Database.ObterConexao();
                conexao.Open();

                int inicio = TimeSpan.Parse(hora).Hours * 60
                    + TimeSpan.Parse(hora).Minutes;

                using (var conflito = conexao.CreateCommand())
                {
                    conflito.CommandText = @"
                        SELECT COUNT(*)
                        FROM Agendamentos
                        WHERE DataConsulta = $data
                          AND LOWER(TRIM(Profissional)) =
                              LOWER(TRIM($prof))
                          AND Status <> 'Cancelada'
                          AND Id <> $id
                          AND (
                            CAST(substr(Hora,1,2) AS INTEGER) * 60
                            + CAST(substr(Hora,4,2) AS INTEGER)
                          ) < $fim
                          AND (
                            CAST(substr(Hora,1,2) AS INTEGER) * 60
                            + CAST(substr(Hora,4,2) AS INTEGER)
                            + DuracaoMinutos
                          ) > $inicio;";

                    conflito.Parameters.AddWithValue("$data", data);
                    conflito.Parameters.AddWithValue("$prof", profissional);
                    conflito.Parameters.AddWithValue("$id", consultaId);
                    conflito.Parameters.AddWithValue("$inicio", inicio);
                    conflito.Parameters.AddWithValue("$fim", inicio + duracao);

                    if (status != "Cancelada" &&
                        Convert.ToInt32(conflito.ExecuteScalar()) > 0)
                    {
                        MessageBox.Show(
                            "Esse profissional já possui uma consulta nesse intervalo.",
                            "Conflito de horário",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                        return;
                    }
                }

                using var cmd = conexao.CreateCommand();

                if (consultaId == 0)
                {
                    cmd.CommandText = @"
                        INSERT INTO Agendamentos
                        (
                            PacienteId, DataConsulta, Hora,
                            DuracaoMinutos, Procedimento,
                            Profissional, Status, Observacoes
                        )
                        VALUES
                        (
                            $paciente, $data, $hora, $duracao,
                            $procedimento, $profissional, $status, $obs
                        );";
                }
                else
                {
                    cmd.CommandText = @"
                        UPDATE Agendamentos SET
                            PacienteId = $paciente,
                            DataConsulta = $data,
                            Hora = $hora,
                            DuracaoMinutos = $duracao,
                            Procedimento = $procedimento,
                            Profissional = $profissional,
                            Status = $status,
                            Observacoes = $obs,
                            AtualizadoEm = CURRENT_TIMESTAMP
                        WHERE Id = $id;";

                    cmd.Parameters.AddWithValue("$id", consultaId);
                }

                cmd.Parameters.AddWithValue("$paciente", paciente);
                cmd.Parameters.AddWithValue("$data", data);
                cmd.Parameters.AddWithValue("$hora", hora);
                cmd.Parameters.AddWithValue("$duracao", duracao);
                cmd.Parameters.AddWithValue(
                    "$procedimento", txtProcedimento.Text.Trim());
                cmd.Parameters.AddWithValue("$profissional", profissional);
                cmd.Parameters.AddWithValue("$status", status);
                cmd.Parameters.AddWithValue(
                    "$obs",
                    string.IsNullOrWhiteSpace(txtObservacoes.Text)
                        ? DBNull.Value
                        : txtObservacoes.Text.Trim());

                cmd.ExecuteNonQuery();

                MessageBox.Show(
                    consultaId == 0
                        ? "Consulta agendada com sucesso!"
                        : "Consulta atualizada com sucesso!",
                    "Trevo Odontologia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                LimparFormulario();
                CarregarConsultas();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Erro ao salvar consulta:\n" + ex.Message,
                    "Trevo Odontologia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void DgvConsultas_CellDoubleClick(
            object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            int id = Convert.ToInt32(
                dgvConsultas.Rows[e.RowIndex].Cells["Id"].Value);

            try
            {
                using var conexao = Database.ObterConexao();
                conexao.Open();

                using var cmd = conexao.CreateCommand();
                cmd.CommandText =
                    "SELECT * FROM Agendamentos WHERE Id = $id;";
                cmd.Parameters.AddWithValue("$id", id);

                using var leitor = cmd.ExecuteReader();

                if (!leitor.Read())
                    return;

                consultaId = id;
                cboPaciente.SelectedValue =
                    Convert.ToInt32(leitor["PacienteId"]);

                dtpData.Value = DateTime.Parse(
                    leitor["DataConsulta"].ToString()!);

                cboHorario.SelectedItem = leitor["Hora"].ToString();

                string duracao = leitor["DuracaoMinutos"] + " minutos";
                cboDuracao.SelectedItem =
                    cboDuracao.Items.Contains(duracao)
                        ? duracao
                        : "60 minutos";

                txtProcedimento.Text =
                    leitor["Procedimento"].ToString();
                txtProfissional.Text =
                    leitor["Profissional"].ToString();
                txtObservacoes.Text =
                    leitor["Observacoes"] == DBNull.Value
                        ? ""
                        : leitor["Observacoes"].ToString();

                cboStatus.SelectedItem = leitor["Status"].ToString();

                lblTituloFormulario.Text =
                    $"Editando consulta #{id}";
                btnSalvar.Text = "Salvar alterações";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Erro ao abrir consulta:\n" + ex.Message);
            }
        }

        private void BtnCancelar_Click(object? sender, EventArgs e)
        {
            if (dgvConsultas.SelectedRows.Count == 0)
            {
                MessageBox.Show(
                    "Selecione uma consulta na tabela.");
                return;
            }

            int id = Convert.ToInt32(
                dgvConsultas.SelectedRows[0].Cells["Id"].Value);

            if (MessageBox.Show(
                "Deseja cancelar esta consulta?",
                "Confirmar cancelamento",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                using var conexao = Database.ObterConexao();
                conexao.Open();

                using var cmd = conexao.CreateCommand();
                cmd.CommandText = @"
                    UPDATE Agendamentos
                    SET Status = 'Cancelada',
                        AtualizadoEm = CURRENT_TIMESTAMP
                    WHERE Id = $id;";

                cmd.Parameters.AddWithValue("$id", id);
                cmd.ExecuteNonQuery();

                LimparFormulario();
                CarregarConsultas();

                MessageBox.Show("Consulta cancelada.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Erro ao cancelar consulta:\n" + ex.Message);
            }
        }

        private void LimparFormulario()
        {
            consultaId = 0;
            cboPaciente.SelectedIndex = -1;
            dtpData.Value = DateTime.Today;
            cboHorario.SelectedItem = "08:00";
            cboDuracao.SelectedItem = "60 minutos";
            cboStatus.SelectedItem = "Agendada";
            txtProcedimento.Clear();
            txtProfissional.Clear();
            txtObservacoes.Clear();

            lblTituloFormulario.Text = "Nova consulta";
            btnSalvar.Text = "Salvar consulta";

            if (dgvConsultas != null)
                dgvConsultas.ClearSelection();
        }

        private void BtnNovo_Click(object? sender, EventArgs e)
        {
            LimparFormulario();
        }

        private void BtnAtualizar_Click(object? sender, EventArgs e)
        {
            CarregarConsultas();
        }

        private void FiltrosAlterados(object? sender, EventArgs e)
        {
            if (!carregando)
                CarregarConsultas();
        }
    }
}
