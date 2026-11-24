// Peças da tela no Grafite, desenhadas à mão: a base Desenho (zonas clicáveis com hover), o botão, o campo de texto
// e o desenho comum de botões, logos e marcas usado pelos cartões, pela janela compacta e pelos diálogos.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

enum Estilo { Normal, Primario, Sugerida, Perigo }

/** Uma área clicável registrada durante o desenho. */
class Zona
{
    public string Id; public Rectangle R; public Action Clique; public string Dica; public bool Ativa = true;
    public object Dado;
}

/** Controle desenhado à mão. Cada OnPaint registra as zonas (botões) que desenhou; o hover e o clique saem delas. */
class Desenho : Control
{
    protected readonly List<Zona> Zonas = new List<Zona>();
    protected string Sobre, Apertada;
    static readonly ToolTip dicas = new ToolTip();
    string dicaAtual;

    public Desenho()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        DoubleBuffered = true;
    }

    protected Zona Registrar(string id, Rectangle r, Action clique, string dica, bool ativa)
    {
        Zona z = new Zona(); z.Id = id; z.R = r; z.Clique = clique; z.Dica = dica; z.Ativa = ativa;
        Zonas.Add(z);
        return z;
    }

    protected bool EmCima(string id) { return Sobre == id && Enabled; }

    protected override void OnPaint(PaintEventArgs e)
    {
        Zonas.Clear();
        Tema.Suave(e.Graphics);
        Desenhar(e.Graphics);
    }

    protected virtual void Desenhar(Graphics g) { }

    protected Zona ZonaEm(Point p)
    {
        for (int i = Zonas.Count - 1; i >= 0; i--) if (Zonas[i].R.Contains(p)) return Zonas[i];
        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Zona z = ZonaEm(e.Location);
        string id = z == null ? null : z.Id;
        if (id != Sobre) { Sobre = id; Invalidate(); }
        string dica = z == null ? null : z.Dica;
        if (dica != dicaAtual) { dicaAtual = dica; dicas.SetToolTip(this, dica); }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (Sobre != null) { Sobre = null; Invalidate(); }
        dicaAtual = null;
        dicas.SetToolTip(this, null);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Zona z = ZonaEm(e.Location);
        Apertada = e.Button == MouseButtons.Left && z != null ? z.Id : null;
        if (Apertada != null) Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        Zona z = ZonaEm(e.Location);
        string ap = Apertada;
        Apertada = null;
        if (e.Button == MouseButtons.Left && z != null && z.Id == ap && z.Ativa && z.Clique != null) { Invalidate(); z.Clique(); }
        else if (ap != null) Invalidate();
    }
}

static class Desenhos
{
    public static Color Mistura(Color a, Color b, float t)
    {
        return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }

    /** Largura de um botão (.g-botao) com este texto e ícone. */
    public static int LarguraBotao(string texto, string icone, bool compacto)
    {
        int pad = Tema.E(compacto ? 8 : 12);
        int w = pad * 2 + Tema.Largura(texto, compacto ? Tema.F12s : Tema.F13s);
        if (icone != null) w += Tema.E(14) + Tema.E(6);
        return w;
    }

    /** O .g-botao: 30 px (compacto 26), raio 4, fio borda-forte; primário em acento; sugerida em acento-fundo. */
    public static void Botao(Graphics g, Rectangle r, string texto, string icone, Estilo estilo, bool compacto, bool hover, bool apertado, bool ativo, Color fundoAtras)
    {
        Color fundo, fio, cor;
        switch (estilo)
        {
            case Estilo.Primario:
                fundo = hover ? Tema.AcentoHover : Tema.Acento; fio = fundo; cor = Color.White; break;
            case Estilo.Perigo:
                fundo = hover ? Mistura(Tema.Erro, Color.Black, 0.12f) : Tema.Erro; fio = fundo; cor = Color.White; break;
            case Estilo.Sugerida:
                fundo = hover ? Mistura(Tema.AcentoFundo, Tema.Acento, 0.1f) : Tema.AcentoFundo; fio = Tema.Acento; cor = Tema.Acento; break;
            default:
                fundo = hover ? Tema.Superficie2 : Tema.Superficie; fio = hover ? Tema.Texto4 : Tema.BordaForte; cor = Tema.Texto1; break;
        }
        if (apertado && hover) fundo = Mistura(fundo, Color.Black, 0.05f);
        if (!ativo) { fundo = Mistura(fundo, fundoAtras, 0.5f); fio = Mistura(fio, fundoAtras, 0.5f); cor = Mistura(cor, fundoAtras, 0.5f); }
        Tema.Caixa(g, r, fundo, fio, Tema.E(4));
        Font f = estilo == Estilo.Normal ? (compacto ? Tema.F12 : Tema.F13) : (compacto ? Tema.F12s : Tema.F13s);
        if (estilo == Estilo.Normal) f = compacto ? Tema.F12s : Tema.F13s;
        int tw = Tema.Largura(texto, f);
        int iw = icone != null ? Tema.E(14) + Tema.E(6) : 0;
        int x = r.X + (r.Width - tw - iw) / 2;
        if (icone != null) Tema.Icone(g, icone, x + Tema.E(7), r.Y + r.Height / 2f, Tema.E(14), cor, 1.5f);
        Tema.Texto(g, texto, f, cor, new Rectangle(x + iw, r.Y, tw + 2, r.Height));
    }

    /** O .g-icone: quadrado de 34 (ou 30), hover em superficie-2. */
    public static void BotaoIcone(Graphics g, Rectangle r, string icone, bool hover, bool ativo, Color cor, Color corHover, Color fundoHover)
    {
        if (hover && ativo) Tema.Caixa(g, r, fundoHover, Color.Empty, Tema.E(4));
        Color c = !ativo ? Desenhos.Mistura(cor, Tema.Superficie, 0.5f) : hover ? corHover : cor;
        Tema.Icone(g, icone, r.X + r.Width / 2f, r.Y + r.Height / 2f, Tema.E(16), c, 1.5f);
    }

    public static string IconeDaAcao(string acao)
    {
        switch (acao) { case "enviar": return "enviar"; case "gerar": return "gerar"; default: return "atualizar"; }
    }

    /** O logo do programa: quadrado em cab com o desenho em branco; fora do git, em superficie-2 com fio. */
    public static void Logo(Graphics g, Programa p, Rectangle r, float raio, float icone, float traco)
    {
        bool claro = !p.NoGit;
        Tema.Caixa(g, r, claro ? Tema.Superficie2 : Tema.Cab, claro ? Tema.BordaForte : Color.Empty, raio);
        Tema.Icone(g, p.Logo ?? (p.EhDock ? "dock" : "pasta"), r.X + r.Width / 2f, r.Y + r.Height / 2f, icone, claro ? Tema.Texto2 : Color.White, traco);
    }

    /** A marca no canto do logo: o que pede ação, ou o círculo girando enquanto trabalha. */
    public static void Marca(Graphics g, Programa p, Rectangle logo, int lado)
    {
        int anel = Tema.E(2);
        Rectangle m = new Rectangle(logo.Right + Tema.E(4) - lado, logo.Bottom + Tema.E(4) - lado, lado, lado);
        if (p.Ocupado != null)
        {
            Circulo(g, Rectangle.Inflate(m, anel, anel), Tema.Superficie);
            Circulo(g, m, Tema.Superficie);
            Girando(g, m.X + lado / 2f, m.Y + lado / 2f, lado, Tema.Texto2, 2f);
            return;
        }
        Nivel n;
        string ic = Leitura.Marca(p, out n);
        if (ic == null) return;
        Circulo(g, Rectangle.Inflate(m, anel, anel), Tema.Superficie);
        Circulo(g, m, Tema.DeNivel(n));
        Tema.Icone(g, ic, m.X + lado / 2f, m.Y + lado / 2f, lado * 10f / 16f, Color.White, 2.4f);
    }

    public static void Circulo(Graphics g, Rectangle r, Color c)
    {
        using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, r);
    }

    /** O ícone "carrega" girando (o ângulo vem do relógio da animação). */
    public static void Girando(Graphics g, float cx, float cy, float lado, Color cor, float traco)
    {
        GraphicsState s = g.Save();
        g.TranslateTransform(cx, cy);
        g.RotateTransform(Animacao.Angulo);
        Tema.Icone(g, "carrega", 0, 0, lado, cor, traco);
        g.Restore(s);
    }

    /** Ícone de estado (ou o círculo girando, se for "carrega"). */
    public static void IconeEstado(Graphics g, string icone, float cx, float cy, float lado, Color cor)
    {
        if (icone == "carrega") Girando(g, cx, cy, lado, cor, 1.6f);
        else Tema.Icone(g, icone, cx, cy, lado, cor, 1.6f);
    }

    public static Color CorEstado(Estado e)
    {
        return e.Nivel == Nivel.Neutro ? Tema.Texto2 : Tema.DeNivel(e.Nivel);
    }

    // ---------- janelas sem moldura ----------

    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int valor, int tamanho);

    /** Arrasta a janela como se fosse a barra de título. */
    public static void Arrastar(Form f)
    {
        ReleaseCapture();
        SendMessage(f.Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
    }

    /** Cantos arredondados do Windows 11 (sem efeito nas versões anteriores). */
    public static void Arredondar(Form f)
    {
        try { int v = 2; DwmSetWindowAttribute(f.Handle, 33, ref v, 4); } catch { }
    }

    public const int EM_SETCUEBANNER = 0x1501;
    public static void Dica(TextBox t, string texto)
    {
        if (t.IsHandleCreated) SendMessage(t.Handle, EM_SETCUEBANNER, (IntPtr)1, Marshal.StringToHGlobalUni(texto ?? ""));
        else t.HandleCreated += delegate { SendMessage(t.Handle, EM_SETCUEBANNER, (IntPtr)1, Marshal.StringToHGlobalUni(texto ?? "")); };
    }
}

/** Relógio único da tela: gira os indicadores e junta os redesenhos pedidos de outras threads. */
static class Animacao
{
    public static float Angulo;
}

/** O .g-botao como controle de verdade (foco, Enter e espaço), para os diálogos. */
class Botao : Desenho
{
    public Estilo Estilo;
    public string Icone;
    public bool Compacto;
    bool apertando;

    public Botao(string texto, Estilo estilo)
    {
        Text = texto; Estilo = estilo;
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
        Ajustar();
    }

    public void Ajustar()
    {
        Size = new Size(Math.Max(Tema.E(80), Desenhos.LarguraBotao(Text, Icone, Compacto)), Tema.E(Compacto ? 26 : 30));
    }

    protected override void Desenhar(Graphics g)
    {
        Color atras = Parent != null ? Parent.BackColor : Tema.Superficie;
        g.Clear(atras);
        Rectangle r = new Rectangle(0, 0, Width, Height);
        bool sobre = ClientRectangle.Contains(PointToClient(Cursor.Position));
        Desenhos.Botao(g, r, Text, Icone, Estilo, Compacto, sobre && Enabled, apertando, Enabled, atras);
        if (Focused && ShowFocusCues)
            using (Pen p = new Pen(Tema.Acento, Tema.E(2)))
            using (GraphicsPath gp = Tema.Arredondado(new RectangleF(1, 1, Width - 2, Height - 2), Tema.E(4))) g.DrawPath(p, gp);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { apertando = true; Focus(); Invalidate(); } }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); apertando = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
    protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

    protected override bool IsInputKey(Keys k) { return k == Keys.Enter || k == Keys.Space || base.IsInputKey(k); }
    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) OnClick(EventArgs.Empty);
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Form f = FindForm();
        if (f != null && DialogResult != DialogResult.None) { f.DialogResult = DialogResult; }
    }

    public DialogResult DialogResult = DialogResult.None;
}

/** Campo de texto do Grafite (.g-busca / campos dos diálogos): fio borda-forte, foco em acento com anel. */
class Campo : Desenho
{
    public readonly TextBox Caixa = new TextBox();
    public string Icone, Atalho;
    public bool Multilinha;

    public Campo(string icone, string atalho, bool multilinha)
    {
        Icone = icone; Atalho = atalho; Multilinha = multilinha;
        Caixa.BorderStyle = BorderStyle.None;
        Caixa.Font = Tema.F13;
        Caixa.ForeColor = Tema.Texto1;
        Caixa.BackColor = Tema.Superficie;
        Caixa.Multiline = multilinha;
        if (multilinha) { Caixa.ScrollBars = ScrollBars.Vertical; Caixa.AcceptsReturn = true; }
        Controls.Add(Caixa);
        Caixa.GotFocus += delegate { Invalidate(); };
        Caixa.LostFocus += delegate { Invalidate(); };
        Height = Tema.E(multilinha ? 90 : 30);
        Cursor = Cursors.IBeam;
    }

    public override string Text { get { return Caixa.Text; } set { Caixa.Text = value; } }

    protected override void OnClick(EventArgs e) { base.OnClick(e); Caixa.Focus(); }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int esq = Tema.E(Icone != null ? 30 : 9);
        int dir = Tema.E(8) + (Atalho != null ? Tema.Largura(Atalho, Tema.F11) + Tema.E(12) : 0);
        if (Multilinha) Caixa.SetBounds(esq, Tema.E(6), Width - esq - dir, Height - Tema.E(12));
        else
        {
            int h = Caixa.PreferredHeight;
            Caixa.SetBounds(esq, (Height - h) / 2, Width - esq - dir, h);
        }
    }

    protected override void Desenhar(Graphics g)
    {
        Color atras = Parent != null ? Parent.BackColor : Tema.Fundo;
        g.Clear(atras);
        bool foco = Caixa.Focused;
        Rectangle r = new Rectangle(Tema.E(3), Tema.E(3), Width - Tema.E(6), Height - Tema.E(6));
        r = new Rectangle(0, 0, Width, Height);
        if (foco)
            using (Pen p = new Pen(Tema.AcentoFundo, Tema.E(3)))
            using (GraphicsPath gp = Tema.Arredondado(new RectangleF(1.5f, 1.5f, Width - 3, Height - 3), Tema.E(4))) g.DrawPath(p, gp);
        Rectangle dentro = foco ? Rectangle.Inflate(r, -Tema.E(2), -Tema.E(2)) : r;
        Tema.Caixa(g, foco ? r : r, Tema.Superficie, foco ? Tema.Acento : Tema.BordaForte, Tema.E(4));
        if (Icone != null) Tema.Icone(g, Icone, Tema.E(17), Multilinha ? Tema.E(15) : Height / 2f, Tema.E(14), Tema.Texto3, 1.5f);
        if (Atalho != null)
        {
            int w = Tema.Largura(Atalho, Tema.F11) + Tema.E(8);
            Rectangle k = new Rectangle(Width - Tema.E(6) - w, (Height - Tema.E(18)) / 2, w, Tema.E(18));
            Tema.Caixa(g, k, Tema.Superficie2, Tema.Borda, Tema.E(3));
            Tema.Texto(g, Atalho, Tema.F11, Tema.Texto3, k, TextFormatFlags.HorizontalCenter);
        }
    }

    public void Recolorir()
    {
        Caixa.ForeColor = Tema.Texto1; Caixa.BackColor = Tema.Superficie; Invalidate();
    }
}
