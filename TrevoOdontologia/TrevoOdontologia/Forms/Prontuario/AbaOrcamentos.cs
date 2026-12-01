using System;
using System.Data;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;
using TrevoOdontologia.Services;

namespace TrevoOdontologia.Forms.Prontuario
{
    /// <summary>Orçamentos do paciente: criar, aprovar (gera as parcelas), recusar e imprimir.</summary>
    public class AbaOrcamentos : AbaPaciente
    {
        public override string Titulo => "Orçamentos";

        private readonly DataGridView grade;

        public AbaOrcamentos()
        {
            var barra = BarraBotoes(this);
            Botao(barra, "+  Novo orçamento", true, () => Editar(0));
            Botao(barra, "Editar", false, () => ComOrcamento(Editar));
            Botao(barra, "✔  Aprovar", false, () => ComOrcamento(Aprovar));
            Botao(barra, "Recusar", false, () => ComOrcamento(Recusar));
            Botao(barra, "Imprimir (PDF)", false, () => ComOrcamento(Imprimir));
            Botao(barra, "Desfazer aprovação", false, () => ComOrcamento(DesfazerAprovacao));
            Botao(barra, "Excluir", false, () => ComOrcamento(Excluir));

            grade = Grade(this);
            grade.CellPainting += (_, e) => Tema.PintarStatus(grade, e, "Situacao");
            grade.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Editar(IdSelecionado(grade)); };
        }

        private void ComOrcamento(Action<int> acao)
        {
            int id = IdSelecionado(grade);
            if (id == 0) Tema.Aviso("Selecione um orçamento na tabela.");
            else acao(id);
        }

        protected override void Carregar()
        {
            DataTable t = Db.Tabela(@"
                SELECT O.Id, O.Data, O.Validade, O.Total, O.Entrada, O.Parcelas, O.PrimeiroVencimento,
                       COALESCE(O.FormaPagamento, '') AS Forma, O.Status,
                       (SELECT COUNT(*) FROM OrcamentoItens I WHERE I.OrcamentoId = O.Id) AS Itens,
                       COALESCE(Pr.Nome, '') AS Profissional
                FROM Orcamentos O LEFT JOIN Profissionais Pr ON Pr.Id = O.ProfissionalId
                WHERE O.PacienteId = $p ORDER BY O.Id DESC;", "$p", PacienteId);

            t.Columns.Add("Numero", typeof(string));
            t.Columns.Add("DataBr", typeof(string));
            t.Columns.Add("ValidadeBr", typeof(string));
            t.Columns.Add("Pagamento", typeof(string));
            t.Columns.Add("Situacao", typeof(string));
            foreach (DataRow r in t.Rows)
            {
                r["Numero"] = "#" + r["Id"];
                r["DataBr"] = Tema.DataBr(r["Data"]);
                r["ValidadeBr"] = Tema.DataBr(r["Validade"]);
                decimal total = Convert.ToDecimal(r["Total"]), entrada = Convert.ToDecimal(r["Entrada"]);
                int parcelas = Convert.ToInt32(r["Parcelas"]);
                r["Pagamento"] = (entrada > 0 ? $"Entrada {Tema.Moeda(entrada)} + " : "") +
                                 (parcelas > 1 ? $"{parcelas}x {Tema.Moeda(Math.Round((total - entrada) / parcelas, 2))}" : (entrada > 0 ? "1x" : "À vista")) +
                                 (r["Forma"] is string f && f != "" ? $" · {f}" : "");
                string status = (string)r["Status"];
                bool vencido = status == "Em aberto" && (Tema.DataIso(r["Validade"]) ?? DateTime.MaxValue) < DateTime.Today;
                r["Situacao"] = vencido ? "Vencido" : status;
            }
            grade.DataSource = t;
            Tema.Colunas(grade, ("Numero", "Nº"), ("DataBr", "Data"), ("Itens", "Itens"), ("Total", "Total"),
                ("Pagamento", "Pagamento"), ("Profissional", "Profissional"), ("ValidadeBr", "Validade"), ("Situacao", "Status"));
            grade.Columns["Total"]!.DefaultCellStyle.Format = "C2";
            grade.Columns["Total"]!.DefaultCellStyle.FormatProvider = Tema.Br;
            grade.Columns["Numero"]!.FillWeight = 40;
            grade.Columns["Itens"]!.FillWeight = 40;
            grade.Columns["Pagamento"]!.FillWeight = 220;
            grade.ClearSelection();
        }

        private static string Status(int id) => Convert.ToString(Db.Escalar("SELECT Status FROM Orcamentos WHERE Id = $id;", "$id", id)) ?? "";

        private void Atualizado()
        {
            Recarregar();
            Notificar();
        }

        private void Editar(int id)
        {
            if (Dono == null) return;
            if (id > 0 && Status(id) != "Em aberto")
            {
                Tema.Aviso("Só é possível editar orçamentos em aberto. Para mudar um aprovado, desfaça a aprovação primeiro.");
                return;
            }
            using var f = new FrmOrcamento(PacienteId, id);
            if (f.ShowDialog(Dono) != DialogResult.OK) return;
            Atualizado();
            if (id == 0 && Tema.Confirmar("Orçamento salvo. Deseja gerar o PDF para imprimir agora?"))
                Imprimir(f.OrcamentoSalvo);
        }

        /// <summary>Aprova e gera a entrada e as parcelas no Financeiro.</summary>
        private void Aprovar(int id)
        {
            DataRow o = Db.Tabela("SELECT * FROM Orcamentos WHERE Id = $id;", "$id", id).Rows[0];
            if ((string)o["Status"] != "Em aberto")
            {
                Tema.Aviso("Este orçamento não está em aberto.");
                return;
            }

            decimal total = Convert.ToDecimal(o["Total"]), entrada = Convert.ToDecimal(o["Entrada"]);
            int parcelas = Convert.ToInt32(o["Parcelas"]);
            string forma = o["FormaPagamento"] as string ?? "";
            DateTime primeiro = Tema.DataIso(o["PrimeiroVencimento"]) ?? DateTime.Today;
            string condicoes = Impressao.DescreverPagamento(total, entrada, parcelas, forma, primeiro);

            if (!Tema.Confirmar($"Aprovar o orçamento #{id} de {Tema.Moeda(total)}?\n\n{condicoes}\n\n" +
                                "As cobranças serão lançadas no Financeiro (A receber)."))
                return;

            bool entradaPaga = entrada > 0 && Tema.Confirmar($"A entrada de {Tema.Moeda(entrada)} já foi paga agora?");

            try
            {
                using var conexao = Database.ObterConexao();
                conexao.Open();
                using var transacao = conexao.BeginTransaction();

                void Lancar(string descricao, decimal valor, DateTime vencimento, bool pago)
                {
                    using var cmd = conexao.CreateCommand();
                    cmd.Transaction = transacao;
                    cmd.CommandText = @"INSERT INTO Lancamentos (Tipo, Descricao, PacienteId, Categoria, Valor, Vencimento, Status,
                                            FormaPagamento, DataPagamento, OrcamentoId)
                                        VALUES ('Receita', $d, $p, 'Tratamento', $v, $venc, $s, $f, $dp, $o);";
                    cmd.Parameters.AddWithValue("$d", descricao);
                    cmd.Parameters.AddWithValue("$p", PacienteId);
                    cmd.Parameters.AddWithValue("$v", (double)valor);
                    cmd.Parameters.AddWithValue("$venc", Db.Data(vencimento));
                    cmd.Parameters.AddWithValue("$s", pago ? "Pago" : "Pendente");
                    cmd.Parameters.AddWithValue("$f", forma != "" ? (object)forma : DBNull.Value);
                    cmd.Parameters.AddWithValue("$dp", pago ? (object)Db.Data(DateTime.Today) : DBNull.Value);
                    cmd.Parameters.AddWithValue("$o", id);
                    cmd.ExecuteNonQuery();
                }

                if (entrada > 0) Lancar($"Orçamento #{id} - entrada", entrada, DateTime.Today, entradaPaga);

                decimal restante = total - entrada;
                if (restante > 0)
                {
                    decimal parcela = Math.Round(restante / parcelas, 2);
                    for (int i = 1; i <= parcelas; i++)
                    {
                        // A última parcela absorve os centavos do arredondamento.
                        decimal valor = i == parcelas ? restante - parcela * (parcelas - 1) : parcela;
                        string descricao = parcelas == 1 ? $"Orçamento #{id}" : $"Orçamento #{id} - parcela {i}/{parcelas}";
                        Lancar(descricao, valor, primeiro.AddMonths(i - 1), false);
                    }
                }

                using (var cmd = conexao.CreateCommand())
                {
                    cmd.Transaction = transacao;
                    cmd.CommandText = "UPDATE Orcamentos SET Status = 'Aprovado', AprovadoEm = $d WHERE Id = $id;";
                    cmd.Parameters.AddWithValue("$d", Db.Data(DateTime.Today));
                    cmd.Parameters.AddWithValue("$id", id);
                    cmd.ExecuteNonQuery();
                }
                transacao.Commit();

                Atualizado();
                Tema.Info("Orçamento aprovado. As cobranças estão no Financeiro e na aba Financeiro do paciente.");
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível aprovar o orçamento.", ex);
            }
        }

        private void Recusar(int id)
        {
            if (Status(id) != "Em aberto")
            {
                Tema.Aviso("Só orçamentos em aberto podem ser recusados.");
                return;
            }
            if (!Tema.Confirmar($"Marcar o orçamento #{id} como recusado pelo paciente?")) return;
            Db.Executar("UPDATE Orcamentos SET Status = 'Recusado' WHERE Id = $id;", "$id", id);
            Atualizado();
        }

        private void DesfazerAprovacao(int id)
        {
            if (Status(id) != "Aprovado")
            {
                Tema.Aviso("Este orçamento não está aprovado.");
                return;
            }
            if (Db.Numero("SELECT COUNT(*) FROM Lancamentos WHERE OrcamentoId = $id AND Status = 'Pago';", "$id", id) > 0)
            {
                Tema.Aviso("Já existem parcelas pagas deste orçamento. Desfaça as baixas no Financeiro antes.");
                return;
            }
            if (!Tema.Confirmar($"Desfazer a aprovação do orçamento #{id}? As cobranças pendentes dele serão removidas do Financeiro.")) return;
            Db.Executar("DELETE FROM Lancamentos WHERE OrcamentoId = $id; UPDATE Orcamentos SET Status = 'Em aberto', AprovadoEm = NULL WHERE Id = $id;", "$id", id);
            Atualizado();
        }

        private void Excluir(int id)
        {
            if (Status(id) == "Aprovado")
            {
                Tema.Aviso("Orçamentos aprovados não podem ser excluídos. Desfaça a aprovação primeiro.");
                return;
            }
            if (!Tema.Confirmar($"Excluir o orçamento #{id}?")) return;
            Db.Executar("DELETE FROM OrcamentoItens WHERE OrcamentoId = $id; DELETE FROM Orcamentos WHERE Id = $id;", "$id", id);
            Atualizado();
        }

        private void Imprimir(int id)
        {
            try
            {
                Impressao.GuardarEAbrir(PacienteId, $"Orçamento nº {id}", "Contratos", Impressao.Orcamento(id));
                Notificar();
            }
            catch (Exception ex)
            {
                Tema.Erro("Não foi possível gerar o PDF do orçamento.", ex);
            }
        }
    }
}
