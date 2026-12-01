using System.Windows.Forms;

namespace TrevoOdontologia.Forms
{
    public class FrmDocumentos : FrmTelaTrevoBase
    {
        public FrmDocumentos() : base("Documentos", "Organização de documentos, termos e arquivos dos pacientes.")
        {
            AdicionarIndicador("Documentos", "0");
            AdicionarIndicador("Termos pendentes", "0");
            AdicionarIndicador("Atualizados no mês", "0");
            DefinirColunas("Documento", "Paciente", "Categoria", "Data", "Status");
            Linha("Nenhum documento cadastrado", "—", "—", "—", "—");
        }
    }
}
