// Abertura do modo console: uma cidade a noite em que cada torre e um jogo da pessoa. Mais horas jogadas, torre mais alta.
// Enquanto as torres sobem, a faixa de baixo mostra o preparo do PC, com o que aconteceu de verdade. Desenho e sons proprios.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

class Torre { public string Nome; public ImageSource Capa; public Color Cor; public int Min; public double Alt, Comeca; public TranslateTransform3D Sobe; }

class Abertura : Canvas {
  public const double SOBEM = 4.5, LOGO = 1.5, SAI = 1.0, DEMORA = 16; const double SUBIDA = 1.15, BAIXA = 4, ALTA = 10.4; static readonly Color PRETO = Color.FromRgb(4, 4, 6);
  // x, z e largura de cada torre; a primeira e o jogo mais recente
  static readonly double[][] lugares = { new[] { 0, 0, 1.9 }, new[] { -2.9, -1.4, 1.75 }, new[] { 3.0, -1.1, 1.75 }, new[] { -1.6, 3.0, 1.65 }, new[] { 2.6, 2.8, 1.65 }, new[] { -4.9, 1.5, 1.6 }, new[] { 5.4, 1.0, 1.6 }, new[] { -0.4, -4.2, 1.65 }, new[] { 4.0, -4.3, 1.55 }, new[] { -4.1, -4.6, 1.55 } };
  readonly PerspectiveCamera cam = new PerspectiveCamera { FieldOfView = 71, NearPlaneDistance = 0.3, FarPlaneDistance = 120, UpDirection = new Vector3D(0, 1, 0) }; readonly List<Torre> torres; readonly List<ScaleTransform> barras = new List<ScaleTransform>();
  readonly Rectangle escuro = Cheio(PRETO), cortina = Cheio(Colors.Black); readonly StackPanel logo = new StackPanel { Width = 1920 }; readonly TextBlock palavra, sub; readonly TranslateTransform anda = new TranslateTransform(); readonly Grid faixa = new Grid { Width = 1744 };
  class Linha { public string Id; public FrameworkElement Tudo; public Ellipse Bola; public Path Certo; public TextBlock Valor; public bool Feita; } readonly List<Linha> linhas = new List<Linha>();
  double tLogo = -1, ultima; bool acorde; public bool Acabou { get; private set; } public bool Pronta { get { return linhas.All(x => x.Feita); } }
  static Rectangle Cheio(Color c) { return new Rectangle { Width = 1920, Height = 1080, Fill = new SolidColorBrush(c), Opacity = 0, IsHitTestVisible = false }; }

  public static double Altura(int min, int maior) { return maior <= 0 ? BAIXA : BAIXA + (ALTA - BAIXA) * Math.Pow((double)Math.Min(min, maior) / maior, 0.6); }
  static double Lim(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; } static double Freia(double t) { return 1 - Math.Pow(1 - Lim(t), 5); } static double Suave(double t) { t = Lim(t); return t * t * (3 - 2 * t); }
  static Color Vezes(Color c, double k) { return Color.FromRgb((byte)Math.Min(255, c.R * k), (byte)Math.Min(255, c.G * k), (byte)Math.Min(255, c.B * k)); }
  static Color Mistura(Color a, Color b, double k) { return Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k)); }

  // Simbolo da marca: quatro torres. Serve aqui e no alto da tela de inicio.
  public static Canvas Marca(double tam, Color viva, List<ScaleTransform> sobe) {
    var c = new Canvas { Width = tam, Height = tam }; double k = tam / 104; var b = new[] { new[] { 8, 48, 48.0 }, new[] { 32, 28, 68.0 }, new[] { 56, 10, 86.0 }, new[] { 80, 38, 58.0 } }; var cores = new[] { Color.FromRgb(154, 157, 168), Color.FromRgb(213, 215, 224), Colors.White, viva };
    for (int i = 0; i < 4; i++) { var s = new ScaleTransform(1, 1); var r = new Rectangle { Width = 18 * k, Height = b[i][2] * k, RadiusX = 3 * k, RadiusY = 3 * k, Fill = new SolidColorBrush(cores[i]), RenderTransformOrigin = new Point(0.5, 1), RenderTransform = s }; SetLeft(r, b[i][0] * k); SetTop(r, b[i][1] * k); c.Children.Add(r); if (sobe != null) sobe.Add(s); } return c;
  }

  static GeometryModel3D Face(Material m, Point3D a, Point3D b, Point3D c, Point3D d) { // de baixo na esquerda, no sentido contrario ao relogio
    var g = new MeshGeometry3D { Positions = new Point3DCollection { a, b, c, d }, TextureCoordinates = new PointCollection { new Point(0, 1), new Point(1, 1), new Point(1, 0), new Point(0, 0) }, TriangleIndices = new Int32Collection { 0, 1, 2, 0, 2, 3 } }; g.Freeze(); return new GeometryModel3D(g, m);
  }
  static void Lados(Model3DGroup g, Material m, double x, double z, double w, double y0, double y1) {
    double r = w / 2; var p = new[] { new Point(x - r, z + r), new Point(x + r, z + r), new Point(x + r, z - r), new Point(x - r, z - r) };
    for (int i = 0; i < 4; i++) { var a = p[i]; var b = p[(i + 1) % 4]; g.Children.Add(Face(m, new Point3D(a.X, y0, a.Y), new Point3D(b.X, y0, b.Y), new Point3D(b.X, y1, b.Y), new Point3D(a.X, y1, a.Y))); }
  }
  static void Topo(Model3DGroup g, Material m, double x, double z, double w, double d, double y) { g.Children.Add(Face(m, new Point3D(x - w / 2, y, z + d / 2), new Point3D(x + w / 2, y, z + d / 2), new Point3D(x + w / 2, y, z - d / 2), new Point3D(x - w / 2, y, z - d / 2))); }
  static Material Tinta(Brush b, double luz) { b.Freeze(); var g = new MaterialGroup(); g.Children.Add(new DiffuseMaterial(b)); if (luz > 0) { var e = b.Clone(); e.Opacity = luz; e.Freeze(); g.Children.Add(new EmissiveMaterial(e)); } g.Freeze(); return g; }

  public Abertura(IEnumerable<Torre> jogos) {
    Width = 1920; Height = 1080; Background = new SolidColorBrush(PRETO); ClipToBounds = true; torres = jogos.Take(lugares.Length).ToList(); int maior = torres.Count == 0 ? 0 : torres.Max(x => x.Min); var cena = new Model3DGroup();
    cena.Children.Add(new AmbientLight(Color.FromRgb(74, 74, 80))); cena.Children.Add(new DirectionalLight(Color.FromRgb(200, 197, 192), new Vector3D(-0.45, -0.85, -0.35))); cena.Children.Add(new DirectionalLight(Color.FromRgb(74, 78, 88), new Vector3D(0.6, -0.3, 0.7)));
    Topo(cena, Tinta(new SolidColorBrush(PRETO), 0), 0, 0, 240, 240, 0);
    var sorte = new Random(2026); // cidade em volta: longe do centro, some no escuro
    for (int i = 0; i < 110; i++) { double an = sorte.NextDouble() * Math.PI * 2, ds = 8.2 + 25 * Math.Pow(sorte.NextDouble(), 0.72), w = 0.9 + 1.5 * sorte.NextDouble(), h = 0.6 + 2.8 * sorte.NextDouble(), some = Lim(1.15 - ds / 34); var c = Mistura(PRETO, Color.FromRgb(46, 49, 60), some * (0.7 + 0.5 * sorte.NextDouble()));
      double x = Math.Cos(an) * ds, z = Math.Sin(an) * ds; Lados(cena, Tinta(new LinearGradientBrush(c, PRETO, 90), 0), x, z, w, 0, h); Topo(cena, Tinta(new SolidColorBrush(Vezes(c, 1.25)), 0), x, z, w, w, h); }
    for (int i = 0; i < torres.Count; i++) {
      var t = torres[i]; var l = lugares[i]; double x = l[0], z = l[1], w = l[2], capa = w * 1.5; t.Alt = Altura(t.Min, maior); t.Comeca = 0.9 + i * (SOBEM - 0.9 - SUBIDA) / Math.Max(1, lugares.Length - 1); var g = new Model3DGroup(); t.Sobe = new TranslateTransform3D(0, -t.Alt - 0.1, 0); g.Transform = t.Sobe;
      if (t.Capa != null) Lados(g, Tinta(new ImageBrush(t.Capa) { Stretch = Stretch.UniformToFill }, 0.42), x, z, w, t.Alt - capa, t.Alt); else Lados(g, Tinta(new LinearGradientBrush(t.Cor, Vezes(t.Cor, 0.5), 90), 0.3), x, z, w, t.Alt - capa, t.Alt);
      var corpo = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) }; corpo.GradientStops.Add(new GradientStop(Vezes(t.Cor, 0.62), 0)); corpo.GradientStops.Add(new GradientStop(PRETO, 0.92)); if (t.Alt > capa) Lados(g, Tinta(corpo, 0.2), x, z, w, 0, t.Alt - capa);
      Topo(g, Tinta(new LinearGradientBrush(Vezes(t.Cor, 0.95), Vezes(t.Cor, 0.6), 45), 0.12), x, z, w, w, t.Alt); cena.Children.Add(g);
    }
    var vista = new Viewport3D { Width = 1920, Height = 1080, Camera = cam, IsHitTestVisible = false }; vista.Children.Add(new ModelVisual3D { Content = cena }); Children.Add(vista);
    // nevoa: bordas e chao somem no escuro
    var nev = new RadialGradientBrush { GradientOrigin = new Point(0.5, 0.45), Center = new Point(0.5, 0.45), RadiusX = 0.72, RadiusY = 0.8 }; nev.GradientStops.Add(new GradientStop(Color.FromArgb(0, 4, 4, 6), 0.45)); nev.GradientStops.Add(new GradientStop(Color.FromArgb(235, 4, 4, 6), 1)); Children.Add(new Rectangle { Width = 1920, Height = 1080, Fill = nev });
    var pe = new Rectangle { Width = 1920, Height = 300, Fill = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Color.FromArgb(0, 4, 4, 6), 0), new GradientStop(Color.FromArgb(236, 4, 4, 6), 0.5), new GradientStop(Color.FromArgb(250, 4, 4, 6), 1) }, 90) }; SetTop(pe, 780); Children.Add(pe); Children.Add(escuro);
    var lin = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; lin.Children.Add(Marca(108, Color.FromRgb(216, 167, 58), barras)); palavra = Inicio.Texto(94, FontWeights.Bold); palavra.Text = "TelaJogos"; palavra.Margin = new Thickness(36, -14, 0, 0); palavra.RenderTransform = anda; lin.Children.Add(palavra); logo.Children.Add(lin);
    sub = Inicio.Texto(30, FontWeights.SemiBold); sub.Text = "PC pronto para jogar"; sub.Foreground = new SolidColorBrush(Color.FromRgb(200, 201, 210)); sub.HorizontalAlignment = HorizontalAlignment.Center; sub.Margin = new Thickness(0, 24, 0, 0); logo.Children.Add(sub); logo.Opacity = 0; SetTop(logo, 432); Children.Add(logo);
    foreach (var e in Preparo.Etapas) Etapa(e[0], e[1]); SetLeft(faixa, 88); SetTop(faixa, 948); Children.Add(faixa); Children.Add(cortina); Quadro(0);
  }
  void Etapa(string id, string nome) {
    faixa.ColumnDefinitions.Add(new ColumnDefinition()); var p = new StackPanel { Orientation = Orientation.Horizontal, Opacity = 0.4 }; var g = new Grid { Width = 30, Height = 30, Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
    var l = new Linha { Id = id, Tudo = p, Bola = new Ellipse { Stroke = new SolidColorBrush(Color.FromArgb(110, 255, 255, 255)), StrokeThickness = 2 }, Certo = new Path { StrokeThickness = 3, Stroke = new SolidColorBrush(PRETO), StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, Opacity = 0 }, Valor = Inicio.Texto(21, FontWeights.SemiBold) };
    g.Children.Add(l.Bola); g.Children.Add(l.Certo); p.Children.Add(g); var t = new StackPanel(); var a = Inicio.Texto(18, FontWeights.Normal); a.Text = nome; a.Foreground = new SolidColorBrush(Color.FromRgb(170, 172, 182)); t.Children.Add(a); l.Valor.Text = "..."; l.Valor.MaxWidth = 295; l.Valor.TextTrimming = TextTrimming.CharacterEllipsis; t.Children.Add(l.Valor); p.Children.Add(t); Grid.SetColumn(p, linhas.Count); faixa.Children.Add(p); linhas.Add(l);
  }
  // Mostra uma etapa por vez, na ordem em que terminaram. Se o preparo acabou, o que sobrou sai da tela em vez de fingir que foi feito.
  public void Etapas(Dictionary<string, KeyValuePair<string, bool>> v, double t) {
    if (t - ultima < 0.35 || t < 1) return; var l = linhas.FirstOrDefault(x => !x.Feita && v.ContainsKey(x.Id));
    if (l != null) { ultima = t; l.Feita = true; var r = v[l.Id]; l.Valor.Text = r.Key; l.Bola.Fill = l.Bola.Stroke = new SolidColorBrush(r.Value ? Inicio.BOM : Inicio.AVISO); l.Certo.Data = Geometry.Parse(r.Value ? "M8.5,15.5 L13,20 L21.5,10.5" : "M15,8 L15,16 M15,21.5 L15,21.6"); l.Certo.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(220))); l.Tudo.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(280))); }
    else if (v.ContainsKey(Preparo.FIM)) { if (v[Preparo.FIM].Key != "PC pronto") sub.Text = v[Preparo.FIM].Key; foreach (var x in linhas.Where(y => !y.Feita)) { x.Feita = true; x.Tudo.Visibility = Visibility.Collapsed; } }
  }
  public Action TocarLogo;
  // Desenha o instante t. A camera nunca para: se o preparo demorar, segue girando no mesmo passo.
  public void Quadro(double t) {
    if (Acabou) return; if (tLogo < 0 && t >= SOBEM && (Pronta || t > DEMORA)) { if (!Pronta) sub.Text = "Pode jogar, o preparo continua"; tLogo = t; } double s = tLogo < 0 ? -1 : t - tLogo;
    double e = Suave(t / SOBEM), an = (-28 + 7.5 * t + 62 * e) * Math.PI / 180, desce = Freia(t / 5.2), r = 29 - 9.6 * desce + (s > 0 ? 2.4 * Suave(s / 2.5) : 0), y = 24 - 14.6 * desce, olha = 1.6 + 2.4 * desce; var pos = new Point3D(Math.Sin(an) * r, y, Math.Cos(an) * r); cam.Position = pos; cam.LookDirection = new Point3D(0, olha, 0) - pos;
    foreach (var x in torres) x.Sobe.OffsetY = -(x.Alt + 0.1) * (1 - Freia((t - x.Comeca) / SUBIDA));
    double saida = s < LOGO ? 0 : Suave((s - LOGO - 0.4) / (SAI - 0.4)); cortina.Opacity = Math.Max(1 - Suave(t / 1.0), saida); faixa.Opacity = Suave((t - 0.7) / 0.6) * (1 - saida); escuro.Opacity = s < 0 ? 0 : 0.8 * Suave(s / 0.9); logo.Opacity = s < 0 ? 0 : Freia(s / 0.6);
    for (int i = 0; i < barras.Count; i++) barras[i].ScaleY = s < 0 ? 0 : Freia((s - i * 0.09) / 0.55); double p = Freia((s - 0.24) / 0.7); palavra.Opacity = p; anda.X = -26 * (1 - p); sub.Opacity = Suave((s - 0.9) / 0.4);
    if (s >= 0 && !acorde) { acorde = true; if (TocarLogo != null) TocarLogo(); } if (s >= LOGO + SAI) Acabou = true;
  }
  public double[] Sinos() { return torres.Select(x => x.Comeca).ToArray(); }
}

// Sons da abertura, somados na hora. Cada som usa a propria saida, entao o acorde entra sem cortar o fundo.
class Onda {
  [StructLayout(LayoutKind.Sequential, Pack = 1)] struct FMT { public ushort tipo, canais; public uint hz, bps; public ushort bloco, bits, extra; }
  [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr h, int id, ref FMT f, IntPtr c, IntPtr i, int fl);
  [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h, IntPtr w, int t); [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr h, IntPtr w, int t);
  [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h, IntPtr w, int t); [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h); [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr h);
  const int HZ = 44100; IntPtr h, mem, cab; static readonly int TAM = 4 * IntPtr.Size + 16; // cabecalho: 48 bytes em 64 bits
  // nota: hz, inicio, ataque, duracao, volume
  public static float[] Somar(double seg, IEnumerable<double[]> notas) {
    var v = new float[(int)(seg * HZ)]; foreach (var n in notas) { int a = (int)(n[1] * HZ), q = Math.Min(v.Length - a, (int)(n[3] * HZ)); double w = 2 * Math.PI * n[0] / HZ; for (int i = 0; i < q; i++) { double t = (double)i / HZ, e = Math.Min(1, t / n[2]) * Math.Pow(1 - (double)i / (n[3] * HZ), 1.8); v[a + i] += (float)(n[4] * e * (Math.Sin(w * i) + 0.32 * Math.Sin(2 * w * i + 0.4) + 0.1 * Math.Sin(3.003 * w * i))); } } return v;
  }
  public static float[] Fundo(double[] sinos) { var tom = new[] { 220.0, 261.63, 293.66, 329.63, 392, 440, 493.88, 523.25, 587.33, 659.25 }; return Somar(11, new[] { 73.42, 110.0, 164.81, 174.61, 73.9 }.Select((f, i) => new[] { f, 0, 1.8, 10.9, i == 0 ? 0.13 : 0.055 }).Concat(sinos.Select((s, i) => new[] { tom[i % 10], s + 0.1, 0.02, 1.1, 0.055 }))); }
  public static float[] Acorde() { return Somar(3.2, new[] { 146.83, 220, 293.66, 369.99, 440 }.Select((f, i) => new[] { f, i * 0.03, 0.05, 3.0, 0.075 })); }
  public void Tocar(float[] v) {
    Parar(); var f = new FMT { tipo = 1, canais = 1, hz = HZ, bps = HZ * 2, bloco = 2, bits = 16 }; if (waveOutOpen(out h, -1, ref f, IntPtr.Zero, IntPtr.Zero, 0) != 0) { h = IntPtr.Zero; return; } // sem saida de som: segue mudo
    var b = new short[v.Length]; for (int i = 0; i < v.Length; i++) b[i] = (short)(Math.Max(-1, Math.Min(1, v[i])) * 30000); mem = Marshal.AllocHGlobal(b.Length * 2); Marshal.Copy(b, 0, mem, b.Length); cab = Marshal.AllocHGlobal(TAM); for (int i = 0; i < TAM; i += 4) Marshal.WriteInt32(cab, i, 0); Marshal.WriteIntPtr(cab, mem); Marshal.WriteInt32(cab, IntPtr.Size, b.Length * 2); waveOutPrepareHeader(h, cab, TAM); waveOutWrite(h, cab, TAM);
  }
  public void Parar() { if (h == IntPtr.Zero) return; waveOutReset(h); waveOutUnprepareHeader(h, cab, TAM); waveOutClose(h); Marshal.FreeHGlobal(cab); Marshal.FreeHGlobal(mem); h = IntPtr.Zero; }
}
