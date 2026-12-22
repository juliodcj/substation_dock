// Menus do Grafite (.g-menu): o do programa (cartão ⋯, clique direito na janela compacta) e o principal (☰).
// ContextMenuStrip com itens desenhados à mão: grupos com rótulo, grade de informações, itens com ícone e atalho
// e as amostras de tema.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

static class Menus
{
    public static ContextMenuStrip Novo()
    {
        ContextMenuStrip m = new ContextMenuStrip();
        m.ShowImageMargin = false;
        m.ShowCheckMargin = false;
        m.Padding = new Padding(Tema.E(6));
        m.Renderer = new Pintor();
        m.BackColor = Tema.Superficie;
        m.Closed += delegate { BeginLiberar(m); };
        return m;
    }

    static void BeginLiberar(ContextMenuStrip m)
    {
        Timer t = new Timer(); t.Interval = 200;
        t.Tick += delegate { t.Stop(); t.Dispose(); m.Dispose(); };
        t.Start();
    }

    public static void Grupo(ContextMenuStrip m, string rotulo) { m.Items.Add(new ItemGrupo(rotulo, m.Items.Count > 0)); }

    public static ItemAcao Acao(ContextMenuStrip m, string icone, string texto, string atalho, bool ativo, bool perigo, Action a)
    {
        ItemAcao i = new ItemAcao(icone, texto, atalho, perigo);
        i.Enabled = ativo;
        i.Click += delegate { a(); };
        m.Items.Add(i);
        return i;
    }

    /** O menu de um programa: informações e ações. */
    public static ContextMenuStrip Programa(Programa p, Control dono)
    {
        ContextMenuStrip m = Novo();
        bool livre = p.Ocupado == null;
        Grupo(m, p.Nome);
        List<string[]> info = new List<string[]>();
        info.Add(new[] { "Pasta", p.NomePasta });
        if (p.TemGit)
        {
            info.Add(new[] { "Branch", p.RamoAtual ?? "—" });
            info.Add(new[] { "Esta pasta", p.Local ?? "—" });
            info.Add(new[] { "No GitHub", p.Remoto ?? "—" });
        }
        else if (p.Repo != null) info.Add(new[] { "GitHub", p.Repo });
        if (Leitura.AbreDoCodigo(p)) info.Add(new[] { "Abre", "o código, sem exe" });
        if (p.Exe != null) info.Add(new[] { "Executável", p.ExeExiste ? p.ExeNome + " · " + p.ExeData.ToString("dd/MM HH:mm") : p.ExeNome + " · não gerado" });
        else info.Add(new[] { "Abre", p.Abrir ?? "a pasta" });
        m.Items.Add(new ItemInfo(info));

        if (p.NoGit)
        {
            Grupo(m, "GitHub");
            bool quebrado = !p.TemGit || !p.RepoOk;
            Acao(m, "atualizar", quebrado ? "Reparar do GitHub" : "Atualizar do GitHub", null, livre, false, delegate { Nucleo.Executar("atualizar", p); });
            Acao(m, "enviar", "Enviar ao GitHub", null, livre && !quebrado && (p.SemEnviar > 0 || p.Mudancas.Count > 0), false, delegate { Nucleo.Executar("enviar", p); });
            Acao(m, "verificar", "Verificar", null, livre && !quebrado, false, delegate { Nucleo.Executar("verificar", p); });
            if (p.RepoWeb != null) Acao(m, "github", "Abrir no GitHub", null, true, false, delegate { try { System.Diagnostics.Process.Start(p.RepoWeb); } catch { } });
        }
        if (p.Exe != null && p.Gerar.Count > 0)
        {
            Grupo(m, "Executável");
            Acao(m, "gerar", "Gerar " + p.ExeNome, null, livre, false, delegate { Nucleo.Executar("gerar", p); });
        }
        Grupo(m, "Pasta");
        Acao(m, "pasta", "Abrir a pasta", null, true, false, delegate { Nucleo.Executar("pasta", p); });
        if (!p.EhDock) Acao(m, "ocultar", "Ocultar", null, livre, false, delegate { Nucleo.Ocultar(p); });
        return m;
    }

    /** O menu ☰: ações do Dock e tema. */
    public static ContextMenuStrip Principal(Action adicionar, Action compacto, bool estaCompacto)
    {
        ContextMenuStrip m = Novo();
        Grupo(m, "Dock");
        Acao(m, "novo", "Adicionar programa…", "Ctrl+N", true, false, adicionar);
        Acao(m, "verificar", "Verificar todos", "F5", !Nucleo.Verificando, false, delegate { Nucleo.VerificarTodos(true); });
        Acao(m, "atualizar", "Atualizar tudo", null, !Nucleo.AtualizandoTudo, false, Nucleo.AtualizarTudo);
        Acao(m, estaCompacto ? "expandir" : "compactar", estaCompacto ? "Dock expandido" : "Dock compacto", "Ctrl+M", true, false, compacto);
        Acao(m, "pasta", "Abrir a pasta Scripts", null, true, false, delegate { try { System.Diagnostics.Process.Start("explorer.exe", "\"" + Catalogo.Raiz + "\""); } catch { } });
        Acao(m, "iniciar", "Abrir com o Windows", AbrirComWindows.Ligado ? "ligado" : "desligado", true, false, AbrirComWindows.Alternar);
        if (Nucleo.Ocultos.Count > 0)
        {
            Grupo(m, "Ocultos");
            foreach (Programa p in Nucleo.Ocultos.ToList())
            {
                Programa q = p;
                Acao(m, "mostrar", "Mostrar " + q.Nome, null, true, false, delegate { Nucleo.Mostrar(q); });
            }
        }
        Grupo(m, "Tema");
        m.Items.Add(new ItemTemas());
        return m;
    }

    public static void Mostrar(ContextMenuStrip m, Point tela, bool alinharDireita)
    {
        m.Show(tela, alinharDireita ? ToolStripDropDownDirection.BelowLeft : ToolStripDropDownDirection.BelowRight);
    }
}

/** Fundo e borda do menu. */
class Pintor : ToolStripRenderer
{
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        e.Graphics.Clear(Tema.Superficie);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        Rectangle r = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        using (Pen p = new Pen(Tema.Borda)) e.Graphics.DrawRectangle(p, r);
    }
}

class ItemGrupo : ToolStripItem
{
    readonly bool linha;
    public ItemGrupo(string texto, bool linhaEmCima) { Text = texto; linha = linhaEmCima; }
    public override bool CanSelect { get { return false; } }
    public override Size GetPreferredSize(Size s)
    {
        return new Size(Tema.Largura(Text, Tema.F11s) + Tema.E(20), Tema.E(linha ? 4 + 10 + 16 + 4 : 8 + 16 + 4) - Tema.E(4));
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        int y = 0;
        if (linha) { Tema.Retangulo(g, new Rectangle(-Tema.E(6), Tema.E(4), Width + Tema.E(12), 1), Tema.Borda); y = Tema.E(10); }
        else y = Tema.E(4);
        Tema.Texto(g, Text, Tema.F11s, Tema.Texto3, new Rectangle(Tema.E(10), y, Width - Tema.E(20), Tema.E(16)));
    }
}

class ItemInfo : ToolStripItem
{
    readonly List<string[]> linhas;
    public ItemInfo(List<string[]> l) { linhas = l; }
    public override bool CanSelect { get { return false; } }
    public override Size GetPreferredSize(Size s)
    {
        int w = 0;
        foreach (string[] l in linhas) w = Math.Max(w, Tema.Largura(l[1], Tema.F12));
        return new Size(Math.Min(Tema.E(380), Tema.E(10 + 84 + 10) + w), Tema.E(4 + 8) + linhas.Count * Tema.E(18));
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        for (int i = 0; i < linhas.Count; i++)
        {
            int y = Tema.E(2) + i * Tema.E(18);
            Tema.Texto(g, linhas[i][0], Tema.F12, Tema.Texto3, new Rectangle(Tema.E(10), y, Tema.E(84), Tema.E(18)));
            Tema.Texto(g, linhas[i][1], Tema.F12, Tema.Texto1, new Rectangle(Tema.E(94), y, Width - Tema.E(104), Tema.E(18)));
        }
    }
}

class ItemAcao : ToolStripItem
{
    public string Icone, Atalho; public bool Perigo;
    public ItemAcao(string icone, string texto, string atalho, bool perigo) { Icone = icone; Text = texto; Atalho = atalho; Perigo = perigo; }
    public override Size GetPreferredSize(Size s)
    {
        int w = Tema.E(10 + 16 + 10) + Tema.Largura(Text, Tema.F13) + Tema.E(10);
        if (Atalho != null) w += Tema.E(24) + Tema.Largura(Atalho, Tema.F12);
        return new Size(Math.Max(Tema.E(200), w), Tema.E(32));
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Tema.Suave(g);
        if (Selected && Enabled) Tema.Caixa(g, new Rectangle(0, 0, Width, Height), Tema.Superficie2, Color.Empty, Tema.E(4));
        Color c = Perigo ? Tema.Erro : Tema.Texto1, ci = Perigo ? Tema.Erro : Tema.Texto2;
        if (!Enabled) { c = Tema.Texto4; ci = Tema.Texto4; }
        if (Icone != null) Tema.Icone(g, Icone, Tema.E(18), Height / 2f, Tema.E(16), ci, 1.5f);
        Tema.Texto(g, Text, Tema.F13, c, new Rectangle(Tema.E(36), 0, Width - Tema.E(46), Height));
        if (Atalho != null) Tema.Texto(g, Atalho, Tema.F12, Tema.Texto3, new Rectangle(0, 0, Width - Tema.E(10), Height), TextFormatFlags.Right);
    }
}

/** As quatro amostras de tema: faixa do cabeçalho em cima, barra do acento embaixo. */
class ItemTemas : ToolStripItem
{
    int sobre = -1;
    public override bool CanSelect { get { return true; } }
    public override Size GetPreferredSize(Size s) { return new Size(Tema.E(220), Tema.E(30 + 16 + 8)); }

    Rectangle Amostra(int i)
    {
        int vao = Tema.E(6), w = (Width - Tema.E(20) - vao * 3) / 4;
        return new Rectangle(Tema.E(10) + i * (w + vao), Tema.E(4), w, Tema.E(30));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Tema.Suave(g);
        for (int i = 0; i < 4; i++)
        {
            Dictionary<string, Color> c = Tema.Cores(Tema.Temas[i][0]);
            Rectangle r = Amostra(i);
            bool atual = Tema.Temas[i][0] == Tema.Atual;
            if (atual)
                using (Pen p = new Pen(Tema.Acento, Tema.E(2)))
                using (GraphicsPath gp = Tema.Arredondado(Rectangle.Inflate(r, Tema.E(2), Tema.E(2)), Tema.E(5))) g.DrawPath(p, gp);
            Tema.Caixa(g, r, c["fundo"], sobre == i ? Tema.Texto4 : Tema.Borda, Tema.E(4));
            using (GraphicsPath gp = Tema.Arredondado(new RectangleF(r.X + 1, r.Y + 1, r.Width - 2, Tema.E(9)), Tema.E(3)))
            using (SolidBrush b = new SolidBrush(c["cab"])) g.FillPath(b, gp);
            Tema.Retangulo(g, new Rectangle(r.X + Tema.E(5), r.Bottom - Tema.E(9), r.Width / 2, Tema.E(4)), c["acento"]);
            Tema.Texto(g, Tema.Temas[i][1], Tema.F11, atual ? Tema.Texto1 : Tema.Texto3, new Rectangle(r.X - Tema.E(4), r.Bottom + Tema.E(2), r.Width + Tema.E(8), Tema.E(16)), TextFormatFlags.HorizontalCenter);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int s = -1;
        for (int i = 0; i < 4; i++) if (Amostra(i).Contains(e.Location)) s = i;
        if (s != sobre) { sobre = s; Invalidate(); }
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); sobre = -1; Invalidate(); }

    protected override void OnClick(EventArgs e)
    {
        if (sobre < 0) return;
        base.OnClick(e);
        Telas.TrocarTema(Tema.Temas[sobre][0]);
    }
}
