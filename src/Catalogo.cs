// Catálogo e descoberta: quais programas o Dock mostra. Vêm das pastas vizinhas do Dock dentro de Scripts e das
// pastas acrescentadas à mão. O programas.json (na pasta do Dock, vai no git) diz como cada um abre e gera o exe;
// a pasta sem entrada no catálogo abre a própria pasta. O gosto de cada pessoa fica em %APPDATA%\Dock\config.json.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

class Mudanca
{
    public string Codigo, Caminho, Antigo;
    public string Tipo { get { return Codigo == "??" ? "novo" : Codigo.Contains("D") ? "apagado" : Codigo.Contains("R") ? "renomeado" : "alterado"; } }
    public override string ToString() { return Caminho + "  (" + Tipo + ")"; }
}

/** Um programa: o que o catálogo diz dele e a última situação lida (git e executável). */
class Programa
{
    // do catálogo (ou deduzido da pasta)
    public string Id, Nome, Tec, Desc, Repo, Logo, Exe, Abrir, Processo, Ramo = "main";
    public string Pasta;                    // caminho completo
    public List<string> Fontes = new List<string>(), IgnorarFontes = new List<string>();
    public Dictionary<string, object> Testes;
    public Dictionary<string, object> Rodar;   // como abrir direto do código, sem exe (venv, importa, cmd, args)
    public List<Dictionary<string, object>> Gerar = new List<Dictionary<string, object>>();
    public bool Manual, NoCatalogo, EhDock;

    // situação
    public volatile string Ocupado;         // o que está fazendo agora ("atualizando…"); null quando livre
    public bool TemGit, RepoOk, RemotoOk;
    public string RamoAtual, Local, Remoto;   // Local e Remoto: "hash · dd/mm HH:MM"
    public int Frente, Atras, SemEnviar;
    public List<Mudanca> Mudancas = new List<Mudanca>();
    public bool ExeExiste, ExeVelho;
    public DateTime ExeData;

    public string NomePasta { get { return Path.GetFileName(Pasta.TrimEnd('\\')); } }
    public bool NoGit { get { return TemGit || Repo != null; } }
    public string ExeCaminho { get { return Exe == null ? null : Path.Combine(Pasta, Exe); } }
    public string ExeNome { get { return Exe == null ? null : Path.GetFileName(Exe); } }
    public string RepoUrl { get { return Repo == null ? null : "https://github.com/" + Repo + ".git"; } }
    public string RepoWeb { get { return Repo == null ? null : "https://github.com/" + Repo; } }
}

/** Uma linha de estado: nível, ícone e texto curto. Estado nunca é só cor. */
class Estado
{
    public Nivel Nivel; public string Icone, Texto;
    public Estado(Nivel n, string ic, string t) { Nivel = n; Icone = ic; Texto = t; }
    public static int Peso(Nivel n) { return n == Nivel.Erro ? 3 : n == Nivel.Alerta ? 2 : n == Nivel.Acento ? 1 : 0; }
}

static class Leitura
{
    static string Plural(int n, string s, string p) { return n + " " + (n == 1 ? s : p); }

    public static Estado GitHub(Programa p)
    {
        if (!p.NoGit) return new Estado(Nivel.Neutro, "traco", "fora do git");
        if (!p.TemGit) return new Estado(Nivel.Erro, "erro", "sem repositório");
        if (!p.RepoOk) return new Estado(Nivel.Erro, "erro", "repositório quebrado");
        if (!p.RemotoOk) return new Estado(Nivel.Alerta, "alerta", "sem a versão do GitHub");
        if (p.RamoAtual != null && p.RamoAtual != p.Ramo && p.RamoAtual != "HEAD") return new Estado(Nivel.Alerta, "alerta", "na branch " + p.RamoAtual);
        if (p.SemEnviar > 0 && p.Atras > 0) return new Estado(Nivel.Erro, "erro", "divergente · " + p.SemEnviar + "↑ " + p.Atras + "↓");
        if (p.Atras > 0) return new Estado(Nivel.Alerta, "atras", Plural(p.Atras, "commit", "commits") + " atrás");
        if (p.SemEnviar > 0) return new Estado(Nivel.Acento, "frente", Plural(p.SemEnviar, "commit", "commits") + " à frente");
        return new Estado(Nivel.Ok, "ok", "em dia");
    }

    public static Estado Executavel(Programa p)
    {
        if (p.Exe == null && p.Rodar != null) return new Estado(Nivel.Neutro, "traco", "o código, sem exe");
        if (p.Rodar != null && p.Gerar.Count > 0 && (!p.ExeExiste || p.ExeVelho))
            return new Estado(Nivel.Alerta, "alerta", (p.ExeExiste ? "código mais novo" : "não gerado") + " · abre do código");
        if (p.Exe == null) return new Estado(Nivel.Neutro, "traco", p.Abrir ?? "a pasta");
        if (!p.ExeExiste) return new Estado(Nivel.Alerta, "alerta", "não gerado");
        if (p.ExeVelho) return new Estado(Nivel.Alerta, "alerta", "código mais novo");
        return new Estado(Nivel.Ok, "ok", "em dia · " + p.ExeData.ToString("dd/MM HH:mm"));
    }

    public static string Alteracoes(Programa p)
    {
        int n = p.Mudancas.Count;
        return n == 0 ? null : Plural(n, "arquivo", "arquivos");
    }

    /** A ação que resolve a situação: a mesma no cartão, na janela compacta e no menu. */
    public static string[] Sugerida(Programa p)
    {
        if (p.NoGit && (!p.TemGit || !p.RepoOk)) return new[] { "atualizar", "Reparar" };
        if (p.TemGit && (p.Atras > 0 || (p.RamoAtual != null && p.RamoAtual != p.Ramo && p.RamoAtual != "HEAD"))) return new[] { "atualizar", "Atualizar" };
        if (p.TemGit && (p.SemEnviar > 0 || p.Mudancas.Count > 0)) return new[] { "enviar", "Enviar" };
        if (ExePorGerar(p)) return new[] { "gerar", "Gerar exe" };
        return null;
    }

    /** O exe falta ou está mais velho que o código, e o catálogo sabe gerá-lo. */
    public static bool ExePorGerar(Programa p)
    {
        return p.Exe != null && p.Gerar.Count > 0 && (!p.ExeExiste || p.ExeVelho);
    }

    /** Algo a fazer: atrás ou à frente do GitHub, alterações na pasta, exe por gerar. */
    public static bool PedeAtencao(Programa p)
    {
        Nivel g = GitHub(p).Nivel;
        return g == Nivel.Alerta || g == Nivel.Erro || Sugerida(p) != null || Executavel(p).Nivel == Nivel.Alerta;
    }

    public static Estado Pior(Programa p)
    {
        Estado a = GitHub(p), b = Executavel(p);
        Estado w = Estado.Peso(a.Nivel) >= Estado.Peso(b.Nivel) ? a : b;
        if (p.Mudancas.Count > 0 && Estado.Peso(w.Nivel) < Estado.Peso(Nivel.Alerta)) w = new Estado(Nivel.Alerta, "alerta", Plural(p.Mudancas.Count, "arquivo alterado", "arquivos alterados"));
        return w;
    }

    /** O símbolo da marca no canto do logo, ou null quando nada pede ação. */
    public static string Marca(Programa p, out Nivel nivel)
    {
        Estado w = Pior(p);
        nivel = w.Nivel;
        if (w.Nivel == Nivel.Alerta) return GitHub(p).Nivel == Nivel.Alerta && GitHub(p).Icone == "atras" ? "atras" : "exclama";
        if (w.Nivel == Nivel.Erro) return "exclama";
        if (w.Nivel == Nivel.Acento) return "frente";
        return null;
    }

    /** Resumo de uma linha para a janela compacta: o que pesa, junto. */
    public static Estado Resumo(Programa p)
    {
        if (p.Ocupado != null) return new Estado(Nivel.Neutro, "carrega", p.Ocupado);
        Estado g = GitHub(p), e = Executavel(p);
        List<string> partes = new List<string>();
        if (g.Nivel != Nivel.Ok && g.Nivel != Nivel.Neutro) partes.Add(g.Texto);
        if (p.Mudancas.Count > 0) partes.Add(p.Mudancas.Count + (p.Mudancas.Count == 1 ? " alterado" : " alterados"));
        if (e.Nivel == Nivel.Alerta) partes.Add(p.ExeExiste ? "exe velho" : "sem exe");
        if (partes.Count == 0) return p.NoGit ? new Estado(Nivel.Ok, "ok", "em dia") : new Estado(Nivel.Neutro, "traco", "fora do git");
        Estado w = Pior(p);
        Nivel n = w.Nivel == Nivel.Ok || w.Nivel == Nivel.Neutro ? Nivel.Alerta : w.Nivel;
        string ic = n == Nivel.Acento ? "frente" : n == Nivel.Erro ? "erro" : g.Icone == "atras" ? "atras" : "alerta";
        return new Estado(n, ic, string.Join(" · ", partes.ToArray()));
    }

    /** Abre do código quando o catálogo sabe rodar e o exe falta ou está mais velho que o código. */
    public static bool AbreDoCodigo(Programa p)
    {
        return p.Rodar != null && (p.Exe == null || !p.ExeExiste || p.ExeVelho);
    }

    public static bool PodeAbrir(Programa p)
    {
        if (p.Ocupado != null || p.EhDock) return false;
        if (p.Rodar != null) return true;
        if (p.Exe != null) return p.ExeExiste || p.Gerar.Count > 0;
        return true;
    }
}

/** O gosto de cada pessoa: pastas acrescentadas, programas ocultos, vista, tema e posição das janelas. */
class Config
{
    public List<Dictionary<string, object>> Pastas = new List<Dictionary<string, object>>();
    public List<string> Tirados = new List<string>();   // os ocultos (a chave "tirados" ficou da primeira versão)
    public string Vista = "expandida", Tema = "grafite";
    public int[] Janela, Compacta;      // x, y, largura, altura (e 1 se maximizada); x, y
    public bool Registro;

    static string Arquivo { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Dock\\config.json"); } }

    public static Config Ler()
    {
        Config c = new Config();
        try
        {
            if (!File.Exists(Arquivo)) return c;
            Dictionary<string, object> d = Json.Objeto(new JavaScriptSerializer().DeserializeObject(File.ReadAllText(Arquivo, Encoding.UTF8)));
            if (d == null) return c;
            foreach (object o in Json.Lista(d, "pastas")) { Dictionary<string, object> x = Json.Objeto(o); if (x != null) c.Pastas.Add(x); }
            foreach (object o in Json.Lista(d, "tirados")) if (o is string) c.Tirados.Add((string)o);
            c.Vista = Json.Texto(d, "vista") ?? c.Vista;
            c.Tema = Json.Texto(d, "tema") ?? c.Tema;
            c.Janela = Json.Inteiros(d, "janela");
            c.Compacta = Json.Inteiros(d, "compacta");
            c.Registro = Json.Texto(d, "registro") == "aberto";
        }
        catch { }
        return c;
    }

    public void Gravar()
    {
        try
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["pastas"] = Pastas;
            d["tirados"] = Tirados;
            d["vista"] = Vista;
            d["tema"] = Tema;
            if (Janela != null) d["janela"] = Janela;
            if (Compacta != null) d["compacta"] = Compacta;
            d["registro"] = Registro ? "aberto" : "fechado";
            Directory.CreateDirectory(Path.GetDirectoryName(Arquivo));
            File.WriteAllText(Arquivo, new JavaScriptSerializer().Serialize(d), new UTF8Encoding(false));
        }
        catch { }
    }
}

static class Json
{
    public static Dictionary<string, object> Objeto(object o) { return o as Dictionary<string, object>; }

    public static IEnumerable<object> Lista(Dictionary<string, object> d, string k)
    {
        object o;
        if (d != null && d.TryGetValue(k, out o) && o is IEnumerable && !(o is string)) foreach (object x in (IEnumerable)o) yield return x;
    }

    public static string Texto(Dictionary<string, object> d, string k)
    {
        object o;
        return d != null && d.TryGetValue(k, out o) && o != null ? Convert.ToString(o, System.Globalization.CultureInfo.InvariantCulture) : null;
    }

    public static List<string> Textos(Dictionary<string, object> d, string k)
    {
        List<string> l = new List<string>();
        foreach (object o in Lista(d, k)) if (o is string) l.Add((string)o);
        return l;
    }

    public static int[] Inteiros(Dictionary<string, object> d, string k)
    {
        List<int> l = new List<int>();
        foreach (object o in Lista(d, k)) { try { l.Add(Convert.ToInt32(o)); } catch { } }
        return l.Count > 0 ? l.ToArray() : null;
    }

    public static bool Sim(Dictionary<string, object> d, string k)
    {
        object o;
        return d != null && d.TryGetValue(k, out o) && o is bool && (bool)o;
    }
}

static class Catalogo
{
    /** Pasta do Dock: a do Dock.exe, ou a primeira acima dela com o programas.json (rodando de outro lugar). */
    public static readonly string PastaDock = AcharPastaDock();
    /** A pasta Scripts: a de cima do Dock. */
    public static readonly string Raiz = Path.GetDirectoryName(PastaDock.TrimEnd('\\'));

    static string AcharPastaDock()
    {
        string d = Path.GetDirectoryName(Application.ExecutablePath);
        for (string x = d; x != null; x = Path.GetDirectoryName(x))
            if (File.Exists(Path.Combine(x, "programas.json"))) return x;
        return d;
    }

    static string Arquivo { get { return Path.Combine(PastaDock, "programas.json"); } }

    /** Lê o catálogo e as pastas e monta a lista. `erro` diz se o programas.json não pôde ser lido. */
    public static List<Programa> Montar(Config cfg, out string erro)
    {
        erro = null;
        List<Dictionary<string, object>> entradas = new List<Dictionary<string, object>>();
        HashSet<string> ignorar = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "manual", "node_modules" };
        try
        {
            Dictionary<string, object> raiz = Json.Objeto(new JavaScriptSerializer().DeserializeObject(File.ReadAllText(Arquivo, Encoding.UTF8)));
            foreach (string s in Json.Textos(raiz, "ignorar")) ignorar.Add(s);
            foreach (object o in Json.Lista(raiz, "programas")) { Dictionary<string, object> e = Json.Objeto(o); if (e != null) entradas.Add(e); }
        }
        catch (Exception e) { erro = "programas.json: " + e.Message; }

        List<Programa> l = new List<Programa>();
        HashSet<string> vistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        List<string> pastas = new List<string>();
        try
        {
            foreach (string d in Directory.GetDirectories(Raiz))
            {
                string n = Path.GetFileName(d);
                if (n.StartsWith("_") || n.StartsWith(".") || ignorar.Contains(n)) continue;
                pastas.Add(d);
            }
        }
        catch { }

        foreach (string d in pastas)
        {
            Programa p = DaPasta(d, entradas);
            vistas.Add(p.Pasta);
            l.Add(p);
        }
        foreach (Dictionary<string, object> m in cfg.Pastas)
        {
            string d = Json.Texto(m, "caminho");
            if (d == null || !Directory.Exists(d) || vistas.Contains(Path.GetFullPath(d))) continue;
            Programa p = DaPasta(Path.GetFullPath(d), entradas);
            p.Manual = true;
            string nome = Json.Texto(m, "nome"), abrir = Json.Texto(m, "abrir");
            if (!string.IsNullOrEmpty(nome)) p.Nome = nome;
            if (!string.IsNullOrEmpty(abrir)) { p.Abrir = abrir; if (abrir.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && p.Exe == null) p.Exe = abrir; }
            vistas.Add(p.Pasta);
            l.Add(p);
        }

        // ordem: a do catálogo, depois as outras pelo nome; o próprio Dock por último
        Func<Programa, int> ordem = delegate (Programa p)
        {
            if (p.EhDock) return 10000;
            int i = entradas.FindIndex(e => Json.Texto(e, "id") == p.Id);
            return i >= 0 && p.NoCatalogo ? i : 5000;
        };
        return l.OrderBy(ordem).ThenBy(p => p.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    static Programa DaPasta(string pasta, List<Dictionary<string, object>> entradas)
    {
        pasta = Path.GetFullPath(pasta).TrimEnd('\\');
        Programa p = new Programa();
        p.Pasta = pasta;
        p.TemGit = Directory.Exists(Path.Combine(pasta, ".git")) || File.Exists(Path.Combine(pasta, ".git"));
        string origem = p.TemGit ? Origem(pasta) : null;
        string nome = Path.GetFileName(pasta);

        Dictionary<string, object> e = null;
        if (origem != null) e = entradas.FirstOrDefault(x => Json.Texto(x, "repo") != null && string.Equals(Json.Texto(x, "repo"), origem, StringComparison.OrdinalIgnoreCase));
        if (e == null) e = entradas.FirstOrDefault(x => Json.Textos(x, "pastas").Contains(nome, StringComparer.OrdinalIgnoreCase));

        if (e != null)
        {
            p.NoCatalogo = true;
            p.Id = Json.Texto(e, "id") ?? nome.ToLowerInvariant();
            p.Nome = Json.Texto(e, "nome") ?? nome;
            p.Tec = Json.Texto(e, "tec");
            p.Desc = Json.Texto(e, "desc");
            p.Repo = Json.Texto(e, "repo");
            p.Ramo = Json.Texto(e, "ramo") ?? "main";
            p.Logo = Json.Texto(e, "logo");
            p.Exe = Json.Texto(e, "exe");
            p.Abrir = Json.Texto(e, "abrir");
            p.Processo = Json.Texto(e, "processo");
            p.Fontes = Json.Textos(e, "fontes");
            p.IgnorarFontes = Json.Textos(e, "ignorarFontes");
            p.Testes = Json.Objeto(e.ContainsKey("testes") ? e["testes"] : null);
            p.Rodar = Json.Objeto(e.ContainsKey("rodar") ? e["rodar"] : null);
            foreach (object o in Json.Lista(e, "gerar")) { Dictionary<string, object> s = Json.Objeto(o); if (s != null) p.Gerar.Add(s); }
            // a pasta com git de outro repositório não é este programa
            if (origem != null && p.Repo != null && !string.Equals(origem, p.Repo, StringComparison.OrdinalIgnoreCase)) p.Repo = origem;
        }
        else
        {
            p.Id = nome.ToLowerInvariant();
            p.Nome = Bonito(nome);
            p.Tec = Tecnologia(pasta);
            p.Repo = origem;
        }
        if (p.Repo == null && origem != null) p.Repo = origem;
        p.EhDock = string.Equals(pasta, PastaDock.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
        return p;
    }

    /** "dono/nome" do remoto origin do GitHub, lido do .git\config (sem rodar o git). */
    public static string Origem(string pasta)
    {
        try
        {
            string cfg = Path.Combine(pasta, ".git\\config");
            if (!File.Exists(cfg)) return null;
            bool emOrigin = false;
            foreach (string linha in File.ReadAllLines(cfg))
            {
                string t = linha.Trim();
                if (t.StartsWith("[")) { emOrigin = t.Replace(" ", "") == "[remote\"origin\"]"; continue; }
                if (!emOrigin || !t.StartsWith("url")) continue;
                Match m = Regex.Match(t, "github\\.com[:/]+([^/\\s]+)/([^/\\s]+?)(\\.git)?/?$", RegexOptions.IgnoreCase);
                if (m.Success) return m.Groups[1].Value + "/" + m.Groups[2].Value;
            }
        }
        catch { }
        return null;
    }

    public static string Bonito(string pasta)
    {
        string n = Regex.Replace(pasta, "^substation_", "", RegexOptions.IgnoreCase).Replace('_', ' ').Replace('-', ' ').Trim();
        if (n.Length == 0) n = pasta;
        return char.ToUpper(n[0]) + n.Substring(1);
    }

    public static string Tecnologia(string pasta)
    {
        Func<string, bool> tem = delegate (string f) { return File.Exists(Path.Combine(pasta, f)); };
        try
        {
            if (tem("package.json")) return tem("vite.config.ts") || tem("tsconfig.json") ? "TypeScript" : "Node";
            if (tem("pyproject.toml") || tem("requirements.txt") || Directory.GetFiles(pasta, "*.py").Length > 0) return "Python";
            if (Directory.GetFiles(pasta, "*.csproj").Length > 0 || Directory.GetFiles(pasta, "*.sln").Length > 0) return "C#";
            if (Directory.GetFiles(pasta, "*.html").Length > 0) return "HTML";
            if (Directory.GetFiles(pasta, "*.lsp").Length > 0) return "LISP";
        }
        catch { }
        return "pasta";
    }

    /** O que abrir numa pasta sem catálogo: um .exe, um .bat ou um .html da raiz, se houver só um. */
    public static string AbrirSugerido(string pasta)
    {
        try
        {
            foreach (string padrao in new[] { "*.exe", "*.bat", "*.html" })
            {
                string[] f = Directory.GetFiles(pasta, padrao).Where(x => !Path.GetFileName(x).StartsWith("Painel", StringComparison.OrdinalIgnoreCase)).ToArray();
                if (f.Length == 1) return Path.GetFileName(f[0]);
            }
        }
        catch { }
        return null;
    }
}
