// Vista compacta: a "telinha" de 380 px, sempre por cima. Uma linha por programa com logo, nome, resumo e a ação
// que resolve. Clique abre o programa; clique direito ou ⋯ abre o menu.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

class JanelaCompacta : Form
{
    readonly Lista lista = new Lista();

    public JanelaCompacta()
    {
        Text = "Dock";
        FormBorderStyle = FormBorderStyle.None;
        AutoScaleMode = AutoScaleMode.None;
        TopMost = true;
        ShowInTaskbar = true;
        StartPosition = FormStartPosition.Manual;
        BackColor = Tema.BordaForte;
        Padding = new Padding(1);
        KeyPreview = true;
        try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        lista.Dock = DockStyle.Fill;
        Controls.Add(lista);
        lista.Janela = this;
        Ajustar();
        int[] c = Nucleo.Cfg.Compacta;
        Rectangle area = Screen.PrimaryScreen.WorkingArea;
        Point p = c != null && c.Length >= 2 ? new Point(c[0], c[1]) : new Point(area.Right - Width - Tema.E(16), area.Bottom - Height - Tema.E(16));
        if (!Screen.AllScreens.Any(s => s.WorkingArea.Contains(new Point(p.X + Width / 2, p.Y + Tema.E(20))))) p = new Point(area.Right - Width - Tema.E(16), area.Bottom - Height - Tema.E(16));
        Location = p;
    }

    protected override CreateParams CreateParams
    {
        get { CreateParams c = base.CreateParams; c.ClassStyle |= 0x20000; return c; }   // sombra
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Desenhos.Arredondar(this); }

    /** Altura conforme o número de programas, até 80% da tela (o resto rola). */
    public void Ajustar()
    {
        Rectangle area = Screen.FromPoint(Location).WorkingArea;
        int h = 2 + lista.AlturaDesejada();
        h = Math.Min(h, area.Height * 8 / 10);
        Size = new Size(Tema.E(380), h);
        if (Bottom > area.Bottom) Top = Math.Max(area.Top, area.Bottom - Height);
    }

    public void Atualizar() { Ajustar(); lista.Invalidate(); }
    public void Animar() { if (Nucleo.Verificando || Nucleo.Programas.Any(p => p.Ocupado != null)) lista.Invalidate(); }
    public void Recolorir() { BackColor = Tema.BordaForte; lista.Invalidate(); }

    public void GuardarPosicao() { Nucleo.Cfg.Compacta = new[] { Left, Top }; }

    protected override bool ProcessCmdKey(ref Message m, Keys k)
    {
        switch (k)
        {
            case Keys.Control | Keys.M: Telas.Alternar(); return true;
            case Keys.F5: Nucleo.VerificarTodos(true); return true;
            case Keys.Control | Keys.N: Dialogos.Adicionar(this); return true;
        }
        return base.ProcessCmdKey(ref m, k);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Telas.MsgMostrar) { Telas.TrazerParaFrente(); return; }
        base.WndProc(ref m);
    }
}

class Lista : Desenho
{
    public JanelaCompacta Janela;
    int rolagem;
    const int Cab = 40, Linha = 48, Rodape = 28;

    public int AlturaDesejada() { return Tema.E(Cab) + Tema.E(Linha) * Math.Max(1, Nucleo.Programas.Count) + Tema.E(Rodape); }

    protected override void Desenhar(Graphics g)
    {
        g.Clear(Tema.Superficie);
        List<Programa> l = Nucleo.Programas;
        int cab = Tema.E(Cab), lh = Tema.E(Linha), rod = Tema.E(Rodape);
        int area = Height - cab - rod;
        int total = lh * l.Count;
        rolagem = Math.Max(0, Math.Min(rolagem, total - area));

        // linhas
        g.SetClip(new Rectangle(0, cab, Width, area));
        for (int i = 0; i < l.Count; i++)
        {
            Rectangle r = new Rectangle(0, cab + i * lh - rolagem, Width, lh);
            if (r.Bottom < cab || r.Top > cab + area) continue;
            LinhaPrograma(g, l[i], i, r);
        }
        if (l.Count == 0) Tema.Texto(g, "Nenhum programa na pasta Scripts.", Tema.F12, Tema.Texto3, new Rectangle(Tema.E(12), cab, Width, lh));
        g.ResetClip();

        // cabeçalho (arrastável)
        Tema.Retangulo(g, new Rectangle(0, 0, Width, cab), Tema.Cab);
        int cy = cab / 2;
        Rectangle logo = new Rectangle(Tema.E(10), cy - Tema.E(11), Tema.E(22), Tema.E(22));
        Tema.Caixa(g, logo, Tema.CabMarca, Color.Empty, Tema.E(5));
        Tema.Icone(g, "dock", logo.X + logo.Width / 2f, logo.Y + logo.Height / 2f, Tema.E(14), Tema.CabSobreMarca, 1.8f);
        Tema.Texto(g, "Dock", Tema.F13s, Tema.CabTexto1, new Rectangle(logo.Right + Tema.E(8), 0, Tema.E(60), cab));
        Rectangle bFechar = new Rectangle(Width - Tema.E(4) - Tema.E(30), cy - Tema.E(15), Tema.E(30), Tema.E(30));
        Rectangle bBand = new Rectangle(bFechar.X - Tema.E(30), bFechar.Y, Tema.E(30), Tema.E(30));
        Rectangle bExp = new Rectangle(bBand.X - Tema.E(30), bFechar.Y, Tema.E(30), Tema.E(30));
        Rectangle bMenu = new Rectangle(bExp.X - Tema.E(30), bFechar.Y, Tema.E(30), Tema.E(30));
        Rectangle bVer = new Rectangle(bMenu.X - Tema.E(30), bFechar.Y, Tema.E(30), Tema.E(30));
        if (Nucleo.Verificando)
        {
            Desenhos.Girando(g, bVer.X + bVer.Width / 2f, bVer.Y + bVer.Height / 2f, Tema.E(16), Tema.CabTexto2, 1.5f);
            Registrar("ver", bVer, null, "Consultando o GitHub…", false);
        }
        else
        {
            Desenhos.BotaoIcone(g, bVer, "verificar", EmCima("ver"), true, Tema.CabTexto2, Tema.CabTexto1, Tema.CabRealce);
            Registrar("ver", bVer, delegate { Nucleo.VerificarTodos(true); }, "Verificar todos (F5)", true);
        }
        Desenhos.BotaoIcone(g, bMenu, "menu", EmCima("menu"), true, Tema.CabTexto2, Tema.CabTexto1, Tema.CabRealce);
        Registrar("menu", bMenu, delegate { Menus.Mostrar(Menus.Principal(delegate { Dialogos.Adicionar(Janela); }, Telas.Alternar, true), PointToScreen(new Point(bMenu.Right, bMenu.Bottom + Tema.E(4))), true); }, "Menu", true);
        Desenhos.BotaoIcone(g, bExp, "expandir", EmCima("exp"), true, Tema.CabTexto2, Tema.CabTexto1, Tema.CabRealce);
        Registrar("exp", bExp, Telas.Alternar, "Dock expandido (Ctrl M)", true);
        Desenhos.BotaoIcone(g, bBand, "bandeja", EmCima("band"), true, Tema.CabTexto2, Tema.CabTexto1, Tema.CabRealce);
        Registrar("band", bBand, Telas.ParaBandeja, "Esconder na bandeja", true);
        Desenhos.BotaoIcone(g, bFechar, "fechar", EmCima("fechar"), true, Tema.CabTexto2, Tema.CabTexto1, Tema.CabRealce);
        Registrar("fechar", bFechar, delegate { Janela.Close(); }, "Fechar o Dock", true);

        // rodapé
        Rectangle rr = new Rectangle(0, Height - rod, Width, rod);
        Tema.Retangulo(g, rr, Tema.Realce);
        Tema.Retangulo(g, new Rectangle(0, rr.Y, Width, 1), Tema.Borda);
        int a = l.Count(Leitura.PedeAtencao);
        string esq = a == 0 ? "tudo em dia" : a + (a == 1 ? " pede atenção" : " pedem atenção");
        Tema.Texto(g, esq, Tema.F11s, a == 0 ? Tema.Texto3 : Tema.Alerta, new Rectangle(Tema.E(12), rr.Y, Width / 2, rod));
        // Atualizar tudo, à direita do rodapé; a hora da consulta logo antes
        int pend = Nucleo.Pendentes;
        bool rodando = Nucleo.AtualizandoTudo;
        string rot = rodando ? "Atualizando tudo…" : "Atualizar tudo";
        int wb = Desenhos.LarguraBotao(rot, null, true);
        Rectangle bt = new Rectangle(Width - Tema.E(4) - wb, rr.Y + (rod - Tema.E(22)) / 2, wb, Tema.E(22));
        Desenhos.Botao(g, bt, rot, null, pend > 0 ? Estilo.Sugerida : Estilo.Normal, true, EmCima("tudo"), Apertada == "tudo", !rodando, Tema.Realce);
        Registrar("tudo", bt, delegate { Nucleo.AtualizarTudo(); }, "Busca no GitHub e, em cada programa, atualiza, envia e gera o exe", !rodando);
        string dir = Nucleo.Verificando ? "consultando…" : Nucleo.Consultado == DateTime.MinValue ? "" : (Nucleo.SemRede ? "sem acesso · " : "") + Nucleo.Consultado.ToString("HH:mm");
        Tema.Texto(g, dir, Tema.F11, Tema.Texto3, new Rectangle(0, rr.Y, bt.X - Tema.E(8), rod), TextFormatFlags.Right);
    }

    void LinhaPrograma(Graphics g, Programa p, int i, Rectangle r)
    {
        string id = "l" + i;
        bool sobre = Sobre != null && (Sobre == id || Sobre.StartsWith(id + ":"));
        if (sobre) Tema.Retangulo(g, r, Tema.Realce);
        if (i > 0) Tema.Retangulo(g, new Rectangle(0, r.Y, r.Width, 1), Tema.Borda);
        Registrar(id, r, delegate { Nucleo.Executar("abrir", p); }, Leitura.PodeAbrir(p) ? "Abrir " + p.Nome : null, true).Dado = p;

        int cy = r.Y + r.Height / 2;
        Rectangle logo = new Rectangle(Tema.E(12), cy - Tema.E(15), Tema.E(30), Tema.E(30));
        Desenhos.Logo(g, p, logo, Tema.E(5), Tema.E(17), 1.6f);
        Desenhos.Marca(g, p, logo, Tema.E(14));

        // à direita: ⋯ e a sugerida
        Rectangle bMenu = new Rectangle(r.Right - Tema.E(8) - Tema.E(30), cy - Tema.E(15), Tema.E(30), Tema.E(30));
        Desenhos.BotaoIcone(g, bMenu, "mais", EmCima(id + ":menu"), true, Tema.Texto2, Tema.Texto1, Tema.Superficie2);
        Registrar(id + ":menu", bMenu, delegate { Menus.Mostrar(Menus.Programa(p, this), PointToScreen(new Point(bMenu.Right, bMenu.Bottom + Tema.E(4))), true); }, "Mais ações", true);
        int dir = bMenu.X - Tema.E(4);
        string[] sug = Leitura.Sugerida(p);
        if (sug != null)
        {
            bool livre = p.Ocupado == null;
            int w = Desenhos.LarguraBotao(sug[1], null, true);
            Rectangle b = new Rectangle(dir - w, cy - Tema.E(13), w, Tema.E(26));
            string acao = sug[0];
            Desenhos.Botao(g, b, sug[1], null, Estilo.Sugerida, true, EmCima(id + ":sug"), Apertada == id + ":sug", livre, sobre ? Tema.Realce : Tema.Superficie);
            Registrar(id + ":sug", b, delegate { Nucleo.Executar(acao, p); }, null, livre);
            dir = b.X - Tema.E(8);
        }

        int tx = logo.Right + Tema.E(12);
        Tema.Texto(g, p.Nome, Tema.F13s, Tema.Texto1, new Rectangle(tx, cy - Tema.E(18), dir - tx, Tema.E(18)));
        Estado e = Leitura.Resumo(p);
        Color c = Desenhos.CorEstado(e);
        if (e.Nivel == Nivel.Ok || e.Nivel == Nivel.Neutro) c = e.Nivel == Nivel.Ok ? Tema.Ok : Tema.Texto3;
        Desenhos.IconeEstado(g, e.Icone, tx + Tema.E(6.5f), cy + Tema.E(9), Tema.E(13), c);
        Tema.Texto(g, e.Texto, Tema.F12, e.Nivel == Nivel.Ok || e.Nivel == Nivel.Neutro ? Tema.Texto3 : c, new Rectangle(tx + Tema.E(18), cy, dir - tx - Tema.E(18), Tema.E(18)));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && e.Y < Tema.E(Cab) && ZonaEm(e.Location) == null && Janela != null)
        {
            Desenhos.Arrastar(Janela);
            Janela.GuardarPosicao();
            return;
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Right) return;
        Zona z = ZonaEm(e.Location);
        Programa p = null;
        if (z != null && z.Id.StartsWith("l"))
        {
            int i;
            if (int.TryParse(z.Id.Substring(1).Split(':')[0], out i) && i < Nucleo.Programas.Count) p = Nucleo.Programas[i];
        }
        if (p != null) Menus.Mostrar(Menus.Programa(p, this), PointToScreen(e.Location), false);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        rolagem -= e.Delta * Tema.E(Linha) / 120;
        Invalidate();
    }
}
