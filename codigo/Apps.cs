// Aplicativos dentro do modo console: navegador, Discord e sites, sem passar pela area de trabalho.
// A janela de verdade do programa fica encaixada embaixo de uma barra nossa, entao os logins da pessoa valem
// e a chamada do Discord nao cai. O controle vira mouse e teclado so enquanto um aplicativo esta na tela.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using IOPath = System.IO.Path;

// Mouse e teclado simulados, com uma marca nossa. A Steam tambem transforma o controle em mouse: enquanto o
// controle esta em uso, o que ela manda e barrado.
static class Rato
{
    [StructLayout(LayoutKind.Sequential)]
    struct MOUSE
    {
        public int dx, dy, dados;
        public uint flags, time;
        public IntPtr extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct TECLADO
    {
        public ushort vk, scan;
        public uint flags, time;
        public IntPtr extra;
    }
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    struct ENTRADA
    {
        [FieldOffset(0)]
        public int tipo;
        [FieldOffset(8)]
        public MOUSE m;
        [FieldOffset(8)]
        public TECLADO k;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct GM
    {
        public int x, y;
        public uint dados, flags, time;
        public IntPtr extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct GK
    {
        public uint vk, scan, flags, time;
        public IntPtr extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    public struct PT
    {
        public int x, y;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct CUR
    {
        public int tam, flags;
        public IntPtr h;
        public PT p;
    }
    delegate IntPtr Gancho(int c, IntPtr w, IntPtr l);
    [DllImport("user32.dll")]
    static extern uint SendInput(uint n, ENTRADA[] e, int t);
    [DllImport("user32.dll", SetLastError = true)]
    static extern IntPtr SetWindowsHookEx(int id, Gancho f, IntPtr m, uint t);
    [DllImport("user32.dll")]
    static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")]
    static extern IntPtr CallNextHookEx(IntPtr h, int c, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr GetModuleHandle(string n);
    [DllImport("user32.dll")]
    public static extern bool GetCursorPos(out PT p);
    [DllImport("user32.dll")]
    public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")]
    static extern bool GetCursorInfo(ref CUR c);
    [DllImport("user32.dll")]
    static extern IntPtr LoadCursor(IntPtr i, int n);
    static readonly IntPtr MARCA = new IntPtr(0x7E1A);
    static readonly Gancho gm = Mouse, gk = Teclas;
    static IntPtr hm, hk;
    public static Func<bool> EmUso;

    static void Mandar(params ENTRADA[] e)
    {
        SendInput((uint)e.Length, e, Marshal.SizeOf(typeof(ENTRADA)));
    }
    static ENTRADA M(uint f, int d)
    {
        var e = new ENTRADA();
        e.m.flags = f;
        e.m.dados = d;
        e.m.extra = MARCA;
        return e;
    }
    static ENTRADA K(int vk, int scan, uint f)
    {
        var e = new ENTRADA { tipo = 1 };
        e.k.vk = (ushort)vk;
        e.k.scan = (ushort)scan;
        e.k.flags = f;
        e.k.extra = MARCA;
        return e;
    }
    public static void Botao(bool desce, bool direito = false)
    {
        Mandar(M(direito ? (desce ? 8u : 16u) : (desce ? 2u : 4u), 0));
    }
    public static void Meio(bool desce)
    {
        Mandar(M(desce ? 0x20u : 0x40u, 0));
    }
    public static void Mexer(int x, int y)
    {
        var e = M(1, 0);
        e.m.dx = x;
        e.m.dy = y;
        Mandar(e);
    }
    public static void Fisica(int vk, int scan, bool desce)
    {
        Mandar(K(vk, scan, 8 | (vk >= 0x25 && vk <= 0x28 ? 1u : 0u) | (desce ? 0u : 2u)));
    } // jogos leem a posicao da tecla, nao a letra
    public static void Roda(int v)
    {
        Mandar(M(0x800, v));
    }
    static uint Longa(int vk)
    {
        return vk >= 0x21 && vk <= 0x2E || vk >= 0xA6 && vk <= 0xB7 ? 1u : 0u;
    } // setas e teclas de som pedem o sinal de tecla estendida
    public static void Tecla(int vk, params int[] junto)
    {
        Mandar(junto.Select(x => K(x, 0, 0))
                   .Concat(new[] { K(vk, 0, Longa(vk)), K(vk, 0, Longa(vk) | 2) })
                   .Concat(junto.Reverse().Select(x => K(x, 0, 2)))
                   .ToArray());
    }
    [DllImport("user32.dll")]
    static extern uint MapVirtualKey(uint c, uint t);
    // Para dentro de jogos: uns leem a letra, outros a posicao da tecla. Vai com as duas.
    public static void Digitar(int vk, bool shift)
    {
        int p = (int)MapVirtualKey((uint)vk, 0), s = (int)MapVirtualKey(0x10, 0);
        if (shift)
            Mandar(K(0x10, s, 0));
        Mandar(K(vk, p, 0), K(vk, p, 2));
        if (shift)
            Mandar(K(0x10, s, 2));
    }
    public static void Texto(string s)
    {
        foreach (var c in s)
            Mandar(K(0, c, 4), K(0, c, 6));
    }
    // O ponteiro virou o risco de texto: a pessoa clicou em um campo de escrever.
    public static bool EmTexto()
    {
        var c = new CUR { tam = Marshal.SizeOf(typeof(CUR)) };
        return GetCursorInfo(ref c) && c.h != IntPtr.Zero && c.h == LoadCursor(IntPtr.Zero, 32513);
    }

    public static bool Barrar(bool simulada, IntPtr extra, bool uso)
    {
        return simulada && extra != MARCA && uso;
    }
    public static bool Nossa(IntPtr e)
    {
        return e == MARCA;
    }
    static IntPtr Mouse(int c, IntPtr w, IntPtr l)
    {
        if (c == 0)
        {
            var m = (GM)Marshal.PtrToStructure(l, typeof(GM));
            if (Barrar((m.flags & 1) != 0, m.extra, EmUso()))
                return new IntPtr(1);
        }
        return CallNextHookEx(hm, c, w, l);
    }
    static IntPtr Teclas(int c, IntPtr w, IntPtr l)
    {
        if (c == 0)
        {
            var k = (GK)Marshal.PtrToStructure(l, typeof(GK));
            if ((k.flags & 0x80) == 0 && Barrar((k.flags & 0x10) != 0, k.extra, EmUso()))
                return new IntPtr(1);
        }
        return CallNextHookEx(hk, c, w, l);
    } // soltar tecla sempre passa, para nenhuma ficar presa
    public static void Filtro(bool sim)
    {
        if (sim && hm == IntPtr.Zero)
        {
            var m = GetModuleHandle(null);
            hm = SetWindowsHookEx(14, gm, m, 0);
            hk = SetWindowsHookEx(13, gk, m, 0);
        }
        else if (!sim && hm != IntPtr.Zero)
        {
            UnhookWindowsHookEx(hm);
            UnhookWindowsHookEx(hk);
            hm = hk = IntPtr.Zero;
        }
    }
}

// Janelas de outros programas: achar, encaixar na tela e devolver como estavam.
static class Janelas
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RET
    {
        public int l, t, r, b;
    }
    [StructLayout(LayoutKind.Sequential)]
    public struct LUGAR
    {
        public int tam, flags, mostra;
        public Rato.PT min, max;
        public RET normal;
    }
    delegate bool Cada(IntPtr h, IntPtr l);
    [DllImport("user32.dll")]
    static extern bool EnumWindows(Cada f, IntPtr l);
    [DllImport("user32.dll")]
    static extern bool EnumChildWindows(IntPtr h, Cada f, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClassNameW(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetWindowTextW(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]
    public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")]
    public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr h, out RET r);
    [DllImport("user32.dll")]
    public static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")]
    public static extern int SetWindowLong(IntPtr h, int i, int v);
    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr h, int n);
    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int l, int a, uint f);
    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
    [DllImport("user32.dll")]
    static extern bool GetWindowPlacement(IntPtr h, ref LUGAR l);
    [DllImport("user32.dll")]
    static extern bool SetWindowPlacement(IntPtr h, ref LUGAR l);
    [DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);

    public static List<IntPtr> Filhas(IntPtr h)
    {
        var l = new List<IntPtr> { h };
        EnumChildWindows(h,
                         (x, y) =>
                         {
                             l.Add(x);
                             return true;
                         },
                         IntPtr.Zero);
        return l;
    }
    // Roda do mouse entregue direto a janela, no lugar pedido: o ponteiro nao precisa estar la.
    public static void Rolar(IntPtr h, int x, int y, int d)
    {
        IntPtr alvo = h;
        int maior = 0;
        EnumChildWindows(h,
                         (z, l) =>
                         {
                             RET q;
                             if (IsWindowVisible(z) && Classe(z) == "Chrome_RenderWidgetHostHWND" &&
                                 GetWindowRect(z, out q) && x >= q.l && x < q.r && y >= q.t && y < q.b &&
                                 (q.r - q.l) * (q.b - q.t) > maior)
                             {
                                 maior = (q.r - q.l) * (q.b - q.t);
                                 alvo = z;
                             }
                             return true;
                         },
                         IntPtr.Zero);
        while (d != 0)
        {
            int p = Math.Max(-1200, Math.Min(1200, d));
            d -= p;
            PostMessage(alvo, 0x20A, new IntPtr((long)p << 16), new IntPtr((y & 0xFFFF) << 16 | x & 0xFFFF));
        }
    }
    public static string Classe(IntPtr h)
    {
        var s = new StringBuilder(80);
        GetClassNameW(h, s, 80);
        return s.ToString();
    }
    public static string Titulo(IntPtr h)
    {
        var s = new StringBuilder(300);
        GetWindowTextW(h, s, 300);
        return s.ToString();
    }
    public static string Dono(IntPtr h)
    {
        uint p;
        GetWindowThreadProcessId(h, out p);
        try
        {
            using (var x = Process.GetProcessById((int)p)) return x.ProcessName;
        }
        catch (Exception)
        {
            return "";
        }
    }
    public static bool Boa(IntPtr h)
    {
        if (!IsWindowVisible(h) || Classe(h) != "Chrome_WidgetWin_1" || (GetWindowLong(h, -20) & 0x80) != 0 ||
            Titulo(h) == "")
            return false;
        RET r;
        GetWindowRect(h, out r);
        return IsIconic(h) || r.r - r.l >= 420 && r.b - r.t >= 320;
    }
    public static List<IntPtr> De(string exe)
    {
        var l = new List<IntPtr>();
        EnumWindows(
            (h, x) =>
            {
                if (Boa(h) && string.Equals(Dono(h), exe, StringComparison.OrdinalIgnoreCase))
                    l.Add(h);
                return true;
            },
            IntPtr.Zero);
        return l;
    }
    public static bool Aparece(IntPtr h)
    {
        return IsWindow(h) && IsWindowVisible(h);
    }
    // Janelas da Steam, inclusive as pequenas de confirmar.
    public static List<IntPtr> DaSteam()
    {
        var l = new List<IntPtr>();
        EnumWindows(
            (h, x) =>
            {
                RET r;
                if (IsWindowVisible(h) && Classe(h) == "SDL_app" && GetWindowRect(h, out r) &&
                    (IsIconic(h) || r.r - r.l >= 240 && r.b - r.t >= 100))
                {
                    var d = Dono(h);
                    if (d == "steamwebhelper" || d == "steam")
                        l.Add(h);
                }
                return true;
            },
            IntPtr.Zero);
        return l;
    }
    // Janelas de verdade na tela agora: sem as escondidas, as de ferramenta e as que nao pegam foco.
    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
    static extern int Velada(IntPtr h, int a, out int v, int t);
    public static List<IntPtr> Soltas()
    {
        var l = new List<IntPtr>();
        EnumWindows(
            (h, x) =>
            {
                int v, w, a;
                if (!IsWindowVisible(h) || IsIconic(h) || (GetWindowLong(h, -20) & 0x08000080) != 0 ||
                    Velada(h, 14, out v, 4) == 0 && v != 0)
                    return true;
                Medida(h, out w, out a);
                var c = Classe(h);
                if (w >= 300 && a >= 150 && c != "Progman" && c != "WorkerW" && c != "Shell_TrayWnd")
                    l.Add(h);
                return true;
            },
            IntPtr.Zero);
        return l;
    }
    public static List<IntPtr> Todas()
    {
        var l = new List<IntPtr>();
        EnumWindows(
            (h, x) =>
            {
                l.Add(h);
                return true;
            },
            IntPtr.Zero);
        return l;
    }
    public static void Medida(IntPtr h, out int w, out int a)
    {
        RET r;
        GetWindowRect(h, out r);
        w = r.r - r.l;
        a = r.b - r.t;
    }
    public static void NoMeio(IntPtr h, int w, int a)
    {
        int l, b;
        Medida(h, out l, out b);
        SetWindowPos(h, IntPtr.Zero, (w - l) / 2, (a - b) / 2, 0, 0, 0x1 | 0x10);
    }
    public static IntPtr Tampado,
        Acima = new IntPtr(-1); // onde entra o programa: por cima de tudo, ou logo abaixo da tela de
                                // carregamento. Zero = ainda coberto
    public static void Centrar(IntPtr h, int w, int a)
    {
        Lembrar(h, true);
        RET r;
        GetWindowRect(h, out r);
        SetWindowPos(h, Acima, (w - r.r + r.l) / 2, (a - r.b + r.t) / 2, 0, 0, 0x1 | 0x10 | 0x40);
    }
    public static LUGAR Guardar(IntPtr h)
    {
        var l = new LUGAR { tam = Marshal.SizeOf(typeof(LUGAR)) };
        GetWindowPlacement(h, ref l);
        return l;
    }
    // Quem esta preso por cima fica anotado: se este programa cair, o TelaJogos solta a janela.
    static readonly HashSet<long> presos = new HashSet<long>();
    static string ArqPresos
    {
        get {
            return IOPath.Combine(AppDomain.CurrentDomain.BaseDirectory, "por_cima.txt");
        }
    }
    public static void Lembrar(IntPtr h, bool sim)
    {
        if (Mapa.Teste != null || !(sim ? presos.Add(h.ToInt64()) : presos.Remove(h.ToInt64())))
            return;
        try
        {
            if (presos.Count == 0)
                File.Delete(ArqPresos);
            else
                File.WriteAllLines(ArqPresos, new[] { Process.GetCurrentProcess().Id.ToString() }
                                                  .Concat(presos.Select(x => x.ToString()))
                                                  .ToArray());
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    public static int SoltarPerdidos()
    {
        try
        {
            if (!File.Exists(ArqPresos))
                return 0;
            var l = File.ReadAllLines(ArqPresos);
            int id, n = 0;
            long v;
            if (l.Length > 0 && int.TryParse(l[0], out id))
                try
                {
                    using (
                        var p = Process.GetProcessById(
                            id)) if (p.ProcessName.StartsWith("TelaJogos",
                                                              StringComparison.OrdinalIgnoreCase)) return 0;
                }
                catch (ArgumentException)
                {
                }
            foreach (var x in l.Skip(1))
                if (long.TryParse(x, out v) && IsWindow(new IntPtr(v)) &&
                    (GetWindowLong(new IntPtr(v), -20) & 8) != 0)
                {
                    SetWindowPos(new IntPtr(v), new IntPtr(-2), 0, 0, 0, 0, 0x13);
                    n++;
                }
            File.Delete(ArqPresos);
            return n;
        }
        catch (IOException)
        {
            return 0;
        }
        catch (UnauthorizedAccessException)
        {
            return 0;
        }
    }
    public static void Devolver(IntPtr h, LUGAR l)
    {
        Lembrar(h, false);
        if (!IsWindow(h))
            return;
        SetWindowPos(h, new IntPtr(-2), 0, 0, 0, 0, 0x13);
        if (l.mostra == 2)
            l.mostra = 7;
        else if (l.mostra == 1)
            l.mostra = 4;
        SetWindowPlacement(h, ref l);
    }
    public static void Esconder(IntPtr h)
    {
        ShowWindow(h, 7);
    }
    public static void Restaurar(IntPtr h)
    {
        ShowWindow(h, 9);
    }
    public static void Fechar(IntPtr h)
    {
        if (IsWindow(h))
            PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero);
    }
    [DllImport("user32.dll")]
    static extern bool GetClientRect(IntPtr h, out RET r);
    [DllImport("user32.dll")]
    static extern bool ClientToScreen(IntPtr h, ref System.Drawing.Point p);
    [DllImport("user32.dll")]
    static extern IntPtr GetWindow(IntPtr h, uint comando);

    public static bool CobreVideo(System.Drawing.Rectangle area, System.Drawing.Rectangle monitor)
    {
        return area.Width > 0 && area.Height > 0 &&
               Math.Abs(area.Left - monitor.Left) <= 2 && Math.Abs(area.Top - monitor.Top) <= 2 &&
               Math.Abs(area.Right - monitor.Right) <= 2 && Math.Abs(area.Bottom - monitor.Bottom) <= 2;
    }
    public static bool VideoInteiro(IntPtr h)
    {
        RET r;
        var p = new System.Drawing.Point();
        if (IsIconic(h) || !GetClientRect(h, out r) || !ClientToScreen(h, ref p)) return false;
        return CobreVideo(new System.Drawing.Rectangle(p.X, p.Y, r.r, r.b),
                          System.Windows.Forms.Screen.FromHandle(h).Bounds);
    }
    public static void OrdenarBarra(IntPtr app, IntPtr faixa, IntPtr frente)
    {
        if (app == IntPtr.Zero || faixa == IntPtr.Zero || frente != app) return;
        if ((GetWindowLong(faixa, -20) & 8) == 0)
            SetWindowPos(faixa, new IntPtr(-1), 0, 0, 0, 0, 0x13);
        // Só reposicionar se o próprio aplicativo passou à frente da barra.
        var h = faixa;
        for (int i = 0; i < 64 && h != IntPtr.Zero; i++)
        {
            h = GetWindow(h, 3); // GW_HWNDPREV
            if (h != app) continue;
            SetWindowPos(app, faixa, 0, 0, 0, 0, 0x13);
            break;
        }
    }
    // Filme em tela cheia: o programa tira a propria moldura e ocupa a tela toda.
    public static bool Cheia(IntPtr h, int w, int a)
    {
        RET r;
        GetWindowRect(h, out r);
        return (GetWindowLong(h, -16) & 0xC00000) == 0 && r.l == 0 && r.t == 0 && r.r == w && r.b == a;
    }
    // Deixa so o conteudo aparecendo, da barra ate o fim da tela: a moldura do programa fica escondida atras
    // da barra.
    public static int Fundo(IntPtr h)
    {
        RET f;
        GetWindowRect(h, out f);
        int fundo = f.b, maior = 0;
        EnumChildWindows(h,
                         (x, l) =>
                         {
                             if (Classe(x) == "Chrome_RenderWidgetHostHWND" && IsWindowVisible(x))
                             {
                                 RET q;
                                 GetWindowRect(x, out q);
                                 int t = (q.r - q.l) * (q.b - q.t);
                                 if (t > maior)
                                 {
                                     maior = t;
                                     fundo = q.b;
                                 }
                             }
                             return true;
                         },
                         IntPtr.Zero);
        return fundo;
    }
    [DllImport("dwmapi.dll")]
    static extern int DwmGetWindowAttribute(IntPtr h, int a, out RET r, int t);
    [StructLayout(LayoutKind.Sequential)]
    struct MINMAX
    {
        public int a, b, c, d, e, f, minx, miny, maxx, maxy;
    }
    [DllImport("user32.dll")]
    static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, ref MINMAX l, uint f, uint t,
                                            out IntPtr r);
    [DllImport("user32.dll")]
    static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll")]
    static extern IntPtr MonitorFromPoint(long p, uint f);
    [DllImport("shcore.dll")]
    static extern int GetDpiForMonitor(IntPtr m, int t, out uint x, out uint y);
    public static int LarguraMinima(IntPtr h)
    {
        var m = new MINMAX();
        IntPtr r;
        return SendMessageTimeout(h, 0x24, IntPtr.Zero, ref m, 2, 300, out r) == IntPtr.Zero ? 0 : m.minx;
    }
    [DllImport("user32.dll")]
    static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
    // Escala da tela principal e largura em pontos de verdade, mesmo se a tela mudou depois que o Windows
    // entrou.
    public static double EscalaDaTela(out int larg)
    {
        larg = GetSystemMetrics(0);
        IntPtr antes = IntPtr.Zero;
        try
        {
            antes = SetThreadDpiAwarenessContext(new IntPtr(-4));
            uint x, y;
            larg = GetSystemMetrics(0);
            return GetDpiForMonitor(MonitorFromPoint(0, 1), 0, out x, out y) == 0 ? x / 96.0 : 1;
        }
        catch (DllNotFoundException)
        {
            return 1;
        }
        catch (EntryPointNotFoundException)
        {
            return 1;
        }
        finally
        {
            if (antes != IntPtr.Zero)
                SetThreadDpiAwarenessContext(antes);
        }
    }
    static IntPtr ultEncH;
    static int ultX, ultY, ultL, ultA;
    public static void Encaixar(IntPtr h, int w, int a, int barra, int sobe = 0, int x0 = 0)
    {
        if (VideoInteiro(h)) return;
        if (IsIconic(h) || IsZoomed(h))
            ShowWindow(h, 9);
        RET f, c;
        GetWindowRect(h, out f);
        c = f;
        int maior = 0;
        EnumChildWindows(h,
                         (x, l) =>
                         {
                             if (Classe(x) == "Chrome_RenderWidgetHostHWND" && IsWindowVisible(x))
                             {
                                 RET q;
                                 GetWindowRect(x, out q);
                                 int t = (q.r - q.l) * (q.b - q.t);
                                 if (t > maior)
                                 {
                                     maior = t;
                                     c = q;
                                 }
                             }
                             return true;
                         },
                         IntPtr.Zero);
        RET v;
        if (Classe(h) != "Chrome_WidgetWin_1" && DwmGetWindowAttribute(h, 9, out v, 16) == 0)
        {
            c.l = v.l;
            c.r = v.r;
            c.b = v.b;
            if (maior == 0)
                c.t = v.t;
        } // a borda que nao se ve deixava uma fresta do lado
        int e = Folga(c.l - f.l), t0 = Folga(c.t - f.t, 160), d = Folga(f.r - c.r), b = Folga(f.b - c.b);
        int X = x0 - e, Y = barra - t0 - sobe, L = w + e + d, A = a - barra + t0 + b;
        Lembrar(h, true);
        bool perto = Math.Abs(f.l - X) <= 16 && Math.Abs(f.t - Y) <= 16 &&
                     Math.Abs((f.r - f.l) - L) <= 24 && Math.Abs((f.b - f.t) - A) <= 24;
        bool mesmo = ultEncH == h && ultX == X && ultY == Y && ultL == L && ultA == A &&
                     Math.Abs(f.l - X) <= 48 && Math.Abs(f.t - Y) <= 48 &&
                     Math.Abs(f.r - f.l - L) <= 48 && Math.Abs(f.b - f.t - A) <= 48;
        if (!perto && !mesmo)
        {
            ultEncH = h;
            ultX = X;
            ultY = Y;
            ultL = L;
            ultA = A;
            SetWindowPos(h, Acima, X, Y, L, A, 0x10 | 0x40 | 0x400);
        }
        else if (Acima != IntPtr.Zero && (GetWindowLong(h, -20) & 8) == 0)
            SetWindowPos(h, Acima, 0, 0, 0, 0, 0x13);
        else
            return; // ja esta por cima: mexer de novo esconderia o contorno
    }
    public static void Inteira(IntPtr h, int w, int a)
    {
        if (IsIconic(h))
            ShowWindow(h, 9);
        Lembrar(h, true);
        if (Cheia(h, w, a))
            return;
        RET f, v;
        int e = 0, t = 0, d = 0, b = 0;
        if (GetWindowRect(h, out f) && DwmGetWindowAttribute(h, 9, out v, 16) == 0)
        {
            e = Folga(v.l - f.l, 40);
            t = Folga(v.t - f.t, 40);
            d = Folga(f.r - v.r, 40);
            b = Folga(f.b - v.b, 40);
            if (e + d > 0)
            {
                int fio = Math.Max(1, (int)Math.Round(w / 1280.0));
                e += fio;
                d += fio;
                b += fio;
            }
        } // a moldura que nao se ve, e o fio em volta, ficam para fora da tela
        SetWindowPos(h, Acima, -e, -t, w + e + d, a + t + b, 0x10 | 0x40 | 0x400);
    }
    // Um programa da pessoa em tela cheia (jogo, video). A area de trabalho e o proprio app nao contam.
    public static bool TelaTomada()
    {
        var h = GetForegroundWindow();
        if (h == IntPtr.Zero)
            return false;
        var b = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
        if (!Cheia(h, b.Width, b.Height))
            return false;
        var c = Classe(h);
        return c != "Progman" && c != "WorkerW" &&
               !string.Equals(Dono(h), "TelaJogos", StringComparison.OrdinalIgnoreCase);
    }
    // A janelinha "Instalar" da Steam. A principal, grande, nunca serve: prender ela era o vai e volta ao
    // baixar um jogo.
    public static bool Miuda(int l, int a, int tl, int ta, string titulo)
    {
        return titulo != "Steam" && l <= tl * 0.65 && a <= ta * 0.85;
    }
    public static void MostrarSteam()
    {
        foreach (var h in DaSteam())
            if (IsIconic(h))
                ShowWindow(h, 9);
    }
    public static IntPtr Pergunta(ICollection<IntPtr> antes, bool aceitaPrincipal = false)
    {
        int tl = System.Windows.Forms.Screen.PrimaryScreen.Bounds.Width,
            ta = System.Windows.Forms.Screen.PrimaryScreen.Bounds.Height;
        var ds = DaSteam();
        foreach (var h in ds)
        {
            RET r;
            if (!antes.Contains(h) && GetWindowRect(h, out r) &&
                (IsIconic(h) || r.r - r.l <= tl * 0.65 && r.b - r.t <= ta * 0.85))
                return h;
        }
        var fr = GetForegroundWindow();
        foreach (var h in ds)
        {
            RET r;
            var ti = Titulo(h);
            if ((h == fr || ti.StartsWith("Instalar", StringComparison.OrdinalIgnoreCase) ||
                 ti.StartsWith("Install", StringComparison.OrdinalIgnoreCase)) &&
                GetWindowRect(h, out r) && ti != "Steam" &&
                (IsIconic(h) || Miuda(r.r - r.l, r.b - r.t, tl, ta, ti)))
                return h;
        }
        if (aceitaPrincipal)
        {
            var p = ds.FirstOrDefault(h => Titulo(h) == "Steam");
            if (p != IntPtr.Zero)
                return p;
        }
        return IntPtr.Zero;
    }
    public static bool Grande(IntPtr h)
    {
        RET r;
        return GetWindowRect(h, out r) && (IsIconic(h) || r.r - r.l >= 360 && r.b - r.t >= 260);
    }
    [DllImport("user32.dll")]
    static extern IntPtr OpenInputDesktop(uint f, bool i, uint a);
    [DllImport("user32.dll")]
    static extern bool CloseDesktop(IntPtr h);
    // Verdadeiro quando o Windows abriu a tela protegida de permissao (UAC): solta a cortina e espera a
    // pessoa confirmar.
    public static bool NaSegura()
    {
        var h = OpenInputDesktop(0, false, 0x0001);
        if (h == IntPtr.Zero)
            return true;
        CloseDesktop(h);
        return false;
    }
    static int Folga(int v, int max = 24)
    {
        return v < 0 || v > max ? 0 : v;
    }
}

// Faixa sempre por cima que nunca rouba o foco do programa: serve para a barra e para o teclado.
class Faixa : Window
{
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    struct Beiras
    {
        public int E, D, C, B;
    }
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmExtendFrameIntoClientArea(IntPtr h, ref Beiras b);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetLayeredWindowAttributes(IntPtr h, uint cor, byte a, uint f);
    // solta: transparente sem copiar cada quadro da placa de video para a memoria. Por cima de um jogo pesado
    // e o que separa liso de engasgado.
    public static bool PodeSolta
    {
        get {
            return RenderCapability.Tier >> 16 == 2 && !SystemParameters.IsRemoteSession;
        }
    }
    void Soltar(IntPtr h)
    {
        var f = HwndSource.FromHwnd(h);
        f.CompositionTarget.BackgroundColor = Colors.Transparent;
        var b = new Beiras { E = -1, D = -1, C = -1, B = -1 };
        DwmExtendFrameIntoClientArea(h, ref b);
        Janelas.SetWindowLong(h, -20, Janelas.GetWindowLong(h, -20) | 0x80000);
        SetLayeredWindowAttributes(h, 0, 255, 2);
    }
    public Faixa(UIElement dentro, bool vidro = false, bool solta = false)
    {
        if (solta)
            SourceInitialized += (s, e) => Soltar(Alca);
        WindowStyle = WindowStyle.None;
        AllowsTransparency = vidro && !solta;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Focusable = false;
        Background = vidro ? Brushes.Transparent : Brushes.Black;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = Top = -4000;
        Width = Height = 10;
        Content = new Viewbox { Stretch = Stretch.Fill, Child = dentro };
        SourceInitialized += (s, e) =>
        {
            var h = Alca;
            Janelas.SetWindowLong(h, -20, Janelas.GetWindowLong(h, -20) | 0x08000000 | 0x80);
        };
    }
    public IntPtr Alca
    {
        get {
            return new WindowInteropHelper(this).Handle;
        }
    }
    int emX = int.MinValue, emY, emL, emA;
    IntPtr emAcima;
    public void Em(int x, int y, int l, int a)
    {
        bool t = this is Tampa;
        if (!t && Janelas.Acima == IntPtr.Zero)
            return;
        var acima = t || Janelas.Tampado == IntPtr.Zero ? new IntPtr(-1) : Janelas.Tampado;
        bool vis = IsVisible;
        if (vis && emX == x && emY == y && emL == l && emA == a && emAcima == acima)
            return;
        if (!vis)
            Show();
        emX = x;
        emY = y;
        emL = l;
        emA = a;
        emAcima = acima;
        Janelas.SetWindowPos(Alca, acima, x, y, l, a, 0x10 | 0x40);
    }
}

// Teclado na tela. Com Campo, escreve em uma linha dele (endereco); sem Campo, digita direto no programa.
class Teclado
{
    const double M = 96, GRANDE = 1728, TEC = 54, V = 9;
    static readonly string[] letras = { "1234567890", "áéíóúâêôãõç", "qwertyuiop", "asdfghjkl./",
                                        "zxcvbnm,-" },
                             sinais = { "1234567890", "úàü°ºª§€£¢!", "@#$%&*()-_", "+=/\\|<>[]{}",
                                        "?;:'\"`~^." };
    public readonly Canvas Tela = new Canvas { Width = 1920 };
    public readonly StackPanel Pe = new StackPanel { Orientation = Orientation.Horizontal,
                                                     HorizontalAlignment = HorizontalAlignment.Right };
    readonly List<List<Tecl>> linhas = new List<List<Tecl>>();
    int l = 2, c;
    bool maius, sinal;
    TextBlock campo;
    public string Campo;
    public string[] Fala;
    public bool Busca;
    public Action<string> Mudou;
    public Action<string> Digita;
    public Action Apaga, Entra;
    public Func<string, List<string>> Sugerir;
    StackPanel sugBar;
    readonly List<Border> sugBotoes = new List<Border>();
    readonly List<string> sugs = new List<string>();
    int sugSel = -1;
    class Tecl
    {
        public Border B;
        public TextBlock T;
        public Action F;
        public double Meio, Peso;
        public string S;
        public int Tipo;
    } // Tipo: 0 letra, 1 acento, 2 abrir
    public Teclado()
    {
        Tela.Background = new LinearGradientBrush(Color.FromRgb(33, 22, 19), Color.FromRgb(21, 13, 11), 90);
        Montar();
    }
    public string Aqui
    {
        get {
            return linhas[l][c].S;
        }
    }
    public double Alt
    {
        get {
            return Tela.Height;
        }
    }
    public void Abrir(string valor)
    {
        Campo = valor;
        l = 2;
        c = 0;
        sugSel = -1;
        maius = sinal = false;
        Montar();
    }
    // Digitando num programa: a linha de cima mostra o campo dele, em letra grande.
    public bool Previa;
    bool pTem, pSenha, pVazio;
    string pNome = "", pTexto = "";
    TextBlock pLado;
    public void Ver(bool tem, bool senha, string nome, string texto, bool vazio)
    {
        pTem = tem;
        pSenha = senha;
        pNome = nome ?? "";
        pTexto = texto;
        pVazio = vazio;
        Escrita();
    }
    void Escrita()
    {
        if (!Previa || campo == null || Campo != null)
            return;
        bool apagado = !pTem || pSenha || pVazio;
        campo.Text = !pTem    ? "Escolha onde escrever"
                     : pSenha ? "O que você digita aqui fica escondido"
                     : pVazio ? pNome == "" ? "|" : pNome
                              : pTexto;
        campo.FontWeight = apagado ? FontWeights.Normal : FontWeights.SemiBold;
        campo.Foreground = Claro(apagado ? 0.5 : 1);
        pLado.Text = !pTem ? "" : pSenha ? "Senha" : pVazio || pNome.Length > 34 ? "" : pNome;
    }
    static Brush Claro(double a)
    {
        return new SolidColorBrush(Color.FromArgb((byte)(a * 255), 255, 243, 226));
    }
    void Montar()
    {
        Tela.Children.Clear();
        linhas.Clear();
        double y = 26;
        campo = null;
        Tela.Children.Add(new Rectangle { Width = 1920, Height = 1, Fill = Claro(0.18) });
        if (Campo != null || Previa)
        {
            campo = Inicio.Texto(28, FontWeights.SemiBold);
            campo.Width = 1400;
            campo.TextTrimming = TextTrimming.CharacterEllipsis;
            campo.VerticalAlignment = VerticalAlignment.Center;
            campo.HorizontalAlignment = HorizontalAlignment.Left;
            var g = new Grid();
            g.Children.Add(campo);
            var d = Inicio.Texto(19, FontWeights.Normal);
            d.Text = Campo == null ? "" : Fala != null ? Fala[0] : Busca ? "Buscar jogo" : "Site ou pesquisa";
            pLado = d;
            d.Foreground = Claro(0.45);
            d.HorizontalAlignment = HorizontalAlignment.Right;
            d.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(d);
            var b = new Border { Width = GRANDE,
                                 Height = 66,
                                 CornerRadius = new CornerRadius(10),
                                 Padding = new Thickness(24, 0, 24, 2),
                                 Background = Claro(0.055),
                                 BorderBrush = Claro(0.18),
                                 BorderThickness = new Thickness(1),
                                 Child = g };
            Canvas.SetLeft(b, M);
            Canvas.SetTop(b, y);
            Tela.Children.Add(b);
            y += 84;
            if (Campo != null && Sugerir != null)
            {
                sugBar = new StackPanel { Orientation = Orientation.Horizontal, Height = 40 };
                Canvas.SetLeft(sugBar, M);
                Canvas.SetTop(sugBar, y);
                Tela.Children.Add(sugBar);
                y += 50;
            }
            else
                sugBar = null;
        }
        else
            sugBar = null;
        var q = sinal ? sinais : letras;
        for (int i = 0; i < 5; i++)
        {
            var li = new List<Tecl>();
            foreach (var k in q[i])
            {
                var s = maius && !sinal ? k.ToString().ToUpper() : k.ToString();
                li.Add(Nova(s, 1, i == 1 ? 1 : 0, () => Escrever(s)));
            }
            if (i == 4 && !sinal)
                foreach (var s in new[] { ".com", ".br" })
                {
                    var x = s;
                    li.Add(Nova(x, 1.7, 0, () => Escrever(x)));
                }
            Fileira(li, ref y);
        }
        var u = new List<Tecl> { Nova(maius ? "ABC" : "abc", 1, 0, Maiuscula),
                                 Nova(sinal ? "letras" : "#+=", 1, 0, Sinais),
                                 Nova("@", 1, 0, () => Escrever("@")), Nova("Apagar", 1.5, 0, Apagar),
                                 Nova("Espaço", 3.4, 1, () => Escrever(" ")) };
        if (Campo != null)
            u.Add(Nova("Limpar", 1.5, 0,
                       () =>
                       {
                           Campo = "";
                           Mostrar();
                           Avisar();
                       }));
        else
            u.Add(Nova("?", 1, 0, () => Escrever("?")));
        u.Add(Nova(Fala != null    ? Fala[2]
                   : Busca         ? "Pronto"
                   : Campo != null ? "Abrir"
                                   : "Enter",
                   2.1, 2, Entrar));
        Fileira(u, ref y);
        var pe = new Grid { Width = GRANDE };
        if (Pe.Parent != null)
            ((Grid)Pe.Parent).Children.Remove(Pe);
        pe.Children.Add(Pe);
        Canvas.SetLeft(pe, M);
        Canvas.SetTop(pe, y + 6);
        Tela.Children.Add(pe);
        Tela.Height = y + 62;
        Mostrar();
    }
    Tecl Nova(string s, double peso, int tipo, Action f)
    {
        var t = Inicio.Texto(s.Length > 1 ? 20 : 23, tipo == 1 ? FontWeights.Normal : FontWeights.SemiBold);
        t.Text = s;
        t.HorizontalAlignment = HorizontalAlignment.Center;
        t.VerticalAlignment = VerticalAlignment.Center;
        var b = new Border { Height = TEC, CornerRadius = new CornerRadius(8),
                             BorderThickness = new Thickness(1), Child = t };
        b.MouseLeftButtonUp += (o, e) =>
        {
            e.Handled = true;
            f();
        };
        return new Tecl { B = b, T = t, F = f, Peso = peso, Tipo = tipo, S = s };
    }
    void Fileira(List<Tecl> li, ref double y)
    {
        double um = (GRANDE - V * (li.Count - 1)) / li.Sum(k => k.Peso), x = M;
        foreach (var k in li)
        {
            k.B.Width = um * k.Peso;
            k.Meio = x + k.B.Width / 2;
            Canvas.SetLeft(k.B, x);
            Canvas.SetTop(k.B, y);
            Tela.Children.Add(k.B);
            x += k.B.Width + V;
        }
        linhas.Add(li);
        y += TEC + V;
    }
    void Mostrar()
    {
        for (int i = 0; i < linhas.Count; i++)
            for (int k = 0; k < linhas[i].Count; k++)
            {
                bool s = sugSel < 0 && i == l && k == c;
                var t = linhas[i][k];
                t.B.Background = s ? Calor.Aceso : Claro(t.Tipo == 2 ? 0.16 : t.Tipo == 1 ? 0.03 : 0.05);
                t.B.BorderBrush = s ? Calor.Aceso : Claro(0.09);
                t.T.Foreground = s ? Brushes.Black : Claro(t.Tipo == 2 ? 1 : t.Tipo == 1 ? 0.65 : 0.85);
            }
        AtualizarSugestoes();
        if (Campo == null)
            Escrita();
        else if (campo != null)
        {
            bool v = Campo == "";
            campo.Text = v ? Fala != null ? Fala[1]
                             : Busca      ? "Digite o nome do jogo"
                                          : "Pesquise ou digite um endereço"
                           : Campo + "|";
            campo.FontWeight = v ? FontWeights.Normal : FontWeights.SemiBold;
            campo.Foreground = Claro(v ? 0.45 : 1);
        }
    }
    public void Escrever(string s)
    {
        if (Campo != null)
            Campo += s;
        else
            Digita(s);
        if (maius)
        {
            maius = false;
            Montar();
        }
        else
            Mostrar();
        Avisar();
    }
    void Avisar()
    {
        if (Campo != null && Mudou != null)
            Mudou(Campo);
    }
    public void Apagar()
    {
        if (Campo == null)
            Apaga();
        else if (Campo.Length > 0)
        {
            Campo = Campo.Substring(0, Campo.Length - 1);
            Mostrar();
            Avisar();
        }
    }
    void Entrar()
    {
        Entra();
    }
    void Maiuscula()
    {
        maius = !maius;
        Montar();
    }
    void Sinais()
    {
        sinal = !sinal;
        Montar();
        c = Math.Min(c, linhas[l].Count - 1);
        Mostrar();
    }
    void AtualizarSugestoes()
    {
        if (sugBar == null || Campo == null || Sugerir == null)
            return;
        var novas = Sugerir(Campo) ?? new List<string>();
        sugs.Clear();
        sugs.AddRange(novas.Take(5));
        if (sugSel >= sugs.Count)
            sugSel = sugs.Count - 1;
        sugBar.Children.Clear();
        sugBotoes.Clear();
        if (sugs.Count == 0)
        {
            var d = Inicio.Texto(17, FontWeights.Normal);
            d.Text = "Sugestões aparecem conforme você digita";
            d.Foreground = Claro(0.38);
            d.VerticalAlignment = VerticalAlignment.Center;
            sugBar.Children.Add(d);
            return;
        }
        for (int i = 0; i < sugs.Count; i++)
        {
            int idx = i;
            var palavra = sugs[i];
            bool sel = idx == sugSel;
            var tx = Inicio.Texto(18, FontWeights.SemiBold);
            tx.Text = palavra;
            tx.MaxWidth = 310;
            tx.TextTrimming = TextTrimming.CharacterEllipsis;
            tx.Foreground = sel ? Brushes.Black : Claro(0.92);
            tx.VerticalAlignment = VerticalAlignment.Center;
            var bd = new Border { Height = 38,
                                  CornerRadius = new CornerRadius(19),
                                  Padding = new Thickness(18, 0, 18, 2),
                                  Margin = new Thickness(0, 0, 10, 0),
                                  Background = sel ? Calor.Aceso : Claro(0.09),
                                  BorderBrush = sel ? Calor.Aceso : Claro(0.18),
                                  BorderThickness = new Thickness(1),
                                  Child = tx };
            bd.MouseLeftButtonUp += (o, e) =>
            {
                e.Handled = true;
                AplicarSugestao(palavra);
            };
            sugBotoes.Add(bd);
            sugBar.Children.Add(bd);
        }
    }
    void AplicarSugestao(string palavra)
    {
        if (Campo == null || string.IsNullOrEmpty(palavra))
            return;
        Campo = palavra;
        sugSel = -1;
        Mostrar();
        Avisar();
    }
    public void Usar(Tecla t)
    {
        if (t == Tecla.L2 || t == Tecla.R2)
        {
            if (Campo == null && t == Tecla.R2)
            {
                Entrar();
                return;
            }
            if (sugs.Count > 0)
            {
                sugSel = sugSel < 0 ? 0 : (sugSel + (t == Tecla.R2 ? 1 : sugs.Count - 1)) % sugs.Count;
                Mostrar();
            }
            return;
        }
        if (sugSel >= 0)
        {
            if (t == Tecla.Ok && sugSel < sugs.Count)
            {
                AplicarSugestao(sugs[sugSel]);
                return;
            }
            if (t == Tecla.Esq || t == Tecla.Dir)
            {
                if (sugs.Count > 0)
                    sugSel = (sugSel + (t == Tecla.Dir ? 1 : sugs.Count - 1)) % sugs.Count;
                Mostrar();
                return;
            }
            if (t == Tecla.Baixo)
            {
                sugSel = -1;
                l = 0;
                Mostrar();
                return;
            }
            if (t == Tecla.Cima)
            {
                sugSel = -1;
                l = linhas.Count - 1;
                Mostrar();
                return;
            }
            sugSel = -1;
        }
        if (t == Tecla.Ok)
            linhas[l][c].F();
        else if (t == Tecla.Quadrado)
            Apagar();
        else if (t == Tecla.Triangulo)
            Escrever(" ");
        else if (t == Tecla.Opcoes)
            Entrar();
        else if (t == Tecla.L1)
            Maiuscula();
        else if (t == Tecla.R1)
            Sinais();
        else if (t == Tecla.Esq || t == Tecla.Dir)
        {
            int n = linhas[l].Count;
            c = (c + (t == Tecla.Dir ? 1 : n - 1)) % n;
            Mostrar();
        }
        else if (t == Tecla.Cima || t == Tecla.Baixo)
        {
            if (t == Tecla.Cima && l == 0 && sugs.Count > 0)
            {
                sugSel = 0;
                Mostrar();
                return;
            }
            double m = linhas[l][c].Meio;
            l = (l + (t == Tecla.Baixo ? 1 : linhas.Count - 1)) % linhas.Count;
            c = Enumerable.Range(0, linhas[l].Count).OrderBy(i => Math.Abs(linhas[l][i].Meio - m)).First();
            Mostrar();
        } // cai na tecla logo abaixo, mesmo com larguras diferentes
    }
}

static class Web
{
    // O que a pessoa digitou vira endereco ou pesquisa. So http e https passam.
    public static string Endereco(string s)
    {
        s = (s ?? "").Trim();
        if (s == "")
            return null;
        Uri u;
        if (Regex.IsMatch(s, "^https?://", RegexOptions.IgnoreCase))
            return Uri.TryCreate(s, UriKind.Absolute, out u) && u.Host != "" ? u.AbsoluteUri : null;
        if (Regex.IsMatch(s, @"^[^\s/:@?#]+\.[a-z]{2,}(:\d+)?([/?#]\S*)?$", RegexOptions.IgnoreCase) &&
            Uri.TryCreate("https://" + s, UriKind.Absolute, out u))
            return u.AbsoluteUri;
        return "https://www.google.com/search?q=" + Uri.EscapeDataString(s);
    }
    public static bool Pesquisa(string u)
    {
        return u.StartsWith("https://www.google.com/search?");
    }
    static string Exe(string nome)
    {
        foreach (var r in new[] { Microsoft.Win32.Registry.CurrentUser,
                                  Microsoft.Win32.Registry.LocalMachine })
            using (var k =
                       r.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\" + nome + ".exe"))
            {
                var p = k == null ? null : (k.GetValue("") as string ?? "").Trim('"');
                if (!string.IsNullOrEmpty(p) && File.Exists(p))
                    return p;
            }
        return null;
    }
    // O navegador padrao, quando ele sabe abrir uma pagina sem abas; senao, o Edge, que vem no Windows.
    public static string Navegador()
    {
        string id = "";
        try
        {
            using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                       @"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoic" +
                       @"e")) if (k != null) id = k.GetValue("ProgId") as string ?? "";
        }
        catch (System.Security.SecurityException)
        {
        }
        return (id.StartsWith("Chrome")  ? Exe("chrome")
                : id.StartsWith("Brave") ? Exe("brave")
                                         : null) ??
               Exe("msedge") ?? Exe("chrome") ?? Exe("brave");
    }
    public static string Discord()
    {
        var p = IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                               @"Discord\Update.exe");
        return File.Exists(p) ? p : null;
    }
    static string Arq(string dir)
    {
        return IOPath.Combine(dir, "enderecos.txt");
    }
    public static List<string> Recentes(string dir)
    {
        try
        {
            return File.Exists(Arq(dir))
                       ? File.ReadAllLines(Arq(dir)).Where(x => Endereco(x) != null).Take(5).ToList()
                       : new List<string>();
        }
        catch (IOException)
        {
            return new List<string>();
        }
    }
    // Guarda so enderecos digitados, nunca pesquisas, e sem o que vem depois do nome do site.
    public static void Lembrar(string dir, string u)
    {
        if (Pesquisa(u))
            return;
        try
        {
            var h = new Uri(u).Host;
            var l = Recentes(dir).Where(x => x != h).ToList();
            l.Insert(0, h);
            File.WriteAllLines(Arq(dir), l.Take(5).ToArray());
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}

partial class Inicio
{
    // ---- Tela de aplicativos
    class Bloco
    {
        public string Nome, Nota, Estado, Des;
        public System.Windows.Media.Imaging.BitmapSource Figura;
        public Action F;
        public Grid G;
        public Border B, Anel;
        public TranslateTransform T;
        public ScaleTransform E;
        public UIElement Fundo;
        public double Calmo, Meio;
        public int Tipo;
    }
    readonly Canvas telaApps =
        new Canvas { Width = 1920, Height = 1080, Opacity = 0, Visibility = Visibility.Collapsed,
                     RenderTransformOrigin = new Point(0.5, 0.5) };
    readonly List<List<Bloco>> blocos = new List<List<Bloco>>();
    int bl, bc;
    readonly List<Ficha> programasTV;
    static readonly string[][] sites = { new[] { "YouTube", "https://www.youtube.com" },
                                         new[] { "TikTok", "https://www.tiktok.com" },
                                         new[] { "Netflix", "https://www.netflix.com" },
                                         new[] { "Twitch", "https://www.twitch.tv" },
                                         new[] { "Prime Video", "https://www.primevideo.com" },
                                         new[] { "Spotify", "https://open.spotify.com" } };
    // Desenhos em linha, de 24 x 24. O que comeca com ! e cheio.
    static readonly Dictionary<string, string[]> desenhos = new Dictionary<string, string[]> {
        { "Discord",
          new[] { "M8.4,6.4 C10.8,5.8 13.2,5.8 15.6,6.4 L16.3,5.2 C18.1,5.8 19.6,6.8 20.6,8.3 C21.6,11.4 " +
                  "21.8,14.4 21.1,17.5 C19.5,18.7 17.7,19.5 15.8,20 L14.9,18.5 C13,18.9 11,18.9 9.1,18.5 " +
                  "L8.2,20 C6.3,19.5 4.5,18.7 2.9,17.5 C2.2,14.4 2.4,11.4 3.4,8.3 C4.4,6.8 5.9,5.8 7.7,5.2 Z",
                  "!M7.9,13 A1.3,1.3 0 1 1 10.5,13 A1.3,1.3 0 1 1 7.9,13 Z M13.5,13 A1.3,1.3 0 1 1 16.1,13 " +
                  "A1.3,1.3 0 1 1 13.5,13 Z" } },
        { "Navegador",
          new[] { "M3,12 A9,9 0 1 1 21,12 A9,9 0 1 1 3,12 Z M3.5,12 H20.5 M12,3 C14.6,5.6 15.8,8.7 15.8,12 " +
                  "C15.8,15.3 14.6,18.4 12,21 C9.4,18.4 8.2,15.3 8.2,12 C8.2,8.7 9.4,5.6 12,3 Z" } },
        { "Stremio", new[] { "M12,2.8 L21.2,12 L12,21.2 L2.8,12 Z", "!M10.2,8.8 L15.4,12 L10.2,15.2 Z" } },
        { "Steam", new[] { "M3,12 A9,9 0 1 1 21,12 A9,9 0 1 1 3,12 Z M12.8,9.5 A2.2,2.2 0 1 1 17.2,9.5 " +
                           "A2.2,2.2 0 1 1 12.8,9.5 Z M7.2,15.2 A1.8,1.8 0 1 1 10.8,15.2 A1.8,1.8 0 1 1 " +
                           "7.2,15.2 Z M13.5,11.1 L10.5,13.8 M3.8,13.2 L7.3,14.6" } },
        { "Xbox", new[] { "M3,12 A9,9 0 1 1 21,12 A9,9 0 1 1 3,12 Z M7.2,7.4 C9.7,9.2 14.3,14 16.8,16.8 " +
                          "M16.8,7.4 C14.3,9.2 9.7,14 7.2,16.8" } },
        { "YouTube", new[] { "M6.2,5.5 H17.8 A3.4,3.4 0 0 1 21.2,8.9 V15.1 A3.4,3.4 0 0 1 17.8,18.5 H6.2 " +
                             "A3.4,3.4 0 0 1 2.8,15.1 V8.9 A3.4,3.4 0 0 1 6.2,5.5 Z",
                             "!M10.2,9.4 L15,12 L10.2,14.6 Z" } },
        { "TikTok", new[] { "M14.5,4 V15 A3.8,3.8 0 1 1 11.2,11.3 V14.2 A1.4,1.4 0 1 0 12.2,15.5 V4 H14.8 A4.2,4.2 0 0 0 19,8.2 V10.8 A6.8,6.8 0 0 1 14.5,9.1 Z" } },
        { "Compartilhar",
          new[] { "M5,4.5 H19 A2.5,2.5 0 0 1 21.5,7 V14 A2.5,2.5 0 0 1 19,16.5 H5 A2.5,2.5 0 0 1 2.5,14 V7 " +
                  "A2.5,2.5 0 0 1 5,4.5 Z M8.5,20 H15.5 M12,13.5 V7.8 M9.3,10.2 L12,7.5 L14.7,10.2" } },
        { "Voltar", new[] { "M4,12 A8,8 0 1 0 6.6,6.1 M6.2,2.8 V6.6 H10", "!M10.3,9 L15.2,12 L10.3,15 Z" } },
        { "Amigos",
          new[] {
              "M5.8,8.5 A3.2,3.2 0 1 1 12.2,8.5 A3.2,3.2 0 1 1 5.8,8.5 Z M3,19 C3,15.6 5.6,13.8 9,13.8 " +
              "C12.4,13.8 15,15.6 15,19 M15.6,5.6 A3,3 0 0 1 15.6,11.4 M17.6,14.2 C19.7,14.9 21,16.6 21,19"
          } },
        { "Microfone", new[] { "M12,3 A3,3 0 0 1 15,6 V11.5 A3,3 0 0 1 9,11.5 V6 A3,3 0 0 1 12,3 Z M5.8,11 " +
                               "V11.5 A6.2,6.2 0 0 0 18.2,11.5 V11 M12,17.8 V21 M8.8,21 H15.2" } },
        { "MicrofoneMudo",
          new[] { "M12,3 A3,3 0 0 1 15,6 V11.5 A3,3 0 0 1 9,11.5 V6 A3,3 0 0 1 12,3 Z M5.8,11 V11.5 " +
                  "A6.2,6.2 0 0 0 18.2,11.5 V11 M12,17.8 V21 M8.8,21 H15.2 M4.5,19.5 L19.5,4.5" } },
        { "Fone",
          new[] { "M4,15.5 V12.5 A8,8 0 0 1 20,12.5 V15.5 M4,14.5 H6.2 A1.4,1.4 0 0 1 7.6,15.9 V18.8 " +
                  "A1.4,1.4 0 0 1 6.2,20.2 H5.4 A1.4,1.4 0 0 1 4,18.8 Z M20,14.5 H17.8 A1.4,1.4 0 0 0 " +
                  "16.4,15.9 V18.8 A1.4,1.4 0 0 0 17.8,20.2 H18.6 A1.4,1.4 0 0 0 20,18.8 Z" } },
        { "Captura", new[] { "M5,7 H8 L9.6,4.8 H14.4 L16,7 H19 A2.2,2.2 0 0 1 21.2,9.2 V16.8 A2.2,2.2 0 0 " +
                             "1 19,19 H5 A2.2,2.2 0 0 1 2.8,16.8 V9.2 A2.2,2.2 0 0 1 5,7 Z M8.6,12.8 " +
                             "A3.4,3.4 0 1 1 15.4,12.8 A3.4,3.4 0 1 1 8.6,12.8 Z" } },
        { "Som", new[] { "M3.5,9.5 H7 L11.5,5.5 V18.5 L7,14.5 H3.5 Z M14.8,9.2 A4,4 0 0 1 14.8,14.8 " +
                         "M17.4,6.6 A7.6,7.6 0 0 1 17.4,17.4" } },
        { "Sair", new[] { "M7.2,6.2 A8,8 0 1 0 16.8,6.2 M12,3 V11.5" } },
        { "Jogar", new[] { "M7.5,5.2 L18.5,12 L7.5,18.8 Z" } },
        { "Enviar", new[] { "M12,15 V4 M7.8,8 L12,3.8 L16.2,8 M4,14 V18 A2.2,2.2 0 0 0 6.2,20.2 H17.8 " +
                            "A2.2,2.2 0 0 0 20,18 V14" } },
        { "Telas", new[] { "M4.4,5 H12 A2,2 0 0 1 14,7 V12.4 A2,2 0 0 1 12,14.4 H4.4 A2,2 0 0 1 2.4,12.4 " +
                           "V7 A2,2 0 0 1 4.4,5 Z M5.6,17.6 H10.8 M17,8.4 H19.8 A1.8,1.8 0 0 1 21.6,10.2 " +
                           "V14.4 A1.8,1.8 0 0 1 19.8,16.2 H17 M16.4,19.2 H20.6" } },
        { "Tela", new[] { "M5,4.8 H19 A2.2,2.2 0 0 1 21.2,7 V14.6 A2.2,2.2 0 0 1 19,16.8 H5 A2.2,2.2 0 0 1 " +
                          "2.8,14.6 V7 A2.2,2.2 0 0 1 5,4.8 Z M8.5,20.2 H15.5" } },
        { "Sobre", new[] { "M3,12 A9,9 0 1 1 21,12 A9,9 0 1 1 3,12 Z M12,11 V16.4",
                           "!M10.9,7.8 A1.1,1.1 0 1 1 13.1,7.8 A1.1,1.1 0 1 1 10.9,7.8 Z" } },
        { "Coracao",
          new[] { "M12,19.6 L4.9,12.6 A4.3,4.3 0 0 1 11,6.5 L12,7.5 L13,6.5 A4.3,4.3 0 0 1 19.1,12.6 Z" } },
        { "Link", new[] { "M10,13.8 A4,4 0 0 0 15.9,14.1 L19.2,10.8 A4.1,4.1 0 0 0 13.4,5 L11.8,6.6 " +
                          "M14,10.2 A4,4 0 0 0 8.1,9.9 L4.8,13.2 A4.1,4.1 0 0 0 10.6,19 L12.2,17.4" } },
        { "Gravar", new[] { "M3,12 A9,9 0 1 1 21,12 A9,9 0 1 1 3,12 Z",
                            "!M8.4,12 A3.6,3.6 0 1 1 15.6,12 A3.6,3.6 0 1 1 8.4,12 Z" } },
        { "Mudo",
          new[] { "M3.5,9.5 H7 L11.5,5.5 V18.5 L7,14.5 H3.5 Z M15.4,9.6 L20.2,14.4 M20.2,9.6 L15.4,14.4" } },
        { "Guias", new[] { "M12,6.8 C9.8,5.2 6.8,4.7 3.5,5 V18 C6.8,17.7 9.8,18.2 12,19.8 C14.2,18.2 " +
                           "17.2,17.7 20.5,18 V5 C17.2,4.7 14.2,5.2 12,6.8 Z M12,6.8 V19.8" } },
        { "Loja", new[] { "M5.5,8 H18.5 L19.6,20 H4.4 Z M8.5,10.5 V7.5 A3.5,3.5 0 0 1 15.5,7.5 V10.5" } },
        { "Turbo", new[] { "M13.2,2.8 L5.2,13.4 H11 L9.8,21.2 L18.8,10 H12.6 Z" } },
        { "Medidor", new[] { "M4.6,18 A9,9 0 1 1 19.4,18 M12,13.5 L16.2,8.8",
                             "!M10.4,13.6 A1.6,1.6 0 1 1 13.6,13.6 A1.6,1.6 0 1 1 10.4,13.6 Z" } },
        { "Aleatorio",
          new[] { "M3.5,7 H6.5 C11,7 12.5,17 17,17 H20 M3.5,17 H6.5 C8.4,17 9.8,15.4 10.9,13.4 M13.2,9.9 " +
                  "C14.2,8.2 15.4,7 17,7 H20 M17.8,4.4 L20.4,7 L17.8,9.6 M17.8,14.4 L20.4,17 L17.8,19.6" } },
        { "Repetir", new[] { "M4,11 V9.5 A3,3 0 0 1 7,6.5 H20 M17.4,3.9 L20,6.5 L17.4,9.1 M20,13 V14.5 " +
                             "A3,3 0 0 1 17,17.5 H4 M6.6,14.9 L4,17.5 L6.6,20.1" } },
        { "Grade", new[] { "M4.5,4.5 H10 V10 H4.5 Z M14,4.5 H19.5 V10 H14 Z M4.5,14 H10 V19.5 H4.5 Z " +
                           "M14,14 H19.5 V19.5 H14 Z" } },
        { "Certo", new[] { "M5,12.5 L10,17.5 L19.5,7.5" } },
        { "Pincel", new[] { "M14.8,4.6 L19.4,9.2 L9.6,19 H5 V14.4 Z M12.2,7.2 L16.8,11.8" } },
        { "Estrela",
          new[] {
              "M12,3.5 L14.6,9 L20.5,9.8 L16.2,14 L17.3,20 L12,17.1 L6.7,20 L7.8,14 L3.5,9.8 L9.4,9 Z"
          } },
        { "Escondido",
          new[] { "M3,12 C6,7.3 9,5.7 12,5.7 C15,5.7 18,7.3 21,12 C18,16.7 15,18.3 12,18.3 C9,18.3 6,16.7 " +
                  "3,12 Z M9.2,12 A2.8,2.8 0 1 1 14.8,12 A2.8,2.8 0 1 1 9.2,12 Z M4.5,19.5 L19.5,4.5" } },
        { "Controle", new[] { "M8,7.5 H16 A5,5 0 0 1 20.9,11.6 L21.6,15.8 A2.3,2.3 0 0 1 17.6,17.6 " +
                              "L15.6,15 H8.4 L6.4,17.6 A2.3,2.3 0 0 1 2.4,15.8 L3.1,11.6 A5,5 0 0 1 8,7.5 " +
                              "Z M8.5,9.8 V13 M6.9,11.4 H10.1 M15.6,11.4 H15.7" } },
        { "Ajustes",
          new[] {
              "M4,7 H13 M17,7 H20 M4,12 H7 M11,12 H20 M4,17 H14 M18,17 H20 M13,7 A2,2 0 1 1 17,7 A2,2 0 1 " +
              "1 13,7 Z M7,12 A2,2 0 1 1 11,12 A2,2 0 1 1 7,12 Z M14,17 A2,2 0 1 1 18,17 A2,2 0 1 1 14,17 Z"
          } },
        { "Mais", new[] { "M12,5 V19 M5,12 H19" } },
        { "Pausa", new[] { "M8.5,5.5 V18.5 M15.5,5.5 V18.5" } },
        { "Proxima", new[] { "M6,5.5 L15.5,12 L6,18.5 Z M18.5,5.5 V18.5" } },
        { "Anterior", new[] { "M18,5.5 L8.5,12 L18,18.5 Z M5.5,5.5 V18.5" } },
        { "Lupa", new[] { "M4,10.5 A6.5,6.5 0 1 1 17,10.5 A6.5,6.5 0 1 1 4,10.5 Z M15.4,15.4 L20.5,20.5" } },
        { "Trofeu",
          new[] { "M7.5,4 H16.5 V9.5 A4.5,4.5 0 0 1 7.5,9.5 Z M7.5,5.5 H4.2 C4.2,8.6 5.4,10.2 8,10.8 " +
                  "M16.5,5.5 H19.8 C19.8,8.6 18.6,10.2 16,10.8 M12,14 V19.5 M8.2,20 H15.8" } },
        { "Baixar", new[] { "M12,4 V15 M7.8,11 L12,15.2 L16.2,11 M4.5,19.5 H19.5" } },
        { "Console", new[] { "M3.5,5 H20.5 V16.5 H3.5 Z M8.5,20 H15.5" } },
        { "Semana", new[] { "M4.5,20 V13 M9.5,20 V8 M14.5,20 V11 M19.5,20 V4" } },
        { "Relogio", new[] { "M12,3.8 A8.2,8.2 0 1 1 11.99,3.8 Z M12,7.6 V12 L15,13.9" } },
        { "Lua", new[] { "M20,14.2 A8.4,8.4 0 1 1 9.8,4 A6.8,6.8 0 0 0 20,14.2 Z" } },
        { "Reiniciar", new[] { "M19.5,12 A7.5,7.5 0 1 1 17,6.4 M17.4,3 V6.9 H13.5" } },
        { "Janela", new[] { "M5,4.5 H19 A1.8,1.8 0 0 1 20.8,6.3 V17.7 A1.8,1.8 0 0 1 19,19.5 H5 A1.8,1.8 0 " +
                            "0 1 3.2,17.7 V6.3 A1.8,1.8 0 0 1 5,4.5 Z M3.2,9 H20.8" } },
        { "Fechar", new[] { "M6.5,6.5 L17.5,17.5 M17.5,6.5 L6.5,17.5" } },
        { "Desfazer", new[] { "M10,7 L5,12 L10,17 M5.5,12 H19" } },
        { "Netflix", new[] { "M7.5,19.5 V4.5 L16.5,19.5 V4.5" } },
        { "Twitch",
          new[] {
              "M4.5,4 H19.5 V14.2 L15.5,18.2 H11.8 L9,20.5 V18.2 H4.5 Z M10.5,8.5 V12.5 M14.8,8.5 V12.5"
          } },
        { "Prime Video",
          new[] { "M5,14.5 C8.5,17.5 15.5,17.5 19,14.5 M16.8,14 L19.4,14.3 L18.4,16.7 M8.5,7.5 V11.5 " +
                  "M8.5,7.5 H11 C12.1,7.5 12.8,8.2 12.8,9.2 C12.8,10.2 12.1,10.8 11,10.8 H8.5" } },
        { "Spotify",
          new[] { "M3,12 A9,9 0 1 1 21,12 A9,9 0 1 1 3,12 Z M7.6,10.2 C10.5,9.3 14.2,9.5 16.8,10.9 M8.3,13 " +
                  "C10.7,12.3 13.7,12.5 15.8,13.7 M9.2,15.6 C11.1,15.1 13.3,15.3 14.9,16.2" } },
        { "Teclado",
          new[] { "M5,5.5 H19 A2.5,2.5 0 0 1 21.5,8 V16 A2.5,2.5 0 0 1 19,18.5 H5 A2.5,2.5 0 0 1 2.5,16 V8 " +
                  "A2.5,2.5 0 0 1 5,5.5 Z M6.5,10 H8 M10.5,10 H12 M14.5,10 H16 M8,14.5 H16" } }
    };
    static FrameworkElement Desenho(string nome, double tam)
    {
        var g = new Canvas { Width = 24, Height = 24 };
        string[] d;
        if (!desenhos.TryGetValue(nome, out d))
            d = desenhos["Navegador"];
        foreach (var s in d)
        {
            bool cheio = s[0] == '!';
            var p = new System.Windows.Shapes.Path { Data = Geometry.Parse(cheio ? s.Substring(1) : s) };
            if (cheio)
                p.Fill = Calor.Creme;
            else
            {
                p.Stroke = Calor.Creme;
                p.StrokeThickness = 1.7;
                p.StrokeLineJoin = PenLineJoin.Round;
                p.StrokeStartLineCap = p.StrokeEndLineCap = PenLineCap.Round;
            }
            g.Children.Add(p);
        }
        return new Viewbox { Width = tam, Height = tam, Child = g };
    }

    static void Pintar(FrameworkElement desenho, Brush cor)
    {
        if (!(desenho is Viewbox))
            return;
        foreach (System.Windows.Shapes.Path p in ((Canvas)((Viewbox)desenho).Child).Children)
            if (p.Stroke != null)
                p.Stroke = cor;
            else
                p.Fill = cor;
    }

    void VerApps()
    {
        Toque.Tocar("aba");
        int antes = Onde;
        if (antes != 0 && antes != 2)
            Largar(antes < 2 ? -60 : 60, 0);
        MontarApps();
        Chegar(2, antes);
        modo = "apps";
        opcoes.Clear();
        Surgir(telaApps, 380);
        Anima(frente, OpacityProperty, 0, 220);
    }
    void SairApps()
    {
        if (sobre != null)
        {
            Close();
            return;
        }
        if (volta != null)
        {
            VerJogo(volta, false);
            return;
        }
        pagina = null;
        modo = "";
        Sumir(telaApps, 260);
        if (telaApps.RenderTransform == vem)
        {
            Anima(vem, TranslateTransform.XProperty, 60, 340);
            Anima(contra, TranslateTransform.XProperty, -60, 340);
        }
        Anima(frente, OpacityProperty, 1, 340);
    }
    static Brush Branco(double a)
    {
        return B((byte)Math.Round(a * 255), 255);
    }
    // A arte em cinza do fundo fica pronta antes, fora da linha da tela; guarda so a ultima.
    string cinzaDe;
    System.Windows.Media.Imaging.BitmapSource cinza;
    readonly object cinzaTrava = new object();
    System.Windows.Media.Imaging.BitmapSource Cinza(string f)
    {
        if (f == null)
            return null;
        lock (cinzaTrava)
        {
            if (cinzaDe == f)
                return cinza;
            var a = Abre(f, Efeitos.Modo == "completos" ? 1920 : 960);
            if (a != null)
            {
                var c = new System.Windows.Media.Imaging.CachedBitmap(
                    new System.Windows.Media.Imaging.FormatConvertedBitmap(a, PixelFormats.Gray8, null, 0),
                    System.Windows.Media.Imaging.BitmapCreateOptions.None,
                    System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
                c.Freeze();
                a = c;
            }
            cinzaDe = f;
            cinza = a;
            return a;
        }
    }
    void MontarApps()
    {
        telaApps.Children.Clear();
        blocos.Clear();
        telaApps.Children.Add(FundoLargo());
        palcoA = new Canvas { Width = 1920, Height = 1080 };
        palcoB = new Canvas { Width = 1920, Height = 1080 };
        fundoDe = musicaApps = null;
        var palco = new Canvas { Width = 1920, Height = 1080, RenderTransform = contra };
        palco.Children.Add(palcoA);
        palco.Children.Add(palcoB);
        telaApps.Children.Add(palco);
        Abas(telaApps, 2);
        var hr = Texto(27, FontWeights.SemiBold);
        hr.Text = DateTime.Now.ToString("HH:mm");
        hr.Width = 200;
        hr.TextAlignment = TextAlignment.Right;
        Por(hr, 1920 - X0 - 200, 68);
        telaApps.Children.Add(hr);
        horaApps = hr;
        heroi = new StackPanel { RenderTransform = new TranslateTransform() };
        Por(heroi, X0, 236);
        telaApps.Children.Add(heroi);
        var nav = Web.Navegador();
        bool temWeb = web != IntPtr.Zero && Janelas.IsWindow(web), sp = Musica.Spotify() != null;
        double y = 478;
        var l = new List<Bloco>();
        Func<string, string> aberto = p => Janelas.De(p).Count > 0 ? "Aberto" : null;
        if (Web.Discord() != null)
            l.Add(new Bloco { Nome = "Discord", Nota = "Conversas, chamadas e tela ao vivo",
                              Estado = aberto("Discord"), F = AbrirDiscord });
        if (sp)
            l.Add(new Bloco { Nome = "Spotify", Nota = "Suas músicas, playlists e podcasts",
                              Estado = aberto("Spotify"),
                              F = () =>
                              {
                                  AbrirSpotify();
                                  daCasa = false;
                              } });
        if (nav != null)
            l.Add(
                new Bloco { Nome = "Navegador",
                            Nota = temWeb ? Janelas.Titulo(web) : "Páginas em tela cheia, com os seus logins",
                            Estado = temWeb ? "Página aberta" : null, F = AbrirNavegador });
        l.AddRange(programasTV.Where(x => !Atalho.HubDS5(x.App)).Select(
            f =>
            {
                bool st = f.G.Titulo == "Steam em tela cheia";
                return new Bloco { Nome = st ? "Steam" : f.G.Titulo,
                                   Nota = st                     ? "Loja, biblioteca e amigos em tela cheia"
                                          : f.G.Titulo == "Xbox" ? "Game Pass e os seus jogos do Xbox"
                                          : f.G.Titulo == "Stremio" ? "Filmes e séries"
                                                                    : f.Info,
                                   F = () => Jogar(f) };
            }));
        l.Add(new Bloco { Nome = "Compartilhar tela", Des = "Compartilhar",
                          Nota = "Para amigos, outra TV ou outro aparelho", F = Partilhar });
        l.Insert(Math.Min(2, l.Count), new Bloco { Nome = "DS5Dongle", Des = "Controle",
                              Nota = Idioma.Qual == "en"
                                         ? "DualSense · USB-C or DS5Dongle"
                                         : "DualSense · cabo USB-C ou DS5Dongle",
                              F = () =>
                              {
                                  SairApps();
                                  VerDS5Hub(0, null, true);
                              } });
        l.AddRange(Atalho.Ler(dir).Where(x => !Atalho.HubDS5(x.Alvo)).Select(
            a => new Bloco { Nome = a.Nome, Nota = a.Site ? "Site" : "Programa do seu PC",
                             Des = a.Site ? "Link" : "Janela", Figura = a.Site ? null : FiguraDe(a.Alvo),
                             F = () =>
                             {
                                 AbrirAtalho(a);
                                 daCasa = false;
                             } }));
        if (l.Count < 9)
            l.Add(new Bloco { Nome = "Adicionar", Des = "Mais", Nota = "Um programa ou site que você usa",
                              F = () =>
                              {
                                  atApps = true;
                                  VerAtalhos();
                              } });
        Faixada(l, 0, 176, 18, 0.82, ref y);
        if (nav != null)
        {
            Secao2("ASSISTIR E OUVIR", ref y);
            Faixada(sites.Where(s => s[0] != "Spotify" || !sp)
                        .Select(s => new Bloco { Nome = s[0],
                                                 Nota = s[0] == "YouTube"   ? "Vídeos, músicas e transmissões"
                                                        : s[0] == "TikTok"  ? "Vídeos curtos"
                                                        : s[0] == "Twitch"  ? "Transmissões ao vivo"
                                                        : s[0] == "Spotify" ? "Músicas no navegador"
                                                                            : "Filmes e séries",
                                                 F = () => AbrirSite(s[1]) })
                        .ToList(),
                    2, 78, 18, 0.82, ref y);
            var r = new List<Bloco> { new Bloco { Nome = "Digitar endereço", Des = "Teclado",
                                                  Nota = "Pesquise ou abra qualquer site", F = Pesquisar } };
            r.AddRange(Web.Recentes(dir).Select(
                s => new Bloco { Nome = System.Text.RegularExpressions.Regex.Replace(s, @"^www\.", ""),
                                 Nota = "Aberto há pouco tempo", F = () => AbrirSite(Web.Endereco(s)) }));
            y -= 6;
            Faixada(r, 3, 52, 12, 0.82, ref y);
        }
        bl = Math.Min(bl, Math.Max(0, blocos.Count - 1));
        if (blocos.Count > 0)
            bc = Math.Min(bc, blocos[bl].Count - 1);
        var g = new Grid { Width = 1920 - 2 * X0 };
        var d = Lado();
        d.HorizontalAlignment = HorizontalAlignment.Right;
        Dica(d, Tecla.Ok, "Abrir");
        if (nav != null)
            Dica(d, Tecla.Triangulo, "Pesquisar");
        Dica(d, Tecla.Voltar, sobre != null ? "Voltar ao jogo" : "Jogos", true);
        g.Children.Add(d);
        Por(g, X0, 996);
        telaApps.Children.Add(g);
        Segurar();
        MarcarApps(0);
    }
    TextBlock horaApps;
    void Secao2(string s, ref double y)
    {
        var t = Texto(s, 17, FontWeights.Normal, Calor.CREME);
        t.Opacity = 0.5;
        Por(t, X0, y);
        telaApps.Children.Add(t);
        y += 36;
    }
    // Uma faixa de cartoes: destaque, plataformas, sites ou enderecos. O contorno branco fica 4 pontos para
    // fora.
    void Faixada(List<Bloco> l, int tipo, double alt, double vao, double calmo, ref double y)
    {
        if (l.Count == 0)
            return;
        int linha = blocos.Count;
        blocos.Add(l);
        double x = X0, soma = 1920 - 2 * X0 - vao * (l.Count - 1);
        for (int i = 0; i < l.Count; i++)
        {
            var b = l[i];
            int k = i;
            double w = tipo == 0 ? Math.Min(228, soma / l.Count) : soma / l.Count, raio = tipo == 0   ? 16
                                                                                          : tipo == 3 ? 26
                                                                                                      : 10;
            b.Tipo = tipo;
            b.Calmo = calmo;
            UIElement dentro;
            if (tipo == 0)
            {
                var g = new Grid { ClipToBounds = true,
                                   Clip = new RectangleGeometry(new Rect(0, 0, w - 2, alt - 2), raio, raio) };
                FrameworkElement ic =
                    b.Figura != null
                        ? (FrameworkElement) new Image { Source = b.Figura, Width = 68, Height = 68 }
                        : Desenho(b.Des ?? b.Nome, 66);
                ic.HorizontalAlignment = HorizontalAlignment.Center;
                ic.VerticalAlignment = VerticalAlignment.Center;
                ic.Margin = new Thickness(0, 0, 0, 34);
                g.Children.Add(ic);
                var n = Texto(b.Nome, 19, FontWeights.SemiBold, Calor.CREME);
                n.TextTrimming = TextTrimming.CharacterEllipsis;
                n.HorizontalAlignment = HorizontalAlignment.Center;
                n.VerticalAlignment = VerticalAlignment.Bottom;
                n.Margin = new Thickness(12, 0, 12, 20);
                g.Children.Add(n);
                if (b.Estado != null)
                    g.Children.Add(new Ellipse { Width = 10, Height = 10, Fill = Calor.Creme,
                                                 HorizontalAlignment = HorizontalAlignment.Right,
                                                 VerticalAlignment = VerticalAlignment.Top,
                                                 Margin = new Thickness(0, 16, 16, 0) });
                dentro = g;
            }
            else
            {
                var g =
                    new DockPanel { VerticalAlignment = VerticalAlignment.Center, LastChildFill = true,
                                    Margin = new Thickness(tipo == 3 ? 20 : 24, 0, tipo == 3 ? 20 : 24, 2) };
                if (false)
                {
                    var n = Texto(b.Nota, 18, FontWeights.Normal, Calor.CREME);
                    n.Opacity = 0.5;
                    n.VerticalAlignment = VerticalAlignment.Center;
                    DockPanel.SetDock(n, Dock.Right);
                    g.Children.Add(n);
                }
                if (tipo != 3 || b.Des != null)
                {
                    var ic = Desenho(b.Des ?? b.Nome, tipo == 1 ? 32 : tipo == 2 ? 28 : 22);
                    ic.Margin = new Thickness(0, 2, tipo == 3 ? 10 : 16, 0);
                    g.Children.Add(ic);
                }
                var t = Texto(b.Nome,
                              tipo == 1   ? 25
                              : tipo == 2 ? 22
                                          : 19,
                              tipo == 3 && b.Des == null ? FontWeights.Normal : FontWeights.SemiBold,
                              Calor.CREME);
                t.VerticalAlignment = VerticalAlignment.Center;
                t.TextTrimming = TextTrimming.CharacterEllipsis;
                g.Children.Add(t);
                dentro = g;
                if (tipo == 3)
                {
                    g.Measure(new Size(400, 100));
                    w = Math.Min(330, g.DesiredSize.Width + 4);
                }
            }
            if (x + w > 1920 - X0 + 1)
            {
                l.RemoveRange(i, l.Count - i);
                break;
            }
            b.B = new Border { Width = w, Height = alt, CornerRadius = new CornerRadius(raio),
                               BorderThickness = new Thickness(1), Child = dentro };
            b.Anel = new Border { Margin = new Thickness(-6),
                                  CornerRadius = new CornerRadius(raio + 5),
                                  BorderThickness = new Thickness(2),
                                  BorderBrush = Calor.Creme,
                                  Opacity = 0,
                                  IsHitTestVisible = false };
            b.E = new ScaleTransform(1, 1);
            b.G = new Grid { Width = w, Height = alt, RenderTransform = b.E,
                             RenderTransformOrigin = new Point(0.5, 0.5) };
            b.G.Children.Add(b.B);
            b.G.Children.Add(b.Anel);
            b.Meio = x + w / 2;
            Por(b.G, x, y);
            telaApps.Children.Add(b.G);
            b.G.MouseLeftButtonUp += (o, e) =>
            {
                e.Handled = true;
                bl = linha;
                bc = k;
                MarcarApps(200);
                daCasa = false;
                b.F();
            };
            x += w + vao;
        }
        y += alt + 34;
    }
    void MarcarApps(int ms)
    {
        for (int i = 0; i < blocos.Count; i++)
            for (int k = 0; k < blocos[i].Count; k++)
            {
                bool s = i == bl && k == bc;
                var b = blocos[i][k];
                if (b.B.Background == null)
                {
                    var c = Tom(b);
                    b.B.Background =
                        b.Tipo == 0   ? new LinearGradientBrush(Escuro(c, b.Figura != null ? 0.42 : 0.86),
                                                                Escuro(c, b.Figura != null ? 0.2 : 0.5), 65)
                        : b.Tipo == 2 ? (Brush) new LinearGradientBrush(Escuro(c, 0.6), Escuro(c, 0.3), 20)
                                      : new SolidColorBrush(Color.FromArgb(200, 53, 37, 33));
                }
                b.B.BorderBrush = Branco(s ? 0.34 : 0.12);
                Anima(b.G, OpacityProperty, s ? 1 : b.Calmo, ms);
                Anima(b.Anel, OpacityProperty, s ? 1 : 0, ms);
                Anima(b.E, ScaleTransform.ScaleXProperty, s ? b.Tipo == 0 ? 1.05 : 1.02 : 1, ms);
                Anima(b.E, ScaleTransform.ScaleYProperty, s ? b.Tipo == 0 ? 1.05 : 1.02 : 1, ms);
                Panel.SetZIndex(b.G, s ? 1 : 0);
            }
        FundoDoApp(ms == 0);
    }
    void NosApps(Tecla t)
    {
        if (t == Tecla.Voltar)
        {
            Toque.Tocar("voltar");
            SairApps();
            return;
        }
        if (t == Tecla.L1 || t == Tecla.R1)
        {
            if (sobre == null)
                Aba(t == Tecla.L1 ? 1 : 3);
            return;
        }
        if (t == Tecla.Triangulo)
        {
            if (Web.Navegador() != null)
                Pesquisar();
            return;
        }
        if (blocos.Count == 0)
            return;
        if (t == Tecla.Ok)
        {
            Toque.Tocar("escolher");
            daCasa = false;
            blocos[bl][bc].F();
            return;
        }
        int l0 = bl, c0 = bc;
        double m = blocos[bl][bc].Meio;
        if (t == Tecla.Esq)
            bc = Math.Max(0, bc - 1);
        else if (t == Tecla.Dir)
            bc = Math.Min(blocos[bl].Count - 1, bc + 1);
        else if (t == Tecla.Cima)
            bl = Math.Max(0, bl - 1);
        else if (t == Tecla.Baixo)
            bl = Math.Min(blocos.Count - 1, bl + 1);
        if (l0 != bl)
            bc = Enumerable.Range(0, blocos[bl].Count).OrderBy(i => Math.Abs(blocos[bl][i].Meio - m)).First();
        if (l0 != bl || c0 != bc)
        {
            Toque.Tocar("mover");
            MarcarApps(220);
        }
    }

    // ---- Programa encaixado na tela
    class Presa
    {
        public string Nome;
        public IntPtr H;
        public Janelas.LUGAR Antes;
        public bool Nossa, Programa;
    }
    Faixa barra, faixaTec;
    Teclado tec;
    bool tecAberto;
    Canvas barraTela;
    TextBlock barraNome, barraSub, barraHora;
    StackPanel barraDicas;
    readonly List<Presa> presas = new List<Presa>();
    IntPtr web, discord, daFrente;
    bool outro, noDiscord, dentro, cheia, clicando, direito, soltar, voltando, fechou;
    string exeApp;
    HashSet<IntPtr> antesApp;
    DateTime limite, olhar, olharVideo, voltou;
    bool appSemFoco;
    public static bool OcultarFaixas(bool carregando, IntPtr frente, IntPtr app, IntPtr console, IntPtr faixa)
    {
        return !carregando && (frente == IntPtr.Zero ||
               (frente != app && frente != console && frente != faixa));
    }
    Func<IntPtr> achar;
    double fx, fy, roda;
    TimeSpan passoR;
    double vx, vy, vr;
    int W0, H0;
    int AltBarra
    {
        get {
            return H0 * 64 / 1080;
        }
    }

    void AbrirNavegador()
    {
        if (web != IntPtr.Zero && Janelas.IsWindow(web) &&
            string.Equals(Janelas.Dono(web), IOPath.GetFileNameWithoutExtension(Web.Navegador() ?? "?"),
                          StringComparison.OrdinalIgnoreCase))
        {
            outro = false;
            noDiscord = false;
            exeApp = Janelas.Dono(web);
            nomeApp = presas.Where(x => x.H == web).Select(x => x.Nome).FirstOrDefault() ?? "Navegador";
            Entrar(web);
        }
        else
            Pesquisar();
    }
    void Pesquisar()
    {
        AbrirTeclado("");
    }
    string sobre;
    IntPtr jogoAtras; // aberto por cima de um jogo: sair volta para ele
    // O jogo de baixo fechou: esta tela sai tambem e o modo console volta inteiro.
    System.Diagnostics.Process jogoProc;
    bool semProc, saiuJogo;
    int semJogo;
    void OlharJogo()
    {
        if (sobre == null || jogoAtras == IntPtr.Zero || Janelas.IsWindow(jogoAtras))
        {
            if (jogoProc == null && jogoAtras != IntPtr.Zero && !semProc)
            {
                semProc = true;
                uint p;
                Janelas.GetWindowThreadProcessId(jogoAtras, out p);
                try
                {
                    jogoProc = System.Diagnostics.Process.GetProcessById((int)p);
                    if (jogoProc.HasExited)
                        jogoProc = null;
                }
                catch (Exception)
                {
                    jogoProc = null;
                }
            }
            semJogo = 0;
            return;
        }
        // Jogo encerrado: sai na hora. Se so a janela sumiu, meio segundo basta para o jogo que troca de
        // janela.
        bool acabou = false;
        try
        {
            acabou = jogoProc != null && jogoProc.HasExited;
        }
        catch (Exception)
        {
        }
        semJogo++;
        if (saiuJogo || semJogo < (acabou ? 2 : 20))
            return;
        saiuJogo = true;
        if (dentro)
            SairDoApp();
        Close();
    }
    // Botao que a pessoa pos no menu do jogo: um programa ou um site.
    void AbrirEscolhido()
    {
        try
        {
            var p = File.ReadAllText(IOPath.Combine(dir, "menu_abrir.txt")).Split('\t');
            if (p.Length != 2 || p[1] == "")
            {
                Close();
                return;
            }
            if (p[1].StartsWith("http", StringComparison.OrdinalIgnoreCase))
                AbrirSite(p[1]);
            else
                AbrirPrograma(p[0], p[1], null);
        }
        catch (IOException)
        {
            Close();
        }
    }
    void SobreJogo()
    {
        casa.Opacity = 1;
        frente.Opacity = 0;
        if (sobre == "discord")
            AbrirDiscord();
        else if (sobre == "spotify")
            AbrirSpotify();
        else if (sobre == "remoto")
            AbrirSite(Partilha.ACESSO);
        else if (sobre == "escolhido")
            AbrirEscolhido();
        else
            VerApps();
    }
    void Partilhar()
    {
        Sumir(telaApps, 260);
        Painel("partilhar", "Compartilhar a tela", null);
        if (Web.Discord() != null)
            Por("Discord",
                () =>
                {
                    Fechar();
                    AbrirDiscord();
                },
                "Discord", "Mostre o jogo na chamada com os amigos");
        Por("Outra TV, sem fio",
            () =>
            {
                Fechar();
                VerApps();
                Partilha.SemFio();
            },
            "Tela", "Abre a lista de telas do Windows");
        if (Partilha.Remoto() && Web.Navegador() != null)
            Por("Outro aparelho, pela internet",
                () =>
                {
                    Fechar();
                    AbrirSite(Partilha.ACESSO);
                },
                "Link", "Pelo acesso remoto do Google");
        if (Partilha.Obs() != null)
            Por("OBS",
                () =>
                {
                    Topmost = false;
                    Partilha.AbrirObs();
                    Close();
                },
                "Gravar", "Para gravar ou transmitir ao vivo");
        PeDoPainel();
    }
    void AbrirSite(string u)
    {
        var exe = Web.Navegador();
        if (exe == null || u == null)
            return;
        nomeApp = sites.Where(s => u.StartsWith(s[1])).Select(s => s[0]).FirstOrDefault() ?? "Navegador";
        exeApp = IOPath.GetFileNameWithoutExtension(exe);
        var ja = new HashSet<IntPtr>(Janelas.De(exeApp));
        antesApp = ja;
        noDiscord = outro = false;
        Abrindo(nomeApp == "Navegador" ? "Abrindo o navegador" : "Abrindo " + nomeApp, exe,
                "--app=\"" + u.Replace("\"", "%22") + "\"",
                () => Janelas.De(exeApp).FirstOrDefault(h => !ja.Contains(h)), 30);
    }
    void AbrirDiscord()
    {
        if (Web.Discord() == null)
        {
            AbrirSite("https://discord.com/app");
            return;
        }
        exeApp = "Discord";
        noDiscord = true;
        outro = false;
        Func<IntPtr> f = () =>
            Janelas.De("Discord").FirstOrDefault(h => !Janelas.Titulo(h).Contains("Updater"));
        var h0 = f();
        antesApp = new HashSet<IntPtr>(Janelas.De("Discord"));
        if (h0 != IntPtr.Zero)
        {
            Entrar(h0);
            return;
        }
        Abrindo("Abrindo o Discord", Web.Discord(), "--processStart Discord.exe", f, 60);
    }
    void Abrindo(string s, string exe, string args, Func<IntPtr> f, int seg, bool concha = false)
    {
        if (!dentro && Mapa.Teste == null && !Coberto)
        { // primeiro a tela de carregamento cobre tudo, depois o programa abre
            Pedido.Mandar(dir, "app", "1");
            Painel("abrindoapp", s, null);
            PeDoPainel();
            AbrirCortina(s, exe);
            var minha = tampa;
            var t =
                new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(360) };
            t.Tick += (o, e) =>
            {
                t.Stop();
                if (tampa == minha && modo == "abrindoapp")
                    Abrindo(s, exe, args, f, seg, concha);
            };
            t.Start();
            return;
        }
        Pedido.Mandar(dir, "app", "1");
        try
        {
            if (concha || solta)
                Topmost = false;
            quieto = false;
            Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = concha });
        }
        catch (Exception x)
        {
            Falhou(x.Message);
            return;
        }
        achar = f;
        limite = DateTime.Now.AddSeconds(seg);
        if (!dentro && !Coberto)
        {
            Painel("abrindoapp", s, null);
            PeDoPainel();
            AbrirCortina(s, exe);
        }
    }
    bool quieto;
    DateTime entrou, instalandoDesde;
    string instalandoId; // quieto: a janela trocou de lugar sozinha; se nao voltar, so sai do programa
    void Falhou(string s)
    {
        Toque.Tocar("erro");
        achar = null;
        instalandoId = null;
        solta = daBib = daCam = false;
        TirarCortina(300);
        Pedido.Mandar(dir, "app", "0");
        if (dentro)
            SairDoApp();
        Painel("aviso", "Não consegui abrir", s);
        PeDoPainel();
    }
    void Procurar()
    {
        if (Janelas.NaSegura())
        {
            Topmost = false;
            if (Coberto)
                TirarCortina(120);
            limite = DateTime.Now.AddSeconds(20);
            return;
        }
        if (instalandoId != null && Contas.Andamento(instalandoId) >= 0)
        {
            achar = null;
            instalandoId = null;
            solta = daBib = false;
            TirarCortina(200);
            Pedido.Mandar(dir, "app", "0");
            Fechar();
            VerStandby();
            return;
        }
        var h = achar();
        if (h != IntPtr.Zero)
        {
            achar = null;
            instalandoId = null;
            if (outro && Intocavel(h))
            {
                Pedido.Mandar(dir, "app", "0");
                if (dentro)
                    SairDoApp();
                Topmost = false;
                Focar(h);
                if (Coberto)
                {
                    fora = h;
                    Carregar(h, antesApp != null && antesApp.Contains(h));
                }
                Esperar(() => Janelas.Aparece(h) && !Janelas.IsIconic(h), false);
                return;
            }
            var velha = web;
            if (outro)
                exeApp = Janelas.Dono(h);
            Entrar(h);
            if (!noDiscord && !outro && velha != IntPtr.Zero && velha != h)
            {
                var pv = presas.FirstOrDefault(x => x.H == velha);
                presas.RemoveAll(x => x.H == velha);
                if (pv != null)
                {
                    if (pv.Nossa)
                        Janelas.Fechar(velha);
                    else
                        Janelas.Devolver(velha, pv.Antes);
                }
            }
        }
        else if (DateTime.Now > limite && quieto)
        {
            quieto = false;
            achar = null;
            instalandoId = null;
            SairDoApp();
        }
        else if (DateTime.Now > limite)
            Falhou("O programa demorou demais para abrir. Tente de novo.");
    }

    void Entrar(IntPtr h)
    {
        Pedido.Mandar(dir, "app", "1");
        Sumir(veu, 260);
        if (!Coberto || solta)
            TirarCortina(
                solta ? 180 : 520); /* a tela de aplicativos fica pronta por baixo: na volta ela ja esta la */
        modo = "app";
        W0 = GetSystemMetrics(0);
        H0 = GetSystemMetrics(1);
        FecharTeclado();
        if (noDiscord)
            discord = h;
        else if (!solta && !outro)
            web = h;
        bots = Botoes.Ler(dir);
        botAntes = 0xFFFF;
        entrou = DateTime.Now;
        pula = false;
        if (!dentro)
        {
            dentro = true;
            soltar = true;
            clicando = direito = voltando = false;
            ctl.SoSetas = true;
            Topmost = false;
            Rato.EmUso = ctl.EmUso;
            Rato.Filtro(true);
            Cursor = System.Windows.Input.Cursors.Arrow;
            fx = XA + LA / 2;
            fy = H0 / 2;
            Rato.SetCursorPos((int)fx, (int)fy);
            passoR = TimeSpan.Zero;
            vx = vy = vr = 0;
            ratoNaMao = false;
            Comecou();
        }
        if (barra == null)
        {
            MontarBarra();
            barra = new Faixa(barraTela);
        }
        Prender(h);
        DicasDaBarra();
        Focar(h);
        ExibirBarra();
        if (Coberto)
            Carregar(h, antesApp.Contains(h));
        LigarFoco();
        OlharProprio(h);
    }
    // Aberto pelo menu do jogo, o Windows as vezes recusa a troca de janela; a tecla vazia libera.
    void Focar(IntPtr h)
    {
        if (Janelas.SetForegroundWindow(h) && Janelas.GetForegroundWindow() == h)
            return;
        keybd_event(0xE8, 0, 0, UIntPtr.Zero);
        keybd_event(0xE8, 0, 2, UIntPtr.Zero);
        Janelas.SetForegroundWindow(h);
    }
    // O programa entra logo abaixo da barra, nunca por cima dela.
    void Lugar()
    {
        if (!Coberto)
            Janelas.Acima = barra != null && barra.IsVisible && !solta ? barra.Alca : new IntPtr(-1);
    }
    void ExibirBarra()
    {
        if (barra == null) return;
        if (cheia || proprio && Janelas.Classe(daFrente) == "XboxAppDashboardWindow")
        {
            barra.Hide();
            if (contorno != null) contorno.Apagar();
            return;
        }
        barra.Em(XA, 0, LA, AltBarra);
        if (!Coberto && barra.IsVisible) Janelas.OrdenarBarra(daFrente, barra.Alca, Janelas.GetForegroundWindow());
    }
    void Prender(IntPtr h)
    {
        Lugar();
        if (presas.All(x => x.H != h))
            presas.Add(new Presa { Nome = NomeEmUso, H = h, Antes = Janelas.Guardar(h),
                                   Nossa = !antesApp.Contains(h) || nossos.Contains(h),
                                   Programa = outro || noDiscord });
        bool outraJan = daFrente != h;
        daFrente = h;
        appSemFoco = false;
        cheia = false;
        if (outraJan && dentro && foco != null)
            LigarFoco();
        if (solta)
        {
            if (Janelas.IsIconic(h))
                Janelas.Restaurar(h);
            Janelas.Centrar(h, W0, H0);
        }
        else if (Janelas.VideoInteiro(h))
            cheia = true;
        else if (voltaInteira)
        {
            cheia = true;
            Janelas.Inteira(h, W0, H0);
        }
        else
            Janelas.Encaixar(h, LA, H0, AltBarra, 0, XA);
        voltaInteira = false;
    }
    bool voltaInteira; // o video estava em tela cheia quando a pessoa saiu dele
    // Voltou para o console: os programas ficam recolhidos, sem aparecer atras. Um instante depois, para a
    // tela do console ja estar cobrindo.
    void Recolher()
    {
        var l = presas.Select(x => x.H).ToList();
        var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        t.Tick += (s, e) =>
        {
            t.Stop();
            if (dentro || Coberto)
                return;
            foreach (var h in l)
                if (Janelas.IsWindow(h) && !Janelas.IsIconic(h))
                    Janelas.Esconder(h);
            if (!IsActive && modo != "fora")
                Frente();
        };
        t.Start();
    }
    // Volta para a tela de aplicativos. O programa continua aberto, recolhido, com o som tocando.
    void SairDoApp()
    {
        if (!dentro)
            return;
        if (Coberto)
            TirarCortina(300);
        else
            Fotografar();
        dentro = aquiDeNovo = proprio = false;
        vezProprio++;
        if (solta)
        {
            solta = false;
            var ps = presas.FirstOrDefault(x => x.H == daFrente);
            presas.RemoveAll(x => x.H == daFrente);
            if (Janelas.Titulo(daFrente) == "Steam")
            {
                if (ps != null)
                    Janelas.Devolver(daFrente, ps.Antes);
                Janelas.Esconder(daFrente);
            }
            else
                Janelas.Fechar(daFrente);
        }
        Parou();
        PararFoco();
        Rato.Filtro(false);
        if (clicando)
            Rato.Botao(false);
        if (direito)
            Rato.Botao(false, true);
        clicando = direito = false;
        ctl.SoSetas = false;
        FecharTeclado();
        foreach (var p in presas)
        {
            Janelas.Lembrar(p.H, false);
            if (Janelas.IsWindow(p.H))
                Janelas.SetWindowPos(p.H, new IntPtr(-2), 0, 0, 0, 0, 0x13);
        }
        Pedido.Mandar(dir, "app", "0");
        Cursor = System.Windows.Input.Cursors.None;
        mouseVisto = false;
        if (sobre == "discord" || sobre == "remoto" || sobre == "spotify" || sobre == "escolhido")
        {
            Close();
            return;
        }
        Topmost = true;
        Frente();
        mexeu = DateTime.Now;
        VoltarDosApps();
        if (modo == "apps")
        {
            telaApps.BeginAnimation(OpacityProperty, null);
            telaApps.Opacity = 1;
        } /* sem isto a arte do jogo aparecia por tras no caminho */
        Recolher();
        if (barra != null)
        {
            var ba = barra;
            Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,
                                   (Action)(() =>
                                            {
                                                if (!dentro)
                                                    ba.Hide();
                                            }));
        }
    }
    // Fechou o console: fecha junto tudo que ele abriu, e o que ja era da pessoa volta para onde estava. Com
    // um jogo abrindo, so a pagina fecha; a musica e a conversa seguem, e ficam anotadas para fechar depois.
    readonly HashSet<IntPtr> nossos = new HashSet<IntPtr>();
    string ArqNossos
    {
        get {
            return IOPath.Combine(dir, "nossos.txt");
        }
    }
    public static List<IntPtr> LerNossos(string arq, Func<IntPtr, string> dono)
    {
        var l = new List<IntPtr>();
        try
        {
            if (File.Exists(arq))
                foreach (var p in File.ReadAllLines(arq).Select(x => x.Split('\t')).Where(x => x.Length == 2))
                {
                    long n;
                    if (long.TryParse(p[0], out n) && p[1] != "" && dono(new IntPtr(n)) == p[1])
                        l.Add(new IntPtr(n));
                }
        }
        catch (IOException)
        {
        }
        return l;
    }
    void GuardarNossos(IEnumerable<IntPtr> l)
    {
        try
        {
            var t = l.Where(Janelas.IsWindow)
                        .Distinct()
                        .Select(h => h.ToInt64() + "\t" + Janelas.Dono(h))
                        .ToArray();
            if (t.Length > 0)
                File.WriteAllLines(ArqNossos, t);
            else if (File.Exists(ArqNossos))
                File.Delete(ArqNossos);
        }
        catch (IOException)
        {
        }
    }
    public static bool Fecha(bool nossa, bool programa, bool jogo, bool porCima)
    {
        return nossa && !porCima && (!jogo || !programa);
    }
    void SoltarApps(bool jogo)
    {
        if (fechou)
            return;
        fechou = true;
        Parou();
        Rato.Filtro(false);
        if (barra != null)
            barra.Close();
        if (faixaTec != null)
            faixaTec.Close();
        if (contorno != null)
            contorno.Close();
        var ficam = new List<IntPtr>(nossos);
        foreach (var p in presas)
            if (Janelas.IsWindow(p.H))
            {
                if (Fecha(p.Nossa, p.Programa, jogo, sobre != null))
                {
                    Janelas.Fechar(p.H);
                    ficam.Remove(p.H);
                }
                else
                {
                    Janelas.Devolver(p.H, p.Antes);
                    if (sobre != null)
                        Janelas.Esconder(p.H); /* fica recolhido: solto atras do jogo, o Windows o traria para
                                                  a frente quando o jogo fechasse */
                    if (p.Nossa)
                        ficam.Add(p.H);
                }
            }
        if (jogo || sobre != null)
            GuardarNossos(ficam);
        else
        {
            foreach (var h in ficam.Distinct())
                Janelas.Fechar(h);
            GuardarNossos(new IntPtr[0]);
        }
        if (presas.Count > 0)
            Pedido.Mandar(dir, "app", "0");
    }

    // Por cima do jogo, o Spotify ocupa so o lado direito: o jogo continua aparecendo.
    bool DeLado
    {
        get {
            return false;
        }
    }
    public static int Lateral(int w)
    {
        return (int)(w * 0.46);
    }
    // O Spotify tem uma largura minima. Se ele ja estava aberto, a faixa cresce ate essa largura, para nada
    // ficar cortado.
    int minimoLado = -1;
    int LA
    {
        get {
            return Largo(W0);
        }
    }
    int Largo(int w)
    {
        if (!DeLado)
            return w;
        if (minimoLado < 0)
        {
            var h = Janelas.De("Spotify").FirstOrDefault();
            minimoLado = h == IntPtr.Zero ? 0 : Janelas.LarguraMinima(h);
        }
        return Math.Min(w, Math.Max(Lateral(w), minimoLado));
    }
    // Aberto por aqui, ele ja nasce numa escala em que tudo cabe na faixa do lado, sem mexer em nenhuma
    // configuracao dele.
    static string EscalaSpotify(string alvo)
    {
        if (alvo == null || !alvo.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            return "";
        int lg;
        double dpi = Janelas.EscalaDaTela(out lg), e = Math.Floor(Lateral(lg) / 8.0) / 100;
        return e < 1 || e >= dpi ? ""
                                 : "--force-device-scale-factor=" +
                                       e.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    }
    int XA
    {
        get {
            return W0 - LA;
        }
    }
    void MontarBarra()
    {
        double lt = DeLado ? 1920.0 * LA / W0 : 1920;
        barraTela = new Canvas { Width = lt, ClipToBounds = true, Height = 64,
                                 Background = new SolidColorBrush(Color.FromRgb(24, 15, 13)) };
        var m = Abertura.Marca(28);
        Por(m, 44, 17);
        barraTela.Children.Add(m);
        var ri = new Rectangle { Width = 1, Height = 20, Fill = Branco(0.18) };
        Por(ri, 90, 22);
        barraTela.Children.Add(ri);
        var be = new Rectangle { Width = 1920, Height = 1, Fill = Branco(0.1) };
        Por(be, 0, 63);
        barraTela.Children.Add(be);
        var n = Lado();
        n.Width = DeLado ? 190 : 510;
        barraNome = Texto(21, FontWeights.SemiBold);
        barraNome.MaxWidth = DeLado ? 180 : 500;
        barraNome.TextTrimming = TextTrimming.CharacterEllipsis;
        barraSub = Texto(19, FontWeights.Normal);
        barraSub.Opacity = 0.5;
        barraSub.MaxWidth = 440;
        barraSub.TextTrimming = TextTrimming.CharacterEllipsis;
        barraSub.Margin = new Thickness(16, 2, 0, 0);
        n.Children.Add(barraNome);
        n.Children.Add(barraSub);
        Por(n, 110, 16);
        barraTela.Children.Add(n);
        var g = new Grid { Width = 1250, Height = 64 };
        barraDicas = Lado();
        barraDicas.HorizontalAlignment = HorizontalAlignment.Right;
        barraDicas.VerticalAlignment = VerticalAlignment.Center;
        barraDicas.Margin = new Thickness(0, 0, 88, 0);
        g.Children.Add(barraDicas);
        barraHora = Texto(20, FontWeights.Normal);
        barraHora.Opacity = 0.7;
        barraHora.HorizontalAlignment = HorizontalAlignment.Right;
        barraHora.Margin = new Thickness(0, 17, 0, 0);
        g.Children.Add(barraHora);
        Por(g, lt - 1294, 0);
        barraTela.Children.Add(g);
        barraHora.Text = DateTime.Now.ToString("HH:mm");
    }
    void DicasDaBarra()
    {
        barraDicas.Children.Clear();
        Action<Tecla, string> d = (t, s) =>
        {
            Dica(barraDicas, t, s);
            ((FrameworkElement)barraDicas.Children[barraDicas.Children.Count - 1]).Margin =
                new Thickness(0, 0, 20, 0);
        };
        if (tecAberto)
            return; /* as dicas estao no pe do teclado */
        if (proprio)
        {
            d(Tecla.PS, "Menu do TelaJogos");
            return;
        }
        Action<string, string> a = (acao, s) =>
        {
            var t = bots.Onde(acao);
            if (t != Tecla.Nada)
                d(t, s);
        };
        if (solta)
        {
            d(Tecla.Ok, "Clicar");
            d(Tecla.Voltar, "Cancelar");
            return;
        }
        bool mo = ComFoco;
        if (DeLado)
        {
            a("Clicar", mo ? "Escolher" : "Clicar");
            a("Voltar", "Voltar");
            a("Moldura ou ponteiro", bots.Moldura ? "Mouse" : "Moldura");
            d(Tecla.Criar, "Sair");
            return;
        }
        a("Clicar", mo ? "Escolher" : "Clicar");
        if (mo)
        {
            d(Tecla.L1, "");
            d(Tecla.R1, "Mudar de área");
        }
        if (!noDiscord)
            a("Voltar", "Voltar");
        if (!mo)
            a("Teclado", "Teclado");
        if (noDiscord)
            a("Pesquisar", "Ir para");
        else
            a("Pesquisar", "Pesquisar");
        a("Tocar ou pausar", noDiscord ? "Microfone" : "Pausar");
        if (NoSpotify && !mo)
            a("Próximo", "Próxima");
        a("Moldura ou ponteiro", bots.Moldura ? "Mouse" : "Moldura");
        d(Tecla.Criar, "Sair");
    }

    void AbrirTeclado(string campo, Action<string> b = null)
    {
        busca = b;
        if (W0 == 0 || !dentro)
        {
            W0 = GetSystemMetrics(0);
            H0 = GetSystemMetrics(1);
        }
        if (tec == null)
        {
            tec = new Teclado();
            tec.Digita = Rato.Texto;
            tec.Apaga = () => Rato.Tecla(8);
            tec.Entra = () =>
            {
                if (tec.Campo == null)
                {
                    Rato.Tecla(13);
                    return;
                }
                if (aoMandar != null)
                {
                    var tx = tec.Campo.Trim();
                    if (tx == "")
                    {
                        Toque.Tocar("erro");
                        return;
                    }
                    var fm = aoMandar;
                    FecharTeclado();
                    fm(tx);
                    return;
                }
                if (aoEntrar != null)
                {
                    var en = Web.Endereco(tec.Campo);
                    if (en == null || Web.Pesquisa(en))
                    {
                        Toque.Tocar("erro");
                        return;
                    }
                    var fe = aoEntrar;
                    FecharTeclado();
                    fe(en);
                    return;
                }
                if (busca != null)
                {
                    FecharTeclado();
                    return;
                }
                var u = Web.Endereco(tec.Campo);
                if (u == null)
                    return;
                FecharTeclado();
                Web.Lembrar(dir, u);
                AbrirSite(u);
            };
            tec.Mudou = s =>
            {
                if (busca != null)
                    busca(s);
            };
            tec.Sugerir = SugerirPalavras;
            faixaTec = new Faixa(tec.Tela);
        }
        tec.Fala = falaTec;
        falaTec = null;
        tec.Busca = b != null;
        tec.Previa = dentro && campo == null;
        tec.Ver(true, false, "", "|", true);
        tec.Abrir(campo);
        DicasDoTeclado();
        tecAberto = true;
        ctl.SoSetas = false;
        faixaTec.Em(0, H0 - AltTec, W0, AltTec);
        if (dentro && !cheia)
            Janelas.Encaixar(daFrente, LA, Chao, AltBarra, 0, XA);
        if (barraDicas != null)
            DicasDaBarra();
        Acompanhar();
    }
    static readonly string[] PALAVRAS_COMUNS = {
        "RPG",        "Ação",        "Aventura",     "Estratégia", "Corrida",
        "Indie",      "Simulação",   "Esportes",     "Terror",     "Cooperativo",
        "Zerar",      "Com amigos",  "Favoritos",    "youtube.com","twitch.tv",
        "tiktok.com", "discord.com", "google.com"
    };
    List<string> SugerirPalavras(string texto)
    {
        var q = Livro.Simples(texto);
        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var inicio = new List<string>();
        var meio = new List<string>();
        Action<string> testar = s =>
        {
            if (string.IsNullOrEmpty(s) || !vistos.Add(s))
                return;
            var ns = Livro.Simples(s);
            if (q == "")
            {
                if (inicio.Count < 5)
                    inicio.Add(s);
                return;
            }
            if (ns == q)
                return;
            if (ns.StartsWith(q))
                inicio.Add(s);
            else if (ns.Contains(q))
                meio.Add(s);
        };
        if (q != "")
        {
            if (todas != null)
                foreach (var f in todas)
                    if (f != null && f.G != null)
                        testar(f.G.Titulo);
            if (livros != null)
                foreach (var lv in livros)
                    if (lv != null)
                        testar(lv.Nome);
        }
        foreach (var p in PALAVRAS_COMUNS)
            testar(p);
        return inicio.Concat(meio).Take(5).ToList();
    }
    int AltTec
    {
        get {
            return (int)(H0 * tec.Alt / 1080);
        }
    }
    int Chao
    {
        get {
            return tecAberto && tec.Campo == null ? H0 - AltTec : H0;
        }
    } // digitando na pagina, ela encolhe para o campo de texto nao ficar atras do teclado
    void DicasDoTeclado()
    {
        tec.Pe.Children.Clear();
        Dica(tec.Pe, Tecla.Ok, "Digitar");
        Dica(tec.Pe, Tecla.Quadrado, "Apagar");
        Dica(tec.Pe, Tecla.Triangulo, "Espaço");
        Dica(tec.Pe, Tecla.L1, "Maiúscula");
        Dica(tec.Pe, Tecla.R1, "Símbolos");
        if (tec.Campo == null)
            Dica(tec.Pe, Tecla.R2, "Enviar");
        Dica(tec.Pe, Tecla.Opcoes,
             tec.Fala != null    ? tec.Fala[2]
             : tec.Busca         ? "Pronto"
             : tec.Campo != null ? "Abrir"
                                 : "Enviar");
        Dica(tec.Pe, Tecla.Voltar, "Fechar", true);
    }
    void FecharTeclado()
    {
        aoEntrar = null;
        aoMandar = null;
        if (!tecAberto)
            return;
        tecAberto = false;
        PararLeitor();
        if (contorno != null)
            contorno.Apagar();
        if (dentro && !cheia && Janelas.IsWindow(daFrente))
            Janelas.Encaixar(daFrente, LA, H0, AltBarra, 0, XA);
        ctl.SoSetas = dentro;
        faixaTec.Hide();
        if (dentro && foco != null && bots.Moldura)
        {
            Estacionar();
            foco.Clicou(false, new Point(0, 0));
        }
        if (barraDicas != null)
            DicasDaBarra();
    }
    void NoTeclado(Tecla t)
    {
        if (t == Tecla.Voltar)
        {
            FecharTeclado();
            return;
        }
        if (t == Tecla.Criar)
        {
            if (dentro)
                SairDoApp();
            else
                FecharTeclado();
            return;
        }
        Toque.Tocar("digitar");
        tec.Usar(t);
        if (leitor != null)
            leitor.Agora();
    }
    // Teclado de verdade na linha de endereco.
    bool TeclaReal(System.Windows.Input.Key k)
    {
        if (!tecAberto || tec.Campo == null || dentro)
            return false;
        if (k == System.Windows.Input.Key.Enter)
            tec.Usar(Tecla.Opcoes);
        else if (k == System.Windows.Input.Key.Escape)
            FecharTeclado();
        else if (k == System.Windows.Input.Key.Back)
            tec.Apagar();
        else if (k == System.Windows.Input.Key.Space)
            tec.Escrever(" ");
        else
            return false;
        return true;
    }

    // Um passo por quadro da tela: ponteiro, rolagem e botoes.
    void Passo(double dt)
    {
        var agora = DateTime.Now;
        if (!solta && dentro && agora >= olharVideo)
        {
            olharVideo = agora.AddMilliseconds(50);
            bool foraApp = OcultarFaixas(Coberto, Janelas.GetForegroundWindow(), daFrente, Alca0,
                                          barra == null ? IntPtr.Zero : barra.Alca);
            if (foraApp != appSemFoco || (!foraApp && !proprio && cheia != Janelas.VideoInteiro(daFrente)) ||
                (!foraApp && proprio && !cheia && Janelas.VideoInteiro(daFrente))) olhar = agora;
        }
        if (agora >= olhar)
        {
            olhar = agora.AddMilliseconds(250);
            if (!Vigiar())
                return;
        }
        var x = ctl.Olhar();
        var novas = ctl.Novas();
        if (AvisoFone.Aberto)
        {
            botAntes = x.Bot;
            soltar = true;
            return;
        }
        if (sonyAntes != ctl.Sony)
            TrocouControle();
        if (!x.Tem && prova0 == null)
            return;
        if (x.Mexeu)
        {
            mexeu = tocou = agora;
            SetThreadExecutionState(1 | 2);
        }
        if (Coberto)
        {
            if (novas.Contains(Tecla.Voltar) || novas.Contains(Tecla.Criar))
                SairDoApp();
            botAntes = x.Bot;
            soltar = true;
            return;
        }
        var fr = Janelas.GetForegroundWindow();
        if (proprio)
        {
            if (fr != daFrente &&
                string.Equals(Janelas.Dono(fr), "GameBar", StringComparison.OrdinalIgnoreCase))
            {
                Janelas.Fechar(fr);
                Focar(daFrente);
            }
            botAntes = x.Bot;
            soltar = true;
            if (novas.Contains(Tecla.PS))
                Apertar(Tecla.PS);
            return;
        } // o controle e do programa; o PS continua daqui
        if (fr != daFrente && fr != Alca0 && (barra == null || fr != barra.Alca))
        {
            // Outra janela pode usar o mesmo navegador. Não enviar cliques ou texto para ela.
            if (clicando) { clicando = false; Rato.Botao(false); }
            if (direito) { direito = false; Rato.Botao(false, true); }
            botAntes = x.Bot;
            soltar = true;
            vx = vy = vr = roda = 0;
            if (novas.Contains(Tecla.PS))
                Apertar(Tecla.PS);
            else if (novas.Contains(Tecla.Criar))
                SairDoApp();
            return;
        } // outro programa na frente, como a sobreposicao da Steam: o controle e dele
        int novo = x.Bot & ~botAntes;
        botAntes = x.Bot;
        bool clique = solta ? x.Ok : bots.Ap(x.Bot, "Clicar"), outroClique = bots.Ap(x.Bot, "Clique direito"),
             volta = solta ? x.Voltar : bots.Ap(x.Bot, "Voltar");
        double rx = x.Rx, ry = x.Ry;
        if (ry != 0 && !ComFoco)
            Largou();
        vr = Embalo(vr, ry * Math.Abs(ry) * 2600, dt, ry == 0 ? 7 : 14);
        roda -= vr * dt;
        if (Math.Abs(roda) >= 8)
        {
            int r = (int)roda;
            roda -= r;
            if (ComFoco)
            {
                var fo = foco.Aqui;
                Janelas.Rolar(daFrente, (int)(fo.X + fo.Width / 2),
                              (int)Math.Max(AltBarra + 40, Math.Min(H0 - 40, fo.Y + fo.Height / 2)), r);
                foco.Rolou();
            }
            else
                Rato.Roda(r);
        }
        if (tecAberto)
        {
            foreach (var t in novas)
            {
                NoTeclado(t);
                if (!dentro)
                    return;
            }
            soltar = true;
            return;
        }
        OlharRato(x.Mexeu);
        bool mold = ComFoco;
        ctl.SoSetas = !mold;
        if (mold)
        {
            NoFoco(dt, clique, outroClique, volta, novo, novas, agora);
            return;
        }
        if (bots.Moldura && cheia && !solta)
        {
            if (contorno != null)
                contorno.Apagar();
            if (clique && !clicando)
            {
                fx = W0 / 2;
                fy = H0 / 2;
                Rato.SetCursorPos((int)fx, (int)fy);
                guardaMouse = agora.AddMilliseconds(400);
            }
            else if (guardaMouse != DateTime.MinValue && agora > guardaMouse && !clique && x.Lx == 0 &&
                     x.Ly == 0)
                Estacionar();
        }
        double f = Math.Sqrt(x.Lx * x.Lx + x.Ly * x.Ly), v = (120 + 1500 * f * f) * H0 / 1080.0 * bots.Passo *
                                                             (bots.Ap(x.Bot, "Ponteiro lento") ? 0.3 : 1);
        if (f > 0)
            Largou();
        if (pula)
        {
            double pe = 1 - Math.Exp(-22 * dt);
            fx += (px - fx) * pe;
            fy += (py - fy) * pe;
            if (Math.Abs(px - fx) + Math.Abs(py - fy) < 0.7 || clique)
            {
                fx = px;
                fy = py;
                pula = false;
            }
            Rato.SetCursorPos((int)Math.Round(fx), (int)Math.Round(fy));
        }
        vx = Embalo(vx, x.Lx * v, dt, 26);
        vy = Embalo(vy, x.Ly * v, dt, 26);
        if (clique || outroClique)
        {
            if (f == 0)
                vx = vy = 0;
        }
        if (vx != 0 || vy != 0)
        {
            Rato.PT p;
            Rato.GetCursorPos(out p);
            if (Math.Abs(p.x - (int)fx) > 2 || Math.Abs(p.y - (int)fy) > 2)
            {
                fx = p.x;
                fy = p.y;
            }
            fx = Math.Max(cheia ? 0 : XA, Math.Min(W0 - 1, fx + vx * dt));
            fy = Math.Max(0, Math.Min(H0 - 1, fy + vy * dt));
            Rato.SetCursorPos((int)fx, (int)fy);
        }
        if (soltar)
        {
            if (!clique && !volta)
                soltar = false;
        }
        else
        {
            if (clique != clicando)
            {
                clicando = clique;
                bool texto = !clique && Rato.EmTexto();
                Rato.Botao(clique);
                if (!clique && contorno != null)
                    contorno.Apagar();
                if (texto)
                {
                    AbrirTeclado(null);
                    return;
                }
            }
            if (outroClique != direito)
            {
                direito = outroClique;
                Rato.Botao(outroClique, true);
            }
            if (volta && solta)
            {
                SairDoApp();
                return;
            }
            if (volta && !voltando)
            {
                voltando = true;
                voltou = agora;
            }
            else if (voltando && volta && (agora - voltou).TotalMilliseconds > 700)
            {
                voltando = false;
                soltar = true;
                FecharPagina();
                return;
            }
            else if (!volta && voltando)
            {
                voltando = false;
                if (noDiscord || cheia)
                    Rato.Tecla(0x1B);
                else
                    Rato.Tecla(0x25, 0x12);
            }
        }
        if (!solta && (x.Bot & 0xC00) != 0xC00)
            for (int k = 0; k < Botoes.N; k++)
                if ((novo & 1 << k) != 0)
                {
                    Fazer(bots.Faz[k]);
                    if (!dentro || tecAberto)
                        return;
                }
        foreach (var t in novas)
            if (t == Tecla.PS || t == Tecla.Criar || t == Tecla.Cima || t == Tecla.Baixo || t == Tecla.Esq ||
                t == Tecla.Dir)
            {
                Apertar(t);
                if (!dentro || tecAberto)
                    return;
            }
    }
    // Chega na velocidade pedida aos poucos, em vez de num tranco; perto de zero, para de vez.
    static double Embalo(double v, double quer, double dt, double forca)
    {
        v = quer + (v - quer) * Math.Exp(-forca * dt);
        return quer == 0 && Math.Abs(v) < 6 ? 0 : v;
    }
    void Apertar(Tecla t)
    {
        if (t == Tecla.PS)
            AbertosDoApp();
        else if (t == Tecla.Criar)
            SairDoApp();
        else if (t == Tecla.Cima || t == Tecla.Baixo || t == Tecla.Esq || t == Tecla.Dir)
            Pular(t);
        else
            Fazer(bots.De(t));
    }
    bool NoSpotify
    {
        get {
            return outro && string.Equals(exeApp, "Spotify", StringComparison.OrdinalIgnoreCase);
        }
    }
    // A mesma acao, do jeito que cada programa entende.
    void Fazer(string a)
    {
        if (a == "Teclado")
            AbrirTeclado(null);
        else if (a == "Pesquisar")
        {
            if (noDiscord || NoSpotify)
            {
                Rato.Tecla(0x4B, 0x11);
                AbrirTeclado(null);
            }
            else
            {
                acharBusca = true;
                AbrirTeclado(null);
            }
        }
        else if (a == "Tocar ou pausar")
        {
            if (noDiscord)
                Rato.Tecla(0x4D, 0x11, 0x10);
            else
                Rato.Tecla(0xB3);
        }
        else if (a == "Anterior")
        {
            if (noDiscord)
                Rato.Tecla(0x26, 0x12);
            else if (NoSpotify)
                Rato.Tecla(0xB1);
            else
                Rato.Tecla(0xBD, 0x11);
        }
        else if (a == "Próximo")
        {
            if (noDiscord)
                Rato.Tecla(0x28, 0x12);
            else if (NoSpotify)
                Rato.Tecla(0xB0);
            else
                Rato.Tecla(0xBB, 0x11);
        }
        else if (a == "Tela cheia")
            Rato.Tecla(0x46);
        else if (a == "Atualizar")
            Rato.Tecla(0x74);
        else if (a == "Moldura ou ponteiro")
            AlternarMoldura();
        else if (a == "Baixar o volume")
            Rato.Tecla(0xAE);
        else if (a == "Aumentar o volume")
            Rato.Tecla(0xAF);
    }
    // Setas: pulam para o botao mais perto. Em filme de tela cheia, ou onde o programa nao mostra os botoes,
    // valem como as do teclado.
    int botAntes;
    bool pula;
    double px, py;
    Contorno contorno;
    void Largou()
    {
        pula = false;
        if (contorno != null)
            contorno.Apagar();
    }
    void Pular(Tecla t)
    {
        int vk = t == Tecla.Cima ? 0x26 : t == Tecla.Baixo ? 0x28 : t == Tecla.Esq ? 0x25 : 0x27;
        if (!bots.Pula || cheia || solta)
        {
            Rato.Tecla(vk);
            return;
        }
        var h = daFrente;
        int x = (int)(pula ? px : fx), y = (int)(pula ? py : fy);
        Pulo.Pedir(h, x, y, t, AreaDoApp,
                   (r, n) =>
                       Dispatcher.BeginInvoke((Action)(() =>
                                                       {
                                                           if (!dentro || tecAberto || h != daFrente || cheia)
                                                               return;
                                                           if (n < 3)
                                                           {
                                                               Rato.Tecla(vk);
                                                               return;
                                                           }
                                                           if (r.IsEmpty)
                                                           {
                                                               if (contorno != null)
                                                                   contorno.Apagar();
                                                               if (t == Tecla.Baixo || t == Tecla.Cima)
                                                                   vr += t == Tecla.Baixo ? 2600 : -2600;
                                                               return;
                                                           }
                                                           px = r.X + r.Width / 2;
                                                           py = r.Y + r.Height / 2;
                                                           pula = true;
                                                           vx = vy = 0;
                                                           if (contorno == null)
                                                               contorno = new Contorno();
                                                           contorno.Em(r);
                                                       })));
    }
    // Segurar voltar: fecha a pagina que o app abriu. Janela que ja era da pessoa so volta para o lugar.
    void FecharPagina()
    {
        var p = presas.FirstOrDefault(x => x.H == daFrente);
        if (p == null || noDiscord)
        {
            SairDoApp();
            return;
        }
        presas.Remove(p);
        if (p.Programa)
        {
            if (p.Nossa)
                Janelas.Fechar(p.H);
            else
                Janelas.Devolver(p.H, p.Antes);
            SairDoApp();
            return;
        }
        if (p.Nossa)
            Janelas.Fechar(p.H);
        else
            Janelas.Devolver(p.H, p.Antes);
        if (web == p.H)
            web = IntPtr.Zero;
        Anterior();
    }
    void Anterior()
    {
        var a = noDiscord ? null : presas.LastOrDefault(x => x.H != discord && Janelas.IsWindow(x.H));
        if (a == null)
        {
            SairDoApp();
            return;
        }
        web = a.H;
        Prender(a.H);
        Janelas.SetForegroundWindow(a.H);
    }
    IntPtr Alca0
    {
        get {
            return new WindowInteropHelper(this).Handle;
        }
    }
    // Quatro vezes por segundo: a janela ainda existe? entrou em tela cheia? abriu outra?
    bool Vigiar()
    {
        if (achar != null)
        {
            Procurar();
            return dentro;
        }
        if (!solta && !Janelas.Aparece(daFrente))
        {
            presas.RemoveAll(x => x.H == daFrente);
            if (outro)
            {
                var ex = exeApp;
                var nj = ProgramaAberto.Todos().FirstOrDefault(
                    p => string.Equals(Janelas.Dono(p.H), ex, StringComparison.OrdinalIgnoreCase) &&
                         Janelas.Grande(p.H));
                if (nj != null)
                {
                    Prender(nj.H);
                    Focar(nj.H);
                    return true;
                }
                if ((DateTime.Now - entrou).TotalSeconds < 20)
                {
                    var ja = antesApp;
                    quieto = true;
                    limite = DateTime.Now.AddSeconds(8);
                    achar = () => NovaJanela(ja, null);
                    return true;
                }
                SairDoApp();
                return false;
            }
            if (web == daFrente)
                web = IntPtr.Zero;
            Anterior();
            return dentro;
        }
        int w = GetSystemMetrics(0), a = GetSystemMetrics(1);
        if (w != W0 || a != H0)
        {
            W0 = w;
            H0 = a;
            if (tecAberto)
                faixaTec.Em(0, H0 - AltTec, W0, AltTec);
        }
        if (solta)
        {
            if (!Janelas.Aparece(daFrente))
            {
                var nv = Janelas.Pergunta(antesApp);
                if (nv != IntPtr.Zero && nv != daFrente)
                {
                    presas.RemoveAll(x => x.H == daFrente);
                    Prender(nv);
                    Focar(nv);
                }
                else
                {
                    SemSteam.Comecar(10);
                    SairDoApp();
                    return false;
                }
            }
            if (Janelas.IsIconic(daFrente))
                Janelas.Restaurar(daFrente);
            if ((Janelas.GetWindowLong(daFrente, -20) & 8) == 0)
                Janelas.Centrar(daFrente, W0, H0);
            if (Janelas.GetForegroundWindow() == Alca0)
                Focar(daFrente);
            barra.Em(XA, 0, LA, AltBarra);
            barraNome.Text = Janelas.Titulo(daFrente);
            barraSub.Text = "";
            barraHora.Text = DateTime.Now.ToString("HH:mm");
            return true;
        }
        var fr = Janelas.GetForegroundWindow();
        if (fr == Alca0 && !tecAberto && !Janelas.IsIconic(daFrente))
            Focar(daFrente);
        else if (fr != daFrente && Janelas.Boa(fr) &&
                 (outro || noDiscord || antesApp == null || !antesApp.Contains(fr) || presas.Any(p => p.H == fr)) &&
                 string.Equals(Janelas.Dono(fr), exeApp, StringComparison.OrdinalIgnoreCase))
        {
            Prender(fr);
            if (!noDiscord && !outro)
                web = fr;
        } // link que abriu em outra janela
        // Não subir a faixa ou a janela sobre outro app, inclusive diálogos da loja.
        appSemFoco = OcultarFaixas(Coberto, fr, daFrente, Alca0, barra.Alca);
        if (appSemFoco)
        {
            barra.Hide();
            if (tecAberto && faixaTec != null) faixaTec.Hide();
            if (foco != null) foco.Cheia(true);
            if (contorno != null) contorno.Apagar();
            return true;
        }
        cheia = Janelas.VideoInteiro(daFrente) || proprio && Janelas.Classe(daFrente) == "XboxAppDashboardWindow";
        if (foco != null)
            foco.Cheia(cheia);
        ExibirBarra();
        if (tecAberto && faixaTec != null && !faixaTec.IsVisible)
            faixaTec.Em(0, H0 - AltTec, W0, AltTec);
        if (!cheia)
        {
            Lugar();
            Janelas.Encaixar(daFrente, LA, Chao, AltBarra, puxa, XA);
            if (tecAberto)
                faixaTec.Em(0, H0 - AltTec, W0, AltTec);
            if (contorno != null)
                contorno.Subir();
        }
        var n = DeLado ? "Spotify" : Janelas.Titulo(daFrente);
        barraNome.Text = noDiscord ? "Discord" : n;
        barraSub.Text = noDiscord ? Regex.Replace(n, @"\s*-?\s*Discord$", "") : "";
        barraHora.Text = DateTime.Now.ToString("HH:mm");
        return true;
    }
    public static string[] TestarApps()
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
        var app = new IntPtr(10);
        var console = new IntPtr(11);
        var faixa = new IntPtr(12);
        ok("video: outra janela oculta barra e teclado sem perder a sessão",
           OcultarFaixas(false, new IntPtr(13), app, console, faixa) &&
           OcultarFaixas(false, IntPtr.Zero, app, console, faixa) &&
           !OcultarFaixas(false, app, app, console, faixa) &&
           !OcultarFaixas(false, faixa, app, console, faixa) &&
           !OcultarFaixas(true, new IntPtr(13), app, console, faixa));
        var tela = new System.Drawing.Rectangle(0, 0, 1920, 1080);
        ok("video: tela inteira e arredondamento", Janelas.CobreVideo(tela, tela) &&
           Janelas.CobreVideo(new System.Drawing.Rectangle(-1, 1, 1922, 1079), tela));
        var segunda = new System.Drawing.Rectangle(-3840, -320, 3840, 2160);
        ok("video: monitor 4K fora da origem", Janelas.CobreVideo(segunda, segunda));
        ok("video: TikTok com barra e janela maximizada preservam a navegacao",
           !Janelas.CobreVideo(new System.Drawing.Rectangle(0, 72, 1920, 1008), tela) &&
           !Janelas.CobreVideo(new System.Drawing.Rectangle(0, 0, 1920, 1040), tela));
        ok("abertos: o video volta sozinho quando o controle apaga",
           Sobrou(true, false, 0, 1) && Sobrou(true, true, 2.9, 3) && Sobrou(false, false, 0, 31) &&
               !Sobrou(true, true, 0.5, 5) && !Sobrou(false, false, 0, 5));
        {
            var la = new List<ProgramaAberto> { new ProgramaAberto { H = new IntPtr(1) },
                                                new ProgramaAberto { H = new IntPtr(2) },
                                                new ProgramaAberto { H = new IntPtr(3) } };
            ok("abertos: de onde a pessoa veio fica em primeiro",
               string.Join("", Primeiro(la, new IntPtr(3)).Select(a => a.H.ToInt64())) == "312" &&
                   string.Join("", Primeiro(la, IntPtr.Zero).Select(a => a.H.ToInt64())) == "123");
        }
        ok("fechar o console: fecha o que ele abriu e so isso",
           Fecha(true, false, false, false) && Fecha(true, true, false, false) &&
               !Fecha(false, true, false, false) && Fecha(true, false, true, false) &&
               !Fecha(true, true, true, false) && !Fecha(true, false, false, true));
        {
            var an = IOPath.Combine(IOPath.GetTempPath(),
                                    "telajogos_nossos_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            File.WriteAllText(an, "5\tSpotify\n6\tmsedge\nx\ty\n");
            var ln = LerNossos(an, h => h.ToInt64() == 5 ? "Spotify" : "outro");
            File.Delete(an);
            ok("fechar o console: nunca fecha janela que mudou de dono",
               ln.Count == 1 && ln[0].ToInt64() == 5);
        }
        ok("navegador: endereco, site e pesquisa",
           Web.Endereco("youtube.com") == "https://youtube.com/" &&
               Web.Endereco("http://a.com/x") == "http://a.com/x" &&
               Web.Endereco("gta 6 data") == "https://www.google.com/search?q=gta%206%20data" &&
               Web.Endereco("  ") == null);
        ok("navegador: so internet, nunca arquivo ou comando",
           Web.Pesquisa(Web.Endereco("file:///c:/x")) && Web.Pesquisa(Web.Endereco("javascript:alert(1)")) &&
               !Web.Endereco("a.com/\" --x").Contains("\""));
        var pt = IOPath.Combine(IOPath.GetTempPath(),
                                "telajogos_apps_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(pt);
        Web.Lembrar(pt, Web.Endereco("youtube.com/abc?x=1"));
        Web.Lembrar(pt, Web.Endereco("uma pesquisa"));
        for (int i = 0; i < 6; i++)
            Web.Lembrar(pt, "https://s" + i + ".com/");
        Web.Lembrar(pt, "https://s4.com/");
        var rec = Web.Recentes(pt);
        ok("navegador: lembra 5 sites, sem repetir e sem pesquisas",
           rec.Count == 5 && rec[0] == "s4.com" && rec[1] == "s5.com" && !rec.Any(x => x.Contains("google")));
        Directory.Delete(pt, true);
        var t = new Teclado();
        string saiu = "";
        t.Digita = s => saiu += s;
        t.Apaga = () => saiu += "<";
        t.Entra = () => saiu += "!";
        t.Abrir(null);
        foreach (var k in new[] { Tecla.Ok, Tecla.L1, Tecla.Dir, Tecla.Ok, Tecla.Ok, Tecla.Triangulo,
                                  Tecla.Quadrado, Tecla.Opcoes })
            t.Usar(k);
        ok("teclado: escreve, maiuscula vale para uma letra, apaga e confirma", saiu == "qWw <!");
        t.Abrir("");
        t.Usar(Tecla.Ok);
        t.Usar(Tecla.Triangulo);
        t.Usar(Tecla.Quadrado);
        t.Usar(Tecla.Baixo);
        t.Usar(Tecla.Esq);
        t.Usar(Tecla.Ok);
        ok("teclado: linha de endereco", t.Campo == "q/" && saiu == "qWw <!");
        t.Abrir(null);
        for (int i = 0; i < 3; i++)
            t.Usar(Tecla.Baixo);
        ok("teclado: desce ate a ultima linha e da a volta",
           t.Aqui == "abc" && new Func<bool>(() =>
                                             {
                                                 t.Usar(Tecla.Baixo);
                                                 return t.Aqui == "1";
                                             })());
        {
            double v = 0, m = 0;
            for (int i = 0; i < 100; i++)
            {
                double n = Embalo(v, 1000, 0.01, 26);
                m = Math.Max(m, n - v);
                v = n;
            }
            bool chegou = Math.Abs(v - 1000) < 2 && m < 260;
            for (int i = 0; i < 100; i++)
                v = Embalo(v, 0, 0.01, 26);
            ok("ponteiro: sai e para macio, sem escorregar", chegou && v == 0);
            var ml = new Mola { X = 0, Alvo = 100 };
            double maior = 0, ant = 0, salto = 0;
            for (int i = 0; i < 200; i++)
            {
                if (i == 10)
                    ml.Alvo = 200;
                ml.Passo(0.01);
                salto = Math.Max(salto, ml.X - ant);
                ant = ml.X;
                maior = Math.Max(maior, ml.X);
            }
            ok("mola: chega sem passar do ponto e emenda o movimento",
               ml.X == 200 && maior <= 200.001 && salto < 12 && ml.Parada);
        }
        ok("mouse: barra a Steam so com o controle em uso",
           Rato.Barrar(true, IntPtr.Zero, true) && !Rato.Barrar(true, IntPtr.Zero, false) &&
               !Rato.Barrar(false, IntPtr.Zero, true) && !Rato.Barrar(true, new IntPtr(0x7E1A), true));
        ok("steam instalar: reconhece janela de download e rejeita a janela principal",
           Janelas.Miuda(760, 520, 1920, 1080, "Instalar") &&
               Janelas.Miuda(920, 620, 1920, 1080, "Instalar - Jogo") &&
               !Janelas.Miuda(1010, 600, 1920, 1080, "Steam"));
        return o.ToArray();
    }
}
