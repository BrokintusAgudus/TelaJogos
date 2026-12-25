// Modo console: tela de inicio cheia, feita para a TV e para o controle.
// Roda como programa separado (--console) e fecha quando o jogo abre, entao nao gasta nada do jogo.
// Quem troca de tela, ajusta graficos e abre o jogo continua sendo o app da bandeja, por meio de pedidos.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Media;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using IOPath = System.IO.Path;
using Path = System.Windows.Shapes.Path;

// Pedidos da tela de inicio para o app da bandeja: um arquivo e um sinal.
static class Pedido {
  public const string SINAL = "TelaJogos_pedido";
  static string Arq(string dir) { return IOPath.Combine(dir, "pedido.txt"); }
  public static bool Mandar(string dir, params string[] p) {
    try { File.WriteAllText(Arq(dir), string.Join("\t", p)); EventWaitHandle e; if (!EventWaitHandle.TryOpenExisting(SINAL, out e)) return false; using (e) e.Set(); return true; } catch (IOException) { return false; }
  }
  public static string[] Pegar(string dir) { try { var f = Arq(dir); if (!File.Exists(f)) return null; var s = File.ReadAllText(f); File.Delete(f); return s.Split('\t'); } catch (IOException) { return null; } }
}

class Ficha { // um jogo na tela de inicio
  public Jogo G; public string Id, Capa, Fundo, Logo, Info, Ultima, App, Icone; public long Jogado; // App = aplicativo comum, nao e jogo
  static string Achar(string pasta, string filtro, string fora) {
    try { return Directory.Exists(pasta) ? Directory.GetFiles(pasta, filtro, SearchOption.AllDirectories).Where(f => fora == null || !f.Contains(fora)).OrderBy(f => f.Contains("_brazilian") ? 0 : 1).FirstOrDefault() : null; } catch (IOException) { return null; }
  }
  static string Numero(Jogo g) { var id = Regex.Match(g.Abrir ?? "", @"rungameid/(\d+)").Groups[1].Value; return id != "" ? id : Contas.NumeroDe(g.Titulo); } // outra loja: usa a arte do mesmo jogo na Steam
  public static string CapaDe(Jogo g) { var id = Numero(g); if (id == "") return null; var p = IOPath.Combine(Programa.PastaSteam(), @"appcache\librarycache\" + id); return Achar(p, "library_capsule*.jpg", null) ?? Achar(p, "library_600x900*.jpg", null); }
  public static string CapaLarga(Jogo g) { var id = Numero(g); if (id == "") return null; var p = IOPath.Combine(Programa.PastaSteam(), @"appcache\librarycache\" + id); return Achar(p, "library_header*.jpg", "_blur") ?? Achar(p, "header*.jpg", null) ?? Achar(p, "library_hero*.jpg", "_blur") ?? CapaDe(g); }
  public static List<Ficha> Todas(Motor m, string dir) {
    var steam = Programa.PastaSteam(); var horas = Horas(steam);
    var quando = new Dictionary<string, long>(); var nomes = new Dictionary<string, string[]>();
    foreach (var ap in Programa.Bibliotecas()) try { foreach (var f in Directory.GetFiles(ap, "appmanifest_*.acf")) {
      var t = File.ReadAllText(f); Func<string, string> v = k => Regex.Match(t, "\"" + k + "\"\\s+\"([^\"]*)\"").Groups[1].Value; long q; long.TryParse(v("LastPlayed"), out q); quando[v("appid")] = q; nomes[v("appid")] = new[] { v("name"), v("installdir") };
    } } catch (IOException) { } catch (UnauthorizedAccessException) { }
    var telas = new Dictionary<string, string>(); var meus = new Dictionary<string, long>(); string[] part = new string[0];
    try { var f = IOPath.Combine(dir, "telas.txt"); if (File.Exists(f)) foreach (var p in File.ReadAllLines(f).Select(x => x.Split('\t')).Where(x => x.Length == 2)) telas[p[0]] = p[1];
      f = IOPath.Combine(dir, "jogados.txt"); if (File.Exists(f)) foreach (var p in File.ReadAllLines(f).Select(x => x.Split('\t')).Where(x => x.Length == 2)) { long q; if (long.TryParse(p[1], out q)) meus[p[0]] = q; }
      f = IOPath.Combine(dir, "partidas.txt"); if (File.Exists(f)) part = File.ReadAllLines(f); } catch (IOException) { }
    var r = new List<Ficha>();
    foreach (var g in m.Jogos.Where(x => x.Abrir != null)) {
      var id = Regex.Match(g.Abrir, @"rungameid/(\d+)").Groups[1].Value; if (id != "" ? !nomes.ContainsKey(id) : !g.Abrir.Contains("://") && !File.Exists(g.Abrir)) continue;
      r.Add(new Ficha { G = g, Id = id });
    }
    foreach (var n in nomes) if (r.All(x => x.Id != n.Key) && Vigia.EhJogo(n.Value[1]) && !m.Jogos.Any(j => (j.Abrir ?? "").EndsWith("/" + n.Key)))
      r.Add(new Ficha { G = new Jogo(n.Value[1], "") { Titulo = Regex.Replace(n.Value[0], "[®™]", ""), Abrir = "steam://rungameid/" + n.Key }, Id = n.Key });
    foreach (var j in Programa.Instalados().Where(x => x.Loja != "Steam")) r.Add(new Ficha { G = new Jogo(j.Nome, "") { Titulo = j.Titulo, Abrir = j.Abrir }, Id = "", Icone = File.Exists(j.Abrir) ? j.Abrir : null });
    foreach (var x in r) {
      string c; if (telas.TryGetValue(x.G.Nome, out c)) x.G.Casa = c;
      if (x.Id != "") { var p = IOPath.Combine(steam, @"appcache\librarycache\" + x.Id); x.Capa = Achar(p, "library_capsule*.jpg", null) ?? Achar(p, "library_600x900*.jpg", null); x.Fundo = Achar(p, "library_hero*.jpg", "_blur"); x.Logo = Achar(p, "logo*.png", null); quando.TryGetValue(x.Id, out x.Jogado); }
      else { var p = IOPath.Combine(steam, @"appcache\librarycache\" + Numero(x.G)); if (Numero(x.G) != "") { x.Capa = Achar(p, "library_capsule*.jpg", null) ?? Achar(p, "library_600x900*.jpg", null); x.Fundo = Achar(p, "library_hero*.jpg", "_blur"); x.Logo = Achar(p, "logo*.png", null); } }
      long q; if (meus.TryGetValue(x.G.Nome, out q) && q > x.Jogado) x.Jogado = q;
      var res = m.Jogos.Contains(x.G) ? m.Resolucao(x.G) : null; x.Info = Abre(x.G.Casa) + (res == null ? "" : "   •   " + res.Replace("x", " x "));
      var u = part.LastOrDefault(l => l.Contains("  " + x.G.Titulo + ": ")); x.Ultima = u == null ? "" : "Última partida: " + Regex.Match(u, @": (.*?), uso").Groups[1].Value + Sobra(u);
      int min; if (horas.TryGetValue(x.Id, out min) && min > 0) // so a Steam sabe o total de verdade
        x.Ultima += (x.Ultima == "" ? "" : "   •   ") + "Você já jogou " + Tempo(min);
      DateTime dq; if (u != null && DateTime.TryParseExact(u.Substring(0, Math.Min(11, u.Length)), "dd/MM HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dq)) { if (dq > DateTime.Now.AddDays(1)) dq = dq.AddYears(-1); x.Jogado = Math.Max(x.Jogado, (long)(dq.ToUniversalTime() - new DateTime(1970, 1, 1)).TotalSeconds); }
    }
    return r.OrderByDescending(x => x.Jogado).ThenBy(x => x.G.Titulo).Concat(Aplicativos(steam)).ToList();
  }
  // Leitura simples da ultima partida: a placa sobrou ou ficou no limite?
  public static string Sobra(string u) { int p; if (!int.TryParse(Regex.Match(u, @"uso médio (\d+)%").Groups[1].Value, out p)) return ""; return p >= 92 ? ", placa no limite" : p < 60 ? ", sobrou placa" : ", placa bem usada"; }
  public static string Abre(string id) { var d = Tela.De(id); return "Abre n" + Tela.Frase(id) + (d != null && d.Hz >= 90 ? " de " + d.Hz + " Hz" : ""); }
  public static string Tempo(int min) { return min < 60 ? min + " min" : min < 600 && min % 60 > 0 ? min / 60 + " h " + min % 60 + " min" : min / 60 + " h"; }
  // Minutos que a Steam contou para cada jogo, em todas as contas deste PC.
  public static Dictionary<string, int> Horas(string steam) {
    var r = new Dictionary<string, int>();
    try { var u = IOPath.Combine(steam, "userdata"); if (Directory.Exists(u)) foreach (var c in Directory.GetDirectories(u)) { var f = IOPath.Combine(c, @"config\localconfig.vdf"); if (File.Exists(f)) Minutos(File.ReadAllLines(f), r); } } catch (IOException) { } catch (UnauthorizedAccessException) { }
    return r;
  }
  public static void Minutos(string[] linhas, Dictionary<string, int> r) {
    var pilha = new Stack<string>(); string nome = "";
    foreach (var l in linhas) { var t = l.Trim();
      if (t == "{") pilha.Push(nome); else if (t == "}") { if (pilha.Count > 0) pilha.Pop(); }
      else { var p = t.Split('"'); if (p.Length == 3) nome = p[1]; else if (p.Length == 5 && p[1] == "Playtime" && pilha.Count > 1) { int m, a; if (pilha.ElementAt(1) == "apps" && int.TryParse(p[3], out m)) { r.TryGetValue(pilha.Peek(), out a); r[pilha.Peek()] = Math.Max(a, m); } } } }
  }
  static List<Ficha> Aplicativos(string steam) {
    var r = new List<Ficha>(); var la = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); Action<string, string, string, string> por = (n, app, ico, info) => r.Add(new Ficha { G = new Jogo("app:" + n, "") { Titulo = n }, Id = "", App = app, Icone = ico, Info = info, Ultima = "" });
    var st = IOPath.Combine(la, @"Programs\Stremio\stremio-shell-ng.exe"); if (File.Exists(st)) por("Stremio", st, st, "Filmes e séries");
    var se = IOPath.Combine(steam, "steam.exe"); if (File.Exists(se)) por("Steam em tela cheia", "steam://open/bigpicture", se, "Loja, amigos e biblioteca, feita para o controle");
    if (Directory.Exists(IOPath.Combine(la, @"Packages\Microsoft.GamingApp_8wekyb3d8bbwe"))) por("Xbox", @"shell:AppsFolder\Microsoft.GamingApp_8wekyb3d8bbwe!Microsoft.Xbox.App", null, "Aplicativo do Xbox");
    return r;
  }
}

class Inicio : Window {
  Color acento = Color.FromRgb(0, 146, 138); readonly Dictionary<string, Color> cores = new Dictionary<string, Color>(); static readonly FontFamily Letra = new FontFamily("Segoe UI Variable Display, Segoe UI"); const double LARG = 200, ALT = 300, VAO = 26, X0 = 110;
  readonly string dir; readonly List<Ficha> fichas; readonly Controle ctl = new Controle(); readonly Canvas raiz = new Canvas { Width = 1920, Height = 1080, ClipToBounds = true };
  readonly Image fundoA = Tela16(), fundoB = Tela16(); bool usaA; readonly Canvas fila = new Canvas(); readonly TranslateTransform rolagem = new TranslateTransform();
  readonly List<Border> cartoes = new List<Border>(); readonly Image logo = new Image { Width = 620, Height = 230, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left };
  readonly TextBlock titulo = Texto(66, FontWeights.SemiBold), info = Texto(23, FontWeights.Normal), ultima = Texto(22, FontWeights.Normal), hora = Texto(38, FontWeights.SemiBold), estado = Texto(20, FontWeights.Normal);
  readonly Border pilula = new Border { CornerRadius = new CornerRadius(22), Background = new SolidColorBrush(Color.FromArgb(150, 40, 40, 40)), BorderBrush = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)), BorderThickness = new Thickness(1) };
  readonly StackPanel dicas = new StackPanel { Orientation = Orientation.Horizontal }; readonly Grid veu = new Grid { Width = 1920, Height = 1080, Background = new SolidColorBrush(Color.FromArgb(242, 10, 10, 10)), Visibility = Visibility.Collapsed };
  readonly Rectangle descanso = new Rectangle { Width = 1920, Height = 1080, Fill = Brushes.Black, Opacity = 0, IsHitTestVisible = false }; DateTime mexeu = DateTime.Now; bool dormindo; readonly Image grande = new Image { Width = 430, Height = 430, Opacity = 0 };
  readonly StackPanel painel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
  readonly DispatcherTimer rel = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(16) }; readonly Dictionary<string, BitmapImage> imagens = new Dictionary<string, BitmapImage>();
  int sel, opcao, tique; Ficha abrindo; DateTime desde; string modo = ""; Tecla[] mostradas; List<Opcao> opcoes = new List<Opcao>(); bool sonyAntes = true, ligadoAntes;
  class Opcao { public string T; public Action F; public Border B; }

  Rectangle relevo;
  static Image Tela16() { return new Image { Width = 1920, Height = 1080, Stretch = Stretch.UniformToFill, Opacity = 0 }; }
  static TextBlock Texto(double t, FontWeight p) { return new TextBlock { FontFamily = Letra, FontSize = t, FontWeight = p, Foreground = Brushes.White }; }
  static void Por(UIElement e, double x, double y) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); }

  public Inicio(string d, List<Ficha> f) {
    dir = d; fichas = f; Title = "TelaJogos - Modo console"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; Background = Brushes.Black; Cursor = Cursors.None; Topmost = true; ShowInTaskbar = true;
    RenderOptions.SetBitmapScalingMode(raiz, BitmapScalingMode.HighQuality); TextOptions.SetTextFormattingMode(raiz, TextFormattingMode.Ideal);
    raiz.Background = new LinearGradientBrush(Color.FromRgb(30, 30, 30), Color.FromRgb(8, 8, 8), 60);
    raiz.Children.Add(fundoA); raiz.Children.Add(fundoB);
    Por(grande, 1330, 130); raiz.Children.Add(grande);
    raiz.Children.Add(Sombra(new Point(0, 0), new Point(1, 0), 235, 0, 0.75)); raiz.Children.Add(Sombra(new Point(0, 1), new Point(0, 0), 250, 0, 0.72));
    raiz.Children.Add(new Rectangle { Width = 1920, Height = 230, Fill = new LinearGradientBrush(Color.FromArgb(225, 8, 8, 8), Color.FromArgb(0, 8, 8, 8), 90) });
    var marca = Texto(26, FontWeights.SemiBold); marca.Text = "TelaJogos"; Por(marca, X0 + 18, 52); relevo = new Rectangle { Width = 5, Height = 28, RadiusX = 2, RadiusY = 2 }; Por(relevo, X0, 57); raiz.Children.Add(relevo); raiz.Children.Add(marca);
    hora.Width = 400; hora.TextAlignment = TextAlignment.Right; Por(hora, 1920 - X0 - 400, 40); raiz.Children.Add(hora);
    estado.Width = 900; estado.TextAlignment = TextAlignment.Right; estado.Foreground = new SolidColorBrush(Color.FromRgb(235, 235, 235)); estado.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 8, ShadowDepth = 0, Opacity = 0.9 }; Por(estado, 1920 - X0 - 900, 94); raiz.Children.Add(estado);
    Por(logo, X0, 210); raiz.Children.Add(logo); titulo.Width = 1100; titulo.TextWrapping = TextWrapping.Wrap; Por(titulo, X0, 290); raiz.Children.Add(titulo);
    info.Margin = new Thickness(18, 7, 18, 9); pilula.Child = info; Por(pilula, X0, 462); raiz.Children.Add(pilula); ultima.Foreground = new SolidColorBrush(Color.FromRgb(200, 200, 200)); Por(ultima, X0 + 2, 526); raiz.Children.Add(ultima);
    fila.RenderTransform = rolagem; Por(fila, X0, 622); raiz.Children.Add(fila);
    for (int i = 0; i < f.Count; i++) { var c = Cartao(f[i]); int k = i; c.MouseLeftButtonUp += (s, e) => { if (modo != "") return; if (sel == k) Usar(Tecla.Ok); else Ir(k); }; Por(c, Lugar(i), 0); fila.Children.Add(c); cartoes.Add(c); }
    Por(dicas, X0, 996); raiz.Children.Add(dicas); veu.Children.Add(painel); raiz.Children.Add(veu); raiz.Children.Add(descanso);
    Content = new Viewbox { Stretch = Stretch.Uniform, Child = raiz };
    if (f.Count > 0) Ir(0); else { titulo.Text = "Nenhum jogo encontrado"; Dicas(Tecla.Voltar); } Relogio();
    KeyDown += (s, e) => { var t = DaTecla(e.Key); if (t != Tecla.Nada) { e.Handled = true; if (!ctl.EmUso()) Receber(t); } };
    PreviewMouseLeftButtonUp += (s, e) => { if (ctl.EmUso()) e.Handled = true; };
    PreviewMouseMove += (s, e) => { if (IsActive && Cursor == Cursors.None && Mouse.GetPosition(this) != mouse) { if (mouseVisto) { Cursor = Cursors.Arrow; Acordar(); } mouse = Mouse.GetPosition(this); mouseVisto = true; } };
    rel.Tick += (s, e) => Tique(); SourceInitialized += (s, e) => { Ocupar(); HwndSource.FromHwnd(new WindowInteropHelper(this).Handle).AddHook(Mensagem); };
    Deactivated += (s, e) => Topmost = false; Activated += (s, e) => Topmost = abrindo == null; // outra janela na frente (Game Bar, Steam, Alt+Tab) nao fica escondida
    Loaded += (s, e) => { Ocupar(); Frente(); rel.Start(); Som(660, 90); Adiantar(); }; Closed += (s, e) => rel.Stop();
  }
  double Lugar(int i) { return i * (LARG + VAO) + (fichas[i].App != null ? 44 : 0); } // aplicativos ficam um pouco separados dos jogos
  Point mouse; bool mouseVisto;
  static Rectangle Sombra(Point a, Point b, byte de, byte ate, double fim) {
    var g = new LinearGradientBrush { StartPoint = a, EndPoint = b }; g.GradientStops.Add(new GradientStop(Color.FromArgb(de, 8, 8, 8), 0)); g.GradientStops.Add(new GradientStop(Color.FromArgb(ate, 8, 8, 8), fim)); return new Rectangle { Width = 1920, Height = 1080, Fill = g };
  }
  BitmapImage Img(string f, int larg) {
    if (f == null) return null; BitmapImage b; lock (imagens) if (imagens.TryGetValue(f, out b)) return b;
    try { b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = larg; b.UriSource = new Uri(f); b.EndInit(); b.Freeze(); } catch (Exception) { b = null; } // arte estragada: usa o nome
    lock (imagens) imagens[f] = b; return b;
  }
  // Le as artes grandes em segundo plano, para a troca de jogo nao dar tranco.
  void Adiantar() { ThreadPool.QueueUserWorkItem(_ => { foreach (var f in fichas) { Img(f.Fundo, 1920); Img(f.Logo, 620); CorDa(f.Fundo); } }); }
  // A mesma cor que a janela usa: sai da arte do jogo.
  Color CorDa(string f) {
    var c = Color.FromRgb(0, 124, 118); if (f == null) return c; lock (cores) if (cores.TryGetValue(f, out c)) return c;
    try { using (var i = System.Drawing.Image.FromFile(f)) { var d = Forma.CorDaArte(i); c = Color.FromRgb(d.R, d.G, d.B); } } catch (Exception) { c = Color.FromRgb(0, 124, 118); } lock (cores) cores[f] = c; return c;
  }
  static Color Brilho(Color c) { var d = Forma.Brilho(System.Drawing.Color.FromArgb(c.R, c.G, c.B)); return Color.FromRgb(d.R, d.G, d.B); }
  static Color Cor(Ficha f) { if (f.G.Titulo == "Xbox") return Color.FromRgb(16, 100, 38); return new[] { Color.FromRgb(44, 62, 110), Color.FromRgb(96, 58, 34), Color.FromRgb(30, 84, 84) }[Math.Abs(f.G.Nome.Sum(c => (int)c)) % 3]; }
  Border Cartao(Ficha f) {
    var img = Img(f.Capa, 400); FrameworkElement dentro;
    if (img != null) dentro = new Image { Source = img, Stretch = Stretch.UniformToFill };
    else {
      var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; var ic = Icone(f); if (ic != null) p.Children.Add(new Image { Source = ic, Width = 96, Height = 96, Margin = new Thickness(0, 0, 0, 22) });
      var t = Texto(24, FontWeights.SemiBold); t.Text = f.G.Titulo; t.TextWrapping = TextWrapping.Wrap; t.TextAlignment = TextAlignment.Center; t.Margin = new Thickness(14, 0, 14, 0); p.Children.Add(t); dentro = p;
    }
    var cor = Cor(f);
    return new Border { Width = LARG, Height = ALT, CornerRadius = new CornerRadius(10), Background = new LinearGradientBrush(cor, Color.FromRgb(20, 20, 20), 80), BorderThickness = new Thickness(3), BorderBrush = Brushes.Transparent,
      Child = new Border { Child = dentro, Clip = new RectangleGeometry(new Rect(0, 0, LARG - 6, ALT - 6), 7, 7) }, RenderTransformOrigin = new Point(0.5, 1), RenderTransform = new ScaleTransform(1, 1), Opacity = 0.72 };
  }
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int PrivateExtractIconsW(string f, int i, int l, int a, IntPtr[] h, int[] id, int n, int fl);
  [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
  static ImageSource Icone(Ficha f) {
    try { var exe = f.Icone != null ? f.Icone : f.G.Onde != null ? f.G.Onde() : f.G.Abrir; if (!File.Exists(exe)) return null;
      var h = new IntPtr[1]; if (PrivateExtractIconsW(exe, 0, 256, 256, h, new int[1], 1, 0) == 1 && h[0] != IntPtr.Zero) try { var g = Imaging.CreateBitmapSourceFromHIcon(h[0], Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); g.Freeze(); return g; } finally { DestroyIcon(h[0]); }
      using (var i = System.Drawing.Icon.ExtractAssociatedIcon(exe)) { var s = Imaging.CreateBitmapSourceFromHIcon(i.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); s.Freeze(); return s; } } catch (Exception) { return null; }
  }

  static void Anima(IAnimatable e, DependencyProperty p, double v, int ms) { e.BeginAnimation(p, new DoubleAnimation(v, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); }
  void Ir(int k) {
    int antes = sel; sel = Math.Max(0, Math.Min(fichas.Count - 1, k)); var f = fichas[sel];
    acento = CorDa(f.Fundo); var viva = Brilho(acento); pilula.BorderBrush = new SolidColorBrush(Color.FromArgb(190, viva.R, viva.G, viva.B)); if (relevo != null) relevo.Fill = new SolidColorBrush(viva);
    for (int i = 0; i < cartoes.Count; i++) { if (i != sel && i != antes) continue; var c = cartoes[i]; bool s = i == sel; var z = (ScaleTransform)c.RenderTransform; Anima(z, ScaleTransform.ScaleXProperty, s ? 1.13 : 1, 190); Anima(z, ScaleTransform.ScaleYProperty, s ? 1.13 : 1, 190); Anima(c, OpacityProperty, s ? 1 : 0.72, 190);
      c.BorderBrush = s ? Brushes.White : Brushes.Transparent; Panel.SetZIndex(c, s ? 2 : 1); c.Effect = s ? new DropShadowEffect { Color = viva, BlurRadius = 42, ShadowDepth = 0, Opacity = 0.75 } : null; }
    int cabem = 7; double max = Math.Max(0, Lugar(fichas.Count - 1) - (cabem - 1) * (LARG + VAO)); Anima(rolagem, TranslateTransform.XProperty, -Math.Min(max, Math.Max(0, sel - 3) * (LARG + VAO)), 260);
    var nova = usaA ? fundoB : fundoA; var velha = usaA ? fundoA : fundoB; nova.Source = Img(f.Fundo, 1920); Anima(nova, OpacityProperty, nova.Source == null ? 0 : 1, 380); Anima(velha, OpacityProperty, 0, 380); usaA = !usaA;
    bool semArte = f.Fundo == null; raiz.Background = new LinearGradientBrush(semArte ? Color.FromRgb(14, 14, 14) : Color.FromRgb(30, 30, 30), semArte ? Cor(f) : Color.FromRgb(8, 8, 8), semArte ? 0 : 60); if (semArte) grande.Source = Icone(f); Anima(grande, OpacityProperty, semArte ? 0.9 : 0, 300);
    var zoom = new ScaleTransform(1, 1, 1100, 300); nova.RenderTransform = zoom; foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) zoom.BeginAnimation(p, new DoubleAnimation(1, 1.05, TimeSpan.FromSeconds(14)));
    foreach (var e in new UIElement[] { logo, titulo, pilula, ultima }) { var d = new TranslateTransform(sel >= antes ? 26 : -26, 0); e.RenderTransform = d; Anima(d, TranslateTransform.XProperty, 0, 320); e.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(320))); }
    var l = Img(f.Logo, 620); logo.Source = l; titulo.Text = l == null ? f.G.Titulo : ""; info.Text = f.Info; ultima.Text = f.Ultima; if (f.App != null) Dicas(Tecla.Ok, Tecla.Cima, Tecla.Quadrado, Tecla.L1, Tecla.Opcoes, Tecla.Voltar); else Dicas(Tecla.Ok, Tecla.Triangulo, Tecla.Cima, Tecla.Quadrado, Tecla.L1, Tecla.Opcoes, Tecla.Voltar);
  }

  // Desenho dos botoes: simbolos do PlayStation ou letras do Xbox, conforme o controle ligado.
  FrameworkElement Botao(Tecla t) {
    var g = new Grid { Width = 40, Height = 40, Margin = new Thickness(0, 0, 11, 0) }; bool ps = ctl.Sony || !ctl.Ligado;
    if (t == Tecla.L1 || t == Tecla.R1 || t == Tecla.Opcoes || t == Tecla.Criar) {
      var n = t == Tecla.L1 ? (ps ? "L1" : "LB") : t == Tecla.R1 ? (ps ? "R1" : "RB") : t == Tecla.Opcoes ? (ps ? "OPTIONS" : "MENU") : (ps ? "CREATE" : "VIEW"); g.Width = n.Length > 2 ? 104 : 54;
      var x = Texto(17, FontWeights.Bold); x.Text = n; x.HorizontalAlignment = HorizontalAlignment.Center; x.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(new Border { CornerRadius = new CornerRadius(10), BorderBrush = Brushes.White, BorderThickness = new Thickness(2), Height = 34, Background = new SolidColorBrush(Color.FromArgb(150, 26, 26, 26)), Child = x }); return g;
    }
    g.Children.Add(new Ellipse { Fill = new SolidColorBrush(Color.FromRgb(32, 32, 32)), Stroke = new SolidColorBrush(Color.FromRgb(104, 104, 104)), StrokeThickness = 1.5 });
    if (t == Tecla.Cima) { g.Children.Add(new Path { Data = Geometry.Parse("M20,9 L26,17 H14 Z M20,31 L26,23 H14 Z"), Fill = Brushes.White }); return g; }
    if (!ps) { var x = Texto(22, FontWeights.Bold); x.Text = t == Tecla.Ok ? "A" : t == Tecla.Voltar ? "B" : t == Tecla.Quadrado ? "X" : "Y"; x.HorizontalAlignment = HorizontalAlignment.Center; x.VerticalAlignment = VerticalAlignment.Center; x.Foreground = new SolidColorBrush(t == Tecla.Ok ? Color.FromRgb(120, 210, 90) : t == Tecla.Voltar ? Color.FromRgb(240, 90, 80) : t == Tecla.Quadrado ? Color.FromRgb(90, 160, 250) : Color.FromRgb(245, 200, 70)); g.Children.Add(x); return g; }
    var cor = t == Tecla.Ok ? Color.FromRgb(140, 178, 240) : t == Tecla.Voltar ? Color.FromRgb(240, 110, 108) : t == Tecla.Quadrado ? Color.FromRgb(224, 150, 205) : Color.FromRgb(88, 206, 172);
    var d = t == Tecla.Ok ? "M13,13 L27,27 M27,13 L13,27" : t == Tecla.Voltar ? "M20,11.5 A8.5,8.5 0 1 1 19.99,11.5 Z" : t == Tecla.Quadrado ? "M12.5,12.5 H27.5 V27.5 H12.5 Z" : "M20,10.5 L29,26 H11 Z";
    g.Children.Add(new Path { Data = Geometry.Parse(d), Stroke = new SolidColorBrush(cor), StrokeThickness = 3, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round }); return g;
  }
  string Diz(Tecla t) {
    if (modo != "") return t == Tecla.Ok ? "Escolher" : "Voltar";
    return t == Tecla.Ok ? (sel < fichas.Count && fichas[sel].App != null ? "Abrir" : "Jogar") : t == Tecla.Cima ? "Volume" : t == Tecla.Triangulo ? "Mudar tela do jogo" : t == Tecla.Quadrado ? "Saúde do PC" : t == Tecla.L1 ? "Ir para " + Tela.NomeDe(Tela.Atual() == Tela.TV ? Tela.LG : Tela.TV) : t == Tecla.Opcoes ? "Energia" : "Windows";
  }
  void Dicas(params Tecla[] q) { mostradas = q; dicas.Children.Clear(); foreach (var t in q) Dica(dicas, t, Diz(t)); }
  void Dica(Panel p, Tecla t, string s) { p.Children.Add(Botao(t)); var x = Texto(22, FontWeights.Normal); x.Text = s; x.VerticalAlignment = VerticalAlignment.Center; x.Margin = new Thickness(0, 0, 38, 2); p.Children.Add(x); }

  void Relogio() {
    hora.Text = DateTime.Now.ToString("HH:mm"); var t = Tela.Atual();
    estado.Text = (t == null ? "" : Tela.NomeDe(t) + "   •   ") + ctl.Nome + (Placa.Leitura > 0 ? "   •   Placa " + (Placa.Temp > 0 ? Placa.Temp + " °C" : Placa.Uso + "%") : "");
  }
  void Tique() {
    if (tique++ % 60 == 0) { Relogio(); if (sonyAntes != ctl.Sony || ligadoAntes != ctl.Ligado) { sonyAntes = ctl.Sony; ligadoAntes = ctl.Ligado; if (mostradas != null) Dicas(mostradas); } }
    if (tique % 600 == 1) Placa.Atualizar(); if (abrindo != null && tique % 30 == 0) VerAbriu();
    ctl.EmUso(); var novas = ctl.Novas(); if (IsActive && (abrindo == null || modo != "")) foreach (var t in novas) { SetThreadExecutionState(1 | 2); Receber(t); } // o Windows nao conta o controle como uso e apagaria a tela
    if (!dormindo && abrindo == null && modo == "" && (DateTime.Now - mexeu).TotalMinutes >= 5) { dormindo = true; Anima(descanso, OpacityProperty, 0.88, 1500); }
  }
  [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint f);
  // Parado 5 minutos, escurece para nao marcar a TV. O primeiro toque so acorda.
  void Receber(Tecla t) { bool d = dormindo; Acordar(); if (!d) Usar(t); }
  void Acordar() { mexeu = DateTime.Now; if (dormindo) { dormindo = false; Anima(descanso, OpacityProperty, 0, 250); } }
  static Tecla DaTecla(Key k) {
    switch (k) { case Key.Left: return Tecla.Esq; case Key.Right: return Tecla.Dir; case Key.Up: return Tecla.Cima; case Key.Down: return Tecla.Baixo; case Key.Enter: case Key.Space: return Tecla.Ok; case Key.Escape: case Key.Back: return Tecla.Voltar;
      case Key.T: return Tecla.Triangulo; case Key.S: return Tecla.Quadrado; case Key.Tab: return Tecla.L1; case Key.O: return Tecla.Opcoes; } return Tecla.Nada;
  }
  void Usar(Tecla t) {
    if (modo != "") { NoPainel(t); return; } if (abrindo != null) return;
    if (t == Tecla.Voltar) { Close(); return; }
    if (t == Tecla.Opcoes) { Energia(); return; } if (t == Tecla.Quadrado) { VerSaude(); return; }
    if (t == Tecla.L1) { Som(520, 60); Pedido.Mandar(dir, "alternar"); return; }
    if (t == Tecla.Cima || t == Tecla.Baixo) { byte v = (byte)(t == Tecla.Cima ? 0xAF : 0xAE); keybd_event(v, 0, 1, UIntPtr.Zero); keybd_event(v, 0, 3, UIntPtr.Zero); Som(520, 40); return; }
    if (fichas.Count == 0) return;
    if (t == Tecla.Esq && sel > 0) { Som(440, 28); Ir(sel - 1); } else if (t == Tecla.Dir && sel < fichas.Count - 1) { Som(440, 28); Ir(sel + 1); }
    else if (t == Tecla.Triangulo && fichas[sel].App == null) { var g = fichas[sel].G; if (Pedido.Mandar(dir, "casa", g.Nome)) { Som(520, 60); g.Casa = g.Casa == Tela.TV ? Tela.LG : Tela.TV; fichas[sel].Info = Regex.Replace(fichas[sel].Info, "^Abre .*?(?=   •|$)", Ficha.Abre(g.Casa)); info.Text = fichas[sel].Info; } else SemApp(); }
    else if (t == Tecla.Ok) Jogar(fichas[sel]);
  }

  void Painel(string m, string tit, string sub) { modo = m; painel.Children.Clear(); opcoes.Clear(); opcao = 0; veu.Opacity = 0; veu.Visibility = Visibility.Visible; Anima(veu, OpacityProperty, 1, 160);
    var a = Texto(46, FontWeights.SemiBold); a.Text = tit; a.TextAlignment = TextAlignment.Center; a.Margin = new Thickness(0, 0, 0, 10); painel.Children.Add(a);
    if (sub != null) { var b = Texto(24, FontWeights.Normal); b.Text = sub; b.TextWrapping = TextWrapping.Wrap; b.MaxWidth = 1000; b.TextAlignment = TextAlignment.Center; b.Foreground = new SolidColorBrush(Color.FromRgb(205, 205, 205)); b.Margin = new Thickness(0, 0, 0, 26); painel.Children.Add(b); } }
  void Por(string t, Action f) {
    var x = Texto(27, FontWeights.SemiBold); x.Text = t; x.HorizontalAlignment = HorizontalAlignment.Center; x.VerticalAlignment = VerticalAlignment.Center; var o = new Opcao { T = t, F = f, B = new Border { Width = 560, Height = 70, CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 7, 0, 7), Child = x } };
    o.B.MouseLeftButtonUp += (s, e) => o.F(); opcoes.Add(o); painel.Children.Add(o.B); Marcar();
  }
  void Marcar() { for (int i = 0; i < opcoes.Count; i++) { bool s = i == opcao; opcoes[i].B.Background = new SolidColorBrush(s ? acento : Color.FromRgb(46, 46, 46)); } }
  void PeDoPainel() { var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(38, 34, 0, 0) }; if (opcoes.Count > 0) Dica(p, Tecla.Ok, "Escolher"); Dica(p, Tecla.Voltar, "Voltar"); painel.Children.Add(p); }
  void Fechar() { modo = ""; abrindo = null; veu.Visibility = Visibility.Collapsed; Topmost = true; }
  void NoPainel(Tecla t) {
    if (t == Tecla.Voltar) { Som(330, 45); if (abrindo != null) Pedido.Mandar(dir, "desistir"); Fechar(); return; } if (opcoes.Count == 0) return;
    if (t == Tecla.Cima || t == Tecla.Baixo) { Som(440, 28); opcao = (opcao + (t == Tecla.Baixo ? 1 : opcoes.Count - 1)) % opcoes.Count; Marcar(); } else if (t == Tecla.Ok) { Som(660, 70); opcoes[opcao].F(); }
  }
  void SemApp() { Painel("aviso", "O TelaJogos não está aberto", "Volte para o Windows, abra o TelaJogos pelo atalho da área de trabalho e tente de novo."); PeDoPainel(); }
  void Energia() {
    Som(520, 60); Painel("energia", "Energia", null); Por("Continuar aqui", Fechar); Por("Suspender", () => { Fechar(); System.Windows.Forms.Application.SetSuspendState(System.Windows.Forms.PowerState.Suspend, false, false); });
    Por("Reiniciar", () => Certeza("Reiniciar o PC?", "/r /t 0")); Por("Desligar", () => Certeza("Desligar o PC?", "/s /t 0")); PeDoPainel();
  }
  void Certeza(string p, string a) { Painel("certeza", p, "O que não estiver salvo em outros programas pode se perder."); Por("Não, voltar", Fechar); Por("Sim", () => { Fechar(); Process.Start(new ProcessStartInfo("shutdown.exe", a) { UseShellExecute = false, CreateNoWindow = true }); }); PeDoPainel(); }
  void VerSaude() {
    Som(520, 60); Painel("saude", "Saúde do PC", "Lendo..."); PeDoPainel(); Placa.Atualizar();
    ThreadPool.QueueUserWorkItem(_ => { List<Item> l; try { Thread.Sleep(900); l = Saude.Ver(); } catch (Exception e) { l = new List<Item> { new Item("Erro", e.Message, true) }; } Dispatcher.BeginInvoke((Action)(() => { if (modo == "saude") Encher(l); })); });
  }
  public void Encher(List<Item> l) {
    Painel("saude", "Saúde do PC", null);
    foreach (var i in l) { var p = new DockPanel { Width = 1040, Margin = new Thickness(0, 8, 0, 8) }; var a = Texto(24, FontWeights.SemiBold); a.Text = i.Nome; a.Width = 300; var b = Texto(24, FontWeights.Normal); b.Text = i.Texto; b.TextWrapping = TextWrapping.Wrap; if (i.Ruim) b.Foreground = new SolidColorBrush(Color.FromRgb(255, 178, 84)); p.Children.Add(a); p.Children.Add(b); painel.Children.Add(p); }
    PeDoPainel();
  }

  void Jogar(Ficha f) {
    Som(660, 80);
    if (f.App != null) {
      try { Topmost = false; Process.Start(new ProcessStartInfo(f.App) { UseShellExecute = true }); Painel("aviso", "Abrindo " + f.G.Titulo, null); var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) }; t.Tick += (s, e) => { t.Stop(); Close(); }; t.Start(); }
      catch (Exception x) { Painel("aviso", "Não consegui abrir " + f.G.Titulo, x.Message); PeDoPainel(); }
      return;
    }
    if (!Pedido.Mandar(dir, "jogar", f.G.Nome, f.Id)) { SemApp(); return; }
    abrindo = f; desde = DateTime.Now; Painel("abrindo", "Abrindo " + f.G.Titulo, "Ajustando os gráficos e a tela..."); Topmost = false; // avisos da Steam precisam aparecer por cima
    try { var a = IOPath.Combine(dir, "jogados.txt"); var l = (File.Exists(a) ? File.ReadAllLines(a) : new string[0]).Where(x => !x.StartsWith(f.G.Nome + "\t")).ToList(); l.Add(f.G.Nome + "\t" + (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds); File.WriteAllLines(a, l.ToArray()); } catch (IOException) { }
  }
  DateTime viu;
  void VerAbriu() {
    var foto = Vigia.Foto(); var h = new HashSet<string>(foto.Values, StringComparer.OrdinalIgnoreCase);
    bool ab = abrindo.G.Procs.Length > 0 ? Programa.Aberto(abrindo.G, h) : Vigia.Outros(foto).Contains(abrindo.G.Nome);
    if (!ab) viu = DateTime.MinValue; else if (viu == DateTime.MinValue) viu = DateTime.Now;
    if (ab && (!IsActive || (DateTime.Now - viu).TotalSeconds > 12)) { Close(); return; }
    if (!ab && opcoes.Count == 0 && (DateTime.Now - desde).TotalSeconds > 60) { var g = abrindo; Painel("abrindo", g.G.Titulo + " está demorando", "A Steam pode estar atualizando o jogo ou mostrando algum aviso."); Por("Continuar esperando", () => { desde = DateTime.Now; Painel("abrindo", "Abrindo " + g.G.Titulo, "Esperando o jogo..."); }); Por("Ver o Windows", Close); PeDoPainel(); }
  }

  // Janela sempre do tamanho da tela principal, mesmo quando a imagem muda da TV para o LG.
  [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int l, int a, uint f);
  [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
  [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte s, uint f, UIntPtr e);
  [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
  void Ocupar() { var h = new WindowInteropHelper(this).Handle; if (h != IntPtr.Zero) SetWindowPos(h, IntPtr.Zero, 0, 0, GetSystemMetrics(0), GetSystemMetrics(1), 0x4 | 0x10); }
  void Frente() { keybd_event(0xE8, 0, 0, UIntPtr.Zero); keybd_event(0xE8, 0, 2, UIntPtr.Zero); SetForegroundWindow(new WindowInteropHelper(this).Handle); Activate(); Focus(); }
  IntPtr Mensagem(IntPtr h, int m, IntPtr w, IntPtr l, ref bool feito) {
    if (m == 0x7E) { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) }; t.Tick += (s, e) => { t.Stop(); Ocupar(); if (abrindo == null) Frente(); Relogio(); if (mostradas != null) Dicas(mostradas); }; t.Start(); } // a tela mudou
    return IntPtr.Zero;
  }

  // Toques curtos e baixos, feitos na hora.
  static readonly Dictionary<string, SoundPlayer> sons = new Dictionary<string, SoundPlayer>();
  static void Som(int hz, int ms) {
    try {
      SoundPlayer p; var k = hz + "|" + ms;
      if (!sons.TryGetValue(k, out p)) {
        int n = 44100 * ms / 1000; var s = new MemoryStream(); var w = new BinaryWriter(s); w.Write("RIFF".ToCharArray()); w.Write(36 + n * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(44100); w.Write(88200); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(n * 2);
        for (int i = 0; i < n; i++) { double t = i / 44100.0, e = Math.Min(1, i / 130.0) * Math.Pow(1 - (double)i / n, 2); w.Write((short)(2600 * e * (Math.Sin(2 * Math.PI * hz * t) + 0.35 * Math.Sin(4 * Math.PI * hz * t)))); }
        s.Position = 0; sons[k] = p = new SoundPlayer(s); p.Load();
      }
      p.Play();
    } catch (Exception) { } // sem saida de som: segue mudo
  }

  public static void Rodar(string dir, Motor m) {
    SetProcessDpiAwarenessContext(new IntPtr(-2)); bool nova; using (var mx = new Mutex(true, "TelaJogos_console", out nova)) {
      if (!nova) return; var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
      app.DispatcherUnhandledException += (s, e) => { m.Log("ERRO modo console: " + e.Exception); e.Handled = true; app.Shutdown(); }; app.Run(new Inicio(dir, Ficha.Todas(m, dir)));
    }
  }
  // Desenha as telas em arquivos, sem mostrar nada e sem mandar pedidos.
  public static string[] Imagens(string dir, Motor m, string pasta) {
    var o = new List<string>(); var l = Ficha.Todas(m, dir); foreach (var f in l) o.Add(f.G.Titulo + " | capa " + (f.Capa != null) + " | fundo " + (f.Fundo != null) + " | logo " + (f.Logo != null) + " | " + f.Info + " | " + f.Ultima);
    Placa.Atualizar(); var j = new Inicio(dir, l); var v = (UIElement)((Viewbox)j.Content).Child; ((Viewbox)j.Content).Child = null; var hs = new HwndSource(new HwndSourceParameters("teste", 1920, 1080) { WindowStyle = unchecked((int)0x80000000) }) { RootVisual = (Visual)v }; // janela invisivel
    Action<string> foto = n => { var fim = DateTime.Now.AddMilliseconds(700); while (DateTime.Now < fim) { var q = new DispatcherFrame(); j.Dispatcher.BeginInvoke(DispatcherPriority.Background, (Action)(() => q.Continue = false)); Dispatcher.PushFrame(q); Thread.Sleep(15); }
      v.Measure(new Size(1920, 1080)); v.Arrange(new Rect(0, 0, 1920, 1080)); v.UpdateLayout(); var r = new RenderTargetBitmap(1920, 1080, 96, 96, PixelFormats.Pbgra32); r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var s = File.Create(IOPath.Combine(pasta, n + ".png"))) e.Save(s); };
    var hv = new Dictionary<string, int>(); Ficha.Minutos("\"apps\"|{|\"10\"|{|\"cloud\"|{|\"x\" \"1\"|}|\"Playtime\" \"90\"|}|\"20\"|{|\"Playtime\" \"5\"|}|}|\"30\"|{|\"Playtime\" \"7\"|}".Split('|'), hv); o.Add((hv.Count == 2 && hv["10"] == 90 && hv["20"] == 5 ? "PASSOU  " : "FALHOU  ") + "horas da Steam lidas certo"); o.Add((Ficha.Tempo(45) == "45 min" && Ficha.Tempo(90) == "1 h 30 min" && Ficha.Tempo(6000) == "100 h" ? "PASSOU  " : "FALHOU  ") + "tempo jogado por extenso");
    j.ctl.Novas(); foto("1_aquecer"); j.Dicas(j.mostradas); j.Relogio(); foto("1_inicio"); if (l.Count > 5) { j.Ir(5); foto("2_outro"); } j.Ir(l.FindIndex(f => f.G.Nome == "Overwatch")); foto("3_sem_arte"); j.Ir(l.Count - 1); foto("4_ultimo"); j.Energia(); foto("5_energia"); j.Encher(Saude.Ver()); foto("6_saude"); return o.ToArray();
  }
}
