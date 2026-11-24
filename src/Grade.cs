// A grade de cartões da vista expandida: um cartão por programa (logo, nome, descrição, estados, ação sugerida e
// Abrir) e o cartão tracejado "Adicionar programa". Desenhada num controle só, com rolagem própria.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

class Grade : Desenho
{
    public List<Programa> Itens = new List<Programa>();
    public bool MostrarAdicionar = true;
    public string Vazio, VazioTexto;      // estado vazio (busca sem resultado, filtro sem nada)
    public int Selecionado = -1;

    public event Action<Programa, Point> PedirMenu;   // ponto na tela
    public event Action Adicionar;

    int rolagem, altura;
    bool arrastandoBarra; int arrasteY0, arrasteRol0;

    // medidas (px a 96 dpi)
    const int Min = 256, Vao = 12, Margem = 20, AltCartao = 226;

    public Grade()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
    }

    int Colunas { get { return Math.Max(1, (Width - Tema.E(Margem * 2) + Tema.E(Vao)) / (Tema.E(Min) + Tema.E(Vao))); } }
    int Total { get { return Itens.Count + (MostrarAdicionar ? 1 : 0); } }

    Rectangle Celula(int i)
    {
        int cols = Colunas, vao = Tema.E(Vao), m = Tema.E(Margem);
        int w = (Width - m * 2 - vao * (cols - 1)) / cols, h = Tema.E(AltCartao);
        return new Rectangle(m + (i % cols) * (w + vao), (i / cols) * (h + vao) - rolagem, w, h);
    }

    void Limitar()
    {
        int linhas = (Total + Colunas - 1) / Colunas;
        altura = linhas * Tema.E(AltCartao) + Math.Max(0, linhas - 1) * Tema.E(Vao) + Tema.E(Margem);
        rolagem = Math.Max(0, Math.Min(rolagem, altura - Height));
    }

    public void Atualizar(List<Programa> itens)
    {
        Programa sel = Selecionado >= 0 && Selecionado < Itens.Count ? Itens[Selecionado] : null;
        Itens = itens;
        Selecionado = sel == null ? -1 : Itens.IndexOf(sel);
        Invalidate();
    }

    protected override void Desenhar(Graphics g)
    {
        g.Clear(Tema.Fundo);
        Limitar();
        if (Vazio != null && Itens.Count == 0)
        {
            int y = Tema.E(48);
            Tema.Texto(g, Vazio, Tema.F15s, Tema.Texto1, new Rectangle(0, y, Width, Tema.E(22)), TextFormatFlags.HorizontalCenter);
            if (VazioTexto != null) Tema.Texto(g, VazioTexto, Tema.F13, Tema.Texto3, new Rectangle(0, y + Tema.E(26), Width, Tema.E(20)), TextFormatFlags.HorizontalCenter);
            return;
        }
        for (int i = 0; i < Total; i++)
        {
            Rectangle r = Celula(i);
            if (r.Bottom < 0 || r.Top > Height) continue;
            if (i < Itens.Count) Cartao(g, Itens[i], i, r);
            else CartaoAdicionar(g, r);
        }
        // barra de rolagem fina, por cima
        if (altura > Height)
        {
            int trilho = Height - Tema.E(8);
            int h = Math.Max(Tema.E(32), trilho * Height / altura);
            int y = Tema.E(4) + (trilho - h) * rolagem / Math.Max(1, altura - Height);
            Rectangle b = new Rectangle(Width - Tema.E(9), y, Tema.E(6), h);
            Tema.Caixa(g, b, arrastandoBarra || Sobre == "barra" ? Tema.Texto4 : Tema.BordaForte, Color.Empty, Tema.E(3));
            Registrar("barra", new Rectangle(b.X - Tema.E(3), b.Y, b.Width + Tema.E(6), b.Height), null, null, true);
        }
    }

    void Cartao(Graphics g, Programa p, int i, Rectangle r)
    {
        string id = "c" + i;
        bool sobre = Sobre != null && (Sobre == id || Sobre.StartsWith(id + ":"));
        Tema.Caixa(g, r, Tema.Superficie, sobre ? Tema.BordaForte : Tema.Borda, Tema.E(6));
        if (Focused && Selecionado == i && ShowFocusCues)
            using (Pen c = new Pen(Tema.Acento, Tema.E(2)))
            using (GraphicsPath gp = Tema.Arredondado(new RectangleF(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), Tema.E(6))) g.DrawPath(c, gp);
        Registrar(id, r, delegate { Selecionado = i; Focus(); Invalidate(); }, null, true).Dado = p;

        int x = r.X + Tema.E(14), y = r.Y + Tema.E(14), dir = r.Right - Tema.E(10);
        bool livre = p.Ocupado == null;

        // logo e marca
        Rectangle logo = new Rectangle(x, y, Tema.E(36), Tema.E(36));
        Desenhos.Logo(g, p, logo, Tema.E(6), Tema.E(20), 1.6f);
        Desenhos.Marca(g, p, logo, Tema.E(16));

        // ⋯
        Rectangle menu = new Rectangle(dir - Tema.E(30), y, Tema.E(30), Tema.E(30));
        Desenhos.BotaoIcone(g, menu, "mais", EmCima(id + ":menu"), true, Tema.Texto2, Tema.Texto1, Tema.Superficie2);
        Registrar(id + ":menu", menu, delegate { MostrarMenu(p, menu); }, "Mais ações", true);

        // nome e "tec · pasta"
        int tx = logo.Right + Tema.E(12), tw = menu.X - Tema.E(8) - tx;
        Tema.Texto(g, p.Nome, Tema.F15s, Tema.Texto1, new Rectangle(tx, y - Tema.E(1), tw, Tema.E(21)));
        string sub = (p.Tec != null ? p.Tec + " · " : "") + p.NomePasta;
        Tema.Texto(g, sub, Tema.F11s, Tema.Texto3, new Rectangle(tx, y + Tema.E(20), tw, Tema.E(16)));

        // descrição, duas linhas
        int dy = y + Tema.E(36) + Tema.E(12);
        Rectangle desc = new Rectangle(x, dy, r.Right - Tema.E(14) - x, Tema.E(32));
        TextRenderer.DrawText(g, p.Desc ?? (p.NoCatalogo ? "" : "Pasta fora do catálogo: Abrir abre a pasta."), Tema.F12, desc, Tema.Texto3,
            TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding);

        // estados
        List<string[]> linhas = new List<string[]>();
        List<Estado> estados = new List<Estado>();
        Estado gh = p.Ocupado != null && p.NoGit ? new Estado(Nivel.Neutro, "carrega", p.Ocupado) : Leitura.GitHub(p);
        linhas.Add(new[] { "GitHub" }); estados.Add(gh);
        string alt = Leitura.Alteracoes(p);
        if (alt != null) { linhas.Add(new[] { "Alterações" }); estados.Add(new Estado(Nivel.Alerta, "alerta", alt)); }
        if (p.Exe != null && p.Rodar == null) { linhas.Add(new[] { "Executável" }); estados.Add(Leitura.Executavel(p)); }
        else { linhas.Add(new[] { "Abre" }); estados.Add(Leitura.Executavel(p)); }
        if (p.Ocupado != null && !p.NoGit) estados[estados.Count - 1] = new Estado(Nivel.Neutro, "carrega", p.Ocupado);

        int ey = desc.Bottom + Tema.E(12), lh = Tema.E(18);
        Rectangle caixa = new Rectangle(x, ey, r.Right - Tema.E(14) - x, Tema.E(16) + lh * linhas.Count + Tema.E(4) * (linhas.Count - 1));
        Tema.Caixa(g, caixa, Tema.Realce, Color.Empty, Tema.E(4));
        for (int k = 0; k < linhas.Count; k++)
        {
            int ly = caixa.Y + Tema.E(8) + k * (lh + Tema.E(4));
            Tema.Texto(g, linhas[k][0], Tema.F12, Tema.Texto3, new Rectangle(caixa.X + Tema.E(10), ly, Tema.E(76), lh));
            Estado e = estados[k];
            Color c = Desenhos.CorEstado(e);
            int vx = caixa.X + Tema.E(10) + Tema.E(76) + Tema.E(8);
            Desenhos.IconeEstado(g, e.Icone, vx + Tema.E(6.5f), ly + lh / 2f, Tema.E(13), c);
            Tema.Texto(g, e.Texto, e.Nivel == Nivel.Neutro ? Tema.F12 : Tema.F12s, c, new Rectangle(vx + Tema.E(19), ly, caixa.Right - Tema.E(10) - vx - Tema.E(19), lh));
        }

        // rodapé: sugerida à esquerda, Abrir à direita
        int by = r.Bottom - Tema.E(12) - Tema.E(26);
        string[] sug = Leitura.Sugerida(p);
        if (sug != null)
        {
            string ic = Desenhos.IconeDaAcao(sug[0]);
            Rectangle b = new Rectangle(x, by, Desenhos.LarguraBotao(sug[1], ic, true), Tema.E(26));
            string acao = sug[0];
            Desenhos.Botao(g, b, sug[1], ic, Estilo.Sugerida, true, EmCima(id + ":sug"), Apertada == id + ":sug", livre, Tema.Superficie);
            Registrar(id + ":sug", b, delegate { Nucleo.Executar(acao, p); }, null, livre);
        }
        if (!p.EhDock)
        {
            bool pode = Leitura.PodeAbrir(p);
            int w = Desenhos.LarguraBotao("Abrir", "abrir", true);
            Rectangle b = new Rectangle(r.Right - Tema.E(14) - w, by, w, Tema.E(26));
            Desenhos.Botao(g, b, "Abrir", "abrir", Estilo.Normal, true, EmCima(id + ":abrir"), Apertada == id + ":abrir", pode, Tema.Superficie);
            Registrar(id + ":abrir", b, delegate { Nucleo.Executar("abrir", p); }, p.Rodar != null ? "Abre o código, sem exe" : p.Exe != null ? p.ExeNome : p.Abrir ?? "Abre a pasta", pode);
        }
    }

    void CartaoAdicionar(Graphics g, Rectangle r)
    {
        bool sobre = EmCima("adicionar");
        Color cor = sobre ? Tema.Texto1 : Tema.Texto3;
        using (Pen p = new Pen(sobre ? Tema.Texto4 : Tema.BordaForte))
        using (GraphicsPath gp = Tema.Arredondado(new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), Tema.E(6)))
        {
            p.DashPattern = new float[] { 4, 3 };
            if (sobre) using (SolidBrush b = new SolidBrush(Tema.Realce)) g.FillPath(b, gp);
            g.DrawPath(p, gp);
        }
        float cy = r.Y + r.Height / 2f;
        Tema.Icone(g, "novo", r.X + r.Width / 2f, cy - Tema.E(12), Tema.E(20), cor, 1.5f);
        Tema.Texto(g, "Adicionar programa", Tema.F13s, cor, new Rectangle(r.X, (int)cy + Tema.E(4), r.Width, Tema.E(20)), TextFormatFlags.HorizontalCenter);
        Registrar("adicionar", r, delegate { if (Adicionar != null) Adicionar(); }, "Ctrl N", true);
    }

    void MostrarMenu(Programa p, Rectangle ancora)
    {
        if (PedirMenu != null) PedirMenu(p, PointToScreen(new Point(ancora.Right, ancora.Bottom + Tema.E(4))));
    }

    // ---------- mouse e teclado ----------

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Zona z = ZonaEm(e.Location);
        if (z != null && z.Id == "barra" && e.Button == MouseButtons.Left)
        {
            arrastandoBarra = true; arrasteY0 = e.Y; arrasteRol0 = rolagem; Capture = true; return;
        }
        base.OnMouseDown(e);
        if (!Focused) Focus();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (arrastandoBarra)
        {
            int trilho = Height - Tema.E(8);
            int h = Math.Max(Tema.E(32), trilho * Height / Math.Max(1, altura));
            float k = (float)(altura - Height) / Math.Max(1, trilho - h);
            rolagem = arrasteRol0 + (int)((e.Y - arrasteY0) * k);
            Limitar(); Invalidate(); return;
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (arrastandoBarra) { arrastandoBarra = false; Capture = false; Invalidate(); return; }
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Right)
        {
            Zona z = ZonaEm(e.Location);
            Programa p = z == null ? null : z.Dado as Programa;
            if (p == null && z != null && z.Id.StartsWith("c"))
            {
                int i; if (int.TryParse(z.Id.Substring(1).Split(':')[0], out i) && i < Itens.Count) p = Itens[i];
            }
            if (p != null && PedirMenu != null) PedirMenu(p, PointToScreen(e.Location));
        }
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        Zona z = ZonaEm(e.Location);
        if (z != null && z.Dado is Programa && z.Id.IndexOf(':') < 0) Nucleo.Executar("abrir", (Programa)z.Dado);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        rolagem -= e.Delta * Tema.E(60) / 120;
        Limitar(); Invalidate();
        OnMouseMove(new MouseEventArgs(MouseButtons.None, 0, e.X, e.Y, 0));
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); Limitar(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); if (Selecionado < 0 && Itens.Count > 0) Selecionado = 0; Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override bool IsInputKey(Keys k)
    {
        Keys b = k & Keys.KeyCode;
        return b == Keys.Left || b == Keys.Right || b == Keys.Up || b == Keys.Down || b == Keys.Enter || base.IsInputKey(k);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (Itens.Count == 0) return;
        int s = Math.Max(0, Selecionado), c = Colunas;
        switch (e.KeyCode)
        {
            case Keys.Left: s--; break;
            case Keys.Right: s++; break;
            case Keys.Up: s -= c; break;
            case Keys.Down: s += c; break;
            case Keys.Home: s = 0; break;
            case Keys.End: s = Itens.Count - 1; break;
            case Keys.Enter: if (Selecionado >= 0 && Selecionado < Itens.Count) Nucleo.Executar("abrir", Itens[Selecionado]); return;
            case Keys.Apps:
                if (Selecionado >= 0 && Selecionado < Itens.Count && PedirMenu != null)
                {
                    Rectangle r = Celula(Selecionado);
                    PedirMenu(Itens[Selecionado], PointToScreen(new Point(r.Right - Tema.E(10), r.Y + Tema.E(48))));
                }
                return;
            default: return;
        }
        Selecionado = Math.Max(0, Math.Min(Itens.Count - 1, s));
        Rectangle v = Celula(Selecionado);
        if (v.Top < 0) rolagem += v.Top;
        else if (v.Bottom > Height) rolagem += v.Bottom - Height + Tema.E(Margem);
        Limitar();
        Invalidate();
        e.Handled = true;
    }
}
