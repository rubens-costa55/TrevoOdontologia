using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms.Prontuario
{
    public class AbaResumo : AbaPaciente
    {
        public override string Titulo => "Resumo";

        private readonly Label lblAlerta;
        private readonly Label valProxima, valRealizadas, valPendente, valAberto;
        private readonly DataGridView grade;

        public AbaResumo()
        {
            lblAlerta = new Label
            {
                Dock = DockStyle.Top,
                Height = 38,
                Visible = false,
                BackColor = Tema.VermelhoClaro,
                ForeColor = Tema.Vermelho,
                Font = Tema.Fonte(9.5F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0)
            };

            var cards = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 104, WrapContents = false, BackColor = Tema.Fundo, Padding = new Padding(0, 10, 0, 0) };
            cards.Controls.Add(Tema.Indicador("📅", "Próxima consulta", Tema.Verde, Tema.VerdeClaro, out valProxima, 250));
            cards.Controls.Add(Tema.Indicador("✔", "Consultas realizadas", Tema.Azul, Tema.AzulClaro, out valRealizadas));
            cards.Controls.Add(Tema.Indicador("⚕", "Tratamentos pendentes", Tema.Laranja, Tema.LaranjaClaro, out valPendente));
            cards.Controls.Add(Tema.Indicador("$", "Em aberto no financeiro", Tema.Vermelho, Tema.VermelhoClaro, out valAberto));

            var titulo = Tema.Rotulo("Consultas do paciente", 11F, FontStyle.Bold, Tema.VerdeEscuro);
            titulo.Dock = DockStyle.Top;
            titulo.AutoSize = false;
            titulo.Height = 34;
            titulo.TextAlign = ContentAlignment.BottomLeft;

            grade = Grade(this);
            grade.CellPainting += (_, e) => Tema.PintarStatus(grade, e, "Status");
            grade.CellDoubleClick += (_, e) =>
            {
                if (e.RowIndex >= 0 && Dono != null &&
                    FrmAgendamentos.EditarConsulta(Dono, Convert.ToInt32(grade.Rows[e.RowIndex].Cells["Id"].Value)))
                {
                    Recarregar();
                    Notificar();
                }
            };

            Controls.Add(titulo);
            Controls.Add(cards);
            Controls.Add(lblAlerta);
        }

        protected override void Carregar()
        {
            string alergias = Convert.ToString(Db.Escalar(
                "SELECT Alergias FROM Anamneses WHERE PacienteId = $p;", "$p", PacienteId)) ?? "";
            bool temAlergia = alergias.Trim() != "" &&
                              !alergias.Trim().Equals("nenhuma", StringComparison.OrdinalIgnoreCase) &&
                              !alergias.Trim().Equals("não", StringComparison.OrdinalIgnoreCase);
            lblAlerta.Visible = temAlergia;
            lblAlerta.Text = "⚠  Alergias: " + alergias.Trim();

            DataTable proxima = Db.Tabela(@"
                SELECT DataConsulta, Hora FROM Agendamentos
                WHERE PacienteId = $p AND DataConsulta >= date('now', 'localtime')
                  AND Status IN ('Agendada', 'Confirmada')
                ORDER BY DataConsulta, Hora LIMIT 1;", "$p", PacienteId);
            valProxima.Text = proxima.Rows.Count == 0
                ? "Nenhuma"
                : (Tema.DataIso(proxima.Rows[0]["DataConsulta"])?.ToString("dd/MM") ?? "") + " às " + proxima.Rows[0]["Hora"];

            valRealizadas.Text = Db.Numero(
                "SELECT COUNT(*) FROM Agendamentos WHERE PacienteId = $p AND Status = 'Realizada';", "$p", PacienteId).ToString();

            valPendente.Text = Tema.Moeda(Db.Valor(@"
                SELECT COALESCE(SUM(Valor), 0) FROM TratamentoItens
                WHERE PacienteId = $p AND Status <> 'Realizado' AND Status <> 'Cancelado';", "$p", PacienteId));

            valAberto.Text = Tema.Moeda(Db.Valor(@"
                SELECT COALESCE(SUM(Valor), 0) FROM Lancamentos
                WHERE PacienteId = $p AND Tipo = 'Receita' AND Status = 'Pendente';", "$p", PacienteId));

            DataTable consultas = Db.Tabela(@"
                SELECT A.Id, A.DataConsulta, A.Hora, A.Procedimento,
                       COALESCE(Pr.Nome, A.Profissional) AS Profissional, A.Status
                FROM Agendamentos A
                LEFT JOIN Profissionais Pr ON Pr.Id = A.ProfissionalId
                WHERE A.PacienteId = $p
                ORDER BY A.DataConsulta DESC, A.Hora DESC;", "$p", PacienteId);
            consultas.Columns.Add("Data", typeof(string));
            foreach (DataRow r in consultas.Rows) r["Data"] = Tema.DataBr(r["DataConsulta"]);
            grade.DataSource = consultas;
            Tema.Colunas(grade, ("Data", "Data"), ("Hora", "Horário"), ("Procedimento", "Procedimento"),
                ("Profissional", "Profissional"), ("Status", "Status"));
            grade.ClearSelection();
        }
    }
}
