// Avisos pequenos do canto de cima: o controle (entrou, saiu, pouca bateria) e o jogo que esta sendo baixado.
// Nunca tomam o foco nem o clique.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Diz quando um controle entrou ou saiu de verdade. Nao fala do que ja estava ligado quando o app abriu, nem
// de um tropeco curto do sinal.
class Presenca
{
    public class Visto
    {
        public string Chave;
        public bool Sony;
    }
    class Ficha
    {
        public bool Sony, Dito;
        public DateTime Desde, Ultima;
    }
    const double FIRME = 0.3, SUMIU = 2.5, CALADO = 3;
    readonly Dictionary<string, Ficha> tem = new Dictionary<string, Ficha>();
    DateTime comeco;
    // +1 = entrou, -1 = saiu, 0 = nada.
    public int Passo(IEnumerable<Visto> agora, DateTime t, out bool sony)
    {
        sony = false;
        if (comeco == DateTime.MinValue)
            comeco = t;
        bool quieto = (t - comeco).TotalSeconds < CALADO;
        int r = 0;
        foreach (var v in agora)
        {
            Ficha f;
            if (!tem.TryGetValue(v.Chave, out f))
                tem[v.Chave] = f = new Ficha { Sony = v.Sony, Desde = t };
            f.Ultima = t;
        }
        foreach (var k in tem.Keys.ToList())
        {
            var f = tem[k];
            if ((t - f.Ultima).TotalSeconds >= SUMIU)
            {
                tem.Remove(k);
                if (f.Dito)
                {
                    r = -1;
                    sony = f.Sony;
                }
                continue;
            }
            if (f.Dito)
                continue;
            if (quieto)
            {
                f.Dito = true;
                continue;
            }
            if (f.Ultima != t || (t - f.Desde).TotalSeconds < FIRME)
                continue;
            if (!f.Sony && tem.Values.Any(x => x.Sony))
                continue; // a Steam copia o PlayStation como um Xbox de mentira: esse fica calado
            f.Dito = true;
            r = 1;
            sony = f.Sony;
        }
        return r;
    }
    public static IEnumerable<string> Testar()
    {
        Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var t = new DateTime(2026, 1, 1);
        bool s;
        var ps = new[] { new Visto { Chave = "a", Sony = true } };
        var xb = new Visto { Chave = "x0" };
        var nada = new Visto[0];
        Func<double, DateTime> q = x => t.AddSeconds(x);
        var p = new Presenca();
        bool antes =
            p.Passo(ps, q(0), out s) == 0 && p.Passo(ps, q(4), out s) == 0 && p.Passo(ps, q(5), out s) == 0;
        yield return ok("aviso de controle: o que ja estava ligado nao avisa", antes);
        bool curto =
            p.Passo(nada, q(6), out s) == 0 && p.Passo(ps, q(7), out s) == 0 && p.Passo(ps, q(8), out s) == 0;
        yield return ok("aviso de controle: tropeco curto do sinal nao avisa", curto);
        bool saiu = p.Passo(nada, q(9), out s) == 0 && p.Passo(nada, q(10.6), out s) == -1 && s &&
                    p.Passo(nada, q(11), out s) == 0;
        bool volta = p.Passo(ps, q(20), out s) == 0 && p.Passo(ps, q(20.4), out s) == 1 && s &&
                     p.Passo(ps, q(21), out s) == 0;
        yield return ok("aviso de controle: avisa uma vez quando sai e quando volta", saiu && volta);
        bool copia = p.Passo(ps.Concat(new[] { xb }), q(22), out s) == 0 &&
                     p.Passo(ps.Concat(new[] { xb }), q(23), out s) == 0 && p.Passo(ps, q(26), out s) == 0;
        yield return ok("aviso de controle: a copia feita pela Steam fica calada", copia);
        p = new Presenca();
        p.Passo(nada, q(0), out s);
        p.Passo(new[] { xb }, q(5), out s);
        yield return ok("aviso de controle: controle de Xbox",
                        p.Passo(new[] { xb }, q(5.4), out s) == 1 && !s);
    }
}

// Janela transparente que so mostra um desenho. Medidas na tela de 1080 linhas; quem herda diz o tamanho e
// desenha. Um passo por quadro da tela, no ritmo dela (60, 100, 144 Hz...). O relogio comum do Windows da 64
// por segundo e treme numa tela de 100. Parado, a linha dorme.
class Pulso : IDisposable
{
    [DllImport("dwmapi.dll")]
    static extern int DwmFlush();
    readonly Action<Action> manda;
    readonly Action faz;
    readonly System.Threading.AutoResetEvent sinal = new System.Threading.AutoResetEvent(false);
    volatile bool ligado, fim;
    long acorda;
    int naFila;
    System.Threading.Thread linha;
    public Pulso(Control c, Action f) : this(a => c.BeginInvoke(a), f)
    {
    }
    public Pulso(Action<Action> m, Action f)
    {
        manda = m;
        faz = f;
    }
    public bool Enabled
    {
        get {
            return ligado;
        }
    }
    public void Start()
    {
        if (fim)
            return;
        System.Threading.Interlocked.Exchange(ref acorda, 0);
        ligado = true;
        if (linha == null)
        {
            linha = new System.Threading.Thread(Roda) { IsBackground = true, Name = "aviso" };
            linha.Start();
        }
        sinal.Set();
    }
    public void Stop()
    {
        ligado = false;
    }
    public void Dormir(double s)
    {
        System.Threading.Interlocked.Exchange(ref acorda,
                                              Stopwatch.GetTimestamp() + (long)(s * Stopwatch.Frequency));
    } // hora marcada, nao duracao: pedir duas vezes nao dobra o sono
    public void Dispose()
    {
        fim = true;
        ligado = false;
        sinal.Set();
    }
    // Espera a tela mostrar o quadro; se ela responder na hora (tela apagada), segura um pouco para nao girar
    // a toa.
    public static void Quadro()
    {
        var r = Stopwatch.StartNew();
        if (DwmFlush() != 0 || r.ElapsedMilliseconds < 3)
            System.Threading.Thread.Sleep(7);
    }
    void Roda()
    {
        while (!fim)
        {
            if (!ligado)
            {
                sinal.WaitOne();
                continue;
            }
            long d = (System.Threading.Interlocked.Read(ref acorda) - Stopwatch.GetTimestamp()) * 1000 /
                     Stopwatch.Frequency;
            if (d > 0)
            {
                sinal.WaitOne((int)d);
                continue;
            }
            Quadro();
            if (fim)
                return;
            if (System.Threading.Interlocked.CompareExchange(ref naFila, 1, 0) == 0)
                try
                {
                    manda(() =>
                          {
                              naFila = 0;
                              if (ligado && !fim)
                                  faz();
                          });
                }
                catch (InvalidOperationException)
                {
                    return;
                }
        }
    }
}

// O movimento de todos os avisos: chega deslizando e freando, sai mais curto. fora: 1 = longe, 0 = no lugar.
static class Deslize
{
    public static List<string> Medida; // so no teste de ritmo: quem, quando, quanto falta e quanto aparece
    public static void Anota(string quem, double anda, double alfa)
    {
        if (Medida != null)
            lock (Medida) Medida.Add(
                quem + "\t" +
                (Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency)
                    .ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) +
                "\t" + anda.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "\t" +
                alfa.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
    }
    public const double ENTRA = 0.55, SAI = 0.38;
    static double Lim(double p)
    {
        return Math.Max(0, Math.Min(1, p));
    }
    public static double Freia(double p)
    {
        p = Lim(p);
        return 1 - Math.Pow(1 - p, 4);
    }
    public static double Macio(double p)
    {
        p = Lim(p);
        return p * p * p * (p * (p * 6 - 15) + 10);
    }
    public static void Em(double t, double fim, out double fora, out double alfa)
    {
        double s = Macio((t - fim + SAI) / SAI);
        fora = Math.Min(1, 1 - Freia(t / ENTRA) + s * 0.6);
        alfa = Macio(t / 0.32) * (1 - s);
    }
    public static IEnumerable<string> Testar()
    {
        double f, a, f0 = 1, a0 = 0, salto = 0;
        Em(0, 4, out f, out a);
        bool nasce = a == 0 && f == 1;
        for (double t = 0; t <= 4.0001; t += 0.01)
        {
            Em(t, 4, out f, out a);
            salto = Math.Max(salto, Math.Abs(a - a0));
            a0 = a;
            f0 = f;
        }
        bool some = a0 < 0.001;
        Em(2, 4, out f, out a);
        yield return (nasce && some && f < 0.001 && a > 0.999 && salto < 0.08 ? "PASSOU  " : "FALHOU  ") +
            "avisos: entram e saem sem salto (maior passo " + (salto * 100).ToString("0.0") + "%)";
    }
}

abstract class AvisoCanto : Form
{
    [StructLayout(LayoutKind.Sequential)]
    struct PT
    {
        public int x, y;
    }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct MISTURA
    {
        public byte op, flags, alfa, formato;
    }
    [DllImport("user32.dll")]
    static extern bool UpdateLayeredWindow(IntPtr h, IntPtr tela, ref PT onde, ref PT tam, IntPtr dc,
                                           ref PT de, int cor, ref MISTURA m, int f);
    [DllImport("user32.dll")]
    static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")]
    static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);
    [DllImport("gdi32.dll")]
    static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")]
    static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")]
    static extern bool DeleteDC(IntPtr dc);
    [DllImport("shell32.dll")]
    static extern int SHQueryUserNotificationState(out int e);
    protected const int FOLGA = 18, LADO = 28; // folga em volta do cartao, para a sombra
    protected static readonly Color CREME = Color.FromArgb(255, 243, 226),
                                    AMBAR = Color.FromArgb(255, 184, 107),
                                    AREIA = Color.FromArgb(203, 180, 156),
                                    BRASA = Color.FromArgb(240, 112, 78),
                                    CAFE = Color.FromArgb(246, 23, 16, 14);
    protected bool Esquerda;
    protected float K = 1;
    protected int OndeX, OndeY;
    protected readonly Stopwatch Rel = Stopwatch.StartNew();
    protected readonly Pulso Bate;
    protected virtual bool Clicavel
    {
        get {
            return false;
        }
    }
    protected override bool ShowWithoutActivation
    {
        get {
            return true;
        }
    }
    protected override CreateParams CreateParams
    {
        get {
            var c = base.CreateParams;
            c.ExStyle |= 0x80000 | 0x8000000 | 0x80 | 0x8 | (Clicavel ? 0 : 0x20);
            return c;
        }
    }
    protected AvisoCanto()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Bounds = new Rectangle(0, 0, 4, 4);
        Bate = new Pulso(this, Quadro);
        Shown += (o, e) =>
        {
            SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
            Quadro();
            Bate.Start();
        };
        FormClosed += (o, e) => Bate.Dispose();
    }
    protected abstract void Quadro();
    // b = desenho com a folga; larg = largura do cartao; anda = quanto ele esta deslocado para fora.
    protected void Por(Bitmap b, double larg, double topo, double anda, double alfa)
    {
        Deslize.Anota(GetType().Name + GetHashCode(), anda, alfa);
        var a = Screen.PrimaryScreen.Bounds;
        double x = Esquerda ? a.X + (LADO - FOLGA - anda) * K : a.Right - (LADO + larg + FOLGA - anda) * K;
        var tela = GetDC(IntPtr.Zero);
        var dc = CreateCompatibleDC(tela);
        IntPtr hb = b.GetHbitmap(Color.FromArgb(0)), velho = SelectObject(dc, hb);
        try
        {
            var o = new PT { x = (int)Math.Round(x), y = a.Y + (int)Math.Round((topo - FOLGA) * K) };
            OndeX = o.x;
            OndeY = o.y;
            var s = new PT { x = b.Width, y = b.Height };
            var z = new PT();
            var m = new MISTURA { alfa = (byte)(255 * Math.Max(0, Math.Min(1, alfa))), formato = 1 };
            UpdateLayeredWindow(Handle, tela, ref o, ref s, dc, ref z, 0, ref m, 2);
        }
        finally
        {
            SelectObject(dc, velho);
            DeleteObject(hb);
            DeleteDC(dc);
            ReleaseDC(IntPtr.Zero, tela);
        }
    }
    protected static double Macio(double p)
    {
        return Deslize.Macio(p);
    }
    protected static double Freia(double p)
    {
        return Deslize.Freia(p);
    }
    protected static Font Letra(float t, bool forte)
    {
        return new Font(forte ? "Segoe UI Semibold" : "Segoe UI", t, FontStyle.Regular, GraphicsUnit.Pixel);
    }
    protected static Color Entre(Color a, Color b, double q)
    {
        return Color.FromArgb((int)(a.A + (b.A - a.A) * q), (int)(a.R + (b.R - a.R) * q),
                              (int)(a.G + (b.G - a.G) * q), (int)(a.B + (b.B - a.B) * q));
    }
    protected static Color Alfa(Color c, double a)
    {
        return Color.FromArgb((int)(c.A * Math.Max(0, Math.Min(1, a))), c);
    }
    protected static GraphicsPath Canto(RectangleF r, float d)
    {
        d = Math.Min(d, Math.Min(r.Width, r.Height));
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
    protected static float Mede(string s, Font f)
    {
        using (var b = new Bitmap(4, 4)) using (var g = Graphics.FromImage(b)) return g
            .MeasureString(s, f, 4000, StringFormat.GenericTypographic)
            .Width;
    }
    protected static void Escreve(Graphics g, string s, Font f, Color c, float x, float meio)
    {
        using (var t = new SolidBrush(c))
            g.DrawString(s, f, t, x, meio - f.GetHeight(96) / 2, StringFormat.GenericTypographic);
    }
    protected static string Cabe(string s, Font f, float larg)
    {
        if (Mede(s, f) <= larg)
            return s;
        while (s.Length > 1 && Mede(s + "…", f) > larg)
            s = s.Substring(0, s.Length - 1).TrimEnd();
        return s + "…";
    }
    // O cartao de todos eles: cafe liso, um fio claro na borda e uma sombra curta.
    protected static Bitmap Cartao(double larg, double alt, float k, Action<Graphics> dentro)
    {
        var b =
            new Bitmap(Math.Max(1, (int)Math.Ceiling((larg + FOLGA * 2) * k)),
                       Math.Max(1, (int)Math.Ceiling((alt + FOLGA * 2) * k)), PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.ScaleTransform(k, k);
            g.TranslateTransform(FOLGA, FOLGA);
            var r = new RectangleF(0, 0, (float)larg, (float)alt);
            for (int i = 7; i > 0; i--)
                using (var p = Canto(new RectangleF(r.X - i * 2, r.Y - i * 2 + 4, r.Width + i * 4,
                                                    r.Height + i * 4 - 4),
                                     32 + i * 4)) using (var f = new SolidBrush(Color.FromArgb(9, 8, 4, 2)))
                    g.FillPath(f, p);
            using (var p = Canto(r, 32))
            {
                using (var f = new SolidBrush(CAFE)) g.FillPath(f, p);
                var antes = g.Save();
                g.SetClip(p, CombineMode.Intersect);
                dentro(g);
                g.Restore(antes);
            }
            r.Inflate(-0.6f, -0.6f);
            using (var p = Canto(r, 31)) using (var l = new Pen(Color.FromArgb(36, 255, 243, 226), 1.2f))
                g.DrawPath(l, p);
        }
        return b;
    }
    // O jogo dono da tela sairia da frente com qualquer janela por cima: ali so toca o som.
    public static bool Exclusiva()
    {
        int e;
        return SHQueryUserNotificationState(out e) == 0 && e == 3;
    }
}

class AvisoControle : AvisoCanto
{
    public enum Que
    {
        Entrou,
        Saiu,
        Fraca
    }
    public const int ALT = 52;
    public const double DURA = 3.4;
    static AvisoControle atual;
    readonly Que que;
    readonly bool sony;
    readonly Carga carga;
    Bitmap foto;
    double luzFeita = -1, fim = DURA, espera;
    AvisoControle(Que q, bool ps, Carga c, bool esq)
    {
        que = q;
        sony = ps;
        carga = c;
        Esquerda = esq;
        K = Screen.PrimaryScreen.Bounds.Height / 1080f;
        FormClosed += (o, e) =>
        {
            if (foto != null)
                foto.Dispose();
            if (atual == this)
                atual = null;
        };
    }
    public static string Titulo(Que q)
    {
        return q == Que.Entrou ? "Controle conectado"
               : q == Que.Saiu ? "Controle desconectado"
                               : "Bateria do controle fraca";
    }
    static bool ComCarga(Que q, Carga c)
    {
        return c != null && c.Nivel >= 0 && q != Que.Saiu;
    }
    public static int Largura(Que q, Carga c)
    {
        using (var f = Letra(19, true)) using (var n = Letra(17, false)) return 18 + 32 + 13 +
            (int)Math.Ceiling(Mede(Idioma.T(Titulo(q)), f)) +
            (ComCarga(q, c) ? 18 + 27 + 8 + (int)Math.Ceiling(Mede(c.Nivel + "%", n)) : 0) + 22;
    }
    protected override void Quadro()
    {
        double t = Rel.Elapsed.TotalSeconds - espera;
        if (t >= fim)
        {
            Close();
            return;
        }
        double fora, alfa;
        Deslize.Em(t, fim, out fora, out alfa);
        double luz = que == Que.Saiu ? 1 - Macio((t - 0.3) / 0.6) : Macio((t - 0.2) / 0.5);
        luz = Math.Round(luz * 20) / 20;
        if (luz != luzFeita)
        {
            luzFeita = luz;
            if (foto != null)
                foto.Dispose();
            foto = Desenhar(que, sony, carga, K, luz);
        }
        Por(foto, Largura(que, carga), LADO, 44 * fora, alfa);
        if (t > 0.95 && t < fim - 0.5)
            Bate.Dormir(fim - 0.42 - t); // parado no lugar: nao gasta nada
    }
    // Chegou outro aviso: este sai com calma e o novo espera um instante.
    void Sair()
    {
        double t = Rel.Elapsed.TotalSeconds - espera;
        if (t < fim - Deslize.SAI)
        {
            fim = Math.Max(0, t) + Deslize.SAI;
            Bate.Start();
        }
    }
    static GraphicsPath Corpo()
    {
        var p = new GraphicsPath();
        p.AddBezier(19, 9, 24, 7, 40, 7, 45, 9);
        p.AddBezier(45, 9, 53, 10, 56, 17, 58, 26);
        p.AddBezier(58, 26, 60, 35, 62, 45, 57, 47);
        p.AddBezier(57, 47, 51, 49, 48, 38, 43, 35);
        p.AddLine(43, 35, 21, 35);
        p.AddBezier(21, 35, 16, 38, 13, 49, 7, 47);
        p.AddBezier(7, 47, 2, 45, 4, 35, 6, 26);
        p.AddBezier(6, 26, 8, 17, 11, 10, 19, 9);
        p.CloseFigure();
        return p;
    }
    public static Bitmap Desenhar(Que q, bool ps, Carga c, float k, double luz)
    {
        return Cartao(
            Largura(q, c), ALT, k,
            g =>
            {
                var gs = g.Save();
                g.TranslateTransform(18, ALT / 2f - 15.5f);
                g.ScaleTransform(0.52f, 0.52f);
                g.TranslateTransform(-1.5f, 2);
                using (var p = Corpo()) using (
                    var f = new SolidBrush(Entre(Color.FromArgb(112, 92, 80), CREME, luz))) g.FillPath(f, p);
                using (var f = new SolidBrush(CAFE))
                {
                    if (ps)
                    {
                        g.FillEllipse(f, 21.6f, 23.4f, 7.6f, 7.6f);
                        g.FillEllipse(f, 34.8f, 23.4f, 7.6f, 7.6f);
                    }
                    else
                    {
                        g.FillEllipse(f, 15.4f, 15.2f, 7.6f, 7.6f);
                        g.FillEllipse(f, 34.8f, 23.4f, 7.6f, 7.6f);
                    }
                    g.FillEllipse(f, 43.4f, 15.6f, 6.4f, 6.4f);
                    if (ps)
                    {
                        g.FillRectangle(f, 16.4f, 14.6f, 3, 9);
                        g.FillRectangle(f, 13.4f, 17.6f, 9, 3);
                    }
                }
                g.Restore(gs);
                float x = 63;
                using (var f = Letra(19, true))
                {
                    var s = Idioma.T(Titulo(q));
                    Escreve(g, s, f, Entre(AREIA, CREME, q == Que.Saiu ? luz : 1), x, ALT / 2f);
                    x += (int)Math.Ceiling(Mede(s, f)) + 18;
                }
                if (!ComCarga(q, c))
                    return;
                float y = ALT / 2f - 6.5f;
                using (var l = new Pen(Color.FromArgb(150, AREIA), 1.5f)) using (
                    var p = Canto(new RectangleF(x, y, 24, 13), 7)) g.DrawPath(l, p);
                using (var z = new SolidBrush(Color.FromArgb(150, AREIA)))
                    g.FillRectangle(z, x + 25.4f, y + 4, 1.8f, 5);
                using (var z = new SolidBrush(c.Baixa ? BRASA : AMBAR)) using (
                    var p = Canto(
                        new RectangleF(x + 2.6f, y + 2.6f,
                                       (float)Math.Max(4, 18.8 * c.Nivel / 100 * Math.Max(0.2, luz)), 7.8f),
                        4)) g.FillPath(z, p);
                using (var f = Letra(17, false)) Escreve(g, c.Nivel + "%", f, AREIA, x + 35, ALT / 2f);
            });
    }
    public static bool Tem
    {
        get {
            return Application.OpenForms.OfType<AvisoCanto>().Any();
        }
    }
    public static void Mostrar(Que q, bool ps, Carga c, bool esquerda)
    {
        if (Deslize.Medida == null)
            Toque.Tocar(q == Que.Entrou ? "controle" : q == Que.Saiu ? "controlesai" : "controlefraco");
        if (Exclusiva())
            return;
        var antes = atual;
        if (antes != null)
            antes.Sair();
        atual = new AvisoControle(q, ps, c, esquerda) { espera = antes != null ? 0.24 : 0 };
        atual.Show();
    }
    public static void Fotos(string pasta)
    {
        foreach (Que q in Enum.GetValues(typeof(Que)))
            using (var b = Desenhar(q, q != Que.Saiu, new Carga { Nivel = q == Que.Fraca ? 15 : 75 }, 2,
                                    q == Que.Saiu ? 0 : 1))
                b.Save(System.IO.Path.Combine(pasta, "c_" + q.ToString().ToLower() + ".png"),
                       ImageFormat.Png);
        AvisoFone.Fotos(pasta);
    }
}

// O download no canto: um cartao quando comeca, instala e termina; no resto do tempo, so uma pilula com a
// porcentagem.
class AvisoBaixar : AvisoCanto
{
    public enum Jeito
    {
        Nada,
        Pilula,
        Cartao
    }
    // Decide o que aparece. Com jogo ou video em tela cheia, so o fim avisa. Na tela inicial do modo imersao
    // a porcentagem ja esta no alto.
    public class Regra
    {
        string id = "";
        bool instalando, visto;
        DateTime ate, fim;
        public Jeito Passo(Download d, bool terminou, bool jogando, bool cheia, bool inicial, DateTime t)
        {
            bool novo = visto;
            visto = true;
            if (terminou)
            {
                id = "";
                instalando = false;
                ate = DateTime.MinValue;
                fim = t.AddSeconds(6);
            }
            if (d != null)
            {
                if (d.Id != id)
                {
                    id = d.Id;
                    instalando = d.Instalando;
                    ate = novo ? t.AddSeconds(7) : DateTime.MinValue;
                }
                else if (d.Instalando && !instalando)
                {
                    instalando = true;
                    ate = t.AddSeconds(5);
                }
            }
            else
                id = "";
            if (t < fim)
                return Jeito.Cartao;
            if (d == null || jogando || cheia)
                return Jeito.Nada;
            return t < ate ? Jeito.Cartao : inicial ? Jeito.Nada : Jeito.Pilula;
        }
    }
    const double L = 340, A = 84, LP = 98, AP = 40, TOPO = 92;
    static AvisoBaixar atual;
    Download d;
    Jeito jeito;
    double abre, some = 0, abreDe, someDe, mudou, feita = -1, larg, anda;
    string chave = "", chaveFeita = "";
    Bitmap foto;
    bool pronto;
    protected override bool Clicavel { get { return true; } }
    bool apontado;
    Jeito pedido;
    static Jeito ComMouse(Jeito pedido, bool sobre)
    {
        return pedido == Jeito.Pilula && sobre ? Jeito.Cartao : pedido;
    }
    AvisoBaixar()
    {
        Cursor = Cursors.Hand;
        MouseEnter += (s, e) => { apontado = true; Mudar(pedido, d, pronto); };
        MouseLeave += (s, e) => { apontado = false; Mudar(pedido, d, pronto); };
        MouseClick += (s, e) =>
        {
            if (e.Button != MouseButtons.Left || pedido == Jeito.Nada || Mapa.Teste != null) return;
            try { Process.Start("steam://nav/downloads"); }
            catch (Exception) { System.Media.SystemSounds.Exclamation.Play(); }
        };
        K = Screen.PrimaryScreen.Bounds.Height / 1080f;
        FormClosed += (o, e) =>
        {
            if (foto != null)
                foto.Dispose();
            if (atual == this)
                atual = null;
        };
    }
    // Uma vez por segundo, pelo app. Parado, nao gasta nada: so redesenha quando um numero muda.
    public static void Ver(Jeito j, Download d, bool pronto, bool esquerda)
    {
        if (j != Jeito.Nada && Exclusiva())
            j = Jeito.Nada;
        if (atual == null)
        {
            if (j == Jeito.Nada || d == null)
                return;
            atual = new AvisoBaixar { d = d, pronto = pronto, pedido = j, jeito = j, abre = j == Jeito.Cartao ? 1 : 0,
                                      Esquerda = esquerda };
            atual.abreDe = atual.abre;
            atual.Show();
            return;
        }
        atual.Mudar(j, d, pronto);
    }
    void Mudar(Jeito j, Download x, bool p)
    {
        pedido = j;
        j = ComMouse(j, apontado);
        if (x != null)
        {
            d = x;
            pronto = p;
        }
        chave = d.Nome + d.Porcento + d.Detalhe + pronto;
        if (j != jeito)
        {
            abreDe = abre;
            someDe = some;
            mudou = Rel.Elapsed.TotalSeconds;
            jeito = j;
        }
        if (!Bate.Enabled && (jeito != Jeito.Nada || some > 0) &&
            (chave != chaveFeita || Rel.Elapsed.TotalSeconds - mudou < 0.1))
            Bate.Start();
    }
    protected override void Quadro()
    {
        double t = Rel.Elapsed.TotalSeconds - mudou, p = Macio(t / 0.42);
        some = someDe + ((jeito == Jeito.Nada ? 0 : 1) - someDe) * (someDe == 0 ? Freia(t / 0.5) : p);
        if (jeito != Jeito.Nada)
            abre = Math.Abs(abreDe - (jeito == Jeito.Cartao ? 1 : 0)) < 0.001
                       ? abreDe
                       : abreDe + ((jeito == Jeito.Cartao ? 1 : 0) - abreDe) * p;
        if (jeito == Jeito.Nada && t > 0.45)
        {
            Close();
            return;
        }
        if (abre != feita || chave != chaveFeita || foto == null)
        {
            feita = abre;
            chaveFeita = chave;
            if (foto != null)
                foto.Dispose();
            foto = Desenhar(d, pronto, abre, K);
        }
        larg = LP + (L - LP) * abre;
        anda = 44 * (1 - some);
        Por(foto, larg, TOPO, anda, some);
        if (t > 0.55 && jeito != Jeito.Nada)
            Bate.Stop();
    }
    public static Bitmap Desenhar(Download d, bool pronto, double abre, float k)
    {
        double l = LP + (L - LP) * abre, a = AP + (A - AP) * abre;
        double grande = Macio((abre - 0.28) / 0.5), mini = 1 - Macio(abre / 0.42);
        int feito = pronto ? 100 : d.Feito;
        return Cartao(
            l, a, k,
            g =>
            {
                if (grande > 0)
                    using (var n = Letra(18, true)) using (var q = Letra(15, false))
                    {
                        var pc = Idioma.T(pronto ? "Pronto" : d.Porcento);
                        float lp = Mede(pc, n);
                        Escreve(g, pc, n, Alfa(CREME, grande), (float)l - 20 - lp, 25);
                        Escreve(g, Cabe(d.Nome, n, (float)L - 40 - lp - 16), n, Alfa(CREME, grande), 20, 25);
                        float w = (float)l - 40;
                        using (var f = new SolidBrush(Alfa(Color.FromArgb(38, CREME), grande))) using (
                            var p = Canto(new RectangleF(20, 43, w, 4), 4)) g.FillPath(f, p);
                        if (feito > 0)
                            using (var f = new SolidBrush(Alfa(AMBAR, grande))) using (
                                var p = Canto(new RectangleF(20, 43, Math.Max(4, w * feito / 100f), 4), 4))
                                g.FillPath(f, p);
                        Escreve(g,
                                pronto
                                    ? Idioma.T("Já dá para jogar")
                                    : d.Detalhe == "" ? "Abrir downloads na Steam"
                                    : string.Join("  ·  ", d.Detalhe
                                                               .Split(new[] { "  ·  " },
                                                                      StringSplitOptions.RemoveEmptyEntries)
                                                               .Select(x => Idioma.T(x))),
                                q, Alfa(AREIA, grande), 20, 63);
                    }
                if (mini > 0)
                {
                    float m = (float)a / 2;
                    using (var f = new Pen(Alfa(Color.FromArgb(44, CREME), mini), 3))
                        g.DrawEllipse(f, 14, m - 8, 16, 16);
                    if (feito > 0)
                        using (var f = new Pen(Alfa(AMBAR, mini), 3) { StartCap = LineCap.Round,
                                                                       EndCap = LineCap.Round })
                            g.DrawArc(f, 14, m - 8, 16, 16, -90, 360 * feito / 100f);
                    using (var n = Letra(17, true))
                        Escreve(g, feito < 0 ? "..." : feito + "%", n, Alfa(CREME, mini), 40, m);
                }
            });
    }
    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var t = new DateTime(2026, 1, 1);
        Func<double, DateTime> s = x => t.AddSeconds(x);
        var d = new Download { Id = "1", Nome = "Jogo", Feito = 3 };
        var ins = new Download { Id = "1", Nome = "Jogo", Feito = 100, Instalando = true };
        var r = new Regra();
        bool a = r.Passo(null, false, false, false, false, s(0)) == Jeito.Nada &&
                 r.Passo(d, false, false, false, false, s(1)) == Jeito.Cartao &&
                 r.Passo(d, false, false, false, false, s(9)) == Jeito.Pilula &&
                 r.Passo(d, false, false, false, true, s(10)) == Jeito.Nada;
        yield return ok("aviso de download: cartao no comeco, depois so a pilula", a);
        yield return ok("downloads: mouse expande, sair recolhe, cancelado não reaparece",
            ComMouse(Jeito.Pilula, true) == Jeito.Cartao && ComMouse(Jeito.Pilula, false) == Jeito.Pilula &&
            ComMouse(Jeito.Nada, true) == Jeito.Nada);
        yield return ok("aviso de download: some no jogo e no video em tela cheia",
                        r.Passo(d, false, true, false, false, s(11)) == Jeito.Nada &&
                            r.Passo(d, false, false, true, false, s(12)) == Jeito.Nada &&
                            r.Passo(d, false, false, false, false, s(13)) == Jeito.Pilula);
        yield return ok("aviso de download: instala e termina, ate dentro do jogo",
                        r.Passo(ins, false, false, false, false, s(14)) == Jeito.Cartao &&
                            r.Passo(ins, false, false, false, false, s(20)) == Jeito.Pilula &&
                            r.Passo(null, true, true, false, false, s(21)) == Jeito.Cartao &&
                            r.Passo(null, false, true, false, false, s(28)) == Jeito.Nada);
        r = new Regra();
        yield return ok("aviso de download: app aberto no meio nao repete o comeco",
                        r.Passo(d, false, false, false, false, s(0)) == Jeito.Pilula);
        yield return ok("baixar jogo: so a janelinha da Steam serve, a principal nunca",
                        Janelas.Miuda(540, 480, 1920, 1080, "Instalar") &&
                            Janelas.Miuda(1080, 960, 3840, 2160, "Instalar") &&
                            !Janelas.Miuda(1010, 600, 1920, 1080, "Steam") &&
                            !Janelas.Miuda(1500, 900, 1920, 1080, "Loja"));
        var ex = new Download { Id = "1", Nome = "Um jogo de nome bem comprido para caber", Feito = 64,
                                Vel = 23 << 20, Falta = 130 };
        foreach (var o in new[] { new { N = "b_cartao", D = ex, P = false, A = 1.0 },
                                  new { N = "b_meio", D = ex, P = false, A = 0.5 },
                                  new { N = "b_pilula", D = ex, P = false, A = 0.0 },
                                  new { N = "b_instala", D = ins, P = false, A = 1.0 },
                                  new { N = "b_pronto", D = ex, P = true, A = 1.0 } })
            using (var b = Desenhar(o.D, o.P, o.A, 2))
                b.Save(System.IO.Path.Combine(pasta, o.N + ".png"), ImageFormat.Png);
    }
}

// Aviso geral no canto: apps esperando ou abertos no inicio, ou comando da Alexa. Nunca rouba foco nem
// clique.
class AvisoRecado : AvisoCanto
{
    const int ALT = 64, MAXL = 430;
    const double DURA = 4.6;
    static AvisoRecado atual;
    readonly string titulo, sub;
    readonly int larg;
    Bitmap foto;
    double fim = DURA;
    AvisoRecado(string t, string s, bool esq)
    {
        titulo = Idioma.T(t);
        sub = s ?? "";
        Esquerda = esq;
        K = Screen.PrimaryScreen.Bounds.Height / 1080f;
        using (var ft = Letra(17, true)) using (var fs = Letra(14.5f, false)) larg = Math.Min(
            MAXL, Math.Max(230, 56 + (int)Math.Ceiling(Math.Max(Mede(titulo, ft), Mede(sub, fs))) + 22));
        foto = Desenhar();
        FormClosed += (o, e) =>
        {
            if (foto != null)
                foto.Dispose();
            if (atual == this)
                atual = null;
        };
    }
    Bitmap Desenhar()
    {
        return Cartao(larg, ALT, K,
                      g =>
                      {
                          Traco.Marca(g, 18, ALT / 2f - 11, 22);
                          float x = 52, w = larg - x - 18;
                          using (var ft = Letra(17, true))
                              Escreve(g, Cabe(titulo, ft, w), ft, CREME, x, sub == "" ? ALT / 2f : 22);
                          if (sub != "")
                              using (var fs = Letra(14.5f, false))
                                  Escreve(g, Cabe(sub, fs, w), fs, AREIA, x, 44);
                      });
    }
    protected override void Quadro()
    {
        double t = Rel.Elapsed.TotalSeconds;
        if (t >= fim)
        {
            Close();
            return;
        }
        double fora, alfa;
        Deslize.Em(t, fim, out fora, out alfa);
        Por(foto, larg, AvisoControle.Tem ? LADO + AvisoControle.ALT + 12 : LADO, 44 * fora, alfa);
        if (t > 0.65 && t < fim - 0.5)
            Bate.Dormir(fim - 0.42 - t);
    }
    public static void Mostrar(string titulo, string sub, bool esq = false)
    {
        if (Exclusiva())
            return;
        if (atual != null && !atual.IsDisposed)
            atual.Close();
        atual = new AvisoRecado(titulo, sub, esq);
        atual.Show();
    }
}
