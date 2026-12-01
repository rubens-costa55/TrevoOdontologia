using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace TrevoOdontologia.Helpers
{
    /// <summary>
    /// Gera, a partir do TrevoLogo.jpeg, só o desenho do trevo em branco com
    /// fundo transparente, para usar sobre o verde do menu lateral.
    /// </summary>
    public static class Logo
    {
        private static Bitmap? trevoBranco;

        public static Image? TrevoBranco()
        {
            if (trevoBranco != null) return trevoBranco;

            string caminho = Path.Combine(AppContext.BaseDirectory, "Assets", "TrevoLogo.jpeg");
            if (!File.Exists(caminho)) return null;

            try
            {
                using var original = new Bitmap(caminho);
                using Bitmap origem = original.Clone(new Rectangle(0, 0, original.Width, original.Height), PixelFormat.Format32bppArgb);

                int largura = origem.Width;
                int altura = origem.Height / 2; // o trevo fica na metade de cima; o nome fica embaixo

                var dados = origem.LockBits(new Rectangle(0, 0, largura, altura), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                byte[] px = new byte[dados.Stride * altura];
                Marshal.Copy(dados.Scan0, px, 0, px.Length);
                int stride = dados.Stride;
                origem.UnlockBits(dados);

                // Intensidade do traço: quanto mais longe do branco, mais opaco.
                byte[] alfa = new byte[largura * altura];
                int minX = largura, minY = altura, maxX = -1, maxY = -1;
                for (int y = 0; y < altura; y++)
                {
                    for (int x = 0; x < largura; x++)
                    {
                        int i = y * stride + x * 4;
                        int lum = (px[i] * 114 + px[i + 1] * 587 + px[i + 2] * 299) / 1000;
                        int a = Math.Clamp((238 - lum) * 4, 0, 255);
                        alfa[y * largura + x] = (byte)a;
                        if (a > 60)
                        {
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                            if (y < minY) minY = y;
                            if (y > maxY) maxY = y;
                        }
                    }
                }

                if (maxX < 0) return null;

                int w = maxX - minX + 1, h = maxY - minY + 1;
                var resultado = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                var destino = resultado.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                byte[] saida = new byte[destino.Stride * h];
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int o = y * destino.Stride + x * 4;
                        saida[o] = saida[o + 1] = saida[o + 2] = 255;
                        saida[o + 3] = alfa[(y + minY) * largura + (x + minX)];
                    }
                }
                Marshal.Copy(saida, 0, destino.Scan0, saida.Length);
                resultado.UnlockBits(destino);

                trevoBranco = resultado;
                return trevoBranco;
            }
            catch
            {
                return null;
            }
        }
    }
}
