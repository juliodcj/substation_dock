// Operações de um programa: situação no git e do executável, verificar, atualizar, enviar, gerar e abrir.
// Vieram do Painel.exe que cada repositório tinha (substation_artemis/exe/Painel.cs), agora genéricas: o que muda
// de um programa para o outro está no programas.json. Rodam sempre em segundo plano (Nucleo.Rodar).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static class Operacoes
{
    // ---------- execução de comandos ----------

    /** Código de saída quando o tempo-limite estoura: diferente de qualquer falha
        do comando, para quem chama poder dizer "interrompido" e não "falhou". */
    public const int TempoEsgotado = -2;

    /** Roda um comando na pasta do programa. As linhas em que `filtro` diz sim vão para o registro.
        `minutos` 0 = 10. Devolve o código de saída (-1 se não rodou, TempoEsgotado se estourou o tempo). */
    public static int Executar(Programa p, string arquivo, string args, Func<string, bool> filtro, StringBuilder saida, int minutos)
    {
        if (filtro != null) Nucleo.Escrever(p, Path.GetFileNameWithoutExtension(arquivo) + " " + args, Classe.Cmd);
        ProcessStartInfo i = new ProcessStartInfo(arquivo, args);
        i.WorkingDirectory = p.Pasta;
        i.UseShellExecute = false;
        i.CreateNoWindow = true;
        i.RedirectStandardOutput = true;
        i.RedirectStandardError = true;
        i.StandardOutputEncoding = Encoding.UTF8;
        i.StandardErrorEncoding = Encoding.UTF8;
        i.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";
        i.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
        i.EnvironmentVariables["PYTHONUTF8"] = "1";
        i.EnvironmentVariables["NO_COLOR"] = "1";
        i.EnvironmentVariables["PIP_NO_INPUT"] = "1";
        i.EnvironmentVariables["npm_config_color"] = "false";
        using (Process pr = new Process())
        {
            pr.StartInfo = i;
            DataReceivedEventHandler h = delegate (object o, DataReceivedEventArgs e)
            {
                if (e.Data == null) return;
                if (saida != null) lock (saida) saida.AppendLine(e.Data);
                if (filtro != null && e.Data.Trim().Length > 0 && filtro(e.Data)) Nucleo.Escrever(p, e.Data, Classe.Normal);
            };
            pr.OutputDataReceived += h;
            pr.ErrorDataReceived += h;
            try { pr.Start(); }
            catch (Exception e) { Nucleo.Escrever(p, "Não foi possível executar " + arquivo + ": " + e.Message, Classe.Erro); return -1; }
            pr.BeginOutputReadLine();
            pr.BeginErrorReadLine();
            if (!pr.WaitForExit((minutos > 0 ? minutos : 10) * 60000))
            {
                try { pr.Kill(); } catch { }
                Nucleo.Escrever(p, "Tempo esgotado: " + Path.GetFileName(arquivo) + " interrompido.", Classe.Erro);
                return TempoEsgotado;
            }
            pr.WaitForExit();
            return pr.ExitCode;
        }
    }

    static readonly Func<string, bool> Tudo = delegate (string l) { return true; };

    static string Git(Programa p, string args)
    {
        StringBuilder sb = new StringBuilder();
        return Executar(p, "git", "-c core.quotepath=false " + args, null, sb, 0) == 0 ? sb.ToString().TrimEnd() : null;
    }

    static bool GitMostrando(Programa p, string args)
    {
        return Executar(p, "git", "-c core.quotepath=false " + args, Tudo, null, 0) == 0;
    }

    static int Contar(Programa p, string args)
    {
        int n;
        string s = Git(p, args);
        return s != null && int.TryParse(s.Trim(), out n) ? n : 0;
    }

    // ---------- situação ----------

    static bool RepoValido(Programa p)
    {
        return File.Exists(Path.Combine(p.Pasta, ".git\\HEAD")) && Git(p, "rev-parse --git-dir") != null;
    }

    /** Lê a situação no git (sem ir ao GitHub) e a do executável. */
    public static void Situacao(Programa p)
    {
        p.TemGit = Directory.Exists(Path.Combine(p.Pasta, ".git"));
        if (p.TemGit)
        {
            p.RepoOk = RepoValido(p);
            p.Frente = p.Atras = p.SemEnviar = 0;
            p.RamoAtual = null; p.Local = null; p.Remoto = null;
            List<Mudanca> mud = new List<Mudanca>();
            if (p.RepoOk)
            {
                // repositório ainda sem commit: o rev-parse falha, mas a branch já tem nome
                p.RamoAtual = Git(p, "rev-parse --abbrev-ref HEAD") ?? Git(p, "symbolic-ref --short HEAD");
                p.Local = Git(p, "log -1 --format=\"%h · %cd\" --date=format:\"%d/%m %H:%M\" HEAD");
                p.Remoto = Git(p, "log -1 --format=\"%h · %cd\" --date=format:\"%d/%m %H:%M\" origin/" + p.Ramo);
                p.RemotoOk = p.Remoto != null;
                string cont = p.RemotoOk ? Git(p, "rev-list --left-right --count HEAD...origin/" + p.Ramo) : null;
                if (cont != null)
                {
                    string[] x = cont.Split(new[] { '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    int f = 0, a = 0;
                    if (x.Length > 0) int.TryParse(x[0], out f);
                    if (x.Length > 1) int.TryParse(x[1], out a);
                    p.Frente = f; p.Atras = a;
                }
                // commits que não estão em nenhuma branch do GitHub
                p.SemEnviar = Contar(p, "rev-list --count HEAD --not --remotes=origin");
                mud = LerMudancas(p);
            }
            p.Mudancas = mud;
        }
        SituacaoExe(p);
    }

    static List<Mudanca> LerMudancas(Programa p)
    {
        List<Mudanca> l = new List<Mudanca>();
        string st = Git(p, "status --porcelain -z -uall");
        if (st == null) return l;
        string[] x = st.Replace("\r", "").Replace("\n", "").Split('\0');
        for (int k = 0; k < x.Length; k++)
        {
            string s = x[k];
            if (s.Length < 4) continue;
            Mudanca m = new Mudanca();
            m.Codigo = s.Substring(0, 2);
            m.Caminho = s.Substring(3);
            if (m.Codigo.Contains("R") || m.Codigo.Contains("C")) { if (k + 1 < x.Length) m.Antigo = x[++k]; }
            l.Add(m);
        }
        return l;
    }

    public static void SituacaoExe(Programa p)
    {
        if (p.Exe == null) { p.ExeExiste = false; p.ExeVelho = false; return; }
        string exe = p.ExeCaminho;
        p.ExeExiste = File.Exists(exe);
        if (!p.ExeExiste) { p.ExeVelho = true; return; }
        p.ExeData = File.GetLastWriteTime(exe);
        p.ExeVelho = FonteMaisNova(p) > p.ExeData.AddSeconds(5);
    }

    /** Data do arquivo mais novo entre as fontes do executável (pastas inteiras ou arquivos). */
    static DateTime FonteMaisNova(Programa p)
    {
        DateTime d = DateTime.MinValue;
        foreach (string f0 in p.Fontes)
        {
            string c = Path.Combine(p.Pasta, f0);
            try
            {
                if (File.Exists(c)) { DateTime t = File.GetLastWriteTime(c); if (t > d) d = t; continue; }
                if (!Directory.Exists(c)) continue;
                foreach (string f in Directory.GetFiles(c, "*", SearchOption.AllDirectories))
                {
                    if (f.Contains("\\__pycache__\\") || f.Contains("\\node_modules\\") || f.EndsWith(".pyc")) continue;
                    bool fora = false;
                    foreach (string ig in p.IgnorarFontes) if (f.EndsWith(ig, StringComparison.OrdinalIgnoreCase)) fora = true;
                    if (fora) continue;
                    DateTime t = File.GetLastWriteTime(f);
                    if (t > d) d = t;
                }
            }
            catch { }
        }
        return d;
    }

    // ---------- verificar ----------

    static void GarantirOrigem(Programa p)
    {
        if (p.RepoUrl != null && Git(p, "remote get-url origin") == null) Git(p, "remote add origin \"" + p.RepoUrl + "\"");
        string trava = Path.Combine(p.Pasta, ".git\\index.lock");
        if (File.Exists(trava) && Process.GetProcessesByName("git").Length == 0)
        {
            try { File.Delete(trava); Nucleo.Escrever(p, "Trava de um git interrompido (.git\\index.lock) removida.", Classe.Alerta); } catch { }
        }
    }

    /** Busca no GitHub (fetch). Devolve false sem acesso. `escrever`: põe o resultado no registro. */
    public static bool Verificar(Programa p, bool escrever)
    {
        if (!p.TemGit) return true;
        if (!RepoValido(p)) { if (escrever) Nucleo.Escrever(p, "Repositório quebrado: Reparar recria a partir do GitHub.", Classe.Erro); return true; }
        GarantirOrigem(p);
        bool ok = Executar(p, "git", "-c core.quotepath=false fetch origin --prune", escrever ? Tudo : null, null, 2) == 0;
        if (escrever)
        {
            Situacao(p);
            if (!ok) Nucleo.Escrever(p, "Sem acesso ao GitHub: vale a última consulta.", Classe.Alerta);
            else
            {
                Estado e = Leitura.GitHub(p);
                Nucleo.Escrever(p, e.Texto, e.Nivel == Nivel.Ok ? Classe.Ok : e.Nivel == Nivel.Erro ? Classe.Erro : e.Nivel == Nivel.Alerta ? Classe.Alerta : Classe.Normal);
            }
        }
        return ok;
    }

    // ---------- atualizar ----------

    static string Plural(int n, string s, string pl) { return n + " " + (n == 1 ? s : pl); }

    public static void Atualizar(Programa p)
    {
        if (p.RepoUrl == null && !p.TemGit) { Nucleo.Escrever(p, "Fora do git: nada a atualizar.", Classe.Normal); return; }
        if (!p.TemGit || !RepoValido(p))
        {
            string q = p.TemGit ? "O repositório desta pasta está quebrado (o OneDrive às vezes apaga arquivos da pasta .git)."
                                : "A pasta não tem o repositório do GitHub.";
            if (!Nucleo.Perguntar("Reparar " + p.Nome + "?", q + "\n\nO repositório é recriado a partir de " + p.Repo + ". Os arquivos da pasta ficam como estão; o que difere do GitHub aparece como alteração.", "Reparar")) return;
            if (!Recriar(p)) return;
            p.TemGit = true;
        }
        GarantirOrigem(p);
        if (p.RepoUrl != null) Git(p, "remote set-url origin \"" + p.RepoUrl + "\"");
        if (!GitMostrando(p, "fetch origin --prune")) { Nucleo.Escrever(p, "Sem acesso ao GitHub.", Classe.Erro); Nucleo.Avisa("Sem acesso ao GitHub.", true); return; }
        Situacao(p);
        if (!p.RemotoOk)
        {
            // repositório novo: não há versão para trazer, e seguir guardaria as alterações no stash à toa
            Nucleo.Escrever(p, "O GitHub ainda não tem a " + p.Ramo + " de " + p.Nome + ": não há o que atualizar. O primeiro Enviar cria.", Classe.Alerta);
            return;
        }
        if (p.Atras == 0 && p.SemEnviar == 0 && p.RamoAtual == p.Ramo) { Nucleo.Escrever(p, "Em dia com o GitHub.", Classe.Ok); return; }

        string marca = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        int mud = p.Mudancas.Count;
        if (p.SemEnviar > 0 || mud > 0)
        {
            List<string> partes = new List<string>();
            if (mud > 0) partes.Add("alterações em " + Plural(mud, "arquivo", "arquivos"));
            if (p.SemEnviar > 0) partes.Add(Plural(p.SemEnviar, "commit", "commits") + " que não estão no GitHub");
            string texto = "Esta pasta tem " + string.Join(" e ", partes.ToArray()) + ".\n\n"
                + (p.SemEnviar > 0 ? "Os commits ficam na branch backup/" + marca + ". " : "")
                + (mud > 0 ? "As alterações atravessam a atualização (git stash) e voltam para a pasta. " : "")
                + "Depois a pasta fica igual ao GitHub.";
            if (!Nucleo.Perguntar("Atualizar " + p.Nome + " do GitHub?", texto, p.SemEnviar > 0 ? "Guardar e atualizar" : "Atualizar")) { Nucleo.Escrever(p, "Cancelado.", Classe.Normal); return; }
        }
        if (p.SemEnviar > 0)
        {
            if (!GitMostrando(p, "branch backup/" + marca + " HEAD")) return;
            Nucleo.Escrever(p, "Commits guardados na branch backup/" + marca + ".", Classe.Ok);
        }
        bool trocouDock = p.EhDock && PrepararDockParaAtualizar(p);
        if (trocouDock) Situacao(p);
        bool guardou = false;
        if (p.Mudancas.Count > 0)
        {
            if (!GitMostrando(p, "stash push -u -m \"dock " + marca + "\"")) return;
            guardou = true;
        }
        if (p.RamoAtual != p.Ramo) Nucleo.Escrever(p, "Voltando para a " + p.Ramo + " (estava em " + p.RamoAtual + ").", Classe.Normal);
        if (!GitMostrando(p, "checkout -f -B " + p.Ramo + " origin/" + p.Ramo))
        {
            if (guardou) Nucleo.Escrever(p, "As alterações estão no stash \"dock " + marca + "\".", Classe.Alerta);
            return;
        }
        Git(p, "branch --set-upstream-to=origin/" + p.Ramo);
        if (guardou)
        {
            if (GitMostrando(p, "stash pop")) Nucleo.Escrever(p, "As alterações continuam na pasta.", Classe.Normal);
            else
            {
                Git(p, "reset --hard -q");
                Nucleo.Escrever(p, "As alterações conflitam com a versão nova e ficaram no stash \"dock " + marca + "\" (git stash list).", Classe.Alerta);
                Nucleo.Avisar("Alterações guardadas", "As alterações de " + p.Nome + " conflitam com a versão nova do GitHub e ficaram guardadas no stash \"dock " + marca + "\".\n\nA pasta ficou igual ao GitHub. Quem cuida do repositório junta as alterações.");
            }
        }
        Nucleo.Escrever(p, "Versão atual: " + Git(p, "log -1 --format=\"%h %s\""), Classe.Ok);
        SituacaoExe(p);
        if (p.Exe != null && p.ExeExiste && p.ExeVelho) Nucleo.Escrever(p, "O código mudou: " + p.ExeNome + " ficou mais velho que o código.", Classe.Alerta);
        Nucleo.Avisa(p.Nome + " atualizado.", false);
        if (p.EhDock)
        {
            // o catálogo pode ter mudado
            Control c = Application.OpenForms.Count > 0 ? Application.OpenForms[0] : null;
            if (c != null) c.BeginInvoke((Action)Nucleo.Carregar);
            if (trocouDock) Nucleo.OferecerReabrir();
        }
    }

    static bool Recriar(Programa p)
    {
        string git = Path.Combine(p.Pasta, ".git");
        try
        {
            if (Directory.Exists(git))
            {
                string velho = git + ".quebrado-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                Directory.Move(git, velho);
                Nucleo.Escrever(p, "Repositório antigo movido para " + Path.GetFileName(velho) + ".", Classe.Normal);
            }
        }
        catch (Exception e) { Nucleo.Escrever(p, "Não foi possível mover a pasta .git (algum programa a usa): " + e.Message, Classe.Erro); return false; }
        return GitMostrando(p, "init -q -b " + p.Ramo)
            && GitMostrando(p, "remote add origin \"" + p.RepoUrl + "\"")
            && GitMostrando(p, "fetch origin --prune")
            && GitMostrando(p, "reset -q origin/" + p.Ramo);
    }

    // ---------- o próprio Dock ----------
    // O Dock.exe vai no git. O Windows não deixa sobrescrever o exe aberto, mas deixa renomeá-lo: antes de o git ou o
    // compilador escreverem o Dock.exe, o que está rodando vira Dock.old.exe (apagado na próxima abertura).

    public static string DockExe { get { return Path.Combine(Catalogo.PastaDock, "Dock.exe"); } }
    public static string DockVelho { get { return Path.Combine(Catalogo.PastaDock, "Dock.old.exe"); } }

    static bool RodandoDoDockExe()
    {
        return string.Equals(Path.GetFullPath(Application.ExecutablePath), Path.GetFullPath(DockExe), StringComparison.OrdinalIgnoreCase);
    }

    /** Tira o Dock.exe aberto do caminho (vira Dock.old.exe). */
    static bool TirarDockDoCaminho(Programa p)
    {
        if (!RodandoDoDockExe() || !File.Exists(DockExe)) return true;
        try { if (File.Exists(DockVelho)) File.Delete(DockVelho); File.Move(DockExe, DockVelho); return true; }
        catch (Exception e) { Nucleo.Escrever(p, "Não foi possível trocar o Dock.exe: " + e.Message, Classe.Erro); return false; }
    }

    /** Antes de atualizar o Dock: se o Dock.exe vai mudar, sai do caminho e volta à versão do commit atual (para
        não virar alteração local). Devolve true se o Dock.exe vai ser trocado. */
    static bool PrepararDockParaAtualizar(Programa p)
    {
        if (string.IsNullOrEmpty(Git(p, "diff --name-only HEAD origin/" + p.Ramo + " -- Dock.exe"))) return false;
        if (!TirarDockDoCaminho(p)) return false;
        Git(p, "checkout -q HEAD -- Dock.exe");
        return true;
    }

    // ---------- enviar (direto na main) ----------

    static string Marcador(Programa p, string s)
    {
        if (s == null) return null;
        string py = s.Contains("{python}") ? AcharPython() : null;
        string csc = s.Contains("{csc}") ? Csc() : null;
        return s.Replace("{raiz}", p.Pasta).Replace("{tmp}", PastaTemp(p)).Replace("{venv}", VenvPython(p))
                .Replace("{python}", py ?? "python").Replace("{csc}", csc ?? "csc");
    }

    const int MinutosDosTestes = 10;

    /** direto: envio sem perguntas; só teste que falhou ou foi interrompido ainda pergunta. */
    static bool TestesPassam(Programa p, bool direto)
    {
        Dictionary<string, object> t = p.Testes;
        if (t == null) return true;
        List<string> quando = Json.Textos(t, "quando");
        if (quando.Count > 0 && !p.Mudancas.Any(m => quando.Any(q => m.Caminho.EndsWith(q, StringComparison.OrdinalIgnoreCase)))) return true;
        string cmd = Json.Texto(t, "cmd") ?? "";
        if (cmd.Contains("{venv}") && !File.Exists(VenvPython(p)))
        {
            if (direto) { Nucleo.Escrever(p, "Os testes não rodaram: o ambiente Python (.venv) ainda não existe.", Classe.Alerta); return true; }
            return Nucleo.Perguntar("Enviar sem os testes?", "O ambiente Python (.venv) de " + p.Nome + " ainda não existe: os testes não rodam.", "Enviar");
        }
        Nucleo.Escrever(p, "Rodando os testes…", Classe.Normal);
        StringBuilder s = new StringBuilder();
        int r = Executar(p, Marcador(p, cmd), Marcador(p, Json.Texto(t, "args") ?? ""),
            delegate (string l) { return Regex.IsMatch(l, "passed|failed|error|FAILED|ERROR|Tests|✓|×", RegexOptions.IgnoreCase); }, s, MinutosDosTestes);
        if (r == 0) { Nucleo.Escrever(p, "Testes passaram.", Classe.Ok); return true; }
        if (r == TempoEsgotado)
            return Nucleo.Perguntar("Testes de " + p.Nome + " interrompidos",
                "Os testes passaram de " + MinutosDosTestes + " minutos e foram interrompidos antes do fim: não há resultado, nem de falha.\n\nEnviar mesmo assim?",
                "Enviar mesmo assim");
        string[] ult = s.ToString().TrimEnd().Split('\n');
        Nucleo.Escrever(p, string.Join("\n", ult.Skip(Math.Max(0, ult.Length - 20)).Select(x => x.TrimEnd()).ToArray()), Classe.Normal);
        return Nucleo.Perguntar("Os testes de " + p.Nome + " falharam", "O registro mostra o que falhou.\n\nEnviar mesmo assim?", "Enviar mesmo assim");
    }

    public static bool NomeCerto(string s) { return s.Length >= 2; }
    public static bool EmailCerto(string s) { return Regex.IsMatch(s, "^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$"); }
    public static bool MensagemCerta(string s) { return s.Trim().Length >= 5; }

    /** O envio já descrito, que vai sem diálogo: todas as alterações com a mensagem do rascunho, ou só commits que já
        estão na pasta. Null quando falta a descrição, o nome ou o e-mail: aí o diálogo pergunta. */
    static Envio EnvioDescrito(Programa p, string nome, string email)
    {
        string msg = p.Mudancas.Count > 0 ? LerRascunho(p) ?? "" : "";
        if (p.Mudancas.Count > 0 && !MensagemCerta(msg)) return null;
        if (!NomeCerto(nome) || !EmailCerto(email)) return null;
        Envio e = new Envio();
        e.Nome = nome; e.Email = email; e.Mensagem = msg;
        e.Arquivos = new List<Mudanca>(p.Mudancas);
        return e;
    }

    public static void Enviar(Programa p)
    {
        if (!p.TemGit) return;
        if (!GitMostrando(p, "fetch origin --prune")) { Nucleo.Escrever(p, "Sem acesso ao GitHub.", Classe.Erro); Nucleo.Avisa("Sem acesso ao GitHub.", true); return; }
        Situacao(p);
        if (p.Mudancas.Count == 0 && p.SemEnviar == 0) { Nucleo.Escrever(p, "Nada a enviar.", Classe.Normal); return; }
        if (p.RamoAtual != p.Ramo)
        {
            Nucleo.Escrever(p, "A pasta está na branch " + p.RamoAtual + ", não na " + p.Ramo + ".", Classe.Alerta);
            Nucleo.Avisar("Enviar pede a " + p.Ramo, "A pasta de " + p.Nome + " está na branch " + p.RamoAtual + ".\n\nAtualizar volta à " + p.Ramo + " (as alterações continuam na pasta); depois é só enviar.");
            return;
        }
        if (p.Atras > 0)
        {
            Nucleo.Escrever(p, "O GitHub tem " + Plural(p.Atras, "commit", "commits") + " que esta pasta não tem.", Classe.Alerta);
            Nucleo.Avisar("Enviar pede atualizar antes", "O GitHub tem " + Plural(p.Atras, "commit", "commits") + " de " + p.Nome + " que esta pasta não tem.\n\nAtualizar traz esses commits e mantém as alterações na pasta; depois é só enviar.");
            return;
        }
        string nome = Git(p, "config user.name") ?? "", email = Git(p, "config user.email") ?? "";
        bool direto = EnvioDescrito(p, nome, email) != null;
        if (!TestesPassam(p, direto)) { Nucleo.Escrever(p, "Cancelado.", Classe.Normal); return; }

        // exe que vai no git e ficou mais velho que o código: gera, para irem juntos
        SituacaoExe(p);
        if (p.Exe != null && p.ExeVelho && p.Gerar.Count > 0 && Git(p, "ls-files -- \"" + p.Exe.Replace('\\', '/') + "\"") is string && Git(p, "ls-files -- \"" + p.Exe.Replace('\\', '/') + "\"").Length > 0)
        {
            bool gerar = p.EhDock || direto || Nucleo.Perguntar("Gerar " + p.ExeNome + " antes?", p.ExeNome + " vai no git e está mais velho que o código. Gerado agora, vai junto no envio.", "Gerar e enviar");
            if (gerar && !Gerar(p, false)) { Nucleo.Escrever(p, "Envio parado: o exe não foi gerado.", Classe.Erro); return; }
            p.Mudancas = LerMudancas(p);
        }

        Envio env = EnvioDescrito(p, nome, email);
        if (env != null)
        {
            // sem diálogo, o registro é onde se vê o que foi
            if (env.Arquivos.Count > 0) Nucleo.Escrever(p, "O que mudou: " + env.Mensagem, Classe.Normal);
            foreach (Mudanca m in env.Arquivos) Nucleo.Escrever(p, "  " + m, Classe.Normal);
        }
        else env = Nucleo.PedirEnvio(p, nome, email);
        if (env == null) { Nucleo.Escrever(p, "Cancelado.", Classe.Normal); return; }
        if (env.Nome != nome) Git(p, "config user.name \"" + env.Nome.Replace("\"", "") + "\"");
        if (env.Email != email) Git(p, "config user.email \"" + env.Email.Replace("\"", "") + "\"");

        string tmp = Path.Combine(Path.GetTempPath(), "dock-envio");
        Directory.CreateDirectory(tmp);
        if (env.Arquivos.Count > 0)
        {
            string lista = Path.Combine(tmp, "arquivos.txt");
            List<string> caminhos = new List<string>();
            foreach (Mudanca m in env.Arquivos) { caminhos.Add(m.Caminho); if (m.Antigo != null) caminhos.Add(m.Antigo); }
            File.WriteAllText(lista, string.Join("\0", caminhos.ToArray()) + "\0", new UTF8Encoding(false));
            if (!GitMostrando(p, "add -A --pathspec-from-file=\"" + lista + "\" --pathspec-file-nul")) return;
            string msg = Path.Combine(tmp, "mensagem.txt");
            File.WriteAllText(msg, env.Mensagem.Trim() + "\n", new UTF8Encoding(false));
            if (!GitMostrando(p, "commit -q -F \"" + msg + "\"")) return;
            ApagarRascunho(p);   // a mensagem já está no commit
        }
        if (!GitMostrando(p, "push origin HEAD:" + p.Ramo))
        {
            Nucleo.Escrever(p, "Não foi possível enviar. O commit continua nesta pasta.", Classe.Erro);
            Nucleo.Avisar("Envio recusado pelo GitHub", "O commit de " + p.Nome + " continua nesta pasta.\n\nCausas comuns: falta acesso de escrita em " + p.Repo + ", falta o login no GitHub (o git abre a janela de login) ou alguém enviou antes (Atualizar e enviar de novo).");
            return;
        }
        Nucleo.Escrever(p, "Enviado para a " + p.Ramo + ": " + p.RepoWeb + "/commits/" + p.Ramo, Classe.Ok);
        Nucleo.Avisa(p.Nome + " enviado ao GitHub.", false);
    }

    // ---------- rascunho da mensagem de envio ----------
    // Quem mexe no código (em geral uma sessão do Claude) acrescenta em .git/dock-mensagem.txt uma linha dizendo o que
    // mudou para quem usa. Fica dentro do .git: nunca vai para o GitHub. Com ele, o Enviar vai direto,
    // sem diálogo, e o apaga depois do commit.

    static string Rascunho(Programa p) { return Path.Combine(p.Pasta, ".git\\dock-mensagem.txt"); }

    /** O rascunho sem linhas vazias nem comentários (#), ou null. */
    public static string LerRascunho(Programa p)
    {
        try
        {
            string a = Rascunho(p);
            if (!File.Exists(a)) return null;
            string[] l = File.ReadAllLines(a, Encoding.UTF8).Select(x => x.Trim()).Where(x => x.Length > 0 && !x.StartsWith("#")).ToArray();
            return l.Length == 0 ? null : string.Join("\n", l);
        }
        catch { return null; }
    }

    static void ApagarRascunho(Programa p)
    {
        try { if (File.Exists(Rascunho(p))) File.Delete(Rascunho(p)); } catch { }
    }

    // ---------- Python ----------

    static string VenvPython(Programa p) { return Path.Combine(p.Pasta, ".venv\\Scripts\\python.exe"); }

    public static string AcharPython()
    {
        foreach (string d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
        {
            try
            {
                string c = Path.Combine(d.Trim().Trim('"'), "python.exe");
                if (d.Trim().Length > 0 && File.Exists(c) && c.IndexOf("WindowsApps", StringComparison.OrdinalIgnoreCase) < 0) return c;
            }
            catch { }
        }
        string[] bases = {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs\\Python"),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
        };
        foreach (string b in bases)
        {
            if (!Directory.Exists(b)) continue;
            foreach (string d in Directory.GetDirectories(b, "Python3*").OrderByDescending(x => x))
            {
                string c = Path.Combine(d, "python.exe");
                if (File.Exists(c)) return c;
            }
        }
        return null;
    }

    /** Cria o .venv e instala as dependências quando o pyproject (ou requirements) mudou. */
    static bool Venv(Programa p, string tipo, string importa)
    {
        string py = VenvPython(p);
        if (!File.Exists(py))
        {
            string sis = AcharPython();
            if (sis == null) { Nucleo.Escrever(p, "Python não encontrado: instale o Python 3 (winget install Python.Python.3.13).", Classe.Erro); return false; }
            Nucleo.Escrever(p, "Criando o ambiente Python (.venv)…", Classe.Normal);
            if (Executar(p, sis, "-m venv .venv", Tudo, null, 5) != 0 || !File.Exists(py)) { Nucleo.Escrever(p, "Falha ao criar o .venv.", Classe.Erro); return false; }
        }
        string fonte = Path.Combine(p.Pasta, tipo == "requirements" ? "requirements.txt" : "pyproject.toml");
        string marca = Path.Combine(p.Pasta, ".venv\\dock-dependencias.txt");
        // a pasta entra na assinatura: o pip install -e grava o caminho, e a pasta renomeada pede reinstalar
        string assinatura = p.Pasta + "\n" + (File.Exists(fonte) ? File.ReadAllText(fonte) : "");
        try { if (File.ReadAllText(marca) == assinatura) return true; } catch { }
        string args = tipo == "requirements" ? "-m pip install --disable-pip-version-check -r requirements.txt" : "-m pip install --disable-pip-version-check -e \".[dev]\"";
        Nucleo.Escrever(p, "Instalando as dependências…", Classe.Normal);
        Func<string, bool> filtro = delegate (string l) { return !l.StartsWith("Requirement already satisfied") && !l.StartsWith("  "); };
        if (Executar(p, py, args, filtro, null, 15) != 0)
        {
            // o OneDrive às vezes trava um arquivo do .venv no meio do pip (WinError 32); se tudo importa, segue
            if (string.IsNullOrEmpty(importa) || Executar(p, py, "-c \"" + importa + "\"", null, null, 2) != 0) { Nucleo.Escrever(p, "Falha no pip install.", Classe.Erro); return false; }
            Nucleo.Escrever(p, "O pip acusou erro, mas as dependências importam: seguindo.", Classe.Alerta);
            return true;
        }
        try { File.WriteAllText(marca, assinatura); } catch { }
        Nucleo.Escrever(p, "Dependências em dia.", Classe.Ok);
        return true;
    }

    // ---------- gerar o executável ----------

    public static string Csc()
    {
        string w = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        string c = Path.Combine(w, "Microsoft.NET\\Framework64\\v4.0.30319\\csc.exe");
        if (!File.Exists(c)) c = Path.Combine(w, "Microsoft.NET\\Framework\\v4.0.30319\\csc.exe");
        return File.Exists(c) ? c : null;
    }

    static string PastaTemp(Programa p) { return Path.Combine(Path.GetTempPath(), "dock-" + p.Id); }

    /** O programa desta pasta rodando (pelo caminho do exe). */
    static List<Process> Abertos(Programa p)
    {
        List<Process> l = new List<Process>();
        if (p.Exe == null || p.EhDock) return l;
        string nome = p.Processo ?? Path.GetFileNameWithoutExtension(p.Exe);
        foreach (Process x in Process.GetProcessesByName(nome))
        {
            try { if (string.Equals(Path.GetFullPath(x.MainModule.FileName), Path.GetFullPath(p.ExeCaminho), StringComparison.OrdinalIgnoreCase)) l.Add(x); }
            catch { }
        }
        return l;
    }

    static bool Fechar(Programa p)
    {
        List<Process> l = Abertos(p);
        if (l.Count == 0) return true;
        if (!Nucleo.Perguntar("Fechar " + p.Nome + "?", p.ExeNome + " está aberto e precisa fechar para ser gerado de novo. O que não foi salvo nele se perde.", "Fechar e gerar")) { Nucleo.Escrever(p, "Cancelado: " + p.Nome + " continua aberto.", Classe.Normal); return false; }
        foreach (Process x in l) { try { x.CloseMainWindow(); } catch { } }
        for (int t = 0; t < 40 && Abertos(p).Count > 0; t++) Thread.Sleep(250);
        if (Abertos(p).Count > 0) { Nucleo.Escrever(p, p.Nome + " não fechou (talvez esteja perguntando se salva).", Classe.Erro); return false; }
        return true;
    }

    static readonly Func<string, bool> FiltroPyInstaller = delegate (string l)
    {
        return !Regex.IsMatch(l, "^\\d+ (INFO|DEBUG): ") || Regex.IsMatch(l, "Building (PYZ|PKG|EXE) .*completed|Build complete");
    };

    /** Gera o executável seguindo os passos do catálogo. Trabalha numa pasta temporária fora do OneDrive e só o
        pronto vem para a pasta. `oferecerReabrir`: no Dock, oferece abrir a versão nova ao fim. */
    public static bool Gerar(Programa p, bool oferecerReabrir)
    {
        if (p.Gerar.Count == 0) { Nucleo.Escrever(p, "O catálogo não diz como gerar " + (p.ExeNome ?? "o executável") + ".", Classe.Alerta); return false; }
        if (!Fechar(p)) return false;
        Nucleo.Escrever(p, "Gerando " + (p.ExeNome ?? "o executável") + "…", Classe.Normal);
        string tmp = PastaTemp(p);
        try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch { }
        Directory.CreateDirectory(tmp);
        bool trocouDock = false;

        foreach (Dictionary<string, object> s in p.Gerar)
        {
            if (s.ContainsKey("venv"))
            {
                if (!Venv(p, Json.Texto(s, "venv"), Json.Texto(s, "importa"))) return false;
            }
            else if (s.ContainsKey("modulo"))
            {
                string mod = Json.Texto(s, "modulo");
                if (Executar(p, VenvPython(p), "-c \"import " + mod + "\"", null, null, 2) != 0)
                {
                    Nucleo.Escrever(p, "Instalando " + mod + "…", Classe.Normal);
                    if (Executar(p, VenvPython(p), "-m pip install --disable-pip-version-check " + (Json.Texto(s, "pip") ?? mod), Tudo, null, 10) != 0) { Nucleo.Escrever(p, "Falha ao instalar " + mod + ".", Classe.Erro); return false; }
                }
            }
            else if (s.ContainsKey("npm"))
            {
                string lockf = Path.Combine(p.Pasta, "package-lock.json"), inst = Path.Combine(p.Pasta, "node_modules\\.package-lock.json");
                if (!File.Exists(inst) || (File.Exists(lockf) && File.GetLastWriteTime(lockf) > File.GetLastWriteTime(inst)))
                {
                    if (Executar(p, "cmd.exe", "/c npm install --no-fund --no-audit", Tudo, null, 15) != 0) { Nucleo.Escrever(p, "Falha no npm install (o Node.js está instalado?).", Classe.Erro); return false; }
                }
            }
            else if (s.ContainsKey("icone"))
            {
                string destino = Marcador(p, Json.Texto(s, "icone"));
                try { IconeArquivo.Gravar(p.Logo ?? Icones.Caminhos["dock"], destino); }
                catch (Exception e) { Nucleo.Escrever(p, "Falha ao desenhar o ícone: " + e.Message, Classe.Erro); return false; }
            }
            else if (s.ContainsKey("cmd"))
            {
                string cmd = Marcador(p, Json.Texto(s, "cmd")), args = Marcador(p, Json.Texto(s, "args") ?? "");
                if (cmd == "csc" ) { Nucleo.Escrever(p, "csc.exe (.NET Framework 4) não encontrado.", Classe.Erro); return false; }
                int minutos = 10;
                string m = Json.Texto(s, "minutos");
                if (m != null) int.TryParse(m, out minutos);
                Func<string, bool> filtro = Json.Texto(s, "resumo") == "pyinstaller" ? FiltroPyInstaller : Tudo;
                if (Json.Texto(s, "resumo") == "pyinstaller") Nucleo.Escrever(p, "PyInstaller rodando (de 2 a 5 minutos)…", Classe.Normal);
                StringBuilder saida = new StringBuilder();
                int r = Executar(p, cmd, args, filtro, saida, minutos);
                if (r != 0)
                {
                    if (filtro != Tudo)
                    {
                        string[] ult = saida.ToString().TrimEnd().Split('\n');
                        Nucleo.Escrever(p, string.Join("\n", ult.Skip(Math.Max(0, ult.Length - 15)).Select(x => x.TrimEnd()).ToArray()), Classe.Normal);
                    }
                    Nucleo.Escrever(p, "Falha ao gerar " + (p.ExeNome ?? "o executável") + ".", Classe.Erro);
                    Nucleo.Avisa("Falha ao gerar " + (p.ExeNome ?? "o executável") + ".", true);
                    return false;
                }
            }
            else if (s.ContainsKey("copiar"))
            {
                string de = Marcador(p, Json.Texto(s, "copiar")), para = Path.Combine(p.Pasta, Json.Texto(s, "para") ?? Path.GetFileName(de));
                if (!File.Exists(de)) { Nucleo.Escrever(p, "O passo anterior não deixou " + Path.GetFileName(de) + ".", Classe.Erro); return false; }
                if (p.EhDock && string.Equals(Path.GetFullPath(para), Path.GetFullPath(DockExe), StringComparison.OrdinalIgnoreCase))
                {
                    if (!TirarDockDoCaminho(p)) return false;
                    trocouDock = RodandoDoDockExe();
                }
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(para));
                    File.Copy(de, para, true);
                    File.SetLastWriteTime(para, DateTime.Now);
                }
                catch (Exception e)
                {
                    if (trocouDock && !File.Exists(DockExe)) { try { File.Move(DockVelho, DockExe); } catch { } trocouDock = false; }
                    Nucleo.Escrever(p, "O exe foi gerado, mas não deu para pôr na pasta (" + e.Message + ").", Classe.Erro);
                    return false;
                }
            }
        }
        try { Directory.Delete(tmp, true); } catch { }
        SituacaoExe(p);
        Nucleo.Escrever(p, (p.ExeNome ?? "Executável") + " gerado.", Classe.Ok);
        if (trocouDock && oferecerReabrir) Nucleo.OferecerReabrir();
        return true;
    }

    // ---------- atualizar tudo ----------

    static void Fazendo(Programa p, string rotulo) { p.Ocupado = rotulo; Nucleo.Disparar(); }

    /** Atualizar tudo, para um programa: busca no GitHub e faz o que a situação pede, na ordem: reparar ou
        atualizar, enviar, gerar o exe. Cada passo pergunta o que já perguntaria sozinho. */
    public static void PorEmDia(Programa p)
    {
        if (p.TemGit && RepoValido(p)) Verificar(p, false);
        Situacao(p);
        string[] s = Leitura.Sugerida(p);
        if (s == null) return;
        bool atualizou = false;
        if (s[0] == "atualizar")
        {
            Fazendo(p, "atualizando…");
            Atualizar(p);
            Situacao(p);
            atualizou = true;
            s = Leitura.Sugerida(p);
            if (s != null && s[0] == "atualizar") return;   // cancelado ou sem acesso: o resto pede a pasta em dia
        }
        if (s != null && s[0] == "enviar")
        {
            Fazendo(p, "enviando…");
            Enviar(p);
            Situacao(p);
        }
        // o Dock recém-atualizado já trouxe o Dock.exe do GitHub
        if (Leitura.ExePorGerar(p) && !(p.EhDock && atualizou))
        {
            Fazendo(p, "gerando…");
            Gerar(p, p.EhDock);
        }
    }

    // ---------- abrir ----------

    public static void Abrir(Programa p)
    {
        // tem exe: abre ele na hora, sem conferir o código nem gerar antes
        if (p.Exe != null && File.Exists(p.ExeCaminho)) { Iniciar(p, p.ExeCaminho); return; }
        // sem exe: o código da pasta, sem esperar gerar
        if (p.Rodar != null) { RodarCodigo(p); return; }
        if (p.Exe != null)
        {
            SituacaoExe(p);
            if (!p.ExeExiste && p.Gerar.Count > 0)
            {
                Nucleo.Escrever(p, p.ExeNome + " ainda não existe: gerando antes de abrir.", Classe.Alerta);
                p.Ocupado = "gerando…";
                Nucleo.Disparar();
                if (!Gerar(p, false)) { Nucleo.Escrever(p, "Não abri: não consegui gerar o exe.", Classe.Erro); return; }
            }
            if (!File.Exists(p.ExeCaminho)) { Nucleo.Escrever(p, p.ExeNome + " não existe.", Classe.Erro); return; }
            Iniciar(p, p.ExeCaminho);
            return;
        }
        string alvo = p.Abrir != null ? Path.Combine(p.Pasta, p.Abrir) : null;
        if (alvo == null) { AbrirPasta(p); return; }
        if (!File.Exists(alvo)) { Nucleo.Escrever(p, p.Abrir + " não existe na pasta.", Classe.Erro); return; }
        Iniciar(p, alvo);
    }

    static readonly List<Process> Rodando = new List<Process>();

    /** Abre o programa direto do código da pasta (o do git, sempre o atual), sem exe. Prepara o .venv quando o
        catálogo pede. A saída vai para um arquivo fora do OneDrive (redirecionada pelo cmd, para o programa não
        depender do Dock aberto); se o programa termina com erro, o fim dela aparece no registro. */
    static void RodarCodigo(Programa p)
    {
        Dictionary<string, object> r = p.Rodar;
        string tipo = Json.Texto(r, "venv");
        if (tipo != null && !Venv(p, tipo, Json.Texto(r, "importa"))) { Nucleo.Escrever(p, "Não abri: o ambiente Python não ficou pronto.", Classe.Erro); return; }
        string cmd = Marcador(p, Json.Texto(r, "cmd")), args = Marcador(p, Json.Texto(r, "args") ?? "");
        if (string.IsNullOrEmpty(cmd)) { Nucleo.Escrever(p, "O catálogo não diz como rodar " + p.Nome + ".", Classe.Erro); return; }
        if (Path.IsPathRooted(cmd) && !File.Exists(cmd)) { Nucleo.Escrever(p, cmd + " não existe.", Classe.Erro); return; }

        string pasta = Path.Combine(Path.GetTempPath(), "dock-saida");
        Directory.CreateDirectory(pasta);
        foreach (string f in Directory.GetFiles(pasta, "*.log"))
        {
            try { if (File.GetLastWriteTime(f) < DateTime.Now.AddDays(-7)) File.Delete(f); } catch { }
        }
        string log = Path.Combine(pasta, p.Id + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".log");

        ProcessStartInfo i = new ProcessStartInfo("cmd.exe", "/d /s /c \"\"" + cmd + "\" " + args + " > \"" + log + "\" 2>&1\"");
        i.WorkingDirectory = p.Pasta;
        i.UseShellExecute = false;
        i.CreateNoWindow = true;
        i.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
        i.EnvironmentVariables["PYTHONUTF8"] = "1";
        Process pr = new Process();
        pr.StartInfo = i;
        pr.EnableRaisingEvents = true;
        pr.Exited += delegate
        {
            int codigo = -1;
            try { codigo = pr.ExitCode; } catch { }
            lock (Rodando) Rodando.Remove(pr);
            pr.Dispose();
            if (codigo == 0) return;
            string fim = "";
            try { string[] l = File.ReadAllLines(log, Encoding.UTF8); fim = string.Join("\n", l.Skip(Math.Max(0, l.Length - 15)).Select(x => x.TrimEnd()).ToArray()); } catch { }
            if (fim.Length > 0) Nucleo.Escrever(p, fim, Classe.Normal);
            Nucleo.Escrever(p, p.Nome + " fechou com erro (código " + codigo + "). Saída completa: " + log, Classe.Erro);
            Nucleo.Avisa(p.Nome + " fechou com erro.", true);
        };
        try { pr.Start(); }
        catch (Exception e) { Nucleo.Escrever(p, "Não abriu: " + e.Message, Classe.Erro); pr.Dispose(); return; }
        lock (Rodando) Rodando.Add(pr);
        Nucleo.Escrever(p, "Abrindo do código: " + Path.GetFileName(cmd) + " " + args, Classe.Normal);
        Nucleo.Avisa(p.Nome + " aberto.", false);
    }

    static void Iniciar(Programa p, string arquivo)
    {
        try
        {
            ProcessStartInfo i = new ProcessStartInfo(arquivo);
            i.WorkingDirectory = p.Pasta;
            i.UseShellExecute = true;
            Process.Start(i);
            Nucleo.Escrever(p, "Abrindo " + arquivo.Substring(p.Pasta.Length).TrimStart('\\') + ".", Classe.Normal);
            Nucleo.Avisa(p.Nome + " aberto.", false);
        }
        catch (Exception e) { Nucleo.Escrever(p, "Não abriu: " + e.Message, Classe.Erro); }
    }

    public static void AbrirPasta(Programa p)
    {
        try { Process.Start("explorer.exe", "\"" + p.Pasta + "\""); }
        catch (Exception e) { Nucleo.Escrever(p, "Não abriu a pasta: " + e.Message, Classe.Erro); }
    }
}
