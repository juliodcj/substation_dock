// Ícones do Grafite: os mesmos caminhos SVG (caixa 16 × 16) do desenho em design/dock.src.html, desenhados com traço.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

static class Icones
{
    public static readonly Dictionary<string, string> Caminhos = new Dictionary<string, string>
    {
        { "busca", "M7 12.5a5.5 5.5 0 1 1 0-11 5.5 5.5 0 0 1 0 11zM11 11l3.5 3.5" },
        { "menu", "M2.5 4h11M2.5 8h11M2.5 12h11" },
        { "pasta", "M1.5 3h4.5l1.5 1.5h7v9h-13zM1.5 6.5h13" },
        { "novo", "M8 3v10M3 8h10" },
        { "remover", "M3 4.5h10M6.5 4.5V3h3v1.5M4.5 4.5l.7 9h5.6l.7-9" },
        { "atualizar", "M8 1.5v9M4.5 7 8 10.5 11.5 7M2.5 13.5h11" },
        { "enviar", "M8 14.5v-9M4.5 9 8 5.5 11.5 9M2.5 2.5h11" },
        { "gerar", "M8 1.5 13.5 4.5v7L8 14.5 2.5 11.5v-7zM2.5 4.5 8 7.5l5.5-3M8 7.5v7" },
        { "abrir", "M9 2.5h4.5V7M13.5 2.5 7.5 8.5M12 9.5v4H2.5V4h4" },
        { "verificar", "M13.5 8a5.5 5.5 0 1 1-1.6-3.9M13.5 2.5v3h-3" },
        { "terminal", "M1.5 2.5h13v11h-13zM4.5 6l2 2-2 2M8.5 10.5h3" },
        { "ok", "M3 8.5 6.5 12 13 4.5" },
        { "alerta", "M8 1.8 14.7 13.5H1.3zM8 6.5v3.2M8 11.6v.1" },
        { "erro", "M8 14.5a6.5 6.5 0 1 1 0-13 6.5 6.5 0 0 1 0 13zM8 4.8v3.8M8 10.9v.1" },
        { "exclama", "M8 3v6M8 12.5v.5" },
        { "frente", "M8 13.5v-11M4 6.5l4-4 4 4" },
        { "atras", "M8 2.5v11M4 9.5l4 4 4-4" },
        { "fechar", "M4 4l8 8M12 4l-8 8" },
        { "carrega", "M8 1.5a6.5 6.5 0 1 0 6.5 6.5" },
        { "traco", "M4 8h8" },
        { "bandeja", "M3.5 12.5h9" },
        { "mais", "M3.5 8h.01M8 8h.01M12.5 8h.01" },
        { "iniciar", "M8 1.5v6M4.8 3.8a5.5 5.5 0 1 0 6.4 0" },
        { "compactar", "M2.5 10.5h11v3h-11zM5 7.5 8 4.5l3 3" },
        { "expandir", "M2 2.5h12v11H2zM2 5.5h12" },
        { "seta", "M4.5 6.5 8 10l3.5-3.5" },
        { "dock", "M2 2.5h5v5H2zM9 2.5h5v5H9zM2 9.5h5v4H2zM9 9.5h5v4H9z" },
        { "mostrar", "M1.5 8a7.5 7.5 0 0 1 13 0 7.5 7.5 0 0 1-13 0zM8 10a2 2 0 1 1 0-4 2 2 0 0 1 0 4z" },
        { "ocultar", "M1.5 8a7.5 7.5 0 0 1 13 0 7.5 7.5 0 0 1-13 0zM8 10a2 2 0 1 1 0-4 2 2 0 0 1 0 4zM2.5 2.5l11 11" },
        { "github", "M8 14.5a6.5 6.5 0 1 1 0-13 6.5 6.5 0 0 1 0 13zM1.5 8h13M8 1.5c-2.2 2.2-2.2 10.8 0 13M8 1.5c2.2 2.2 2.2 10.8 0 13" }
    };

    static readonly Dictionary<string, GraphicsPath> cache = new Dictionary<string, GraphicsPath>();

    /** Desenha um caminho de 16 × 16 em `r`, com traço `espessura` (em unidades da caixa 16). */
    public static void Desenhar(Graphics g, string nomeOuCaminho, RectangleF r, Color cor, float espessura)
    {
        string d;
        if (!Caminhos.TryGetValue(nomeOuCaminho, out d)) d = nomeOuCaminho;
        GraphicsPath p;
        lock (cache)
            if (!cache.TryGetValue(d, out p)) { p = Ler(d); cache[d] = p; }
        GraphicsState s = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(r.X, r.Y);
        g.ScaleTransform(r.Width / 16f, r.Height / 16f);
        using (Pen c = new Pen(cor, espessura))
        {
            c.StartCap = LineCap.Round;
            c.EndCap = LineCap.Round;
            c.LineJoin = LineJoin.Round;
            g.DrawPath(c, p);
        }
        g.Restore(s);
    }

    public static void Desenhar(Graphics g, string nome, Rectangle r, Color cor)
    {
        Desenhar(g, nome, (RectangleF)r, cor, 1.5f);
    }

    // ---------- leitura do atributo d do SVG: M L H V C Z A (maiúsculas e minúsculas) ----------

    static GraphicsPath Ler(string d)
    {
        GraphicsPath p = new GraphicsPath();
        List<string> t = Fichas(d);
        int i = 0;
        char cmd = 'M';
        PointF atual = PointF.Empty, inicio = PointF.Empty;
        bool figura = false;
        while (i < t.Count)
        {
            if (char.IsLetter(t[i][0])) cmd = t[i++][0];
            bool rel = char.IsLower(cmd);
            float ox = rel ? atual.X : 0, oy = rel ? atual.Y : 0;
            switch (char.ToUpper(cmd))
            {
                case 'M':
                    {
                        PointF q = new PointF(ox + N(t, ref i), oy + N(t, ref i));
                        p.StartFigure();
                        figura = true;
                        atual = inicio = q;
                        cmd = rel ? 'l' : 'L';   // pares seguintes são linhas
                        break;
                    }
                case 'L':
                    {
                        PointF q = new PointF(ox + N(t, ref i), oy + N(t, ref i));
                        Linha(p, atual, q);
                        atual = q;
                        break;
                    }
                case 'H':
                    {
                        PointF q = new PointF(ox + N(t, ref i), atual.Y);
                        Linha(p, atual, q);
                        atual = q;
                        break;
                    }
                case 'V':
                    {
                        PointF q = new PointF(atual.X, oy + N(t, ref i));
                        Linha(p, atual, q);
                        atual = q;
                        break;
                    }
                case 'C':
                    {
                        PointF c1 = new PointF(ox + N(t, ref i), oy + N(t, ref i));
                        PointF c2 = new PointF(ox + N(t, ref i), oy + N(t, ref i));
                        PointF q = new PointF(ox + N(t, ref i), oy + N(t, ref i));
                        p.AddBezier(atual, c1, c2, q);
                        atual = q;
                        break;
                    }
                case 'A':
                    {
                        float rx = N(t, ref i), ry = N(t, ref i), rot = N(t, ref i);
                        bool grande = N(t, ref i) != 0, horario = N(t, ref i) != 0;
                        PointF q = new PointF(ox + N(t, ref i), oy + N(t, ref i));
                        Arco(p, atual, q, rx, ry, rot, grande, horario);
                        atual = q;
                        break;
                    }
                case 'Z':
                    if (figura) p.CloseFigure();
                    atual = inicio;
                    figura = false;
                    break;
                default:
                    i++;
                    break;
            }
        }
        return p;
    }

    static void Linha(GraphicsPath p, PointF a, PointF b)
    {
        // ponto (h.01): um traço curtinho vira um pontinho com a ponta redonda
        p.AddLine(a, b);
    }

    static float N(List<string> t, ref int i)
    {
        if (i >= t.Count) return 0;
        float v;
        float.TryParse(t[i++], NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        return v;
    }

    static List<string> Fichas(string d)
    {
        List<string> l = new List<string>();
        int i = 0;
        while (i < d.Length)
        {
            char c = d[i];
            if (char.IsLetter(c) && c != 'e') { l.Add(c.ToString()); i++; continue; }
            if (c == ' ' || c == ',') { i++; continue; }
            int ini = i;
            bool ponto = false;
            if (c == '-' || c == '+') i++;
            while (i < d.Length)
            {
                char x = d[i];
                if (char.IsDigit(x)) { i++; continue; }
                if (x == '.' && !ponto) { ponto = true; i++; continue; }
                break;
            }
            if (i == ini) { i++; continue; }
            l.Add(d.Substring(ini, i - ini));
        }
        return l;
    }

    /** Arco elíptico do SVG (ponto final) convertido em curvas de Bézier. */
    static void Arco(GraphicsPath p, PointF a, PointF b, float rx, float ry, float rotGraus, bool grande, bool horario)
    {
        if (rx == 0 || ry == 0) { p.AddLine(a, b); return; }
        double phi = rotGraus * Math.PI / 180, cos = Math.Cos(phi), sin = Math.Sin(phi);
        double dx = (a.X - b.X) / 2.0, dy = (a.Y - b.Y) / 2.0;
        double x1 = cos * dx + sin * dy, y1 = -sin * dx + cos * dy;
        double Rx = Math.Abs(rx), Ry = Math.Abs(ry);
        double lam = (x1 * x1) / (Rx * Rx) + (y1 * y1) / (Ry * Ry);
        if (lam > 1) { Rx *= Math.Sqrt(lam); Ry *= Math.Sqrt(lam); }
        double num = Rx * Rx * Ry * Ry - Rx * Rx * y1 * y1 - Ry * Ry * x1 * x1;
        double den = Rx * Rx * y1 * y1 + Ry * Ry * x1 * x1;
        double co = Math.Sqrt(Math.Max(0, num / den)) * (grande == horario ? -1 : 1);
        double cx1 = co * Rx * y1 / Ry, cy1 = -co * Ry * x1 / Rx;
        double cx = cos * cx1 - sin * cy1 + (a.X + b.X) / 2.0, cy = sin * cx1 + cos * cy1 + (a.Y + b.Y) / 2.0;
        double t1 = Angulo(1, 0, (x1 - cx1) / Rx, (y1 - cy1) / Ry);
        double dt = Angulo((x1 - cx1) / Rx, (y1 - cy1) / Ry, (-x1 - cx1) / Rx, (-y1 - cy1) / Ry);
        if (!horario && dt > 0) dt -= 2 * Math.PI;
        else if (horario && dt < 0) dt += 2 * Math.PI;
        int n = (int)Math.Ceiling(Math.Abs(dt) / (Math.PI / 2));
        double passo = dt / n;
        double k = 4.0 / 3.0 * Math.Tan(passo / 4);
        for (int s = 0; s < n; s++)
        {
            double ta = t1 + s * passo, tb = ta + passo;
            double ca = Math.Cos(ta), sa = Math.Sin(ta), cb = Math.Cos(tb), sb = Math.Sin(tb);
            PointF p0 = Pt(cx, cy, Rx, Ry, cos, sin, ca, sa);
            PointF p3 = Pt(cx, cy, Rx, Ry, cos, sin, cb, sb);
            PointF p1 = Pt(cx, cy, Rx, Ry, cos, sin, ca - k * sa, sa + k * ca);
            PointF p2 = Pt(cx, cy, Rx, Ry, cos, sin, cb + k * sb, sb - k * cb);
            p.AddBezier(p0, p1, p2, p3);
        }
    }

    static PointF Pt(double cx, double cy, double rx, double ry, double cos, double sin, double ux, double uy)
    {
        double x = rx * ux, y = ry * uy;
        return new PointF((float)(cx + cos * x - sin * y), (float)(cy + sin * x + cos * y));
    }

    static double Angulo(double ux, double uy, double vx, double vy)
    {
        double a = Math.Atan2(uy, ux), b = Math.Atan2(vy, vx);
        double d = b - a;
        while (d > Math.PI) d -= 2 * Math.PI;
        while (d < -Math.PI) d += 2 * Math.PI;
        return d;
    }
}
