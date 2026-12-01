using TrevoOdontologia.Data;

namespace TrevoOdontologia.Services
{
    /// <summary>Dados da clínica usados no cabeçalho dos documentos impressos.</summary>
    public static class Clinica
    {
        public static string Nome
        {
            get => Database.LerConfiguracao("ClinicaNome") is { Length: > 0 } n ? n : "Trevo Odontologia Especializada";
            set => Database.GravarConfiguracao("ClinicaNome", value);
        }

        public static string Cnpj { get => Ler("ClinicaCnpj"); set => Database.GravarConfiguracao("ClinicaCnpj", value); }
        public static string Endereco { get => Ler("ClinicaEndereco"); set => Database.GravarConfiguracao("ClinicaEndereco", value); }
        public static string Cidade { get => Ler("ClinicaCidade"); set => Database.GravarConfiguracao("ClinicaCidade", value); }
        public static string Telefone { get => Ler("ClinicaTelefone"); set => Database.GravarConfiguracao("ClinicaTelefone", value); }
        public static string Email { get => Ler("ClinicaEmail"); set => Database.GravarConfiguracao("ClinicaEmail", value); }

        /// <summary>Recurso opcional: bloqueio de horários na agenda (desligado por padrão).</summary>
        public static bool UsarBloqueios
        {
            get => Database.LerConfiguracao("AgendaBloqueios") == "1";
            set => Database.GravarConfiguracao("AgendaBloqueios", value ? "1" : "0");
        }

        private static string Ler(string chave) => Database.LerConfiguracao(chave) ?? "";
    }
}
