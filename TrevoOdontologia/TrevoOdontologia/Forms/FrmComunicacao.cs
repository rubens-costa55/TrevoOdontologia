using System;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;
using TrevoOdontologia.Services;

namespace TrevoOdontologia.Forms
{
    /// <summary>
    /// Mensagens prontas e envio pelo WhatsApp. O envio abre o WhatsApp
    /// (aplicativo ou WhatsApp Web) já com o texto preenchido; a pessoa só
    /// confere e clica em enviar. Não usa API paga.
    /// </summary>
    public class FrmComunicacao : TelaTrevo
    {
        private static readonly string[] Variaveis = { "{nome}", "{data}", "{horario}", "{profissional}", "{procedimento}" };

        // Mensagens prontas
        private readonly ListBox lstModelos;
        private readonly TextBox txtNomeModelo;
        private readonly TextBox txtTexto;
        private readonly ComboBox cboPaciente;
        private readonly ComboBox cboConsulta;
        private readonly TextBox txtPrevia;
        private DataTable modelos = new();
        private int modeloId;

        // Confirmações
        private readonly DateTimePicker dtpConfirmar;
        private readonly DataGridView gradeConfirmar;

        // Histórico
        private readonly DataGridView gradeHistorico;

        public FrmComunicacao() : base("Comunicação", "Mensagens prontas e envio pelo WhatsApp.")
        {
            var abas = new TabControl { Dock = DockStyle.Fill, Font = Tema.Fonte(9.5F), Padding = new Point(16, 6) };
            Corpo.Controls.Add(abas);

            // ================= Mensagens prontas =================
            var abaModelos = new TabPage("Mensagens prontas") { BackColor = Tema.Fundo, Padding = new Padding(12) };
            abas.TabPages.Add(abaModelos);

            var esquerda = Tema.Cartao(new Padding(8));
            esquerda.Dock = DockStyle.Left;
            esquerda.Width = 250;
            lstModelos = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                Font = Tema.Fonte(10F),
                ItemHeight = 34,
                DrawMode = DrawMode.OwnerDrawFixed
            };
            lstModelos.DrawItem += DesenharModelo;
            lstModelos.SelectedIndexChanged += (_, _) => SelecionarModelo();
            var btnNovoModelo = Tema.Botao("+  Novo modelo", false, 230);
            btnNovoModelo.Dock = DockStyle.Bottom;
            btnNovoModelo.Click += (_, _) => NovoModelo();
            esquerda.Controls.Add(lstModelos);
            esquerda.Controls.Add(btnNovoModelo);

            var direita = Tema.Cartao(new Padding(18, 12, 18, 12));
            direita.Dock = DockStyle.Right;
            direita.Width = 220;
            var fluxoVar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            fluxoVar.Controls.Add(Tema.Rotulo("Variáveis", 10F, FontStyle.Bold, Tema.VerdeEscuro));
            var dica = Tema.Rotulo("Clique para inserir no texto. Elas são trocadas pelos dados do paciente e da consulta.", 8.5F, cor: Tema.TextoSuave);
            dica.MaximumSize = new Size(180, 0);
            dica.Margin = new Padding(3, 4, 3, 10);
            fluxoVar.Controls.Add(dica);
            foreach (string v in Variaveis)
            {
                var b = Tema.Botao(v, false, 180);
                b.Height = 30;
                b.Margin = new Padding(0, 0, 0, 6);
                b.Font = Tema.Fonte(9F);
                b.Click += (_, _) => InserirVariavel(v);
                fluxoVar.Controls.Add(b);
            }
            direita.Controls.Add(fluxoVar);

            var centro = Tema.Cartao(new Padding(18, 12, 18, 12));
            centro.Dock = DockStyle.Fill;
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));

            txtNomeModelo = new TextBox { Dock = DockStyle.Fill, Font = Tema.Fonte(12F, FontStyle.Bold), BorderStyle = BorderStyle.None, ForeColor = Tema.VerdeEscuro, Margin = new Padding(3, 8, 3, 3) };
            layout.Controls.Add(txtNomeModelo, 0, 0);
            layout.SetColumnSpan(txtNomeModelo, 2);

            txtTexto = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, Font = Tema.Fonte(10.5F), BackColor = Color.FromArgb(240, 248, 243) };
            txtTexto.TextChanged += (_, _) => AtualizarPrevia();
            layout.Controls.Add(txtTexto, 0, 1);
            layout.SetColumnSpan(txtTexto, 2);

            // Sem margem na célula: a margem padrão (3px) cortava a borda de baixo dos botões.
            var botoesModelo = new FlowLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, Padding = new Padding(0, 8, 0, 0), WrapContents = false };
            var btnSalvarModelo = Tema.Botao("Salvar modelo", false, 130);
            btnSalvarModelo.Margin = new Padding(0, 0, 8, 0);
            btnSalvarModelo.Click += (_, _) => SalvarModelo();
            var btnExcluirModelo = Tema.BotaoPerigo("Excluir modelo");
            btnExcluirModelo.Margin = new Padding(0);
            btnExcluirModelo.Click += (_, _) => ExcluirModelo();
            botoesModelo.Controls.Add(btnSalvarModelo);
            botoesModelo.Controls.Add(btnExcluirModelo);
            layout.Controls.Add(botoesModelo, 0, 2);
            layout.SetColumnSpan(botoesModelo, 2);

            cboPaciente = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown, AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems };
            cboPaciente.SelectedIndexChanged += (_, _) => CarregarConsultasPaciente();
            cboConsulta = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            cboConsulta.SelectedIndexChanged += (_, _) => AtualizarPrevia();
            layout.Controls.Add(Campo("Paciente", cboPaciente), 0, 3);
            layout.Controls.Add(Campo("Consulta (para data, horário e profissional)", cboConsulta), 1, 3);

            txtPrevia = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = Tema.Fonte(10F), BackColor = Color.White };
            var grupoPrevia = new GroupBox { Dock = DockStyle.Fill, Text = "Prévia da mensagem", Font = Tema.Fonte(9F), ForeColor = Tema.TextoSuave, Padding = new Padding(8) };
            grupoPrevia.Controls.Add(txtPrevia);
            layout.Controls.Add(grupoPrevia, 0, 4);
            layout.SetColumnSpan(grupoPrevia, 2);

            var btnEnviar = Tema.Botao("Enviar pelo WhatsApp", true, 200);
            btnEnviar.BackColor = Color.FromArgb(37, 160, 90);
            btnEnviar.Margin = new Padding(0, 8, 0, 0);
            btnEnviar.Click += (_, _) => EnviarModelo();
            layout.Controls.Add(btnEnviar, 0, 5);
            centro.Controls.Add(layout);

            var meio = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14, 0, 14, 0) };
            meio.Controls.Add(centro);
            abaModelos.Controls.Add(meio);
            abaModelos.Controls.Add(esquerda);
            abaModelos.Controls.Add(direita);
            meio.BringToFront();

            // ================= Confirmações =================
            var abaConfirmar = new TabPage("Confirmar consultas") { BackColor = Tema.Fundo, Padding = new Padding(12) };
            abas.TabPages.Add(abaConfirmar);
            var barraConf = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(0, 2, 0, 8) };
            barraConf.Controls.Add(new Label { Text = "Consultas do dia:", AutoSize = true, Margin = new Padding(0, 9, 6, 0) });
            dtpConfirmar = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Width = 130, Value = DateTime.Today.AddDays(1), Margin = new Padding(0, 5, 16, 0) };
            dtpConfirmar.ValueChanged += (_, _) => CarregarConfirmacoes();
            barraConf.Controls.Add(dtpConfirmar);
            BotaoBarra(barraConf, "Enviar lembrete (WhatsApp)", true, EnviarLembrete);
            BotaoBarra(barraConf, "Marcar como confirmada", false, MarcarConfirmada);
            abaConfirmar.Controls.Add(barraConf);
            gradeConfirmar = CriarGrade(abaConfirmar);
            gradeConfirmar.CellPainting += (_, e) => Tema.PintarStatus(gradeConfirmar, e, "Status");

            // ================= Histórico =================
            var abaHistorico = new TabPage("Histórico de envios") { BackColor = Tema.Fundo, Padding = new Padding(12) };
            abas.TabPages.Add(abaHistorico);
            gradeHistorico = CriarGrade(abaHistorico);
            gradeHistorico.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            gradeHistorico.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;

            abas.SelectedIndexChanged += (_, _) =>
            {
                if (abas.SelectedTab == abaConfirmar) CarregarConfirmacoes();
                else if (abas.SelectedTab == abaHistorico) CarregarHistorico();
            };

            Load += (_, _) =>
            {
                CarregarModelos();
                CarregarPacientes();
            };
        }

        private static Control Campo(string rotulo, Control controle)
        {
            var painel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 22, 10, 6) };
            painel.Controls.Add(controle);
            painel.Controls.Add(new Label { Text = rotulo, AutoSize = true, ForeColor = Tema.TextoSuave, Location = new Point(0, 2) });
            return painel;
        }

        private void BotaoBarra(Control destino, string texto, bool primario, Action acao)
        {
            var b = Tema.Botao(texto, primario);
            b.Margin = new Padding(0, 0, 8, 0);
            b.Click += (_, _) => acao();
            destino.Controls.Add(b);
        }

        // ================= Modelos =================

        private void DesenharModelo(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool selecionado = (e.State & DrawItemState.Selected) != 0;
            using (var fundo = new SolidBrush(selecionado ? Tema.VerdeClaro : Color.White))
                e.Graphics.FillRectangle(fundo, e.Bounds);
            TextRenderer.DrawText(e.Graphics, lstModelos.Items[e.Index].ToString(),
                Tema.Fonte(9.5F, selecionado ? FontStyle.Bold : FontStyle.Regular),
                new Rectangle(e.Bounds.X + 10, e.Bounds.Y, e.Bounds.Width - 10, e.Bounds.Height),
                selecionado ? Tema.Verde : Tema.Texto, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }

        private void CarregarModelos(int selecionar = 0)
        {
            modelos = Db.Tabela("SELECT Id, Nome, Texto FROM ModelosMensagem ORDER BY Id;");
            lstModelos.Items.Clear();
            foreach (DataRow r in modelos.Rows) lstModelos.Items.Add(r["Nome"]);
            if (lstModelos.Items.Count == 0) return;

            int indice = 0;
            for (int i = 0; i < modelos.Rows.Count; i++)
                if (Convert.ToInt32(modelos.Rows[i]["Id"]) == selecionar) indice = i;
            lstModelos.SelectedIndex = indice;
        }

        private void SelecionarModelo()
        {
            if (lstModelos.SelectedIndex < 0) return;
            DataRow r = modelos.Rows[lstModelos.SelectedIndex];
            modeloId = Convert.ToInt32(r["Id"]);
            txtNomeModelo.Text = (string)r["Nome"];
            // O TextBox do Windows só quebra linha com CRLF.
            txtTexto.Text = ((string)r["Texto"]).Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
        }

        private void NovoModelo()
        {
            modeloId = 0;
            lstModelos.ClearSelected();
            txtNomeModelo.Text = "Novo modelo";
            txtTexto.Text = "Olá, {nome}! ";
            txtNomeModelo.Focus();
            txtNomeModelo.SelectAll();
        }

        private void InserirVariavel(string variavel)
        {
            int pos = txtTexto.SelectionStart;
            txtTexto.Text = txtTexto.Text.Insert(pos, variavel);
            txtTexto.SelectionStart = pos + variavel.Length;
            txtTexto.Focus();
        }

        private void SalvarModelo()
        {
            string nome = txtNomeModelo.Text.Trim();
            if (nome == "" || txtTexto.Text.Trim() == "")
            {
                Tema.Aviso("Informe o nome e o texto do modelo.");
                return;
            }
            if (Db.Numero("SELECT COUNT(*) FROM ModelosMensagem WHERE Nome = $n AND Id <> $id;", "$n", nome, "$id", modeloId) > 0)
            {
                Tema.Aviso("Já existe um modelo com esse nome.");
                return;
            }

            if (modeloId == 0)
                modeloId = (int)Db.Inserir("INSERT INTO ModelosMensagem (Nome, Texto) VALUES ($n, $t);", "$n", nome, "$t", txtTexto.Text);
            else
                Db.Executar("UPDATE ModelosMensagem SET Nome = $n, Texto = $t WHERE Id = $id;", "$n", nome, "$t", txtTexto.Text, "$id", modeloId);
            CarregarModelos(modeloId);
            Tema.Info("Modelo salvo.");
        }

        private void ExcluirModelo()
        {
            if (modeloId == 0 || !Tema.Confirmar($"Excluir o modelo \"{txtNomeModelo.Text}\"?")) return;
            Db.Executar("DELETE FROM ModelosMensagem WHERE Id = $id;", "$id", modeloId);
            CarregarModelos();
        }

        // ================= Paciente, consulta e prévia =================

        private sealed record Opcao(int Id, string Texto)
        {
            public override string ToString() => Texto;
        }

        private void CarregarPacientes()
        {
            cboPaciente.Items.Clear();
            foreach (DataRow r in Db.Tabela("SELECT Id, NomeCompleto FROM Pacientes WHERE Ativo = 1 ORDER BY NomeCompleto;").Rows)
                cboPaciente.Items.Add(new Opcao(Convert.ToInt32(r["Id"]), (string)r["NomeCompleto"]));
        }

        private int PacienteSelecionado => (cboPaciente.SelectedItem as Opcao)?.Id ?? 0;

        private void CarregarConsultasPaciente()
        {
            cboConsulta.Items.Clear();
            cboConsulta.Items.Add(new Opcao(0, "— sem consulta —"));
            if (PacienteSelecionado > 0)
            {
                var t = Db.Tabela(@"SELECT Id, DataConsulta, Hora, Procedimento FROM Agendamentos
                    WHERE PacienteId = $p AND Status <> 'Cancelada'
                    ORDER BY CASE WHEN DataConsulta >= date('now','localtime') THEN 0 ELSE 1 END,
                             CASE WHEN DataConsulta >= date('now','localtime') THEN DataConsulta END ASC,
                             DataConsulta DESC LIMIT 15;", "$p", PacienteSelecionado);
                foreach (DataRow r in t.Rows)
                    cboConsulta.Items.Add(new Opcao(Convert.ToInt32(r["Id"]), $"{Tema.DataBr(r["DataConsulta"])} {r["Hora"]} – {r["Procedimento"]}"));
            }
            cboConsulta.SelectedIndex = cboConsulta.Items.Count > 1 ? 1 : 0;
            AtualizarPrevia();
        }

        /// <summary>Troca as variáveis pelos dados reais.</summary>
        public static string Preencher(string texto, int pacienteId, int consultaId)
        {
            if (pacienteId > 0)
            {
                string nome = Convert.ToString(Db.Escalar("SELECT NomeCompleto FROM Pacientes WHERE Id = $id;", "$id", pacienteId)) ?? "";
                texto = texto.Replace("{nome}", nome.Split(' ')[0]);
            }
            if (consultaId > 0)
            {
                var t = Db.Tabela(@"SELECT A.DataConsulta, A.Hora, A.Procedimento, COALESCE(Pr.Nome, A.Profissional) AS Profissional
                    FROM Agendamentos A LEFT JOIN Profissionais Pr ON Pr.Id = A.ProfissionalId WHERE A.Id = $id;", "$id", consultaId);
                if (t.Rows.Count > 0)
                {
                    DataRow r = t.Rows[0];
                    texto = texto.Replace("{data}", Tema.DataBr(r["DataConsulta"]))
                                 .Replace("{horario}", Convert.ToString(r["Hora"]))
                                 .Replace("{procedimento}", Convert.ToString(r["Procedimento"])?.ToLowerInvariant())
                                 .Replace("{profissional}", Convert.ToString(r["Profissional"]));
                }
            }
            return texto;
        }

        private void AtualizarPrevia()
        {
            int consulta = (cboConsulta.SelectedItem as Opcao)?.Id ?? 0;
            txtPrevia.Text = Preencher(txtTexto.Text, PacienteSelecionado, consulta).Replace("\n", Environment.NewLine);
        }

        private void EnviarModelo()
        {
            if (PacienteSelecionado == 0)
            {
                Tema.Aviso("Escolha o paciente.");
                return;
            }
            string texto = Preencher(txtTexto.Text, PacienteSelecionado, (cboConsulta.SelectedItem as Opcao)?.Id ?? 0);
            if (Regex.IsMatch(texto, @"\{(nome|data|horario|profissional|procedimento)\}") &&
                !Tema.Confirmar("Algumas variáveis ficaram sem valor (escolha uma consulta para preenchê-las). Enviar mesmo assim?"))
                return;
            AbrirWhatsApp(PacienteSelecionado, txtNomeModelo.Text, texto);
        }

        /// <summary>Abre o WhatsApp com a mensagem pronta e registra no histórico.</summary>
        public static bool AbrirWhatsApp(int pacienteId, string modelo, string texto)
        {
            string telefone = Convert.ToString(Db.Escalar("SELECT Telefone FROM Pacientes WHERE Id = $id;", "$id", pacienteId)) ?? "";
            string numero = Regex.Replace(telefone, @"\D", "");
            if (numero.Length is 10 or 11) numero = "55" + numero;
            if (numero.Length < 12)
            {
                Tema.Aviso("O paciente não tem um telefone válido com DDD no cadastro.");
                return false;
            }

            try
            {
                string url = $"https://wa.me/{numero}?text={Uri.EscapeDataString(texto.Replace("\r\n", "\n"))}";
                if (!Externo.Abrir(url, "o WhatsApp")) return false;
                Db.Executar("INSERT INTO MensagensEnviadas (PacienteId, Modelo, Telefone, Texto) VALUES ($p, $m, $t, $x);",
                    "$p", pacienteId, "$m", modelo, "$t", telefone, "$x", texto);
                return true;
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível abrir o WhatsApp.", ex);
                return false;
            }
        }

        // ================= Confirmações =================

        private void CarregarConfirmacoes()
        {
            DataTable t = Db.Tabela(@"
                SELECT A.Id, A.PacienteId, A.Hora, P.NomeCompleto AS Paciente, COALESCE(P.Telefone, '') AS Telefone,
                       A.Procedimento, COALESCE(Pr.Nome, A.Profissional) AS Profissional, A.Status,
                       (SELECT MAX(M.EnviadaEm) FROM MensagensEnviadas M
                         WHERE M.PacienteId = A.PacienteId AND M.EnviadaEm >= date(A.DataConsulta, '-7 days')) AS Lembrete
                FROM Agendamentos A
                JOIN Pacientes P ON P.Id = A.PacienteId
                LEFT JOIN Profissionais Pr ON Pr.Id = A.ProfissionalId
                WHERE A.DataConsulta = $d AND A.Status NOT IN ('Cancelada', 'Faltou')
                ORDER BY A.Hora;", "$d", Db.Data(dtpConfirmar.Value));
            t.Columns.Add("Enviado", typeof(string));
            foreach (DataRow r in t.Rows)
                r["Enviado"] = r["Lembrete"] == DBNull.Value ? "" : "Enviado " + Tema.DataBr(r["Lembrete"]);
            gradeConfirmar.DataSource = t;
            Tema.Colunas(gradeConfirmar, ("Hora", "Horário"), ("Paciente", "Paciente"), ("Telefone", "Telefone"),
                ("Procedimento", "Procedimento"), ("Profissional", "Profissional"), ("Enviado", "Lembrete"), ("Status", "Status"));
            gradeConfirmar.ClearSelection();
        }

        private DataGridViewRow? LinhaConfirmar()
        {
            if (gradeConfirmar.CurrentRow == null || gradeConfirmar.SelectedRows.Count == 0)
            {
                Tema.Aviso("Selecione uma consulta na tabela.");
                return null;
            }
            return gradeConfirmar.CurrentRow;
        }

        private void EnviarLembrete()
        {
            if (LinhaConfirmar() is not { } linha) return;
            string modelo = Convert.ToString(Db.Escalar("SELECT Texto FROM ModelosMensagem WHERE Nome = 'Confirmação de consulta';"))
                            ?? "Olá, {nome}! Confirmamos sua consulta em {data} às {horario}. Trevo Odontologia.";
            int paciente = Convert.ToInt32(linha.Cells["PacienteId"].Value);
            string texto = Preencher(modelo, paciente, Convert.ToInt32(linha.Cells["Id"].Value));
            if (AbrirWhatsApp(paciente, "Confirmação de consulta", texto)) CarregarConfirmacoes();
        }

        private void MarcarConfirmada()
        {
            if (LinhaConfirmar() is not { } linha) return;
            Db.Executar("UPDATE Agendamentos SET Status = 'Confirmada', AtualizadoEm = CURRENT_TIMESTAMP WHERE Id = $id;",
                "$id", Convert.ToInt32(linha.Cells["Id"].Value));
            CarregarConfirmacoes();
        }

        // ================= Histórico =================

        private void CarregarHistorico()
        {
            DataTable t = Db.Tabela(@"
                SELECT M.Id, M.EnviadaEm, COALESCE(P.NomeCompleto, '') AS Paciente, M.Telefone,
                       COALESCE(M.Modelo, '') AS Modelo, M.Texto
                FROM MensagensEnviadas M LEFT JOIN Pacientes P ON P.Id = M.PacienteId
                ORDER BY M.EnviadaEm DESC LIMIT 500;");
            t.Columns.Add("Quando", typeof(string));
            foreach (DataRow r in t.Rows)
            {
                // EnviadaEm é gravado em UTC pelo SQLite (CURRENT_TIMESTAMP).
                r["Quando"] = DateTime.TryParse(Convert.ToString(r["EnviadaEm"]), System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AssumeUniversal, out DateTime quando)
                    ? quando.ToLocalTime().ToString("dd/MM/yyyy HH:mm") : "";
            }
            gradeHistorico.DataSource = t;
            Tema.Colunas(gradeHistorico, ("Quando", "Enviada em"), ("Paciente", "Paciente"), ("Telefone", "Telefone"),
                ("Modelo", "Modelo"), ("Texto", "Mensagem"));
            gradeHistorico.Columns["Texto"]!.FillWeight = 260;
            gradeHistorico.ClearSelection();
        }
    }
}
