using System;
using System.Data;
using System.Windows.Forms;
using TrevoOdontologia.Data;
using TrevoOdontologia.Helpers;

namespace TrevoOdontologia.Forms.Prontuario
{
    public class AbaFinanceiroPaciente : AbaPaciente
    {
        public override string Titulo => "Financeiro";

        private readonly DataGridView grade;
        private readonly Label lblTotais;

        public AbaFinanceiroPaciente()
        {
            var barra = BarraBotoes(this);
            Botao(barra, "+  Nova cobrança", true, () =>
            {
                if (Dono != null && Financas.EditarLancamento(Dono, 0, "Receita", PacienteId)) Atualizado();
            });
            Botao(barra, "✔  Registrar recebimento", false, () => ComItem(id => { if (Financas.RegistrarPagamento(Dono!, id)) Atualizado(); }));
            Botao(barra, "Editar", false, () => ComItem(id => { if (Financas.EditarLancamento(Dono!, id)) Atualizado(); }));
            Botao(barra, "Recibo (PDF)", false, () => ComItem(id => { DocumentosClinicos.Recibo(id); Notificar(); }));
            Botao(barra, "Desfazer baixa", false, () => ComItem(id => { if (Financas.Estornar(id)) Atualizado(); }));

            lblTotais = Rodape(this);
            grade = Grade(this);
            grade.CellPainting += (_, e) => Tema.PintarStatus(grade, e, "Situacao");
            grade.CellDoubleClick += (_, e) =>
            {
                if (e.RowIndex >= 0 && Financas.EditarLancamento(Dono!, IdSelecionado(grade))) Atualizado();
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
            if (id == 0) Tema.Aviso("Selecione um lançamento na tabela.");
            else acao(id);
        }

        protected override void Carregar()
        {
            DataTable t = Db.Tabela(@"
                SELECT Id, Tipo, Descricao, Valor, Vencimento, DataPagamento, COALESCE(FormaPagamento, '') AS Forma, Status
                FROM Lancamentos WHERE PacienteId = $p AND Tipo = 'Receita'
                ORDER BY CASE Status WHEN 'Pendente' THEN 0 ELSE 1 END, Vencimento DESC;", "$p", PacienteId);
            t.Columns.Add("VencimentoBr", typeof(string));
            t.Columns.Add("PagamentoBr", typeof(string));
            t.Columns.Add("Situacao", typeof(string));

            decimal pago = 0, aberto = 0, atrasado = 0;
            foreach (DataRow r in t.Rows)
            {
                r["VencimentoBr"] = Tema.DataBr(r["Vencimento"]);
                r["PagamentoBr"] = Tema.DataBr(r["DataPagamento"]);
                string situacao = Financas.StatusExibicao("Receita", r["Status"], r["Vencimento"]);
                r["Situacao"] = situacao;
                decimal valor = Convert.ToDecimal(r["Valor"]);
                if (situacao == "Pago") pago += valor;
                else { aberto += valor; if (situacao == "Em atraso") atrasado += valor; }
            }

            grade.DataSource = t;
            Tema.Colunas(grade, ("Descricao", "Descrição"), ("VencimentoBr", "Vencimento"), ("Valor", "Valor"),
                ("Forma", "Forma de pagamento"), ("PagamentoBr", "Pago em"), ("Situacao", "Status"));
            grade.Columns["Valor"]!.DefaultCellStyle.Format = "C2";
            grade.Columns["Valor"]!.DefaultCellStyle.FormatProvider = Tema.Br;
            grade.ClearSelection();

            lblTotais.Text = $"Recebido: {Tema.Moeda(pago)}     ·     Em aberto: {Tema.Moeda(aberto)}" +
                             (atrasado > 0 ? $"     ·     Em atraso: {Tema.Moeda(atrasado)}" : "");
        }
    }
}
