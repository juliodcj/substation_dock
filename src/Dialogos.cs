// Diálogos do Grafite: confirmação, recado, envio ao GitHub e adicionar programa. E o aviso passageiro (toast).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

/** Base dos diálogos: título em 15 semibold, corpo em superficie, rodapé em realce com os botões à direita. */
class Dialogo : Form
{
    protected readonly Panel Corpo = new Panel();
    protected readonly Panel Rodape = new Panel();
    protected readonly Label Titulo = new Label();
    protected readonly FlowLayoutPanel Botoes = new FlowLayoutPanel();

    public Dialogo(string titulo, int largura)
    {
        Text = "Dock";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false; ShowIcon = false; ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Tema.Superficie;
        Font = Tema.F13;
        ClientSize = new Size(Tema.E(largura), Tema.E(200));

        Rodape.Dock = DockStyle.Bottom;
        Rodape.Height = Tema.E(54);
        Rodape.BackColor = Tema.Realce;
        Rodape.Paint += delegate (object o, PaintEventArgs e) { Tema.Retangulo(e.Graphics, new Rectangle(0, 0, Rodape.Width, 1), Tema.Borda); };
        Botoes.FlowDirection = FlowDirection.RightToLeft;
        Botoes.Dock = DockStyle.Fill;
        Botoes.Padding = new Padding(Tema.E(16), Tema.E(12), Tema.E(16), 0);
        Botoes.BackColor = Tema.Realce;
        Botoes.WrapContents = false;
        Rodape.Controls.Add(Botoes);

        Corpo.Dock = DockStyle.Fill;
        Corpo.Padding = new Padding(Tema.E(20), Tema.E(18), Tema.E(20), Tema.E(16));
        Corpo.BackColor = Tema.Superficie;
        Titulo.Text = titulo;
        Titulo.Font = Tema.F15s;
        Titulo.ForeColor = Tema.Texto1;
        Titulo.AutoSize = false;
        Titulo.Dock = DockStyle.Top;
        Titulo.Height = Tema.E(30);
        Corpo.Controls.Add(Titulo);
        Controls.Add(Corpo);
        Controls.Add(Rodape);
    }

    protected Botao NovoBotao(string texto, Estilo estilo, DialogResult r)
    {
        Botao b = new Botao(texto, estilo);
        b.DialogResult = r;
        b.Margin = new Padding(Tema.E(8), 0, 0, 0);
        Botoes.Controls.Add(b);
        return b;
    }

    /** Texto que quebra linhas, com a altura certa para a largura. */
    protected Label Paragrafo(string texto, Font f, Color c)
    {
        Label l = new Label();
        l.Text = texto; l.Font = f; l.ForeColor = c;
        l.AutoSize = false;
        l.UseMnemonic = false;
        int w = ClientSize.Width - Corpo.Padding.Horizontal;
        l.Size = new Size(w, TextRenderer.MeasureText(texto, f, new Size(w, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + Tema.E(4));
        return l;
    }

    protected void AjustarAltura(int corpo)
    {
        ClientSize = new Size(ClientSize.Width, corpo + Corpo.Padding.Vertical + Rodape.Height);
    }
}

static class Dialogos
{
    public static bool Confirmar(IWin32Window dono, string titulo, string texto, string rotulo, Estilo estilo)
    {
        using (Dialogo d = new DialogoTexto(titulo, texto, rotulo, estilo, true))
            return d.ShowDialog(dono) == DialogResult.OK;
    }

    public static void Avisar(IWin32Window dono, string titulo, string texto)
    {
        using (Dialogo d = new DialogoTexto(titulo, texto, "OK", Estilo.Primario, false)) d.ShowDialog(dono);
    }

    /** Escolhe uma pasta e abre o diálogo com nome e o que abrir. */
    public static void Adicionar(IWin32Window dono)
    {
        string pasta;
        using (FolderBrowserDialog f = new FolderBrowserDialog())
        {
            f.Description = "Pasta do programa";
            f.SelectedPath = Catalogo.Raiz;
            if (f.ShowDialog(dono) != DialogResult.OK) return;
            pasta = f.SelectedPath;
        }
        if (string.Equals(Path.GetFullPath(pasta).TrimEnd('\\'), Catalogo.Raiz.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
        {
            Avisar(dono, "Escolha a pasta de um programa", "Esta é a pasta Scripts inteira. O Dock já mostra cada pasta dentro dela.");
            return;
        }
        using (DialogoAdicionar d = new DialogoAdicionar(pasta))
            if (d.ShowDialog(dono) == DialogResult.OK)
            {
                Nucleo.Acrescentar(d.Pasta, d.Nome, d.Abrir);
                Nucleo.Avisa(Path.GetFileName(d.Pasta) + " no Dock.", false);
            }
    }
}

class DialogoTexto : Dialogo
{
    public DialogoTexto(string titulo, string texto, string rotulo, Estilo estilo, bool cancelar) : base(titulo, 440)
    {
        Label l = Paragrafo(texto, Tema.F13, Tema.Texto2);
        l.Dock = DockStyle.Top;
        Corpo.Controls.Add(l);
        l.BringToFront();
        Botao ok = NovoBotao(rotulo, estilo, DialogResult.OK);
        if (cancelar) { Botao c = NovoBotao("Cancelar", Estilo.Normal, DialogResult.Cancel); CancelButton = null; }
        AcceptButton = null;
        AjustarAltura(Titulo.Height + l.Height);
        Shown += delegate { ok.Focus(); };
        KeyPreview = true;
        KeyDown += delegate (object o, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) { DialogResult = cancelar ? DialogResult.Cancel : DialogResult.OK; } };
    }
}

/** Campos em linhas: rótulo à esquerda (12 texto-3), controle à direita. */
class Formulario : Dialogo
{
    int y;
    protected Label Erro;

    public Formulario(string titulo, int largura) : base(titulo, largura)
    {
        y = Tema.E(36);
        KeyPreview = true;
        KeyDown += delegate (object o, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) DialogResult = DialogResult.Cancel; };
    }

    protected T Linha<T>(string rotulo, T c, int altura) where T : Control
    {
        Label l = new Label();
        l.Text = rotulo; l.Font = Tema.F12; l.ForeColor = Tema.Texto3; l.AutoSize = false;
        l.SetBounds(Corpo.Padding.Left, y + Tema.E(6), Tema.E(96), Tema.E(18));
        Corpo.Controls.Add(l);
        int x = Corpo.Padding.Left + Tema.E(104);
        c.SetBounds(x, y, ClientSize.Width - Corpo.Padding.Right - x, altura);
        Corpo.Controls.Add(c);
        y += altura + Tema.E(10);
        return c;
    }

    protected Label Valor(string texto)
    {
        Label l = new Label();
        l.Text = texto; l.Font = Tema.F13; l.ForeColor = Tema.Texto1; l.AutoSize = false; l.UseMnemonic = false;
        l.TextAlign = ContentAlignment.MiddleLeft; l.AutoEllipsis = true;
        return l;
    }

    protected void Fechar()
    {
        Erro = new Label();
        Erro.Font = Tema.F12; Erro.ForeColor = Tema.Erro; Erro.AutoSize = false;
        Erro.SetBounds(Corpo.Padding.Left, y, ClientSize.Width - Corpo.Padding.Horizontal, Tema.E(18));
        Corpo.Controls.Add(Erro);
        y += Tema.E(18);
        AjustarAltura(y - Corpo.Padding.Top + Tema.E(4));
    }
}

class DialogoAdicionar : Formulario
{
    public string Pasta, Nome, Abrir;
    readonly Campo nome, abrir;

    public DialogoAdicionar(string pasta) : base("Adicionar programa", 480)
    {
        Pasta = Path.GetFullPath(pasta).TrimEnd('\\');
        Label lp = Linha("Pasta", Valor(Pasta), Tema.E(30));
        nome = Linha("Nome", new Campo(null, null, false), Tema.E(30));
        Desenhos.Dica(nome.Caixa, Catalogo.Bonito(Path.GetFileName(Pasta)));
        Linha("Tecnologia", Valor(Catalogo.Tecnologia(Pasta)), Tema.E(30));
        abrir = Linha("Abre com", new Campo(null, null, false), Tema.E(30));
        string sug = Catalogo.AbrirSugerido(Pasta);
        Desenhos.Dica(abrir.Caixa, sug ?? "a pasta");
        string origem = Catalogo.Origem(Pasta);
        Linha("GitHub", Valor(origem ?? "fora do git"), Tema.E(30));
        Fechar();
        NovoBotao("Adicionar", Estilo.Primario, DialogResult.None).Click += delegate
        {
            string a = abrir.Text.Trim();
            if (a.Length > 0 && !File.Exists(Path.Combine(Pasta, a))) { Erro.Text = a + " não existe na pasta."; return; }
            Nome = nome.Text.Trim();
            Abrir = a.Length > 0 ? a : sug;
            DialogResult = DialogResult.OK;
        };
        NovoBotao("Cancelar", Estilo.Normal, DialogResult.Cancel);
        Shown += delegate { nome.Caixa.Focus(); };
    }
}

/** Enviar ao GitHub: quem envia, quais arquivos e a mensagem do commit. */
class DialogoEnvio : Formulario
{
    public Envio Resultado;

    public DialogoEnvio(Programa p, string nomeAtual, string emailAtual) : base("Enviar " + p.Nome + " ao GitHub", 560)
    {
        Campo nome = Linha("Seu nome", new Campo(null, null, false), Tema.E(30));
        nome.Text = nomeAtual;
        Campo email = Linha("Seu e-mail", new Campo(null, null, false), Tema.E(30));
        email.Text = emailAtual;
        CheckedListBox lista = null;
        if (p.Mudancas.Count > 0)
        {
            lista = new CheckedListBox();
            lista.BorderStyle = BorderStyle.FixedSingle;
            lista.CheckOnClick = true;
            lista.Font = Tema.F12;
            lista.ForeColor = Tema.Texto1;
            lista.BackColor = Tema.Superficie;
            lista.IntegralHeight = false;
            foreach (Mudanca m in p.Mudancas) lista.Items.Add(m, true);
            Linha("Arquivos", lista, Tema.E(Math.Min(8, Math.Max(3, p.Mudancas.Count)) * 18 + 6));
        }
        else Linha("Arquivos", Valor("nenhum: só os commits que já estão na pasta (" + p.SemEnviar + ")"), Tema.E(30));
        Campo msg = null;
        if (p.Mudancas.Count > 0)
        {
            msg = Linha("O que mudou", new Campo(null, null, true), Tema.E(72));
            Desenhos.Dica(msg.Caixa, "Ex.: corrige a tração do cabo no vão maior");
            string rascunho = Operacoes.LerRascunho(p);
            if (rascunho != null) msg.Text = rascunho.Replace("\n", "\r\n");
        }
        Fechar();
        CheckedListBox lst = lista; Campo mg = msg;
        NovoBotao("Enviar", Estilo.Primario, DialogResult.None).Click += delegate
        {
            string n = nome.Text.Trim(), e = email.Text.Trim();
            if (n.Length < 2) { Erro.Text = "Escreva o seu nome (vai no commit)."; nome.Caixa.Focus(); return; }
            if (!Regex.IsMatch(e, "^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$")) { Erro.Text = "O e-mail não parece certo."; email.Caixa.Focus(); return; }
            List<Mudanca> arqs = new List<Mudanca>();
            if (lst != null) foreach (object o in lst.CheckedItems) arqs.Add((Mudanca)o);
            if (lst != null && arqs.Count == 0) { Erro.Text = "Marque ao menos um arquivo."; return; }
            if (mg != null && mg.Text.Trim().Length < 5) { Erro.Text = "Diga em poucas palavras o que mudou."; mg.Caixa.Focus(); return; }
            Resultado = new Envio();
            Resultado.Nome = n; Resultado.Email = e; Resultado.Arquivos = arqs; Resultado.Mensagem = mg != null ? mg.Text : "";
            DialogResult = DialogResult.OK;
        };
        NovoBotao("Cancelar", Estilo.Normal, DialogResult.Cancel);
        Shown += delegate
        {
            if (nome.Text.Length == 0) nome.Caixa.Focus();
            else if (mg != null) { mg.Caixa.Focus(); mg.Caixa.Select(mg.Caixa.TextLength, 0); }   // o rascunho não fica selecionado
        };
    }
}

/** Aviso passageiro (.g-aviso) embaixo da janela: não rouba o foco e some em 3,5 s. */
class Toast : Form
{
    readonly string texto; readonly bool erro;
    readonly Timer relogio = new Timer();

    Toast(string texto, bool erro)
    {
        this.texto = texto; this.erro = erro;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
        BackColor = Tema.Texto1;
        AutoScaleMode = AutoScaleMode.None;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        Size = new Size(Tema.E(12 + 16 + 10 + 12) + Tema.Largura(texto, Tema.F13), Tema.E(40));
        relogio.Interval = 3500;
        relogio.Tick += delegate { relogio.Stop(); Close(); };
        Click += delegate { Close(); };
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get { CreateParams c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80; c.ClassStyle |= 0x20000; return c; }   // sem ativar, fora do Alt+Tab, sombra
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Tema.Suave(g);
        g.Clear(Tema.Texto1);
        Tema.Icone(g, erro ? "erro" : "ok", Tema.E(20), Height / 2f, Tema.E(16), erro ? Desenhos.Mistura(Tema.Erro, Color.White, 0.45f) : Desenhos.Mistura(Tema.Ok, Color.White, 0.45f), 1.6f);
        Tema.Texto(g, texto, Tema.F13, Color.White, new Rectangle(Tema.E(38), 0, Width - Tema.E(48), Height));
    }

    static Toast atual;

    public static void Mostrar(Form dono, string texto, bool erro)
    {
        if (dono == null || !dono.Visible) return;
        if (atual != null && !atual.IsDisposed) atual.Close();
        Toast t = new Toast(texto, erro);
        Rectangle r = dono.RectangleToScreen(dono.ClientRectangle);
        t.Location = new Point(r.X + (r.Width - t.Width) / 2, r.Bottom - t.Height - Tema.E(40));
        atual = t;
        t.Show();
        Desenhos.Arredondar(t);
        t.relogio.Start();
    }
}
