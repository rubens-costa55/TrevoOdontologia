using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;
using TrevoOdontologia.Services;

namespace TrevoOdontologia.Forms
{
    /// <summary>
    /// No primeiro uso, pergunta onde guardar os backups. Se o computador tiver
    /// Google Drive ou OneDrive, sugere a pasta deles, para a cópia ir para a nuvem.
    /// </summary>
    public static class EscolhaPastaBackup
    {
        private const string NomePasta = "Trevo Odontologia - Backups";

        /// <summary>Já foi escolhida uma pasta (ou o padrão foi aceito)?</summary>
        public static bool JaEscolhida => !string.IsNullOrWhiteSpace(Database.LerConfiguracao("BackupPasta"));

        /// <summary>Pastas de nuvem encontradas neste computador (nome para mostrar, caminho).</summary>
        public static List<(string Nome, string Caminho)> PastasNuvem()
        {
            var lista = new List<(string, string)>();
            void Adicionar(string nome, string? pasta)
            {
                if (string.IsNullOrWhiteSpace(pasta) || !Directory.Exists(pasta)) return;
                string destino = Path.Combine(pasta, NomePasta);
                if (!lista.Any(x => string.Equals(x.Item2, destino, StringComparison.OrdinalIgnoreCase)))
                    lista.Add((nome, destino));
            }

            // Google Drive para computador: aparece como uma unidade (ex.: G:) com "Meu Drive".
            foreach (var unidade in DriveInfo.GetDrives())
            {
                try
                {
                    if (!unidade.IsReady) continue;
                    foreach (string nome in new[] { "Meu Drive", "My Drive" })
                        Adicionar("Google Drive", Path.Combine(unidade.RootDirectory.FullName, nome));
                }
                catch { /* unidade indisponível */ }
            }
            string perfil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            Adicionar("Google Drive", Path.Combine(perfil, "Google Drive"));
            Adicionar("Google Drive", Path.Combine(perfil, "Meu Drive"));

            Adicionar("OneDrive", Environment.GetEnvironmentVariable("OneDriveConsumer"));
            Adicionar("OneDrive", Environment.GetEnvironmentVariable("OneDriveCommercial"));
            Adicionar("OneDrive", Environment.GetEnvironmentVariable("OneDrive"));
            return lista;
        }

        /// <summary>Mostra a escolha e grava a pasta. Fechar sem escolher usa a pasta Documentos.</summary>
        public static void Perguntar(IWin32Window? dono)
        {
            string pasta = Mostrar(dono) ?? BackupService.PastaPadrao;
            try
            {
                Directory.CreateDirectory(pasta);
                BackupService.Pasta = pasta;
            }
            catch (Exception ex)
            {
                BackupService.Pasta = BackupService.PastaPadrao;
                Tema.Erro("Não foi possível usar essa pasta. Os backups vão para a pasta Documentos " +
                          "(dá para mudar em Configurações > Backup).", ex);
            }
        }

        /// <summary>Só mostra a janela e devolve a pasta escolhida (null se fechou sem escolher).</summary>
        public static string? Mostrar(IWin32Window? dono)
        {
            var nuvens = PastasNuvem();

            using var janela = new Form
            {
                Text = "Onde guardar os backups?",
                Icon = Logo.Icone(),
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false,
                BackColor = Color.White,
                Font = Tema.Fonte(10F),
                ClientSize = new Size(600, 200)
            };

            var layout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(22, 18, 22, 10)
            };
            janela.Controls.Add(layout);

            Label Texto(string texto, float tamanho = 10F, FontStyle estilo = FontStyle.Regular, Color? cor = null)
            {
                var l = new Label
                {
                    Text = texto,
                    AutoSize = true,
                    MaximumSize = new Size(550, 0),
                    Font = Tema.Fonte(tamanho, estilo),
                    ForeColor = cor ?? Tema.Texto,
                    Margin = new Padding(0, 0, 0, 8)
                };
                layout.Controls.Add(l);
                return l;
            }

            Texto("Onde guardar os backups?", 13F, FontStyle.Bold, Tema.VerdeEscuro);
            Texto("Todo dia, ao abrir o sistema, é feita uma cópia de segurança dos pacientes, da agenda e do financeiro. " +
                  "Se o computador estragar ou for perdido, é essa cópia que recupera tudo.");

            if (nuvens.Count > 0)
                Texto("Recomendamos guardar na nuvem: a cópia fica salva também fora deste computador.",
                    9.5F, FontStyle.Bold, Tema.Verde);
            else
                Texto("Não encontramos Google Drive nem OneDrive neste computador. Se instalar um deles depois, " +
                      "você pode mudar a pasta em Configurações > Backup.", 9.5F, cor: Tema.TextoSuave);

            var opcoes = new List<(RadioButton Botao, string? Caminho)>();
            RadioButton Opcao(string titulo, string? caminho)
            {
                var r = new RadioButton
                {
                    Text = titulo,
                    AutoSize = true,
                    Font = Tema.Fonte(10F),
                    Margin = new Padding(6, 6, 0, caminho == null ? 6 : 0),
                    Cursor = Cursors.Hand
                };
                layout.Controls.Add(r);
                if (caminho != null)
                {
                    // O caminho fica embaixo, menor, e quebra a linha se for comprido.
                    var detalhe = Texto(caminho, 8.5F, cor: Tema.TextoSuave);
                    detalhe.MaximumSize = new Size(520, 0);
                    detalhe.Margin = new Padding(26, 0, 0, 6);
                    detalhe.Click += (_, _) => r.Checked = true;
                }
                opcoes.Add((r, caminho));
                return r;
            }

            foreach (var n in nuvens) Opcao(n.Nome + " (recomendado)", n.Caminho);
            Opcao("Documentos deste computador", BackupService.PastaPadrao);
            var outra = Opcao("Escolher outra pasta (pendrive, HD externo...)", null);
            opcoes[0].Botao.Checked = true;

            var botoes = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 56,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(16, 10, 16, 10),
                BackColor = Tema.Fundo
            };
            var ok = Tema.Botao("Confirmar", true);
            botoes.Controls.Add(ok);
            janela.Controls.Add(botoes);
            janela.AcceptButton = ok;

            string? escolhida = null;
            ok.Click += (_, _) =>
            {
                var marcada = opcoes.First(o => o.Botao.Checked);
                if (marcada.Botao == outra)
                {
                    using var seletor = new FolderBrowserDialog
                    {
                        Description = "Escolha a pasta para os backups",
                        UseDescriptionForTitle = true
                    };
                    if (seletor.ShowDialog(janela) != DialogResult.OK) return;
                    escolhida = seletor.SelectedPath;
                }
                else escolhida = marcada.Caminho;
                janela.DialogResult = DialogResult.OK;
            };

            // Ajusta a altura da janela ao conteúdo.
            janela.Load += (_, _) =>
            {
                int altura = layout.Controls.Cast<Control>().Sum(c => c.Height + c.Margin.Vertical)
                             + layout.Padding.Vertical + botoes.Height + 10;
                janela.ClientSize = new Size(janela.ClientSize.Width, Math.Min(altura, 640));
            };

            janela.ShowDialog(dono);
            return escolhida;
        }
    }
}
