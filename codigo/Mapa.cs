// Controle em jogos que so aceitam teclado e mouse: cada botao vira uma tecla, e as alavancas andam e movem o
// mouse. Jogo com anti-trapaca fica sempre de fora: tecla simulada pode punir a conta. O LoL usa os botoes
// que o proprio jogo oferece.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using IOPath = System.IO.Path;

class Mapa
{
    public static readonly string[] BOT = { "Ok",   "Voltar", "Quadrado", "Triangulo", "L1",    "R1",
                                            "L2",   "R2",     "L3",       "R3",        "Criar", "Opcoes",
                                            "Cima", "Baixo",  "Esq",      "Dir" };
    static readonly string[] acao = { "Espaço", "C",     "R", "E",   "Q",   "F", "Clique direito",
                                      "Clique", "Shift", "V", "Tab", "Esc", "1", "2",
                                      "3",      "4" },
                             mouse = { "Clique",
                                       "Clique direito",
                                       "Q",
                                       "W",
                                       "E",
                                       "R",
                                       "Clique direito",
                                       "Clique",
                                       "Shift",
                                       "Espaço",
                                       "Tab",
                                       "Esc",
                                       "1",
                                       "2",
                                       "3",
                                       "4" };
    public static readonly string[] TECLAS =
        new[] { "Nada",
                "Clique",
                "Clique direito",
                "Clique do meio",
                "Roda para cima",
                "Roda para baixo",
                "Espaço",
                "Enter",
                "Esc",
                "Tab",
                "Shift",
                "Ctrl",
                "Alt" }
            .Concat(Enumerable.Range('A', 26).Select(c => ((char)c).ToString()))
            .Concat(Enumerable.Range(0, 10).Select(n => n.ToString()))
            .Concat(Enumerable.Range(1, 12).Select(n => "F" + n))
            .ToArray();
    public string Modo = "nao";
    public int Vel = 3;
    public string[] Bot = (string[])acao.Clone(); // modo: nao, acao ou mouse
    public bool Ligado
    {
        get {
            return Modo != "nao";
        }
    }
    public static string[] Padrao(string modo)
    {
        return (string[])(modo == "mouse" ? mouse : acao).Clone();
    }
    public static string Teste;
    static string Arq(string dir)
    {
        return IOPath.Combine(Teste ?? dir, "controles.txt");
    } // Teste: as telas de exemplo nao tocam nas escolhas da pessoa
    public static Dictionary<string, Mapa> Todos(string dir)
    {
        var r = new Dictionary<string, Mapa>();
        try
        {
            if (File.Exists(Arq(dir)))
                foreach (var p in File.ReadAllLines(Arq(dir))
                             .Select(x => x.Split('\t'))
                             .Where(x => x.Length == 4))
                {
                    var m = new Mapa { Modo = p[1] == "acao" || p[1] == "mouse" ? p[1] : "nao" };
                    int v;
                    if (int.TryParse(p[2], out v))
                        m.Vel = Math.Max(1, Math.Min(5, v));
                    var b = p[3].Split('|');
                    m.Bot = b.Length == BOT.Length && b.All(x => TECLAS.Contains(x)) ? b : Padrao(m.Modo);
                    r[p[0]] = m;
                }
        }
        catch (IOException)
        {
        }
        return r;
    }
    public static void Guardar(string dir, string jogo, Mapa m)
    {
        var t = Todos(dir);
        t[jogo] = m;
        GravarMapas(dir, t);
    }
    // Conserva o registro ativo no formato antigo. As reservas usam chaves que
    // não são nomes de arquivo e nunca entram na lista de jogos.
    public static Mapa Selecionar(string dir, string jogo, string modo)
    {
        var t = Todos(dir);
        Mapa anterior, proximo;
        string prefixo = "|perfil|" + jogo + "|";
        if (t.TryGetValue(jogo, out anterior))
        {
            if (anterior.Modo == modo) return anterior;
            if (anterior.Ligado) t[prefixo + anterior.Modo] = anterior;
        }
        if (!t.TryGetValue(prefixo + modo, out proximo) || proximo.Modo != modo)
            proximo = new Mapa { Modo = modo, Bot = Padrao(modo) };
        t.Remove(prefixo + modo);
        t[jogo] = proximo;
        GravarMapas(dir, t);
        return proximo;
    }
    static void GravarMapas(string dir, Dictionary<string, Mapa> t)
    {
        File.WriteAllLines(Arq(dir), t.Select(x => x.Key + "\t" + x.Value.Modo + "\t" + x.Value.Vel + "\t" +
                                                   string.Join("|", x.Value.Bot))
                                         .ToArray());
    }

    // ---- Anti-trapaca: pelo nome do jogo ou pelos arquivos dele. Na duvida, nao simula.
    static readonly Regex
        nomes = new Regex(
            @"league ?of " +
            @"?legends|leagueclient|valorant|overwatch|helldivers|deadlock|project8|counter-?strike|^cs2$|^" +
            @"csgo|dota|fortnite|apex ?legends|r5apex|pubg|tslgame|rainbow ?six|call ?of " +
            @"?duty|warzone|battlefield|escape ?from " +
            @"?tarkov|genshin|honkai|zenless|wuthering|rust(client)?$|destiny ?2|the finals|marvel " +
            @"?rivals|roblox|faceit|lost ?ark|new ?world|black ?desert|team ?fortress",
            RegexOptions.IgnoreCase),
        arquivos = new Regex(@"easyanticheat|battleye|^beservice|gameguard|nprotect|anticheat|anti-cheat|^" +
                             @"equ8|vanguard|xigncode|^ricochet|^mhyprot|^nep2?\.dll|^nepkernel|^ace-",
                             RegexOptions.IgnoreCase);
    public static bool Protegido(string nome, string pasta)
    {
        if (nomes.IsMatch(nome ?? ""))
            return true;
        if (string.IsNullOrEmpty(pasta) || !Directory.Exists(pasta))
            return false;
        try
        {
            return Ver(pasta, 0);
        }
        catch (IOException)
        {
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return true;
        }
    }
    static bool Ver(string p, int fundo)
    {
        foreach (var f in Directory.GetFileSystemEntries(p))
            if (arquivos.IsMatch(IOPath.GetFileName(f)))
                return true;
        return fundo < 3 &&
               Directory.GetDirectories(p).Any(
                   d => (File.GetAttributes(d) & FileAttributes.ReparsePoint) == 0 && Ver(d, fundo + 1));
    }
    // A pasta inteira do jogo, a partir do programa que esta aberto.
    public static string Raiz(string exe)
    {
        var m = Regex.Match(exe ?? "", @"^(.*\\steamapps\\common\\[^\\]+)\\", RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value : IOPath.GetDirectoryName(exe ?? "") ?? "";
    }

    // ---- O que fica apertado agora, so pela conta: facil de testar.
    static double Passar(double v)
    {
        return Math.Sign(v) * Math.Pow(Math.Abs(v), 1.7);
    }
    public HashSet<string> Querer(Controle.Agora a)
    {
        var q = new HashSet<string>();
        if (!a.Tem)
            return q;
        for (int i = 0; i < BOT.Length; i++)
            if ((a.Bot & 1 << i) != 0 && Bot[i] != "Nada")
                q.Add(Bot[i]);
        if (Modo == "acao")
        {
            if (a.Ly < -0.35)
                q.Add("W");
            if (a.Ly > 0.35)
                q.Add("S");
            if (a.Lx < -0.35)
                q.Add("A");
            if (a.Lx > 0.35)
                q.Add("D");
        }
        else
        {
            if (a.Ry < -0.4)
                q.Add("↑");
            if (a.Ry > 0.4)
                q.Add("↓");
            if (a.Rx < -0.4)
                q.Add("←");
            if (a.Rx > 0.4)
                q.Add("→");
        }
        return q;
    }
    // Quanto o mouse anda, em pontos por segundo.
    public void Mover(Controle.Agora a, out double x, out double y)
    {
        double v = 500 * Vel;
        if (Modo == "acao")
        {
            x = Passar(a.Rx) * v;
            y = Passar(a.Ry) * v;
        }
        else
        {
            x = Passar(a.Lx) * v;
            y = Passar(a.Ly) * v;
        }
    }

    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var d = IOPath.Combine(pasta, "mapa");
        Directory.CreateDirectory(d);
        var m = new Mapa { Modo = "acao" };
        var q = m.Querer(new Controle.Agora { Tem = true, Bot = 1 | 1 << 7, Ly = -1, Lx = 0.8 });
        double x, y;
        m.Mover(new Controle.Agora { Tem = true, Rx = 1 }, out x, out y);
        yield return r("controle no teclado: acao anda, pula e atira",
                       q.SetEquals(new[] { "Espaço", "Clique", "W", "D" }) && x == 1500 && y == 0 &&
                           m.Querer(new Controle.Agora()).Count == 0);
        m = new Mapa { Modo = "mouse", Bot = Padrao("mouse"), Vel = 5 };
        m.Mover(new Controle.Agora { Tem = true, Lx = -1 }, out x, out y);
        yield return r("controle no teclado: a alavanca move o ponteiro",
                       x == -2500 && m.Querer(new Controle.Agora { Tem = true, Bot = 1, Rx = 1 })
                                         .SetEquals(new[] { "Clique", "→" }));
        m.Bot[2] = "F5";
        Guardar(d, "Jogo Um", m);
        Guardar(d, "Dois", new Mapa());
        var t = Todos(d);
        yield return r("controle no teclado: guarda a escolha de cada jogo",
                       t.Count == 2 && t["Jogo Um"].Bot[2] == "F5" && t["Jogo Um"].Vel == 5 &&
                           !t["Dois"].Ligado);
        var pj = IOPath.Combine(d, @"steamapps\common\Seguro\bin");
        Directory.CreateDirectory(pj);
        var pa = IOPath.Combine(d, @"steamapps\common\Trava\x\EasyAntiCheat");
        Directory.CreateDirectory(pa);
        yield return r("controle no teclado: nunca em jogo com anti-trapaca",
                       Protegido("League of Legends", null) && Protegido("Overwatch", null) &&
                           Protegido("HELLDIVERS 2", null) && Protegido("Deadlock", null) &&
                           !Protegido("Project Zomboid", null) &&
                           Protegido("Trava", Raiz(IOPath.Combine(d, @"steamapps\common\Trava\x\t.exe"))) &&
                           !Protegido("Seguro", Raiz(IOPath.Combine(pj, "s.exe"))));
        yield return r("controle no teclado: toda tecla existe no teclado",
                       TECLAS.Skip(6).Concat(new[] { "↑", "↓", "←", "→" }).All(n => Mapeador.Codigo(n) > 0));
        var saiu = new List<string>();
        var mp = new Mapeador((n, b) => saiu.Add((b ? "+" : "-") + n));
        mp.Trocar(new HashSet<string> { "W", "Clique" });
        mp.Trocar(new HashSet<string> { "W" });
        mp.Trocar(new HashSet<string>());
        yield return r("controle no teclado: nenhuma tecla fica presa",
                       string.Join(",", saiu) == "+W,+Clique,-Clique,-W");
        var pr = new Mapeador.Pares();
        bool limpo = pr.Passo(0x100, 0) == 0 && pr.Passo(0x300, 40) == 0 && pr.Passo(0x300, 400) == 0 &&
                     pr.Passo(0x200, 420) == 0 && pr.Passo(0, 440) == 0 && pr.Passo(0, 460) == 0;
        bool sozinho = pr.Passo(0x100 | 1, 1000) == 1 && pr.Passo(0x100, 1080) == 0x100 && pr.Passo(0, 1100) == 0;
        bool curto = pr.Passo(0x200, 2000) == 0 && pr.Passo(0, 2030) == 0x200 && pr.Passo(0, 2090) == 0 &&
                     pr.Passo(0, 2100) == 0;
        yield return r("controle no teclado: L3 + R3 nao solta tecla no jogo, e cada um sozinho funciona",
                       limpo && sozinho && curto && pr.Passo(0x400, 3000) == 0 && pr.Passo(0xC00, 3050) == 0 &&
                           pr.Passo(0, 3100) == 0 && pr.Passo(0, 3120) == 0);
        bool antes = Mapeador.Pausado(), durante, depois;
        using (var ev = new EventWaitHandle(false, EventResetMode.ManualReset, Mapeador.PAUSA))
        {
            bool era = ev.WaitOne(0);
            ev.Set();
            durante = Mapeador.Pausado();
            if (!era)
                ev.Reset();
            depois = Mapeador.Pausado();
            yield return r("controle no teclado: para com o menu ou o teclado aberto",
                           durante && depois == era && antes == era);
        }
    }
}

// Fica no app da bandeja. So trabalha com o jogo escolhido na frente; saiu dele, solta tudo.
class Mapeador
{
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
    [DllImport("user32.dll")]
    static extern uint MapVirtualKey(uint c, uint t);
    [DllImport("winmm.dll")]
    static extern uint timeBeginPeriod(uint m);
    [DllImport("winmm.dll")]
    static extern uint timeEndPeriod(uint m);
    readonly Action<string, bool> por;
    readonly HashSet<string> seguras = new HashSet<string>();
    volatile Mapa alvo;
    volatile string jogo;
    string pastaDe, pastaJogo;
    volatile bool fim;
    Thread fio;
    readonly Action<string> log;
    readonly Dictionary<string, bool> barrados = new Dictionary<string, bool>();
    Func<string, bool> dele = x => false;
    public Mapeador(Action<string, bool> f)
    {
        por = f;
    }
    public Mapeador(Action<string> l)
    {
        por = Mandar;
        log = l;
    }
    public static int Codigo(string n)
    {
        int vk;
        switch (n)
        {
        case "Espaço":
            vk = 0x20;
            break;
        case "Enter":
            vk = 0x0D;
            break;
        case "Esc":
            vk = 0x1B;
            break;
        case "Tab":
            vk = 9;
            break;
        case "Shift":
            vk = 0xA0;
            break;
        case "Ctrl":
            vk = 0xA2;
            break;
        case "Alt":
            vk = 0xA4;
            break;
        case "↑":
            vk = 0x26;
            break;
        case "↓":
            vk = 0x28;
            break;
        case "←":
            vk = 0x25;
            break;
        case "→":
            vk = 0x27;
            break;
        default:
            int f;
            vk = n.Length == 1 && char.IsLetterOrDigit(n[0])                ? n[0]
                 : n.StartsWith("F") && int.TryParse(n.Substring(1), out f) ? 0x6F + f
                                                                            : 0;
            break;
        }
        return vk;
    }
    static void Mandar(string n, bool desce)
    {
        if (n == "Clique" || n == "Clique direito")
            Rato.Botao(desce, n == "Clique direito");
        else if (n == "Clique do meio")
            Rato.Meio(desce);
        else if (n.StartsWith("Roda"))
        {
            if (desce)
                Rato.Roda(n == "Roda para cima" ? 120 : -120);
        }
        else
        {
            int vk = Codigo(n);
            if (vk > 0)
                Rato.Fisica(vk, (int)MapVirtualKey((uint)vk, 0), desce);
        }
    }
    public void Trocar(HashSet<string> q)
    {
        foreach (var n in seguras.Where(x => !q.Contains(x)).ToList())
        {
            seguras.Remove(n);
            por(n, false);
        }
        foreach (var n in q)
            if (seguras.Add(n))
                por(n, true);
    }
    // Chamado a cada segundo: qual jogo esta aberto e o que a pessoa escolheu para ele.
    public void Passo(string dir, Jogo g, bool ligado)
    {
        Mapa m = null;
        if (ligado && g != null)
            Mapa.Todos(dir).TryGetValue(g.Nome, out m);
        if (m != null && (!m.Ligado || Mapa.Protegido(g.Nome + " " + g.Titulo, null) ||
                          Mapa.Protegido(g.Titulo, null) || Mapa.Protegido(g.Nome, null)))
            m = null;
        if (m != null)
        {
            var procs = g.Procs ?? new string[0];
            // So na troca de jogo: um disco lento nao pode segurar o app a cada segundo.
            if (pastaDe != g.Nome + "|" + g.Abrir)
            {
                pastaDe = g.Nome + "|" + g.Abrir;
                pastaJogo = File.Exists(g.Abrir ?? "") ? IOPath.GetDirectoryName(g.Abrir) + "\\" : null;
            }
            var pasta = pastaJogo;
            var nome = g.Nome;
            dele = c =>
                c.IndexOf(@"\steamapps\common\", StringComparison.OrdinalIgnoreCase) >= 0 ||
                procs.Contains(IOPath.GetFileNameWithoutExtension(c), StringComparer.OrdinalIgnoreCase) ||
                string.Equals(IOPath.GetFileNameWithoutExtension(c), nome,
                              StringComparison.OrdinalIgnoreCase) ||
                pasta != null && c.StartsWith(pasta, StringComparison.OrdinalIgnoreCase);
            if (jogo != nome)
                log("Controle como teclado e mouse: " + g.Titulo);
            jogo = nome;
        }
        else
            jogo = null;
        alvo = m;
        if (m != null && fio == null)
        {
            fio = new Thread(Rodar) { IsBackground = true, Priority = ThreadPriority.AboveNormal };
            fio.Start();
        }
    }
    public void Parar()
    {
        fim = true;
        if (fio != null)
            fio.Join(600);
    }
    // O menu por cima do jogo nao tira o jogo da frente. Sem esta pausa, cada botao usado no menu ou no
    // teclado da tela tambem virava letra dentro do jogo.
    public const string PAUSA = "TelaJogos_teclas_paradas";
    public static bool Pausado()
    {
        try
        {
            EventWaitHandle e;
            if (!EventWaitHandle.TryOpenExisting(PAUSA, out e))
                return false;
            using (e) return e.WaitOne(0);
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
    // L3 + R3 abre o teclado e Create + Options abre o menu. Os dois nunca descem no mesmo instante: o primeiro
    // espera um pouco, para a tecla dele nao escapar para o jogo.
    public class Pares
    {
        const int ESPERA = 70, TOQUE = 45;
        readonly long[] desde = new long[2], ate = new long[2];
        readonly int[] qual = new int[2];
        readonly bool[] juntos = new bool[2];
        static readonly int[] PAR = { 0x300, 0xC00 };
        public int Passo(int bot, long ms)
        {
            for (int i = 0; i < 2; i++)
            {
                int p = bot & PAR[i], sai = p;
                if (p == PAR[i])
                    juntos[i] = true;
                if (juntos[i])
                {
                    sai = 0;
                    qual[i] = 0;
                    ate[i] = 0;
                    if (p == 0)
                        juntos[i] = false;
                }
                else if (p != 0)
                {
                    if (qual[i] != p)
                    {
                        qual[i] = p;
                        desde[i] = ms;
                    }
                    if (ms - desde[i] < ESPERA)
                        sai = 0;
                }
                else if (qual[i] != 0)
                {
                    if (ms - desde[i] < ESPERA)
                        ate[i] = ms + TOQUE; // toque curto: a tecla sai logo depois de soltar
                    if (ms < ate[i])
                        sai = qual[i];
                    else
                        qual[i] = 0;
                }
                bot = bot & ~PAR[i] | sai;
            }
            return bot;
        }
    }
    bool Meu()
    {
        uint p;
        GetWindowThreadProcessId(GetForegroundWindow(), out p);
        var c = p == 0 ? null : Vigia.Caminho(p);
        if (c == null || !dele(c))
            return false;
        bool b;
        if (!barrados.TryGetValue(c, out b))
        {
            b = barrados[c] = Mapa.Protegido(IOPath.GetFileNameWithoutExtension(c), Mapa.Raiz(c));
            if (b)
                log("Controle como teclado: este jogo tem anti-trapaca, nao simulo nada");
        }
        return !b;
    }
    void Rodar()
    {
        Controle.LerFolga(AppDomain.CurrentDomain.BaseDirectory);
        var ctl = new Controle { Espera = 5 };
        bool rapido = false;
        DateTime ver = DateTime.MinValue, verPausa = DateTime.MinValue;
        bool meu = false, parado = false;
        var pares = new Pares();
        var relogio = Stopwatch.StartNew();
        double sx = 0, sy = 0;
        var w = Stopwatch.StartNew();
        try
        {
            while (!fim)
                try
                {
                    var m = alvo;
                    if (m != null && DateTime.Now >= ver)
                    {
                        ver = DateTime.Now.AddMilliseconds(120);
                        meu = Meu();
                    }
                    if (m != null && meu && DateTime.Now >= verPausa)
                    {
                        verPausa = DateTime.Now.AddMilliseconds(20);
                        parado = Pausado() || AvisoFone.Aberto;
                    }
                    if (m != null && meu && parado)
                    {
                        Trocar(new HashSet<string>());
                        pares = new Pares();
                        w.Restart();
                        Thread.Sleep(20);
                        continue;
                    }
                    if (m == null || !meu)
                    {
                        Trocar(new HashSet<string>());
                        if (rapido)
                        {
                            timeEndPeriod(1);
                            rapido = false;
                        }
                        w.Restart();
                        Thread.Sleep(m == null ? 300 : 120);
                        continue;
                    }
                    if (!rapido)
                    {
                        timeBeginPeriod(1);
                        rapido = true;
                    }
                    double dt = Math.Min(0.05, w.Elapsed.TotalSeconds);
                    w.Restart();
                    var a = ctl.Olhar();
                    if ((a.Bot & 0xC00) == 0xC00)
                        a.Bot &= 0xC00;
                    a.Bot = pares.Passo(a.Bot, relogio.ElapsedMilliseconds);
                    Trocar(m.Querer(a));
                    if (a.Tem)
                    {
                        double x, y;
                        m.Mover(a, out x, out y);
                        sx += x * dt;
                        sy += y * dt;
                        int ix = (int)sx, iy = (int)sy;
                        if (ix != 0 || iy != 0)
                        {
                            sx -= ix;
                            sy -= iy;
                            Rato.Mexer(ix, iy);
                        }
                    }
                    Thread.Sleep(4);
                }
                catch (Exception x)
                {
                    log("ERRO controle como teclado: " + x.Message);
                    Thread.Sleep(1000);
                }
        }
        finally
        {
            Trocar(new HashSet<string>());
            if (rapido)
                timeEndPeriod(1);
        }
    }
}

// LoL: usa os botoes de controle que o proprio jogo tem. So arquivos de configuracao, com copia, e so com o
// jogo fechado.
static class LolControle
{
    static readonly string[][] botoes = { new[] { "UseVisionItem", "[4],[Pad Y]" },
                                          new[] { "UseItem1", "[1],[Pad X]" },
                                          new[] { "UseItem2", "[2],[Pad DPad Right]" },
                                          new[] { "UseItem3", "[3],[Pad DPad Down]" } };
    static string Copia(string dir)
    {
        return IOPath.Combine(dir, "lol_antes");
    }
    static readonly string[] arqs = { "PersistedSettings.json", "input.ini", "game.cfg" };
    public static bool Aberto()
    {
        return new[] { "LeagueClient", "LeagueClientUx", "League of Legends" }.Any(
            n =>
            {
                var p = Process.GetProcessesByName(n);
                foreach (var x in p)
                    x.Dispose();
                return p.Length > 0;
            });
    }
    // So entra onde nao ha nada: o que a pessoa escolheu no jogo fica.
    public static string Json(string t)
    {
        var m = Regex.Match(t, "\"name\": \"WASD\",\\s*\"settings\": \\[");
        if (!m.Success)
            return t;
        int fim = t.IndexOf(']', m.Index + m.Length);
        var fecha = Regex.Match(t.Substring(m.Index + m.Length), @"^\s*\]|\}\s*\]");
        if (!fecha.Success)
            return t;
        fim = m.Index + m.Length + fecha.Index + fecha.Length;
        var s = t.Substring(m.Index, fim - m.Index);
        var novo = new StringBuilder();
        foreach (var b in botoes)
            if (!s.Contains("\"name\": \"" + b[0] + "\"") &&
                !s.Contains(b[1].Substring(b[1].IndexOf("[Pad"))))
                novo.Append("\n                        {\n                            \"name\": \"" + b[0] +
                            "\",\n                            \"value\": \"" + b[1] +
                            "\"\n                        },");
        if (novo.Length == 0)
            return t;
        bool vazia = Regex.IsMatch(s, @"\[\s*\]$");
        var ins = novo.ToString();
        if (vazia)
            ins = ins.TrimEnd(',');
        return t.Insert(m.Index + m.Length, ins);
    }
    public static string Ini(string t)
    {
        var nl = t.Contains("\r\n") ? "\r\n" : "\n";
        var m = Regex.Match(t, @"^\[WASD\][^\n]*\n(?:(?!\[[A-Za-z]+\]\s*$).*\n?)*", RegexOptions.Multiline);
        if (!m.Success)
            return t.TrimEnd() + nl + nl + "[WASD]" + nl +
                   string.Join("", botoes.Select(b => b[0] + "=" + b[1] + nl));
        var s = m.Value;
        int i = t.IndexOf('\n', m.Index) + 1;
        if (i == 0)
            return t;
        return t.Insert(
            i, string.Join("", botoes
                                   .Where(b => !Regex.IsMatch(s, "^" + b[0] + "=", RegexOptions.Multiline) &&
                                               !s.Contains(b[1].Substring(b[1].IndexOf("[Pad"))))
                                   .Select(b => b[0] + "=" + b[1] + nl)));
    }
    public static string Cfg(string t)
    {
        return Regex.IsMatch(t, @"^LearnSpellOnCast=", RegexOptions.Multiline)
                   ? Regex.Replace(t, @"^LearnSpellOnCast=\d", "LearnSpellOnCast=1", RegexOptions.Multiline)
                   : Regex.Replace(t, @"^(\[General\][^\n]*\n)", "$1LearnSpellOnCast=1\r\n",
                                   RegexOptions.Multiline);
    }
    public static bool Feito(string cfg)
    {
        try
        {
            return File.ReadAllText(IOPath.Combine(cfg, arqs[0])).Contains("[Pad X]") &&
                   Regex.IsMatch(File.ReadAllText(IOPath.Combine(cfg, arqs[2])), "^LearnSpellOnCast=1",
                                 RegexOptions.Multiline);
        }
        catch (IOException)
        {
            return false;
        }
    }
    public static bool TemCopia(string dir)
    {
        return File.Exists(IOPath.Combine(Copia(dir), arqs[0]));
    }
    public static bool Pronto(string cfg)
    {
        return arqs.All(a => File.Exists(IOPath.Combine(cfg, a)));
    }
    public static void Aplicar(string dir, string cfg)
    {
        var c = Copia(dir);
        var novos = arqs.Select(a => File.ReadAllText(IOPath.Combine(cfg, a))).ToArray();
        if (!TemCopia(dir))
        {
            Directory.CreateDirectory(c);
            foreach (var a in arqs.Reverse())
                File.Copy(IOPath.Combine(cfg, a), IOPath.Combine(c, a), true);
        }
        novos[0] = Json(novos[0]);
        new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = int.MaxValue }
            .DeserializeObject(novos[0]);
        novos[1] = Ini(novos[1]);
        novos[2] = Cfg(novos[2]);
        var u = new UTF8Encoding(false);
        for (int i = 0; i < 3; i++)
            File.WriteAllText(IOPath.Combine(cfg, arqs[i]), novos[i], u);
    }
    public static void Desfazer(string dir, string cfg)
    {
        var c = Copia(dir);
        foreach (var a in arqs)
            File.Copy(IOPath.Combine(c, a), IOPath.Combine(cfg, a), true);
        Directory.Move(c, c + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
    }
    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var d = IOPath.Combine(pasta, "lol");
        var cfg = IOPath.Combine(d, "Config");
        Directory.CreateDirectory(cfg);
        const string J = "{\"files\": [{\"sections\": [{\n \"name\": \"WASD\",\n \"settings\": [\n {\n " +
                         "\"name\": \"CastSpell1\",\n \"value\": \"[Pad LB]\"\n },\n {\n \"name\": " +
                         "\"UseItem2\",\n \"value\": \"[Pad X]\"\n }\n ]\n }]}]}";
        File.WriteAllText(IOPath.Combine(cfg, arqs[0]), J);
        File.WriteAllText(
            IOPath.Combine(cfg, arqs[1]),
            "[GameEvents]\r\nevtUseItem1=[1]\r\n\r\n[WASD]\r\nPlayerPingCursorDanger=[<Unbound>]\r\n");
        File.WriteAllText(IOPath.Combine(cfg, arqs[2]), "[General]\r\nLearnSpellOnCast=0\r\nWidth=1920\r\n");
        Aplicar(d, cfg);
        var j = File.ReadAllText(IOPath.Combine(cfg, arqs[0]));
        var ini = File.ReadAllText(IOPath.Combine(cfg, arqs[1]));
        bool bom =
            Regex.Matches(j, "Pad X").Count == 1 && Regex.Matches(j, "\"UseItem2\"").Count == 1 &&
            j.Contains("[4],[Pad Y]") && j.Contains("[Pad LB]") &&
            ini.Contains("[WASD]\r\nUseVisionItem=[4],[Pad Y]\r\n") && ini.Contains("evtUseItem1=[1]\r\n") &&
            File.ReadAllText(IOPath.Combine(cfg, arqs[2])).Contains("LearnSpellOnCast=1\r\nWidth=1920") &&
            Feito(cfg) && Json(j) == j;
        yield return r("LoL: completa os botoes sem mexer nos seus", bom);
        Desfazer(d, cfg);
        yield return r("LoL: desfazer devolve tudo igual",
                       File.ReadAllText(IOPath.Combine(cfg, arqs[0])) == J && !TemCopia(d) && !Feito(cfg));
    }
}

partial class Inicio
{
    Mapa mapa;
    Ficha mapaDe;
    bool mapaAbre;
    static readonly string[] VEL = { "bem lenta", "lenta", "média", "rápida", "bem rápida" };
    static bool EhLol(Ficha f)
    {
        return f.G.Nome == "LeagueOfLegends";
    }
    // O perfil nativo continua ativo até a pessoa escolher um mapeamento.
    bool PedeControle(Ficha f)
    {
        if (f.App != null)
            return false;
        if (EhLol(f))
            return LolControle.Pronto(IOPath.GetDirectoryName(f.G.Arquivo));
        return true;
    }
    string PastaDe(Ficha f)
    {
        if (f.Id != "")
        {
            var j = Programa.Instalados().FirstOrDefault(x => (x.Abrir ?? "").EndsWith("/" + f.Id));
            if (j != null)
                return j.Pasta;
            return null;
        }
        return File.Exists(f.G.Abrir ?? "") ? IOPath.GetDirectoryName(f.G.Abrir) : null;
    }
    void VerControle(Ficha f, bool abre = false, int qual = 0)
    {
        Toque.Tocar("abrir");
        mapaDe = f;
        mapaAbre = abre;
        if (EhLol(f))
        {
            VerLol(f);
            return;
        }
        if (Mapa.Protegido(f.G.Titulo, null) || Mapa.Protegido(f.G.Nome, PastaDe(f)))
        {
            Painel("controle", "Controle",
                   "Este jogo tem proteção contra trapaça. O app não simula teclas nele, para não arriscar " +
                   "sua conta.");
            PeDoPainel();
            return;
        }
        if (!Mapa.Todos(dir).TryGetValue(f.G.Nome, out mapa))
            mapa = new Mapa();
        Painel(
            "controle", Idioma.Qual == "en" ? "Game profile" : "Perfil de controle",
            f.G.Titulo + "\n" + (Idioma.Qual == "en" ? "Action and mouse layouts are saved separately." :
            "Ação e mouse guardam botões e velocidade separadamente."));
        Action<string, string, string, string> modo = (id, n, des, nota) =>
            Por(n,
                () =>
                {
                    mapa = Mapa.Selecionar(dir, f.G.Nome, id);
                    if (mapaAbre)
                    {
                        Fechar();
                        Lancou(f);
                    }
                    else
                        VerControle(f, false, id == "acao" ? 0 : id == "mouse" ? 1 : 2);
                },
                des, mapa.Modo == id && !abre ? "Em uso" : nota);
        modo("acao", "Jogo de ação", "Controle", "Uma alavanca anda, a outra mira");
        modo("mouse", "Jogo de mouse", "Navegador", "A alavanca move o ponteiro");
        modo("nao", "Deixar como está", "Desfazer", "O jogo cuida do controle");
        if (mapa.Ligado && !abre)
        {
            Por("Ver e mudar os botões", () => VerBotoes(0), "Teclado", "Escolha a tecla de cada botão");
            Por("Velocidade: " + VEL[mapa.Vel - 1],
                () =>
                {
                    mapa.Vel = mapa.Vel % 5 + 1;
                    Mapa.Guardar(dir, f.G.Nome, mapa);
                    VerControle(f, false, 4);
                },
                "Medidor", "Aperte para trocar");
        }
        opcao = qual;
        PeDoPainel();
        Marcar();
    }
    void VerBotoes(int qual)
    {
        Painel("botoes", "Botões", null);
        var duas = Lado();
        var a = new StackPanel { Width = LP / 2 - 10, Margin = new Thickness(0, 0, 20, 0) };
        var b = new StackPanel { Width = LP / 2 - 10 };
        duas.Children.Add(a);
        duas.Children.Add(b);
        painel.Children.Add(duas);
        for (int i = 0; i < Mapa.BOT.Length; i++)
        {
            int k = i;
            var g = new DockPanel { Margin = new Thickness(14, 0, 16, 0) };
            var d = Lado();
            d.Children.Add(NomeBotao(k));
            DockPanel.SetDock(d, Dock.Left);
            g.Children.Add(d);
            var t = Texto(mapa.Bot[k], 20, FontWeights.SemiBold, Calor.CREME);
            t.TextAlignment = TextAlignment.Right;
            t.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(t);
            var c = new Border { Height = 52,
                                 CornerRadius = new CornerRadius(10),
                                 Margin = new Thickness(0, 0, 0, 8),
                                 Child = g,
                                 Background = B(15, 255),
                                 BorderThickness = new Thickness(2) };
            Opcoes(i < 8 ? a : b, c, () => MudarBotao(1),
                   s =>
                   {
                       c.BorderBrush = s ? Calor.Aceso : Brushes.Transparent;
                       c.Background = B((byte)(s ? 40 : 15), 255);
                   });
        }
        var p = Lado();
        p.Margin = new Thickness(0, 22, 0, 0);
        var x =
            Texto("\u2190  \u2192   Trocar a tecla", 20, FontWeights.Normal, Color.FromRgb(238, 224, 206));
        x.VerticalAlignment = VerticalAlignment.Center;
        x.Margin = new Thickness(0, 0, 30, 0);
        p.Children.Add(x);
        Dica(p, Tecla.Quadrado, "Voltar ao padrão");
        Dica(p, Tecla.Voltar, "Voltar", true);
        AoPe(p);
        opcao = qual;
        Marcar();
    }
    FrameworkElement NomeBotao(int k)
    {
        bool ps = ctl.Sony || !ctl.Ligado;
        if (k < 6 || k == 10 || k == 11)
        {
            var e = Desenhar(
                k < 6
                    ? new[] { Tecla.Ok, Tecla.Voltar, Tecla.Quadrado, Tecla.Triangulo, Tecla.L1, Tecla.R1 }[k]
                : k == 10 ? Tecla.Criar
                          : Tecla.Opcoes,
                ps);
            e.LayoutTransform = new ScaleTransform(0.8, 0.8);
            e.VerticalAlignment = VerticalAlignment.Center;
            return e;
        }
        var t = Texto(k == 6   ? (ps ? "L2" : "LT")
                      : k == 7 ? (ps ? "R2" : "RT")
                      : k == 8 ? (ps ? "L3" : "LS")
                      : k == 9 ? (ps ? "R3" : "RS")
                               : new[] { "Seta \u2191", "Seta \u2193", "Seta \u2190", "Seta \u2192" }[k - 12],
                      20, FontWeights.SemiBold, Calor.CREME);
        t.VerticalAlignment = VerticalAlignment.Center;
        return t;
    }
    void MudarBotao(int p)
    {
        int n = Mapa.TECLAS.Length, i = Array.IndexOf(Mapa.TECLAS, mapa.Bot[opcao]);
        mapa.Bot[opcao] = Mapa.TECLAS[(i + p + n) % n];
        Mapa.Guardar(dir, mapaDe.G.Nome, mapa);
        Toque.Tocar("mover");
        VerBotoes(opcao);
    }
    // Devolve true quando a tecla era da tela de botoes ou volta de uma para a outra.
    bool NosBotoes(Tecla t)
    {
        if (modo != "botoes")
            return false;
        if (t == Tecla.Voltar)
        {
            VerControle(mapaDe, false, 3);
            return true;
        }
        if (t == Tecla.Esq || t == Tecla.Dir)
        {
            MudarBotao(t == Tecla.Dir ? 1 : -1);
            return true;
        }
        if (t == Tecla.Quadrado)
        {
            mapa.Bot = Mapa.Padrao(mapa.Modo);
            Mapa.Guardar(dir, mapaDe.G.Nome, mapa);
            VerBotoes(opcao);
            return true;
        }
        return false;
    }
    void VerLol(Ficha f, string aviso = null)
    {
        var cfg = IOPath.GetDirectoryName(f.G.Arquivo);
        bool feito = LolControle.Feito(cfg);
        Painel("controle", "Controle no LoL",
               aviso ?? "O LoL já aceita controle no modo WASD, mas vem incompleto. O app completa os " +
                        "botões na configuração do próprio jogo, sem simular teclas.");
        Action<string, string> li = (b, n) =>
        {
            var g = new DockPanel { Margin = new Thickness(0, 0, 0, 9) };
            var x = Texto(b, 20, FontWeights.SemiBold, Calor.CREME);
            x.Width = 250;
            g.Children.Add(x);
            g.Children.Add(Texto(n, 20, FontWeights.Normal, CLARO));
            painel.Children.Add(g);
        };
        li("Y / Triângulo", "Sentinela");
        li("X / Quadrado", "Item 1");
        li("Seta \u2192", "Item 2");
        li("Seta \u2193", "Item 3");
        li("Subir habilidade", "Use a habilidade para aprender");
        painel.Children.Add(new Border { Height = 16 });
        if (!feito)
            Por("Completar os botões", () => MexerLol(f, true), "Controle", "Guarda uma cópia de como está");
        if (LolControle.TemCopia(dir))
            Por("Desfazer", () => MexerLol(f, false), "Desfazer", "Volta a configuração de antes");
        var fim = Texto("Na partida, ative uma vez: Esc, Teclas de atalho, Teclado (WASD).", 19,
                        FontWeights.Normal, CLARO);
        fim.TextWrapping = TextWrapping.Wrap;
        fim.Margin = new Thickness(0, 14, 0, 0);
        painel.Children.Add(fim);
        PeDoPainel();
        Marcar();
    }
    void MexerLol(Ficha f, bool sim)
    {
        var cfg = IOPath.GetDirectoryName(f.G.Arquivo);
        if (LolControle.Aberto())
        {
            VerLol(f, "Feche o LoL primeiro. Com ele aberto, a mudança se perde.");
            return;
        }
        try
        {
            if (sim)
                LolControle.Aplicar(dir, cfg);
            else
                LolControle.Desfazer(dir, cfg);
            VerLol(f, sim ? "Botões completados. Se o LoL voltar ao que era quando você entrar na conta, " +
                            "abra esta tela de novo."
                          : "Configuração de antes devolvida.");
        }
        catch (Exception x)
        {
            VerLol(f, "Não deu certo: " + x.Message);
        }
    }
}
