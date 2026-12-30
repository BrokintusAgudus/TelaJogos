// Turbo: enquanto um jogo ou o modo console esta aberto, os programas de fundo cedem a vez no processador e a
// tela nao apaga. Nao fecha nada, nao mexe em anti-trapaca e devolve tudo ao normal quando o jogo fecha.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

class Turbo
{
    [DllImport("kernel32.dll")]
    static extern uint SetThreadExecutionState(uint f);
    // So programas conhecidos que costumam pesar. Fora daqui de proposito: conversa por voz (Discord), som
    // (JBL) e gravacao.
    static readonly HashSet<string> fundo =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "msedge",
                                                                "chrome",
                                                                "firefox",
                                                                "opera",
                                                                "brave",
                                                                "EpicGamesLauncher",
                                                                "EpicWebHelper",
                                                                "Battle.net",
                                                                "RiotClientUx",
                                                                "RiotClientUxRender",
                                                                "OneDrive",
                                                                "Teams",
                                                                "ms-teams",
                                                                "Spotify",
                                                                "claude",
                                                                "node",
                                                                "python",
                                                                "SearchIndexer",
                                                                "XboxPcApp",
                                                                "stremio",
                                                                "stremio-shell-ng",
                                                                "qbittorrent",
                                                                "WhatsApp",
                                                                "Code",
                                                                "SearchHost",
                                                                "StartMenuExperienceHost",
                                                                "WidgetBoard",
                                                                "WidgetService",
                                                                "Widgets",
                                                                "PhoneExperienceHost",
                                                                "CrossDeviceResume" };
    // Jogos com anti-trapaca forte: o processo deles nunca e tocado.
    static readonly HashSet<string> intocaveis = new HashSet<string>(
        StringComparer.OrdinalIgnoreCase) { "Overwatch", "LeagueOfLegends", "Deadlock", "Helldivers2",
                                            "GTA5",      "GTA5_Enhanced",   "Grand Theft Auto V Enhanced" };
    // Voz, som, gravacao e transmissao: nunca ficam presos num canto do processador.
    static readonly HashSet<string> livres = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
        "Discord", "DiscordCanary",  "ts3client_win64", "TeamSpeak", "Mumble",
        "obs32",   "Streamlabs OBS", "Medal",           "Spotify",   "sunshine",
        "parsecd", "Voicemod",       "LosslessScaling", "RTSS",      "MSIAfterburner"
    };
    class Mexido
    {
        public string Nome;
        public DateTime Ini;
        public bool Prio;
        public long Afin;
    } // Afin = nucleos de antes; 0 = nao mexeu
    readonly Dictionary<int, Mexido> mexidos = new Dictionary<int, Mexido>();
    readonly Action<string> log;
    readonly string arq;
    bool ativo;
    int passo;
    DateTime ligou;
    Dictionary<int, KeyValuePair<string, double>> antes;
    long quando;
    bool acesa;
    volatile bool medindo;
    volatile List<KeyValuePair<int, int>> pesados;
    readonly HashSet<string> contados = new HashSet<string>();
    public int Limite = 10; // % do processador inteiro
    public int Quantos
    {
        get {
            return mexidos.Count;
        }
    }
    public int Presos
    {
        get {
            return mexidos.Values.Count(x => x.Afin != 0);
        }
    }
    public bool Ativo
    {
        get {
            return ativo;
        }
    }
    public Turbo(Action<string> l, string a = null)
    {
        log = l;
        arq = a;
    }
    public static bool EhFundo(string nome)
    {
        return fundo.Contains(nome);
    }
    public static bool PodeTocar(string jogo)
    {
        return !intocaveis.Contains(jogo) &&
               !System.Text.RegularExpressions.Regex.IsMatch(
                   jogo ?? "", @"battleye|beservice|bedaisy|_be$|anticheat",
                   System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }
    // Um quarto dos nucleos, os ultimos: o jogo costuma usar mais os primeiros, e em Intel novo os ultimos
    // sao os economicos. 0 = PC pequeno demais para dividir.
    public static long Canto(int n)
    {
        if (n < 8 || n > 62)
            return 0;
        int q = n / 4;
        q -= q % 2;
        return ((1L << q) - 1) << (n - q);
    }
    // Loja nunca entra: o jogo aberto por ela herdaria o limite.
    public static bool PodeSegurar(string nome, string c)
    {
        return c != null && !livres.Contains(nome) && !Espaco.Protegido(nome, c);
    }

    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);

    // Chamado a cada segundo, na linha principal (o aviso de tela acesa vale por linha de execucao).
    public void Passo(bool jogando, IEnumerable<Jogo> abertos, Dictionary<uint, string> foto)
    {
        if (jogando)
        {
            if (!ativo)
            {
                ativo = true;
                passo = 0;
                ligou = DateTime.Now;
                antes = null;
                pesados = null;
                contados.Clear();
            }
            bool jogo = abertos.Any();
            if (jogo != acesa)
            {
                acesa = jogo;
                SetThreadExecutionState(jogo ? 0x80000000 | 1 | 2 : 0x80000000);
            } // no modo console sem jogo, o PC ainda pode descansar
            if (passo++ % 15 == 0)
            {
                Baixar(foto);
                Subir(abertos, foto);
                if (passo == 1)
                    log("Turbo ligado: " + mexidos.Count + " programas de fundo cederam a vez");
            }
            if (passo % 3 == 0)
                Soltar(OutraTela.Agora());
            if (passo % 5 == 1)
                Medir();
            var p = pesados;
            if (p != null)
            {
                pesados = null;
                Segurar(p, foto, abertos);
            }
        }
        else if (ativo)
            Parar();
    }
    public void Parar()
    {
        if (!ativo)
            return;
        ativo = acesa = false;
        SetThreadExecutionState(0x80000000);
        Filhos();
        int n = 0, a = 0;
        foreach (var m in mexidos)
            Com(m.Key, p =>
                       {
                           if (Math.Abs((p.StartTime - m.Value.Ini).TotalSeconds) > 1)
                               return;
                           if (m.Value.Prio && p.PriorityClass == ProcessPriorityClass.BelowNormal)
                           {
                               p.PriorityClass = ProcessPriorityClass.Normal;
                               n++;
                           }
                           if (m.Value.Afin != 0)
                           {
                               p.ProcessorAffinity = (IntPtr)m.Value.Afin;
                               a++;
                           }
                       });
        mexidos.Clear();
        Anotar();
        log("Turbo desligado: " + n + " programas voltaram ao normal" +
            (a > 0 ? ", " + a + " voltaram a usar o processador inteiro" : ""));
    }
    // Quem nasceu durante o jogo de um programa mexido herdou a vez baixa e o canto: entra na lista para
    // voltar tambem.
    void Filhos()
    {
        var pais = Vigia.Pais();
        long canto = Canto(Environment.ProcessorCount), tudo = Todos();
        bool mais = true;
        while (mais)
        {
            mais = false;
            foreach (var x in pais)
            {
                Mexido pai;
                int id = (int)x.Key;
                if (mexidos.ContainsKey(id) || !mexidos.TryGetValue((int)x.Value, out pai))
                    continue;
                Com(id, p =>
                        {
                            if (p.StartTime < ligou || p.StartTime < pai.Ini)
                                return;
                            bool b = p.PriorityClass == ProcessPriorityClass.BelowNormal,
                                 c = pai.Afin != 0 && canto != 0 && (long)p.ProcessorAffinity == canto;
                            if (!b && !c)
                                return;
                            mexidos[id] = new Mexido { Nome = p.ProcessName, Ini = p.StartTime, Prio = b,
                                                       Afin = c ? tudo : 0 };
                            mais = true;
                        });
                if (mais)
                    break;
            }
        }
    }
    static long Todos()
    {
        using (var p = Process.GetCurrentProcess()) return (long)p.ProcessorAffinity;
    }
    // O app pode ser encerrado no meio do jogo: a anotacao permite devolver tudo na proxima vez.
    void Anotar()
    {
        if (arq == null)
            return;
        try
        {
            if (mexidos.Count == 0)
                File.Delete(arq);
            else
                File.WriteAllLines(arq, mexidos
                                            .Select(x => x.Key + "\t" + x.Value.Ini.Ticks + "\t" +
                                                         (x.Value.Prio ? 1 : 0) + "\t" + x.Value.Afin)
                                            .ToArray());
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    public void Retomar()
    {
        try
        {
            if (arq == null || !File.Exists(arq))
                return;
            foreach (var p in File.ReadAllLines(arq).Select(x => x.Split('\t')).Where(x => x.Length == 4))
            {
                int id;
                long t, a;
                if (int.TryParse(p[0], out id) && long.TryParse(p[1], out t) && long.TryParse(p[3], out a))
                    mexidos[id] = new Mexido { Ini = new DateTime(t), Prio = p[2] == "1", Afin = a };
            }
            if (mexidos.Count == 0)
            {
                File.Delete(arq);
                return;
            }
            ligou = File.GetLastWriteTime(arq);
            ativo = true;
            Parar();
        }
        catch (IOException)
        {
        }
    }
    void Baixar(Dictionary<uint, string> foto)
    {
        int n0 = mexidos.Count;
        var vendo = OutraTela.Agora();
        Soltar(vendo);
        foreach (var f in foto.Where(x => fundo.Contains(x.Value) && !vendo.Contains(x.Value)))
        {
            int pid = (int)f.Key;
            if (mexidos.ContainsKey(pid))
                continue;
            string nome = f.Value;
            Com(pid, p =>
                     {
                         if (p.PriorityClass != ProcessPriorityClass.Normal)
                             return;
                         var i = p.StartTime;
                         p.PriorityClass = ProcessPriorityClass.BelowNormal;
                         mexidos[pid] = new Mexido { Nome = nome, Ini = i, Prio = true };
                     });
        }
        if (mexidos.Count != n0)
            Anotar();
    }
    // Passou a aparecer na outra tela: volta ao normal na hora.
    void Soltar(HashSet<string> vendo)
    {
        if (vendo.Count == 0)
            return;
        foreach (var k in mexidos.Where(x => x.Value.Nome != null && vendo.Contains(x.Value.Nome)).ToList())
        {
            var m = k.Value;
            Com(k.Key, p =>
                       {
                           if (Math.Abs((p.StartTime - m.Ini).TotalSeconds) > 1)
                               return;
                           if (m.Prio && p.PriorityClass == ProcessPriorityClass.BelowNormal)
                               p.PriorityClass = ProcessPriorityClass.Normal;
                           if (m.Afin != 0)
                               p.ProcessorAffinity = (IntPtr)m.Afin;
                       });
            mexidos.Remove(k.Key);
        }
        Anotar();
    }
    // Quanto do processador cada programa usou desde a ultima olhada. Fora da linha principal.
    void Medir()
    {
        if (medindo)
            return;
        medindo = true;
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                try
                {
                    var a = Vigia.Tempos(x => x == "Idle");
                    long t = Stopwatch.GetTimestamp();
                    double total = (t - quando) * 1000.0 / Stopwatch.Frequency * Environment.ProcessorCount;
                    if (antes != null && total > 0)
                        pesados =
                            a.Where(x => antes.ContainsKey(x.Key) && antes[x.Key].Key == x.Value.Key)
                                .Select(x => new KeyValuePair<int, int>(
                                            x.Key, (int)(100 * (x.Value.Value - antes[x.Key].Value) / total)))
                                .Where(x => x.Value >= Limite)
                                .ToList();
                    antes = a;
                    quando = t;
                }
                catch (Exception e)
                {
                    log("AVISO: turbo nao mediu o processador: " + e.Message);
                }
                finally
                {
                    medindo = false;
                }
            });
    }
    // Programa pesado de fundo fica com um canto do processador; o resto e do jogo. Se a pessoa for usar ele,
    // solta.
    void Segurar(List<KeyValuePair<int, int>> l, Dictionary<uint, string> foto, IEnumerable<Jogo> abertos)
    {
        long canto = Canto(Environment.ProcessorCount);
        if (canto == 0)
            return;
        uint fr;
        GetWindowThreadProcessId(GetForegroundWindow(), out fr);
        int frente = (int)fr;
        Mexido m;
        bool mudou = false;
        if (mexidos.TryGetValue(frente, out m) && m.Afin != 0)
        {
            Com(frente, p =>
                        {
                            p.ProcessorAffinity = (IntPtr)m.Afin;
                            m.Afin = 0;
                            mudou = true;
                        });
            log("Turbo: " + m.Nome + " esta na frente, soltei");
        }
        foreach (var x in l)
        {
            int pid = x.Key;
            string nome;
            if (pid == frente || !foto.TryGetValue((uint)pid, out nome) ||
                mexidos.TryGetValue(pid, out m) && m.Afin != 0 || OutraTela.Agora().Contains(nome))
                continue;
            var so = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { nome };
            if (abertos.Any(g => Programa.Aberto(g, so)) || !PodeSegurar(nome, Vigia.Caminho((uint)pid)))
                continue;
            Com(pid, p =>
                     {
                         long era = (long)p.ProcessorAffinity;
                         if ((era & canto) == 0)
                             return;
                         if (m == null)
                             m = new Mexido { Nome = nome, Ini = p.StartTime };
                         p.ProcessorAffinity = (IntPtr)(era & canto);
                         m.Afin = era == canto ? Todos() : era;
                         if (p.PriorityClass == ProcessPriorityClass.Normal)
                         {
                             p.PriorityClass = ProcessPriorityClass.BelowNormal;
                             m.Prio = true;
                         }
                         mexidos[pid] = m;
                         mudou = true;
                         if (contados.Add(nome))
                             log("Turbo: " + nome + " usava " + x.Value + "% do processador, agora fica em " +
                                 Environment.ProcessorCount / 4 + " de " + Environment.ProcessorCount +
                                 " linhas");
                     });
            m = null;
        }
        if (mudou)
            Anotar();
    }
    static void Subir(IEnumerable<Jogo> abertos, Dictionary<uint, string> foto)
    {
        foreach (var g in abertos.Where(x => x.Procs.Length > 0 && PodeTocar(x.Nome)))
            foreach (var f in foto)
                if (Programa.Aberto(g, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { f.Value }))
                    Com((int)f.Key, p =>
                                    {
                                        if (p.PriorityClass == ProcessPriorityClass.Normal)
                                            p.PriorityClass = ProcessPriorityClass.AboveNormal;
                                    });
    }
    static void Com(int pid, Action<Process> f)
    { // o programa pode ter fechado ou ser protegido: nesse caso, deixa quieto
        try
        {
            using (var p = Process.GetProcessById(pid)) f(p);
        }
        catch (ArgumentException)
        {
        }
        catch (InvalidOperationException)
        {
        }
        catch (Win32Exception)
        {
        }
        catch (NotSupportedException)
        {
        }
    }

    // Confere com um programa de mentira (ping), sem mexer nos programas do dono.
    public static string[] Testar()
    {
        var o = new List<string>();
        Action<string, bool> ok = (t, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + t);
        fundo.Clear();
        fundo.Add("ping");
        var ini = new ProcessStartInfo("ping.exe", "-n 30 127.0.0.1") { UseShellExecute = false,
                                                                        CreateNoWindow = true };
        using (var a = Process.Start(ini)) using (var b = Process.Start(ini))
        {
            try
            {
                a.PriorityClass = ProcessPriorityClass.Normal;
                b.PriorityClass = ProcessPriorityClass.Idle;
                var foto = new Dictionary<uint, string> { { (uint)a.Id, "ping" },
                                                          { (uint)b.Id, "ping" },
                                                          { 4000000, "ping" } };
                var t = new Turbo(x =>
                                  {});
                Func<Process, ProcessPriorityClass> pr = p =>
                {
                    p.Refresh();
                    return p.PriorityClass;
                };
                t.Passo(false, new Jogo[0], foto);
                ok("turbo: sem jogo nao mexe", pr(a) == ProcessPriorityClass.Normal);
                t.Passo(true, new Jogo[0], foto);
                ok("turbo: com jogo, o fundo cede a vez",
                   pr(a) == ProcessPriorityClass.BelowNormal && t.Quantos == 1);
                ok("turbo: quem ja era baixo fica como estava", pr(b) == ProcessPriorityClass.Idle);
                t.Passo(false, new Jogo[0], foto);
                ok("turbo: fechou o jogo, tudo volta",
                   pr(a) == ProcessPriorityClass.Normal && pr(b) == ProcessPriorityClass.Idle && !t.Ativo);
                ok("turbo: anti-trapaca nunca e tocado",
                   !PodeTocar("Overwatch") && !PodeTocar("LeagueOfLegends") && !PodeTocar("Deadlock") &&
                       !PodeTocar("Helldivers2") && PodeTocar("Cyberpunk2077"));
            }
            finally
            {
                a.Kill();
                b.Kill();
            }
        }
        ok("turbo: divide o processador",
           Canto(16) == 0xF000 && Canto(8) == 0xC0 && Canto(12) == 0xC00 && Canto(4) == 0 && Canto(64) == 0);
        const string pr0 = @"C:\x\a.exe";
        ok("turbo: voz, lojas, jogos e Windows nunca ficam presos",
           !PodeSegurar("Discord", pr0) && !PodeSegurar("steam", pr0) &&
               !PodeSegurar("j", @"D:\steamapps\common\J\j.exe") && !PodeSegurar("x", null) &&
               !PodeSegurar("svchost", Environment.SystemDirectory + "\\svchost.exe") &&
               !PodeSegurar("vgc", pr0) && PodeSegurar("ffmpeg", pr0));
        return o.ToArray();
    }
    // Trabalho pesado de mentira, como um video sendo exportado, contra um jogo de mentira. Mede com e sem o
    // turbo.
    public static void Peso()
    {
        using (var p = Process.GetCurrentProcess())
        {
            if (p.ProcessName == "telapeso")
                Process.Start(new ProcessStartInfo(
                    System.Windows.Forms.Application.ExecutablePath.Replace("telapeso", "telafilho"),
                    "--peso") { UseShellExecute = false });
        }
        for (int i = 0; i < Environment.ProcessorCount; i++)
            new Thread(() =>
                       {
                           double x = 1;
                           while (true)
                               x = Math.Sqrt(x + 1);
                       }) { IsBackground = true }
                .Start();
        Thread.Sleep(45000);
    }
    static double[] Quadros(int n, int fios, int conta)
    { // cada quadro divide a conta entre os fios e espera o ultimo
        var t = new List<double>();
        var b = new Barrier(fios + 1);
        bool fim = false;
        for (int k = 0; k < fios; k++)
            new Thread(() =>
                       {
                           while (true)
                           {
                               b.SignalAndWait();
                               if (fim)
                                   return;
                               double x = 1;
                               for (int i = 0; i < conta; i++)
                                   x = Math.Sqrt(x + i);
                               b.SignalAndWait();
                               if (x < 0)
                                   return;
                           }
                       }) { IsBackground = true }
                .Start();
        for (int q = 0; q < n; q++)
        {
            var w = Stopwatch.StartNew();
            b.SignalAndWait();
            b.SignalAndWait();
            double ms = w.Elapsed.TotalMilliseconds;
            if (q >= 10)
                t.Add(ms);
            Thread.Sleep(2);
        }
        fim = true;
        b.SignalAndWait();
        t.Sort();
        return new[] { t.Average(), t[t.Count * 99 / 100] };
    }
    public static string[] TestarPeso(string pasta)
    {
        var o = new List<string>();
        Action<string, bool> ok = (t, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + t);
        if (Canto(Environment.ProcessorCount) == 0)
        {
            o.Add("processador pequeno: sem divisao");
            return o.ToArray();
        }
        var d = Path.Combine(pasta, "peso");
        Directory.CreateDirectory(d);
        foreach (var n in new[] { "telapeso", "telafilho" })
            File.Copy(System.Windows.Forms.Application.ExecutablePath, Path.Combine(d, n + ".exe"), true);
        var w = Stopwatch.StartNew();
        Quadros(12, 1, 1000000);
        w.Restart();
        double z = 1;
        for (int i = 0; i < 20000000; i++)
            z = Math.Sqrt(z + i);
        int conta = (int)(20000000 * 5 / w.Elapsed.TotalMilliseconds);
        if (z < 0)
            conta++;
        int fios = Math.Max(4, Environment.ProcessorCount / 2); // uns 5 ms por fio
        var foto0 = Vigia.Foto();
        var livre = Quadros(260, fios, conta);
        var arq = Path.Combine(pasta, "turbo_teste.txt");
        var logs = new List<string>();
        fundo.Clear();
        Func<Turbo> novo = () => new Turbo(x =>
                                           { lock (logs) logs.Add(x); },
                                           arq) { Limite = 8 };
        Func<string, Process> acha = n => Process.GetProcessesByName(n).FirstOrDefault();
        Func<string, string> est = n =>
        {
            using (var p = acha(n)) return p == null
                ? "sumiu"
                : p.PriorityClass + " " + ((long)p.ProcessorAffinity).ToString("X");
        };
        string normal = "Normal " + Todos().ToString("X"),
               preso = "BelowNormal " + Canto(Environment.ProcessorCount).ToString("X");
        Func<Dictionary<uint, string>> meus = () =>
            Vigia.Foto()
                .Where(x => x.Value.StartsWith("tela") && x.Value != "TelaJogos")
                .ToDictionary(x => x.Key, x => x.Value);
        using (var pai = Process.Start(
                   new ProcessStartInfo(Path.Combine(d, "telapeso.exe"), "--peso") { UseShellExecute = false,
                                                                                     CreateNoWindow = true }))
        try
        {
            Thread.Sleep(1200);
            var ruim = Quadros(200, fios, conta);
            var t = novo();
            for (int i = 0; i < 80 && t.Presos < 2; i++)
            {
                t.Passo(true, new Jogo[0], meus());
                Thread.Sleep(150);
            }
            ok("turbo: acha e segura programa pesado fora da lista",
               est("telapeso") == preso && est("telafilho") == preso);
            var bom = Quadros(200, fios, conta);
            o.Add(string.Format("quadro sozinho {0:0.0} ms (1% piores {1:0.0}) | com programa pesado " +
                                "{2:0.0} ({3:0.0}) | com turbo {4:0.0} ({5:0.0})",
                                livre[0], livre[1], ruim[0], ruim[1], bom[0], bom[1]));
            ok("turbo: o jogo fica mais liso com programa pesado aberto",
               bom[1] < ruim[1] * 0.9 && bom[0] < ruim[0]);
            using (var f = acha("telafilho")) f.Kill();
            Thread.Sleep(300); // filho novo, nascido durante o jogo, herda o canto
            ok("turbo: anotou para o caso de o app cair", File.Exists(arq));
            t.Passo(false, new Jogo[0], meus());
            ok("turbo: fechou o jogo, devolve o processador inteiro",
               est("telapeso") == normal && !File.Exists(arq));
            t = novo();
            for (int i = 0; i < 80 && t.Presos < 1; i++)
            {
                t.Passo(true, new Jogo[0], meus());
                Thread.Sleep(150);
            }
            var t2 = novo();
            t2.Retomar();
            ok("turbo: app caiu no meio do jogo, conserta ao abrir",
               est("telapeso") == normal && !File.Exists(arq));
        }
        finally
        {
            foreach (var n in new[] { "telapeso", "telafilho" })
                foreach (var p in Process.GetProcessesByName(n))
                    using (p)
                    {
                        p.Kill();
                        p.WaitForExit(3000);
                    }
        }
        // filho que nasce durante o jogo, pai preso
        using (var c = Process.Start(new ProcessStartInfo(
                   "cmd.exe",
                   "/c ping -n 4 127.0.0.1 >nul & ping -n 20 127.0.0.1 >nul") { UseShellExecute = false,
                                                                                CreateNoWindow = true }))
        try
        {
            fundo.Add("cmd");
            var t = novo();
            t.Passo(true, new Jogo[0], new Dictionary<uint, string> { { (uint)c.Id, "cmd" } });
            Thread.Sleep(4200);
            int filho =
                (int)Vigia.Pais()
                    .Where(x => x.Value == c.Id)
                    .Select(x => x.Key)
                    .LastOrDefault(x =>
                                   {
                                       try
                                       {
                                           using (var p = Process.GetProcessById(
                                                      (int)x)) return p.ProcessName.ToLower() == "ping";
                                       }
                                       catch (ArgumentException)
                                       {
                                           return false;
                                       }
                                   });
            using (var p = Process.GetProcessById(filho))
            {
                var a = p.PriorityClass;
                t.Passo(false, new Jogo[0], new Dictionary<uint, string>());
                p.Refresh();
                ok("turbo: filho nascido durante o jogo tambem volta ao normal",
                   a == ProcessPriorityClass.BelowNormal && p.PriorityClass == ProcessPriorityClass.Normal);
                p.Kill();
            }
        }
        finally
        {
            if (!c.HasExited)
                c.Kill();
        }
        o.AddRange(logs.Where(x => x.Contains("usava") || x.StartsWith("AVISO")).Distinct());
        return o.ToArray();
    }
}
