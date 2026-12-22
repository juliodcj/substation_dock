// Início do Dock: uma instância só (a segunda traz a primeira para a frente), apaga o Dock.old.exe de uma
// atualização anterior, aplica o tema e abre a vista escolhida.
using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

static class Inicio
{
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

    [STAThread]
    static void Main(string[] args)
    {
        try { SetProcessDPIAware(); } catch { }
        bool nova;
        Mutex m = new Mutex(true, "Local\\SubstationDock", out nova);
        if (!nova)
        {
            PostMessage((IntPtr)0xffff, Telas.MsgMostrar, IntPtr.Zero, IntPtr.Zero);
            return;
        }
        Telas.Unica = m;
        ApagarVelho();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += delegate (object o, ThreadExceptionEventArgs e) { Falha(e.Exception); };
        AppDomain.CurrentDomain.UnhandledException += delegate (object o, UnhandledExceptionEventArgs e) { Falha(e.ExceptionObject as Exception); };
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) Tema.Iniciar(g.DpiX);
        Tema.Aplicar(Nucleo.Cfg.Tema);
        AbrirComWindows.Corrigir();
        Application.Run(new Telas(Array.IndexOf(args, AbrirComWindows.Argumento) >= 0));
        GC.KeepAlive(m);
    }

    /** O Dock.exe antigo de uma atualização: some quando o processo antigo terminar de fechar. */
    static void ApagarVelho()
    {
        string velho = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "Dock.old.exe");
        if (!File.Exists(velho)) return;
        Thread t = new Thread(delegate ()
        {
            for (int i = 0; i < 40 && File.Exists(velho); i++)
            {
                try { File.Delete(velho); } catch { Thread.Sleep(500); }
            }
        });
        t.IsBackground = true;
        t.Start();
    }

    static void Falha(Exception e)
    {
        if (e == null) return;
        try { Nucleo.Escrever(null, "Erro: " + e.Message, Classe.Erro); } catch { }
        try
        {
            string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Dock\\erros.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(f));
            File.AppendAllText(f, DateTime.Now.ToString("s") + "  " + e + "\r\n\r\n");
        }
        catch { }
    }
}
