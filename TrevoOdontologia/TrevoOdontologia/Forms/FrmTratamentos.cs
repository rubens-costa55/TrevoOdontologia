using System.Windows.Forms;

namespace TrevoOdontologia.Forms
{
    public class FrmTratamentos : FrmTelaTrevoBase
    {
        public FrmTratamentos() : base("Tratamentos", "Catálogo de procedimentos, planos e acompanhamento clínico.")
        {
            AdicionarIndicador("Tratamentos cadastrados", "0");
            AdicionarIndicador("Em andamento", "0");
            AdicionarIndicador("Concluídos", "0");
            DefinirColunas("Tratamento", "Categoria", "Duração", "Valor", "Status");
            Linha("Exemplo de procedimento", "Clínico", "—", "—", "A configurar");
        }
    }
}
