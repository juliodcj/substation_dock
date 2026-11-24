// Tema do Grafite (../manual/design-system e design/temas.css): cores, fontes, medidas e desenho comum.
// Nenhum componente escreve cor ou tamanho direto: tudo sai daqui. Quatro temas claros, trocados em Menu ☰ ▸ Tema.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

static class Tema
{
    static Color H(int rgb) { return Color.FromArgb((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }

    public static Color Fundo, Superficie, Superficie2, Realce, Borda, BordaForte;
    public static Color Texto1, Texto2, Texto3, Texto4;
    public static Color Acento, AcentoHover, AcentoFundo;
    public static Color Ok, OkFundo, Alerta, AlertaFundo, Erro, ErroFundo;
    public static Color Cab, CabBorda, CabBordaForte, CabRealce, CabTexto1, CabTexto2, CabTexto3, CabTexto4;
    public static Color CabMarca, CabSobreMarca, CabErro;

    public static readonly string[][] Temas = {
        new[] { "grafite", "Grafite" }, new[] { "cobalto", "Cobalto" }, new[] { "petroleo", "Petróleo" }, new[] { "ameixa", "Ameixa" }
    };
    public static string Atual = "grafite";

    /** As cores de um tema (o Grafite Light é a base; os outros trocam só o que o temas.css troca). */
    public static Dictionary<string, Color> Cores(string tema)
    {
        Dictionary<string, Color> c = new Dictionary<string, Color>();
        c["fundo"] = H(0xf5f6f8); c["superficie"] = H(0xffffff); c["superficie2"] = H(0xf0f2f5); c["realce"] = H(0xf7f8fa);
        c["borda"] = H(0xe2e5ea); c["bordaForte"] = H(0xcdd2d9);
        c["texto1"] = H(0x111827); c["texto2"] = H(0x414b5a); c["texto3"] = H(0x5f6875); c["texto4"] = H(0x9ca3af);
        c["acento"] = H(0x2457d6); c["acentoHover"] = H(0x1d47b3); c["acentoFundo"] = H(0xe8eefc);
        c["cab"] = H(0x222b3a); c["cabBorda"] = H(0x161d29); c["cabBordaForte"] = H(0x6b7689); c["cabRealce"] = H(0x354052);
        c["cabTexto2"] = H(0xd7dce5); c["cabTexto3"] = H(0xbcc4d1); c["cabTexto4"] = H(0x6f7a8c); c["cabSobreMarca"] = H(0x222b3a);
        switch (tema)
        {
            case "cobalto":
                c["fundo"] = H(0xf3f5fa); c["superficie2"] = H(0xedf0f7); c["realce"] = H(0xf6f8fc); c["borda"] = H(0xdfe3ee); c["bordaForte"] = H(0xc7cede);
                c["texto1"] = H(0x0f1b33); c["texto2"] = H(0x3b4660); c["texto3"] = H(0x5a6580); c["texto4"] = H(0x9aa3b8);
                c["acento"] = H(0x1f4fd0); c["acentoHover"] = H(0x173ea8); c["acentoFundo"] = H(0xe6ecfd);
                c["cab"] = H(0x1b47b8); c["cabBorda"] = H(0x163a99); c["cabBordaForte"] = H(0x6f8fe0); c["cabRealce"] = H(0x2a54c0);
                c["cabTexto2"] = H(0xdbe4fb); c["cabTexto3"] = H(0xd3ddfa); c["cabTexto4"] = H(0x7f97dc); c["cabSobreMarca"] = H(0x1b47b8);
                break;
            case "petroleo":
                c["fundo"] = H(0xf3f6f5); c["superficie2"] = H(0xebf0ef); c["realce"] = H(0xf5f8f7); c["borda"] = H(0xdde4e2); c["bordaForte"] = H(0xc4cfcc);
                c["texto1"] = H(0x10201f); c["texto2"] = H(0x3a4a48); c["texto3"] = H(0x566664); c["texto4"] = H(0x9aa8a5);
                c["acento"] = H(0x0b6b76); c["acentoHover"] = H(0x08545d); c["acentoFundo"] = H(0xe0f1f2);
                c["cab"] = H(0x0d4a52); c["cabBorda"] = H(0x093a41); c["cabBordaForte"] = H(0x5f979e); c["cabRealce"] = H(0x1c5f68);
                c["cabTexto2"] = H(0xd3e8ea); c["cabTexto3"] = H(0xb7d5d8); c["cabTexto4"] = H(0x6b9ba1); c["cabSobreMarca"] = H(0x0d4a52);
                break;
            case "ameixa":
                c["fundo"] = H(0xf7f5f2); c["superficie2"] = H(0xf1eeea); c["realce"] = H(0xfaf8f6); c["borda"] = H(0xe6e1da); c["bordaForte"] = H(0xd3ccc2);
                c["texto1"] = H(0x221a1f); c["texto2"] = H(0x4b4247); c["texto3"] = H(0x685e63); c["texto4"] = H(0xa89fa2);
                c["acento"] = H(0x7139b8); c["acentoHover"] = H(0x5b2c97); c["acentoFundo"] = H(0xf0e8fb);
                c["cab"] = H(0x4a235f); c["cabBorda"] = H(0x3a1a4c); c["cabBordaForte"] = H(0x9a7bae); c["cabRealce"] = H(0x5e3574);
                c["cabTexto2"] = H(0xe6dbee); c["cabTexto3"] = H(0xd1c0de); c["cabTexto4"] = H(0x9479a6); c["cabSobreMarca"] = H(0x4a235f);
                break;
        }
        return c;
    }

    public static void Aplicar(string tema)
    {
        bool existe = false;
        foreach (string[] t in Temas) if (t[0] == tema) existe = true;
        Atual = existe ? tema : "grafite";
        Dictionary<string, Color> c = Cores(Atual);
        Fundo = c["fundo"]; Superficie = c["superficie"]; Superficie2 = c["superficie2"]; Realce = c["realce"];
        Borda = c["borda"]; BordaForte = c["bordaForte"];
        Texto1 = c["texto1"]; Texto2 = c["texto2"]; Texto3 = c["texto3"]; Texto4 = c["texto4"];
        Acento = c["acento"]; AcentoHover = c["acentoHover"]; AcentoFundo = c["acentoFundo"];
        Ok = H(0x1b7a43); OkFundo = H(0xe6f4ec); Alerta = H(0x93600a); AlertaFundo = H(0xfbf1dc); Erro = H(0xbc2c2a); ErroFundo = H(0xfbe7e6);
        Cab = c["cab"]; CabBorda = c["cabBorda"]; CabBordaForte = c["cabBordaForte"]; CabRealce = c["cabRealce"];
        CabTexto1 = Color.White; CabTexto2 = c["cabTexto2"]; CabTexto3 = c["cabTexto3"]; CabTexto4 = c["cabTexto4"];
        CabMarca = Color.White; CabSobreMarca = c["cabSobreMarca"]; CabErro = H(0xffd0cc);
    }

    public static Color DeNivel(Nivel n)
    {
        switch (n)
        {
            case Nivel.Ok: return Ok;
            case Nivel.Alerta: return Alerta;
            case Nivel.Erro: return Erro;
            case Nivel.Acento: return Acento;
            default: return Texto3;
        }
    }

    // escala de tela: as medidas do Grafite são em px a 96 dpi
    public static float Escala = 1f;
    public static int E(float px) { return (int)Math.Round(px * Escala); }

    public static readonly string Familia = Instalada(new[] { "Inter", "Segoe UI" });
    public static readonly string FamiliaMono = Instalada(new[] { "Cascadia Mono", "Consolas" });

    // tamanhos do Grafite: 11, 12, 13, 15 e 20 px (em pt: px × 0,75). "s" = semibold (600).
    public static Font F11, F11s, F12, F12s, F13, F13s, F15s, F20s, Mono12;

    public static void Iniciar(float dpi)
    {
        Escala = dpi / 96f;
        F11 = new Font(Familia, 8.25f);
        F11s = Semi(8.25f);
        F12 = new Font(Familia, 9f);
        F12s = Semi(9f);
        F13 = new Font(Familia, 9.75f);
        F13s = Semi(9.75f);
        F15s = Semi(11.25f);
        F20s = Semi(15f);
        Mono12 = new Font(FamiliaMono, 9f);
    }

    static Font Semi(float pt)
    {
        if (Familia == "Segoe UI")
        {
            string s = Instalada(new[] { "Segoe UI Semibold", "" });
            if (s.Length > 0) return new Font(s, pt);
        }
        return new Font(Familia, pt, FontStyle.Bold);
    }

    static string Instalada(string[] nomes)
    {
        using (InstalledFontCollection c = new InstalledFontCollection())
            foreach (string n in nomes)
                foreach (FontFamily f in c.Families)
                    if (string.Equals(f.Name, n, StringComparison.OrdinalIgnoreCase)) return f.Name;
        return nomes[nomes.Length - 1];
    }

    // ---------- desenho ----------

    public static void Suave(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
    }

    public static GraphicsPath Arredondado(RectangleF r, float raio)
    {
        GraphicsPath p = new GraphicsPath();
        float d = raio * 2;
        if (d <= 0) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    /** Caixa com fundo e fio de 1 px por dentro do retângulo. Color.Empty pula o fundo ou o fio. */
    public static void Caixa(Graphics g, Rectangle r, Color fundo, Color fio, float raio)
    {
        SmoothingMode m = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RectangleF rf = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1);
        using (GraphicsPath p = Arredondado(rf, raio))
        {
            if (fundo != Color.Empty) using (SolidBrush b = new SolidBrush(fundo)) g.FillPath(b, p);
            if (fio != Color.Empty) using (Pen c = new Pen(fio)) g.DrawPath(c, p);
        }
        g.SmoothingMode = m;
    }

    public static void Retangulo(Graphics g, Rectangle r, Color cor)
    {
        using (SolidBrush b = new SolidBrush(cor)) g.FillRectangle(b, r);
    }

    public const TextFormatFlags Linha = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;

    public static void Texto(Graphics g, string s, Font f, Color c, Rectangle r)
    {
        TextRenderer.DrawText(g, s, f, r, c, Linha);
    }

    public static void Texto(Graphics g, string s, Font f, Color c, Rectangle r, TextFormatFlags extra)
    {
        TextRenderer.DrawText(g, s, f, r, c, Linha | extra);
    }

    public static int Largura(string s, Font f)
    {
        return TextRenderer.MeasureText(s, f, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width;
    }

    /** Ícone de 16 em `lado` px, centrado no ponto. */
    public static void Icone(Graphics g, string nome, float cx, float cy, float lado, Color cor, float traco)
    {
        Icones.Desenhar(g, nome, new RectangleF(cx - lado / 2f, cy - lado / 2f, lado, lado), cor, traco);
    }
}

enum Nivel { Neutro, Ok, Acento, Alerta, Erro }
