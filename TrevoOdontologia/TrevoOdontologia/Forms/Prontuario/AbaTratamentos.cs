using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms.Prontuario
{
    /// <summary>Plano de tratamento do paciente.</summary>
    public class AbaTratamentos : AbaPaciente
    {
        public static readonly string[] Status = { "Pendente", "Em andamento", "Realizado", "Cancelado" };

        public override string Titulo => "Tratamentos";

        private readonly DataGridView grade;
        private readonly Label lblTotais;

        public AbaTratamentos()
        {
            var barra = BarraBotoes(this);
            Botao(barra, "+  Adicionar procedimento", true, () => { if (Dono != null && EditarItem(Dono, PacienteId, 0)) Atualizado(); });
            Botao(barra, "Editar", false, () => ComItem(id => { if (EditarItem(Dono!, PacienteId, id)) Atualizado(); }));
            Botao(barra, "✔  Marcar como realizado", false, () => ComItem(MarcarRealizado));
            Botao(barra, "Remover", false, () => ComItem(Remover));

            lblTotais = Rodape(this);
            grade = Grade(this);
            grade.CellPainting += (_, e) => Tema.PintarStatus(grade, e, "Status");
            grade.CellDoubleClick += (_, e) =>
            {
                if (e.RowIndex >= 0 && EditarItem(Dono!, PacienteId, IdSelecionado(grade))) Atualizado();
            };
        }

        private void Atualizado()
        {
            Recarregar();
            Notificar();
        }

        private void ComItem(Action<int> acao)
        {
            int id = IdSelecionado(grade);
            if (id == 0) Tema.Aviso("Selecione um procedimento na tabela.");
            else acao(id);
        }

        protected override void Carregar()
        {
            DataTable t = Db.Tabela(@"
                SELECT T.Id, T.Procedimento, COALESCE(T.Dente, '—') AS Dente, T.Valor,
                       COALESCE(Pr.Nome, '—') AS Profissional, T.Status, T.CriadoEm, T.RealizadoEm,
                       (SELECT L.Status FROM Lancamentos L WHERE L.TratamentoItemId = T.Id LIMIT 1) AS Cobranca,
                       (SELECT O.Id FROM OrcamentoItens I JOIN Orcamentos O ON O.Id = I.OrcamentoId
                         WHERE I.TratamentoItemId = T.Id AND O.Status = 'Aprovado' LIMIT 1) AS Orcamento
                FROM TratamentoItens T
                LEFT JOIN Profissionais Pr ON Pr.Id = T.ProfissionalId
                WHERE T.PacienteId = $p
                ORDER BY CASE T.Status WHEN 'Em andamento' THEN 0 WHEN 'Pendente' THEN 1 WHEN 'Realizado' THEN 2 ELSE 3 END, T.Id;",
                "$p", PacienteId);

            t.Columns.Add("RealizadoBr", typeof(string));
            t.Columns.Add("Financeiro", typeof(string));
            foreach (DataRow r in t.Rows)
            {
                r["RealizadoBr"] = Tema.DataBr(r["RealizadoEm"]);
                r["Financeiro"] = r["Orcamento"] != DBNull.Value
                    ? $"Orçamento #{r["Orcamento"]}"
                    : r["Cobranca"] switch
                    {
                        "Pago" => "Pago",
                        "Pendente" => "A receber",
                        _ => ""
                    };
            }

            grade.DataSource = t;
            Tema.Colunas(grade, ("Procedimento", "Procedimento"), ("Dente", "Dente"), ("Valor", "Valor"),
                ("Profissional", "Profissional"), ("Status", "Status"), ("RealizadoBr", "Realizado em"), ("Financeiro", "Financeiro"));
            grade.Columns["Valor"]!.DefaultCellStyle.Format = "C2";
            grade.Columns["Valor"]!.DefaultCellStyle.FormatProvider = Tema.Br;
            grade.CellPainting -= PintarFinanceiro;
            grade.CellPainting += PintarFinanceiro;
            grade.ClearSelection();

            decimal total = 0, realizado = 0, pendente = 0;
            foreach (DataRow r in t.Rows)
            {
                string status = r.Field<string>("Status") ?? "";
                if (status == "Cancelado") continue;
                decimal valor = Convert.ToDecimal(r["Valor"]);
                total += valor;
                if (status == "Realizado") realizado += valor; else pendente += valor;
            }
            lblTotais.Text = $"Total do tratamento: {Tema.Moeda(total)}     ·     Realizado: {Tema.Moeda(realizado)}     ·     A realizar: {Tema.Moeda(pendente)}";
        }

        private void PintarFinanceiro(object? sender, DataGridViewCellPaintingEventArgs e) => Tema.PintarStatus(grade, e, "Financeiro");

        /// <summary>Janela de inclusão/edição de um item do plano. Usada também pelo odontograma.</summary>
        public static bool EditarItem(IWin32Window dono, int pacienteId, int id,
            string? procedimentoSugerido = null, string? dente = null, int profissionalId = 0)
        {
            DataRow? atual = id == 0 ? null : Db.Tabela("SELECT * FROM TratamentoItens WHERE Id = $id;", "$id", id).Rows[0];
            var catalogo = Db.Tabela("SELECT Nome, ValorPadrao FROM Procedimentos WHERE Ativo = 1 ORDER BY Nome;");
            object profAtual = atual?["ProfissionalId"] ?? (profissionalId > 0 ? profissionalId : DBNull.Value);
            var profs = Db.Tabela("SELECT Id, Nome FROM Profissionais WHERE (Ativo = 1 AND Funcao = 'Dentista') OR Id = $p ORDER BY Nome;",
                "$p", profAtual);

            string procAtual = atual?["Procedimento"] as string ?? procedimentoSugerido ?? "";
            decimal ValorPadrao(string nome) => catalogo.AsEnumerable()
                .Where(r => string.Equals(r.Field<string>("Nome"), nome, StringComparison.OrdinalIgnoreCase))
                .Select(r => Convert.ToDecimal(r["ValorPadrao"])).FirstOrDefault();

            using var d = new DialogoCadastro(id == 0 ? "Adicionar procedimento" : "Editar procedimento");
            var proc = d.Lista("Procedimento *", catalogo.AsEnumerable().Select(r => r.Field<string>("Nome")!), procAtual, editavel: true);
            var txtDente = d.Texto("Dente(s)", atual?["Dente"] as string ?? dente, 30);
            decimal valorInicial = atual != null ? Convert.ToDecimal(atual["Valor"]) : ValorPadrao(procAtual);
            var txtValor = d.Texto("Valor (R$) *", valorInicial.ToString("N2", Tema.Br), 15);
            var prof = d.ListaTabela("Profissional", profs, "Nome", "Id", profAtual, permitirVazio: true);
            var status = d.Lista("Status *", Status, atual?["Status"] as string ?? "Pendente");
            var obs = d.TextoLongo("Observações", atual?["Observacoes"] as string, 50);

            // Ao escolher um procedimento do catálogo, sugere o valor padrão.
            proc.SelectedIndexChanged += (_, _) => txtValor.Text = ValorPadrao(proc.Text).ToString("N2", Tema.Br);

            decimal valor = 0;
            d.Validar = () =>
            {
                if (proc.Text.Trim() == "") return "Informe o procedimento.";
                if (!Tema.LerMoeda(txtValor.Text, out valor)) return "Informe um valor válido, por exemplo 350,00.";
                return null;
            };
            if (d.ShowDialog(dono) != DialogResult.OK) return false;

            string novoStatus = status.Text;
            object realizadoEm = novoStatus == "Realizado"
                ? (atual?["RealizadoEm"] is string s && s != "" ? s : Db.Data(DateTime.Today))
                : DBNull.Value;
            object[] p =
            {
                "$p", pacienteId, "$proc", proc.Text.Trim(), "$d", Db.Nulo(txtDente.Text), "$v", valor,
                "$pr", Db.Nulo(DialogoCadastro.IdSelecionado(prof)), "$s", novoStatus, "$o", Db.Nulo(obs.Text),
                "$r", realizadoEm, "$id", id
            };
            if (id == 0)
                Db.Executar(@"INSERT INTO TratamentoItens (PacienteId, Procedimento, Dente, Valor, ProfissionalId, Status, Observacoes, RealizadoEm)
                              VALUES ($p, $proc, $d, $v, $pr, $s, $o, $r);", p);
            else
                Db.Executar(@"UPDATE TratamentoItens SET Procedimento = $proc, Dente = $d, Valor = $v, ProfissionalId = $pr,
                              Status = $s, Observacoes = $o, RealizadoEm = $r WHERE Id = $id;", p);
            return true;
        }

        private void MarcarRealizado(int id)
        {
            DataRow item = Db.Tabela("SELECT * FROM TratamentoItens WHERE Id = $id;", "$id", id).Rows[0];
            if (item["Status"] as string == "Realizado")
            {
                Tema.Info("Este procedimento já está como realizado.");
                return;
            }

            Db.Executar("UPDATE TratamentoItens SET Status = 'Realizado', RealizadoEm = $d WHERE Id = $id;",
                "$d", Db.Data(DateTime.Today), "$id", id);

            decimal valor = Convert.ToDecimal(item["Valor"]);
            // Já cobrado avulso ou dentro de um orçamento aprovado (as parcelas já estão no financeiro).
            bool jaCobrado = Db.Numero("SELECT COUNT(*) FROM Lancamentos WHERE TratamentoItemId = $id;", "$id", id) > 0 ||
                             Db.Numero(@"SELECT COUNT(*) FROM OrcamentoItens I JOIN Orcamentos O ON O.Id = I.OrcamentoId
                                         WHERE I.TratamentoItemId = $id AND O.Status = 'Aprovado';", "$id", id) > 0;
            if (!jaCobrado && valor > 0 &&
                Tema.Confirmar($"Lançar {Tema.Moeda(valor)} no financeiro como valor a receber deste paciente?"))
            {
                string dente = item["Dente"] as string ?? "";
                Db.Executar(@"INSERT INTO Lancamentos (Tipo, Descricao, PacienteId, Categoria, Valor, Vencimento, Status, TratamentoItemId)
                              VALUES ('Receita', $desc, $p, 'Tratamento', $v, $venc, 'Pendente', $id);",
                    "$desc", item["Procedimento"] + (dente != "" ? $" (dente {dente})" : ""),
                    "$p", PacienteId, "$v", valor, "$venc", Db.Data(DateTime.Today), "$id", id);
            }
            Atualizado();
        }

        private void Remover(int id)
        {
            if (Db.Numero("SELECT COUNT(*) FROM Lancamentos WHERE TratamentoItemId = $id;", "$id", id) > 0)
            {
                Tema.Aviso("Este procedimento já tem lançamento no financeiro. Altere o status para Cancelado em vez de remover.");
                return;
            }
            if (!Tema.Confirmar("Remover este procedimento do plano de tratamento?")) return;
            Db.Executar("DELETE FROM TratamentoItens WHERE Id = $id;", "$id", id);
            Atualizado();
        }
    }
}
