// Abertura do modo console: cada torre e um jogo da pessoa, mais alta quanto mais horas jogadas.
// As torres sobem, se juntam, viram o simbolo de quatro barras e ele vai para o canto da tela de inicio.
// A linha de baixo mostra o preparo do PC com o que aconteceu de verdade. Desenho e sons proprios.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Shapes;

class Torre
{
    public string Nome;
    public Color Cor;
    public int Min;
    public double Alt, Comeca, X, Z, L;
    public int Barra;
    public Peca Corpo, Topo, Chao;
}
class Peca
{ // uma caixa que muda de lugar e de tamanho
    public readonly ScaleTransform3D E = new ScaleTransform3D(1, 1, 1);
    public readonly TranslateTransform3D P = new TranslateTransform3D();
    public Peca(Model3DGroup cena, MeshGeometry3D m, Material a)
    {
        var t = new Transform3DGroup();
        t.Children.Add(E);
        t.Children.Add(P);
        cena.Children.Add(new GeometryModel3D(m, a) { Transform = t });
    }
    public void Em(double x, double y, double z, double l, double h, double f)
    {
        P.OffsetX = x;
        P.OffsetY = y;
        P.OffsetZ = z;
        E.ScaleX = l;
        E.ScaleY = Math.Max(0.0001, h);
        E.ScaleZ = f;
    }
}

class Abertura : Canvas
{
    public const double SOBEM = 3.5, LOGO = 4.3, SAI = 1.4, FORMA = 3.0, LONGE = 5, DEMORA = 16, CANTOX = 96,
                        CANTOY = 70, CANTO = 36;
    const double SUBIDA = 1.5, BAIXA = 1.1, ALTA = 4.3, GRANDE = 150, TOPO = 440, CHEIA = 340,
                 CX = (1920 - CHEIA) / 2, CY = 350, DENTRO = 0.05;
    static readonly Color PRETO = Color.FromRgb(16, 10, 8), CINZA = Color.FromRgb(224, 206, 186),
                          CREME = Color.FromRgb(255, 243, 226), AMBAR = Color.FromRgb(255, 178, 84);
    static readonly double PX = 960 / (Math.Tan(57 * Math.PI / 360) / LONGE) /
                                (11.8 * LONGE - DENTRO / 2); // pontos da tela por unidade, no fim da camera
    // x, z e largura de cada torre; a primeira e a mais alta
    static readonly double[][] lugares = { new[] { 0.45, 0.18, 0.46 },  new[] { -0.85, -0.26, 0.44 },
                                           new[] { 1.55, -0.34, 0.42 }, new[] { -1.85, 0.22, 0.42 },
                                           new[] { -0.2, -0.85, 0.4 },  new[] { 1.02, 0.62, 0.4 },
                                           new[] { -1.34, -0.7, 0.38 }, new[] { 2.3, 0.1, 0.38 },
                                           new[] { -2.65, -0.3, 0.36 }, new[] { 3.0, -0.4, 0.36 } };
    static readonly double[][] simbolo = {
        new[] { 8, 48.0 }, new[] { 32, 68.0 }, new[] { 56, 86.0 }, new[] { 80, 58.0 }
    }; // x e altura, em um quadrado de 104 com chao em 96
    readonly PerspectiveCamera cam =
        new PerspectiveCamera { FieldOfView = 57, NearPlaneDistance = 0.3, FarPlaneDistance = 200,
                                UpDirection = new Vector3D(0, 1, 0) };
    readonly List<Torre> torres;
    readonly DirectionalLight luz =
        new DirectionalLight(Color.FromRgb(214, 212, 208), new Vector3D(0.75, -0.25, -0.45));
    readonly Canvas cena = new Canvas { Width = 1920, Height = 1080 }, marca = new Canvas();
    readonly Viewport3D vista;
    readonly Peca risco;
    readonly Brush corRisco, corChao;
    readonly SolidColorBrush brilho = new SolidColorBrush(Colors.Black),
                             brilhoAmbar = new SolidColorBrush(Colors.Black);
    readonly DiffuseMaterial tinta;
    readonly ScaleTransform tamVista = new ScaleTransform(1, 1);
    readonly TranslateTransform lugarVista = new TranslateTransform();
    readonly TranslateTransform entra = new TranslateTransform();
    bool pulou;
    readonly Rectangle cortina =
        new Rectangle { Width = 1920, Height = 1080, Fill = new SolidColorBrush(Color.FromRgb(16, 10, 8)) };
    readonly TextBlock palavra, linha;
    readonly ScaleTransform tam = new ScaleTransform(1, 1);
    readonly TranslateTransform lugar = new TranslateTransform();
    readonly double esq;
    readonly List<string> feitas = new List<string>();
    double tLogo = -1, ultima, mudou;
    bool acorde, fim;
    public bool Acabou { get; private set; }
    public bool Pronta
    {
        get {
            return fim || feitas.Count == Preparo.Etapas.Length;
        }
    }
    public bool Saindo { get; private set; }

    public static double Altura(int min, int maior)
    {
        return maior <= 0 ? BAIXA
                          : BAIXA + (ALTA - BAIXA) * Math.Pow((double)Math.Min(min, maior) / maior, 0.6);
    }
    static double Lim(double v)
    {
        return v < 0 ? 0 : v > 1 ? 1 : v;
    }
    static double Macio(double t)
    {
        t = Lim(t);
        return t * t * (3 - 2 * t);
    }
    static double Freia(double t)
    {
        return 1 - Math.Pow(1 - Lim(t), 4);
    }
    static double Suave(double t)
    {
        t = Lim(t);
        return t * t * t * (t * (6 * t - 15) + 10);
    }
    static double Entre(double a, double b, double k)
    {
        return a + (b - a) * k;
    }

    // Simbolo da marca: quatro torres nas cores do app (creme, com a mais alta em ambar). Serve aqui e no
    // canto da tela de inicio.
    public static Canvas Marca(double tam)
    {
        var c = new Canvas { Width = tam, Height = tam };
        double k = tam / 104;
        for (int i = 0; i < simbolo.Length; i++)
        {
            var b = simbolo[i];
            var r = new Rectangle { Width = 18 * k, Height = b[1] * k, RadiusX = 2.5 * k, RadiusY = 2.5 * k,
                                    Fill = new SolidColorBrush(i == 2 ? AMBAR : CREME) };
            SetLeft(r, b[0] * k);
            SetTop(r, (96 - b[1]) * k);
            c.Children.Add(r);
        }
        return c;
    }

    // Caixa de 1 x 1 x 1 em pe no chao, com os quatro cantos cortados: a luz pega neles e desenha a borda.
    static MeshGeometry3D Caixa(bool lados, bool tampa)
    {
        double h = 0.5, d = 0.42;
        var p = new[] { new Point(-d, h), new Point(d, h),   new Point(h, d),   new Point(h, -d),
                        new Point(d, -h), new Point(-d, -h), new Point(-h, -d), new Point(-h, d) };
        var g = new MeshGeometry3D();
        Action<Point3D, Vector3D, Point> v = (a, n, t) =>
        {
            g.Positions.Add(a);
            g.Normals.Add(n);
            g.TextureCoordinates.Add(t);
        };
        if (lados)
            for (int i = 0; i < 8; i++)
            {
                var a = p[i];
                var b = p[(i + 1) % 8];
                var n = new Vector3D(-(b.Y - a.Y), 0, b.X - a.X);
                n.Normalize();
                int k = g.Positions.Count;
                v(new Point3D(a.X, 0, a.Y), n, new Point(0, 1));
                v(new Point3D(b.X, 0, b.Y), n, new Point(1, 1));
                v(new Point3D(b.X, 1, b.Y), n, new Point(1, 0));
                v(new Point3D(a.X, 1, a.Y), n, new Point(0, 0));
                foreach (var j in new[] { 0, 1, 2, 0, 2, 3 })
                    g.TriangleIndices.Add(k + j);
            }
        if (tampa)
        {
            int k = g.Positions.Count;
            var n = new Vector3D(0, 1, 0);
            v(new Point3D(0, 1, 0), n, new Point(0.5, 0));
            foreach (var a in p)
                v(new Point3D(a.X, 1, a.Y), n, new Point(0.5, 0));
            for (int i = 0; i < 8; i++)
            {
                g.TriangleIndices.Add(k);
                g.TriangleIndices.Add(k + 1 + i);
                g.TriangleIndices.Add(k + 1 + (i + 1) % 8);
            }
        }
        g.Freeze();
        return g;
    }
    static Brush Descida(params object[] v)
    {
        var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        for (int i = 0; i < v.Length; i += 2)
            g.GradientStops.Add(new GradientStop((Color)v[i], Convert.ToDouble(v[i + 1])));
        return g;
    }
    static Material Aceso(Color c)
    {
        var g = new MaterialGroup();
        g.Children.Add(new DiffuseMaterial(Brushes.Black));
        g.Children.Add(new EmissiveMaterial(new SolidColorBrush(c)));
        return g;
    }

    public Abertura(IEnumerable<Torre> jogos)
    {
        Width = 1920;
        Height = 1080;
        ClipToBounds = true;
        torres = jogos.Take(lugares.Length).OrderByDescending(x => x.Min).ToList();
        int maior = torres.Count == 0 ? 0 : torres[0].Min;
        var fundo = new RadialGradientBrush { GradientOrigin = new Point(0.5, 0.44),
                                              Center = new Point(0.5, 0.44), RadiusX = 0.65, RadiusY = 0.72 };
        fundo.GradientStops.Add(new GradientStop(Color.FromRgb(64, 38, 28), 0.0));
        fundo.GradientStops.Add(new GradientStop(Color.FromRgb(42, 25, 19), 0.34));
        fundo.GradientStops.Add(new GradientStop(Color.FromRgb(23, 14, 11), 0.68));
        fundo.GradientStops.Add(new GradientStop(Color.FromRgb(12, 7, 6), 1.0));
        cena.Background = fundo;
        var m = new Model3DGroup();
        m.Children.Add(new AmbientLight(Color.FromRgb(74, 62, 56)));
        m.Children.Add(luz);
        m.Children.Add(new DirectionalLight(Color.FromRgb(56, 40, 32), new Vector3D(-0.8, -0.2, -0.2)));
        var lados = Caixa(true, false);
        var inteira = Caixa(true, true);
        corChao = Descida(Color.FromArgb(66, AMBAR.R, AMBAR.G, AMBAR.B), 0,
                          Color.FromArgb(0, AMBAR.R, AMBAR.G, AMBAR.B), 1);
        corRisco = new SolidColorBrush(Color.FromRgb(236, 196, 148));
        foreach (var t in torres)
            t.Chao = new Peca(m, lados, new DiffuseMaterial(corChao));
        var r = new MaterialGroup();
        r.Children.Add(new DiffuseMaterial(corRisco));
        risco = new Peca(m, inteira, r);
        var corpo = Descida(CINZA, 0, Color.FromRgb(168, 146, 128), 0.6, Color.FromRgb(68, 48, 40), 1);
        corpo.Freeze();
        tinta = new DiffuseMaterial(corpo);
        var ordem = torres.Select((t, i) => i).OrderBy(i => lugares[i][0]).ToList();
        for (int i = 0; i < torres.Count; i++)
        {
            var t = torres[i];
            t.X = lugares[i][0];
            t.Z = lugares[i][1];
            t.L = lugares[i][2];
            t.Alt = Altura(t.Min, maior) + 0.12 * ((i * 7) % 5) / 4;
            int vez = ordem.IndexOf(i);
            t.Comeca = 0.75 + vez * (SOBEM - 0.75 - SUBIDA) / Math.Max(1, torres.Count - 1);
            t.Barra = torres.Count < 4 ? i : vez * 4 / torres.Count;
            var mc = new MaterialGroup();
            mc.Children.Add(tinta);
            mc.Children.Add(new EmissiveMaterial(t.Barra == 2 ? brilhoAmbar : brilho));
            t.Corpo = new Peca(m, inteira, mc);
            t.Topo = new Peca(m, inteira, Aceso(t.Cor));
        }
        vista = new Viewport3D { Width = 1920, Height = 1080, Camera = cam, IsHitTestVisible = false };
        vista.Children.Add(new ModelVisual3D { Content = m });
        var tv = new TransformGroup();
        tv.Children.Add(tamVista);
        tv.Children.Add(lugarVista);
        vista.RenderTransform = tv;
        cena.Children.Add(vista);
        linha = Inicio.Texto(25, FontWeights.Normal);
        linha.Width = 1920;
        linha.TextAlignment = TextAlignment.Center;
        linha.Foreground = new SolidColorBrush(Color.FromRgb(210, 192, 174));
        linha.Text = "Preparando o PC";
        SetTop(linha, 958);
        cena.Children.Add(linha);
        cena.Children.Add(cortina);
        Children.Add(cena);
        palavra = Inicio.Texto(112, FontWeights.Bold);
        palavra.Inlines.Add(new Run("Tela") { Foreground = new SolidColorBrush(CREME) });
        palavra.Inlines.Add(new Run("Jogos") { FontFamily = new FontFamily("Segoe UI"),
                                               FontWeight = FontWeights.Light,
                                               Foreground = new SolidColorBrush(AMBAR) });
        palavra.RenderTransform = entra;
        palavra.Measure(new Size(2000, 400));
        esq = (1920 - GRANDE - 40 - palavra.DesiredSize.Width) / 2;
        SetLeft(palavra, GRANDE + 40);
        SetTop(palavra, 96 * GRANDE / 104 - palavra.BaselineOffset);
        marca.Children.Add(Marca(GRANDE));
        marca.Children.Add(palavra);
        var tg = new TransformGroup();
        tg.Children.Add(tam);
        tg.Children.Add(lugar);
        marca.RenderTransform = tg;
        Children.Add(marca);
        Quadro(0);
    }
    // Mostra uma etapa por vez, na ordem em que terminaram, sempre em uma linha so.
    public void Etapas(Dictionary<string, KeyValuePair<string, bool>> v, double t)
    {
        if (fim || t - ultima < 0.55 || t < 0.7)
            return;
        var e = Preparo.Etapas.Select(x => x[0]).FirstOrDefault(x => !feitas.Contains(x) && v.ContainsKey(x));
        if (e != null)
        {
            feitas.Add(e);
            Dizer((e == "placa" || e == "espaco" ? Preparo.Etapas.First(x => x[0] == e)[1] + ": " : "") +
                      v[e].Key,
                  t);
        }
        else if (v.ContainsKey(Preparo.FIM))
        {
            fim = true;
            Dizer(v[Preparo.FIM].Key, t);
        }
    }
    void Dizer(string s, double t)
    {
        ultima = mudou = t;
        linha.Text = s;
    }
    public Action TocarLogo;
    public void Pular()
    {
        pulou = fim = true;
    }
    // Desenha o instante t. Se o preparo demorar, a luz passeia devagar pelas torres ate ele terminar.
    public void Quadro(double t)
    {
        if (Acabou)
            return;
        if (tLogo < 0 && (pulou || t >= SOBEM && (Pronta || t > DEMORA)))
        {
            if (!Pronta)
                Dizer("Pode jogar, o preparo continua", t);
            tLogo = t;
        }
        double s = tLogo < 0 ? -1 : t - tLogo;
        // Do 3D para o 2D: a camera se afasta e fecha a lente no mesmo passo, entao a perspectiva some sem a
        // cena mudar de tamanho.
        double junta = Macio(s / (FORMA * 0.92)), plano = Suave(s / FORMA),
               k = 0.8 * (1 - Math.Exp(-t / 1.7));
        k += (1 - k) * junta;
        var pos = new Point3D(Entre(-3.4, 0, k), Entre(2.55, 1.85, k), Entre(11.2, 11.8, k));
        var mira = new Point3D(Entre(0.15, 0, k), Entre(1.5, 1.85, k), 0);
        double zoom = Math.Pow(LONGE, plano);
        pos = mira + (pos - mira) * zoom;
        cam.Position = pos;
        cam.LookDirection = mira - pos;
        cam.FieldOfView = 360 / Math.PI * Math.Atan(Math.Tan(57 * Math.PI / 360) / zoom);
        double espera = Math.Max(0, (tLogo < 0 ? t : tLogo) - SOBEM);
        luz.Direction = new Vector3D(0.75 * Math.Cos(espera * 0.9), -0.25, -0.45);
        double g = CHEIA / 104;
        int ni = 0;
        foreach (var x in torres)
        {
            double r = torres.Count < 2 ? 0 : (x.Comeca - 0.75) / (SOBEM - 0.75 - SUBIDA);
            junta = Suave((s - 0.35 * r) / (FORMA - 0.35));
            double raso =
                Macio((s - 0.2) /
                      (FORMA - 0.4)); // cada torre sai na sua vez, e a profundidade some junto com a camera
            var b = simbolo[x.Barra];
            double bx = (CX + (b[0] + 9) * g - 960) / PX, by = 1.85 - (CY + 96 * g - 540) / PX,
                   sobe = Freia((t - x.Comeca) / SUBIDA), h = Entre(x.Alt * sobe, b[1] * g / PX, junta),
                   cx = Entre(x.X, bx, junta), cy = Entre(0, by, plano),
                   cz = Entre(x.Z, -0.003 * ni++, junta), l = Entre(x.L, 18 * g / PX, junta),
                   f = Entre(x.L, DENTRO, raso);
            if (sobe <= 0 && junta <= 0)
            {
                l = f = 0.0001;
            }
            x.Corpo.Em(cx, cy, cz, l, h, f);
            x.Topo.Em(cx, cy + h, cz, l, 0.036 * (1 - Lim(junta * 2.2)) * Lim(sobe * 4), f);
            double ch = Math.Min(h, 1.3) * (1 - 0.6 * junta);
            x.Chao.Em(cx, cy - ch - 0.004, cz, l, ch, f);
        }
        junta = Macio(s / 1.0);
        double cresce = Freia((t - 0.1) / 1.1);
        risco.Em(0, -0.006, 0, 7.6 * cresce + 0.001, 0.012, 0.024);
        corRisco.Opacity = (1 - 0.7 * Suave((t - 1.2) / 2.2)) * (1 - junta);
        corChao.Opacity = 1 - junta;
        // As torres clareiam no caminho e chegam iguais a logo; so entao a logo cobre as torres, sem imagem
        // dupla.
        double luzK = Macio((s - 0.1) / (FORMA - 0.2));
        brilho.Color = Color.FromRgb((byte)(CREME.R * luzK), (byte)(CREME.G * luzK), (byte)(CREME.B * luzK));
        brilhoAmbar.Color =
            Color.FromRgb((byte)(AMBAR.R * luzK), (byte)(AMBAR.G * luzK), (byte)(AMBAR.B * luzK));
        byte sobra = (byte)(255 * (1 - luzK));
        tinta.Color = Color.FromRgb(sobra, sobra, sobra);
        double troca = Macio((s - FORMA) / 0.22), sai = Suave((s - LOGO) / (SAI * 0.9));
        vista.Opacity = troca < 1 ? 1 : 0;
        marca.Opacity = troca;
        entra.X = -34 * (1 - Freia((s - FORMA + 0.1) / 1.0));
        palavra.Opacity = Suave((s - FORMA + 0.1) / 0.7) * (1 - Lim(sai * 2.6));
        // O deslize para abrir espaco ao nome comeca antes de as torres pararem, e leva as torres junto: nao
        // ha parada entre um movimento e o outro.
        double anda = Suave((s - FORMA + 0.75) / 1.45),
               q = Entre(Entre(CHEIA / GRANDE, 1, anda), CANTO / GRANDE, sai);
        tam.ScaleX = tam.ScaleY = q;
        lugar.X = Entre(Entre(CX, esq, anda), CANTOX, sai);
        lugar.Y = Entre(Entre(CY, TOPO, anda), CANTOY, sai);
        double qv = q * GRANDE / CHEIA;
        tamVista.ScaleX = tamVista.ScaleY = qv;
        lugarVista.X = lugar.X - CX * qv;
        lugarVista.Y = lugar.Y - CY * qv;
        cortina.Opacity = 1 - Suave(t / 0.8);
        linha.Opacity = Suave((t - 0.4) / 0.5) * Suave((t - mudou) / 0.35 + 0.15) * (1 - Lim(sai * 3));
        Saindo = s >= LOGO + 0.5;
        cena.Opacity = 1 - Macio((s - LOGO - 0.5) /
                                 (SAI - 0.5)); // a tela de jogos so aparece quando a logo ja saiu do meio
        if (s >= FORMA - 0.2 && !acorde)
        {
            acorde = true;
            if (TocarLogo != null)
                TocarLogo();
        }
        if (s >= LOGO + SAI)
            Acabou = true;
    }
    public double[] Sinos()
    {
        return torres.OrderBy(x => x.Comeca).Select(x => x.Comeca).ToArray();
    }
}

// Sons da abertura, somados na hora. Cada som usa a propria saida, entao o acorde entra sem cortar o fundo.
class Onda
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct FMT
    {
        public ushort tipo, canais;
        public uint hz, bps;
        public ushort bloco, bits, extra;
    }
    [DllImport("winmm.dll")]
    static extern int waveOutOpen(out IntPtr h, int id, ref FMT f, IntPtr c, IntPtr i, int fl);
    [DllImport("winmm.dll")]
    static extern int waveOutPrepareHeader(IntPtr h, IntPtr w, int t);
    [DllImport("winmm.dll")]
    static extern int waveOutUnprepareHeader(IntPtr h, IntPtr w, int t);
    [DllImport("winmm.dll")]
    static extern int waveOutWrite(IntPtr h, IntPtr w, int t);
    [DllImport("winmm.dll")]
    static extern int waveOutReset(IntPtr h);
    [DllImport("winmm.dll")]
    static extern int waveOutClose(IntPtr h);
    const int HZ = 44100;
    IntPtr h, mem, cab;
    static readonly int TAM = 4 * IntPtr.Size + 16; // cabecalho: 48 bytes em 64 bits
    // nota: hz, inicio, ataque, duracao, volume
    public static float[] Somar(double seg, IEnumerable<double[]> notas)
    {
        var v = new float[(int)(seg * HZ)];
        foreach (var n in notas)
        {
            int a = (int)(n[1] * HZ), q = Math.Min(v.Length - a, (int)(n[3] * HZ));
            double w = 2 * Math.PI * n[0] / HZ;
            for (int i = 0; i < q; i++)
            {
                double t = (double)i / HZ,
                       e = Math.Min(1, t / n[2]) * Math.Pow(1 - (double)i / (n[3] * HZ), 1.8);
                v[a + i] += (float)(n[4] * e *
                                    (Math.Sin(w * i) + 0.32 * Math.Sin(2 * w * i + 0.4) +
                                     0.1 * Math.Sin(3.003 * w * i)));
            }
        }
        return v;
    }
    public static float[] Fundo(double[] sinos)
    {
        var tom = new[] { 220.0, 261.63, 293.66, 329.63, 392, 440, 493.88, 523.25, 587.33, 659.25 };
        return Somar(11,
                     new[] { 73.42, 110.0, 164.81, 174.61, 73.9 }
                         .Select((f, i) => new[] { f, 0, 1.8, 10.9, i == 0 ? 0.13 : 0.055 })
                         .Concat(sinos.Select((s, i) => new[] { tom[i % 10], s + 0.1, 0.02, 1.1, 0.055 })));
    }
    // A outra abertura: so um tapete de notas que sobe devagar, sem sinos.
    public static float[] Calma()
    {
        return Somar(11, new[] { 65.41, 98.0, 130.81, 164.81, 196.0, 246.94, 293.66 }.Select(
                             (f, i) => new[] { f, i * 0.7, 2.6, 10.9 - i * 0.7, i == 0 ? 0.12 : 0.05 }));
    }
    public static float[] Acorde()
    {
        return Somar(3.2, new[] { 146.83, 220, 293.66, 369.99, 440 }.Select(
                              (f, i) => new[] { f, i * 0.03, 0.05, 3.0, 0.075 }));
    }
    public void Tocar(float[] v, float ganho = 1)
    {
        Parar();
        var f = new FMT { tipo = 1, canais = 1, hz = HZ, bps = HZ * 2, bloco = 2, bits = 16 };
        if (waveOutOpen(out h, -1, ref f, IntPtr.Zero, IntPtr.Zero, 0) != 0)
        {
            h = IntPtr.Zero;
            return;
        } // sem saida de som: segue mudo
        var b = new short[v.Length];
        for (int i = 0; i < v.Length; i++)
            b[i] = (short)(Math.Max(-1, Math.Min(1, v[i] * ganho)) * 30000);
        mem = Marshal.AllocHGlobal(b.Length * 2);
        Marshal.Copy(b, 0, mem, b.Length);
        cab = Marshal.AllocHGlobal(TAM);
        for (int i = 0; i < TAM; i += 4)
            Marshal.WriteInt32(cab, i, 0);
        Marshal.WriteIntPtr(cab, mem);
        Marshal.WriteInt32(cab, IntPtr.Size, b.Length * 2);
        waveOutPrepareHeader(h, cab, TAM);
        waveOutWrite(h, cab, TAM);
    }
    public void Parar()
    {
        if (h == IntPtr.Zero)
            return;
        waveOutReset(h);
        waveOutUnprepareHeader(h, cab, TAM);
        waveOutClose(h);
        Marshal.FreeHGlobal(cab);
        Marshal.FreeHGlobal(mem);
        h = IntPtr.Zero;
    }
}
