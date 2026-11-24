// As duas vistas e a ligação delas com o Núcleo: qual está aberta, as perguntas vindas das operações (que rodam
// em outra thread), o relógio que junta redesenhos e anima, o tema e a saída.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

class Telas : ApplicationContext
{
    public static Telas Atual;
    public static readonly int MsgMostrar = RegisterWindowMessage("SubstationDock.Mostrar");
    [DllImport("user32.dll")] static extern int RegisterWindowMessage(string s);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);

    public JanelaPrincipal Grande;
    public JanelaCompacta Pequena;
    bool compacta, saindo;
    volatile bool sujo;
    readonly List<LinhaRegistro> pendentes = new List<LinhaRegistro>();
    readonly System.Windows.Forms.Timer relogio = new System.Windows.Forms.Timer();
    public static Mutex Unica;

    public Telas()
    {
        Atual = this;
        Grande = new JanelaPrincipal();
        Grande.FormClosing += Fechando;
        compacta = Nucleo.Cfg.Vista == "compacta";

        Nucleo.Mudou += delegate { sujo = true; };
        Nucleo.NovaLinha += delegate (LinhaRegistro l) { lock (pendentes) pendentes.Add(l); };
        Nucleo.Aviso += delegate (string t, bool e) { NaTela(delegate { Toast.Mostrar(Visivel, t, e); }); };
        Nucleo.Perguntar = delegate (string t, string x, string r)
        {
            bool sim = false;
            NaTelaEspera(delegate { sim = Dialogos.Confirmar(Visivel, t, x, r, Estilo.Primario); });
            return sim;
        };
        Nucleo.Avisar = delegate (string t, string x) { NaTelaEspera(delegate { Dialogos.Avisar(Visivel, t, x); }); };
        Nucleo.PedirEnvio = delegate (Programa p, string n, string e)
        {
            Envio r = null;
            NaTelaEspera(delegate
            {
                using (DialogoEnvio d = new DialogoEnvio(p, n, e))
                    if (d.ShowDialog(Visivel) == DialogResult.OK) r = d.Resultado;
            });
            return r;
        };
        Nucleo.OferecerReabrir = delegate { NaTela(OferecerReabrir); };

        relogio.Interval = 80;
        relogio.Tick += Tique;
        relogio.Start();

        Nucleo.Carregar();
        Nucleo.Escrever(null, "Dock aberto · " + Catalogo.Raiz, Classe.Normal);
        if (compacta) { Pequena = NovaPequena(); MainForm = Pequena; Pequena.Show(); }
        else { MainForm = Grande; Grande.Show(); }
        Grande.Atualizar();
        Nucleo.VerificarTodos(false);
    }

    JanelaCompacta NovaPequena()
    {
        JanelaCompacta p = new JanelaCompacta();
        p.FormClosing += Fechando;
        p.Move += delegate { if (p.Visible) p.GuardarPosicao(); };
        return p;
    }

    public Form Visivel { get { return compacta && Pequena != null ? (Form)Pequena : Grande; } }

    void Tique(object o, EventArgs e)
    {
        Animacao.Angulo = (Animacao.Angulo + 30) % 360;
        List<LinhaRegistro> l = null;
        lock (pendentes) if (pendentes.Count > 0) { l = pendentes.ToList(); pendentes.Clear(); }
        if (l != null) Grande.Escrever(l);
        if (sujo)
        {
            sujo = false;
            Grande.Atualizar();
            if (Pequena != null) Pequena.Atualizar();
        }
        Grande.Animar();
        if (Pequena != null && Pequena.Visible) Pequena.Animar();
    }

    /** Troca entre a vista expandida e a compacta. */
    public static void Alternar()
    {
        Telas t = Atual;
        t.compacta = !t.compacta;
        Nucleo.Cfg.Vista = t.compacta ? "compacta" : "expandida";
        if (t.compacta)
        {
            if (t.Pequena == null || t.Pequena.IsDisposed) t.Pequena = t.NovaPequena();
            t.Pequena.Atualizar();
            t.MainForm = t.Pequena;
            t.Pequena.Show();
            t.Pequena.Activate();
            t.Grande.Hide();
        }
        else
        {
            t.MainForm = t.Grande;
            t.Grande.Show();
            t.Grande.Activate();
            if (t.Pequena != null) t.Pequena.Hide();
        }
        Nucleo.Cfg.Gravar();
    }

    public static void TrazerParaFrente()
    {
        Form f = Atual.Visivel;
        if (!f.Visible) f.Show();
        if (f.WindowState == FormWindowState.Minimized) f.WindowState = FormWindowState.Normal;
        f.Activate();
        SetForegroundWindow(f.Handle);
    }

    public static void TrocarTema(string tema)
    {
        Tema.Aplicar(tema);
        Nucleo.Cfg.Tema = Tema.Atual;
        Nucleo.Cfg.Gravar();
        Atual.Grande.Recolorir();
        if (Atual.Pequena != null) Atual.Pequena.Recolorir();
    }

    void Fechando(object o, FormClosingEventArgs e)
    {
        if (saindo) return;
        int ocupados = Nucleo.Programas.Count(p => p.Ocupado != null && p.Ocupado != "consultando…");
        if (ocupados > 0 && e.CloseReason == CloseReason.UserClosing &&
            !Dialogos.Confirmar((Form)o, "Fechar o Dock agora?", "Há uma operação em andamento. Fechar agora a interrompe no meio.", "Fechar", Estilo.Perigo))
        { e.Cancel = true; return; }
        Sair();
    }

    public void Sair()
    {
        if (saindo) return;
        saindo = true;
        Grande.GuardarPosicao();
        if (Pequena != null) Pequena.GuardarPosicao();
        Nucleo.Cfg.Gravar();
        relogio.Stop();
        ExitThread();
    }

    /** Roda na thread da tela, sem esperar. */
    void NaTela(Action a)
    {
        Form f = Grande;
        if (f == null || f.IsDisposed) return;
        if (f.InvokeRequired) f.BeginInvoke(a); else a();
    }

    /** Roda na thread da tela e espera (as perguntas das operações). */
    void NaTelaEspera(Action a)
    {
        Form f = Grande;
        if (f == null || f.IsDisposed) return;
        if (f.InvokeRequired) f.Invoke(a); else a();
    }

    /** O Dock.exe foi trocado: abre a versão nova e fecha esta. */
    void OferecerReabrir()
    {
        if (!Dialogos.Confirmar(Visivel, "Reabrir o Dock?", "A versão nova do Dock está pronta. Reabrir agora fecha esta janela e abre a nova.", "Reabrir", Estilo.Primario)) return;
        try
        {
            if (Unica != null) { Unica.ReleaseMutex(); Unica.Dispose(); Unica = null; }
            Process.Start(new ProcessStartInfo(Operacoes.DockExe) { WorkingDirectory = Catalogo.PastaDock, UseShellExecute = true });
            Sair();
        }
        catch (Exception e) { Nucleo.Escrever(null, "Não abriu a versão nova: " + e.Message, Classe.Erro); }
    }
}
