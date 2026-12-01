using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Forms.Controles;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms.Prontuario
{
    public class AbaOdontograma : AbaPaciente
    {
        public override string Titulo => "Odontograma";

        private readonly OdontogramaControle odontograma;
        private readonly Label lblDente;
        private readonly ComboBox cboSituacao;
        private readonly ComboBox cboProfissional;
        private readonly DateTimePicker dtpData;
        private readonly TextBox txtObs;
        private readonly Panel editor;
        private readonly Label lblDica;
        private readonly Button btnPermanentes, btnDeciduos;
        private bool tipoDefinido;

        public AbaOdontograma()
        {
            // ---------- Editor do dente (direita) ----------
            var lateral = Tema.Cartao(new Padding(18, 14, 18, 14));
            lateral.Dock = DockStyle.Right;
            lateral.Width = 300;

            lblDica = Tema.Rotulo("Clique em um dente para registrar a situação.", 9.5F, cor: Tema.TextoSuave);
            lblDica.MaximumSize = new Size(260, 0);
            lblDica.Dock = DockStyle.Top;

            editor = new Panel { Dock = DockStyle.Fill, Visible = false };
            var fluxo = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            editor.Controls.Add(fluxo);

            lblDente = Tema.Rotulo("Dente", 14F, FontStyle.Bold, Tema.VerdeEscuro);
            lblDente.Margin = new Padding(0, 0, 0, 10);
            fluxo.Controls.Add(lblDente);

            cboSituacao = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 22 };
            foreach (var s in OdontogramaControle.Situacoes) cboSituacao.Items.Add(s.Nome);
            cboSituacao.DrawItem += DesenharSituacao;
            Campo(fluxo, "Situação", cboSituacao);

            cboProfissional = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
            Campo(fluxo, "Profissional", cboProfissional);

            dtpData = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy", Width = 260 };
            Campo(fluxo, "Data", dtpData);

            txtObs = new TextBox { Multiline = true, Width = 260, Height = 70, ScrollBars = ScrollBars.Vertical };
            Campo(fluxo, "Observações", txtObs);

            var btnSalvar = Tema.Botao("Salvar", true, 260);
            btnSalvar.Margin = new Padding(0, 12, 0, 6);
            btnSalvar.Click += (_, _) => Salvar();
            fluxo.Controls.Add(btnSalvar);

            var btnPlano = Tema.Botao("+  Adicionar ao plano de tratamento", false, 260);
            btnPlano.Margin = new Padding(0, 0, 0, 6);
            btnPlano.Click += (_, _) => AdicionarAoPlano();
            fluxo.Controls.Add(btnPlano);

            lateral.Controls.Add(editor);
            lateral.Controls.Add(lblDica);

            // ---------- Desenho + legenda ----------
            var centro = Tema.Cartao(new Padding(10));
            centro.Dock = DockStyle.Fill;
            odontograma = new OdontogramaControle { Dock = DockStyle.Fill };

            // Permanentes x dentes de leite (decíduos).
            var tipos = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, BackColor = Color.White, Padding = new Padding(6, 4, 0, 0) };
            btnPermanentes = Tema.Botao("Permanentes", true, 120);
            btnDeciduos = Tema.Botao("Dentes de leite", false, 140);
            foreach (var b in new[] { btnPermanentes, btnDeciduos })
            {
                b.Height = 30;
                b.Margin = new Padding(0, 0, 6, 0);
                tipos.Controls.Add(b);
            }
            btnPermanentes.Click += (_, _) => MostrarInfantil(false);
            btnDeciduos.Click += (_, _) => MostrarInfantil(true);
            odontograma.DenteSelecionado += Selecionar;

            var legenda = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 60, BackColor = Color.White, Padding = new Padding(10, 8, 0, 0) };
            foreach (var s in OdontogramaControle.Situacoes)
            {
                var item = new Label
                {
                    Text = "     " + s.Nome,
                    AutoSize = true,
                    Font = Tema.Fonte(8.5F),
                    ForeColor = Tema.TextoSuave,
                    Margin = new Padding(0, 4, 14, 4),
                    Tag = s.Cor
                };
                item.Paint += (o, e) =>
                {
                    var cor = (Color)((Label)o!).Tag!;
                    using var pincel = new SolidBrush(cor);
                    e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    e.Graphics.FillEllipse(pincel, 1, 3, 11, 11);
                    e.Graphics.DrawEllipse(Pens.Silver, 1, 3, 11, 11);
                };
                legenda.Controls.Add(item);
            }
            centro.Controls.Add(odontograma);
            centro.Controls.Add(legenda);
            centro.Controls.Add(tipos);

            var margem = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 14, 0) };
            margem.Controls.Add(centro);

            Controls.Add(margem);
            Controls.Add(lateral);
            margem.BringToFront();
        }

        private static void Campo(Control destino, string rotulo, Control controle)
        {
            destino.Controls.Add(new Label { Text = rotulo, AutoSize = true, ForeColor = Tema.TextoSuave, Margin = new Padding(0, 6, 0, 2) });
            controle.Margin = new Padding(0, 0, 0, 4);
            destino.Controls.Add(controle);
        }

        private void DesenharSituacao(object? sender, DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index < 0) return;
            var (nome, cor) = OdontogramaControle.Situacoes[e.Index];
            using var pincel = new SolidBrush(cor);
            e.Graphics.FillEllipse(pincel, e.Bounds.X + 4, e.Bounds.Y + 5, 12, 12);
            e.Graphics.DrawEllipse(Pens.Gray, e.Bounds.X + 4, e.Bounds.Y + 5, 12, 12);
            TextRenderer.DrawText(e.Graphics, nome, e.Font, new Point(e.Bounds.X + 22, e.Bounds.Y + 3), e.ForeColor);
        }

        private void MostrarInfantil(bool infantil)
        {
            odontograma.Infantil = infantil;
            foreach (var (b, ativo) in new[] { (btnPermanentes, !infantil), (btnDeciduos, infantil) })
            {
                b.BackColor = ativo ? Tema.Verde : Color.White;
                b.ForeColor = ativo ? Color.White : Tema.Verde;
            }
            editor.Visible = false;
            lblDica.Visible = true;
        }

        protected override void Carregar()
        {
            // Na primeira vez, crianças pequenas já abrem nos dentes de leite.
            if (!tipoDefinido)
            {
                tipoDefinido = true;
                int idade = Tema.Idade(Db.Escalar("SELECT DataNascimento FROM Pacientes WHERE Id = $p;", "$p", PacienteId));
                MostrarInfantil(idade >= 0 && idade < 6);
            }

            var dados = Db.Tabela("SELECT Dente, Situacao FROM Odontograma WHERE PacienteId = $p;", "$p", PacienteId);
            odontograma.Definir(dados.AsEnumerable().ToDictionary(
                r => Convert.ToInt32(r["Dente"]), r => r.Field<string>("Situacao") ?? "Hígido"));

            var profs = Db.Tabela("SELECT Id, Nome FROM Profissionais WHERE Ativo = 1 AND Funcao = 'Dentista' ORDER BY Nome;");
            DataRow vazio = profs.NewRow();
            vazio["Id"] = 0m;
            vazio["Nome"] = "—";
            profs.Rows.InsertAt(vazio, 0);
            cboProfissional.DataSource = profs;
            cboProfissional.DisplayMember = "Nome";
            cboProfissional.ValueMember = "Id";

            if (odontograma.Selecionado > 0) Selecionar(odontograma.Selecionado);
        }

        private void Selecionar(int dente)
        {
            lblDica.Visible = false;
            editor.Visible = true;
            lblDente.Text = "Dente " + dente;

            var t = Db.Tabela("SELECT * FROM Odontograma WHERE PacienteId = $p AND Dente = $d;", "$p", PacienteId, "$d", dente);
            if (t.Rows.Count == 0)
            {
                cboSituacao.SelectedItem = "Hígido";
                cboProfissional.SelectedIndex = cboProfissional.Items.Count > 0 ? 0 : -1;
                dtpData.Value = DateTime.Today;
                txtObs.Clear();
                return;
            }
            DataRow r = t.Rows[0];
            cboSituacao.SelectedItem = r["Situacao"] as string ?? "Hígido";
            if (r["ProfissionalId"] != DBNull.Value) cboProfissional.SelectedValue = Convert.ToDecimal(r["ProfissionalId"]);
            else cboProfissional.SelectedIndex = 0;
            dtpData.Value = Tema.DataIso(r["Data"]) ?? DateTime.Today;
            txtObs.Text = r["Observacoes"] as string ?? "";
        }

        private void Salvar()
        {
            int dente = odontograma.Selecionado;
            if (dente == 0) return;
            string situacao = cboSituacao.SelectedItem as string ?? "Hígido";

            try
            {
                if (situacao == "Hígido" && txtObs.Text.Trim() == "")
                {
                    Db.Executar("DELETE FROM Odontograma WHERE PacienteId = $p AND Dente = $d;", "$p", PacienteId, "$d", dente);
                }
                else
                {
                    Db.Executar(@"
                        INSERT INTO Odontograma (PacienteId, Dente, Situacao, ProfissionalId, Data, Observacoes)
                        VALUES ($p, $d, $s, $pr, $dt, $o)
                        ON CONFLICT (PacienteId, Dente) DO UPDATE SET
                            Situacao = excluded.Situacao, ProfissionalId = excluded.ProfissionalId,
                            Data = excluded.Data, Observacoes = excluded.Observacoes;",
                        "$p", PacienteId, "$d", dente, "$s", situacao,
                        "$pr", Db.Nulo(DialogoCadastro.IdSelecionado(cboProfissional)),
                        "$dt", Db.Data(dtpData.Value), "$o", Db.Nulo(txtObs.Text));
                }

                var atual = new Dictionary<int, string>();
                foreach (int n in OdontogramaControle.Superior.Concat(OdontogramaControle.Inferior)
                             .Concat(OdontogramaControle.SuperiorInfantil).Concat(OdontogramaControle.InferiorInfantil))
                    if (odontograma.SituacaoDe(n) != "Hígido") atual[n] = odontograma.SituacaoDe(n);
                if (situacao == "Hígido") atual.Remove(dente); else atual[dente] = situacao;
                odontograma.Definir(atual);
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível salvar o dente.", ex);
            }
        }

        /// <summary>Cria um item no plano de tratamento a partir da situação do dente.</summary>
        private void AdicionarAoPlano()
        {
            int dente = odontograma.Selecionado;
            if (dente == 0 || Dono == null) return;

            string situacao = cboSituacao.SelectedItem as string ?? "";
            string procedimento = situacao switch
            {
                "Cárie" or "Fratura" => "Restauração",
                "Extração indicada" => "Extração",
                "Canal" => "Canal",
                "Coroa" => "Coroa",
                "Implante" or "Ausente" => "Implante",
                "Prótese" => "Prótese",
                _ => "Avaliação"
            };

            if (AbaTratamentos.EditarItem(Dono, PacienteId, 0, procedimento, dente.ToString(),
                    DialogoCadastro.IdSelecionado(cboProfissional)))
            {
                Notificar();
                Tema.Info("Procedimento adicionado ao plano de tratamento.");
            }
        }
    }
}
