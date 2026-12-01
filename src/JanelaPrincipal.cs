// Vista expandida: cabeçalho, topo (título, busca e filtro), grade de cartões, Registro e barra de status.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

class JanelaPrincipal : Form
{
    readonly Cabecalho cab = new Cabecalho();
    readonly Topo topo = new Topo();
    readonly Grade grade = new Grade();
    readonly BarraRegistro barraReg = new BarraRegistro();
    readonly RichTextBox registro = new RichTextBox();
    readonly BarraStatus status = new BarraStatus();
    bool soAtencao;
    // aberto ou não: registro.Visible mente enquanto a janela está escondida (é falso antes de ela aparecer)
    bool regAberto = Nucleo.Cfg.Registro;

    public JanelaPrincipal()
    {
        Text = "Dock";
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Tema.Fundo;
        Font = Tema.F13;
        MinimumSize = new Size(Tema.E(560), Tema.E(420));
        StartPosition = FormStartPosition.Manual;
        KeyPreview = true;
        try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

        int[] j = Nucleo.Cfg.Janela;
        Rectangle area = Screen.PrimaryScreen.WorkingArea;
        Rectangle r = j != null && j.Length >= 4 ? new Rectangle(j[0], j[1], j[2], j[3]) : new Rectangle(0, 0, Tema.E(1180), Tema.E(780));
        if (j == null || !Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(r)))
        {
            r.Width = Math.Min(r.Width, area.Width); r.Height = Math.Min(r.Height, area.Height);
            r.X = area.X + (area.Width - r.Width) / 2; r.Y = area.Y + (area.Height - r.Height) / 2;
        }
        Bounds = r;
        if (j != null && j.Length >= 5 && j[4] == 1) WindowState = FormWindowState.Maximized;

        cab.Dock = DockStyle.Top;
        topo.Dock = DockStyle.Top;
        status.Dock = DockStyle.Bottom;
        barraReg.Dock = DockStyle.Bottom;
        registro.Dock = DockStyle.Bottom;
        grade.Dock = DockStyle.Fill;
        registro.Height = Tema.E(140);
        registro.ReadOnly = true;
        registro.BorderStyle = BorderStyle.None;
        registro.Font = Tema.Mono12;
        registro.BackColor = Tema.Superficie;
        registro.WordWrap = false;
        registro.DetectUrls = false;
        registro.Visible = regAberto;

        Controls.Add(grade);
        Controls.Add(topo);
        Controls.Add(cab);
        Controls.Add(barraReg);
        Controls.Add(registro);
        Controls.Add(status);   // o encaixe vai do último ao primeiro: status, registro, aba, cabeçalho, topo, grade

        cab.Verificar = delegate { Nucleo.VerificarTodos(true); };
        cab.Compactar = delegate { Telas.Alternar(); };
        cab.Menu = delegate (Point p) { Menus.Mostrar(Menus.Principal(AdicionarPrograma, Telas.Alternar, false), p, true); };
        topo.Busca.Caixa.TextChanged += delegate { Atualizar(); };
        topo.Filtro = delegate (bool a) { soAtencao = a; Atualizar(); };
        grade.PedirMenu += delegate (Programa p, Point pt) { Menus.Mostrar(Menus.Programa(p, this), pt, true); };
        grade.Adicionar += AdicionarPrograma;
        barraReg.Alternar = delegate { MostrarRegistro(!regAberto); };
        barraReg.Limpar = delegate { Nucleo.LimparRegistro(); registro.Clear(); };
        barraReg.Aberto = regAberto;
        RefazerRegistro();
    }

    public void AdicionarPrograma() { Dialogos.Adicionar(this); }

    public void MostrarRegistro(bool sim)
    {
        if (regAberto == sim) return;
        regAberto = sim;
        registro.Visible = sim;
        barraReg.Aberto = sim;
        barraReg.Invalidate();
        Nucleo.Cfg.Registro = sim;
        if (sim) { registro.SelectionStart = registro.TextLength; registro.ScrollToCaret(); }
    }

    /** Recalcula o que a grade mostra (busca, filtro) e redesenha. */
    public void Atualizar()
    {
        string q = topo.Busca.Text.Trim();
        List<Programa> todos = Nucleo.Programas;
        int atencao = todos.Count(Leitura.PedeAtencao);
        IEnumerable<Programa> l = todos;
        if (soAtencao) l = l.Where(Leitura.PedeAtencao);
        if (q.Length > 0) l = l.Where(p => Contem(p.Nome, q) || Contem(p.NomePasta, q) || Contem(p.Tec, q) || Contem(p.Desc, q));
        List<Programa> itens = l.ToList();
        grade.MostrarAdicionar = !soAtencao && q.Length == 0;
        grade.Vazio = null; grade.VazioTexto = null;
        if (itens.Count == 0 && q.Length > 0) { grade.Vazio = "Nenhum programa com “" + q + "”"; grade.VazioTexto = "A busca olha o nome, a pasta, a tecnologia e a descrição."; }
        else if (itens.Count == 0 && soAtencao) { grade.Vazio = "Nenhum programa pede atenção"; grade.VazioTexto = "Tudo em dia com o GitHub e com os executáveis."; }
        grade.Atualizar(itens);
        topo.Atencao = atencao;
        topo.Meta = Meta(todos.Count);
        topo.Invalidate();
        cab.Total = todos.Count;
        cab.Invalidate();
        status.Invalidate();
        barraReg.Invalidate();
    }

    static bool Contem(string s, string q) { return s != null && s.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0; }

    public static string Meta(int n)
    {
        string c = Nucleo.Verificando ? "consultando o GitHub…"
            : Nucleo.Consultado == DateTime.MinValue ? "GitHub ainda não consultado"
            : Nucleo.SemRede ? "sem acesso ao GitHub · última consulta às " + Nucleo.Consultado.ToString("HH:mm")
            : "GitHub consultado às " + Nucleo.Consultado.ToString("HH:mm");
        int o = Nucleo.Ocultos.Count;
        return n + (n == 1 ? " programa" : " programas") + (o > 0 ? " · " + o + (o == 1 ? " oculto" : " ocultos") : "") + " · " + c;
    }

    public void Animar()
    {
        if (Nucleo.Programas.Any(p => p.Ocupado != null)) { grade.Invalidate(); }
    }

    public void Recolorir()
    {
        BackColor = Tema.Fundo;
        registro.BackColor = Tema.Superficie;
        topo.Busca.Recolorir();
        RefazerRegistro();
        foreach (Control c in Controls) c.Invalidate();
    }

    // ---------- registro ----------

    public void RefazerRegistro()
    {
        registro.Clear();
        List<LinhaRegistro> l;
        lock (Nucleo.Registro) l = Nucleo.Registro.ToList();
        Escrever(l);
    }

    public void Escrever(List<LinhaRegistro> linhas)
    {
        if (linhas.Count == 0) return;
        registro.SuspendLayout();
        foreach (LinhaRegistro l in linhas)
        {
            Anexar(l.Hora.ToString("HH:mm:ss") + "  ", Tema.Texto4, false);
            Anexar((l.Programa.Length > 12 ? l.Programa.Substring(0, 12) : l.Programa).PadRight(12) + "  ", Tema.Texto3, false);
            Color c = l.Classe == Classe.Ok ? Tema.Ok : l.Classe == Classe.Alerta ? Tema.Alerta : l.Classe == Classe.Erro ? Tema.Erro : l.Classe == Classe.Cmd ? Tema.Texto1 : Tema.Texto2;
            Anexar((l.Classe == Classe.Cmd ? "> " : "") + l.Texto + "\n", c, l.Classe == Classe.Cmd);
        }
        if (registro.TextLength > 400000) { registro.Select(0, registro.TextLength - 300000); registro.ReadOnly = false; registro.SelectedText = ""; registro.ReadOnly = true; }
        registro.SelectionStart = registro.TextLength;
        registro.ScrollToCaret();
        registro.ResumeLayout();
        barraReg.Invalidate();
        // uma operação começou a escrever: o registro abre sozinho
        if (!regAberto && linhas.Any(x => x.Classe == Classe.Cmd || x.Classe == Classe.Erro)) MostrarRegistro(true);
    }

    Font monoNegrito;
    void Anexar(string s, Color c, bool negrito)
    {
        registro.SelectionStart = registro.TextLength;
        registro.SelectionLength = 0;
        registro.SelectionColor = c;
        if (negrito && monoNegrito == null) monoNegrito = new Font(Tema.Mono12, FontStyle.Bold);
        registro.SelectionFont = negrito ? monoNegrito : Tema.Mono12;
        registro.AppendText(s);
    }

    // ---------- teclado e janela ----------

    protected override bool ProcessCmdKey(ref Message m, Keys k)
    {
        switch (k)
        {
            case Keys.Control | Keys.K: topo.Busca.Caixa.Focus(); topo.Busca.Caixa.SelectAll(); return true;
            case Keys.Control | Keys.N: AdicionarPrograma(); return true;
            case Keys.Control | Keys.M: Telas.Alternar(); return true;
            case Keys.F5: Nucleo.VerificarTodos(true); return true;
            case Keys.Escape:
                if (topo.Busca.Caixa.Focused && topo.Busca.Text.Length > 0) { topo.Busca.Text = ""; return true; }
                if (topo.Busca.Caixa.Focused) { grade.Focus(); return true; }
                break;
            case Keys.Down:
                if (topo.Busca.Caixa.Focused) { grade.Focus(); return true; }
                break;
        }
        return base.ProcessCmdKey(ref m, k);
    }

    public void GuardarPosicao()
    {
        Rectangle r = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        Nucleo.Cfg.Janela = new[] { r.X, r.Y, r.Width, r.Height, WindowState == FormWindowState.Maximized ? 1 : 0 };
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Telas.MsgMostrar) { Telas.TrazerParaFrente(); return; }
        base.WndProc(ref m);
    }
}

/** Cabeçalho (.g-cab): marca, nome da pasta e os botões verificar, compactar e menu. */
class Cabecalho : Desenho
{
    public Action Verificar, Compactar;
    public Action<Point> Menu;
    public int Total;

    public Cabecalho() { Height = Tema.E(52); }

    protected override void Desenhar(Graphics g)
    {
        g.Clear(Tema.Cab);
        Tema.Retangulo(g, new Rectangle(0, Height - 1, Width, 1), Tema.CabBorda);
        int x = Tema.E(16), cy = Height / 2;
        Rectangle logo = new Rectangle(x, cy - Tema.E(14), Tema.E(28), Tema.E(28));
        Tema.Caixa(g, logo, Tema.CabMarca, Color.Empty, Tema.E(6));
        Tema.Icone(g, "dock", logo.X + logo.Width / 2f, logo.Y + logo.Height / 2f, Tema.E(18), Tema.CabSobreMarca, 1.8f);
        x = logo.Right + Tema.E(9);
        Font marca = new Font(Tema.F15s.FontFamily, 11.25f, FontStyle.Bold);
        int w = Tema.Largura("Dock", marca);
        Tema.Texto(g, "Dock", marca, Tema.CabTexto1, new Rectangle(x, 0, w + 2, Height));
        marca.Dispose();
        x += w + Tema.E(14);
        Tema.Retangulo(g, new Rectangle(x, cy - Tema.E(11), 1, Tema.E(22)), Tema.CabBordaForte);
        x += Tema.E(15);
        int wn = Tema.Largura("Scripts", Tema.F13s);
        Tema.Texto(g, "Scripts", Tema.F13s, Tema.CabTexto1, new Rectangle(x, 0, wn + 2, Height));
        x += wn + Tema.E(10);

        // à direita: aviso, verificar, compactar, menu
        int d = Width - Tema.E(12);
        Rectangle bMenu = new Rectangle(d - Tema.E(34), cy - Tema.E(17), Tema.E(34), Tema.E(34));
        Rectangle bComp = new Rectangle(bMenu.X - Tema.E(34), bMenu.Y, Tema.E(34), Tema.E(34));
        Rectangle bVer = new Rectangle(bComp.X - Tema.E(34), bMenu.Y, Tema.E(34), Tema.E(34));
        bool consultando = Nucleo.Verificando;
        if (consultando)
        {
            Desenhos.Girando(g, bVer.X + bVer.Width / 2f, bVer.Y + bVer.Height / 2f, Tema.E(16), Tema.CabTexto2, 1.5f);
            Registrar("ver", bVer, null, "Consultando o GitHub…", false);
        }
        else
        {
            Desenhos.BotaoIcone(g, bVer, "verificar", EmCima("ver"), true, Tema.CabTexto2, Tema.CabTexto1, Tema.CabRealce);
            Registrar("ver", bVer, Verificar, "Verificar todos (F5)", true);
        }
        Desenhos.BotaoIcone(g, bComp, "compactar", EmCima("comp"), true, Tema.CabTexto2, Tema.CabTexto1, Tema.CabRealce);
        Registrar("comp", bComp, Compactar, "Dock compacto (Ctrl M)", true);
        Desenhos.BotaoIcone(g, bMenu, "menu", EmCima("menu"), true, Tema.CabTexto2, Tema.CabTexto1, Tema.CabRealce);
        Registrar("menu", bMenu, delegate { if (Menu != null) Menu(PointToScreen(new Point(bMenu.Right, bMenu.Bottom + Tema.E(4)))); }, "Menu", true);

        string meta = Catalogo.Raiz;
        if (Nucleo.SemRede)
        {
            string av = "sem acesso ao GitHub";
            int wa = Tema.Largura(av, Tema.F12) + Tema.E(18);
            Rectangle ra = new Rectangle(bVer.X - Tema.E(12) - wa, 0, wa, Height);
            Tema.Icone(g, "alerta", ra.X + Tema.E(6), cy, Tema.E(13), Tema.CabErro, 1.6f);
            Tema.Texto(g, av, Tema.F12, Tema.CabErro, new Rectangle(ra.X + Tema.E(18), 0, wa, Height));
            d = ra.X - Tema.E(12);
        }
        else d = bVer.X - Tema.E(12);
        Tema.Texto(g, meta, Tema.F12, Tema.CabTexto3, new Rectangle(x, 0, Math.Max(0, d - x), Height), TextFormatFlags.PathEllipsis);
    }
}

/** Topo (.g-topo): "Programas", a linha de situação, a busca e o filtro Todos / Pedem atenção. */
class Topo : Desenho
{
    public readonly Campo Busca = new Campo("busca", "Ctrl K", false);
    public Action<bool> Filtro;
    public string Meta = "";
    public int Atencao;
    bool atencao;

    public Topo()
    {
        Height = Tema.E(16 + 28 + 18 + 12);
        Busca.Width = Tema.E(220);
        Desenhos.Dica(Busca.Caixa, "Buscar programa");
        Controls.Add(Busca);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        Busca.Location = new Point(Width - Tema.E(20) - LarguraSeg() - Tema.E(8) - Busca.Width, Tema.E(20));
    }

    int LarguraSeg()
    {
        return Tema.E(4 + 2) + Tema.Largura("Todos", Tema.F12s) + Tema.E(20) + Tema.Largura("Pedem atenção", Tema.F12s) + Tema.E(20 + 6 + 20);
    }

    protected override void Desenhar(Graphics g)
    {
        g.Clear(Tema.Fundo);
        int x = Tema.E(20);
        Tema.Texto(g, "Programas", Tema.F20s, Tema.Texto1, new Rectangle(x, Tema.E(16), Width / 2, Tema.E(28)));

        // Atualizar tudo, ao lado do título: em destaque quando algum programa tem o que fazer
        int pend = Nucleo.Pendentes;
        bool rodando = Nucleo.AtualizandoTudo;
        string rot = rodando ? "Atualizando tudo…" : pend > 0 ? "Atualizar tudo · " + pend : "Atualizar tudo";
        Rectangle bt = new Rectangle(x + Tema.Largura("Programas", Tema.F20s) + Tema.E(16), Tema.E(17), Desenhos.LarguraBotao(rot, "atualizar", true), Tema.E(26));
        Desenhos.Botao(g, bt, rot, "atualizar", pend > 0 ? Estilo.Sugerida : Estilo.Normal, true, EmCima("tudo"), Apertada == "tudo", !rodando, Tema.Fundo);
        Registrar("tudo", bt, delegate { Nucleo.AtualizarTudo(); }, "Busca no GitHub e, em cada programa, atualiza, envia e gera o exe", !rodando);
        Tema.Texto(g, Meta, Tema.F12, Tema.Texto3, new Rectangle(x, Tema.E(44), Busca.Left - x - Tema.E(12), Tema.E(18)));

        // segmentado
        int ws = LarguraSeg();
        Rectangle seg = new Rectangle(Width - Tema.E(20) - ws, Tema.E(20), ws, Tema.E(30));
        Tema.Caixa(g, seg, Tema.Superficie2, Color.Empty, Tema.E(4));
        int w1 = Tema.Largura("Todos", Tema.F12s) + Tema.E(20);
        Rectangle a = new Rectangle(seg.X + Tema.E(2), seg.Y + Tema.E(2), w1, Tema.E(26));
        Rectangle b = new Rectangle(a.Right + Tema.E(2), a.Y, seg.Right - Tema.E(2) - a.Right - Tema.E(2), Tema.E(26));
        Segmento(g, a, "Todos", !atencao, "todos", null);
        Segmento(g, b, "Pedem atenção", atencao, "atencao", Atencao.ToString());
        Registrar("todos", a, delegate { atencao = false; if (Filtro != null) Filtro(false); Invalidate(); }, null, true);
        Registrar("atencao", b, delegate { atencao = true; if (Filtro != null) Filtro(true); Invalidate(); }, null, true);
    }

    void Segmento(Graphics g, Rectangle r, string texto, bool ativo, string id, string contagem)
    {
        if (ativo)
        {
            Tema.Caixa(g, r, Tema.Superficie, Tema.BordaForte, Tema.E(3));
        }
        Color c = ativo ? Tema.Texto1 : EmCima(id) ? Tema.Texto1 : Tema.Texto3;
        Font f = ativo ? Tema.F12s : Tema.F12s;
        int tw = Tema.Largura(texto, f);
        int cw = contagem != null ? Tema.E(6) + Tema.E(20) : 0;
        int x = r.X + (r.Width - tw - cw) / 2;
        Tema.Texto(g, texto, f, c, new Rectangle(x, r.Y, tw + 2, r.Height));
        if (contagem != null)
        {
            Rectangle k = new Rectangle(x + tw + Tema.E(6), r.Y + (r.Height - Tema.E(18)) / 2, Tema.E(20), Tema.E(18));
            bool alerta = Atencao > 0;
            Tema.Caixa(g, k, alerta ? Tema.AlertaFundo : (ativo ? Tema.Superficie2 : Tema.Superficie), Color.Empty, Tema.E(4));
            Tema.Texto(g, contagem, Tema.F11s, alerta ? Tema.Alerta : Tema.Texto3, k, TextFormatFlags.HorizontalCenter);
        }
    }
}

/** A aba do Registro: título com contagem e os botões limpar e abrir/fechar. */
class BarraRegistro : Desenho
{
    public Action Alternar, Limpar;
    public bool Aberto;

    public BarraRegistro() { Height = Tema.E(34); }

    protected override void Desenhar(Graphics g)
    {
        g.Clear(Tema.Superficie);
        Tema.Retangulo(g, new Rectangle(0, 0, Width, 1), Tema.Borda);
        if (Aberto) Tema.Retangulo(g, new Rectangle(0, Height - 1, Width, 1), Tema.Borda);
        int n;
        lock (Nucleo.Registro) n = Nucleo.Registro.Count;
        int x = Tema.E(16);
        Color c = Aberto || EmCima("aba") ? Tema.Texto1 : Tema.Texto3;
        Font f = Aberto ? Tema.F13s : Tema.F13;
        Tema.Icone(g, "terminal", x + Tema.E(7), Height / 2f, Tema.E(14), c, 1.5f);
        int tw = Tema.Largura("Registro", f);
        Tema.Texto(g, "Registro", f, c, new Rectangle(x + Tema.E(20), 0, tw + 2, Height));
        int cx = x + Tema.E(20) + tw + Tema.E(6);
        string cont = n.ToString();
        Rectangle k = new Rectangle(cx, (Height - Tema.E(18)) / 2, Math.Max(Tema.E(20), Tema.Largura(cont, Tema.F11) + Tema.E(8)), Tema.E(18));
        Tema.Caixa(g, k, Tema.Superficie2, Color.Empty, Tema.E(4));
        Tema.Texto(g, cont, Tema.F11, Tema.Texto3, k, TextFormatFlags.HorizontalCenter);
        Rectangle aba = new Rectangle(x - Tema.E(4), 0, k.Right - x + Tema.E(8), Height);
        if (Aberto) Tema.Retangulo(g, new Rectangle(aba.X, Height - Tema.E(2), aba.Width, Tema.E(2)), Tema.Texto1);
        Registrar("aba", aba, Alternar, Aberto ? "Fechar o registro" : "Abrir o registro", true);

        Rectangle bAbre = new Rectangle(Width - Tema.E(12) - Tema.E(30), (Height - Tema.E(30)) / 2, Tema.E(30), Tema.E(30));
        Rectangle bLimpa = new Rectangle(bAbre.X - Tema.E(30), bAbre.Y, Tema.E(30), Tema.E(30));
        Desenhos.BotaoIcone(g, bLimpa, "remover", EmCima("limpa"), n > 0, Tema.Texto2, Tema.Texto1, Tema.Superficie2);
        Registrar("limpa", bLimpa, Limpar, "Limpar o registro", n > 0);
        if (EmCima("abre")) Tema.Caixa(g, bAbre, Tema.Superficie2, Color.Empty, Tema.E(4));
        GraphicsState s = g.Save();
        g.TranslateTransform(bAbre.X + bAbre.Width / 2f, bAbre.Y + bAbre.Height / 2f);
        if (Aberto) g.RotateTransform(180);
        Tema.Icone(g, "frente", 0, 0, Tema.E(16), EmCima("abre") ? Tema.Texto1 : Tema.Texto2, 1.5f);
        g.Restore(s);
        Registrar("abre", bAbre, Alternar, Aberto ? "Fechar o registro" : "Abrir o registro", true);
    }
}

/** Barra de status (.g-status). */
class BarraStatus : Desenho
{
    public BarraStatus() { Height = Tema.E(26); }

    protected override void Desenhar(Graphics g)
    {
        g.Clear(Tema.Superficie);
        Tema.Retangulo(g, new Rectangle(0, 0, Width, 1), Tema.Borda);
        List<Programa> l = Nucleo.Programas;
        int x = Tema.E(12);
        x = Par(g, x, l.Count.ToString(), l.Count == 1 ? "programa" : "programas");
        int a = l.Count(Leitura.PedeAtencao);
        x = Par(g, x, a.ToString(), a == 1 ? "pede atenção" : "pedem atenção");
        int oc = l.Count(p => p.Ocupado != null);
        if (oc > 0) x = Par(g, x, oc.ToString(), "trabalhando");
        string dir = Nucleo.Verificando ? "consultando o GitHub…" : Nucleo.Consultado == DateTime.MinValue ? "" : (Nucleo.SemRede ? "sem acesso · " : "consultado às ") + Nucleo.Consultado.ToString("HH:mm");
        Tema.Texto(g, dir, Tema.F11s, Tema.Texto3, new Rectangle(0, 0, Width - Tema.E(12), Height), TextFormatFlags.Right);
    }

    int Par(Graphics g, int x, string b, string t)
    {
        int wb = Tema.Largura(b, Tema.F11s);
        Font fb = new Font(Tema.F11s, Tema.F11s.Style | FontStyle.Bold);
        Tema.Texto(g, b, fb, Tema.Texto2, new Rectangle(x, 0, wb + 4, Height));
        fb.Dispose();
        x += wb + Tema.E(4);
        int wt = Tema.Largura(t, Tema.F11s);
        Tema.Texto(g, t, Tema.F11s, Tema.Texto3, new Rectangle(x, 0, wt + 2, Height));
        return x + wt + Tema.E(16);
    }
}
