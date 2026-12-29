// Troca da tela ativa (o mesmo que o Win+P faz) e leitura da placa de video.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

static class Troca
{
    [StructLayout(LayoutKind.Sequential)]
    struct LUID
    {
        public uint lo;
        public int hi;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct SRC
    {
        public LUID ad;
        public uint id, modo, st;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct TGT
    {
        public LUID ad;
        public uint id, modo, tec, rot, esc, hzN, hzD, scan;
        public int disp;
        public uint st;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct PATH
    {
        public SRC s;
        public TGT t;
        public uint flags;
    }
    [StructLayout(LayoutKind.Explicit, Size = 64)]
    struct MODE
    {
        [FieldOffset(0)]
        public uint tipo;
        [FieldOffset(4)]
        public uint id;
        [FieldOffset(8)]
        public LUID ad;
        [FieldOffset(16)]
        public ulong a;
        [FieldOffset(24)]
        public ulong b;
        [FieldOffset(32)]
        public ulong c;
        [FieldOffset(40)]
        public ulong d;
        [FieldOffset(48)]
        public ulong e;
        [FieldOffset(56)]
        public ulong f;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct NOME
    {
        public uint tipo, tam;
        public LUID ad;
        public uint id;
        public uint flags, tec;
        public ushort fab, prod;
        public uint inst;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string amigavel;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string caminho;
    }
    [DllImport("user32.dll")]
    static extern int GetDisplayConfigBufferSizes(uint f, out uint p, out uint m);
    [DllImport("user32.dll")]
    static extern int QueryDisplayConfig(uint f, ref uint np, [In, Out] PATH[] p, ref uint nm,
                                         [In, Out] MODE[] m, IntPtr z);
    [DllImport("user32.dll")]
    static extern int SetDisplayConfig(uint np, [In] PATH[] p, uint nm, [In] MODE[] m, uint f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int DisplayConfigGetDeviceInfo(ref NOME n);
    const uint VALIDAR = 0x40, APLICAR = 0x80, SALVA = 0x10, DADA = 0x20, AJUSTAR = 0x400;

    static bool Ler(uint f, out PATH[] p, out MODE[] m)
    {
        p = null;
        m = null;
        for (int t = 0; t < 3; t++)
        {
            uint a, b;
            if (GetDisplayConfigBufferSizes(f, out a, out b) != 0)
                return false;
            p = new PATH[a];
            m = new MODE[b];
            int r = QueryDisplayConfig(f, ref a, p, ref b, m, IntPtr.Zero);
            if (r == 0)
            {
                Array.Resize(ref p, (int)a);
                Array.Resize(ref m, (int)b);
                return true;
            }
            if (r != 122)
                return false;
        }
        return false;
    }
    static string Id(PATH p)
    {
        var n = new NOME { tipo = 2, tam = (uint)Marshal.SizeOf(typeof(NOME)), ad = p.t.ad, id = p.t.id };
        return DisplayConfigGetDeviceInfo(ref n) == 0 ? n.caminho ?? "" : "";
    }
    // Nome que o monitor informa (o mesmo que o Windows da para a saida de som dele).
    public static string Monitor(string tela)
    {
        PATH[] p;
        MODE[] m;
        if (!Ler(2, out p, out m))
            return null;
        foreach (var x in p)
            if (Id(x).Contains("#" + tela + "#"))
            {
                var n =
                    new NOME { tipo = 2, tam = (uint)Marshal.SizeOf(typeof(NOME)), ad = x.t.ad, id = x.t.id };
                return DisplayConfigGetDeviceInfo(ref n) == 0 ? n.amigavel : null;
            }
        return null;
    }
    public static HashSet<string> Conectadas()
    {
        var h = new HashSet<string>();
        PATH[] p;
        MODE[] m;
        if (Ler(1, out p, out m))
            foreach (var x in p.Where(x => x.t.disp != 0).GroupBy(x => x.t.id).Select(g => g.First()))
            {
                var s = Id(x).Split('#');
                if (s.Length > 1)
                    h.Add(s[1]);
            }
        return h;
    }

    // A tela principal e a que fica no ponto 0,0. Anda todas juntas para a escolhida cair ali.
    static MODE[] Principal(MODE[] m, uint qual)
    {
        if (qual >= m.Length || m[qual].tipo != 1)
            return null;
        int x = (int)(m[qual].b >> 32), y = (int)(uint)m[qual].c;
        var n = (MODE[])m.Clone();
        for (int i = 0; i < n.Length; i++)
            if (n[i].tipo == 1)
            {
                int a = (int)(n[i].b >> 32) - x, b = (int)(uint)n[i].c - y;
                n[i].b = (n[i].b & 0xffffffffUL) | (ulong)(uint)a << 32;
                n[i].c = (n[i].c & 0xffffffff00000000UL) | (uint)b;
            }
        return n;
    }
    public static IEnumerable<string> Testar()
    {
        var m = new[] { new MODE { tipo = 1, b = 21 }, new MODE { tipo = 2, b = 99 },
                        new MODE { tipo = 1, b = 21 | (ulong)1920 << 32, c = unchecked((uint)-540) } };
        var n = Principal(m, 2);
        yield return (n != null && (int)(n[2].b >> 32) == 0 && (int)(uint)n[2].c == 0 &&
                              (int)(n[0].b >> 32) == -1920 && (int)(uint)n[0].c == 540 &&
                              (uint)n[0].b == 21 && n[1].b == 99 && Principal(m, 1) == null &&
                              Marshal.SizeOf(typeof(MODE)) == 64
                          ? "PASSOU  "
                          : "FALHOU  ") +
            "duas telas ligadas: so muda a principal, as duas continuam";
    }

    public static bool So; // a pessoa quer uma tela por vez
    public static int Ligadas()
    {
        PATH[] p;
        MODE[] m;
        return Ler(2, out p, out m) ? p.Length : 0;
    }
    // Liga todas as telas lado a lado, como o Win+P faz, com a escolhida sendo a principal.
    public static bool Juntar(string tela)
    {
        if (SetDisplayConfig(0, null, 0, null, 0x4 | APLICAR) != 0)
            return false;
        Thread.Sleep(1200);
        if (Tela.Atual() != tela)
            Ir(tela, false);
        return true;
    }
    // Devolve uma acao que desfaz a troca, ou null se nao deu. Com soValidar o Windows so confere, sem mudar
    // nada.
    public static Func<bool> Ir(string tela, bool soValidar)
    {
        PATH[] antes, todos;
        MODE[] ma, mt;
        if (!Ler(2, out antes, out ma) || antes.Length == 0 || !Ler(1, out todos, out mt))
            return null;
        var c = todos.Where(x => x.t.disp != 0 && Id(x).Contains("#" + tela + "#"))
                    .OrderBy(x => x.s.id == antes[0].s.id ? 0 : 1)
                    .ToArray();
        if (c.Length == 0)
            return null;
        if (!So && antes.Length > 1 && antes.Select(x => x.s.id).Distinct().Count() == antes.Length)
        { // a pessoa usa as duas ao mesmo tempo: so muda qual e a principal
            var dona = antes.FirstOrDefault(x => Id(x).Contains("#" + tela + "#"));
            if (dona.flags != 0)
            {
                var novo = Principal(ma, dona.s.modo);
                if (novo != null &&
                    SetDisplayConfig((uint)antes.Length, antes, (uint)novo.Length, novo,
                                     DADA | AJUSTAR | VALIDAR) == 0 &&
                    (soValidar || SetDisplayConfig((uint)antes.Length, antes, (uint)novo.Length, novo,
                                                   DADA | AJUSTAR | APLICAR) == 0))
                    return () => SetDisplayConfig((uint)antes.Length, antes, (uint)ma.Length, ma,
                                                  DADA | AJUSTAR | (soValidar ? VALIDAR : APLICAR)) == 0;
            }
        }
        var q = c[0];
        q.flags = 1;
        q.s.modo = q.t.modo = 0xffffffff;
        var um = new[] { q };
        foreach (var f in new[] { SALVA, DADA | AJUSTAR })
        {
            if (SetDisplayConfig(1, um, 0, null, f | VALIDAR) != 0)
                continue;
            if (soValidar || SetDisplayConfig(1, um, 0, null, f | APLICAR) == 0)
                return () => SetDisplayConfig((uint)antes.Length, antes, (uint)ma.Length, ma,
                                              DADA | AJUSTAR | (soValidar ? VALIDAR : APLICAR)) == 0;
        }
        return null;
    }
}

static class Placa
{
    public static volatile string Texto = "Placa de vídeo: lendo...";
    public static volatile bool Ruim, Termico; // Termico = a placa esta baixando a velocidade por calor
    public static volatile int Temp, Uso, Mem, MemTotal, Larg, Leitura; // Leitura sobe a cada leitura boa
    static int lendo, seguidas;
    // Biblioteca do proprio driver da NVIDIA: le em menos de um milesimo, sem abrir programa no meio do jogo.
    [StructLayout(LayoutKind.Sequential)]
    struct USO
    {
        public uint placa, mem;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct MEM2
    {
        public uint versao;
        public ulong total, reservada, livre, usada;
    }
    [DllImport("nvml.dll")]
    static extern int nvmlInit_v2();
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetHandleByIndex_v2(uint i, out IntPtr d);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetTemperature(IntPtr d, uint s, out uint t);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetUtilizationRates(IntPtr d, out USO u);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetMemoryInfo_v2(IntPtr d, ref MEM2 m);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetCurrPcieLinkWidth(IntPtr d, out uint l);
    [DllImport("nvml.dll")]
    static extern int nvmlDeviceGetCurrentClocksThrottleReasons(IntPtr d, out ulong r);
    static IntPtr placa;
    static bool semDriver;
    // temperatura, uso, largura, memoria usada e total em MB; null = nao deu
    public static int[] PeloDriver()
    {
        if (semDriver)
            return null;
        try
        {
            if (placa == IntPtr.Zero &&
                (nvmlInit_v2() != 0 || nvmlDeviceGetHandleByIndex_v2(0, out placa) != 0))
            {
                placa = IntPtr.Zero;
                return null;
            }
            uint t, l;
            USO u;
            var m = new MEM2 { versao = (uint)Marshal.SizeOf(typeof(MEM2)) | 2u << 24 };
            ulong r;
            if (nvmlDeviceGetTemperature(placa, 0, out t) != 0 ||
                nvmlDeviceGetUtilizationRates(placa, out u) != 0 ||
                nvmlDeviceGetCurrPcieLinkWidth(placa, out l) != 0 ||
                nvmlDeviceGetMemoryInfo_v2(placa, ref m) != 0)
            {
                placa = IntPtr.Zero;
                return null;
            } // driver reiniciou: abre de novo na proxima
            Termico = nvmlDeviceGetCurrentClocksThrottleReasons(placa, out r) == 0 && (r & 0x60) != 0;
            return new[] { (int)t, (int)u.placa, (int)l, (int)(m.usada >> 20), (int)(m.total >> 20) };
        }
        catch (DllNotFoundException)
        {
            semDriver = true;
        }
        catch (EntryPointNotFoundException)
        {
            semDriver = true;
        }
        return null;
    }
    // Reserva, para driver antigo: o programa nvidia-smi.
    public static int[] PeloPrograma()
    {
        var i = new ProcessStartInfo("nvidia-smi.exe",
                                     "--query-gpu=temperature.gpu,utilization.gpu,pcie.link.width.current," +
                                     "memory.used,memory.total --format=csv,noheader,nounits") {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true
        };
        using (var p = Process.Start(i))
        {
            var v = p.StandardOutput.ReadToEnd()
                        .Trim()
                        .Split(',')
                        .Select(x => (int)Math.Round(double.Parse(
                                    x.Trim(), System.Globalization.CultureInfo.InvariantCulture)))
                        .ToArray();
            p.WaitForExit(5000);
            return v; // a temperatura vem com casas decimais
        }
    }
    // AMD e Intel: contadores do proprio Windows. Sem temperatura nem largura da conexao.
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    static extern uint PdhOpenQueryW(string f, IntPtr u, out IntPtr q);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    static extern uint PdhAddEnglishCounterW(IntPtr q, string c, IntPtr u, out IntPtr h);
    [DllImport("pdh.dll")]
    static extern uint PdhCollectQueryData(IntPtr q);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    static extern uint PdhGetFormattedCounterArrayW(IntPtr h, uint f, ref int tam, ref int n, IntPtr b);
    static IntPtr conta, cUso, cMem;
    static List<KeyValuePair<string, double>> Contar(IntPtr h)
    {
        var r = new List<KeyValuePair<string, double>>();
        int t = 0, n = 0;
        if (PdhGetFormattedCounterArrayW(h, 0x200, ref t, ref n, IntPtr.Zero) != 0x800007D2)
            return r;
        var b = Marshal.AllocHGlobal(t);
        try
        {
            if (PdhGetFormattedCounterArrayW(h, 0x200, ref t, ref n, b) == 0)
                for (int i = 0; i < n; i++)
                    if (Marshal.ReadInt32(b, i * 24 + 8) <= 1)
                        r.Add(new KeyValuePair<string, double>(
                            Marshal.PtrToStringUni(Marshal.ReadIntPtr(b, i * 24)),
                            BitConverter.Int64BitsToDouble(Marshal.ReadInt64(b, i * 24 + 16))));
        }
        finally
        {
            Marshal.FreeHGlobal(b);
        }
        return r;
    }
    public static int[] PeloWindows()
    {
        if (conta == IntPtr.Zero)
        {
            if (PdhOpenQueryW(null, IntPtr.Zero, out conta) != 0 ||
                PdhAddEnglishCounterW(conta, @"\GPU Engine(*)\Utilization Percentage", IntPtr.Zero,
                                      out cUso) != 0 ||
                PdhAddEnglishCounterW(conta, @"\GPU Adapter Memory(*)\Dedicated Usage", IntPtr.Zero,
                                      out cMem) != 0)
                return null;
            PdhCollectQueryData(conta);
            Thread.Sleep(1000);
        }
        if (PdhCollectQueryData(conta) != 0)
            return null;
        var u = Contar(cUso)
                    .Where(x => x.Key.EndsWith("engtype_3D"))
                    .GroupBy(x => x.Key.Substring(x.Key.IndexOf("luid")))
                    .Select(x => x.Sum(y => y.Value))
                    .DefaultIfEmpty(0)
                    .Max();
        var m = Contar(cMem)
                    .Select(x => x.Value)
                    .DefaultIfEmpty(0)
                    .Max(); // soma dos programas, por motor da placa
        return new[] { 0, (int)Math.Min(100, u), 0, (int)(m / 1048576), (int)(Maquina.Atual.VideoGB * 1024) };
    }
    static int[] Reserva()
    {
        try
        {
            return PeloPrograma();
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return PeloWindows();
        }
    }
    // Le em segundo plano. Ruim = 3 leituras seguidas com a placa trabalhando em menos de x8.
    public static void Atualizar()
    {
        if (Interlocked.Exchange(ref lendo, 1) == 1)
            return;
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                try
                {
                    var v = PeloDriver() ?? Reserva();
                    int uso = v[1], larg = v[2];
                    Texto = v[0] == 0 ? string.Format("Placa: uso {0}%   |   memória {1:0.0} GB", uso,
                                                      v[3] / 1024.0)
                                      : string.Format("Placa: {0} °C   |   uso {1}%   |   memória {2:0.0} " +
                                                      "de {3:0.0} GB   |   conexão x{4}{5}",
                                                      v[0], uso, v[3] / 1024.0, v[4] / 1024.0, larg,
                                                      larg >= 8 ? " (ok)" : "");
                    Temp = v[0];
                    Uso = uso;
                    Mem = v[3];
                    MemTotal = v[4];
                    Larg = larg;
                    Leitura++;
                    seguidas = larg > 0 && uso >= 30 && larg < 8 ? seguidas + 1 : 0;
                    Ruim = seguidas >= 3;
                }
                catch (Exception)
                {
                    Texto = "Placa de vídeo: não consegui ler";
                }
                finally
                {
                    Interlocked.Exchange(ref lendo, 0);
                }
            });
    }
    public static string[] Testar()
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
        PeloDriver();
        var w = Stopwatch.StartNew();
        var a = PeloDriver();
        double ta = w.Elapsed.TotalMilliseconds;
        w.Restart();
        var b2 = PeloPrograma();
        double tb = w.Elapsed.TotalMilliseconds;
        ok("placa: le direto do driver", a != null);
        if (a != null)
            ok("placa: driver e programa concordam",
               Math.Abs(a[0] - b2[0]) <= 4 && a[2] == b2[2] && Math.Abs(a[3] - b2[3]) < 400 && a[4] == b2[4]);
        var c = PeloWindows();
        ok("placa: contador do Windows (AMD e Intel)",
           c != null && c[1] >= 0 && c[1] <= 100 && a != null && Math.Abs(c[3] - a[3]) < 1200);
        if (c != null)
            o.Add("windows: uso " + c[1] + "%, memoria " + c[3] + " MB");
        o.Add(string.Format("driver: {0} em {1:0.00} ms | programa: {2} em {3:0} ms",
                            a == null ? "-" : string.Join(",", a), ta, string.Join(",", b2), tb));
        return o.ToArray();
    }
}
