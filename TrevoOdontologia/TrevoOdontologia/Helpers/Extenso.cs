using System;
using System.Collections.Generic;

namespace TrevoOdontologia.Helpers
{
    /// <summary>Números e valores em reais por extenso (para recibos e atestados).</summary>
    public static class Extenso
    {
        private static readonly string[] Unidades =
        {
            "zero", "um", "dois", "três", "quatro", "cinco", "seis", "sete", "oito", "nove", "dez",
            "onze", "doze", "treze", "quatorze", "quinze", "dezesseis", "dezessete", "dezoito", "dezenove"
        };
        private static readonly string[] Dezenas = { "", "", "vinte", "trinta", "quarenta", "cinquenta", "sessenta", "setenta", "oitenta", "noventa" };
        private static readonly string[] Centenas = { "", "cento", "duzentos", "trezentos", "quatrocentos", "quinhentos", "seiscentos", "setecentos", "oitocentos", "novecentos" };

        /// <summary>Ex.: 1250 → "mil duzentos e cinquenta".</summary>
        public static string Numero(long n)
        {
            if (n == 0) return "zero";
            if (n < 0) return "menos " + Numero(-n);

            var partes = new List<string>();
            (long valor, string singular, string plural)[] escalas =
            {
                (1_000_000_000, "bilhão", "bilhões"), (1_000_000, "milhão", "milhões"), (1_000, "mil", "mil")
            };

            long resto = n;
            foreach (var (valor, singular, plural) in escalas)
            {
                long grupo = resto / valor;
                if (grupo == 0) continue;
                resto %= valor;
                partes.Add(valor == 1_000 && grupo == 1 ? "mil" : $"{Ate999((int)grupo)} {(grupo == 1 ? singular : plural)}");
            }
            if (resto > 0) partes.Add(Ate999((int)resto));

            // "e" antes do último grupo quando ele é < 100 ou uma centena exata (ex.: "mil e cem", "mil e vinte").
            if (partes.Count > 1 && (resto < 100 || resto % 100 == 0) && resto > 0)
                return string.Join(" ", partes.GetRange(0, partes.Count - 1)) + " e " + partes[^1];
            return string.Join(partes.Count > 1 && resto == 0 ? " e " : " ", partes);
        }

        private static string Ate999(int n)
        {
            if (n == 100) return "cem";
            var partes = new List<string>();
            if (n >= 100) { partes.Add(Centenas[n / 100]); n %= 100; }
            if (n >= 20) { partes.Add(Dezenas[n / 10]); n %= 10; }
            if (n > 0) partes.Add(Unidades[n]);
            return string.Join(" e ", partes);
        }

        /// <summary>Ex.: 1250.50 → "mil duzentos e cinquenta reais e cinquenta centavos".</summary>
        public static string Reais(decimal valor)
        {
            valor = Math.Round(Math.Abs(valor), 2);
            long inteiro = (long)Math.Floor(valor);
            int centavos = (int)((valor - inteiro) * 100);

            string texto = "";
            if (inteiro > 0)
            {
                bool milhaoExato = inteiro % 1_000_000 == 0;
                texto = Numero(inteiro) + (milhaoExato ? " de reais" : inteiro == 1 ? " real" : " reais");
            }
            if (centavos > 0)
                texto += (texto != "" ? " e " : "") + Numero(centavos) + (centavos == 1 ? " centavo" : " centavos");
            return texto == "" ? "zero real" : texto;
        }
    }
}
