// Aviso de conquista: a torre do jogo sobe, a janela nova cai no lugar, a luz corre de baixo para cima e o texto abre. Um relogio so para tudo.
// Lugar: no alto e no centro, ou em um dos cantos, por cima do aviso da Steam. A pessoa escolhe.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using IOPath = System.IO.Path;

static class LugarAviso {
  // Canto: b = baixo, c = cima, d = direita, e = esquerda. A Steam vem de fabrica embaixo, a direita.
  public static readonly string[] TODOS = { "centro", "bd", "be", "cd", "ce" };
  public static string Nome(string v) { return v == "bd" ? "Sobre a Steam: embaixo, à direita" : v == "be" ? "Sobre a Steam: embaixo, à esquerda" : v == "cd" ? "Sobre a Steam: em cima, à direita" : v == "ce" ? "Sobre a Steam: em cima, à esquerda" : "No alto, no centro"; }
  static string Arq(string dir) { return IOPath.Combine(Mapa.Teste ?? dir, "conquistas_lugar.txt"); }
  public static string Ler(string dir) { try { var a = Arq(dir); var v = File.Exists(a) ? File.ReadAllText(a).Trim() : ""; return TODOS.Contains(v) ? v : "centro"; } catch (IOException) { return "centro"; } catch (UnauthorizedAccessException) { return "centro"; } }
  public static bool Por(string dir, string v) { try { File.WriteAllText(Arq(dir), v); return true; } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; } }
  public static IEnumerable<string> Testar(string pasta) {
    var antes = Mapa.Teste; Mapa.Teste = IOPath.Combine(pasta, "lugar"); Directory.CreateDirectory(Mapa.Teste); try { File.Delete(Arq("")); bool a = Ler("") == "centro"; Por("", "bd"); bool b = Ler("") == "bd"; File.WriteAllText(Arq(""), "xx"); yield return (a && b && Ler("") == "centro" ? "PASSOU  " : "FALHOU  ") + "aviso de conquista: comeca no centro e guarda o canto"; } finally { Mapa.Teste = antes; }
  }
}

partial class Inicio {
  public class AvisoConquista {
    const double W = 1160, H = 260, SOBRA = 40, TORRE = 46, AX = 92, ICONE = 82; static readonly Queue<AvisoConquista> fila = new Queue<AvisoConquista>(); static AvisoConquista atual; public static bool NaTela { get { return atual != null; } }
    readonly double ALT; public static List<double> Ritmo; public static bool Copiado; public readonly Canvas Tela = new Canvas { Width = W, Height = H, ClipToBounds = true }; readonly Grid grupo; readonly Border caixa; readonly Grid g; readonly FrameworkElement falas, lado, icone; readonly Edificio torre; readonly double larg, topo; readonly TranslateTransform anda = new TranslateTransform(), corre = new TranslateTransform(), entraFala = new TranslateTransform(), subida = new TranslateTransform(); readonly bool mudo, canto, direita, embaixo, festa; readonly string som; readonly int tipo; Faixa janela;
    static string S(string s, int n) { s = Regex.Replace(s ?? "", @"\s+", " ").Trim(); return s.Length > n ? s.Substring(0, n - 1).TrimEnd() + "…" : s; }
    static readonly Color CINZA = Color.FromRgb(200, 200, 208), CORPO = Color.FromRgb(15, 15, 19);
    // A cor mais viva da imagem, clareada para se ler no escuro. Imagem sem cor: branco.
    public static Color Viva(BitmapSource im) {
      if (im == null) return Colors.White; var q = new FormatConvertedBitmap(new TransformedBitmap(im, new ScaleTransform(16.0 / im.PixelWidth, 16.0 / im.PixelHeight)), PixelFormats.Bgra32, null, 0); int w = q.PixelWidth, h = q.PixelHeight; var b = new byte[w * h * 4]; q.CopyPixels(b, w * 4, 0); double r = 0, v = 0, a = 0, p = 0; for (int i = 0; i < b.Length; i += 4) { double mx = Math.Max(b[i], Math.Max(b[i + 1], b[i + 2])), mn = Math.Min(b[i], Math.Min(b[i + 1], b[i + 2])), k = (mx - mn) * (mx - mn) * mx; a += b[i] * k; v += b[i + 1] * k; r += b[i + 2] * k; p += k; }
      if (p / (w * h) < 60000) return Colors.White; double m = Math.Max(r, Math.Max(v, a)); Func<double, byte> c = x => (byte)(255 * (0.3 + 0.7 * x / m)); return Color.FromRgb(c(r), c(v), c(a));
    }
    static Color A(Color c, int a) { return Color.FromArgb((byte)a, c.R, c.G, c.B); }
    static Brush Fixa(Brush b) { b.Freeze(); return b; }
    public static int TipoDe(Feito f) { return f.Tipo >= 0 ? f.Tipo : Raridade(f); }
    public static string SomDe(Feito f) { int t = TipoDe(f); return t == 3 ? "platina" : t == 2 ? "conquistarara" : "conquista"; }
    // A ultima do jogo ganha um segundo aviso, so da platina.
    public static Feito DaPlatina(Feito f) { return new Feito { Chave = "platina", Id = f.Id, Cabeca = "Platina conquistada", Nome = string.IsNullOrEmpty(f.Jogo) ? "Jogo platinado" : f.Jogo, Des = "Você ganhou todas as " + f.Total + " conquistas", Tipo = 3 }; }

    public AvisoConquista(Feito f, BitmapSource im, double y, bool toca, string lugar = "centro", BitmapSource arte = null) {
      tipo = TipoDe(f); festa = tipo >= 2; mudo = !toca; som = SomDe(f); topo = y; canto = lugar != "centro"; ALT = canto ? 152 : 122; // o da Steam tem 136 de altura: no canto o cartao passa dela
       embaixo = lugar[0] == 'b'; direita = canto && lugar[1] == 'd'; var tinta = TintaPronta(f.Id); var viva = tinta != null ? tinta.A : Viva(arte ?? im); var cor = festa ? Metal(tipo) : viva == Colors.White ? SEMARTE : viva;
      var fa = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, RenderTransform = entraFala }; falas = fa; double xf = AX + (im == null ? 14 : ICONE + 34); fa.Margin = new Thickness(xf, 0, 0, 3);
      var cab = Lado(); cab.Children.Add(Texto(f.Cabeca ?? (tipo == 2 ? "Conquista rara" : "Conquista desbloqueada"), 18, FontWeights.SemiBold, Mescla(cor, Colors.White, 0.35))); if (!string.IsNullOrEmpty(f.Jogo)) { var n = Texto(18, FontWeights.Normal); n.Text = S(f.Jogo, 34); n.Foreground = new SolidColorBrush(Color.FromRgb(168, 168, 176)); n.Margin = new Thickness(14, 0, 0, 0); cab.Children.Add(n); } fa.Children.Add(cab);
      var t = Texto(S(f.Nome, 60), 30, FontWeights.SemiBold, Colors.White); fa.Children.Add(t); if (f.Des != "") fa.Children.Add(Texto(S(f.Des, 110), 18, FontWeights.Normal, CINZA)); foreach (var x in fa.Children.OfType<TextBlock>()) { x.MaxWidth = 540; x.TextTrimming = TextTrimming.CharacterEllipsis; x.HorizontalAlignment = HorizontalAlignment.Left; }
      var nums = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 30, 3) }; lado = nums; if (f.Total > 0) nums.Children.Add(Texto(f.Tem + " de " + f.Total, 25, FontWeights.SemiBold, Colors.White)); if (f.Quantos > 0) nums.Children.Add(Texto((f.Quantos < 10 ? f.Quantos.ToString("0.#") : Math.Round(f.Quantos).ToString()) + "% dos jogadores têm", 17, FontWeights.Normal, tipo == 2 ? cor : CINZA)); foreach (var x in nums.Children.OfType<TextBlock>()) x.HorizontalAlignment = HorizontalAlignment.Right;
      fa.Measure(new Size(W, ALT)); nums.Measure(new Size(W, ALT)); larg = Math.Max(canto ? 620 : 0, Math.Min(W - 40, Math.Ceiling(fa.DesiredSize.Width + (nums.Children.Count > 0 ? nums.DesiredSize.Width + 44 : 44))));

      // O cartao: a arte do jogo aparece na ponta, longe do texto. A cor entra pelo pe da torre.
      g = new Grid { Width = larg, Height = ALT, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
      if (arte != null) { var fu = new Image { Source = arte, Width = larg, Height = ALT, Stretch = Stretch.UniformToFill, Opacity = 0.4 }; fu.OpacityMask = Fixa(new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, new Point(0.4, 0), new Point(1, 0))); g.Children.Add(new Grid { Width = larg, Height = ALT, ClipToBounds = true, Children = { fu, new Rectangle { Fill = Fixa(new SolidColorBrush(A(CORPO, 120))) } } }); }
      var luz = new RadialGradientBrush { MappingMode = BrushMappingMode.Absolute, Center = new Point(50, ALT), GradientOrigin = new Point(50, ALT), RadiusX = 420, RadiusY = 190 }; luz.GradientStops.Add(new GradientStop(A(cor, 105), 0)); luz.GradientStops.Add(new GradientStop(A(cor, 0), 1)); g.Children.Add(new Rectangle { Width = larg, Height = ALT, Fill = Fixa(luz) });
      // A luz do farol passa uma vez pelo cartao.
      var br = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) }; br.GradientStops.Add(new GradientStop(A(cor, 0), 0)); br.GradientStops.Add(new GradientStop(A(Mescla(cor, Colors.White, 0.5), festa ? 95 : 50), 0.7)); br.GradientStops.Add(new GradientStop(A(cor, 0), 1)); var tb = new TransformGroup(); tb.Children.Add(new SkewTransform(-34, 0)); tb.Children.Add(corre); g.Children.Add(new Rectangle { Width = 300, Height = ALT, HorizontalAlignment = HorizontalAlignment.Left, Fill = Fixa(br), RenderTransform = tb }); g.Children.Add(fa); g.Children.Add(nums);
      if (im != null) { var fo = new ImageBrush(im) { Stretch = Stretch.UniformToFill }; RenderOptions.SetBitmapScalingMode(fo, BitmapScalingMode.HighQuality); var q = new Rectangle { Width = ICONE, Height = ICONE, RadiusX = 8, RadiusY = 8, Fill = fo, Stroke = Branco(0.2), StrokeThickness = 1, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(AX + 12, 0, 0, 0) }; icone = q; g.Children.Add(q); }
      double fx = canto && !direita ? SOBRA : 0, fy = canto && !embaixo ? SOBRA : 0; g.Margin = new Thickness(fx, fy, 0, 0); var dentro = new Grid(); dentro.Children.Add(g); const double R = 14; dentro.SizeChanged += (s, e) => dentro.Clip = new RectangleGeometry(new Rect(0, 0, e.NewSize.Width, e.NewSize.Height), R, R); dentro.Children.Add(new Border { CornerRadius = new CornerRadius(R), BorderThickness = new Thickness(1.2), BorderBrush = Fixa(new LinearGradientBrush(A(cor, 170), Color.FromArgb(34, 255, 255, 255), 12)) });
      caixa = new Border { Height = ALT + (canto ? SOBRA : 0), CornerRadius = new CornerRadius(R), Background = Fixa(new LinearGradientBrush(Color.FromRgb(25, 25, 31), CORPO, 90)), Child = dentro, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };

      // A torre passa da borda de cima do cartao. No alto da tela nao ha para onde passar, e ela fica dentro.
      double ta = canto ? embaixo ? 184 : 128 : 158; int n1 = f.Total > 0 ? Math.Min(f.Total, 16) : 12, n2 = f.Total > 0 && f.Tem < f.Total ? Math.Max(1, Math.Min(n1 - 1, (int)Math.Round((double)f.Tem / f.Total * n1))) : n1; torre = new Edificio(n1, n2, festa ? CorDeTorre(cor) : tinta != null ? tinta.A : viva != Colors.White ? CorDeTorre(cor) : SEMARTE, TORRE, ta, 0, false, canto ? embaixo ? 54 : 10 : 42, festa || tinta == null ? (Color?)null : tinta.B) { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, RenderTransform = subida }; double base1 = ALT - 13;
      // Tudo em um grupo so, que entra e sai inteiro. O chao da torre fica escondido pelo cartao na subida.
      grupo = new Grid { Width = larg + SOBRA, Height = H, RenderTransform = anda }; double gy = canto ? embaixo ? H - ALT : 0 : 92; caixa.Margin = new Thickness(-fx, gy - fy, 0, 0); torre.Margin = new Thickness(24, gy + base1 - ta - torre.Sobe, 0, 0); var corta = new Grid { Width = larg + SOBRA, Height = H, Clip = new RectangleGeometry(new Rect(-200, -400, 1000, 400 + gy + base1)) }; corta.Children.Add(torre); grupo.Children.Add(caixa); grupo.Children.Add(corta); Canvas.SetLeft(grupo, canto ? direita ? W - larg : 0 : (W - larg) / 2); Tela.Children.Add(grupo); Parado();
    }
    void Larga(double w) { caixa.Width = w + (canto ? SOBRA : 0); }
    // Como fica no meio do aviso: usado nas fotos e quando as animacoes estao desligadas.
    void Parado() { Larga(larg); falas.Opacity = lado.Opacity = 1; corre.X = -900; torre.Luz = 1; torre.Cai = -1; torre.Farol = tipo == 3 ? 0.55 : tipo == 2 ? 0.28 : 0; }
    static double Freia(double p) { p = Math.Max(0, Math.Min(1, p)); return 1 - Math.Pow(1 - p, 4); }
    static double Macio(double p) { p = Math.Max(0, Math.Min(1, p)); return p * p * p * (p * (p * 6 - 15) + 10); }
    public const double DURA = 7.2;
    // t em segundos. No canto o cartao ja chega inteiro, para cobrir o aviso da Steam desde o comeco.
    public void Quadro(double t) {
      double fecha = Macio((t - DURA + 1.2) / 0.6), some = 1 - Macio((t - DURA + 1.35) / 0.35), fim = Macio((t - DURA + 0.6) / 0.6), ini; const double PE = 102;
      if (canto) { ini = 0.3; Larga(larg); caixa.Opacity = 1; anda.X = (direita ? 1 : -1) * (larg + 30) * (1 - Freia(t / 0.34) + Macio((t - DURA + 0.55) / 0.55)); some = 1; torre.Opacity = 1; }
      else { ini = 0.75; double e = Freia(t / 0.45), ab = Macio((t - 0.42) / 0.7) * (1 - fecha); Larga(PE + (larg - PE) * ab); caixa.Opacity = torre.Opacity = Math.Min(1, t / 0.2) * (1 - fim); anda.X = (larg - PE) / 2 * (1 - ab); anda.Y = 26 * (1 - e) + 18 * fim; }
      double sobe = Freia((t - 0.05) / 0.5); subida.Y = (torre.Alto + 20) * (1 - sobe); double q = Math.Max(0, Math.Min(1, (t - 0.5) / 0.34)); torre.Cai = q < 1 ? Math.Max(0.01, 150 * (1 - q * q)) : -1; double bate = t < 0.84 ? 0 : Math.Exp(-(t - 0.84) * 9) * Math.Sin((t - 0.84) * 30) * 3; subida.Y += bate;
      torre.Luz = 0.12 + 0.88 * Macio((t - 0.8) / 0.75); double fa = tipo == 3 ? 1 : tipo == 2 ? 0.5 : 0.22, liga = Freia((t - 1.25) / 0.5); torre.Farol = fa * liga * (1 - (tipo == 3 ? 0.45 : tipo == 2 ? 0.44 : 1) * Macio((t - 2.1) / 1.2));
      double fala = Freia((t - ini - 0.18) / 0.6); falas.Opacity = Math.Min(1, fala * 1.2) * some; entraFala.X = 24 * (1 - fala); lado.Opacity = Macio((t - ini - 0.5) / 0.35) * some; if (icone != null) icone.Opacity = Macio((t - ini - 0.05) / 0.3) * some; corre.X = -360 + (larg + 620) * Macio((t - 1.3) / 1.5);
    }
    // Uma de cada vez: varias juntas esperam na fila.
    public void Mostrar() { fila.Enqueue(this); if (atual == null) Proximo(); }
    static void Proximo() { if (fila.Count == 0) { atual = null; return; } atual = fila.Dequeue(); atual.Ir(); }
    void Ir() {
      bool calmo = Calmo; if (!calmo) Quadro(0); janela = new Faixa(Tela, true, !Copiado && Faixa.PodeSolta) { IsHitTestVisible = false }; janela.SourceInitialized += (s, e) => { var h = janela.Alca; Janelas.SetWindowLong(h, -20, Janelas.GetWindowLong(h, -20) | 0x20); }; int tw = GetSystemMetrics(0), th = GetSystemMetrics(1); double k = th / 1080.0; int w = (int)(W * k), a = (int)(H * k); janela.Show(); Janelas.SetWindowPos(janela.Alca, new IntPtr(-1), !canto ? (tw - w) / 2 : direita ? tw - w : 0, !canto ? (int)((topo - 24) * k) : embaixo ? th - a : 0, w, a, 0x10 | 0x40);
      if (!mudo) Toque.Tocar(som); var rl = System.Diagnostics.Stopwatch.StartNew(); EventHandler passo = null; passo = (s, e) => { double t = rl.Elapsed.TotalSeconds; if (Ritmo != null) Ritmo.Add(t); if (t < DURA) { if (!calmo) Quadro(t); return; } CompositionTarget.Rendering -= passo; janela.Close(); Proximo(); }; CompositionTarget.Rendering += passo;
    }
    public static Feito Exemplo { get { return new Feito { Nome = "Primeira de muitas", Des = "Veja como as suas conquistas vão aparecer.", Tem = 12, Total = 40, Quantos = 48 }; } }
    public static BitmapSource ArteDe(string id) { if (!string.IsNullOrEmpty(id)) TintaDe(Ficha.CapaDe(new Jogo("", "") { Titulo = "", Abrir = "steam://rungameid/" + id }), id); var a = string.IsNullOrEmpty(id) ? null : Ficha.FundoDe(id); return a == null ? null : Abre(a, 900); }
    // O exemplo e a ultima conquista de verdade da conta; sem nenhuma, uma inventada.
    public static void Provar(string dir, bool platina = false) { var d = Dispatcher.CurrentDispatcher; ThreadPool.QueueUserWorkItem(_ => { Feito f = null; BitmapSource im = null, ar = null; try { f = Trofeus.Ultima(Programa.PastaSteam()); if (f != null) { im = Trofeus.Imagem(dir, f.Id, f.Icone); ar = ArteDe(f.Id); } } catch (Exception) { f = null; } f = f ?? Exemplo; if (platina) { f = DaPlatina(f); im = null; } var l = LugarAviso.Ler(dir); d.BeginInvoke((Action)(() => { if (!NaTela) new AvisoConquista(f, im, 26, true, l, ar).Mostrar(); })); }); }
    public static IEnumerable<string> Testar() {
      Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n; var f = Exemplo; f.Jogo = "Jogo"; f.Tem = f.Total; var p = DaPlatina(f); yield return ok("aviso de conquista: a ultima do jogo vira platina", f.Tudo && TipoDe(p) == 3 && p.Nome == "Jogo" && SomDe(p) == "platina" && SomDe(new Feito { Quantos = 3 }) == "conquistarara" && SomDe(new Feito()) == "conquista");
      bool cobre = true, some = true; foreach (var l in LugarAviso.TODOS) { var a = new AvisoConquista(Exemplo, null, 26, false, l); for (double t = 0; t <= DURA; t += 0.1) { a.Quadro(t); if (a.canto && t > 0.6 && t < DURA - 0.7 && (a.caixa.Opacity < 1 || Math.Abs(a.anda.X) > 0.5 || a.caixa.Width < 600)) cobre = false; } a.Quadro(DURA); if (a.canto ? Math.Abs(a.anda.X) < a.larg : a.caixa.Opacity > 0.01) some = false; } yield return ok("aviso de conquista: no canto cobre tudo o tempo todo e no fim sai inteiro", cobre && some);
    }
  }
}
