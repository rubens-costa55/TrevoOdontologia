
using System;
using System.Security.Cryptography;

namespace TrevoOdontologia.Services
{
    public static class SegurancaSenha
    {
        private const int TamanhoSalt = 16;
        private const int TamanhoHash = 32;
        private const int Iteracoes = 600_000;

        public static (string Hash, string Salt) GerarHash(string senha)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(TamanhoSalt);

            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                senha,
                salt,
                Iteracoes,
                HashAlgorithmName.SHA256,
                TamanhoHash);

            return (
                Convert.ToBase64String(hash),
                Convert.ToBase64String(salt));
        }

        public static bool VerificarSenha(
            string senha,
            string hashArmazenado,
            string saltArmazenado)
        {
            try
            {
                byte[] hashOriginal =
                    Convert.FromBase64String(hashArmazenado);

                byte[] salt =
                    Convert.FromBase64String(saltArmazenado);

                byte[] hashCalculado = Rfc2898DeriveBytes.Pbkdf2(
                    senha,
                    salt,
                    Iteracoes,
                    HashAlgorithmName.SHA256,
                    hashOriginal.Length);

                return CryptographicOperations.FixedTimeEquals(
                    hashOriginal,
                    hashCalculado);
            }
            catch (FormatException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }
    }
}
