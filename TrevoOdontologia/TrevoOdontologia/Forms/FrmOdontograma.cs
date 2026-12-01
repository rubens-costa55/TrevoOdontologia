using System.Windows.Forms;

namespace TrevoOdontologia.Forms
{
    public class FrmOdontograma : FrmTelaTrevoBase
    {
        public FrmOdontograma() : base("Odontograma", "Acompanhamento visual da condição odontológica por paciente.")
        {
            AdicionarIndicador("Pacientes avaliados", "0");
            AdicionarIndicador("Planos em andamento", "0");
            AdicionarIndicador("Registros recentes", "0");
            DefinirColunas("Paciente", "Dente", "Face", "Condição", "Data");
            Linha("Sem registros", "—", "—", "—", "—");
        }
    }
}
