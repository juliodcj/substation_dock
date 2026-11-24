// Ícone .ico do executável desenhado a partir do logo do catálogo: quadrado arredondado na cor do cabeçalho do
// Grafite com o desenho em branco. Tamanhos 16 a 64 em DIB de 32 bits e 256 em PNG.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

static class IconeArquivo
{
    static readonly int[] Tamanhos = { 16, 20, 24, 32, 40, 48, 64, 256 };

    static Bitmap Desenhar(string logo, int lado)
    {
        Bitmap b = new Bitmap(lado, lado, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            float m = lado <= 20 ? 0 : lado / 32f;
            RectangleF r = new RectangleF(m, m, lado - 2 * m, lado - 2 * m);
            using (GraphicsPath p = Tema.Arredondado(r, r.Width * 6f / 36f))
            using (SolidBrush f = new SolidBrush(Color.FromArgb(0x22, 0x2b, 0x3a))) g.FillPath(f, p);
            float ic = r.Width * 22f / 36f;
            float traco = lado <= 24 ? 2.0f : 1.6f;
            Icones.Desenhar(g, logo, new RectangleF(r.X + (r.Width - ic) / 2, r.Y + (r.Height - ic) / 2, ic, ic), Color.White, traco);
        }
        return b;
    }

    static byte[] Dib(Bitmap b)
    {
        int n = b.Width;
        using (MemoryStream s = new MemoryStream())
        using (BinaryWriter w = new BinaryWriter(s))
        {
            w.Write(40); w.Write(n); w.Write(n * 2); w.Write((short)1); w.Write((short)32);
            w.Write(0); w.Write(0); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
            for (int y = n - 1; y >= 0; y--)
                for (int x = 0; x < n; x++)
                {
                    Color c = b.GetPixel(x, y);
                    w.Write(c.B); w.Write(c.G); w.Write(c.R); w.Write(c.A);
                }
            int linha = ((n + 31) / 32) * 4;
            for (int y = n - 1; y >= 0; y--)
            {
                byte[] mascara = new byte[linha];
                for (int x = 0; x < n; x++) if (b.GetPixel(x, y).A == 0) mascara[x / 8] |= (byte)(0x80 >> (x % 8));
                w.Write(mascara);
            }
            return s.ToArray();
        }
    }

    public static void Gravar(string logo, string destino)
    {
        List<byte[]> imagens = new List<byte[]>();
        foreach (int t in Tamanhos)
            using (Bitmap b = Desenhar(logo, t))
            {
                if (t >= 256) using (MemoryStream s = new MemoryStream()) { b.Save(s, ImageFormat.Png); imagens.Add(s.ToArray()); }
                else imagens.Add(Dib(b));
            }
        Directory.CreateDirectory(Path.GetDirectoryName(destino));
        using (FileStream f = File.Create(destino))
        using (BinaryWriter w = new BinaryWriter(f))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)Tamanhos.Length);
            int pos = 6 + 16 * Tamanhos.Length;
            for (int i = 0; i < Tamanhos.Length; i++)
            {
                int t = Tamanhos[i];
                w.Write((byte)(t >= 256 ? 0 : t)); w.Write((byte)(t >= 256 ? 0 : t));
                w.Write((byte)0); w.Write((byte)0);
                w.Write((short)1); w.Write((short)32);
                w.Write(imagens[i].Length); w.Write(pos);
                pos += imagens[i].Length;
            }
            foreach (byte[] im in imagens) w.Write(im);
        }
    }
}
