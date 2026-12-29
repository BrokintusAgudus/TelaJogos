// Abrir o jogo direto, sem passar pela janela do launcher. Usa a opcao que o proprio jogo oferece; onde nao
// ha, abre o programa do jogo.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

static class Direto
{
    // Numero na Steam -> o que o jogo entende para pular a janela dele.
    static readonly Dictionary<string, string> sabe =
        new Dictionary<string, string> { { "1091500", "--launcher-skip -skipStartScreen" },
                                         { "292030", "--launcher-skip" },
                                         { "1086940", "--skip-launcher" } };
    static readonly Regex
        launcher = new Regex(@"launcher|bootstrap", RegexOptions.IgnoreCase),
        fora =
            new Regex(@"launch|bootstrap|crash|report|redist|setup|install|unins|helper|config|settings|" +
                      @"editor|server|benchmark|dotnet|directx|vc_|cef|webview|touchup|cleanup|updater|patch",
                      RegexOptions.IgnoreCase);
    public class Caso
    {
        public string Exe, Args;
    }
    static readonly Dictionary<string, Caso> casos = new Dictionary<string, Caso>();
    static string Arq(string dir)
    {
        return Path.Combine(Mapa.Teste ?? dir, "sem_launcher.txt");
    }
    static Dictionary<string, bool> Ler(string dir)
    {
        var r = new Dictionary<string, bool>();
        try
        {
            if (File.Exists(Arq(dir)))
                foreach (var p in File.ReadAllLines(Arq(dir))
                             .Select(x => x.Split('\t'))
                             .Where(x => x.Length == 2))
                    r[p[0]] = p[1] == "sim";
        }
        catch (IOException)
        {
        }
        return r;
    }
    public static bool Todos(string dir)
    {
        bool b;
        return Ler(dir).TryGetValue("*", out b) && b;
    }
    public static void Escolher(string dir, string jogo, bool sim)
    {
        var r = Ler(dir);
        if (jogo == "*")
            r.Clear();
        r[jogo] = sim;
        File.WriteAllLines(Arq(dir), r.Select(x => x.Key + "\t" + (x.Value ? "sim" : "nao")).ToArray());
    }
    static string Id(Jogo g)
    {
        return Regex.Match(g.Abrir ?? "", @"rungameid/(\d+)$").Groups[1].Value;
    }
    public static bool Sabe(Jogo g)
    {
        return sabe.ContainsKey(Id(g));
    }
    // Olha a pasta do jogo: tem launcher e tem o programa do jogo? Jogo com anti-trapaca fica de fora, porque
    // precisa do launcher dele.
    public static Caso Olhar(Jogo g, string pasta)
    {
        string a;
        var id = Id(g);
        if (sabe.TryGetValue(id, out a))
            return new Caso { Exe = Path.Combine(Programa.PastaSteam(), "steam.exe"),
                              Args = "-applaunch " + id + " " + a };
        if (pasta == null || !Directory.Exists(pasta) || Mapa.Protegido(g.Nome, pasta) ||
            Mapa.Protegido(g.Titulo, null))
            return null;
        var l = new List<FileInfo>();
        Juntar(new DirectoryInfo(pasta), 0, l);
        if (!l.Any(f => launcher.IsMatch(f.Name)))
            return null;
        var m = l.Where(f => !fora.IsMatch(f.Name)).OrderByDescending(f => f.Length).FirstOrDefault();
        return m == null || m.Length < 300000 ? null : new Caso { Exe = m.FullName, Args = "" };
    }
    static void Juntar(DirectoryInfo d, int fundo, List<FileInfo> l)
    {
        try
        {
            l.AddRange(d.GetFiles("*.exe"));
            if (fundo < 4)
                foreach (var x in d.GetDirectories())
                    if ((x.Attributes & FileAttributes.ReparsePoint) == 0)
                        Juntar(x, fundo + 1, l);
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (IOException)
        {
        }
    }
    static string PastaDe(Jogo g)
    {
        var id = Id(g);
        if (id != "")
        {
            var j = Programa.Instalados().FirstOrDefault(x => (x.Abrir ?? "").EndsWith("/" + id));
            return j == null ? null : j.Pasta;
        }
        if (File.Exists(g.Abrir ?? ""))
            return Path.GetDirectoryName(g.Abrir);
        var o = Programa.Instalados().FirstOrDefault(x => x.Nome == g.Nome || x.Abrir == g.Abrir);
        return o == null ? null : o.Pasta;
    }
    public static Caso Caso_(Jogo g)
    {
        lock (casos)
        {
            Caso c;
            if (casos.TryGetValue(g.Nome, out c))
                return c;
        }
        Caso n;
        try
        {
            n = Olhar(g, Sabe(g) ? null : PastaDe(g));
        }
        catch (Exception)
        {
            n = null;
        }
        lock (casos) casos[g.Nome] = n;
        return n;
    }
    // Ja olhado antes, sem esperar pelo disco.
    public static bool Tem(Jogo g)
    {
        lock (casos)
        {
            Caso c;
            return casos.TryGetValue(g.Nome, out c) && c != null;
        }
    }
    // A escolha geral vale para os jogos com opcao propria; nos outros, a pessoa liga um por um.
    public static bool Ligado(string dir, Jogo g)
    {
        bool b;
        var r = Ler(dir);
        return r.TryGetValue(g.Nome, out b) ? b : Sabe(g) && r.TryGetValue("*", out b) && b;
    }
    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var d = Path.Combine(pasta, "direto_teste");
        var p = Path.Combine(d, "Jogo");
        if (Directory.Exists(d))
            Directory.Delete(d, true);
        Directory.CreateDirectory(Path.Combine(p, "bin"));
        File.WriteAllBytes(Path.Combine(p, "GameLauncher.exe"), new byte[900000]);
        File.WriteAllBytes(Path.Combine(p, @"bin\Jogo.exe"), new byte[500000]);
        File.WriteAllBytes(Path.Combine(p, @"bin\CrashReport.exe"), new byte[700000]);
        var cp = new Jogo("Cyberpunk", "") { Titulo = "Cyberpunk 2077", Abrir = "steam://rungameid/1091500" };
        var ou = new Jogo("Jogo", "") { Titulo = "Jogo", Abrir = "steam://rungameid/7" };
        var a = Olhar(cp, null);
        var b2 = Olhar(ou, p);
        yield return r("sem launcher: usa a opcao do jogo ou acha o programa certo",
                       a.Args == "-applaunch 1091500 --launcher-skip -skipStartScreen" && b2 != null &&
                           b2.Exe.EndsWith(@"bin\Jogo.exe"));
        File.Delete(Path.Combine(p, "GameLauncher.exe"));
        bool nada = Olhar(ou, p) == null;
        File.WriteAllBytes(Path.Combine(p, "GameLauncher.exe"), new byte[9]);
        Directory.CreateDirectory(Path.Combine(p, "EasyAntiCheat"));
        yield return r("sem launcher: jogo sem launcher ou com anti-trapaca fica como esta",
                       nada && Olhar(ou, p) == null);
        var antes = Mapa.Teste;
        Mapa.Teste = null;
        bool nao = !Ligado(d, cp);
        Escolher(d, "*", true);
        bool sim = Ligado(d, cp) && !Ligado(d, ou);
        Escolher(d, cp.Nome, false);
        Escolher(d, "Jogo", true);
        yield return r("sem launcher: escolha geral e de cada jogo",
                       nao && sim && !Ligado(d, cp) && Ligado(d, ou));
        Mapa.Teste = antes;
    }
}

// Silencioso, equilibrado ou maximo: o plano de energia do Windows mais os ajustes do app.
static class Modos
{
    public static readonly string[] TODOS = { "silencioso", "equilibrado", "maximo" };
    public static string Arq(string dir)
    {
        return Path.Combine(dir, "desempenho.txt");
    }
    public static string Escolhido(string dir)
    {
        try
        {
            if (dir != null && File.Exists(Arq(dir)))
            {
                var s = File.ReadAllText(Arq(dir)).Trim();
                if (TODOS.Contains(s))
                    return s;
            }
        }
        catch (IOException)
        {
        }
        return "";
    }
    public static string Nome(string m)
    {
        return m == "silencioso"    ? "Silencioso"
               : m == "equilibrado" ? "Equilibrado"
               : m == "maximo"      ? "Máximo"
                                    : "Personalizado";
    }
}
