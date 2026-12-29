// Com as duas telas ligadas, a pessoa pode ver um video em uma e jogar na outra. O que esta a mostra na outra
// tela nao fica lento, nao fecha e nao perde o som.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

static class OutraTela
{
    delegate bool Cada(IntPtr h, IntPtr l);
    [DllImport("user32.dll")]
    static extern bool EnumWindows(Cada f, IntPtr l);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")]
    static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClassNameW(IntPtr h, StringBuilder s, int n);
    [DllImport("dwmapi.dll")]
    static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int t);
    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr h, out Janelas.RET r);
    delegate bool CadaTela(IntPtr m, IntPtr d, IntPtr r, IntPtr l);
    [DllImport("user32.dll")]
    static extern bool EnumDisplayMonitors(IntPtr d, IntPtr r, CadaTela f, IntPtr l);
    [StructLayout(LayoutKind.Sequential)]
    struct MI
    {
        public int tam;
        public Janelas.RET tela, uso;
        public int f;
    }
    [DllImport("user32.dll")]
    static extern bool GetMonitorInfoW(IntPtr m, ref MI i);
    // Direto do Windows: a lista do .NET demora a saber que a tela principal mudou. A primeira e a principal.
    static List<Rectangle> Telas()
    {
        var l = new List<Rectangle>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero,
                            (m, d, r, x) =>
                            {
                                var i = new MI { tam = Marshal.SizeOf(typeof(MI)) };
                                if (GetMonitorInfoW(m, ref i))
                                    l.Insert((i.f & 1) != 0 ? 0 : l.Count,
                                             Rectangle.FromLTRB(i.tela.l, i.tela.t, i.tela.r, i.tela.b));
                                return true;
                            },
                            IntPtr.Zero);
        return l;
    }
    public class Vista
    {
        public string Nome;
        public Rectangle R;
    }

    // Janelas a mostra, da frente para tras.
    static List<Vista> Ver()
    {
        var l = new List<Vista>();
        EnumWindows(
            (h, x) =>
            {
                int v;
                Janelas.RET r;
                if (!IsWindowVisible(h) || IsIconic(h) || (GetWindowLong(h, -20) & 0x080000A0) != 0 ||
                    DwmGetWindowAttribute(h, 14, out v, 4) == 0 && v != 0 || !GetWindowRect(h, out r))
                    return true;
                var c = new StringBuilder(80);
                GetClassNameW(h, c, 80);
                var s = c.ToString();
                if (s == "Progman" || s == "WorkerW" || s.StartsWith("Shell_"))
                    return true;
                l.Add(new Vista { Nome = Janelas.Dono(h) ?? "", R = Rectangle.FromLTRB(r.l, r.t, r.r, r.b) });
                return true;
            },
            IntPtr.Zero);
        return l;
    }
    // Em cada tela que nao e a principal, o programa que ocupa a maior parte dela. So o da frente conta: o
    // que esta coberto ninguem ve.
    public static HashSet<string> Escolher(List<Vista> l, Rectangle principal, IEnumerable<Rectangle> telas)
    {
        var o = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in telas.Where(x => x != principal))
        {
            var f = l.FirstOrDefault(v =>
                                     {
                                         var c = Rectangle.Intersect(v.R, t);
                                         return (long)c.Width * c.Height * 2 > (long)t.Width * t.Height;
                                     });
            if (f != null && f.Nome != "")
                o.Add(f.Nome);
        }
        return o;
    }
    static readonly HashSet<string> nada = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    static HashSet<string> tem = nada;
    static DateTime vez;
    // Chamado pela linha principal; olha as janelas no maximo a cada 2 segundos.
    public static HashSet<string> Agora()
    {
        if ((DateTime.Now - vez).TotalSeconds < 2)
            return tem;
        vez = DateTime.Now;
        var t = Telas();
        if (t.Count < 2)
            return tem = nada;
        try
        {
            return tem = Escolher(Ver(), t[0], t);
        }
        catch (Exception)
        {
            return tem = nada;
        }
    }
    public static void Mudou()
    {
        vez = DateTime.MinValue;
    }
    // De qual tela o som e: se a pessoa saiu da TV mas ha um programa a mostra la, o som continua la.
    public static string DoSom(string agora, string antes, string tv, bool vendo)
    {
        return antes == tv && agora != tv && agora != null && vendo ? antes : agora;
    }

    public static IEnumerable<string> Testar()
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var a = new Rectangle(0, 0, 1920, 1080);
        var b2 = new Rectangle(1920, 0, 3840, 2160);
        Func<string, Rectangle, Vista> v = (n, q) => new Vista { Nome = n, R = q };
        var l = new List<Vista> { v("nota", new Rectangle(2000, 100, 400, 300)), v("msedge", b2),
                                  v("chrome", b2), v("jogo", a) };
        yield return r("outra tela: acha o video da outra tela, nao o que esta coberto nem o da principal",
                       Escolher(l, a, new[] { a, b2 }).SetEquals(new[] { "msedge" }) &&
                           Escolher(l, b2, new[] { a, b2 }).SetEquals(new[] { "jogo" }) &&
                           Escolher(l, a, new[] { a }).Count == 0);
        yield return r("outra tela: o som fica na TV enquanto ha algo a mostra nela",
                       DoSom("LG", "TV", "TV", true) == "TV" && DoSom("LG", "TV", "TV", false) == "LG" &&
                           DoSom("TV", "LG", "TV", true) == "TV" && DoSom("LG", "LG", "TV", true) == "LG" &&
                           DoSom(null, "TV", "TV", true) == null);
    }
}
