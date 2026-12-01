using System.Windows.Forms;

namespace TrevoOdontologia.Forms
{
    public class FrmComunicacao : FrmTelaTrevoBase
    {
        public FrmComunicacao() : base("Comunicação", "Central de comunicação e acompanhamento de mensagens.")
        {
            AdicionarIndicador("Mensagens enviadas", "0");
            AdicionarIndicador("Aguardando resposta", "0");
            AdicionarIndicador("Modelos disponíveis", "0");
            DefinirColunas("Contato", "Canal", "Assunto", "Último envio", "Status");
            Linha("Integração WhatsApp pendente", "—", "—", "—", "—");
        }
    }
}
