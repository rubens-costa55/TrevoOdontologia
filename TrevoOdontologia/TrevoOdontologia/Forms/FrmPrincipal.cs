using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
using TrevoOdontologia.Data;
using TrevoOdontologia.Forms.Controles;
using TrevoOdontologia.Helpers;
using TrevoOdontologia.Services;

namespace TrevoOdontologia.Forms
{
    /// <summary>Dashboard: resumo do dia, agenda, calendário e próximo paciente.</summary>
    public class FrmPrincipal : TelaTrevo
    {
        /// <summary>
        /// Verdadeiro quando o usuário escolheu "Sair" (encerrar a sessão).
        /// O login usa isso para reaparecer em vez de fechar o sistema.
        /// </summary>
        public bool VoltarParaLogin { get; private set; }

        private readonly Label valHoje, valPacientes, valTratamentos, valConfirmar, valRecebido;
        private readonly Label subHoje, subRecebido;
        private readonly Label lblAgendaTitulo;
        private readonly DataGridView grade;
        private readonly MonthCalendar calendario;
        private readonly Panel cartaoProximo;
        private readonly Label lblProxHora, lblProxNome, lblProxProc;
        private readonly Button btnIniciar;
        private int proximoId, proximoPaciente;
        private readonly FlowLayoutPanel painelLembretes;
        private DateTime diaAgenda = DateTime.Today;
        private readonly FaixaAviso faixaBackup = new();

        public FrmPrincipal() : base("Dashboard", "")
        {
            var usuario = Sessao.Usuario;
            string primeiroNome = usuario?.Nome.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault(p => !p.EndsWith(".")) ?? "";
            string tratamento = usuario?.Nome.Split(' ').FirstOrDefault(p => p is "Dr." or "Dra.") ?? "";
            LblTitulo.Text = $"Olá, {(tratamento + " " + primeiroNome).Trim()}!";
            string hoje = DateTime.Today.ToString("dddd, dd 'de' MMMM 'de' yyyy", Tema.Br);
            LblSubtitulo.Text = char.ToUpper(hoje[0]) + hoje[1..];

            AdicionarAcao("Sair", (_, _) => Sair(), false);
            // Paciente de última hora: marca agora, já em andamento, e aparece em "Próximo paciente".
            if (Perfis.Pode("Agendamentos"))
                AdicionarAcao("Encaixe agora", (_, _) => { if (FrmAgendamentos.Encaixe(this)) Recarregar(); });
            var chip = Tema.Rotulo($"{usuario?.Nome}\n{usuario?.Perfil}", 9F, cor: Tema.TextoSuave);
            chip.TextAlign = ContentAlignment.MiddleRight;
            chip.Margin = new Padding(0, 4, 14, 0);
            Acoes.Controls.Add(chip);

            // ---------- Indicadores ----------
            var cards = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 104, WrapContents = false, Padding = new Padding(0, 4, 0, 0) };
            var cHoje = Tema.Indicador("▦", "Consultas hoje", Tema.Verde, Tema.VerdeClaro, out valHoje, 205);
            subHoje = SubTexto(cHoje);
            cards.Controls.Add(cHoje);
            cards.Controls.Add(Tema.Indicador("♙", "Pacientes cadastrados", Tema.Azul, Tema.AzulClaro, out valPacientes, 205));
            cards.Controls.Add(Tema.Indicador("✚", "Pacientes em tratamento", Tema.Laranja, Tema.LaranjaClaro, out valTratamentos, 205));
            cards.Controls.Add(Tema.Indicador("◷", "A confirmar (hoje e amanhã)", Tema.Vermelho, Tema.VermelhoClaro, out valConfirmar, 225));
            var cRecebido = Tema.Indicador("$", "Recebido hoje", Tema.Verde, Tema.VerdeClaro, out valRecebido, 225);
            subRecebido = SubTexto(cRecebido);
            cRecebido.Visible = Perfis.Pode("Financeiro");
            cards.Controls.Add(cRecebido);

            // ---------- Agenda do dia (esquerda) ----------
            var corpo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(0, 2, 0, 0) };
            corpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            corpo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320));
            corpo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var cartaoAgenda = Tema.Cartao(new Padding(14, 10, 14, 10));
            cartaoAgenda.Dock = DockStyle.Fill;
            cartaoAgenda.Margin = new Padding(0, 0, 14, 0);
            var topoAgenda = new Panel { Dock = DockStyle.Top, Height = 36 };
            lblAgendaTitulo = Tema.Rotulo("Agenda de hoje", 11.5F, FontStyle.Bold, Tema.VerdeEscuro);
            lblAgendaTitulo.Location = new Point(0, 6);
            var link = new LinkLabel
            {
                Text = "Ver agenda completa  ›",
                AutoSize = true,
                LinkColor = Tema.Verde,
                ActiveLinkColor = Tema.VerdeMedio,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = Tema.Fonte(9F, FontStyle.Bold)
            };
            link.LinkClicked += (_, _) => TrevoNavegacao.Abrir(this, "Agendamentos");
            topoAgenda.Controls.Add(lblAgendaTitulo);
            topoAgenda.Controls.Add(link);
            topoAgenda.Resize += (_, _) => link.Location = new Point(topoAgenda.Width - link.Width - 2, 8);
            var areaGrade = new Panel { Dock = DockStyle.Fill };
            grade = new DataGridView { Dock = DockStyle.Fill };
            Tema.EstilizarGrade(grade);
            grade.CellPainting += (_, e) => Tema.PintarStatus(grade, e, "Status");
            grade.CellDoubleClick += (_, e) =>
            {
                if (e.RowIndex >= 0 && FrmAgendamentos.EditarConsulta(this, Convert.ToInt32(grade.Rows[e.RowIndex].Cells["Id"].Value)))
                    Recarregar();
            };
            areaGrade.Controls.Add(grade);
            cartaoAgenda.Controls.Add(areaGrade);
            cartaoAgenda.Controls.Add(topoAgenda);
            corpo.Controls.Add(cartaoAgenda, 0, 0);

            // ---------- Calendário e próximo paciente (direita) ----------
            // Calendário e próximo paciente com altura fixa; os lembretes ocupam o resto.
            // Em telas baixas (notebook), a coluna rola em vez de espremer os lembretes.
            var direita = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, Margin = Padding.Empty, AutoScroll = true };
            direita.RowStyles.Add(new RowStyle(SizeType.Absolute, 236));
            direita.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
            var linhaLembretes = new RowStyle(SizeType.Absolute, 150);
            direita.RowStyles.Add(linhaLembretes);
            direita.Resize += (_, _) => linhaLembretes.Height = Math.Max(150, direita.ClientSize.Height - 236 - 150);
            // Só rolagem vertical (sem barra horizontal embaixo).
            direita.AutoScroll = false;
            direita.HorizontalScroll.Enabled = false;
            direita.HorizontalScroll.Visible = false;
            direita.HorizontalScroll.Maximum = 0;
            direita.AutoScroll = true;

            var cartaoCal = Tema.Cartao(new Padding(12, 10, 12, 10));
            cartaoCal.Dock = DockStyle.Fill;
            cartaoCal.Margin = new Padding(0, 0, 0, 10);
            var tituloCal = Tema.Rotulo("Calendário", 11.5F, FontStyle.Bold, Tema.VerdeEscuro);
            tituloCal.Dock = DockStyle.Top;
            calendario = new MonthCalendar
            {
                MaxSelectionCount = 1,
                ShowTodayCircle = true,
                TitleBackColor = Tema.Verde,
                TitleForeColor = Color.White,
                TrailingForeColor = Tema.Cinza,
                Location = new Point(12, 40),
                Font = Tema.Fonte(9F)
            };
            calendario.DateSelected += (_, e) => { diaAgenda = e.Start.Date; CarregarAgenda(); };
            calendario.DateChanged += (_, _) => MarcarDiasComConsulta();
            cartaoCal.Controls.Add(calendario);
            cartaoCal.Controls.Add(tituloCal);
            direita.Controls.Add(cartaoCal, 0, 0);

            cartaoProximo = Tema.Cartao(new Padding(16, 12, 16, 12));
            cartaoProximo.Dock = DockStyle.Fill;
            cartaoProximo.Margin = Padding.Empty;
            var tituloProx = Tema.Rotulo("Próximo paciente", 11.5F, FontStyle.Bold, Tema.VerdeEscuro);
            tituloProx.Location = new Point(16, 12);
            lblProxHora = Tema.Rotulo("", 16F, FontStyle.Bold, Tema.Verde);
            lblProxHora.Location = new Point(14, 36);
            lblProxNome = Tema.Rotulo("", 11F, FontStyle.Bold);
            lblProxNome.Location = new Point(16, 64);
            lblProxNome.MaximumSize = new Size(270, 0);
            lblProxProc = Tema.Rotulo("", 9F, cor: Tema.TextoSuave);
            lblProxProc.Location = new Point(16, 86);
            lblProxProc.MaximumSize = new Size(270, 0);
            btnIniciar = Tema.Botao("Iniciar atendimento", true, 180);
            btnIniciar.Location = new Point(16, 106);
            btnIniciar.Click += (_, _) => IniciarAtendimento();
            cartaoProximo.Controls.AddRange(new Control[] { tituloProx, lblProxHora, lblProxNome, lblProxProc, btnIniciar });
            direita.Controls.Add(cartaoProximo, 0, 1);

            // Lembretes discretos no canto: aniversariantes, retornos e estoque baixo.
            var cartaoLembretes = Tema.Cartao(new Padding(16, 12, 16, 12));
            cartaoLembretes.Dock = DockStyle.Fill;
            cartaoLembretes.Margin = new Padding(0, 10, 0, 0);
            painelLembretes = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
            cartaoLembretes.Controls.Add(painelLembretes);
            direita.Controls.Add(cartaoLembretes, 0, 2);
            corpo.Controls.Add(direita, 1, 0);

            Corpo.Controls.Add(corpo);
            Corpo.Controls.Add(cards);
            Corpo.Controls.Add(faixaBackup);
            corpo.BringToFront();

            Load += (_, _) => Recarregar();
            // Ao voltar de outro módulo, atualiza os números.
            VisibleChanged += (_, _) => { if (Visible && IsHandleCreated) Recarregar(); };
        }

        private static Label SubTexto(Panel cartao)
        {
            var sub = new Label
            {
                AutoSize = false,
                Location = new Point(71, 64),
                Size = new Size(cartao.Width - 80, 18),
                Font = Tema.Fonte(7.5F),
                ForeColor = Tema.Verde
            };
            // A legenda sobe e encolhe para caber a linha extra.
            foreach (Control c in cartao.Controls)
                if (c is Label l && l.Top == 48) { l.Top = 44; l.Height = 18; }
            cartao.Height = 94;
            cartao.Controls.Add(sub);
            return sub;
        }

        // ================= Dados =================

        private void Recarregar()
        {
            try
            {
                string hoje = Db.Data(DateTime.Today);
                long consultas = Db.Numero("SELECT COUNT(*) FROM Agendamentos WHERE DataConsulta = $h AND Status NOT IN ('Cancelada');", "$h", hoje);
                long confirmadas = Db.Numero("SELECT COUNT(*) FROM Agendamentos WHERE DataConsulta = $h AND Status = 'Confirmada';", "$h", hoje);
                valHoje.Text = consultas.ToString();
                subHoje.Text = $"{confirmadas} confirmada(s)";
                valPacientes.Text = Db.Numero("SELECT COUNT(*) FROM Pacientes WHERE Ativo = 1;").ToString("N0", Tema.Br);
                valTratamentos.Text = Db.Numero("SELECT COUNT(DISTINCT PacienteId) FROM TratamentoItens WHERE Status = 'Em andamento';").ToString();
                valConfirmar.Text = Db.Numero(@"SELECT COUNT(*) FROM Agendamentos
                    WHERE Status = 'Agendada' AND DataConsulta BETWEEN $h AND $a;",
                    "$h", hoje, "$a", Db.Data(DateTime.Today.AddDays(1))).ToString();

                if (Perfis.Pode("Financeiro"))
                {
                    valRecebido.Text = Tema.Moeda(Db.Valor(@"SELECT COALESCE(SUM(Valor), 0) FROM Lancamentos
                        WHERE Tipo = 'Receita' AND Status = 'Pago' AND DataPagamento = $h;", "$h", hoje));
                    DateTime ini = new(DateTime.Today.Year, DateTime.Today.Month, 1);
                    subRecebido.Text = Tema.Moeda(Db.Valor(@"SELECT COALESCE(SUM(Valor), 0) FROM Lancamentos
                        WHERE Tipo = 'Receita' AND Status = 'Pago' AND DataPagamento BETWEEN $i AND $h;",
                        "$i", Db.Data(ini), "$h", hoje)) + " no mês";
                }

                CarregarAgenda();
                CarregarProximo();
                CarregarLembretes();
                MarcarDiasComConsulta();
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível carregar o dashboard.", ex);
            }
        }

        private void CarregarAgenda()
        {
            lblAgendaTitulo.Text = diaAgenda == DateTime.Today ? "Agenda de hoje" : "Agenda de " + diaAgenda.ToString("dd/MM/yyyy");
            DataTable t = Db.Tabela(@"
                SELECT A.Id, A.Hora, P.NomeCompleto AS Paciente, A.Procedimento,
                       COALESCE(Pr.Nome, A.Profissional) AS Profissional, A.Status
                FROM Agendamentos A
                JOIN Pacientes P ON P.Id = A.PacienteId
                LEFT JOIN Profissionais Pr ON Pr.Id = A.ProfissionalId
                WHERE A.DataConsulta = $d AND A.Status <> 'Cancelada'
                ORDER BY A.Hora;", "$d", Db.Data(diaAgenda));
            grade.DataSource = t;
            Tema.Colunas(grade, ("Hora", "Horário"), ("Paciente", "Paciente"), ("Procedimento", "Procedimento"),
                ("Profissional", "Profissional"), ("Status", "Status"));
            grade.Columns["Hora"]!.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            grade.Columns["Hora"]!.Width = 80;
            grade.ClearSelection();
        }

        private void CarregarProximo()
        {
            DataTable t = Db.Tabela(@"
                SELECT A.Id, A.PacienteId, A.Hora, A.Procedimento, A.Status, P.NomeCompleto,
                       COALESCE(Pr.Nome, A.Profissional) AS Profissional
                FROM Agendamentos A
                JOIN Pacientes P ON P.Id = A.PacienteId
                LEFT JOIN Profissionais Pr ON Pr.Id = A.ProfissionalId
                WHERE A.DataConsulta = $d
                  AND (A.Status = 'Em andamento' OR (A.Status IN ('Agendada', 'Confirmada') AND A.Hora >= $h))
                ORDER BY CASE A.Status WHEN 'Em andamento' THEN 0 ELSE 1 END, A.Hora LIMIT 1;",
                "$d", Db.Data(DateTime.Today), "$h", DateTime.Now.AddMinutes(-30).ToString("HH:mm"));

            if (t.Rows.Count == 0)
            {
                proximoId = proximoPaciente = 0;
                lblProxHora.Text = "—";
                lblProxNome.Text = "Nenhum paciente aguardando";
                lblProxProc.Text = "Não há mais consultas hoje.";
                btnIniciar.Visible = false;
                return;
            }

            DataRow r = t.Rows[0];
            proximoId = Convert.ToInt32(r["Id"]);
            proximoPaciente = Convert.ToInt32(r["PacienteId"]);
            lblProxHora.Text = (string)r["Hora"];
            lblProxNome.Text = (string)r["NomeCompleto"];
            lblProxProc.Text = $"{r["Procedimento"]} · {r["Profissional"]}";
            bool emAndamento = (string)r["Status"] == "Em andamento";
            btnIniciar.Text = emAndamento ? "Abrir prontuário" : "Iniciar atendimento";
            btnIniciar.Visible = true;
            btnIniciar.Top = lblProxProc.Bottom + 8;
        }

        private void MarcarDiasComConsulta()
        {
            DateTime ini = calendario.SelectionStart.AddMonths(-1), fim = calendario.SelectionStart.AddMonths(2);
            calendario.BoldedDates = Db.Tabela(@"SELECT DISTINCT DataConsulta FROM Agendamentos
                WHERE Status <> 'Cancelada' AND DataConsulta BETWEEN $i AND $f;", "$i", Db.Data(ini), "$f", Db.Data(fim))
                .AsEnumerable().Select(r => Tema.DataIso(r[0])).Where(d => d.HasValue).Select(d => d!.Value).ToArray();
        }

        private void IniciarAtendimento()
        {
            if (proximoId == 0) return;
            Db.Executar(@"UPDATE Agendamentos SET Status = 'Em andamento', AtualizadoEm = CURRENT_TIMESTAMP
                          WHERE Id = $id AND Status IN ('Agendada', 'Confirmada');", "$id", proximoId);
            TrevoNavegacao.AbrirProntuario(this, proximoPaciente, "Prontuário");
        }

        // ================= Lembretes (canto inferior direito) =================

        private void CarregarLembretes()
        {
            painelLembretes.SuspendLayout();
            painelLembretes.Controls.Clear();

            var titulo = Tema.Rotulo("Lembretes", 10.5F, FontStyle.Bold, Tema.VerdeEscuro);
            titulo.Margin = new Padding(0, 0, 0, 6);
            painelLembretes.Controls.Add(titulo);
            int quantidade = 0;

            // Aniversariantes de hoje, com atalho para mandar os parabéns pelo WhatsApp.
            var aniversariantes = Db.Tabela(@"SELECT Id, NomeCompleto FROM Pacientes
                WHERE Ativo = 1 AND strftime('%m-%d', DataNascimento) = strftime('%m-%d', 'now', 'localtime')
                ORDER BY NomeCompleto;");
            foreach (DataRow r in aniversariantes.Rows)
            {
                int id = Convert.ToInt32(r["Id"]);
                string nome = (string)r["NomeCompleto"];
                Link($"Aniversário: {nome.Split(' ')[0]} — enviar parabéns", () => Parabens(id));
                quantidade++;
            }

            // Pacientes sem consulta realizada há mais de 6 meses e sem nada agendado.
            long retornos = Db.Numero(@"SELECT COUNT(*) FROM Pacientes P WHERE P.Ativo = 1
                AND EXISTS (SELECT 1 FROM Agendamentos A WHERE A.PacienteId = P.Id AND A.Status = 'Realizada')
                AND NOT EXISTS (SELECT 1 FROM Agendamentos A WHERE A.PacienteId = P.Id AND A.Status = 'Realizada'
                                AND A.DataConsulta >= date('now', 'localtime', '-6 months'))
                AND NOT EXISTS (SELECT 1 FROM Agendamentos A WHERE A.PacienteId = P.Id
                                AND A.DataConsulta >= date('now', 'localtime') AND A.Status IN ('Agendada', 'Confirmada'));");
            if (retornos > 0 && Perfis.Pode("Relatórios"))
            {
                Link($"{retornos} paciente(s) para chamar de retorno", () => TrevoNavegacao.Abrir(this, "Relatórios"));
                quantidade++;
            }

            long estoqueBaixo = Db.Numero("SELECT COUNT(*) FROM Materiais WHERE Ativo = 1 AND Quantidade <= Minimo AND Minimo > 0;");
            if (estoqueBaixo > 0 && Perfis.Pode("Estoque"))
            {
                Link($"{estoqueBaixo} material(is) com estoque baixo", () => TrevoNavegacao.Abrir(this, "Estoque"));
                quantidade++;
            }

            if (quantidade == 0)
                painelLembretes.Controls.Add(Tema.Rotulo("Nenhum lembrete para hoje.", 9F, cor: Tema.TextoSuave));
            painelLembretes.ResumeLayout();
        }

        private void Link(string texto, Action acao)
        {
            var link = new LinkLabel
            {
                Text = "•  " + texto,
                AutoSize = true,
                MaximumSize = new Size(280, 0),
                LinkColor = Tema.Verde,
                ActiveLinkColor = Tema.VerdeMedio,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Font = Tema.Fonte(9F),
                Margin = new Padding(0, 2, 0, 4)
            };
            link.LinkClicked += (_, _) => acao();
            painelLembretes.Controls.Add(link);
        }

        private void Parabens(int pacienteId)
        {
            string modelo = Convert.ToString(Db.Escalar("SELECT Texto FROM ModelosMensagem WHERE Nome = 'Aniversário';"))
                            ?? "Feliz aniversário, {nome}! Toda a equipe da Trevo Odontologia deseja um ano cheio de sorrisos.";
            FrmComunicacao.AbrirWhatsApp(pacienteId, "Aniversário", FrmComunicacao.Preencher(modelo, pacienteId, 0));
        }

        // ================= Backup diário =================

        /// <summary>No primeiro acesso do dia, faz o backup em segundo plano e avisa na faixa.</summary>
        private void BackupDiario()
        {
            if (BackupService.FeitoHoje) return;

            faixaBackup.Mostrar(FaixaAviso.Tipo.Info, "⏳  Fazendo o backup diário dos dados...");
            Task.Run(() => BackupService.Fazer()).ContinueWith(t =>
            {
                if (IsDisposed || !IsHandleCreated) return;
                BeginInvoke(() =>
                {
                    if (t.IsFaulted)
                    {
                        string erro = t.Exception?.GetBaseException().Message ?? "";
                        faixaBackup.Mostrar(FaixaAviso.Tipo.Alerta,
                            "⚠  Não foi possível fazer o backup de hoje: " + erro,
                            ("Tentar de novo", BackupDiario));
                        return;
                    }
                    string arquivo = t.Result;
                    faixaBackup.Mostrar(FaixaAviso.Tipo.Sucesso,
                        $"✔  Backup realizado hoje às {DateTime.Now:HH:mm}. " +
                        "Sugerimos guardar uma cópia na nuvem (Google Drive, OneDrive) ou num pendrive.",
                        ("Abrir pasta", () => MostrarArquivo(arquivo)));
                });
            });
        }

        /// <summary>Abre o Explorer com o arquivo selecionado.</summary>
        public static void MostrarArquivo(string arquivo)
        {
            Externo.MostrarNaPasta(arquivo);
        }

        /// <summary>Chamado pela janela do sistema logo depois que ela aparece.</summary>
        public void AoAbrirSistema()
        {
            // Primeiro uso: pergunta onde guardar os backups (nuvem, se houver).
            if (!EscolhaPastaBackup.JaEscolhida) EscolhaPastaBackup.Perguntar(FindForm()?.TopLevelControl as Form ?? this);
            BackupDiario();
        }

        private void Sair()
        {
            if (!Tema.Confirmar("Deseja sair da sessão e voltar para a tela de login?")) return;
            VoltarParaLogin = true;
            // Fecha a janela do sistema (o Dashboard fica dentro dela).
            (TopLevelControl as Form ?? this).Close();
        }
    }
}
