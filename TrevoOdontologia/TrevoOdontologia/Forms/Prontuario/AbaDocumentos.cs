using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms.Prontuario
{
    /// <summary>
    /// Documentos anexados ao paciente. O arquivo é copiado para a pasta de
    /// dados do sistema, para não depender de onde estava o original.
    /// </summary>
    public class AbaDocumentos : AbaPaciente
    {
        public static readonly string[] Categorias =
            { "Radiografias", "Fotos", "Exames", "Contratos", "Termos", "Receitas", "Outros" };

        public override string Titulo => "Documentos";

        private readonly DataGridView grade;
        private readonly List<Button> filtros = new();
        private string categoria = "Todos";

        public AbaDocumentos()
        {
            var lateral = Tema.Cartao(new Padding(8));
            lateral.Dock = DockStyle.Left;
            lateral.Width = 200;
            var fluxo = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            lateral.Controls.Add(fluxo);
            Filtro(fluxo, "Todos os documentos", "Todos");
            foreach (string c in Categorias) Filtro(fluxo, c, c);

            var direita = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14, 0, 0, 0) };
            var barra = BarraBotoes(direita);
            Botao(barra, "+  Anexar documento", true, Anexar);
            Botao(barra, "Abrir", false, () => ComItem(Abrir));
            Botao(barra, "Salvar cópia...", false, () => ComItem(SalvarCopia));
            Botao(barra, "Excluir", false, () => ComItem(Excluir));
            grade = Grade(direita);
            grade.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Abrir(IdSelecionado(grade)); };

            Controls.Add(direita);
            Controls.Add(lateral);
            direita.BringToFront();
            MarcarFiltro();

            // Arrastar arquivos do Windows Explorer para anexar.
            grade.AllowDrop = true;
            grade.DragEnter += (_, e) => e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true ? DragDropEffects.Copy : DragDropEffects.None;
            grade.DragDrop += (_, e) =>
            {
                if (e.Data?.GetData(DataFormats.FileDrop) is string[] arquivos)
                    foreach (string a in arquivos) AnexarArquivo(a);
            };
        }

        private void Filtro(Control destino, string texto, string valor)
        {
            var b = new Button
            {
                Text = texto,
                Padding = new Padding(10, 0, 0, 0),
                Tag = valor,
                Width = 182,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 0, 2)
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += (_, _) => { categoria = valor; MarcarFiltro(); Recarregar(); };
            filtros.Add(b);
            destino.Controls.Add(b);
        }

        private void MarcarFiltro()
        {
            foreach (var b in filtros)
            {
                bool ativo = (string)b.Tag! == categoria;
                b.BackColor = ativo ? Tema.VerdeClaro : Color.White;
                b.ForeColor = ativo ? Tema.Verde : Tema.Texto;
                b.Font = Tema.Fonte(9F, ativo ? FontStyle.Bold : FontStyle.Regular);
            }
        }

        private void ComItem(Action<int> acao)
        {
            int id = IdSelecionado(grade);
            if (id == 0) Tema.Aviso("Selecione um documento na tabela.");
            else acao(id);
        }

        protected override void Carregar()
        {
            DataTable t = Db.Tabela(@"
                SELECT Id, Nome, Categoria, Arquivo, DataDocumento FROM Documentos
                WHERE PacienteId = $p AND ($c = 'Todos' OR Categoria = $c)
                ORDER BY DataDocumento DESC, Id DESC;", "$p", PacienteId, "$c", categoria);
            t.Columns.Add("Data", typeof(string));
            t.Columns.Add("Tamanho", typeof(string));
            foreach (DataRow r in t.Rows)
            {
                r["Data"] = Tema.DataBr(r["DataDocumento"]);
                var info = new FileInfo(Caminho(r["Arquivo"] as string ?? ""));
                r["Tamanho"] = info.Exists ? (info.Length < 1024 * 1024 ? $"{info.Length / 1024.0:N0} KB" : $"{info.Length / 1048576.0:N1} MB") : "arquivo não encontrado";
            }
            grade.DataSource = t;
            Tema.Colunas(grade, ("Nome", "Nome"), ("Categoria", "Tipo"), ("Data", "Data"), ("Tamanho", "Tamanho"));
            grade.ClearSelection();
        }

        private static string Caminho(string arquivo) => Path.Combine(Database.PastaDocumentos, arquivo);

        private void Anexar()
        {
            using var abrir = new OpenFileDialog
            {
                Title = "Escolha o documento",
                Filter = "Documentos e imagens|*.pdf;*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff;*.dcm;*.doc;*.docx;*.xls;*.xlsx;*.txt|Todos os arquivos|*.*",
                Multiselect = true
            };
            if (abrir.ShowDialog(Dono) != DialogResult.OK) return;
            foreach (string arquivo in abrir.FileNames) AnexarArquivo(arquivo);
        }

        private void AnexarArquivo(string origem)
        {
            if (!File.Exists(origem) || Dono == null) return;

            string extensao = Path.GetExtension(origem).ToLowerInvariant();
            string sugestao = extensao is ".jpg" or ".jpeg" or ".png" or ".bmp" or ".gif" ? "Fotos"
                : extensao is ".dcm" or ".tif" or ".tiff" ? "Radiografias"
                : categoria != "Todos" ? categoria : "Outros";

            using var d = new DialogoCadastro("Anexar documento");
            d.Texto("Arquivo", Path.GetFileName(origem)).ReadOnly = true;
            var nome = d.Texto("Nome *", Path.GetFileName(origem), 150);
            var cat = d.Lista("Tipo *", Categorias, sugestao);
            var data = d.Data("Data do documento *", File.GetLastWriteTime(origem).Date);
            d.Validar = () => nome.Text.Trim() == "" ? "Informe o nome do documento." : null;
            if (d.ShowDialog(Dono) != DialogResult.OK) return;

            try
            {
                // Pasta por paciente; nome único para não sobrescrever nada.
                string relativo = Path.Combine(PacienteId.ToString(), $"{Guid.NewGuid():N}{extensao}");
                Directory.CreateDirectory(Path.GetDirectoryName(Caminho(relativo))!);
                File.Copy(origem, Caminho(relativo));

                Db.Executar(@"INSERT INTO Documentos (PacienteId, Nome, Categoria, Arquivo, DataDocumento)
                              VALUES ($p, $n, $c, $a, $d);",
                    "$p", PacienteId, "$n", nome.Text.Trim(), "$c", cat.Text, "$a", relativo, "$d", Db.Data(data.Value));
                Recarregar();
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível anexar o documento.", ex);
            }
        }

        private (string nome, string caminho)? Documento(int id)
        {
            var t = Db.Tabela("SELECT Nome, Arquivo FROM Documentos WHERE Id = $id;", "$id", id);
            if (t.Rows.Count == 0) return null;
            string caminho = Caminho((string)t.Rows[0]["Arquivo"]);
            if (!File.Exists(caminho))
            {
                Tema.Aviso("O arquivo deste documento não foi encontrado na pasta de dados.");
                return null;
            }
            return ((string)t.Rows[0]["Nome"], caminho);
        }

        private void Abrir(int id)
        {
            if (Documento(id) is not { } doc) return;
            try
            {
                Process.Start(new ProcessStartInfo(doc.caminho) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível abrir o documento.", ex);
            }
        }

        private void SalvarCopia(int id)
        {
            if (Documento(id) is not { } doc) return;
            string extensao = Path.GetExtension(doc.caminho);
            string nome = doc.nome.EndsWith(extensao, StringComparison.OrdinalIgnoreCase) ? doc.nome : doc.nome + extensao;
            using var salvar = new SaveFileDialog { FileName = string.Join("_", nome.Split(Path.GetInvalidFileNameChars())) };
            if (salvar.ShowDialog(Dono) != DialogResult.OK) return;
            File.Copy(doc.caminho, salvar.FileName, true);
        }

        private void Excluir(int id)
        {
            var t = Db.Tabela("SELECT Nome, Arquivo FROM Documentos WHERE Id = $id;", "$id", id);
            if (t.Rows.Count == 0) return;
            if (!Tema.Confirmar($"Excluir o documento \"{t.Rows[0]["Nome"]}\"? O arquivo também será apagado.")) return;

            Db.Executar("DELETE FROM Documentos WHERE Id = $id;", "$id", id);
            try { File.Delete(Caminho((string)t.Rows[0]["Arquivo"])); } catch { /* o registro já foi removido */ }
            Recarregar();
        }
    }
}
