// Tela de carregamento por cima de tudo: o programa abre e carrega escondido atras dela, e so aparece pronto.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;

// Uma janela so para a cobertura. Fica 1/255 transparente: assim o navegador entende que esta visivel e
// continua desenhando a pagina.
class Tampa : Faixa
{
    [DllImport("user32.dll")]
    static extern bool SetLayeredWindowAttributes(IntPtr h, uint cor, byte a, uint f);
    public static readonly DependencyProperty NivelProperty =
        DependencyProperty.Register("Nivel", typeof(double), typeof(Tampa),
                                    new PropertyMetadata(0.0, (d, e) => ((Tampa)d).Por((double)e.NewValue)));
    public Tampa(UIElement c) : base(c)
    {
        Cursor = System.Windows.Input.Cursors.None;
        SourceInitialized += (s, e) =>
        {
            Janelas.SetWindowLong(Alca, -20, Janelas.GetWindowLong(Alca, -20) | 0x80000);
            Por(0);
        };
    }
    void Por(double v)
    {
        if (Alca != IntPtr.Zero)
            SetLayeredWindowAttributes(Alca, 0, (byte)(254 * Math.Max(0, Math.Min(1, v))), 2);
    }
    public void Ir(double ate, int ms, Action fim)
    {
        var a = new DoubleAnimation(ate, TimeSpan.FromMilliseconds(ms)) {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        if (fim != null)
            a.Completed += (s, e) => fim();
        BeginAnimation(NivelProperty, a);
    }
}

// Olha a janela do programa mesmo coberta e diz se ela ja tem conteudo e se parou de mudar.
class Pronta
{
    [DllImport("user32.dll")]
    static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
    struct RET
    {
        public int l, t, r, b;
    }
    [DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr h, out RET r);
    const int NX = 96, NY = 54;
    public const double CHEIA = 0.04, QUIETA = 0.03;
    readonly System.Collections.Generic.Queue<int[]> antes = new System.Collections.Generic.Queue<int[]>();
    DateTime desde, cheiaDesde, quietaDesde;
    readonly bool jaAberta;
    public string Nota = "";
    public Pronta(bool ja, DateTime agora)
    {
        jaAberta = ja;
        desde = agora;
        cheiaDesde = quietaDesde = DateTime.MaxValue;
    }
    public static int[] Olhar(IntPtr h)
    {
        RET r;
        if (!GetWindowRect(h, out r) || r.r - r.l < 200 || r.b - r.t < 150)
            return null;
        int w = r.r - r.l, a = r.b - r.t;
        using (var b = new Bitmap(w, a, PixelFormat.Format32bppRgb))
        {
            using (var g = Graphics.FromImage(b))
            {
                var dc = g.GetHdc();
                try
                {
                    if (!PrintWindow(h, dc, 2))
                        return null;
                }
                finally
                {
                    g.ReleaseHdc(dc);
                }
            }
            var d = b.LockBits(new Rectangle(0, 0, w, a), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
            var v = new int[NX * NY];
            int topo = a / 8;
            try
            {
                for (int y = 0; y < NY; y++)
                    for (int x = 0; x < NX; x++)
                        v[y * NX + x] =
                            Marshal.ReadInt32(d.Scan0, (topo + (a - topo - 2) * y / NY) * d.Stride +
                                                           (w - 2) * (2 * x + 1) / (2 * NX) * 4);
            }
            finally
            {
                b.UnlockBits(d);
            }
            return v;
        }
    }
    static bool Longe(int a, int b)
    {
        return Math.Abs((a & 255) - (b & 255)) + Math.Abs((a >> 8 & 255) - (b >> 8 & 255)) +
                   Math.Abs((a >> 16 & 255) - (b >> 16 & 255)) >
               36;
    }
    // Quanto da janela foge da cor de fundo dela. Pagina em branco ou so com a rodinha da quase zero.
    public static double Conteudo(int[] v)
    {
        var n = new System.Collections.Generic.Dictionary<int, int>();
        int cor = v[0], maior = 0;
        foreach (var p in v)
        {
            int k = p & 0xF0F0F0, q;
            n.TryGetValue(k, out q);
            n[k] = ++q;
            if (q > maior)
            {
                maior = q;
                cor = p;
            }
        }
        int fora = 0;
        foreach (var p in v)
            if (Longe(p, cor))
                fora++;
        return (double)fora / v.Length;
    }
    public static double Mudou(int[] a, int[] b)
    {
        if (a == null || b == null)
            return 1;
        int n = 0;
        for (int i = 0; i < a.Length; i++)
            if (Longe(a[i], b[i]))
                n++;
        return (double)n / a.Length;
    }
    public bool Passo(int[] v, DateTime t)
    {
        double c = v == null ? 0 : Conteudo(v), m = 1;
        foreach (var q in antes)
            m = Math.Min(m, Mudou(q, v));
        antes.Enqueue(v);
        if (antes.Count > 5)
            antes.Dequeue(); /* igual a qualquer uma das ultimas: anima em laco, mas ja carregou */
        Nota = string.Format(System.Globalization.CultureInfo.InvariantCulture,
                             "conteudo {0:0.000} mudou {1:0.000}", c, m);
        double s = (t - desde).TotalSeconds;
        if (c < CHEIA)
        {
            cheiaDesde = quietaDesde = DateTime.MaxValue;
            return s > 8;
        }
        if (jaAberta)
            return true;
        if (cheiaDesde == DateTime.MaxValue)
            cheiaDesde = t;
        if (m > QUIETA)
            quietaDesde = DateTime.MaxValue;
        else if (quietaDesde == DateTime.MaxValue)
            quietaDesde = t;
        return t > quietaDesde && (t - quietaDesde).TotalMilliseconds >= 900 ||
               (t - cheiaDesde).TotalSeconds >= 4 ||
               s > 12; // video na pagina inicial nunca para: nao espera para sempre
    }
    public static System.Collections.Generic.IEnumerable<string> Testar()
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var t = new DateTime(2026, 1, 1);
        var vazia = new int[NX * NY];
        var cheia = new int[NX * NY];
        for (int i = 0; i < cheia.Length; i++)
            cheia[i] = i % 3 == 0 ? 0xC0C0C0 : 0;
        var p = new Pronta(false, t);
        bool a = p.Passo(vazia, t.AddSeconds(1)), b1 = p.Passo(cheia, t.AddSeconds(2)),
             b2 = p.Passo(cheia, t.AddSeconds(2.3)), b3 = p.Passo(cheia, t.AddSeconds(3.3));
        yield return r("carregar: so mostra com conteudo e parado", !a && !b1 && !b2 && b3);
        p = new Pronta(false, t);
        bool v = false;
        var acaso = new Random(1);
        Func<int[]> filme = () =>
        {
            var o = new int[NX * NY];
            for (int i = 0; i < o.Length; i++)
                o[i] = acaso.Next(5) == 0 ? 0xC0C0C0 : 0;
            return o;
        };
        for (int i = 0; i < 12; i++)
            v = p.Passo(filme(), t.AddSeconds(1 + i * 0.3));
        yield return r("carregar: pagina com video nao espera para sempre",
                       !v && p.Passo(cheia, t.AddSeconds(5.1)));
        yield return r("carregar: o que ja estava aberto aparece logo; janela vazia tem limite",
                       new Pronta(true, t).Passo(cheia, t) &&
                           !new Pronta(false, t).Passo(null, t.AddSeconds(7)) &&
                           new Pronta(false, t).Passo(null, t.AddSeconds(8.5)));
    }
}

partial class Inicio
{
    Tampa tampa;
    Pronta pronta;
    DispatcherTimer olheiro;
    IntPtr olhada, fora;
    int olhando;
    DateTime tampaEm;
    bool Coberto
    {
        get {
            return tampa != null;
        }
    }
    void AbrirTampa(UIElement c)
    {
        if (tampa == null)
            tampaEm = DateTime.Now;
        var t = new Tampa(c);
        tampa = t;
        Janelas.Acima = IntPtr.Zero;
        if (DeLado)
            ((System.Windows.Controls.Viewbox)t.Content).Stretch = System.Windows.Media.Stretch.UniformToFill;
        int tw = GetSystemMetrics(0), tl = DeLado ? Lateral(tw) : tw;
        t.Em(tw - tl, 0, tl, GetSystemMetrics(1));
        t.Ir(1, Calmo ? 1 : 340, null);
    }
    void TirarTampa(int ms)
    {
        var t = tampa;
        if (t == null)
            return;
        tampa = null;
        pronta = null;
        fora = IntPtr.Zero;
        if (olheiro != null)
            olheiro.Stop();
        Janelas.Tampado = IntPtr.Zero;
        Lugar();
        t.Ir(0, Calmo ? 1 : ms, () => t.Close());
    }
    // A janela do programa apareceu, ainda atras da tampa. Comeca a olhar.
    void Carregar(IntPtr h, bool ja)
    {
        olhada = h;
        pronta = new Pronta(ja, DateTime.Now);
        if (olheiro == null)
        {
            olheiro = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
            olheiro.Tick += (s, e) => OlharPronta();
        }
        olheiro.Start();
    }
    void OlharPronta()
    {
        if (tampa == null || pronta == null)
        {
            olheiro.Stop();
            return;
        }
        var h = fora != IntPtr.Zero ? fora : daFrente;
        if (h != olhada)
        {
            olhada = h;
            pronta = new Pronta(false, DateTime.Now);
        }
        if (Interlocked.Exchange(ref olhando, 1) == 1)
            return;
        var p = pronta;
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                int[] v = null;
                try
                {
                    v = Pronta.Olhar(h);
                }
                catch (Exception)
                {
                }
                finally
                {
                    Interlocked.Exchange(ref olhando, 0);
                }
                Dispatcher.BeginInvoke(
                    (Action)(() =>
                             {
                                 if (tampa == null || p != pronta)
                                     return;
                                 bool ok = p.Passo(v, DateTime.Now);
                                 if (Teste0)
                                     try
                                     {
                                         File.AppendAllText(System.IO.Path.Combine(dir, "carregar.txt"),
                                                            DateTime.Now.ToString("HH:mm:ss.fff ") +
                                                                NomeEmUso + " " + p.Nota +
                                                                (ok ? " PRONTA" : "") + "\r\n");
                                     }
                                     catch (IOException)
                                     {
                                     }
                                 if (ok && (DateTime.Now - tampaEm).TotalMilliseconds > 700)
                                     Revelar();
                             }));
            });
    }
    static readonly bool Teste0 = Environment.GetEnvironmentVariable("TELAJOGOS_CONTROLE_TESTE") != null;
    // Pronto: o programa e a barra sobem para logo abaixo da tampa, e ela some devagar.
    void Revelar()
    {
        if (tampa == null)
            return;
        bool aqui = dentro && fora == IntPtr.Zero;
        Janelas.Acima = Janelas.Tampado = tampa.Alca;
        if (aqui)
        {
            if (solta)
                Janelas.Centrar(daFrente, W0, H0);
            else
            {
                cheia = Janelas.VideoInteiro(daFrente);
                if (!cheia) Janelas.Encaixar(daFrente, LA, H0, AltBarra, 0, XA);
                ExibirBarra();
            }
        }
        TirarTampa(460);
    }
}
