using System;
using System.Data;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms
{
    /// <summary>Busca de paciente de qualquer tela (Ctrl+F). Enter abre o prontuário.</summary>
    public static class BuscaRapida
    {
        public static void Abrir(Form origem)
        {
            using var janela = new Form
            {
                Text = "Buscar paciente",
                Icon = Logo.Icone() ?? origem.Icon,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedToolWindow,
                ClientSize = new Size(520, 380),
                ShowInTaskbar = false,
                KeyPreview = true,
                BackColor = Color.White,
                Font = Tema.Fonte(10F)
            };

            var caixa = new TextBox
            {
                Dock = DockStyle.Top,
                Font = Tema.Fonte(13F),
                PlaceholderText = "Nome, CPF ou telefone do paciente...",
                BorderStyle = BorderStyle.FixedSingle
            };
            var lista = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                Font = Tema.Fonte(10.5F),
                ItemHeight = 30,
                DrawMode = DrawMode.OwnerDrawFixed
            };
            var dica = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 26,
                Text = "↑ ↓ para escolher  ·  Enter abre o prontuário  ·  Esc fecha",
                ForeColor = Tema.TextoSuave,
                Font = Tema.Fonte(8.5F),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Tema.Fundo
            };
            var margem = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };
            margem.Controls.Add(lista);
            margem.Controls.Add(caixa);
            janela.Controls.Add(margem);
            janela.Controls.Add(dica);

            DataTable resultados = new();
            lista.DrawItem += (_, e) =>
            {
                if (e.Index < 0 || e.Index >= resultados.Rows.Count) return;
                DataRow r = resultados.Rows[e.Index];
                bool sel = (e.State & DrawItemState.Selected) != 0;
                using (var fundo = new SolidBrush(sel ? Tema.VerdeClaro : Color.White)) e.Graphics.FillRectangle(fundo, e.Bounds);
                var area = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 16, e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, (string)r["NomeCompleto"], Tema.Fonte(10.5F, sel ? FontStyle.Bold : FontStyle.Regular),
                    area, sel ? Tema.Verde : Tema.Texto, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
                string detalhe = string.Join("  ·  ", new[] { Tema.FormatarCpf(r["CPF"]), Convert.ToString(r["Telefone"]) ?? "" });
                TextRenderer.DrawText(e.Graphics, detalhe.Trim(' ', '·'), Tema.Fonte(8.5F), area, Tema.TextoSuave,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
            };

            void Pesquisar()
            {
                string termo = caixa.Text.Trim();
                string numeros = Regex.Replace(termo, @"\D", "");
                resultados = Db.Tabela(@"
                    SELECT Id, NomeCompleto, COALESCE(CPF, '') AS CPF, COALESCE(Telefone, '') AS Telefone
                    FROM Pacientes
                    WHERE Ativo = 1
                      AND ($t = '' OR NomeCompleto LIKE $l
                           OR ($n <> '' AND (CPF LIKE $ln OR REPLACE(REPLACE(REPLACE(REPLACE(Telefone, '(', ''), ')', ''), '-', ''), ' ', '') LIKE $ln)))
                    ORDER BY CASE WHEN NomeCompleto LIKE $inicio THEN 0 ELSE 1 END, NomeCompleto
                    LIMIT 30;",
                    "$t", termo, "$l", "%" + termo + "%", "$inicio", termo + "%", "$n", numeros, "$ln", "%" + numeros + "%");
                lista.BeginUpdate();
                lista.Items.Clear();
                foreach (DataRow r in resultados.Rows) lista.Items.Add(r["NomeCompleto"]);
                if (lista.Items.Count > 0) lista.SelectedIndex = 0;
                lista.EndUpdate();
            }

            int escolhido = 0;
            void Escolher()
            {
                if (lista.SelectedIndex < 0 || lista.SelectedIndex >= resultados.Rows.Count) return;
                escolhido = Convert.ToInt32(resultados.Rows[lista.SelectedIndex]["Id"]);
                janela.DialogResult = DialogResult.OK;
            }

            caixa.TextChanged += (_, _) => Pesquisar();
            lista.DoubleClick += (_, _) => Escolher();
            janela.KeyDown += (_, e) =>
            {
                switch (e.KeyCode)
                {
                    case Keys.Escape: janela.DialogResult = DialogResult.Cancel; break;
                    case Keys.Enter: e.SuppressKeyPress = true; Escolher(); break;
                    case Keys.Down when lista.Items.Count > 0:
                        lista.SelectedIndex = Math.Min(lista.SelectedIndex + 1, lista.Items.Count - 1);
                        e.Handled = true; break;
                    case Keys.Up when lista.Items.Count > 0:
                        lista.SelectedIndex = Math.Max(lista.SelectedIndex - 1, 0);
                        e.Handled = true; break;
                }
            };
            janela.Shown += (_, _) => { Pesquisar(); caixa.Focus(); };

            if (janela.ShowDialog(origem) == DialogResult.OK && escolhido > 0)
                TrevoNavegacao.AbrirProntuario(origem, escolhido);
        }
    }
}
