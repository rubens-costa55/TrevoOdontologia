using System.Windows.Forms;

namespace TrevoOdontologia.Forms
{
    public class FrmRelatorios : FrmTelaTrevoBase
    {
        public FrmRelatorios() : base("Relatórios", "Indicadores e relatórios gerenciais da clínica.")
        {
            AdicionarIndicador("Relatórios disponíveis", "0");
            AdicionarIndicador("Período selecionado", "Este mês");
            AdicionarIndicador("Exportações", "0");
            DefinirColunas("Relatório", "Categoria", "Período", "Última geração", "Status");
            Linha("Agendamentos", "Operacional", "Este mês", "—", "Disponível após integração");
        }
    }
}
