// Espaco para o jogo: mostra quem ocupa a memoria da placa e fecha, ao jogar, so os programas que a pessoa
// marcou. Fecha com educacao (o mesmo que clicar no X), nunca a forca, e abre de novo quando o jogo termina.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

class Ocupa
{
    public string Nome, Titulo, Caminho;
    public int VideoMB, RamMB;
    public bool Janela, Fecha;
    public string Dica;
}
class Fechado
{
    public string Nome, Caminho;
}

static class Espaco
{
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    static extern uint PdhOpenQueryW(string s, IntPtr u, out IntPtr q);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    static extern uint PdhAddEnglishCounterW(IntPtr q, string c, IntPtr u, out IntPtr h);
    [DllImport("pdh.dll")]
    static extern uint PdhCollectQueryData(IntPtr q);
    [DllImport("pdh.dll")]
    static extern uint PdhCloseQuery(IntPtr q);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    static extern uint PdhGetFormattedCounterArrayW(IntPtr h, uint f, ref uint tam, out uint n, IntPtr b);
    delegate bool Cada(IntPtr h, IntPtr l);
    [DllImport("user32.dll")]
    static extern bool EnumWindows(Cada c, IntPtr l);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]
    static extern IntPtr GetWindow(IntPtr h, uint q);
    [DllImport("user32.dll")]
    static extern int GetWindowTextLengthW(IntPtr h);
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
    [DllImport("user32.dll")]
    static extern bool PostMessageW(IntPtr h, uint m, IntPtr w, IntPtr l);

    // Memoria da placa por programa (pid -> MB). O Windows tem dois contadores e um deles exagera: vale o
    // menor.
    static Dictionary<uint, int> Video()
    {
        var r = new Dictionary<uint, int>();
        IntPtr q, a, b;
        if (PdhOpenQueryW(null, IntPtr.Zero, out q) != 0)
            return r;
        try
        {
            if (PdhAddEnglishCounterW(q, @"\GPU Process Memory(*)\Dedicated Usage", IntPtr.Zero, out a) !=
                    0 ||
                PdhAddEnglishCounterW(q, @"\GPU Process Memory(*)\Total Committed", IntPtr.Zero, out b) !=
                    0 ||
                PdhCollectQueryData(q) != 0)
                return r;
            var x = Lista(a);
            var y = Lista(b);
            foreach (var k in x)
            {
                long v;
                r[k.Key] = (int)((y.TryGetValue(k.Key, out v) ? Math.Min(v, k.Value) : k.Value) >> 20);
            }
            return r;
        }
        finally
        {
            PdhCloseQuery(q);
        }
    }
    static Dictionary<uint, long> Lista(IntPtr h)
    {
        var r = new Dictionary<uint, long>();
        uint tam = 0, n;
        PdhGetFormattedCounterArrayW(h, 0x400, ref tam, out n, IntPtr.Zero);
        if (tam == 0)
            return r;
        var m = Marshal.AllocHGlobal((int)tam);
        try
        {
            if (PdhGetFormattedCounterArrayW(h, 0x400, ref tam, out n, m) != 0)
                return r; // cada item: nome (8 bytes), situacao (8), valor (8)
            for (int i = 0; i < n; i++)
            {
                var p = new IntPtr(m.ToInt64() + i * 24L);
                if ((uint)Marshal.ReadInt32(p, 8) > 1)
                    continue;
                var t = Regex.Match(Marshal.PtrToStringUni(Marshal.ReadIntPtr(p)) ?? "", @"^pid_(\d+)_");
                if (!t.Success)
                    continue;
                uint pid = uint.Parse(t.Groups[1].Value);
                long v;
                r.TryGetValue(pid, out v);
                r[pid] = v + Marshal.ReadInt64(p, 16);
            }
            return r;
        }
        finally
        {
            Marshal.FreeHGlobal(m);
        }
    }
    // Janelas de verdade de cada programa: visiveis, com titulo e sem dona.
    static Dictionary<uint, List<IntPtr>> Janelas()
    {
        var r = new Dictionary<uint, List<IntPtr>>();
        EnumWindows(
            (h, l) =>
            {
                if (IsWindowVisible(h) && GetWindow(h, 4) == IntPtr.Zero && GetWindowTextLengthW(h) > 0)
                {
                    uint p;
                    GetWindowThreadProcessId(h, out p);
                    List<IntPtr> v;
                    if (!r.TryGetValue(p, out v))
                        r[p] = v = new List<IntPtr>();
                    v.Add(h);
                }
                return true;
            },
            IntPtr.Zero);
        return r;
    }

    // Lojas abrem os jogos; som, controle, anti-trapaca e video nao podem sumir no meio da partida.
    static readonly HashSet<string> nunca =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "TelaJogos",
                                                                "steam",
                                                                "steamwebhelper",
                                                                "Battle.net",
                                                                "Agent",
                                                                "RiotClientServices",
                                                                "RiotClientUx",
                                                                "RiotClientUxRender",
                                                                "LeagueClient",
                                                                "LeagueClientUx",
                                                                "vgtray",
                                                                "EpicGamesLauncher",
                                                                "EpicWebHelper",
                                                                "EADesktop",
                                                                "EABackgroundService",
                                                                "upc",
                                                                "UbisoftConnect",
                                                                "UplayWebCore",
                                                                "GalaxyClient",
                                                                "XboxPcApp",
                                                                "NVIDIA Overlay",
                                                                "NVIDIA App",
                                                                "nvcontainer",
                                                                "RadeonSoftware",
                                                                "QuantumEngine",
                                                                "JBLQuantumControl",
                                                                "DSX",
                                                                "DS4Windows",
                                                                "obs64",
                                                                "remoting_host" };
    static readonly Dictionary<string, string> dicas =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
            { "steamwebhelper",
              "Na Steam, em Configurações > Interface, dá para tirar as páginas dela da placa." },
            { "NVIDIA Overlay", "Não usa Alt+Z? No NVIDIA App dá para desligar a sobreposição." }
        };
    static readonly Dictionary<string, string> nomes = new Dictionary<string, string>(
        StringComparer.OrdinalIgnoreCase) { { "steamwebhelper", "Steam" },
                                            { "NVIDIA Overlay", "Sobreposição da NVIDIA" },
                                            { "msedge", "Microsoft Edge" },
                                            { "chrome", "Google Chrome" },
                                            { "dwm", "Área de trabalho do Windows" },
                                            { "stremio-shell-ng", "Stremio" },
                                            { "stremio-runtime", "Stremio" },
                                            { "XboxPcAppCE", "Xbox" },
                                            { "XboxPcAppFT", "Xbox" } };
    // Nome certo de quem se apresenta ao Windows com outro (o Stremio diz "Freedom to Stream").
    public static string Certo(string exe)
    {
        string t;
        return exe != null && nomes.TryGetValue(exe, out t) ? t : null;
    }
    static readonly Dictionary<string, string> args = new Dictionary<string, string>(
        StringComparer.OrdinalIgnoreCase) { { "msedge", "--restore-last-session" },
                                            { "chrome", "--restore-last-session" },
                                            { "brave", "--restore-last-session" },
                                            { "telajanela", "--janela" } };
    static readonly string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\";
    // So o que da para fechar pela janela e abrir de novo pelo caminho. Aplicativos da loja do Windows nao
    // abrem assim.
    public static bool PodeFechar(string nome, string caminho)
    {
        return caminho != null && !Protegido(nome, caminho) &&
               caminho.IndexOf(@"\WindowsApps\", StringComparison.OrdinalIgnoreCase) < 0;
    }
    // Lojas, som, controle, anti-trapaca, Windows e jogos: nem fechar, nem segurar.
    public static bool Protegido(string nome, string caminho)
    {
        return nunca.Contains(nome) || caminho.StartsWith(win, StringComparison.OrdinalIgnoreCase) ||
               caminho.IndexOf(@"\steamapps\common\", StringComparison.OrdinalIgnoreCase) >= 0 ||
               Regex.IsMatch(nome,
                             @"anticheat|-Shipping$|^vg[ck]$|BEService|battleye|bedaisy|_be$|rockstar|socialclub",
                             RegexOptions.IgnoreCase) ||
               Lojas.De(caminho, Lojas.Listar()) != null;
    }
    public static string Tam(int mb)
    {
        return mb >= 1000 ? (mb / 1024.0).ToString("0.0") + " GB" : mb + " MB";
    }
    public static string Titulo(string nome, string c)
    {
        string t;
        if (nomes.TryGetValue(nome, out t))
            return t;
        try
        {
            t = c == null ? null : FileVersionInfo.GetVersionInfo(c).FileDescription;
        }
        catch (IOException)
        {
        }
        return string.IsNullOrWhiteSpace(t) || t.Length > 34 ? nome : t.Trim();
    }

    // Programas abertos, do que mais ocupa a placa para o que menos ocupa.
    public static List<Ocupa> Ver()
    {
        var foto = Vigia.Foto();
        var v = Video();
        var j = Janelas();
        var lojas = Lojas.Listar();
        var r = new List<Ocupa>();
        foreach (var g in foto.GroupBy(x => x.Value, StringComparer.OrdinalIgnoreCase))
        {
            var o = new Ocupa { Nome = g.Key, Janela = g.Any(x => j.ContainsKey(x.Key)),
                                VideoMB = g.Sum(x =>
                                                {
                                                    int m;
                                                    return v.TryGetValue(x.Key, out m) ? m : 0;
                                                }) };
            if (!o.Janela && o.VideoMB < 40)
                continue;
            o.Caminho = g.Select(x => Vigia.Caminho(x.Key)).FirstOrDefault(x => x != null);
            o.Titulo = Titulo(o.Nome, o.Caminho);
            dicas.TryGetValue(o.Nome, out o.Dica);
            foreach (var x in g)
                try
                {
                    using (var p = Process.GetProcessById((int)x.Key)) o.RamMB +=
                        (int)(p.PrivateMemorySize64 >> 20);
                }
                catch (ArgumentException)
                {
                }
                catch (InvalidOperationException)
                {
                }
                catch (System.ComponentModel.Win32Exception)
                {
                }
            o.Fecha = o.Janela && PodeFechar(o.Nome, o.Caminho) && Lojas.De(o.Caminho, lojas) == null;
            r.Add(o);
        }
        return r.OrderByDescending(x => x.VideoMB).ThenByDescending(x => x.RamMB).ToList();
    }
    // Quem mais ocupava a placa sem ser o jogo nem o Windows. null = ninguem pesava.
    public static string Vilao(IEnumerable<Ocupa> l, Func<string, bool> jogo, int minimo)
    {
        var o = l.Where(x => x.Nome != "TelaJogos" && x.Caminho != null &&
                             !x.Caminho.StartsWith(win, StringComparison.OrdinalIgnoreCase) && !jogo(x.Nome))
                    .OrderByDescending(x => x.VideoMB)
                    .FirstOrDefault();
        return o == null || o.VideoMB < minimo ? null : o.Titulo + " reservava até " + Tam(o.VideoMB);
    }

    static string Arq(string dir)
    {
        return Path.Combine(dir, "fechar.txt");
    }
    public static HashSet<string> Marcados(string dir)
    {
        try
        {
            if (File.Exists(Arq(dir)))
                return new HashSet<string>(
                    File.ReadAllLines(Arq(dir), Encoding.UTF8).Where(x => x.Trim() != ""),
                    StringComparer.OrdinalIgnoreCase);
        }
        catch (IOException)
        {
        }
        return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }
    public static void Marcar(string dir, string nome, bool sim)
    {
        var m = Marcados(dir);
        if (sim)
            m.Add(nome);
        else
            m.Remove(nome);
        File.WriteAllLines(Arq(dir), m.OrderBy(x => x).ToArray(), Encoding.UTF8);
    }

    // Pede para fechar com o mesmo comando do X (WM_CLOSE direto pulava a pergunta de alguns programas) e
    // espera. Quem perguntar algo, ou se recusar, fica aberto.
    public static List<Fechado> Fechar(IEnumerable<string> quais, int ms, Action<string> log)
    {
        var r = new List<Fechado>();
        var alvo = new HashSet<string>(quais, StringComparer.OrdinalIgnoreCase);
        if (alvo.Count == 0)
            return r;
        var lojas = Lojas.Listar();
        Func<Dictionary<string, List<IntPtr>>> abertas = () =>
        {
            var f = Vigia.Foto();
            string n;
            return Janelas()
                .Where(x => f.TryGetValue(x.Key, out n) && alvo.Contains(n))
                .GroupBy(x => f[x.Key], StringComparer.OrdinalIgnoreCase)
                .ToDictionary(x => x.Key, x => x.SelectMany(y => y.Value).ToList(),
                              StringComparer.OrdinalIgnoreCase);
        };
        var pedidos = new List<Fechado>();
        foreach (var a in abertas())
        {
            var c = Vigia.Foto()
                        .Where(x => string.Equals(x.Value, a.Key, StringComparison.OrdinalIgnoreCase))
                        .Select(x => Vigia.Caminho(x.Key))
                        .FirstOrDefault(x => x != null);
            if (!PodeFechar(a.Key, c) || Lojas.De(c, lojas) != null)
                continue;
            foreach (var h in a.Value)
                PostMessageW(h, 0x112, (IntPtr)0xF060, IntPtr.Zero);
            pedidos.Add(new Fechado { Nome = a.Key, Caminho = c });
        }
        if (pedidos.Count == 0)
            return r;
        var w = Stopwatch.StartNew();
        Dictionary<string, List<IntPtr>> resta;
        do
        {
            Thread.Sleep(250);
            resta = abertas();
        } while (pedidos.Any(x => resta.ContainsKey(x.Nome)) && w.ElapsedMilliseconds < ms);
        foreach (var p in pedidos)
        {
            bool foi = !resta.ContainsKey(p.Nome);
            log("Espaco: " + p.Nome + (foi ? " fechado para o jogo" : " nao quis fechar, deixei aberto"));
            if (foi)
                r.Add(p);
        }
        return r;
    }
    // Abre minimizado o que fechou, menos o que a pessoa ja abriu de novo.
    public static void Reabrir(IEnumerable<Fechado> l, Action<string> log)
    {
        var f = Vigia.Foto();
        var com = new HashSet<string>(Janelas().Keys.Where(f.ContainsKey).Select(x => f[x]),
                                      StringComparer.OrdinalIgnoreCase);
        foreach (var p in l)
        {
            if (com.Contains(p.Nome) || !File.Exists(p.Caminho))
                continue;
            string a;
            args.TryGetValue(p.Nome, out a);
            try
            {
                using (Process.Start(new ProcessStartInfo(
                    p.Caminho, a ?? "") { UseShellExecute = true, WindowStyle = ProcessWindowStyle.Minimized,
                                          WorkingDirectory = Path.GetDirectoryName(p.Caminho) }))
                {
                }
                log("Espaco: " + p.Nome + " aberto de novo");
            }
            catch (Exception e)
            {
                log("ERRO ao abrir de novo " + p.Nome + ": " + e.Message);
            }
        }
    }

    public static string[] Testar(string pasta)
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
        // quando fecha e quando abre de novo, com relogio de mentira
        int fe = 0, ab = 0;
        var t = new DateTime(2026, 1, 1);
        var lista = new List<Fechado> { new Fechado { Nome = "x", Caminho = @"C:\x.exe" } };
        Func<Folga> nova = () =>
        {
            fe = ab = 0;
            return new Folga(null,
                             () =>
                             {
                                 fe++;
                                 return lista;
                             },
                             l => ab += l.Count, a => a());
        };
        var g = nova();
        for (int i = 0; i < 20; i++)
            g.Passo(false, false, t.AddSeconds(i));
        ok("espaco: sem jogo nao mexe", fe == 0 && ab == 0);
        for (int i = 20; i < 60; i++)
            g.Passo(true, false, t.AddSeconds(i));
        ok("espaco: abriu o jogo, fecha uma vez so", fe == 1 && ab == 0);
        for (int i = 60; i < 65; i++)
            g.Passo(false, false, t.AddSeconds(i));
        g.Passo(true, false, t.AddSeconds(65));
        ok("espaco: jogo que reinicia nao faz abrir de novo", ab == 0);
        for (int i = 66; i < 90; i++)
            g.Passo(false, true, t.AddSeconds(i));
        ok("espaco: no modo console espera", ab == 0);
        for (int i = 90; i < 110; i++)
            g.Passo(false, false, t.AddSeconds(i));
        ok("espaco: fechou o jogo, abre uma vez so", ab == 1 && fe == 1);
        g = nova();
        g.Preparar(t);
        for (int i = 0; i < 30; i++)
            g.Passo(false, true, t.AddSeconds(i));
        g.Mais(t);
        bool certo = ab == 0 && fe == 2;
        for (int i = 30; i < 45; i++)
            g.Passo(false, false, t.AddSeconds(i));
        ok("espaco: saiu do modo console sem jogar, devolve logo e sem repetir",
           certo && ab == 1 && !g.Ocupada);
        g = nova();
        g.Preparar(t);
        for (int i = 0; i < 200; i++)
            g.Passo(false, false, t.AddSeconds(i));
        ok("espaco: espera o jogo demorado", fe == 1 && ab == 0);
        for (int i = 200; i < 420; i++)
            g.Passo(false, false, t.AddSeconds(i));
        ok("espaco: jogo que nunca abriu devolve os programas", ab == 1);
        var ar = Path.Combine(pasta, "fechados.txt");
        ab = 0;
        g = new Folga(ar, () => lista,
                      l =>
                      {},
                      a => a());
        g.Preparar(t);
        bool guardou = File.Exists(ar);
        g = new Folga(ar, () => lista, l => ab += l.Count, a => a());
        g.Retomar(DateTime.Now.AddHours(-1), t);
        for (int i = 0; i < 20; i++)
            g.Passo(false, false, t.AddSeconds(i));
        ok("espaco: app reaberto no meio do jogo lembra o que fechou",
           guardou && ab == 1 && !File.Exists(ar));
        File.WriteAllText(ar, "x\tC:\\x.exe\r\n");
        ab = 0;
        g = new Folga(ar, () => lista, l => ab += l.Count, a => a());
        g.Retomar(DateTime.Now.AddHours(1), t);
        for (int i = 0; i < 20; i++)
            g.Passo(false, false, t.AddSeconds(i));
        ok("espaco: lista de antes de reiniciar o PC e ignorada", ab == 0 && !File.Exists(ar));
        ok("espaco: lojas, Windows, jogos e anti-trapaca nunca fecham",
           !PodeFechar("steam", @"C:\s\steam.exe") && !PodeFechar("Battle.net", @"C:\b.exe") &&
               !PodeFechar("notepad", win + "notepad.exe") &&
               !PodeFechar("claude", @"C:\Program Files\WindowsApps\a\claude.exe") &&
               !PodeFechar("j", @"D:\steamapps\common\J\j.exe") &&
               !PodeFechar("EasyAntiCheat", @"C:\e.exe") && !PodeFechar("x", null) &&
               PodeFechar("msedge", @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"));
        Marcar(pasta, "msedge", true);
        Marcar(pasta, "chrome", true);
        Marcar(pasta, "MSEDGE", false);
        ok("espaco: escolha vai e volta", Marcados(pasta).SetEquals(new[] { "chrome" }));
        var fx =
            new[] { new Ocupa { Nome = "jogo", Titulo = "Jogo", Caminho = @"D:\j.exe", VideoMB = 5000 },
                    new Ocupa { Nome = "dwm", Titulo = "W", Caminho = win + "dwm.exe", VideoMB = 900 },
                    new Ocupa { Nome = "nav", Titulo = "Navegador", Caminho = @"C:\n.exe", VideoMB = 700 } };
        ok("espaco: aponta o programa, nao o jogo nem o Windows",
           Vilao(fx, x => x == "jogo", 300) == "Navegador reservava até 700 MB" &&
               Vilao(fx, x => x == "jogo", 800) == null);
        // de verdade: dois programas de teste com janela fora da tela, um que aceita fechar e um que se
        // recusa
        var d = Path.Combine(pasta, "espaco");
        Directory.CreateDirectory(d);
        foreach (var n in new[] { "telajanela", "telateima" })
            File.Copy(Application.ExecutablePath, Path.Combine(d, n + ".exe"), true);
        var meus = new List<Process>();
        Func<string, int> vivos = n =>
        {
            var l = Process.GetProcessesByName(n);
            foreach (var p in l)
                p.Dispose();
            return l.Length;
        };
        try
        {
            foreach (var n in new[] { "telajanela", "telateima" })
                meus.Add(Process.Start(new ProcessStartInfo(Path.Combine(d, n + ".exe"),
                                                            "--janela") { UseShellExecute = false }));
            foreach (var p in meus)
                p.WaitForInputIdle(8000);
            Thread.Sleep(700);
            var vi = Ver();
            ok("espaco: ve a janela aberta", vi.Any(x => x.Nome == "telajanela" && x.Janela && x.Fecha));
            var fc = Fechar(new[] { "telajanela", "telateima", "explorer" }, 3000,
                            x =>
                            {});
            for (int i = 0; i < 20 && vivos("telajanela") > 0; i++)
                Thread.Sleep(200);
            o.Add("fechou: " + string.Join(", ", fc.Select(x => x.Nome).ToArray()) + " | vivos " +
                  vivos("telajanela") + " e " + vivos("telateima"));
            ok("espaco: fecha quem aceita e respeita quem se recusa",
               fc.Count == 1 && fc[0].Nome == "telajanela" && vivos("telajanela") == 0 &&
                   vivos("telateima") == 1);
            Reabrir(fc, x =>
                        {});
            Thread.Sleep(1500);
            ok("espaco: abre de novo depois do jogo", vivos("telajanela") == 1);
            Reabrir(fc, x =>
                        {});
            Thread.Sleep(700);
            ok("espaco: nao abre em dobro", vivos("telajanela") == 1);
            o.Add("placa agora: " +
                  string.Join(", ", vi.Take(8)
                                        .Select(x => x.Titulo + " " + Tam(x.VideoMB) + (x.Fecha ? "*" : ""))
                                        .ToArray()));
            ok("espaco: leu a memoria da placa por programa", vi.Sum(x => x.VideoMB) > 0);
        }
        finally
        {
            foreach (var n in new[] { "telajanela", "telateima" })
                foreach (var p in Process.GetProcessesByName(n))
                    using (p)
                    {
                        p.Kill();
                        p.WaitForExit(3000);
                    }
            foreach (var p in meus)
                p.Dispose();
        }
        return o.ToArray();
    }
}

// Decide a hora: fecha uma vez quando o jogo abre, devolve quando ele fecha de verdade.
class Folga
{
    readonly string arq;
    readonly Func<List<Fechado>> fechar;
    readonly Action<List<Fechado>> abrir;
    readonly Action<Action> rodar;
    readonly object trava = new object();
    List<Fechado> foram = new List<Fechado>();
    bool armado, viu;
    DateTime quando;
    int sem, fazendo;
    public bool Ocupada
    {
        get {
            return Thread.VolatileRead(ref fazendo) > 0;
        }
    }
    public Folga(string a, Func<List<Fechado>> f, Action<List<Fechado>> b, Action<Action> r)
    {
        arq = a;
        fechar = f;
        abrir = b;
        rodar = r;
    }
    public void Preparar(DateTime agora)
    {
        if (armado)
            return;
        armado = true;
        viu = false;
        sem = 0;
        quando = agora;
        Fecha();
    }
    // Ja estava preparado (modo console) e a pessoa marcou mais algum programa: fecha o que faltar.
    public void Mais(DateTime agora)
    {
        if (armado)
            Fecha();
        else
            Preparar(agora);
    }
    void Fecha()
    {
        Interlocked.Increment(ref fazendo);
        rodar(() =>
              {
                  try
                  {
                      lock (trava)
                      {
                          foreach (var x in fechar())
                              if (foram.All(y => y.Nome != x.Nome))
                                  foram.Add(x);
                          if (arq != null && foram.Count > 0)
                              try
                              {
                                  File.WriteAllLines(arq,
                                                     foram.Select(x => x.Nome + "\t" + x.Caminho).ToArray(),
                                                     Encoding.UTF8);
                              }
                              catch (IOException)
                              {
                              }
                      }
                  }
                  finally
                  {
                      Interlocked.Decrement(ref fazendo);
                  }
              });
    }
    // O app foi fechado no meio de um jogo: lembra o que falta abrir, se o PC ainda e o mesmo desde entao.
    public void Retomar(DateTime ligou, DateTime agora)
    {
        try
        {
            if (!File.Exists(arq))
                return;
            if (File.GetLastWriteTime(arq) < ligou)
            {
                File.Delete(arq);
                return;
            }
            foram = File.ReadAllLines(arq, Encoding.UTF8)
                        .Select(x => x.Split('\t'))
                        .Where(x => x.Length == 2)
                        .Select(x => new Fechado { Nome = x[0], Caminho = x[1] })
                        .ToList();
            armado = viu = true;
            quando = agora;
        }
        catch (IOException)
        {
        }
    }
    public void Passo(bool jogando, bool esperar, DateTime agora)
    {
        if (jogando)
        {
            Preparar(agora);
            viu = true;
            sem = 0;
            return;
        }
        if (!armado)
            return;
        if (esperar)
        {
            viu = true;
            sem = 0;
            return;
        } // saiu do modo console sem jogar: devolve logo
        if (viu ? ++sem < 10 : (agora - quando).TotalMinutes < 5)
            return; // alguns jogos fecham e abrem de novo sozinhos
        armado = false;
        rodar(() =>
              {
                  lock (trava)
                  {
                      var l = foram;
                      foram = new List<Fechado>();
                      if (arq != null)
                          try
                          {
                              File.Delete(arq);
                          }
                          catch (IOException)
                          {
                          }
                      if (l.Count > 0)
                          abrir(l);
                  }
              });
    }
}

// Janela do teste acima.
class JanelaTeste : Form
{
    public JanelaTeste()
    {
        Text = "Teste do TelaJogos";
        StartPosition = FormStartPosition.Manual;
        Bounds = new Rectangle(-6000, -6000, 200, 100);
        if (Path.GetFileName(Application.ExecutablePath) == "telateima.exe")
            FormClosing += (s, e) => e.Cancel = e.CloseReason == CloseReason.UserClosing;
        var t = new System.Windows.Forms.Timer { Interval = 40000 };
        t.Tick += (s, e) => Environment.Exit(0);
        t.Start();
    }
}

class JanelaEspaco : Form
{
    readonly string dir;
    readonly Panel lista;
    readonly Label total, sub;
    readonly Medidor barra;
    readonly Button b;
    readonly Action<string> log;
    public JanelaEspaco(string d, Action<string> l)
    {
        dir = d;
        log = l;
        Text = Idioma.T("Espaço para o jogo");
        BackColor = Janela.Fundo;
        ForeColor = Color.FromArgb(255, 243, 226);
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowIcon = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(720, 620);
        Controls.Add(new Label { Text = "Espaço para o jogo", Bounds = new Rectangle(22, 16, 520, 38),
                                 Font = new Font("Segoe UI Semibold", 18) });
        b = Janela.Botao("Olhar de novo", new Rectangle(572, 18, 124, 36), Janela.Cinza);
        b.Click += (s, e) => Ler();
        Controls.Add(b);
        var c = new Cartao { Bounds = new Rectangle(24, 66, 672, 106), BackColor = Janela.Linha };
        total = Forma.Texto("Lendo...", new Rectangle(18, 11, 630, 26), new Font("Segoe UI Semibold", 12.5f),
                            Color.FromArgb(255, 243, 226));
        barra = new Medidor("") { Bounds = new Rectangle(20, 38, 632, 30) };
        sub =
            Forma.Texto("Ligue a chave para o programa fechar com o jogo ou o modo imersão, e voltar depois.",
                        new Rectangle(18, 74, 640, 22), new Font("Segoe UI", 9.5f), Janela.Claro);
        c.Controls.AddRange(new Control[] { total, barra, sub });
        Controls.Add(c);
        lista = new Panel { Bounds = new Rectangle(24, 188, 690, 420), AutoScroll = true };
        Controls.Add(lista);
    }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Janela.BarraEscura(Handle);
        Janela.RolagemEscura(lista);
    }
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (Location.X > -4000)
            Ler();
    }
    void Ler()
    {
        b.Enabled = false;
        Placa.Atualizar();
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                List<Ocupa> l;
                try
                {
                    l = Espaco.Ver();
                }
                catch (Exception e)
                {
                    log("ERRO ao ver os programas: " + e.Message);
                    l = new List<Ocupa>();
                }
                try
                {
                    BeginInvoke((Action)(() => Encher(l)));
                }
                catch (InvalidOperationException)
                {
                }
            });
    }
    public void Encher(List<Ocupa> l)
    {
        b.Enabled = true;
        bool leu = Placa.MemTotal > 0;
        total.Text =
            leu ? Espaco.Tam(Placa.Mem) + " de " + Espaco.Tam(Placa.MemTotal) + " da placa em uso agora"
                : "Programas abertos";
        barra.Visible = leu;
        barra.Por("", leu ? (double)Placa.Mem / Placa.MemTotal : 0);
        var m = Espaco.Marcados(dir);
        foreach (var x in m.Where(
                     x => !l.Any(o => string.Equals(o.Nome, x, StringComparison.OrdinalIgnoreCase))))
            l.Add(new Ocupa { Nome = x, Titulo = Espaco.Titulo(x, null), Fecha = true });
        lista.SuspendLayout();
        lista.AutoScrollPosition = Point.Empty;
        foreach (Control c in lista.Controls.Cast<Control>().ToArray())
            c.Dispose();
        lista.Controls.Clear();
        int y = 0;
        var peq = new Font("Segoe UI", 9f);
        var semi = new Font("Segoe UI Semibold", 11.5f);
        Action<string> titulo = t =>
        {
            lista.Controls.Add(
                Forma.Texto(t, new Rectangle(0, y, 660, 26), semi, Color.FromArgb(255, 243, 226)));
            y += 32;
        };
        Func<Ocupa, string> quanto = o =>
            o.VideoMB + o.RamMB == 0
                ? "Fechado agora"
                : (o.VideoMB >= 10 ? "Até " + Espaco.Tam(o.VideoMB) + " da placa  ·  " : "") +
                      Espaco.Tam(o.RamMB) + " de RAM";
        var podem = l.Where(o => o.Fecha).ToList();
        titulo("Posso fechar para você");
        if (podem.Count == 0)
        {
            lista.Controls.Add(Forma.Texto("Nenhum programa com janela aberta.", new Rectangle(0, y, 660, 24),
                                           Font, Janela.Claro));
            y += 34;
        }
        foreach (var o in podem)
        {
            var p = o;
            var c = new Cartao { Bounds = new Rectangle(0, y, 664, 60), BackColor = Janela.Linha };
            var k = new Chavinha { Text = p.Titulo,
                                   Sub = quanto(p),
                                   Checked = m.Contains(p.Nome),
                                   Bounds = new Rectangle(18, 3, 628, 54),
                                   Font = new Font("Segoe UI Semibold", 10.5f),
                                   ForeColor = Color.FromArgb(255, 243, 226) };
            k.Click += (s, e) =>
            {
                try
                {
                    Espaco.Marcar(dir, p.Nome, !k.Checked);
                    k.Checked = !k.Checked;
                    log("Espaco: " + p.Nome + (k.Checked ? " fecha ao jogar" : " fica aberto"));
                }
                catch (IOException x)
                {
                    log("ERRO: " + x.Message);
                }
            };
            c.Controls.Add(k);
            lista.Controls.Add(c);
            y += 66;
        }
        var fica = l.Where(o => !o.Fecha && (o.VideoMB >= 80 || o.Dica != null)).Take(6).ToList();
        if (fica.Count > 0)
        {
            y += 8;
            titulo("Estes ficam abertos");
        }
        foreach (var o in fica)
        {
            lista.Controls.Add(Forma.Texto(o.Titulo, new Rectangle(0, y, 230, 22),
                                           new Font("Segoe UI Semibold", 9.75f),
                                           Color.FromArgb(255, 243, 226)));
            lista.Controls.Add(Forma.Texto(quanto(o), new Rectangle(236, y, 420, 22), peq, Janela.Claro));
            if (o.Dica != null)
                lista.Controls.Add(Forma.Texto(o.Dica, new Rectangle(0, y + 21, 660, 20), peq, Janela.Claro));
            y += o.Dica != null ? 52 : 30;
        }
        lista.ResumeLayout();
    }
}
