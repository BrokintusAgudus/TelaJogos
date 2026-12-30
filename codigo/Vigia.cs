// Lista leve de programas abertos, jogos da Steam fora da lista e programas que roubam processador do jogo.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

static class Vigia
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct PE
    {
        public uint tam, uso, pid;
        public IntPtr heap;
        public uint mod, linhas, pai;
        public int pri;
        public uint flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string exe;
    }
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern IntPtr CreateToolhelp32Snapshot(uint f, uint p);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool Process32FirstW(IntPtr h, ref PE e);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool Process32NextW(IntPtr h, ref PE e);
    [DllImport("kernel32.dll")]
    static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")]
    static extern IntPtr OpenProcess(uint a, bool i, uint p);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern bool QueryFullProcessImageNameW(IntPtr h, uint f, StringBuilder s, ref int n);

    [StructLayout(LayoutKind.Sequential)]
    struct IOC
    {
        public ulong ro, wo, oo, r, w, o;
    }
    [DllImport("kernel32.dll")]
    static extern bool GetProcessIoCounters(IntPtr h, out IOC c);
    // Quanto um programa ja gravou no disco desde que abriu. -1 = nao deu para saber.
    public static long Gravou(uint pid)
    {
        var h = OpenProcess(0x1000, false, pid);
        if (h == IntPtr.Zero)
            return -1;
        try
        {
            IOC c;
            return GetProcessIoCounters(h, out c) ? (long)c.w : -1;
        }
        finally
        {
            CloseHandle(h);
        }
    }
    [DllImport("kernel32.dll", EntryPoint = "K32EnumProcesses")]
    static extern bool EnumProcesses([Out] uint[] p, int bytes, out int usados);
    static uint[] numeros;
    static Dictionary<uint, string> ultima;
    static readonly object trava = new object();
    // Numero do processo -> nome sem .exe. So refaz a lista quando algum programa abriu ou fechou.
    public static Dictionary<uint, string> Foto()
    {
        lock (trava)
        {
            var b = new uint[4096];
            int u;
            uint[] agora = null;
            if (EnumProcesses(b, b.Length * 4, out u) && u < b.Length * 4)
            {
                agora = b.Take(u / 4).OrderBy(x => x).ToArray();
                if (ultima != null && numeros != null && agora.SequenceEqual(numeros))
                    return ultima;
            }
            ultima = (agora != null && ultima != null ? SoNovos(agora) : null) ?? Listar();
            numeros = agora;
            return ultima;
        }
    }
    // Aproveita a lista anterior e pergunta o nome so dos programas novos. null = algum nao deixou ver o
    // nome.
    static Dictionary<uint, string> SoNovos(uint[] agora)
    {
        var r = new Dictionary<uint, string>();
        foreach (var p in agora)
        {
            string x;
            if (!ultima.TryGetValue(p, out x))
            {
                x = Caminho(p);
                if (x == null)
                    return null;
                x = Path.GetFileName(x);
                if (x.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    x = x.Substring(0, x.Length - 4);
            }
            r[p] = x;
        }
        return r;
    }
    static Dictionary<uint, string> Listar()
    {
        var r = new Dictionary<uint, string>();
        var h = CreateToolhelp32Snapshot(2, 0);
        if (h == new IntPtr(-1))
            throw new InvalidOperationException("nao consegui listar os programas");
        try
        {
            var e = new PE();
            e.tam = (uint)Marshal.SizeOf(typeof(PE));
            for (bool ok = Process32FirstW(h, ref e); ok; ok = Process32NextW(h, ref e))
                r[e.pid] = e.exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                               ? e.exe.Substring(0, e.exe.Length - 4)
                               : e.exe;
        }
        finally
        {
            CloseHandle(h);
        }
        return r;
    }

    // Programa -> quem abriu ele.
    public static Dictionary<uint, uint> Pais()
    {
        var r = new Dictionary<uint, uint>();
        var h = CreateToolhelp32Snapshot(2, 0);
        if (h == new IntPtr(-1))
            return r;
        try
        {
            var e = new PE();
            e.tam = (uint)Marshal.SizeOf(typeof(PE));
            for (bool ok = Process32FirstW(h, ref e); ok; ok = Process32NextW(h, ref e))
                r[e.pid] = e.pai;
        }
        finally
        {
            CloseHandle(h);
        }
        return r;
    }

    // Ferramentas que ficam na pasta da Steam mas nao sao jogos, e os jogos que ja estao na lista do app.
    static readonly HashSet<string> fora = new HashSet<string>(
        StringComparer.OrdinalIgnoreCase) { "Steamworks Shared", "DSX",
                                            "Lossless Scaling",  "SteamVR",
                                            "wallpaper_engine",  "Soundpad",
                                            "Borderless Gaming", "No Man's Sky",
                                            "Helldivers 2",      "Cyberpunk 2077",
                                            "Deadlock",          "RESIDENT EVIL requiem BIOHAZARD requiem" };
    public static bool EhJogo(string pasta)
    {
        return !fora.Contains(pasta) && !pasta.StartsWith("Proton", StringComparison.OrdinalIgnoreCase);
    }
    // Pasta do jogo a partir do caminho do programa; null = nao e jogo da Steam fora da lista.
    public static string PastaDe(string caminho)
    {
        var m = Regex.Match(caminho ?? "", @"\\steamapps\\common\\([^\\]+)\\(?:.*\\)?([^\\]+)$",
                            RegexOptions.IgnoreCase);
        if (!m.Success || !EhJogo(m.Groups[1].Value) ||
            Regex.IsMatch(m.Groups[2].Value,
                          @"crash|report|redist|setup|unins|anticheat|battleye|beservice|bedaisy|_be\.exe$",
                          RegexOptions.IgnoreCase))
            return null;
        return m.Groups[1].Value;
    }
    public static string DeQuem(string c)
    {
        return PastaDe(c) ??
               (c == null || c.IndexOf(@"\steamapps\common\", StringComparison.OrdinalIgnoreCase) >= 0
                    ? null
                    : Lojas.De(c, Lojas.Listar()));
    }
    static Dictionary<uint, KeyValuePair<string, string>> vistos =
        new Dictionary<uint, KeyValuePair<string, string>>(); // pid -> nome, pasta do jogo
    // Jogos da Steam abertos que nao estao na lista. So olha o caminho de cada programa uma vez.
    public static HashSet<string> Outros(Dictionary<uint, string> foto)
    {
        var novo = new Dictionary<uint, KeyValuePair<string, string>>();
        foreach (var p in foto)
        {
            KeyValuePair<string, string> v;
            if (!vistos.TryGetValue(p.Key, out v) || v.Key != p.Value)
                v = new KeyValuePair<string, string>(p.Value, DeQuem(Caminho(p.Key)));
            novo[p.Key] = v;
        }
        vistos = novo;
        return new HashSet<string>(novo.Values.Where(v => v.Value != null).Select(v => v.Value));
    }
    public static string Caminho(uint pid)
    {
        var h = OpenProcess(0x1000, false, pid);
        if (h == IntPtr.Zero)
            return null;
        try
        {
            var s = new StringBuilder(1024);
            int n = s.Capacity;
            return QueryFullProcessImageNameW(h, 0, s, ref n) ? s.ToString() : null;
        }
        finally
        {
            CloseHandle(h);
        }
    }

    // Mede por alguns segundos quanto do processador cada programa usa, sem contar os ignorados. Roda em
    // segundo plano.
    public static KeyValuePair<string, int> MaisPesado(int ms, Func<string, bool> ignorar)
    {
        var a = Tempos(ignorar);
        var w = Stopwatch.StartNew();
        Thread.Sleep(ms);
        var b = Tempos(ignorar);
        double total = w.Elapsed.TotalMilliseconds * Environment.ProcessorCount;
        var g =
            b.Where(x => a.ContainsKey(x.Key))
                .GroupBy(x => x.Value.Key)
                .Select(x => new KeyValuePair<string, int>(
                            x.Key, (int)Math.Round(100 * x.Sum(y => y.Value.Value - a[y.Key].Value) / total)))
                .OrderByDescending(x => x.Value);
        return g.FirstOrDefault();
    }
    public static Dictionary<int, KeyValuePair<string, double>> Tempos(Func<string, bool> ignorar)
    {
        var r = new Dictionary<int, KeyValuePair<string, double>>();
        foreach (var p in Process.GetProcesses())
            using (p)
            {
                try
                {
                    if (p.Id > 4 && !ignorar(p.ProcessName))
                        r[p.Id] = new KeyValuePair<string, double>(p.ProcessName,
                                                                   p.TotalProcessorTime.TotalMilliseconds);
                }
                catch (System.ComponentModel.Win32Exception)
                {
                }
                catch (InvalidOperationException)
                {
                }
            }
        return r;
    }
    // Programas de um jogo da Steam aberto (para nao medir o proprio jogo).
    public static HashSet<string> NomesDosOutros()
    {
        return new HashSet<string>(vistos.Values.Where(v => v.Value != null).Select(v => v.Key),
                                   StringComparer.OrdinalIgnoreCase);
    }
}
