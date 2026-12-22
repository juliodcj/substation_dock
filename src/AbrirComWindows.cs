// Abrir com o Windows: a entrada "Dock" na chave Run da pessoa (HKCU, sem administrador), que abre o Dock na vista
// compacta. O estado é lido sempre do registro, e o desligado pelo Gerenciador de Tarefas também conta.
using System;
using System.IO;
using Microsoft.Win32;

static class AbrirComWindows
{
    public const string Argumento = "--compacta";
    const string Run = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";
    const string Aprovados = "Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run";
    const string Nome = "Dock";

    static string Comando { get { return "\"" + Operacoes.DockExe + "\" " + Argumento; } }

    static string Gravado()
    {
        using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Run)) return k == null ? null : k.GetValue(Nome) as string;
    }

    public static bool Ligado
    {
        get
        {
            try
            {
                if (Gravado() == null) return false;
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Aprovados))
                {
                    // o Gerenciador de Tarefas marca o desligado com o primeiro byte ímpar
                    byte[] b = k == null ? null : k.GetValue(Nome) as byte[];
                    return b == null || b.Length == 0 || (b[0] & 1) == 0;
                }
            }
            catch { return false; }
        }
    }

    public static void Alternar()
    {
        bool ligar = !Ligado;
        try
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Run))
                if (ligar) k.SetValue(Nome, Comando); else k.DeleteValue(Nome, false);
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Aprovados, true))
                if (k != null) k.DeleteValue(Nome, false);
            Nucleo.Avisa(ligar ? "O Dock abre com o Windows." : "O Dock não abre mais com o Windows.", false);
        }
        catch (Exception e) { Nucleo.Avisa("Não mudou a abertura com o Windows: " + e.Message, true); }
    }

    /** A pasta do Dock mudou de lugar: se o exe da entrada não existe mais, ela passa a apontar para este. */
    public static void Corrigir()
    {
        try
        {
            string c = Gravado();
            if (c == null) return;
            string[] partes = c.Split('"');
            if (partes.Length > 1 && File.Exists(partes[1])) return;
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Run)) k.SetValue(Nome, Comando);
        }
        catch { }
    }
}
