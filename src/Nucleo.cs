// Núcleo: a lista de programas, o registro e o estado comum às duas vistas. As operações rodam em segundo plano,
// uma por programa; cada mudança dispara Mudou e as janelas se redesenham.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

enum Classe { Normal, Cmd, Ok, Alerta, Erro }

class LinhaRegistro
{
    public DateTime Hora; public string Programa, Texto; public Classe Classe;
}

static class Nucleo
{
    public static Config Cfg = Config.Ler();
    public static List<Programa> Programas = new List<Programa>();
    /** Os que a pessoa ocultou: fora da grade e da telinha, de volta pelo menu ☰. */
    public static List<Programa> Ocultos = new List<Programa>();
    public static readonly List<LinhaRegistro> Registro = new List<LinhaRegistro>();
    public static DateTime Consultado = DateTime.MinValue;
    public static bool SemRede;
    public static string ErroCatalogo;

    /** Algo mudou (estado de um programa, a lista, o registro): redesenhar. Chamado de qualquer thread. */
    public static event Action Mudou;
    public static event Action<LinhaRegistro> NovaLinha;
    public static event Action<string, bool> Aviso;

    /** Pergunta na tela (título, texto, rótulo do botão principal). Respondida na thread da tela. */
    public static Func<string, string, string, bool> Perguntar = delegate { return false; };
    /** Recado que espera o OK (conflito, falta de acesso). */
    public static Action<string, string> Avisar = delegate { };
    /** Pede o diálogo de envio; null se cancelou. */
    public static Func<Programa, string, string, Envio> PedirEnvio = delegate { return null; };
    /** O Dock.exe foi trocado: oferece reabrir. */
    public static Action OferecerReabrir = delegate { };

    public static void Disparar() { Action a = Mudou; if (a != null) a(); }

    public static void Avisa(string texto, bool erro)
    {
        Action<string, bool> a = Aviso;
        if (a != null) a(texto, erro);
    }

    public static void Escrever(Programa p, string texto, Classe c)
    {
        if (texto == null) return;
        foreach (string s in texto.Replace("\r\n", "\n").Split('\n'))
        {
            LinhaRegistro l = new LinhaRegistro();
            l.Hora = DateTime.Now;
            l.Programa = p == null ? "Dock" : p.Nome;
            l.Texto = s;
            l.Classe = c;
            lock (Registro) { Registro.Add(l); if (Registro.Count > 5000) Registro.RemoveRange(0, 1000); }
            Action<LinhaRegistro> a = NovaLinha;
            if (a != null) a(l);
        }
    }

    public static void LimparRegistro()
    {
        lock (Registro) Registro.Clear();
        Disparar();
    }

    public static void Carregar()
    {
        string erro;
        List<Programa> novos = Catalogo.Montar(Cfg, out erro);
        // a situação já lida atravessa a recarga
        foreach (Programa n in novos)
        {
            Programa v = Programas.FirstOrDefault(x => string.Equals(x.Pasta, n.Pasta, StringComparison.OrdinalIgnoreCase));
            if (v == null) continue;
            n.Ocupado = v.Ocupado;
            n.RepoOk = v.RepoOk; n.RemotoOk = v.RemotoOk; n.RamoAtual = v.RamoAtual; n.Local = v.Local; n.Remoto = v.Remoto;
            n.Frente = v.Frente; n.Atras = v.Atras; n.SemEnviar = v.SemEnviar; n.Mudancas = v.Mudancas;
        }
        Ocultos = novos.Where(EstaOculto).OrderBy(p => p.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
        novos.RemoveAll(EstaOculto);
        Programas = novos;
        if (erro != null && erro != ErroCatalogo) Escrever(null, erro, Classe.Erro);
        ErroCatalogo = erro;
        foreach (Programa p in novos) Operacoes.SituacaoExe(p);
        Disparar();
    }

    // ---------- operações em segundo plano ----------

    /** Roda `tarefa` para `p` numa thread, com `rotulo` no lugar do estado. Ignora se o programa já está ocupado. */
    public static void Rodar(Programa p, string rotulo, Action tarefa, Action depois)
    {
        lock (p) { if (p.Ocupado != null) return; p.Ocupado = rotulo; }
        Disparar();
        Thread t = new Thread(delegate ()
        {
            try { tarefa(); }
            catch (Exception e) { Escrever(p, "Erro: " + e.Message, Classe.Erro); }
            finally
            {
                try { Operacoes.Situacao(p); } catch (Exception e) { Escrever(p, "Erro ao ler a situação: " + e.Message, Classe.Erro); }
                p.Ocupado = null;
                Disparar();
                if (depois != null) try { depois(); } catch { }
            }
        });
        t.IsBackground = true;
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    public static void Executar(string acao, Programa p)
    {
        if (p == null) return;
        switch (acao)
        {
            case "abrir":
                if (!Leitura.PodeAbrir(p)) break;
                // com exe: só abre, sem "abrindo…" nem ler a situação do git depois
                if (p.Exe != null && p.ExeExiste) ThreadPool.QueueUserWorkItem(delegate { Operacoes.Abrir(p); });
                else Rodar(p, "abrindo…", delegate { Operacoes.Abrir(p); }, null);
                break;
            case "atualizar": Rodar(p, "atualizando…", delegate { Operacoes.Atualizar(p); }, null); break;
            case "enviar": Rodar(p, "enviando…", delegate { Operacoes.Enviar(p); }, null); break;
            case "gerar": Rodar(p, "gerando…", delegate { if (Operacoes.Gerar(p, true)) Avisa(p.ExeNome + " gerado.", false); }, null); break;
            case "verificar": Rodar(p, "consultando…", delegate { Operacoes.Verificar(p, true); }, null); break;
            case "pasta": Operacoes.AbrirPasta(p); break;
        }
    }

    static int verificando;

    /** Consulta o GitHub para todos os programas no git, quatro de cada vez. */
    public static void VerificarTodos(bool avisar)
    {
        if (Interlocked.CompareExchange(ref verificando, 1, 0) != 0) return;
        List<Programa> l = Programas.Where(p => p.TemGit).ToList();
        int restantes = l.Count, falhas = 0;
        if (restantes == 0) { verificando = 0; Consultado = DateTime.Now; Disparar(); return; }
        Semaphore s = new Semaphore(4, 4);
        foreach (Programa p0 in l)
        {
            Programa p = p0;
            Thread t = new Thread(delegate ()
            {
                s.WaitOne();
                bool ok = true;
                bool livre = false;
                lock (p) { if (p.Ocupado == null) { p.Ocupado = "consultando…"; livre = true; } }
                if (livre)
                {
                    Disparar();
                    try { ok = Operacoes.Verificar(p, false); } catch { ok = false; }
                    try { Operacoes.Situacao(p); } catch { }
                    p.Ocupado = null;
                }
                s.Release();
                if (!ok) Interlocked.Increment(ref falhas);
                if (Interlocked.Decrement(ref restantes) == 0)
                {
                    SemRede = falhas == l.Count;
                    Consultado = DateTime.Now;
                    verificando = 0;
                    if (SemRede) Escrever(null, "Sem acesso ao GitHub: vale a última consulta.", Classe.Alerta);
                    if (avisar) Avisa(SemRede ? "Sem acesso ao GitHub." : "Todos verificados.", SemRede);
                }
                Disparar();
            });
            t.IsBackground = true;
            t.Start();
        }
    }

    public static bool Verificando { get { return verificando != 0; } }

    static int pondoEmDia;
    public static bool AtualizandoTudo { get { return pondoEmDia != 0; } }

    /** Quantos têm uma ação sugerida (pela última consulta). */
    public static int Pendentes { get { return Programas.Count(p => Leitura.Sugerida(p) != null); } }

    /** Atualizar tudo: um programa de cada vez (as perguntas e o envio aparecem um por vez), o Dock por último.
        Cada um busca no GitHub e faz o que pede: reparar ou atualizar, enviar, gerar o exe. */
    public static void AtualizarTudo()
    {
        if (Interlocked.CompareExchange(ref pondoEmDia, 1, 0) != 0) return;
        List<Programa> l = Programas.OrderBy(p => p.EhDock ? 1 : 0).ToList();
        Disparar();
        Thread t = new Thread(delegate ()
        {
            List<string> faltam = new List<string>();
            try
            {
                while (Verificando) Thread.Sleep(200);
                Escrever(null, "Atualizar tudo: " + l.Count + (l.Count == 1 ? " programa." : " programas."), Classe.Normal);
                foreach (Programa p in l)
                {
                    // espera a operação que o programa já estiver fazendo
                    while (true) { lock (p) { if (p.Ocupado == null) { p.Ocupado = "consultando…"; break; } } Thread.Sleep(200); }
                    Disparar();
                    try { Operacoes.PorEmDia(p); }
                    catch (Exception e) { Escrever(p, "Erro: " + e.Message, Classe.Erro); }
                    finally
                    {
                        try { Operacoes.Situacao(p); } catch { }
                        p.Ocupado = null;
                        Disparar();
                    }
                    if (Leitura.Sugerida(p) != null) faltam.Add(p.Nome);
                }
                Consultado = DateTime.Now;
            }
            finally { pondoEmDia = 0; Disparar(); }
            if (faltam.Count == 0) { Escrever(null, "Tudo em dia.", Classe.Ok); Avisa("Tudo em dia.", false); }
            else
            {
                Escrever(null, "Ficou pendente: " + string.Join(", ", faltam.ToArray()) + ".", Classe.Alerta);
                Avisa(faltam.Count == 1 ? faltam[0] + " ficou pendente." : faltam.Count + " programas ficaram pendentes.", true);
            }
        });
        t.IsBackground = true;
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    static bool EstaOculto(Programa p) { return !p.EhDock && Cfg.Tirados.Contains(p.Pasta, StringComparer.OrdinalIgnoreCase); }

    /** Oculta o programa (a pasta continua no disco e no catálogo). */
    public static void Ocultar(Programa p)
    {
        if (!Cfg.Tirados.Contains(p.Pasta, StringComparer.OrdinalIgnoreCase)) Cfg.Tirados.Add(p.Pasta);
        Cfg.Gravar();
        Programas.Remove(p);
        Ocultos = Ocultos.Concat(new[] { p }).OrderBy(x => x.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
        Disparar();
        Avisa(p.Nome + " oculto", false);
    }

    /** Volta a mostrar um programa oculto. */
    public static void Mostrar(Programa p)
    {
        Cfg.Tirados.RemoveAll(x => string.Equals(x, p.Pasta, StringComparison.OrdinalIgnoreCase));
        Cfg.Gravar();
        Carregar();
        Programa n = Programas.FirstOrDefault(x => string.Equals(x.Pasta, p.Pasta, StringComparison.OrdinalIgnoreCase));
        if (n != null && n.TemGit) Rodar(n, "consultando…", delegate { Operacoes.Situacao(n); }, null);
    }

    public static void Acrescentar(string pasta, string nome, string abrir)
    {
        pasta = Path.GetFullPath(pasta).TrimEnd('\\');
        Cfg.Tirados.RemoveAll(x => string.Equals(x, pasta, StringComparison.OrdinalIgnoreCase));
        bool vizinha = string.Equals(Path.GetDirectoryName(pasta), Catalogo.Raiz.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
        if (!vizinha || !string.IsNullOrEmpty(nome) || !string.IsNullOrEmpty(abrir))
        {
            Cfg.Pastas.RemoveAll(m => string.Equals(Json.Texto(m, "caminho"), pasta, StringComparison.OrdinalIgnoreCase));
            Dictionary<string, object> m2 = new Dictionary<string, object>();
            m2["caminho"] = pasta;
            if (!string.IsNullOrEmpty(nome)) m2["nome"] = nome;
            if (!string.IsNullOrEmpty(abrir)) m2["abrir"] = abrir;
            Cfg.Pastas.Add(m2);
        }
        Cfg.Gravar();
        Carregar();
        Programa p = Programas.FirstOrDefault(x => string.Equals(x.Pasta, pasta, StringComparison.OrdinalIgnoreCase));
        if (p != null && p.TemGit) Rodar(p, "consultando…", delegate { Operacoes.Situacao(p); }, null);
    }
}

class Envio { public string Nome, Email, Mensagem; public List<Mudanca> Arquivos; }
