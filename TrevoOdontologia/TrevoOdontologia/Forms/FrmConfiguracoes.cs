using System.Windows.Forms;

namespace TrevoOdontologia.Forms
{
    public class FrmConfiguracoes : FrmTelaTrevoBase
    {
        public FrmConfiguracoes() : base("Configurações", "Preferências gerais e parâmetros do sistema.")
        {
            AdicionarIndicador("Dados da clínica", "Pendente");
            AdicionarIndicador("Preferências", "Padrão");
            AdicionarIndicador("Integrações", "Pendente");
            DefinirColunas("Configuração", "Descrição", "Valor atual", "Status");
            Linha("Dados da clínica", "Identificação e contato", "—", "A configurar");
            Linha("Preferências", "Aparência e notificações", "Padrão", "Padrão");
            Linha("Integrações", "Serviços externos", "—", "Pendente");
        }
    }
}
