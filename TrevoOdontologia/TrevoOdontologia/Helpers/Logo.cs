using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace TrevoOdontologia.Helpers
{
    /// <summary>
    /// Versões da logo geradas a partir do próprio Assets\TrevoLogo.jpeg,
    /// para o desenho e o letreiro serem sempre os da marca original.
    /// A imagem tem três faixas: o trevo, o nome TREVO e "ODONTOLOGIA ESPECIALIZADA".
    /// </summary>
    public static class Logo
    {
        private static Bitmap? original;
        private static List<(int inicio, int fim)>? faixas;
        private static Bitmap? completa, trevoBranco, marcaBranca, trevoColorido;
        private static Icon? icone;

        /// <summary>Logo inteira com as cores originais, recortada e com fundo branco.</summary>
        public static Image? Completa() => completa ??= Gerar(0, int.MaxValue, branca: false);

        /// <summary>Só o trevo, em branco com fundo transparente (para fundos verdes).</summary>
        public static Image? TrevoBranco() => trevoBranco ??= Gerar(0, 0, branca: true);

        /// <summary>Só o trevo, nas cores originais e com fundo transparente (ícone).</summary>
        public static Image? TrevoColorido() => trevoColorido ??= Gerar(0, 0, branca: false, transparente: true);

        /// <summary>Ícone do programa (o mesmo do .exe, gerado a partir do trevo).</summary>
        public static Icon? Icone()
        {
            if (icone != null) return icone;
            try { return icone = Environment.ProcessPath is { } exe ? Icon.ExtractAssociatedIcon(exe) : null; }
            catch { return null; }
        }

        /// <summary>Trevo + letreiro TREVO, em branco com fundo transparente.</summary>
        public static Image? MarcaBranca() => marcaBranca ??= Gerar(0, 1, branca: true);

        private static Bitmap? Carregar()
        {
            if (original != null) return original;
            // A logo vai embutida no próprio .exe (recurso), sem depender de arquivo ao lado.
            using Stream? fluxo = typeof(Logo).Assembly.GetManifestResourceStream("TrevoOdontologia.Assets.TrevoLogo.jpeg");
            if (fluxo == null) return null;
            try
            {
                using var arquivo = new Bitmap(fluxo);
                original = arquivo.Clone(new Rectangle(0, 0, arquivo.Width, arquivo.Height), PixelFormat.Format32bppArgb);
                return original;
            }
            catch
            {
                return null;
            }
        }

        private static byte[] Pixels(Bitmap bmp, out int stride)
        {
            var dados = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            stride = dados.Stride;
            byte[] px = new byte[stride * bmp.Height];
            Marshal.Copy(dados.Scan0, px, 0, px.Length);
            bmp.UnlockBits(dados);
            return px;
        }

        private static int Luminancia(byte[] px, int i) => (px[i] * 114 + px[i + 1] * 587 + px[i + 2] * 299) / 1000;

        /// <summary>Faixas horizontais com desenho, separadas por linhas em branco.</summary>
        private static List<(int, int)> Faixas(Bitmap bmp, byte[] px, int stride)
        {
            if (faixas != null) return faixas;
            var lista = new List<(int inicio, int fim)>();
            int inicio = -1, vazias = 0;
            for (int y = 0; y < bmp.Height; y++)
            {
                bool temTinta = false;
                for (int x = 0; x < bmp.Width && !temTinta; x++)
                    temTinta = Luminancia(px, y * stride + x * 4) < 200;

                if (temTinta)
                {
                    if (inicio < 0) inicio = y;
                    vazias = 0;
                }
                else if (inicio >= 0 && ++vazias > 6)
                {
                    lista.Add((inicio, y - vazias));
                    inicio = -1;
                }
            }
            if (inicio >= 0) lista.Add((inicio, bmp.Height - 1));
            // Ignora ruídos de poucas linhas.
            lista.RemoveAll(f => f.fim - f.inicio < 8);
            return faixas = lista;
        }

        /// <summary>Recorta as faixas [primeira..ultima] da imagem.</summary>
        private static Bitmap? Gerar(int primeira, int ultima, bool branca, bool transparente = false)
        {
            Bitmap? bmp = Carregar();
            if (bmp == null) return null;

            byte[] px = Pixels(bmp, out int stride);
            var lista = Faixas(bmp, px, stride);
            if (lista.Count == 0) return null;
            ultima = Math.Min(ultima, lista.Count - 1);
            int topo = lista[primeira].Item1, base_ = lista[ultima].Item2;

            // Limites horizontais do desenho nessas faixas.
            int esquerda = bmp.Width, direita = 0;
            for (int y = topo; y <= base_; y++)
                for (int x = 0; x < bmp.Width; x++)
                    if (Luminancia(px, y * stride + x * 4) < 200)
                    {
                        if (x < esquerda) esquerda = x;
                        if (x > direita) direita = x;
                    }

            int margem = branca || transparente ? 2 : 24;
            var area = Rectangle.Intersect(
                new Rectangle(esquerda - margem, topo - margem, direita - esquerda + 1 + 2 * margem, base_ - topo + 1 + 2 * margem),
                new Rectangle(0, 0, bmp.Width, bmp.Height));

            var resultado = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppArgb);
            var destino = resultado.LockBits(new Rectangle(0, 0, area.Width, area.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            byte[] saida = new byte[destino.Stride * area.Height];

            for (int y = 0; y < area.Height; y++)
            {
                for (int x = 0; x < area.Width; x++)
                {
                    int i = (y + area.Y) * stride + (x + area.X) * 4;
                    int o = y * destino.Stride + x * 4;
                    int lum = Luminancia(px, i);

                    if (branca)
                    {
                        // Quanto mais escuro o traço, mais opaco o branco.
                        saida[o] = saida[o + 1] = saida[o + 2] = 255;
                        saida[o + 3] = (byte)Math.Clamp((238 - lum) * 4, 0, 255);
                    }
                    else if (transparente)
                    {
                        // Cor original; o fundo branco vira transparência.
                        saida[o] = px[i];
                        saida[o + 1] = px[i + 1];
                        saida[o + 2] = px[i + 2];
                        saida[o + 3] = (byte)Math.Clamp((238 - lum) * 4, 0, 255);
                    }
                    else
                    {
                        // Fundo quase branco vira branco puro (some o quadrado cinza do JPEG).
                        bool fundo = lum > 236;
                        saida[o] = fundo ? (byte)255 : px[i];
                        saida[o + 1] = fundo ? (byte)255 : px[i + 1];
                        saida[o + 2] = fundo ? (byte)255 : px[i + 2];
                        saida[o + 3] = 255;
                    }
                }
            }

            Marshal.Copy(saida, 0, destino.Scan0, saida.Length);
            resultado.UnlockBits(destino);
            return resultado;
        }
    }
}
