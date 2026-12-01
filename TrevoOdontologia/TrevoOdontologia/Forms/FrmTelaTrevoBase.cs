using System;
using System.Drawing;
using System.Windows.Forms;

namespace TrevoOdontologia.Forms
{
    public abstract class FrmTelaTrevoBase : Form
    {
        private readonly string _modulo;
        protected Panel Conteudo;
        protected FlowLayoutPanel AreaCards;
        protected DataGridView Grade;
        protected Label LblResumo;

        protected FrmTelaTrevoBase(string modulo, string descricao)
        {
            _modulo = modulo;
            Text = "Trevo Odontologia - " + modulo;
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1100, 700);
            BackColor = Color.FromArgb(246, 249, 247);

            Conteudo = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(246, 249, 247), Padding = new Padding(28) };
            Controls.Add(Conteudo);

            var titulo = new Label { Text = modulo, Location = new Point(28, 22), Size = new Size(900, 42), Font = new Font("Segoe UI", 22, FontStyle.Bold), ForeColor = Color.FromArgb(20, 75, 58) };
            var sub = new Label { Text = descricao, Location = new Point(30, 68), Size = new Size(1050, 28), Font = new Font("Segoe UI", 10), ForeColor = Color.FromArgb(105, 118, 110) };
            Conteudo.Controls.Add(titulo);
            Conteudo.Controls.Add(sub);

            AreaCards = new FlowLayoutPanel { Location = new Point(28, 115), Size = new Size(1050, 105), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, WrapContents = false, BackColor = Conteudo.BackColor };
            Conteudo.Controls.Add(AreaCards);

            LblResumo = new Label { Text = "Visão geral", Location = new Point(30, 238), Size = new Size(600, 30), Font = new Font("Segoe UI", 13, FontStyle.Bold), ForeColor = Color.FromArgb(20, 75, 58) };
            Conteudo.Controls.Add(LblResumo);

            Grade = new DataGridView { Location = new Point(28, 278), Size = new Size(1050, 320), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom, BackgroundColor = Color.White, BorderStyle = BorderStyle.None, AllowUserToAddRows = false, AllowUserToDeleteRows = false, ReadOnly = true, RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect, EnableHeadersVisualStyles = false };
            Grade.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(21, 94, 72);
            Grade.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            Grade.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            Grade.ColumnHeadersHeight = 38;
            Grade.DefaultCellStyle.Font = new Font("Segoe UI", 9);
            Grade.DefaultCellStyle.SelectionBackColor = Color.FromArgb(35, 125, 91);
            Grade.DefaultCellStyle.SelectionForeColor = Color.White;
            Grade.RowTemplate.Height = 34;
            Conteudo.Controls.Add(Grade);

            var botoes = new FlowLayoutPanel { Location = new Point(28, 615), Size = new Size(1000, 48), Anchor = AnchorStyles.Bottom | AnchorStyles.Left, BackColor = Conteudo.BackColor };
            foreach (var texto in new[] { "Novo", "Editar", "Excluir", "Atualizar" })
            {
                var b = new Button { Text = texto, Width = 112, Height = 36, FlatStyle = FlatStyle.Flat, BackColor = texto == "Novo" ? Color.FromArgb(21, 94, 72) : Color.White, ForeColor = texto == "Novo" ? Color.White : Color.FromArgb(21, 94, 72), Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand, Margin = new Padding(0, 0, 8, 0) };
                b.FlatAppearance.BorderColor = Color.FromArgb(21, 94, 72);
                b.Click += (s, e) => Acao(texto);
                botoes.Controls.Add(b);
            }
            Conteudo.Controls.Add(botoes);

            // Mesmo menu lateral das telas de Pacientes e Agendamentos.
            TrevoMenuLateral.Aplicar(this, modulo);
        }

        protected void AdicionarIndicador(string titulo, string valor)
        {
            var card = new Panel { Width = 235, Height = 82, BackColor = Color.White, Margin = new Padding(0, 0, 14, 0), Padding = new Padding(14) };
            card.Controls.Add(new Label { Text = titulo, Location = new Point(14, 10), Size = new Size(205, 22), Font = new Font("Segoe UI", 9), ForeColor = Color.Gray });
            card.Controls.Add(new Label { Text = valor, Location = new Point(14, 35), Size = new Size(205, 34), Font = new Font("Segoe UI", 17, FontStyle.Bold), ForeColor = Color.FromArgb(21, 94, 72) });
            AreaCards.Controls.Add(card);
        }

        protected void DefinirColunas(params string[] nomes)
        {
            Grade.Columns.Clear();
            foreach (var nome in nomes) Grade.Columns.Add(nome.Replace(" ", ""), nome);
        }

        protected void Linha(params string[] valores) => Grade.Rows.Add(valores);

        protected virtual void Acao(string acao)
        {
            if (acao == "Atualizar")
                MessageBox.Show("Atualização concluída.", _modulo, MessageBoxButtons.OK, MessageBoxIcon.Information);
            else
                MessageBox.Show("A interface está preparada. A operação de " + acao.ToLower() + " será conectada ao banco de dados na etapa de implementação funcional.", _modulo, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
