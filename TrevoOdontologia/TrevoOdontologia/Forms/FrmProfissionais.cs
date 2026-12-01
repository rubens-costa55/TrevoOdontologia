using System.Windows.Forms;

namespace TrevoOdontologia.Forms
{
    public class FrmProfissionais : FrmTelaTrevoBase
    {
        public FrmProfissionais() : base("Profissionais", "Cadastro e organização da equipe clínica.")
        {
            AdicionarIndicador("Profissionais ativos", "0");
            AdicionarIndicador("Especialidades", "0");
            AdicionarIndicador("Agendas vinculadas", "0");
            DefinirColunas("Nome", "Especialidade", "Telefone", "E-mail", "Status");
            Linha("Nenhum profissional cadastrado", "—", "—", "—", "—");
        }
    }
}
