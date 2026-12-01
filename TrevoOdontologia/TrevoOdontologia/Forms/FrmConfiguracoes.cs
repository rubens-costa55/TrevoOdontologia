using System;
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
    /// <summary>Usuários, perfis de acesso e catálogo de procedimentos.</summary>
    public class FrmConfiguracoes : TelaTrevo
    {
        private readonly DataGridView gradeUsuarios;
        private readonly DataGridView gradeProcedimentos;
        private readonly ComboBox cboPerfil;
        private readonly Label lblBackupPasta, lblBackupUltimo;
        private readonly DataGridView gradeBackups;
        private readonly CheckedListBox lstModulos;

        public FrmConfiguracoes() : base("Configurações", "Usuários, permissões de acesso e tabela de procedimentos.")
        {
            AdicionarAcao("Alterar minha senha", (_, _) => AlterarMinhaSenha(), false);
            AdicionarAcao("Carregar dados de exemplo", (_, _) => CarregarExemplos(), false);

            var abas = new TabControl { Dock = DockStyle.Fill, Font = Tema.Fonte(9.5F), Padding = new Point(16, 6) };
            Corpo.Controls.Add(abas);

            // ---------- Usuários ----------
            var abaUsuarios = NovaAba(abas, "Usuários");
            var barraU = BarraBotoes(abaUsuarios);
            Botao(barraU, "+  Novo usuário", true, (_, _) => EditarUsuario(0));
            Botao(barraU, "Editar", false, (_, _) => ComUsuario(EditarUsuario));
            Botao(barraU, "Redefinir senha", false, (_, _) => ComUsuario(RedefinirSenha));
            Botao(barraU, "Ativar / Inativar", false, (_, _) => ComUsuario(AlternarUsuario));
            gradeUsuarios = CriarGrade(abaUsuarios);
            gradeUsuarios.CellPainting += (_, e) => Tema.PintarStatus(gradeUsuarios, e, "Status");
            gradeUsuarios.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) ComUsuario(EditarUsuario); };

            // ---------- Perfis de acesso ----------
            var abaPerfis = NovaAba(abas, "Perfis de acesso");
            var painelPerfis = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Tema.Fundo };
            painelPerfis.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));
            painelPerfis.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            abaPerfis.Controls.Add(painelPerfis);

            var esquerda = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(4, 8, 8, 0) };
            esquerda.Controls.Add(Tema.Rotulo("Perfil", 9.5F, FontStyle.Bold));
            cboPerfil = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230, Font = Tema.Fonte(10F) };
            cboPerfil.Items.AddRange(Perfis.Todos);
            cboPerfil.SelectedIndexChanged += (_, _) => CarregarPermissoes();
            esquerda.Controls.Add(cboPerfil);
            var dica = Tema.Rotulo("Marque os módulos que este perfil pode abrir. O Administrador sempre tem acesso a tudo.", 8.5F, cor: Tema.TextoSuave);
            dica.MaximumSize = new Size(230, 0);
            dica.Margin = new Padding(3, 10, 3, 10);
            esquerda.Controls.Add(dica);
            var btnSalvarPerfil = Tema.Botao("Salvar permissões", true, 230);
            btnSalvarPerfil.Margin = new Padding(3, 4, 3, 3);
            btnSalvarPerfil.Click += (_, _) => SalvarPermissoes();
            esquerda.Controls.Add(btnSalvarPerfil);
            painelPerfis.Controls.Add(esquerda, 0, 0);

            lstModulos = new CheckedListBox
            {
                Dock = DockStyle.Fill,
                CheckOnClick = true,
                Font = Tema.Fonte(10.5F),
                BorderStyle = BorderStyle.None,
                MultiColumn = true,
                ColumnWidth = 220,
                Margin = new Padding(8)
            };
            lstModulos.Items.AddRange(Perfis.Modulos.Where(m => m != "Dashboard").ToArray<object>());
            var cartaoModulos = Tema.Cartao();
            cartaoModulos.Dock = DockStyle.Fill;
            cartaoModulos.Controls.Add(lstModulos);
            painelPerfis.Controls.Add(cartaoModulos, 1, 0);

            // ---------- Procedimentos ----------
            var abaProc = NovaAba(abas, "Procedimentos e valores");
            var barraP = BarraBotoes(abaProc);
            Botao(barraP, "+  Novo procedimento", true, (_, _) => EditarProcedimento(0));
            Botao(barraP, "Editar", false, (_, _) => ComProcedimento(EditarProcedimento));
            Botao(barraP, "Ativar / Inativar", false, (_, _) => ComProcedimento(AlternarProcedimento));
            gradeProcedimentos = CriarGrade(abaProc);
            gradeProcedimentos.CellPainting += (_, e) => Tema.PintarStatus(gradeProcedimentos, e, "Status");
            gradeProcedimentos.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) ComProcedimento(EditarProcedimento); };

            // ---------- Clínica ----------
            var abaClinica = NovaAba(abas, "Clínica");
            var cartaoClinica = Tema.Cartao(new Padding(20, 14, 20, 14));
            cartaoClinica.Dock = DockStyle.Fill;
            cartaoClinica.AutoScroll = true;
            var formClinica = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
            formClinica.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200));
            formClinica.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 520));
            var tituloClinica = Tema.Rotulo("Dados que aparecem no cabeçalho dos documentos impressos", 11F, FontStyle.Bold, Tema.VerdeEscuro);
            tituloClinica.Margin = new Padding(0, 0, 0, 12);
            formClinica.Controls.Add(tituloClinica, 0, 0);
            formClinica.SetColumnSpan(tituloClinica, 2);
            formClinica.RowCount = 1;
            TextBox CampoClinica(string rotulo, string valor)
            {
                int linha = formClinica.RowCount++;
                formClinica.Controls.Add(new Label { Text = rotulo, AutoSize = true, ForeColor = Tema.TextoSuave, Margin = new Padding(0, 9, 8, 0) }, 0, linha);
                var caixa = new TextBox { Text = valor, Dock = DockStyle.Fill, Margin = new Padding(3, 5, 3, 5) };
                formClinica.Controls.Add(caixa, 1, linha);
                return caixa;
            }
            var txtClinicaNome = CampoClinica("Nome da clínica", Clinica.Nome);
            var txtClinicaCnpj = CampoClinica("CNPJ", Clinica.Cnpj);
            var txtClinicaEndereco = CampoClinica("Endereço", Clinica.Endereco);
            var txtClinicaCidade = CampoClinica("Cidade (para a data)", Clinica.Cidade);
            var txtClinicaTelefone = CampoClinica("Telefone", Clinica.Telefone);
            var txtClinicaEmail = CampoClinica("E-mail", Clinica.Email);
            txtClinicaEndereco.PlaceholderText = "Rua, número - bairro";
            txtClinicaCidade.PlaceholderText = "Ex.: São Paulo";

            var tituloAgenda = Tema.Rotulo("Agenda", 11F, FontStyle.Bold, Tema.VerdeEscuro);
            tituloAgenda.Margin = new Padding(0, 18, 0, 6);
            formClinica.Controls.Add(tituloAgenda, 0, formClinica.RowCount++);
            formClinica.SetColumnSpan(tituloAgenda, 2);
            var chkBloqueios = new CheckBox
            {
                Text = "Usar bloqueio de horários (almoço, folgas, férias) — opcional",
                AutoSize = true,
                Checked = Clinica.UsarBloqueios,
                Margin = new Padding(0, 4, 0, 4)
            };
            formClinica.Controls.Add(chkBloqueios, 0, formClinica.RowCount++);
            formClinica.SetColumnSpan(chkBloqueios, 2);

            var btnSalvarClinica = Tema.Botao("Salvar dados da clínica", true, 200);
            btnSalvarClinica.Margin = new Padding(0, 16, 0, 0);
            btnSalvarClinica.Click += (_, _) =>
            {
                if (txtClinicaNome.Text.Trim() == "") { Tema.Aviso("Informe o nome da clínica."); return; }
                Clinica.Nome = txtClinicaNome.Text.Trim();
                Clinica.Cnpj = txtClinicaCnpj.Text.Trim();
                Clinica.Endereco = txtClinicaEndereco.Text.Trim();
                Clinica.Cidade = txtClinicaCidade.Text.Trim();
                Clinica.Telefone = txtClinicaTelefone.Text.Trim();
                Clinica.Email = txtClinicaEmail.Text.Trim();
                Clinica.UsarBloqueios = chkBloqueios.Checked;
                Tema.Info("Dados da clínica salvos.");
            };
            formClinica.Controls.Add(btnSalvarClinica, 1, formClinica.RowCount++);
            cartaoClinica.Controls.Add(formClinica);
            abaClinica.Controls.Add(cartaoClinica);

            // ---------- Backup ----------
            var abaBackup = NovaAba(abas, "Backup");
            var infoBackup = Tema.Cartao(new Padding(18, 12, 18, 12));
            infoBackup.Dock = DockStyle.Top;
            infoBackup.Height = 96;
            lblBackupPasta = Tema.Rotulo("", 9.5F);
            lblBackupPasta.Location = new Point(18, 14);
            lblBackupUltimo = Tema.Rotulo("", 9.5F, FontStyle.Bold);
            lblBackupUltimo.Location = new Point(18, 40);
            var dicaBackup = Tema.Rotulo(
                $"O backup é feito automaticamente no primeiro acesso de cada dia e os últimos {BackupService.QuantidadeGuardada} são guardados. " +
                "Ele fica neste computador: guarde uma cópia na nuvem (Google Drive, OneDrive) ou num pendrive.",
                8.5F, cor: Tema.TextoSuave);
            dicaBackup.Location = new Point(18, 66);
            infoBackup.Controls.AddRange(new Control[] { lblBackupPasta, lblBackupUltimo, dicaBackup });

            var barraB = BarraBotoes(abaBackup);
            barraB.Padding = new Padding(0, 10, 0, 8);
            barraB.Height = 56;
            Botao(barraB, "Fazer backup agora", true, (_, _) => FazerBackupAgora());
            Botao(barraB, "Abrir pasta", false, (_, _) => FrmPrincipal.MostrarArquivo(BackupService.Listar().FirstOrDefault()?.FullName ?? BackupService.Pasta));
            Botao(barraB, "Alterar pasta...", false, (_, _) => AlterarPastaBackup());
            Botao(barraB, "Restaurar selecionado", false, (_, _) => RestaurarSelecionado());
            Botao(barraB, "Restaurar de arquivo...", false, (_, _) => RestaurarDeArquivo());
            gradeBackups = CriarGrade(abaBackup);
            abaBackup.Controls.Add(infoBackup);
            infoBackup.SendToBack();

            Load += (_, _) =>
            {
                CarregarBackups();
                CarregarUsuarios();
                CarregarProcedimentos();
                cboPerfil.SelectedIndex = 1; // Dentista
            };
        }

        // ================= Auxiliares de layout =================

        private static TabPage NovaAba(TabControl abas, string titulo)
        {
            var aba = new TabPage(titulo) { BackColor = Tema.Fundo, Padding = new Padding(12) };
            abas.TabPages.Add(aba);
            return aba;
        }

        private static FlowLayoutPanel BarraBotoes(Control destino)
        {
            var barra = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, BackColor = Tema.Fundo, Padding = new Padding(0, 2, 0, 8) };
            destino.Controls.Add(barra);
            return barra;
        }

        private static void Botao(Control destino, string texto, bool primario, EventHandler clique)
        {
            var b = Tema.Botao(texto, primario);
            b.Margin = new Padding(0, 0, 8, 0);
            b.Click += clique;
            destino.Controls.Add(b);
        }

        private static int IdDa(DataGridView grade)
            => grade.CurrentRow == null || grade.SelectedRows.Count == 0 ? 0 : Convert.ToInt32(grade.CurrentRow.Cells["Id"].Value);

        // ================= Usuários =================

        private void CarregarUsuarios()
        {
            try
            {
                gradeUsuarios.DataSource = Db.Tabela(@"
                    SELECT Id, Nome, Usuario, COALESCE(Email, '') AS Email, Perfil,
                           CASE Ativo WHEN 1 THEN 'Ativo' ELSE 'Inativo' END AS Status
                    FROM Usuarios ORDER BY Ativo DESC, Nome;");
                Tema.Colunas(gradeUsuarios, ("Nome", "Nome"), ("Usuario", "Usuário"), ("Email", "E-mail"),
                    ("Perfil", "Perfil"), ("Status", "Status"));
                gradeUsuarios.ClearSelection();
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível carregar os usuários.", ex);
            }
        }

        private void ComUsuario(Action<int> acao)
        {
            int id = IdDa(gradeUsuarios);
            if (id == 0) Tema.Aviso("Selecione um usuário na tabela.");
            else acao(id);
        }

        private void EditarUsuario(int id)
        {
            DataRow? atual = id == 0 ? null : Db.Tabela("SELECT * FROM Usuarios WHERE Id = $id;", "$id", id).Rows[0];

            using var d = new DialogoCadastro(id == 0 ? "Novo usuário" : "Editar usuário");
            var nome = d.Texto("Nome *", atual?["Nome"] as string, 120);
            var login = d.Texto("Usuário (login) *", atual?["Usuario"] as string, 40);
            var email = d.Texto("E-mail", atual?["Email"] as string, 120);
            var perfil = d.Lista("Perfil *", Perfis.Todos, atual?["Perfil"] as string ?? Perfis.Recepcao);
            TextBox? senha = null, confirmar = null;
            if (id == 0)
            {
                senha = d.Senha("Senha *");
                confirmar = d.Senha("Confirmar senha *");
            }

            d.Validar = () =>
            {
                if (nome.Text.Trim().Length < 3) return "Informe o nome.";
                if (!Regex.IsMatch(login.Text.Trim(), @"^[A-Za-z0-9._-]{3,40}$"))
                    return "O usuário deve ter ao menos 3 caracteres, sem espaços nem acentos.";
                if (Db.Numero("SELECT COUNT(*) FROM Usuarios WHERE Usuario = $u AND Id <> $id;",
                        "$u", login.Text.Trim(), "$id", id) > 0)
                    return "Já existe um usuário com esse login.";
                if (email.Text.Trim() != "" && !Regex.IsMatch(email.Text.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                    return "O e-mail informado não é válido.";
                if (id != 0 && atual?["Perfil"] as string == Perfis.Administrador &&
                    perfil.Text != Perfis.Administrador && AdminsAtivos(id) == 0)
                    return "Este é o único administrador ativo. Crie outro administrador antes de mudar o perfil.";
                if (senha != null)
                {
                    string? erroSenha = AutenticacaoService.ValidarForcaSenha(senha.Text);
                    if (erroSenha != null) return erroSenha;
                    if (senha.Text != confirmar!.Text) return "As senhas não conferem.";
                }
                return null;
            };

            if (d.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                if (id == 0)
                {
                    AutenticacaoService.CriarUsuario(nome.Text, login.Text, email.Text, perfil.Text, senha!.Text);
                }
                else
                {
                    Db.Executar("UPDATE Usuarios SET Nome = $n, Usuario = $u, Email = $e, Perfil = $p WHERE Id = $id;",
                        "$n", nome.Text.Trim(), "$u", login.Text.Trim(), "$e", Db.Nulo(email.Text),
                        "$p", perfil.Text, "$id", id);
                }
                CarregarUsuarios();
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível salvar o usuário.", ex);
            }
        }

        private static long AdminsAtivos(int excetoId)
            => Db.Numero("SELECT COUNT(*) FROM Usuarios WHERE Perfil = 'Administrador' AND Ativo = 1 AND Id <> $id;",
                "$id", excetoId);

        private void RedefinirSenha(int id)
        {
            string nome = Convert.ToString(gradeUsuarios.CurrentRow!.Cells["Nome"].Value) ?? "";
            using var d = new DialogoCadastro("Redefinir senha");
            d.Texto("Usuário", nome).ReadOnly = true;
            var senha = d.Senha("Nova senha *");
            var confirmar = d.Senha("Confirmar *");
            d.Validar = () => AutenticacaoService.ValidarForcaSenha(senha.Text)
                              ?? (senha.Text != confirmar.Text ? "As senhas não conferem." : null);
            if (d.ShowDialog(this) != DialogResult.OK) return;

            AutenticacaoService.DefinirSenha(id, senha.Text);
            Tema.Info("Senha redefinida.");
        }

        private void AlternarUsuario(int id)
        {
            var linha = gradeUsuarios.CurrentRow!;
            bool ativo = Convert.ToString(linha.Cells["Status"].Value) == "Ativo";

            if (ativo && id == Sessao.Usuario?.Id)
            {
                Tema.Aviso("Você não pode inativar o seu próprio usuário.");
                return;
            }
            if (ativo && Convert.ToString(linha.Cells["Perfil"].Value) == Perfis.Administrador && AdminsAtivos(id) == 0)
            {
                Tema.Aviso("Este é o único administrador ativo e não pode ser inativado.");
                return;
            }
            if (!Tema.Confirmar((ativo ? "Inativar " : "Reativar ") + linha.Cells["Nome"].Value + "?"))
                return;

            Db.Executar("UPDATE Usuarios SET Ativo = $a WHERE Id = $id;", "$a", ativo ? 0 : 1, "$id", id);
            CarregarUsuarios();
        }

        private void AlterarMinhaSenha()
        {
            var usuario = Sessao.Usuario;
            if (usuario == null) return;

            using var d = new DialogoCadastro("Alterar minha senha");
            var atual = d.Senha("Senha atual *");
            var nova = d.Senha("Nova senha *");
            var confirmar = d.Senha("Confirmar *");
            d.Validar = () =>
            {
                if (!AutenticacaoService.ValidarLogin(usuario.UsuarioLogin, atual.Text, out _))
                    return "A senha atual está incorreta.";
                return AutenticacaoService.ValidarForcaSenha(nova.Text)
                       ?? (nova.Text != confirmar.Text ? "As senhas não conferem." : null);
            };
            if (d.ShowDialog(this) != DialogResult.OK) return;

            AutenticacaoService.DefinirSenha(usuario.Id, nova.Text);
            Tema.Info("Senha alterada com sucesso.");
        }

        private void CarregarExemplos()
        {
            if (DadosExemplo.JaCarregados())
            {
                Tema.Info("Os dados de exemplo já foram carregados neste banco.");
                return;
            }
            if (!Tema.Confirmar("Carregar dados fictícios para teste?\n\n" +
                    "Serão criados 5 pacientes, 3 dentistas, consultas de hoje e dos próximos dias, " +
                    "planos de tratamento, odontograma e lançamentos financeiros."))
                return;

            try
            {
                Tema.Info(DadosExemplo.Carregar());
                CarregarProcedimentos();
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível carregar os dados de exemplo.", ex);
            }
        }

        // ================= Backup =================

        private void CarregarBackups()
        {
            lblBackupPasta.Text = "Pasta: " + BackupService.Pasta;
            lblBackupUltimo.Text = BackupService.Ultimo is { } u
                ? "Último backup: " + u.ToString("dd/MM/yyyy 'às' HH:mm")
                : "Nenhum backup feito ainda.";
            lblBackupUltimo.ForeColor = BackupService.Ultimo is { } d && d > DateTime.Now.AddDays(-2) ? Tema.Verde : Tema.Vermelho;

            var t = new DataTable();
            t.Columns.Add("Id", typeof(string));
            t.Columns.Add("Arquivo", typeof(string));
            t.Columns.Add("Data", typeof(string));
            t.Columns.Add("Tamanho", typeof(string));
            foreach (var f in BackupService.Listar())
                t.Rows.Add(f.FullName, f.Name, f.LastWriteTime.ToString("dd/MM/yyyy HH:mm"),
                    f.Length < 1024 * 1024 ? $"{f.Length / 1024.0:N0} KB" : $"{f.Length / 1048576.0:N1} MB");
            gradeBackups.DataSource = t;
            Tema.Colunas(gradeBackups, ("Arquivo", "Arquivo"), ("Data", "Data"), ("Tamanho", "Tamanho"));
            gradeBackups.ClearSelection();
        }

        private void FazerBackupAgora()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                string arquivo = BackupService.Fazer();
                Cursor = Cursors.Default;
                CarregarBackups();
                if (MessageBox.Show(
                        "Backup realizado!\n\nSugerimos que guarde uma cópia em nuvem (Google Drive, OneDrive) " +
                        "ou num pendrive, para não perder os dados se este computador tiver algum problema.\n\n" +
                        "Deseja abrir a pasta do backup agora?",
                        "Trevo Odontologia", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    FrmPrincipal.MostrarArquivo(arquivo);
            }
            catch (Exception ex)
            {
                Cursor = Cursors.Default;
                Tema.Erro("Não foi possível fazer o backup.", ex);
            }
        }

        private void AlterarPastaBackup()
        {
            using var pasta = new FolderBrowserDialog
            {
                Description = "Escolha a pasta onde os backups serão guardados",
                UseDescriptionForTitle = true,
                SelectedPath = BackupService.Pasta
            };
            if (pasta.ShowDialog(this) != DialogResult.OK) return;
            BackupService.Pasta = pasta.SelectedPath;
            CarregarBackups();
            Tema.Info("Pasta alterada. Os próximos backups serão guardados nela.");
        }

        private void RestaurarSelecionado()
        {
            if (gradeBackups.CurrentRow == null || gradeBackups.SelectedRows.Count == 0)
            {
                Tema.Aviso("Selecione um backup na lista.");
                return;
            }
            Restaurar((string)gradeBackups.CurrentRow.Cells["Id"].Value);
        }

        private void RestaurarDeArquivo()
        {
            using var abrir = new OpenFileDialog { Filter = "Backup do Trevo (*.zip)|*.zip", Title = "Escolha o arquivo de backup" };
            if (abrir.ShowDialog(this) == DialogResult.OK) Restaurar(abrir.FileName);
        }

        private void Restaurar(string arquivo)
        {
            if (MessageBox.Show(
                    $"Restaurar o backup \"{System.IO.Path.GetFileName(arquivo)}\"?\n\n" +
                    "TODOS os dados atuais (pacientes, agenda, prontuários, financeiro e documentos) serão substituídos " +
                    "pelos dados deste backup.\n\nAntes disso, uma cópia dos dados atuais será guardada na pasta de backup. " +
                    "O sistema será reiniciado ao final.",
                    "Restaurar backup", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            try
            {
                Cursor = Cursors.WaitCursor;
                BackupService.Restaurar(arquivo);
                Cursor = Cursors.Default;
                Tema.Info("Dados restaurados com sucesso. O sistema será reiniciado.");
                Application.Restart();
            }
            catch (Exception ex)
            {
                Cursor = Cursors.Default;
                Tema.Erro("Não foi possível restaurar o backup. Se algo tiver sido alterado, use o backup \"_antes_restauracao\" da pasta para voltar.", ex);
            }
        }

        // ================= Perfis =================

        private void CarregarPermissoes()
        {
            string perfil = cboPerfil.Text;
            bool admin = perfil == Perfis.Administrador;
            var permitidos = Db.Tabela("SELECT Modulo FROM PerfilPermissoes WHERE Perfil = $p;", "$p", perfil)
                .AsEnumerable().Select(r => r.Field<string>("Modulo")).ToHashSet();

            for (int i = 0; i < lstModulos.Items.Count; i++)
                lstModulos.SetItemChecked(i, admin || permitidos.Contains((string)lstModulos.Items[i]));
            lstModulos.Enabled = !admin;
        }

        private void SalvarPermissoes()
        {
            string perfil = cboPerfil.Text;
            if (perfil == Perfis.Administrador)
            {
                Tema.Info("O Administrador sempre tem acesso a todos os módulos.");
                return;
            }

            try
            {
                using var conexao = Database.ObterConexao();
                conexao.Open();
                using var transacao = conexao.BeginTransaction();

                using (var apagar = conexao.CreateCommand())
                {
                    apagar.Transaction = transacao;
                    apagar.CommandText = "DELETE FROM PerfilPermissoes WHERE Perfil = $p;";
                    apagar.Parameters.AddWithValue("$p", perfil);
                    apagar.ExecuteNonQuery();
                }

                foreach (string modulo in lstModulos.CheckedItems.Cast<string>().Append("Dashboard"))
                {
                    using var inserir = conexao.CreateCommand();
                    inserir.Transaction = transacao;
                    inserir.CommandText = "INSERT INTO PerfilPermissoes (Perfil, Modulo) VALUES ($p, $m);";
                    inserir.Parameters.AddWithValue("$p", perfil);
                    inserir.Parameters.AddWithValue("$m", modulo);
                    inserir.ExecuteNonQuery();
                }

                transacao.Commit();
                Perfis.LimparCache();
                Tema.Info($"Permissões do perfil {perfil} salvas. Elas valem a partir do próximo login.");
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível salvar as permissões.", ex);
            }
        }

        // ================= Procedimentos =================

        private void CarregarProcedimentos()
        {
            try
            {
                DataTable t = Db.Tabela(@"
                    SELECT Id, Nome, ValorPadrao,
                           CASE Ativo WHEN 1 THEN 'Ativo' ELSE 'Inativo' END AS Status
                    FROM Procedimentos ORDER BY Ativo DESC, Nome;");
                gradeProcedimentos.DataSource = t;
                Tema.Colunas(gradeProcedimentos, ("Nome", "Procedimento"), ("ValorPadrao", "Valor padrão"), ("Status", "Status"));
                gradeProcedimentos.Columns["ValorPadrao"]!.DefaultCellStyle.Format = "C2";
                gradeProcedimentos.Columns["ValorPadrao"]!.DefaultCellStyle.FormatProvider = Tema.Br;
                gradeProcedimentos.ClearSelection();
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível carregar os procedimentos.", ex);
            }
        }

        private void ComProcedimento(Action<int> acao)
        {
            int id = IdDa(gradeProcedimentos);
            if (id == 0) Tema.Aviso("Selecione um procedimento na tabela.");
            else acao(id);
        }

        private void EditarProcedimento(int id)
        {
            DataRow? atual = id == 0 ? null : Db.Tabela("SELECT * FROM Procedimentos WHERE Id = $id;", "$id", id).Rows[0];

            using var d = new DialogoCadastro(id == 0 ? "Novo procedimento" : "Editar procedimento");
            var nome = d.Texto("Procedimento *", atual?["Nome"] as string, 80);
            var valor = d.Texto("Valor padrão (R$) *",
                atual == null ? "" : Convert.ToDecimal(atual["ValorPadrao"]).ToString("N2", Tema.Br), 15);
            decimal lido = 0;
            d.Validar = () =>
            {
                if (nome.Text.Trim().Length < 2) return "Informe o nome do procedimento.";
                if (!Tema.LerMoeda(valor.Text, out lido)) return "Informe um valor válido, por exemplo 350,00.";
                if (Db.Numero("SELECT COUNT(*) FROM Procedimentos WHERE Nome = $n AND Id <> $id;",
                        "$n", nome.Text.Trim(), "$id", id) > 0)
                    return "Já existe um procedimento com esse nome.";
                return null;
            };
            if (d.ShowDialog(this) != DialogResult.OK) return;

            if (id == 0)
                Db.Executar("INSERT INTO Procedimentos (Nome, ValorPadrao) VALUES ($n, $v);", "$n", nome.Text.Trim(), "$v", lido);
            else
                Db.Executar("UPDATE Procedimentos SET Nome = $n, ValorPadrao = $v WHERE Id = $id;",
                    "$n", nome.Text.Trim(), "$v", lido, "$id", id);
            CarregarProcedimentos();
        }

        private void AlternarProcedimento(int id)
        {
            bool ativo = Convert.ToString(gradeProcedimentos.CurrentRow!.Cells["Status"].Value) == "Ativo";
            Db.Executar("UPDATE Procedimentos SET Ativo = $a WHERE Id = $id;", "$a", ativo ? 0 : 1, "$id", id);
            CarregarProcedimentos();
        }
    }
}
