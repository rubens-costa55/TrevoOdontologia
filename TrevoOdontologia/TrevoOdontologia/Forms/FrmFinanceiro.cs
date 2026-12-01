using System.Windows.Forms;

namespace TrevoOdontologia.Forms
{
    public class FrmFinanceiro : FrmTelaTrevoBase
    {
        public FrmFinanceiro() : base("Financeiro", "Contas a receber, pagamentos e visão financeira da clínica.")
        {
            AdicionarIndicador("Receitas do mês", "R$ 0,00");
            AdicionarIndicador("Despesas do mês", "R$ 0,00");
            AdicionarIndicador("Saldo", "R$ 0,00");
            DefinirColunas("Data", "Descrição", "Paciente/Fornecedor", "Tipo", "Valor", "Status");
            Linha("Sem lançamentos", "—", "—", "—", "—", "—");
        }
    }
}
