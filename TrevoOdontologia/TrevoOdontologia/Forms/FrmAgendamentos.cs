using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Forms.Controles;
using TrevoOdontologia.Helpers;
using TrevoOdontologia.Services;

namespace TrevoOdontologia.Forms
{
    public class FrmAgendamentos : TelaTrevo
    {
        public static readonly string[] Status =
            { "Agendada", "Confirmada", "Em andamento", "Realizada", "Faltou", "Cancelada" };

        public static readonly string[] Cadeiras = { "Cadeira 1", "Cadeira 2", "Cadeira 3" };

        private static readonly Color[] Paleta =
        {
            Color.FromArgb(46, 139, 87), Color.FromArgb(52, 110, 200), Color.FromArgb(220, 120, 30),
            Color.FromArgb(150, 80, 190), Color.FromArgb(200, 70, 110), Color.FromArgb(30, 150, 160),
            Color.FromArgb(120, 130, 40)
        };

        private enum Visao { Dia, Semana, Lista }

        private Visao visao = Visao.Semana;
        private DateTime dataBase = DateTime.Today;

        private readonly CheckedListBox lstProfissionais;
        private readonly CheckedListBox lstCadeiras;
        private readonly CheckBox chkCanceladas;
        private readonly TextBox txtPesquisa;
        private readonly Label lblPeriodo;
        private readonly Panel areaCalendario;
        private readonly AgendaCalendario calendario;
        private readonly Panel areaLista;
        private readonly DataGridView grade;
        private readonly Label lblResumo;
        private readonly List<Button> botoesVisao = new();

        private DataTable profissionais = new();
        private bool carregando = true;

        public FrmAgendamentos() : base("Agenda", "Consultas por dia, semana ou em lista.")
        {
            AdicionarAcao("+  Nova consulta", (_, _) => NovaConsulta(null));
            // Paciente de última hora: consulta agora, já em andamento.
            AdicionarAcao("Encaixe agora", (_, _) => { if (Encaixe(this)) Recarregar(); }, false);
            // Recurso opcional, ligado em Configurações > Clínica.
            AdicionarAcao("Bloquear horário", (_, _) => NovoBloqueio(), false).Visible = Clinica.UsarBloqueios;

            // ---------- Filtros à esquerda ----------
            var lateral = Tema.Cartao(new Padding(14, 12, 14, 12));
            lateral.Dock = DockStyle.Left;
            lateral.Width = 220;
            lateral.Margin = Padding.Empty;

            var fluxo = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            lateral.Controls.Add(fluxo);

            // Pesquisa no topo do painel: cabe em qualquer tamanho de tela.
            txtPesquisa = CriarPesquisa(fluxo, "Paciente, procedimento...", Recarregar, 190);
            txtPesquisa.Margin = new Padding(0, 0, 0, 12);
            fluxo.Controls.Add(Tema.Rotulo("Profissionais", 9.5F, FontStyle.Bold));
            lstProfissionais = NovaLista(fluxo, 190);
            fluxo.Controls.Add(Espaco());
            fluxo.Controls.Add(Tema.Rotulo("Cadeiras", 9.5F, FontStyle.Bold));
            lstCadeiras = NovaLista(fluxo, 80);
            foreach (string c in Cadeiras) lstCadeiras.Items.Add(c, true);
            fluxo.Controls.Add(Espaco());
            chkCanceladas = new CheckBox { Text = "Mostrar canceladas e faltas", AutoSize = true, Font = Tema.Fonte(8.5F), ForeColor = Tema.TextoSuave };
            chkCanceladas.CheckedChanged += (_, _) => Recarregar();
            fluxo.Controls.Add(chkCanceladas);

            // ---------- Barra de navegação ----------
            var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, WrapContents = false, Padding = new Padding(14, 4, 0, 6), BackColor = Tema.Fundo };
            BotaoBarra(barra, "Hoje", () => { dataBase = DateTime.Today; Recarregar(); }, 70);
            BotaoBarra(barra, "‹", () => Avancar(-1), 36);
            BotaoBarra(barra, "›", () => Avancar(1), 36);
            lblPeriodo = Tema.Rotulo("", 11F, FontStyle.Bold, Tema.VerdeEscuro);
            lblPeriodo.Margin = new Padding(10, 8, 16, 0);
            lblPeriodo.MinimumSize = new Size(290, 0);
            barra.Controls.Add(lblPeriodo);
            foreach (Visao v in Enum.GetValues<Visao>())
            {
                var b = BotaoBarra(barra, v.ToString(), () => TrocarVisao(v), 92);
                b.Tag = v;
                botoesVisao.Add(b);
            }

            // ---------- Calendário ----------
            areaCalendario = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
            areaCalendario.MouseWheel += (_, _) => calendario?.Invalidate();
            areaCalendario.Scroll += (_, _) => calendario?.Invalidate();
            calendario = new AgendaCalendario { Dock = DockStyle.Top };
            calendario.ItemClicado += id => { if (EditarConsulta(this, id)) Recarregar(); };
            calendario.HorarioClicado += quando => NovaConsulta(quando);
            calendario.ItemMovido += MoverConsulta;
            calendario.BloqueioClicado += ClicouBloqueio;
            areaCalendario.Controls.Add(calendario);

            // ---------- Lista ----------
            areaLista = new Panel { Dock = DockStyle.Fill, Visible = false, BackColor = Tema.Fundo };
            grade = CriarGrade(areaLista);
            grade.CellPainting += (_, e) => Tema.PintarStatus(grade, e, "Status");
            grade.CellDoubleClick += (_, e) =>
            {
                if (e.RowIndex >= 0 && EditarConsulta(this, Convert.ToInt32(grade.Rows[e.RowIndex].Cells["Id"].Value)))
                    Recarregar();
            };

            lblResumo = Tema.Rotulo("", 9F, cor: Tema.TextoSuave);
            lblResumo.Dock = DockStyle.Bottom;
            lblResumo.Padding = new Padding(14, 8, 0, 0);

            var moldura = Tema.Cartao(new Padding(1));
            moldura.Dock = DockStyle.Fill;
            moldura.Controls.Add(areaCalendario);
            moldura.Controls.Add(areaLista);
            var margem = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14, 0, 0, 0) };
            margem.Controls.Add(moldura);

            var direita = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Fundo };
            direita.Controls.Add(margem);
            direita.Controls.Add(barra);
            direita.Controls.Add(lblResumo);
            margem.BringToFront();

            Corpo.Controls.Add(direita);
            Corpo.Controls.Add(lateral);
            direita.BringToFront();

            Load += (_, _) =>
            {
                CarregarProfissionais();
                carregando = false;
                TrocarVisao(Visao.Semana);
                RolarParaAgora();
            };
        }

        // ================= Layout =================

        private CheckedListBox NovaLista(Control destino, int altura)
        {
            var lista = new CheckedListBox
            {
                Width = 188,
                Height = altura,
                CheckOnClick = true,
                BorderStyle = BorderStyle.None,
                Font = Tema.Fonte(9F),
                IntegralHeight = false
            };
            // ItemCheck dispara antes de mudar a marcação: recarrega logo depois.
            lista.ItemCheck += (_, _) => { if (IsHandleCreated) BeginInvoke(new Action(Recarregar)); };
            destino.Controls.Add(lista);
            return lista;
        }

        private static Control Espaco() => new Panel { Height = 12, Width = 10 };

        private static Button BotaoBarra(Control destino, string texto, Action clique, int largura)
        {
            var b = Tema.Botao(texto, false, largura);
            b.Height = 32;
            b.Margin = new Padding(0, 4, 6, 0);
            b.Click += (_, _) => clique();
            destino.Controls.Add(b);
            return b;
        }

        private void TrocarVisao(Visao nova)
        {
            visao = nova;
            foreach (var b in botoesVisao)
            {
                bool ativo = (Visao)b.Tag! == nova;
                b.BackColor = ativo ? Tema.Verde : Color.White;
                b.ForeColor = ativo ? Color.White : Tema.Verde;
            }
            areaCalendario.Visible = nova != Visao.Lista;
            areaLista.Visible = nova == Visao.Lista;
            Recarregar();
        }

        private void Avancar(int sentido)
        {
            dataBase = dataBase.AddDays(sentido * (visao == Visao.Dia ? 1 : 7));
            Recarregar();
        }

        private void RolarParaAgora()
        {
            int hora = Math.Clamp(DateTime.Now.Hour - 1, calendario.HoraInicial, calendario.HoraFinal);
            areaCalendario.AutoScrollPosition = new Point(0, (hora - calendario.HoraInicial) * calendario.AlturaHora);
        }

        private (DateTime inicio, int dias) Periodo()
        {
            if (visao == Visao.Dia) return (dataBase.Date, 1);
            int desdeSegunda = ((int)dataBase.DayOfWeek + 6) % 7;
            return (dataBase.Date.AddDays(-desdeSegunda), 6); // segunda a sábado
        }

        // ================= Dados =================

        private void CarregarProfissionais()
        {
            profissionais = Db.Tabela("SELECT Id, Nome FROM Profissionais WHERE Ativo = 1 AND Funcao = 'Dentista' ORDER BY Nome;");
            lstProfissionais.Items.Clear();
            foreach (DataRow r in profissionais.Rows)
                lstProfissionais.Items.Add(r["Nome"], true);
            lstProfissionais.Items.Add("Sem profissional definido", true);
        }

        private Color CorDoProfissional(object? id)
        {
            if (id == null || id == DBNull.Value) return Tema.Cinza;
            int idProf = Convert.ToInt32(id);
            for (int i = 0; i < profissionais.Rows.Count; i++)
                if (Convert.ToInt32(profissionais.Rows[i]["Id"]) == idProf)
                    return Paleta[i % Paleta.Length];
            return Paleta[idProf % Paleta.Length];
        }

        private bool ProfissionalMarcado(object? id)
        {
            if (id == null || id == DBNull.Value)
                return lstProfissionais.GetItemChecked(lstProfissionais.Items.Count - 1);
            int idProf = Convert.ToInt32(id);
            for (int i = 0; i < profissionais.Rows.Count; i++)
                if (Convert.ToInt32(profissionais.Rows[i]["Id"]) == idProf)
                    return lstProfissionais.GetItemChecked(i);
            return true; // profissional inativo: a consulta continua aparecendo
        }

        private void Recarregar()
        {
            if (carregando || IsDisposed) return;

            var (inicio, dias) = Periodo();
            DateTime fim = inicio.AddDays(dias - 1);
            lblPeriodo.Text = dias == 1
                ? inicio.ToString("dddd, dd 'de' MMMM 'de' yyyy", Tema.Br)
                : $"{inicio:dd/MM} a {fim.ToString("dd 'de' MMMM 'de' yyyy", Tema.Br)}";

            DataTable tabela;
            try
            {
                tabela = Db.Tabela(@"
                    SELECT A.Id, A.DataConsulta, A.Hora, A.DuracaoMinutos, A.Procedimento, A.Status,
                           COALESCE(A.Cadeira, '') AS Cadeira, A.ProfissionalId,
                           COALESCE(Pr.Nome, A.Profissional) AS Profissional,
                           P.NomeCompleto AS Paciente, COALESCE(P.Telefone, '') AS Telefone
                    FROM Agendamentos A
                    INNER JOIN Pacientes P ON P.Id = A.PacienteId
                    LEFT JOIN Profissionais Pr ON Pr.Id = A.ProfissionalId
                    WHERE A.DataConsulta BETWEEN $ini AND $fim
                    ORDER BY A.DataConsulta, A.Hora;",
                    "$ini", Db.Data(inicio), "$fim", Db.Data(fim));
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível carregar a agenda.", ex);
                return;
            }

            string termo = txtPesquisa.Text.Trim();
            var cadeirasMarcadas = lstCadeiras.CheckedItems.Cast<string>().ToHashSet();

            var visiveis = tabela.AsEnumerable().Where(r =>
            {
                string status = r.Field<string>("Status") ?? "";
                if (!chkCanceladas.Checked && status is "Cancelada" or "Faltou") return false;
                if (!ProfissionalMarcado(r["ProfissionalId"])) return false;
                string cadeira = r.Field<string>("Cadeira") ?? "";
                if (cadeira != "" && !cadeirasMarcadas.Contains(cadeira)) return false;
                if (termo != "" &&
                    !(r.Field<string>("Paciente") ?? "").Contains(termo, StringComparison.OrdinalIgnoreCase) &&
                    !(r.Field<string>("Procedimento") ?? "").Contains(termo, StringComparison.OrdinalIgnoreCase) &&
                    !(r.Field<string>("Profissional") ?? "").Contains(termo, StringComparison.OrdinalIgnoreCase))
                    return false;
                return true;
            }).ToList();

            if (visao == Visao.Lista)
            {
                var lista = tabela.Clone();
                foreach (var r in visiveis) lista.ImportRow(r);
                lista.Columns.Add("Data", typeof(string));
                foreach (DataRow r in lista.Rows) r["Data"] = Tema.DataBr(r["DataConsulta"]);
                grade.DataSource = lista;
                Tema.Colunas(grade, ("Data", "Data"), ("Hora", "Horário"), ("Paciente", "Paciente"),
                    ("Procedimento", "Procedimento"), ("Profissional", "Profissional"),
                    ("Cadeira", "Cadeira"), ("Telefone", "Telefone"), ("Status", "Status"));
                grade.ClearSelection();
            }
            else
            {
                calendario.Exibir(inicio, dias, visiveis.Select(r => new ItemAgenda
                {
                    Id = Convert.ToInt32(r["Id"]),
                    Data = Tema.DataIso(r["DataConsulta"]) ?? inicio,
                    InicioMinutos = Minutos(r.Field<string>("Hora")),
                    Duracao = Convert.ToInt32(r["DuracaoMinutos"]),
                    Titulo = r.Field<string>("Hora") + "  " + r.Field<string>("Paciente"),
                    Detalhe = r.Field<string>("Procedimento") + " · " + r.Field<string>("Profissional") +
                              (string.IsNullOrEmpty(r.Field<string>("Cadeira")) ? "" : " · " + r.Field<string>("Cadeira")),
                    Cor = CorDoProfissional(r["ProfissionalId"]),
                    Status = r.Field<string>("Status") ?? ""
                }), BloqueiosDoPeriodo(inicio, fim));
            }

            int confirmadas = visiveis.Count(r => r.Field<string>("Status") == "Confirmada");
            lblResumo.Text = $"{visiveis.Count} consulta(s) no período  ·  {confirmadas} confirmada(s)" +
                             (visao == Visao.Lista ? "" : "  ·  Clique num horário vazio para agendar ou arraste uma consulta para remarcar.");
        }

        private static int Minutos(string? hora)
            => TimeSpan.TryParse(hora, out TimeSpan t) ? (int)t.TotalMinutes : 8 * 60;

        private void NovaConsulta(DateTime? quando)
        {
            if (EditarConsulta(this, 0, quando)) Recarregar();
        }

        /// <summary>
        /// Conflitos e bloqueios impedem o horário; fora do expediente do
        /// profissional só pede confirmação. Devolve a mensagem de erro ou null.
        /// </summary>
        private static string? VerificarHorario(int id, DateTime data, int inicio, int duracao, int prof, string? cadeira, int pac,
            bool encaixe = false)
        {
            var (conflito, encaixavel) = AgendaRegras.ConflitoDetalhado(id, data, inicio, duracao, prof, cadeira, pac);
            if (conflito != null)
            {
                // No encaixe, dentista ou cadeira ocupados não impedem: a recepção decide.
                if (!encaixe || !encaixavel) return conflito;
                if (!Tema.Confirmar(conflito + "\n\nEncaixar mesmo assim?")) return "Escolha outro horário.";
            }
            string? erro = AgendaRegras.Bloqueado(data, inicio, inicio + duracao, prof);
            if (erro != null) return erro;

            string? fora = AgendaRegras.ForaDoHorario(prof, data, inicio, inicio + duracao);
            if (fora != null && !Tema.Confirmar(fora + "\n\nAgendar mesmo assim?"))
                return "Escolha outro horário.";
            return null;
        }

        /// <summary>Consulta arrastada no calendário: confere o novo horário e remarca.</summary>
        private void MoverConsulta(int id, DateTime novoInicio)
        {
            var t = Db.Tabela(@"SELECT A.*, P.NomeCompleto FROM Agendamentos A JOIN Pacientes P ON P.Id = A.PacienteId
                                WHERE A.Id = $id;", "$id", id);
            if (t.Rows.Count == 0) return;
            DataRow c = t.Rows[0];
            int prof = c["ProfissionalId"] == DBNull.Value ? 0 : Convert.ToInt32(c["ProfissionalId"]);
            int inicio = (int)novoInicio.TimeOfDay.TotalMinutes;
            int duracao = Convert.ToInt32(c["DuracaoMinutos"]);

            string? erro = VerificarHorario(id, novoInicio.Date, inicio, duracao, prof, c["Cadeira"] as string,
                Convert.ToInt32(c["PacienteId"]));
            if (erro != null)
            {
                if (erro != "Escolha outro horário.") Tema.Aviso("Não foi possível remarcar: " + erro);
                Recarregar();
                return;
            }

            string de = $"{Tema.DataBr(c["DataConsulta"])} às {c["Hora"]}";
            string para = $"{novoInicio:dd/MM/yyyy} às {novoInicio:HH:mm}";
            if (!Tema.Confirmar($"Remarcar a consulta de {c["NomeCompleto"]}?\n\nDe: {de}\nPara: {para}"))
            {
                Recarregar();
                return;
            }

            Db.Executar(@"UPDATE Agendamentos SET DataConsulta = $d, Hora = $h, AtualizadoEm = CURRENT_TIMESTAMP
                          WHERE Id = $id;", "$d", Db.Data(novoInicio), "$h", novoInicio.ToString("HH:mm"), "$id", id);
            Recarregar();
        }

        // ================= Bloqueios (opcional) =================

        private void NovoBloqueio()
        {
            var profs = Db.Tabela("SELECT Id, Nome FROM Profissionais WHERE Ativo = 1 AND Funcao = 'Dentista' ORDER BY Nome;");
            var horas = AgendaRegras.HorariosDoDia();

            using var d = new DialogoCadastro("Bloquear horário");
            var prof = d.ListaTabela("Profissional", profs, "Nome", "Id", null, permitirVazio: true);
            var motivo = d.Lista("Motivo *", new[] { "Almoço", "Folga", "Férias", "Reunião", "Manutenção", "Feriado" }, "Almoço", editavel: true);
            var de = d.Data("De *", dataBase);
            var ate = d.Data("Até *", dataBase);
            var ini = d.Lista("Das *", horas, "12:00");
            var fim = d.Lista("Às *", horas, "13:00");
            d.TextoBotaoSalvar = "Bloquear";
            d.Validar = () =>
            {
                if (motivo.Text.Trim() == "") return "Informe o motivo.";
                if (ate.Value.Date < de.Value.Date) return "A data final é anterior à inicial.";
                if (AgendaRegras.Minutos(fim.Text) <= AgendaRegras.Minutos(ini.Text)) return "O horário final precisa ser depois do inicial.";
                return null;
            };
            if (d.ShowDialog(this) != DialogResult.OK) return;

            Db.Executar(@"INSERT INTO Bloqueios (ProfissionalId, DataInicio, DataFim, HoraInicio, HoraFim, Motivo)
                          VALUES ($p, $de, $ate, $i, $f, $m);",
                "$p", Db.Nulo(DialogoCadastro.IdSelecionado(prof)), "$de", Db.Data(de.Value), "$ate", Db.Data(ate.Value),
                "$i", ini.Text, "$f", fim.Text, "$m", motivo.Text.Trim());
            Recarregar();
        }

        private void ClicouBloqueio(int id)
        {
            var t = Db.Tabela(@"SELECT B.*, COALESCE(P.Nome, 'toda a clínica') AS Quem FROM Bloqueios B
                                LEFT JOIN Profissionais P ON P.Id = B.ProfissionalId WHERE B.Id = $id;", "$id", id);
            if (t.Rows.Count == 0) return;
            DataRow b = t.Rows[0];
            if (!Tema.Confirmar($"Bloqueio: {b["Motivo"]} ({b["Quem"]})\n" +
                                $"{Tema.DataBr(b["DataInicio"])} a {Tema.DataBr(b["DataFim"])}, das {b["HoraInicio"]} às {b["HoraFim"]}.\n\n" +
                                "Deseja remover este bloqueio?"))
                return;
            Db.Executar("DELETE FROM Bloqueios WHERE Id = $id;", "$id", id);
            Recarregar();
        }

        /// <summary>Bloqueios do período, um por dia, respeitando o filtro de profissionais.</summary>
        private List<BloqueioAgenda> BloqueiosDoPeriodo(DateTime inicio, DateTime fim)
        {
            var lista = new List<BloqueioAgenda>();
            if (!Clinica.UsarBloqueios) return lista;

            var t = Db.Tabela(@"SELECT B.*, COALESCE(P.Nome, '') AS Quem FROM Bloqueios B
                                LEFT JOIN Profissionais P ON P.Id = B.ProfissionalId
                                WHERE B.DataInicio <= $f AND B.DataFim >= $i;", "$i", Db.Data(inicio), "$f", Db.Data(fim));
            foreach (DataRow b in t.Rows)
            {
                if (b["ProfissionalId"] != DBNull.Value && !ProfissionalMarcado(b["ProfissionalId"])) continue;
                DateTime de = Tema.DataIso(b["DataInicio"]) ?? inicio, ate = Tema.DataIso(b["DataFim"]) ?? fim;
                for (DateTime dia = de < inicio ? inicio : de; dia <= ate && dia <= fim; dia = dia.AddDays(1))
                {
                    lista.Add(new BloqueioAgenda
                    {
                        Id = Convert.ToInt32(b["Id"]),
                        Data = dia,
                        Inicio = AgendaRegras.Minutos(b["HoraInicio"] as string),
                        Fim = AgendaRegras.Minutos(b["HoraFim"] as string),
                        Texto = b["Motivo"] + (b["Quem"] is string q && q != "" ? " · " + q : "")
                    });
                }
            }
            return lista;
        }

        // ================= Janela de consulta (usada também por outras telas) =================

        /// <summary>
        /// Abre a janela de consulta. Com <paramref name="id"/> = 0 cria uma nova.
        /// Devolve true quando algo foi salvo.
        /// </summary>
        /// <summary>
        /// Encaixe: paciente de última hora. Abre uma consulta para agora (horário exato),
        /// já "Em andamento"; se a dentista estiver ocupada, pergunta em vez de bloquear.
        /// </summary>
        public static bool Encaixe(IWin32Window dono, int pacienteId = 0)
        {
            DateTime agora = DateTime.Now;
            agora = agora.Date.AddMinutes((int)agora.TimeOfDay.TotalMinutes / 5 * 5);
            if (agora.Hour < AgendaRegras.PrimeiraHora)
                agora = agora.Date.AddHours(AgendaRegras.PrimeiraHora);
            return EditarConsulta(dono, 0, agora, pacienteId, encaixe: true);
        }

        public static bool EditarConsulta(IWin32Window dono, int id, DateTime? sugestao = null, int pacienteId = 0, bool encaixe = false)
        {
            DataRow? atual = null;
            if (id > 0)
            {
                var t = Db.Tabela("SELECT * FROM Agendamentos WHERE Id = $id;", "$id", id);
                if (t.Rows.Count == 0) return false;
                atual = t.Rows[0];
            }

            object pacienteAtual = atual?["PacienteId"] ?? (pacienteId > 0 ? pacienteId : DBNull.Value);
            object profAtual = atual?["ProfissionalId"] ?? DBNull.Value;

            var pacientes = Db.Tabela(@"SELECT Id, NomeCompleto FROM Pacientes
                                        WHERE Ativo = 1 OR Id = $p ORDER BY NomeCompleto;", "$p", pacienteAtual);
            var dentistas = Db.Tabela(@"SELECT Id, Nome FROM Profissionais
                                        WHERE (Ativo = 1 AND Funcao = 'Dentista') OR Id = $p ORDER BY Nome;", "$p", profAtual);
            var procedimentos = Db.Tabela("SELECT Nome FROM Procedimentos WHERE Ativo = 1 ORDER BY Nome;")
                .AsEnumerable().Select(r => r.Field<string>("Nome")!);

            if (pacientes.Rows.Count == 0)
            {
                Tema.Aviso("Cadastre um paciente antes de agendar uma consulta.");
                return false;
            }
            if (dentistas.Rows.Count == 0)
            {
                Tema.Aviso("Cadastre ao menos um dentista em Profissionais antes de agendar.");
                return false;
            }

            var horarios = AgendaRegras.HorariosDoDia().ToList();
            string horaAtual = atual?["Hora"] as string ?? (sugestao.HasValue && sugestao.Value.TimeOfDay.TotalMinutes > 0
                ? sugestao.Value.ToString("HH:mm") : "08:00");
            // Horário fora da grade de 15 em 15 (ex.: encaixe às 14:05) entra na lista, na ordem certa.
            if (!horarios.Contains(horaAtual))
            {
                int pos = horarios.FindIndex(h => string.CompareOrdinal(h, horaAtual) > 0);
                horarios.Insert(pos < 0 ? horarios.Count : pos, horaAtual);
            }

            var duracoes = new[] { "15 minutos", "30 minutos", "45 minutos", "60 minutos", "90 minutos", "120 minutos" };
            string duracaoAtual = (atual == null ? (encaixe ? 30 : 60) : Convert.ToInt32(atual["DuracaoMinutos"])) + " minutos";

            using var d = new DialogoCadastro(encaixe ? "Encaixe — atender agora" : id == 0 ? "Nova consulta" : $"Consulta #{id}", 560);
            var cboPaciente = d.ListaTabela("Paciente *", pacientes, "NomeCompleto", "Id", pacienteAtual);
            var cboProf = d.ListaTabela("Profissional *", dentistas, "Nome", "Id", profAtual);
            var dtp = d.Data("Data *", Tema.DataIso(atual?["DataConsulta"]) ?? sugestao?.Date ?? DateTime.Today);
            var cboHora = d.Lista("Horário *", horarios, horaAtual);
            var cboDuracao = d.Lista("Duração *", duracoes, duracoes.Contains(duracaoAtual) ? duracaoAtual : "60 minutos");
            var cboProc = d.Lista("Procedimento *", procedimentos, atual?["Procedimento"] as string, editavel: true);
            var cboCadeira = d.Lista("Cadeira", new[] { "" }.Concat(Cadeiras), atual?["Cadeira"] as string ?? "");
            var cboStatus = d.Lista("Status *", Status, atual?["Status"] as string ?? (encaixe ? "Em andamento" : "Agendada"));
            var txtObs = d.TextoLongo("Observações", atual?["Observacoes"] as string, 60);

            d.Validar = () =>
            {
                int pac = DialogoCadastro.IdSelecionado(cboPaciente);
                int prof = DialogoCadastro.IdSelecionado(cboProf);
                if (pac == 0) return "Selecione o paciente.";
                if (prof == 0) return "Selecione o profissional.";
                if (cboProc.Text.Trim() == "") return "Informe o procedimento.";
                if (cboStatus.Text is "Cancelada" or "Faltou") return null;

                int inicio = Minutos(cboHora.Text);
                int duracao = int.Parse(cboDuracao.Text.Split(' ')[0]);
                return VerificarHorario(id, dtp.Value, inicio, duracao, prof, cboCadeira.Text, pac, encaixe);
            };

            if (d.ShowDialog(dono) != DialogResult.OK) return false;

            int profId = DialogoCadastro.IdSelecionado(cboProf);
            string profNome = Convert.ToString(((DataRowView)cboProf.SelectedItem!)["Nome"]) ?? "";
            object[] parametros =
            {
                "$pac", DialogoCadastro.IdSelecionado(cboPaciente), "$data", Db.Data(dtp.Value), "$hora", cboHora.Text,
                "$dur", int.Parse(cboDuracao.Text.Split(' ')[0]), "$proc", cboProc.Text.Trim(),
                "$profId", profId, "$prof", profNome, "$cad", Db.Nulo(cboCadeira.Text),
                "$status", cboStatus.Text, "$obs", Db.Nulo(txtObs.Text), "$id", id
            };

            try
            {
                if (id == 0)
                    Db.Executar(@"INSERT INTO Agendamentos
                        (PacienteId, DataConsulta, Hora, DuracaoMinutos, Procedimento, ProfissionalId, Profissional, Cadeira, Status, Observacoes)
                        VALUES ($pac, $data, $hora, $dur, $proc, $profId, $prof, $cad, $status, $obs);", parametros);
                else
                    Db.Executar(@"UPDATE Agendamentos SET PacienteId = $pac, DataConsulta = $data, Hora = $hora,
                        DuracaoMinutos = $dur, Procedimento = $proc, ProfissionalId = $profId, Profissional = $prof,
                        Cadeira = $cad, Status = $status, Observacoes = $obs, AtualizadoEm = CURRENT_TIMESTAMP
                        WHERE Id = $id;", parametros);
                return true;
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível salvar a consulta.", ex);
                return false;
            }
        }
    }
}
