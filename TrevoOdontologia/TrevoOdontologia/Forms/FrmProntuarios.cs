using System.Windows.Forms;

namespace TrevoOdontologia.Forms
{
    public class FrmProntuarios : FrmTelaTrevoBase
    {
        public FrmProntuarios() : base("Prontuários", "Histórico clínico, evoluções e documentos vinculados aos pacientes.")
        {
            AdicionarIndicador("Prontuários ativos", "0");
            AdicionarIndicador("Evoluções no mês", "0");
            AdicionarIndicador("Pendências", "0");
            DefinirColunas("Paciente", "Data", "Profissional", "Tipo de registro", "Status");
            Linha("Exemplo de registro", "—", "—", "Anamnese", "Aguardando integração");
        }
    }
}
