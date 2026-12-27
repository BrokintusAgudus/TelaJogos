// A cara das conquistas no TelaJogos: cada jogo e uma torre de vidro escuro, como as da abertura do app.
// A luz sobe por dentro, um andar por conquista. Com todos acesos, o alto liga: e a platina.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using IOPath = System.IO.Path;

class Edificio : FrameworkElement {
  static DependencyProperty P(string n, double v) { return DependencyProperty.Register(n, typeof(double), typeof(Edificio), new FrameworkPropertyMetadata(v, FrameworkPropertyMetadataOptions.AffectsRender)); }
  public static readonly DependencyProperty LuzP = P("Luz", 1), FarolP = P("Farol", 0), BrilhoP = P("Brilho", 1), MarcaP = P("Marca", -1);
  public double Luz { get { return (double)GetValue(LuzP); } set { SetValue(LuzP, value); } } // quanto da luz ja subiu
  public double Farol { get { return (double)GetValue(FarolP); } set { SetValue(FarolP, value); } }
  public double Brilho { get { return (double)GetValue(BrilhoP); } set { SetValue(BrilhoP, value); } } // longe, a luz e mais fraca e a torre continua inteira
  public double Marca { get { return (double)GetValue(MarcaP); } set { SetValue(MarcaP, value); } } // andar escolhido na lista
  public double Cai = -1; // distancia do andar novo ate o lugar dele
  public double Facho = 380; public bool Halo = true; // ate onde a luz do alto sobe, e se a torre ilumina em volta
  readonly double f, alt, d, andar, passo, fresta, espelho; readonly int total, acesas, laminas; readonly Color cor; readonly Geometry[] lados; readonly Brush corpo, lado, tampa, vidro, vidroLado, luz, quinaLuz, ladoLuz, fioLuz, sombra; readonly Pen borda;
  public double Sobe { get { return d * 0.32; } } public double Frente { get { return f; } } public double Alto { get { return alt; } }
  static T Fixo<T>(T x) where T : Freezable { x.Freeze(); return x; }
  static Color Com(Color c, double a) { return Color.FromArgb((byte)(255 * Math.Max(0, Math.Min(1, a))), c.R, c.G, c.B); }
  static Color Mais(Color c, double k) { return Color.FromRgb((byte)(c.R + (255 - c.R) * k), (byte)(c.G + (255 - c.G) * k), (byte)(c.B + (255 - c.B) * k)); }
  static Color Menos(Color c, double k) { return Color.FromRgb((byte)(c.R * k), (byte)(c.G * k), (byte)(c.B * k)); }
  static Brush Desce(params object[] v) { var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) }; for (int i = 0; i < v.Length; i += 2) g.GradientStops.Add(new GradientStop((Color)v[i], Convert.ToDouble(v[i + 1]))); return Fixo(g); }
  static Color Cz(int v) { return Color.FromRgb((byte)v, (byte)v, (byte)(v * 1.14)); }
  static Brush Corre(Color a, Color b, Color c) { var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) }; g.GradientStops.Add(new GradientStop(a, 0)); g.GradientStops.Add(new GradientStop(b, 0.45)); g.GradientStops.Add(new GradientStop(c, 1)); return Fixo(g); }
  public Edificio(int quantas, int feitas, Color tom, double frente, double altura, double reflexo) {
    total = Math.Max(1, quantas); acesas = Math.Max(0, Math.Min(total, feitas)); cor = tom; f = frente; alt = altura; d = frente * 0.22; andar = alt / total; espelho = reflexo; Width = f + d; Height = alt + Sobe; IsHitTestVisible = false;
    // Um andar por conquista. Quando sao tantas que virariam riscos, cada lamina junta algumas; quando sao poucas, cada uma vira mais de uma.
    laminas = andar < 5.2 ? Math.Max(1, (int)(alt / 5.2)) : andar > 26 ? total * (int)Math.Ceiling(andar / 26) : total; passo = alt / laminas; fresta = Math.Max(1.4, Math.Min(4, passo * 0.26));
    corpo = Desce(Cz(15), 0, Cz(7), 1); lado = Desce(Cz(10), 0, Cz(5), 1); tampa = Fixo(new SolidColorBrush(Cz(76))); vidro = Corre(Cz(56), Cz(43), Cz(34)); vidroLado = Fixo(new SolidColorBrush(Cz(25))); sombra = Desce(Color.FromArgb(0, 0, 0, 0), 0, Color.FromArgb(0, 0, 0, 0), 0.4, Color.FromArgb(76, 0, 0, 0), 1);
    luz = Corre(Mais(tom, 0.42), Mais(tom, 0.1), Menos(tom, 0.74)); quinaLuz = Fixo(new SolidColorBrush(Mais(tom, 0.6))); ladoLuz = Corre(Menos(tom, 0.52), Menos(tom, 0.4), Menos(tom, 0.26)); fioLuz = Fixo(new SolidColorBrush(Mais(tom, 0.78))); borda = Fixo(new Pen(Fixo(new SolidColorBrush(Color.FromArgb(70, 255, 255, 255))), 1));
    lados = new Geometry[laminas]; double s = Sobe, pe = s + alt; for (int i = 0; i < laminas; i++) { double y = pe - (i + 1) * passo + fresta / 2, b = y + passo - fresta; lados[i] = Quatro(f + 1, y, f + d, y - s, f + d, b - s, f + 1, b); }
  }
  double Nivel { get { return acesas * Math.Max(0, Math.Min(1, Luz)) * andar; } }
  // Ponto na borda direita de um andar, para ligar a lista a ele.
  public Point Andar(double i) { return new Point(f + d, Sobe + alt - (i + 0.5) * andar - Sobe * 0.5); }
  static Geometry Quatro(double ax, double ay, double bx, double by, double cx, double cy, double dx, double dy) { var g = new StreamGeometry(); using (var x = g.Open()) { x.BeginFigure(new Point(ax, ay), true, true); x.LineTo(new Point(bx, by), true, false); x.LineTo(new Point(cx, cy), true, false); x.LineTo(new Point(dx, dy), true, false); } g.Freeze(); return g; }
  void Tampa(DrawingContext dc, double t, Brush b) { dc.DrawGeometry(b, null, Quatro(0, t, d, t - Sobe, f + d, t - Sobe, f, t)); }
  // Cada andar e uma lamina de vidro com uma fresta escura em volta. Acesa, a luz vaza pela frente, pela quina e pelo lado.
  void Corpo(DrawingContext dc) {
    double s = Sobe, pe = s + alt, n = Nivel, q = Math.Max(1.5, f * 0.045); dc.DrawRectangle(corpo, null, new Rect(0, s, f, alt)); dc.DrawGeometry(lado, null, Quatro(f, s, f + d, 0, f + d, pe - s, f, pe)); Tampa(dc, s, tampa); dc.DrawLine(borda, new Point(0, s), new Point(f, s));
    for (int i = 0; i < laminas; i++) {
      double y = pe - (i + 1) * passo + fresta / 2, h = passo - fresta, k = Math.Max(0, Math.Min(1, (n - i * passo) / passo)); if (i == laminas - 1) y += fresta / 4; dc.DrawRectangle(vidro, null, new Rect(1, y, f - 1, h)); dc.DrawGeometry(vidroLado, null, lados[i]); if (k <= 0) continue; k = (0.25 + 0.75 * k) * Math.Min(1, 0.15 + 0.85 * Brilho); if (k < 0.99) dc.PushOpacity(k);
      dc.DrawRectangle(luz, null, new Rect(1, y, f - 1 - q, h)); dc.DrawRectangle(quinaLuz, null, new Rect(f - q, y, q, h)); dc.DrawGeometry(ladoLuz, null, lados[i]); if (h > 3.5) dc.DrawRectangle(fioLuz, null, new Rect(1, y, f - 1, 0.9)); if (k < 0.99) dc.Pop();
    }
    dc.DrawRectangle(sombra, null, new Rect(0, s, f, alt)); dc.DrawGeometry(sombra, null, Quatro(f, s, f + d, 0, f + d, pe - s, f, pe)); // mais escuro perto do chao
    if (n > 0.5 && n < alt - 1) { double y = pe - n; dc.PushOpacity(Brilho); dc.DrawRectangle(fioLuz, null, new Rect(0, y - 1, f, 2)); dc.DrawGeometry(quinaLuz, null, Quatro(f, y - 1, f + d, y - 1 - s, f + d, y + 1 - s, f, y + 1)); dc.Pop(); }
    if (Cai > 0 && acesas > 0) { double h = Math.Max(5, passo - fresta), y = pe - acesas * andar - Cai; dc.DrawRectangle(fioLuz, null, new Rect(0, y, f, h)); dc.DrawGeometry(quinaLuz, null, Quatro(f, y, f + d, y - s, f + d, y + h - s, f, y + h)); Tampa(dc, y, fioLuz); }
    if (acesas >= total && Luz > 0.99 || Farol > 0) { dc.PushOpacity(Math.Min(1, 0.35 + Farol) * Brilho); Tampa(dc, s, fioLuz); dc.Pop(); }
    if (Marca >= 0) { double h = Math.Max(4, andar - fresta), y = pe - (Marca + 0.5) * andar - h / 2; dc.DrawRectangle(Brushes.White, null, new Rect(-4, y, f + 4, h)); dc.DrawGeometry(Brushes.White, null, Quatro(f, y, f + d, y - s, f + d, y + h - s, f, y + h)); }
  }
  Brush Aura(double a) { var g = new RadialGradientBrush(); g.GradientStops.Add(new GradientStop(Com(Mais(cor, 0.25), a), 0)); g.GradientStops.Add(new GradientStop(Com(cor, a * 0.42), 0.35)); g.GradientStops.Add(new GradientStop(Com(cor, a * 0.1), 0.7)); g.GradientStops.Add(new GradientStop(Com(cor, 0), 1)); return Fixo(g); }
  protected override void OnRender(DrawingContext dc) {
    double s = Sobe, pe = s + alt, n = Nivel, k = Brilho * Brilho, m = (f + d) / 2;
    if (Halo && n > 0.5) { dc.DrawEllipse(Aura(0.2 * k), null, new Point(m, pe - n * 0.62), f * 2.6, Math.Max(f * 1.6, n * 0.85)); dc.DrawEllipse(Aura(0.3 * k), null, new Point(m, pe), f * 1.9, f * 0.16); }
    // Platina: um cone de luz macio, sem borda, com um fio claro no meio.
    if (Farol > 0) { double q = Math.Min(1, Farol), h = Math.Min(Facho, alt * 0.85) * q; q *= Brilho; dc.DrawEllipse(Aura(0.75 * q), null, new Point(m, s * 0.5), f * 0.62, h); dc.DrawEllipse(Aura(0.55 * q), null, new Point(m, s * 0.5), f * 1.3, Math.Min(h * 0.6, f * 0.45)); dc.DrawRectangle(Desce(Com(cor, 0), 0, Com(Mais(cor, 0.75), 0.75 * q), 1), null, new Rect(m - Math.Max(1, f * 0.012), s * 0.5 - h, Math.Max(2, f * 0.024), h)); }
    Corpo(dc); if (espelho <= 0) return; var mk = new LinearGradientBrush(Color.FromArgb(96, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), 90) { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(0, pe), EndPoint = new Point(0, pe + espelho) }; mk.Freeze();
    dc.PushOpacityMask(mk); dc.PushClip(Fixo(new RectangleGeometry(new Rect(-4, pe + 1, f + d + 8, espelho)))); dc.PushTransform(new MatrixTransform(1, 0, 0, -1, 0, 2 * pe + 1)); Corpo(dc); dc.Pop(); dc.Pop(); dc.Pop();
  }
}

partial class Inicio {
  // Medalha da casa: as quatro barras da marca. Uma acesa e bronze, duas prata, tres ouro, quatro e a platina, com a luz no alto.
  static FrameworkElement Taca(int tipo, double tam, bool acesa = true) {
    var c = new Canvas { Width = 64, Height = 64 }; double[] h = { 20, 32, 26, 48 }; int[] ordem = { 0, 2, 1, 3 }; var g = new LinearGradientBrush(METAIS[tipo][0], METAIS[tipo][1], 90); g.Freeze();
    if (acesa && tipo == 3) { var l = new Ellipse { Width = 44, Height = 44, Fill = new RadialGradientBrush(Color.FromArgb(170, 200, 236, 255), Color.FromArgb(0, 160, 210, 255)) }; Por(l, 33, -10); c.Children.Add(l); }
    for (int i = 0; i < 4; i++) { bool s = acesa && Array.IndexOf(ordem, i) <= tipo; var r = new Rectangle { Width = 11, Height = h[i], RadiusX = 1.6, RadiusY = 1.6, Fill = s ? (Brush)g : Branco(acesa ? 0.12 : 0.08), Stroke = s ? null : Branco(0.24), StrokeThickness = s ? 0 : 1.2 }; Por(r, 5 + i * 14.5, 58 - h[i]); c.Children.Add(r); if (s) { var b = new Rectangle { Width = 11, Height = 2.4, RadiusX = 1, RadiusY = 1, Fill = Branco(0.75) }; Por(b, 5 + i * 14.5, 58 - h[i]); c.Children.Add(b); } }
    return new Viewbox { Width = tam, Height = tam, Child = c };
  }
  // A cor da torre e a da arte do jogo, viva o bastante para parecer luz. Sem arte, um azul calmo.
  static Color CorDeTorre(Color c) { double m = Math.Max(1.0, Math.Max((double)c.R, Math.Max((double)c.G, (double)c.B))); Func<byte, byte> l = x => (byte)(235 * (0.16 + 0.84 * x / m)); return Color.FromRgb(l(c.R), l(c.G), l(c.B)); }
  static readonly Color SEMARTE = Color.FromRgb(112, 146, 214);
  static Color CorDoCaminho(Caminho c) { if (c.F != null) return CorDeTorre(TomDe(c.F)); var a = c.Id == "" || c.Loja != "Steam" ? null : Ficha.FundoDe(c.Id); if (a == null) return SEMARTE; Color k; lock (tonsJogo) if (tonsJogo.TryGetValue(a, out k)) return CorDeTorre(k); k = CorDa(a); lock (tonsJogo) tonsJogo[a] = k; return CorDeTorre(k); }

  // ---- A cidade: uma torre por jogo. A escolhida fica acesa, com o nome dela ao lado; as outras seguem para o fundo.
  const double CHAO_Y = 846, FRENTE = 92, ONDE = 880; class Predio { public Caminho C; public Edificio E; public Grid G; public TranslateTransform T = new TranslateTransform(); public ScaleTransform S = new ScaleTransform(1, 1); } readonly List<Predio> cidade = new List<Predio>(); StackPanel placaCidade; Canvas rua;
  static double AltoDe(int total) { return 250 + 350 * Math.Pow(Math.Min(total, 140) / 140.0, 0.6); }
  static Rectangle Penumbra(double x) {
    var nevoa = new RadialGradientBrush { Center = new Point(x, 0.56), GradientOrigin = new Point(x, 0.56), RadiusX = 0.62, RadiusY = 0.72 }; nevoa.GradientStops.Add(new GradientStop(Color.FromArgb(178, 22, 22, 28), 0)); nevoa.GradientStops.Add(new GradientStop(Color.FromArgb(214, 12, 12, 16), 0.5)); nevoa.GradientStops.Add(new GradientStop(Color.FromArgb(240, 5, 5, 7), 1)); nevoa.Freeze(); var ne = new Rectangle { Width = 2160, Height = 1320, Fill = nevoa, IsHitTestVisible = false }; Por(ne, -120, -120); return ne;
  }
  void MontarCidade() {
    cidade.Clear(); int vez = montagem; rua = new Canvas { Width = 1920, Height = 1080 }; telaApps.Children.Insert(Math.Min(2, telaApps.Children.Count), rua); // atras das abas e dos filtros
    // Penumbra: a mesma sala escura da abertura, com um pouco da cor do jogo.
    rua.Children.Add(Penumbra(0.56));
    var linha = new Rectangle { Width = 1400, Height = 1.2, Fill = Sombreado(Color.FromArgb(0, 255, 255, 255), Color.FromArgb(74, 255, 255, 255), Color.FromArgb(0, 255, 255, 255)) }; Por(linha, 610, CHAO_Y); rua.Children.Add(linha);
    for (int i = 0; i < naTela.Count; i++) { var c = naTela[i]; var p = new Predio { C = c, G = new Grid { Visibility = Visibility.Collapsed, RenderTransformOrigin = new Point(0.5, 1), Background = Brushes.Transparent } }; int k = i; var tg = new TransformGroup(); tg.Children.Add(p.S); tg.Children.Add(p.T); p.G.RenderTransform = tg; p.G.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (k == tSel) AbrirTrofeu(); else { Toque.Tocar("mover"); tSel = k; AndarCidade(420); } }; p.G.Width = FRENTE * 1.2 + 2; p.G.Height = AltoDe(c.Total) + FRENTE * 0.07 + 2; Por(p.G, ONDE - p.G.Width / 2, CHAO_Y - p.G.Height); rua.Children.Add(p.G); cidade.Add(p); }
    placaCidade = new StackPanel { Width = 620 }; telaApps.Children.Add(placaCidade); AndarCidade(0);
    // As cores vem das artes, fora da linha da tela, comecando pelas torres mais perto da escolhida.
    var l = cidade.OrderBy(p => Math.Abs(cidade.IndexOf(p) - tSel)).ToList(); foreach (var p in l.Take(9)) if (p.C.F != null || p.C.Id == "") Erguer(p, p.C.F == null ? SEMARTE : CorDoCaminho(p.C)); CoresDaCidade(l.Where(p => p.E == null).ToList(), vez);
  }
  void CoresDaCidade(List<Predio> l, int vez) { if (l.Count == 0) return; System.Threading.ThreadPool.QueueUserWorkItem(_ => { foreach (var p in l) { if (vez != montagem) return; var q = p; var k = CorDoCaminho(p.C); Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background, (Action)(() => { if (vez == montagem && q.E == null) Erguer(q, k); })); } }); }
  void Erguer(Predio p, Color cor) { p.E = new Edificio(p.C.Total, p.C.Feitas, cor, FRENTE, AltoDe(p.C.Total), 150) { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Farol = p.C.Completo ? 0.55 : 0 }; p.G.Children.Add(p.E); Clarear(p.E, Math.Abs(cidade.IndexOf(p) - tSel), 0); if (cidade.IndexOf(p) == tSel) Acender(p); }
  static Brush Sombreado(Color a, Color b, Color c) { var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) }; g.GradientStops.Add(new GradientStop(a, 0)); g.GradientStops.Add(new GradientStop(b, 0.5)); g.GradientStops.Add(new GradientStop(c, 1)); g.Freeze(); return g; }
  void Acender(Predio p) { if (p.E == null || Calmo) return; Entra(p.E, Edificio.LuzP, 0, 1, 60, 1000); if (p.C.Completo) Entra(p.E, Edificio.FarolP, 0, 1, 650, 700); }
  // So a escolhida e a que acabou de sair mudam de brilho aos poucos: redesenhar a rua toda a cada quadro pesaria.
  static void Clarear(Edificio e, int longe, int ms) { double v = longe == 0 ? 1 : Math.Max(0.3, 0.62 - (longe - 1) * 0.06); if (longe <= 1 && ms > 0) Anima(e, Edificio.BrilhoP, v, ms); else { e.BeginAnimation(Edificio.BrilhoP, null); e.Brilho = v; } }
  void AndarCidade(int ms) {
    for (int i = 0; i < cidade.Count; i++) { var p = cidade[i]; int dx = i - tSel, a = Math.Abs(dx); bool ve = dx >= -2 && dx <= 7; double x = dx == 0 ? 0 : dx > 0 ? 210 + (dx - 1) * 148 : -170 + (dx + 1) * 90, e = dx == 0 ? 1.12 : Math.Max(0.62, 0.9 - (a - 1) * 0.045), o = dx >= 0 ? dx <= 6 ? 1 : 0 : dx == -1 ? 0.5 : 0; if (!ve && p.G.Visibility == Visibility.Collapsed) { p.T.BeginAnimation(TranslateTransform.XProperty, null); p.T.X = x; continue; } bool nova = p.G.Visibility == Visibility.Collapsed; p.G.Visibility = ve ? Visibility.Visible : Visibility.Collapsed; Panel.SetZIndex(p.G, 50 - a); if (nova) { p.G.BeginAnimation(OpacityProperty, null); p.G.Opacity = 0; } Anima(p.T, TranslateTransform.XProperty, x, ms); Escala(p.S, e, ms); Anima(p.G, OpacityProperty, o, ms); if (p.E != null) Clarear(p.E, a, ms); }
    if (tSel >= cidade.Count) return; if (ms > 0) Acender(cidade[tSel]); var c = cidade[tSel].C; var pc = placaCidade.Children; pc.Clear(); var nu = Texto((int)Math.Floor(c.Parte * 100) + "%", 128, FontWeights.Light, c.Completo ? Metal(3) : Colors.White); nu.Margin = new Thickness(-7, 0, 0, 0); pc.Add(nu); var n = Texto(44, FontWeights.SemiBold); n.Text = c.Nome; n.TextWrapping = TextWrapping.Wrap; n.MaxHeight = 118; n.TextTrimming = TextTrimming.CharacterEllipsis; pc.Add(n);
    var fr = Texto(c.Completo ? "Jogo platinado" : c.Faltam == 1 ? "Falta 1 para platinar" : "Faltam " + c.Faltam + " para platinar", 25, FontWeights.SemiBold, c.Completo ? Metal(3) : Colors.White); fr.Margin = new Thickness(0, 14, 0, 0); pc.Add(fr); var r = Lado(); r.Margin = new Thickness(0, 4, 0, 0); r.Children.Add(Texto(c.Feitas + " de " + c.Total, 21, FontWeights.Normal, CLARO)); var lo = Texto(c.Loja, 21, FontWeights.Normal, CLARO); lo.Margin = new Thickness(26, 0, 0, 0); r.Children.Add(lo); pc.Add(r); placaCidade.Measure(new Size(620, 900)); Por(placaCidade, X0, CHAO_Y - 26 - placaCidade.DesiredSize.Height); if (ms > 0 && !Calmo) Entra(placaCidade, OpacityProperty, 0, 1, 40, 320);
    int k = tSel; System.Threading.ThreadPool.QueueUserWorkItem(_ => { var arq = CapaPlat(c); if (arq != null) Dispatcher.BeginInvoke((Action)(() => { if (modo == "trofeus" && k == tSel) Clima(arq); })); });
  }
}
