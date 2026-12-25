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
using System.Windows.Controls.Primitives;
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
  public Jogo G; public string Id, Capa, Fundo, Logo, Info, Ultima, App, Icone, Res, Sobrou = ""; public int Min; public long Jogado; // App = aplicativo comum, nao e jogo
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
      var res = m.Jogos.Contains(x.G) ? m.Resolucao(x.G) : null; x.Res = res != null && Regex.IsMatch(res, @"^\d+x\d+$") ? res : null; x.Info = Abre(x.G.Casa) + (res == null ? "" : "   •   " + res.Replace("x", " x "));
      int min; var u = part.LastOrDefault(l => l.Contains("  " + x.G.Titulo + ": ")); x.Ultima = u == null ? "" : "Última partida: " + Regex.Match(u, @": (.*?), uso").Groups[1].Value + Sobra(u); if (u != null) { var so = Sobra(u); x.Sobrou = so == "" ? "" : so.Contains("sobrou") ? "Placa com folga" : "P" + so.Substring(3); }
      if (horas.TryGetValue(x.Id, out min)) x.Min = min; // so a Steam sabe o total de verdade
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
  public static readonly Color BOM = Color.FromRgb(88, 184, 130), AVISO = Color.FromRgb(232, 162, 66); static readonly Color CHAO = Color.FromRgb(9, 9, 11), CAIXA = Color.FromRgb(24, 24, 29), CLARO = Color.FromRgb(188, 189, 198); static readonly FontFamily Letra = new FontFamily("Segoe UI Variable Display, Segoe UI");
  const double X0 = 96, LARG = 156, LARGA = 416, ALT = 234, VAO = 22, YCAPAS = 716;
  Color acento = Color.FromRgb(0, 146, 138), viva = Color.FromRgb(0, 190, 178); readonly Dictionary<string, Color> cores = new Dictionary<string, Color>(); readonly Dictionary<string, BitmapImage> imagens = new Dictionary<string, BitmapImage>(); readonly Dictionary<string, BitmapSource> limpas = new Dictionary<string, BitmapSource>();
  readonly string dir; readonly List<Ficha> fichas; readonly List<Registro> medidas; readonly Controle ctl = new Controle(); readonly Canvas raiz = new Canvas { Width = 1920, Height = 1080, ClipToBounds = true }, casa = new Canvas { Width = 1920, Height = 1080 };
  readonly Image fundoA = Arte(), fundoB = Arte(), grande = new Image { Width = 330, Height = 330, Opacity = 0 }, logo = new Image { Width = 620, Height = 220, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom }; bool usaA;
  readonly Canvas fila = new Canvas(); readonly TranslateTransform rolagem = new TranslateTransform(), entra = new TranslateTransform(); readonly List<Capa> capas = new List<Capa>(); readonly Canvas bloco = new Canvas(); readonly Border moldura = new Border { Width = LARGA + 14, Height = ALT + 14, CornerRadius = new CornerRadius(20), BorderThickness = new Thickness(4), BorderBrush = Brushes.White, IsHitTestVisible = false }; readonly TranslateTransform anda = new TranslateTransform();
  readonly TextBlock titulo = Texto(78, FontWeights.Bold), rot = Texto(22, FontWeights.SemiBold), quantos = Texto(20, FontWeights.SemiBold), hora = Texto(24, FontWeights.SemiBold), estado = Texto(21, FontWeights.SemiBold), onde = Texto(21, FontWeights.Normal), grau = Texto(21, FontWeights.SemiBold); readonly Ellipse luz = new Ellipse { Width = 11, Height = 11, Margin = new Thickness(0, 3, 11, 0) };
  readonly StackPanel tags = Lado(), botoes = Lado(), dicasA = Lado(), dicasB = Lado(); Canvas marca;
  readonly Grid veu = new Grid { Width = 1920, Height = 1080, Background = new SolidColorBrush(Color.FromArgb(205, 5, 5, 7)), Visibility = Visibility.Collapsed }; readonly StackPanel painel = new StackPanel(), gaveta = new StackPanel { Margin = new Thickness(50, 50, 50, 0) }; readonly Border caixa, lateral; readonly TranslateTransform desliza = new TranslateTransform(720, 0); readonly ScaleTransform cresce = new ScaleTransform(1, 1);
  readonly Canvas lanc = new Canvas { Width = 1920, Height = 1080, Background = new SolidColorBrush(CHAO), Visibility = Visibility.Collapsed, ClipToBounds = true }; readonly TextBlock recado = Texto(32, FontWeights.SemiBold);
  readonly Rectangle descanso = new Rectangle { Width = 1920, Height = 1080, Fill = Brushes.Black, Opacity = 0, IsHitTestVisible = false }; DateTime mexeu = DateTime.Now; bool dormindo; Abertura abertura; readonly Stopwatch rolo = new Stopwatch(); readonly Onda fundoSom = new Onda(), acordeSom = new Onda(); Dictionary<string, KeyValuePair<string, bool>> preparo = new Dictionary<string, KeyValuePair<string, bool>>();
  readonly DispatcherTimer rel = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(16) }; int sel, opcao, tique; Ficha abrindo; DateTime desde, viu; string modo = ""; readonly List<Opcao> opcoes = new List<Opcao>(); bool sonyAntes = true, ligadoAntes; readonly Medidores med = new Medidores();
  class Opcao { public Action F; public Border B; public Action<bool> Marca; }
  class Capa { public Grid G, Larga; public TranslateTransform T; public RectangleGeometry R; }

  static Image Arte() { return new Image { Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Opacity = 0 }; }
  static StackPanel Lado() { return new StackPanel { Orientation = Orientation.Horizontal }; }
  public static TextBlock Texto(double t, FontWeight p) { return new TextBlock { FontFamily = Letra, FontSize = t, FontWeight = p, Foreground = Brushes.White }; }
  static TextBlock Texto(string s, double t, FontWeight p, Color c) { var x = Texto(t, p); x.Text = s; x.Foreground = new SolidColorBrush(c); return x; }
  static void Por(UIElement e, double x, double y) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); }
  static Brush B(byte a, byte v) { return new SolidColorBrush(Color.FromArgb(a, v, v, v)); }
  static Rectangle Traco() { return new Rectangle { Width = 1, Height = 22, Fill = B(50, 255), Margin = new Thickness(20, 2, 20, 0) }; }

  public Inicio(string d, List<Ficha> f, bool abrir) {
    dir = d; fichas = f; medidas = Historico.Ler(d); Title = "TelaJogos - Modo console"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; Background = Brushes.Black; Cursor = Cursors.None; Topmost = true; ShowInTaskbar = true;
    RenderOptions.SetBitmapScalingMode(raiz, BitmapScalingMode.HighQuality); TextOptions.SetTextFormattingMode(raiz, TextFormattingMode.Ideal); raiz.Background = new SolidColorBrush(CHAO);
    var ceu = new Grid { Width = 1920, Height = 780, ClipToBounds = true }; ceu.Children.Add(fundoA); ceu.Children.Add(fundoB); casa.Children.Add(ceu); Por(grande, 1370, 150); casa.Children.Add(grande);
    casa.Children.Add(Sombra(new Point(0, 0), new Point(0, 1), new[] { 0, 0.13, 0.4, 0.58, 0.722 }, new byte[] { 170, 40, 60, 190, 255 })); casa.Children.Add(Sombra(new Point(0, 0), new Point(1, 0), new[] { 0, 0.34, 0.68, 1 }, new byte[] { 225, 140, 10, 50 }));
    marca = Abertura.Marca(34, viva, null); Por(marca, X0, 54); casa.Children.Add(marca); var nome = Texto(27, FontWeights.Bold); nome.Text = "TelaJogos"; Por(nome, X0 + 50, 52); casa.Children.Add(nome);
    var faixa = Lado(); faixa.Children.Add(luz); faixa.Children.Add(estado); faixa.Children.Add(Traco()); onde.Foreground = new SolidColorBrush(CLARO); faixa.Children.Add(onde); faixa.Children.Add(Traco()); faixa.Children.Add(grau); faixa.Children.Add(Traco()); faixa.Children.Add(hora); foreach (var t in new FrameworkElement[] { luz, estado, onde, grau, hora }) t.VerticalAlignment = VerticalAlignment.Center;
    var alto = new Grid { Width = 1920 - 2 * X0 }; alto.Children.Add(new Border { HorizontalAlignment = HorizontalAlignment.Right, Height = 54, CornerRadius = new CornerRadius(27), Padding = new Thickness(24, 0, 24, 2), Background = new SolidColorBrush(Color.FromArgb(205, 14, 14, 18)), BorderBrush = B(34, 255), BorderThickness = new Thickness(1), Child = faixa }); Por(alto, X0, 44); casa.Children.Add(alto);
    titulo.Width = 1150; titulo.TextWrapping = TextWrapping.Wrap; titulo.LineHeight = 84; titulo.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; titulo.VerticalAlignment = VerticalAlignment.Bottom; var topo = new Grid { Width = 1150, Height = 250 }; topo.Children.Add(titulo); topo.Children.Add(logo); Por(topo, X0, 172); bloco.Children.Add(topo); Por(tags, X0, 450); bloco.Children.Add(tags); bloco.RenderTransform = entra; casa.Children.Add(bloco); Por(botoes, X0, 532); casa.Children.Add(botoes);
    rot.Text = "Seus jogos"; rot.Foreground = new SolidColorBrush(CLARO); Por(rot, X0, YCAPAS - 48); casa.Children.Add(rot); quantos.Foreground = new SolidColorBrush(CLARO); quantos.Width = 300; quantos.TextAlignment = TextAlignment.Right; Por(quantos, 1920 - X0 - 300, YCAPAS - 47); casa.Children.Add(quantos);
    fila.RenderTransform = rolagem; Por(fila, X0, YCAPAS); casa.Children.Add(fila); for (int i = 0; i < f.Count; i++) { var c = NovaCapa(f[i]); int k = i; c.G.MouseLeftButtonUp += (s, e) => { if (modo != "") return; if (sel == k) Usar(Tecla.Ok); else Ir(k); }; c.T.X = Lugar(i, 0); fila.Children.Add(c.G); capas.Add(c); }
    moldura.RenderTransform = anda; Por(moldura, -7, -7); if (f.Count > 0) fila.Children.Add(moldura);
    Por(dicasA, X0, 1002); casa.Children.Add(dicasA); var dir2 = new Grid { Width = 1920 - 2 * X0 }; dicasB.HorizontalAlignment = HorizontalAlignment.Right; dir2.Children.Add(dicasB); Por(dir2, X0, 1002); casa.Children.Add(dir2); raiz.Children.Add(casa); raiz.Children.Add(lanc);
    caixa = new Border { Width = 720, Padding = new Thickness(48, 40, 48, 36), CornerRadius = new CornerRadius(20), Background = new SolidColorBrush(Color.FromRgb(18, 18, 22)), BorderBrush = B(60, 255), BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = painel, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = cresce };
    lateral = new Border { Width = 720, Height = 1080, HorizontalAlignment = HorizontalAlignment.Right, Background = new SolidColorBrush(Color.FromRgb(16, 16, 20)), BorderBrush = B(34, 255), BorderThickness = new Thickness(1, 0, 0, 0), Child = gaveta, RenderTransform = desliza }; veu.Children.Add(caixa); veu.Children.Add(lateral); raiz.Children.Add(veu);
    Content = new Viewbox { Stretch = Stretch.Uniform, Child = raiz }; sonyAntes = ctl.Sony; if (f.Count > 0) Ir(0, true); else { titulo.Text = "Nenhum jogo encontrado"; quantos.Text = ""; } Relogio(); Dicas();
    if (abrir && f.Any(x => x.App == null)) { abertura = new Abertura(f.Where(x => x.App == null).Take(10).Select(x => new Torre { Nome = x.G.Titulo, Capa = Img(x.Capa, 300), Cor = x.Fundo != null ? CorDa(x.Fundo) : Cor(x), Min = x.Min }).ToList()); raiz.Children.Add(abertura); casa.Opacity = 0; } raiz.Children.Add(descanso);
    KeyDown += (s, e) => { var t = DaTecla(e.Key); if (abertura != null) { e.Handled = true; if (!e.IsRepeat && !ctl.EmUso()) FimDaAbertura(); } else if (t != Tecla.Nada) { e.Handled = true; if (!ctl.EmUso()) Receber(t); } };
    PreviewMouseLeftButtonUp += (s, e) => { if (ctl.EmUso()) e.Handled = true; else if (abertura != null) { e.Handled = true; FimDaAbertura(); } };
    PreviewMouseMove += (s, e) => { if (IsActive && Cursor == Cursors.None && Mouse.GetPosition(this) != mouse) { if (mouseVisto) { Cursor = Cursors.Arrow; Acordar(); } mouse = Mouse.GetPosition(this); mouseVisto = true; } };
    rel.Tick += (s, e) => Tique(); SourceInitialized += (s, e) => { Ocupar(); HwndSource.FromHwnd(new WindowInteropHelper(this).Handle).AddHook(Mensagem); };
    Deactivated += (s, e) => Topmost = false; Activated += (s, e) => Topmost = abrindo == null; // outra janela na frente (Game Bar, Steam, Alt+Tab) nao fica escondida
    Loaded += (s, e) => { Ocupar(); Frente(); rel.Start(); if (abertura != null) Abrir(); else Som(660, 90); Adiantar(); }; Closed += (s, e) => { rel.Stop(); CompositionTarget.Rendering -= Filme; fundoSom.Parar(); acordeSom.Parar(); };
  }
  Point mouse; bool mouseVisto;
  // Aplicativos ficam um pouco separados dos jogos; quem vem depois do escolhido abre espaco para a capa larga.
  double Lugar(int i, int s) { return i * (LARG + VAO) + (i > s ? LARGA - LARG : 0) + (fichas[i].App != null ? 36 : 0); }
  static Rectangle Sombra(Point a, Point b, double[] onde, byte[] quanto) { var g = new LinearGradientBrush { StartPoint = a, EndPoint = b }; for (int i = 0; i < onde.Length; i++) g.GradientStops.Add(new GradientStop(Color.FromArgb(quanto[i], CHAO.R, CHAO.G, CHAO.B), onde[i])); return new Rectangle { Width = 1920, Height = 1080, Fill = g, IsHitTestVisible = false }; }

  // Abertura: um relogio so para o filme, e o preparo entra conforme acontece.
  void Abrir() {
    var a = abertura; a.TocarLogo = () => acordeSom.Tocar(Onda.Acorde()); try { fundoSom.Tocar(Onda.Fundo(a.Sinos())); } catch (OutOfMemoryException) { } rolo.Restart(); CompositionTarget.Rendering += Filme;
  }
  void Filme(object s, EventArgs e) { if (abertura == null) return; double t = rolo.Elapsed.TotalSeconds; abertura.Etapas(preparo, t); abertura.Quadro(t); if (abertura.Acabou) FimDaAbertura(); }
  void FimDaAbertura() {
    var a = abertura; if (a == null) return; abertura = null; CompositionTarget.Rendering -= Filme; mexeu = DateTime.Now; if (!a.Acabou) { fundoSom.Parar(); acordeSom.Parar(); } a.IsHitTestVisible = false; var some = new DoubleAnimation(0, TimeSpan.FromMilliseconds(420)); some.Completed += (x, y) => raiz.Children.Remove(a); a.BeginAnimation(OpacityProperty, some); Anima(casa, OpacityProperty, 1, 520);
  }

  BitmapImage Img(string f, int larg) {
    if (f == null) return null; var k = f + "|" + larg; BitmapImage b; lock (imagens) if (imagens.TryGetValue(k, out b)) return b;
    try { b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = larg; b.UriSource = new Uri(f); b.EndInit(); b.Freeze(); } catch (Exception) { b = null; } // arte estragada: usa o nome
    lock (imagens) imagens[k] = b; return b;
  }
  // A logo da Steam vem com borda vazia: corta, para ela alinhar com o resto.
  BitmapSource Logo(string f) {
    if (f == null) return null; BitmapSource b; lock (limpas) if (limpas.TryGetValue(f, out b)) return b; b = Img(f, 640);
    if (b != null) try { var c = new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0); int w = c.PixelWidth, h = c.PixelHeight, x0 = w, y0 = h, x1 = -1, y1 = -1; var p = new byte[w * h * 4]; c.CopyPixels(p, w * 4, 0); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (p[(y * w + x) * 4 + 3] > 24) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; y1 = y; } if (x1 > x0 && y1 > y0) { b = new CroppedBitmap(c, new Int32Rect(x0, y0, x1 - x0 + 1, y1 - y0 + 1)); b.Freeze(); } } catch (Exception) { }
    lock (limpas) limpas[f] = b; return b;
  }
  // Le as artes grandes em segundo plano, para a troca de jogo nao dar tranco.
  void Adiantar() { ThreadPool.QueueUserWorkItem(_ => { foreach (var f in fichas) { Img(f.Fundo, 1920); Logo(f.Logo); CorDa(f.Fundo); } }); }
  // A mesma cor que a janela usa: sai da arte do jogo.
  Color CorDa(string f) {
    var c = Color.FromRgb(0, 124, 118); if (f == null) return c; lock (cores) if (cores.TryGetValue(f, out c)) return c;
    try { using (var i = System.Drawing.Image.FromFile(f)) { var d = Forma.CorDaArte(i); c = Color.FromRgb(d.R, d.G, d.B); } } catch (Exception) { c = Color.FromRgb(0, 124, 118); } lock (cores) cores[f] = c; return c;
  }
  static Color Brilho(Color c) { var d = Forma.Brilho(System.Drawing.Color.FromArgb(c.R, c.G, c.B)); return Color.FromRgb(d.R, d.G, d.B); }
  static Color Cor(Ficha f) { if (f.G.Titulo == "Xbox") return Color.FromRgb(16, 100, 38); return new[] { Color.FromRgb(44, 62, 110), Color.FromRgb(96, 58, 34), Color.FromRgb(30, 84, 84) }[Math.Abs(f.G.Nome.Sum(c => (int)c)) % 3]; }
  static Color Sobre(Color c) { return 0.299 * c.R + 0.587 * c.G + 0.114 * c.B > 140 ? Color.FromRgb(9, 9, 11) : Colors.White; } // letra que se le em cima da cor

  Capa NovaCapa(Ficha f) {
    var c = new Capa { G = new Grid { Width = LARGA, Height = ALT, Opacity = 0.74 }, T = new TranslateTransform(), R = new RectangleGeometry(new Rect(0, 0, LARG, ALT), 13, 13) }; c.G.Clip = c.R; c.G.RenderTransform = c.T; var cor = Cor(f); Func<Brush> tinta = () => new LinearGradientBrush(cor, Color.FromRgb(20, 20, 24), 75);
    var fina = new Grid { Width = LARG, HorizontalAlignment = HorizontalAlignment.Left, Background = tinta(), ClipToBounds = true }; var img = Img(f.Capa, 400); var ic = img == null || f.Fundo == null ? Icone(f) : null;
    if (img != null) fina.Children.Add(new Image { Source = img, Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center });
    else { var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; if (ic != null) p.Children.Add(new Image { Source = ic, Width = 76, Height = 76, Margin = new Thickness(0, 0, 0, 18) }); var t = Texto(20, FontWeights.SemiBold); t.Text = f.G.Titulo; t.TextWrapping = TextWrapping.Wrap; t.TextAlignment = TextAlignment.Center; t.Margin = new Thickness(12, 0, 12, 0); p.Children.Add(t); fina.Children.Add(p); }
    c.Larga = new Grid { Background = tinta(), Opacity = 0, ClipToBounds = true }; var arte = Img(f.Fundo, 900); if (arte != null) c.Larga.Children.Add(new Image { Source = arte, Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }); else if (img != null) c.Larga.Children.Add(new Image { Source = img, Stretch = Stretch.UniformToFill, VerticalAlignment = VerticalAlignment.Center });
    if (arte != null || img != null) { var g = new LinearGradientBrush(Color.FromArgb(0, 9, 9, 11), Color.FromArgb(225, 9, 9, 11), 90); c.Larga.Children.Add(new Rectangle { Fill = g, Height = 150, VerticalAlignment = VerticalAlignment.Bottom }); }
    var lg = arte == null ? null : Logo(f.Logo); if (lg != null) c.Larga.Children.Add(new Image { Source = lg, MaxWidth = 250, MaxHeight = 88, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(22, 0, 0, 20) });
    else { if (img == null && ic != null) c.Larga.Children.Add(new Image { Source = ic, Width = 92, Height = 92, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(22, 26, 0, 0) }); var t = Texto(27, FontWeights.SemiBold); t.Text = f.G.Titulo; t.TextWrapping = TextWrapping.Wrap; t.VerticalAlignment = VerticalAlignment.Bottom; t.Margin = new Thickness(22, 0, 22, 20); c.Larga.Children.Add(t); }
    c.G.Children.Add(fina); c.G.Children.Add(c.Larga); return c;
  }
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int PrivateExtractIconsW(string f, int i, int l, int a, IntPtr[] h, int[] id, int n, int fl);
  [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
  static ImageSource Icone(Ficha f) {
    try { var exe = f.Icone != null ? f.Icone : f.G.Onde != null ? f.G.Onde() : f.G.Abrir; if (!File.Exists(exe)) return null;
      var h = new IntPtr[1]; if (PrivateExtractIconsW(exe, 0, 256, 256, h, new int[1], 1, 0) == 1 && h[0] != IntPtr.Zero) try { var g = Imaging.CreateBitmapSourceFromHIcon(h[0], Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); g.Freeze(); return g; } finally { DestroyIcon(h[0]); }
      using (var i = System.Drawing.Icon.ExtractAssociatedIcon(exe)) { var s = Imaging.CreateBitmapSourceFromHIcon(i.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); s.Freeze(); return s; } } catch (Exception) { return null; }
  }

  static readonly IEasingFunction freia = new QuinticEase { EasingMode = EasingMode.EaseOut };
  static void Anima(IAnimatable e, DependencyProperty p, double v, int ms) { e.BeginAnimation(p, new DoubleAnimation(v, TimeSpan.FromMilliseconds(ms)) { EasingFunction = freia }); }
  void Ir(int k, bool ja = false) {
    int antes = sel; sel = Math.Max(0, Math.Min(fichas.Count - 1, k)); var f = fichas[sel]; int ms = ja ? 0 : 400; acento = f.Fundo == null ? Cor(f) : CorDa(f.Fundo); viva = Brilho(acento);
    for (int i = 0; i < capas.Count; i++) { var c = capas[i]; bool s = i == sel; Anima(c.T, TranslateTransform.XProperty, Lugar(i, sel), ms); if (!s && i != antes && !ja) continue; c.R.BeginAnimation(RectangleGeometry.RectProperty, new RectAnimation(new Rect(0, 0, s ? LARGA : LARG, ALT), TimeSpan.FromMilliseconds(ms)) { EasingFunction = freia }); Anima(c.Larga, OpacityProperty, s ? 1 : 0, s ? ms : ms / 2); Anima(c.G, OpacityProperty, s ? 1 : 0.74, ms); }
    Anima(anda, TranslateTransform.XProperty, Lugar(sel, sel), ms); moldura.Effect = new DropShadowEffect { Color = viva, BlurRadius = 34, ShadowDepth = 0, Opacity = 0.85 };
    double max = Math.Max(0, Lugar(fichas.Count - 1, sel) + (sel == fichas.Count - 1 ? LARGA : LARG) - (1920 - 2 * X0)); Anima(rolagem, TranslateTransform.XProperty, -Math.Min(max, Math.Max(0, sel - 3) * (LARG + VAO)), ms);
    var nova = usaA ? fundoB : fundoA; var velha = usaA ? fundoA : fundoB; nova.Source = Img(f.Fundo, 1920); Anima(nova, OpacityProperty, nova.Source == null ? 0 : 1, ja ? 0 : 520); Anima(velha, OpacityProperty, 0, 520); usaA = !usaA; var zoom = new ScaleTransform(1, 1, 1250, 280); nova.RenderTransform = zoom; foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) zoom.BeginAnimation(p, new DoubleAnimation(1, 1.065, TimeSpan.FromSeconds(26)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });
    bool sem = f.Fundo == null; raiz.Background = sem ? (Brush)new LinearGradientBrush(new GradientStopCollection { new GradientStop(Mescla(CHAO, Cor(f), 0.25), 0), new GradientStop(Cor(f), 1) }, 0) : new SolidColorBrush(CHAO); if (sem) grande.Source = Icone(f); Anima(grande, OpacityProperty, sem ? 0.95 : 0, 300);
    var l = Logo(f.Logo); logo.Source = l; titulo.Text = l == null ? f.G.Titulo : ""; rot.Text = f.App != null ? "Aplicativos" : "Seus jogos"; quantos.Text = sel + 1 + " de " + fichas.Count; Etiquetas(f); Botoes(); var m2 = Abertura.Marca(34, viva, null); int z = casa.Children.IndexOf(marca); casa.Children.RemoveAt(z); casa.Children.Insert(z, m2); marca = m2; Por(m2, X0, 54);
    if (!ja) { entra.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(sel >= antes ? 24 : -24, 0, TimeSpan.FromMilliseconds(360)) { EasingFunction = freia }); bloco.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(320))); }
  }
  static Color Mescla(Color a, Color b, double k) { return Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k)); }
  // So o que o app sabe de verdade sobre o jogo.
  void Etiquetas(Ficha f) {
    var l = new List<string>(); if (f.App != null) l.Add(f.Info); else { if (f.Res != null) { int h; l.Add(int.TryParse(f.Res.Split('x').Last(), out h) ? h == 2160 ? "4K" : h == 1440 ? "Quad HD" : h == 1080 ? "Full HD" : h + "p" : f.Res); } var m = medidas.LastOrDefault(x => x.Nome == f.G.Nome); if (m != null) l.Add(m.Fps + " FPS na última partida"); if (f.Min > 0) l.Add(Ficha.Tempo(f.Min) + (f.Min < 60 ? " jogados" : " jogadas")); if (f.Sobrou != "") l.Add(f.Sobrou); if (l.Count == 0) l.Add("Pronto para jogar"); }
    tags.Children.Clear(); foreach (var s in l) { bool a = s == f.Sobrou; tags.Children.Add(new Border { Height = 46, CornerRadius = new CornerRadius(10), Padding = new Thickness(18, 0, 18, 2), Margin = new Thickness(0, 0, 12, 0), Background = new SolidColorBrush(Color.FromArgb(215, 20, 20, 25)), BorderBrush = a ? new SolidColorBrush(viva) : B(40, 255), BorderThickness = new Thickness(a ? 1.6 : 1), Child = new TextBlock { Text = s, FontFamily = Letra, FontSize = 22, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center } }); }
  }
  void Botoes() {
    var f = fichas[sel]; botoes.Children.Clear(); botoes.Children.Add(Bota(Tecla.Ok, f.App != null ? "Abrir" : "Jogar", viva, Sobre(viva), true)); if (f.App == null && !Tela.Uma) botoes.Children.Add(Bota(Tecla.Triangulo, Ficha.Abre(f.G.Casa), Color.FromArgb(225, 24, 24, 30), Colors.White, false));
  }
  Border Bota(Tecla t, string s, Color fundo, Color letra, bool forte) {
    var p = Lado(); p.HorizontalAlignment = HorizontalAlignment.Center; p.Children.Add(Botao(t)); var x = Texto(s, 27, forte ? FontWeights.Bold : FontWeights.SemiBold, letra); x.VerticalAlignment = VerticalAlignment.Center; x.Margin = new Thickness(4, 0, 0, 3); p.Children.Add(x);
    var b = new Border { Height = 78, MinWidth = forte ? 256 : 0, Padding = new Thickness(28, 0, 34, 0), Margin = new Thickness(0, 0, 18, 0), CornerRadius = new CornerRadius(14), Background = new SolidColorBrush(fundo), BorderBrush = B(forte ? (byte)0 : (byte)44, 255), BorderThickness = new Thickness(forte ? 0 : 1.5), Child = p }; p.VerticalAlignment = VerticalAlignment.Center; b.MouseLeftButtonUp += (o, e) => { if (modo == "") Usar(t); }; return b;
  }

  // Desenho dos botoes: simbolos do PlayStation ou letras do Xbox, conforme o controle ligado.
  FrameworkElement Botao(Tecla t) {
    var g = new Grid { Width = 40, Height = 40, Margin = new Thickness(0, 0, 11, 0) }; bool ps = ctl.Sony || !ctl.Ligado;
    if (t == Tecla.L1 || t == Tecla.R1 || t == Tecla.Opcoes || t == Tecla.Criar) {
      var n = t == Tecla.L1 ? (ps ? "L1" : "LB") : t == Tecla.R1 ? (ps ? "R1" : "RB") : t == Tecla.Opcoes ? (ps ? "OPTIONS" : "MENU") : (ps ? "CREATE" : "VIEW"); g.Width = n.Length > 2 ? 104 : 54;
      var x = Texto(17, FontWeights.Bold); x.Text = n; x.HorizontalAlignment = HorizontalAlignment.Center; x.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(new Border { CornerRadius = new CornerRadius(10), BorderBrush = B(170, 255), BorderThickness = new Thickness(1.5), Height = 34, Background = new SolidColorBrush(Color.FromArgb(170, 26, 26, 30)), Child = x }); return g;
    }
    g.Children.Add(new Ellipse { Fill = new SolidColorBrush(Color.FromRgb(28, 28, 32)), Stroke = new SolidColorBrush(Color.FromRgb(104, 104, 110)), StrokeThickness = 1.5 });
    if (t == Tecla.Cima) { g.Children.Add(new Path { Data = Geometry.Parse("M20,9 L26,17 H14 Z M20,31 L26,23 H14 Z"), Fill = Brushes.White }); return g; }
    if (!ps) { var x = Texto(22, FontWeights.Bold); x.Text = t == Tecla.Ok ? "A" : t == Tecla.Voltar ? "B" : t == Tecla.Quadrado ? "X" : "Y"; x.HorizontalAlignment = HorizontalAlignment.Center; x.VerticalAlignment = VerticalAlignment.Center; x.Foreground = new SolidColorBrush(t == Tecla.Ok ? Color.FromRgb(120, 210, 90) : t == Tecla.Voltar ? Color.FromRgb(240, 90, 80) : t == Tecla.Quadrado ? Color.FromRgb(90, 160, 250) : Color.FromRgb(245, 200, 70)); g.Children.Add(x); return g; }
    var cor = t == Tecla.Ok ? Color.FromRgb(140, 178, 240) : t == Tecla.Voltar ? Color.FromRgb(240, 110, 108) : t == Tecla.Quadrado ? Color.FromRgb(224, 150, 205) : Color.FromRgb(88, 206, 172);
    var d = t == Tecla.Ok ? "M13,13 L27,27 M27,13 L13,27" : t == Tecla.Voltar ? "M20,11.5 A8.5,8.5 0 1 1 19.99,11.5 Z" : t == Tecla.Quadrado ? "M12.5,12.5 H27.5 V27.5 H12.5 Z" : "M20,10.5 L29,26 H11 Z";
    g.Children.Add(new Path { Data = Geometry.Parse(d), Stroke = new SolidColorBrush(cor), StrokeThickness = 3, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round }); return g;
  }
  void Dica(Panel p, Tecla t, string s, bool fim = false) { p.Children.Add(Botao(t)); var x = Texto(s, 21, FontWeights.SemiBold, Color.FromRgb(222, 222, 228)); x.VerticalAlignment = VerticalAlignment.Center; x.Margin = new Thickness(0, 0, fim ? 0 : 34, 2); p.Children.Add(x); }
  void Dicas() { dicasA.Children.Clear(); dicasB.Children.Clear(); if (!Tela.Uma) Dica(dicasA, Tecla.L1, "Ir para " + Tela.NomeDe(Tela.Atual() == Tela.TV ? Tela.LG : Tela.TV)); Dica(dicasA, Tecla.Cima, "Volume"); Dica(dicasB, Tecla.Quadrado, "Desempenho"); Dica(dicasB, Tecla.Opcoes, "Energia"); Dica(dicasB, Tecla.Voltar, "Windows", true); }

  void Relogio() {
    hora.Text = DateTime.Now.ToString("HH:mm"); var t = Tela.Atual(); onde.Text = (t == null ? "" : Tela.NomeDe(t) + "  ·  ") + ctl.Nome; grau.Text = Placa.Leitura == 0 ? "--" : Placa.Temp > 0 ? Placa.Temp + " °C" : Placa.Uso + "%"; grau.Foreground = new SolidColorBrush(Placa.Temp >= 85 ? AVISO : Colors.White);
    bool fim = preparo.ContainsKey(Preparo.FIM), ruim = preparo.Values.Any(x => !x.Value); estado.Text = !fim ? "Preparando o PC" : preparo[Preparo.FIM].Key == "PC pronto" && ruim ? "PC pronto, veja Desempenho" : preparo[Preparo.FIM].Key; luz.Fill = new SolidColorBrush(!fim ? CLARO : ruim ? AVISO : BOM);
  }
  void Tique() {
    if (!preparo.ContainsKey(Preparo.FIM) && tique % 8 == 0) { preparo = Preparo.Ler(dir); if (preparo.ContainsKey(Preparo.FIM)) Relogio(); }
    if (tique++ % 60 == 0) { Relogio(); if (sonyAntes != ctl.Sony || ligadoAntes != ctl.Ligado) { sonyAntes = ctl.Sony; ligadoAntes = ctl.Ligado; Dicas(); if (fichas.Count > 0) Botoes(); } if (modo == "saude") { Placa.Atualizar(); med.Ler(); Barras(); } }
    if (tique % 600 == 1) Placa.Atualizar(); if (abrindo != null && tique % 30 == 0) VerAbriu();
    ctl.EmUso(); var novas = ctl.Novas(); if (IsActive && (abrindo == null || modo != "")) foreach (var t in novas) { SetThreadExecutionState(1 | 2); Receber(t); } // o Windows nao conta o controle como uso e apagaria a tela
    if (!dormindo && abrindo == null && abertura == null && modo == "" && (DateTime.Now - mexeu).TotalMinutes >= 5) { dormindo = true; Anima(descanso, OpacityProperty, 0.88, 1500); }
  }
  [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint f);
  // Parado 5 minutos, escurece para nao marcar a TV. O primeiro toque so acorda.
  void Receber(Tecla t) { if (abertura != null) { FimDaAbertura(); return; } bool d = dormindo; Acordar(); if (!d) Usar(t); }
  void Acordar() { mexeu = DateTime.Now; if (dormindo) { dormindo = false; Anima(descanso, OpacityProperty, 0, 250); } }
  static Tecla DaTecla(Key k) {
    switch (k) { case Key.Left: return Tecla.Esq; case Key.Right: return Tecla.Dir; case Key.Up: return Tecla.Cima; case Key.Down: return Tecla.Baixo; case Key.Enter: case Key.Space: return Tecla.Ok; case Key.Escape: case Key.Back: return Tecla.Voltar;
      case Key.T: return Tecla.Triangulo; case Key.S: return Tecla.Quadrado; case Key.Tab: return Tecla.L1; case Key.O: return Tecla.Opcoes; } return Tecla.Nada;
  }
  void Usar(Tecla t) {
    if (modo != "") { NoPainel(t); return; } if (abrindo != null) return;
    if (t == Tecla.Voltar) { Close(); return; }
    if (t == Tecla.Opcoes) { Energia(); return; } if (t == Tecla.Quadrado) { VerSaude(); return; }
    if (t == Tecla.L1) { if (Tela.Uma) return; Som(520, 60); Pedido.Mandar(dir, "alternar"); return; }
    if (t == Tecla.Cima || t == Tecla.Baixo) { byte v = (byte)(t == Tecla.Cima ? 0xAF : 0xAE); keybd_event(v, 0, 1, UIntPtr.Zero); keybd_event(v, 0, 3, UIntPtr.Zero); Som(520, 40); return; }
    if (fichas.Count == 0) return;
    if (t == Tecla.Esq && sel > 0) { Som(440, 28); Ir(sel - 1); } else if (t == Tecla.Dir && sel < fichas.Count - 1) { Som(440, 28); Ir(sel + 1); }
    else if (t == Tecla.Triangulo && fichas[sel].App == null && !Tela.Uma) { var g = fichas[sel].G; if (Pedido.Mandar(dir, "casa", g.Nome)) { Som(520, 60); g.Casa = g.Casa == Tela.TV ? Tela.LG : Tela.TV; Botoes(); } else SemApp(); }
    else if (t == Tecla.Ok) Jogar(fichas[sel]);
  }

  // Caixa no meio da tela, com opcoes uma embaixo da outra.
  void Mostrar(string m, bool lado) { modo = m; opcoes.Clear(); opcao = 0; caixa.Visibility = lado ? Visibility.Collapsed : Visibility.Visible; lateral.Visibility = lado ? Visibility.Visible : Visibility.Collapsed; if (veu.Visibility != Visibility.Visible) { veu.Opacity = 0; veu.Visibility = Visibility.Visible; } Anima(veu, OpacityProperty, 1, 240); if (lado) Anima(desliza, TranslateTransform.XProperty, 0, 380); else foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) cresce.BeginAnimation(p, new DoubleAnimation(0.96, 1, TimeSpan.FromMilliseconds(260)) { EasingFunction = freia }); }
  void Painel(string m, string tit, string sub) {
    Mostrar(m, false); painel.Children.Clear(); var a = Texto(40, FontWeights.Bold); a.Text = tit; a.TextWrapping = TextWrapping.Wrap; a.Margin = new Thickness(0, 0, 0, sub == null ? 22 : 8); painel.Children.Add(a);
    if (sub != null) { var b = Texto(sub, 22, FontWeights.Normal, CLARO); b.TextWrapping = TextWrapping.Wrap; b.Margin = new Thickness(0, 0, 0, 26); painel.Children.Add(b); }
  }
  Border Linha(Panel onde, FrameworkElement dentro, double alt, Action f, bool perigo) {
    var b = new Border { Height = alt, CornerRadius = new CornerRadius(14), Margin = new Thickness(0, 0, 0, 12), Padding = new Thickness(24, 0, 24, 2), BorderThickness = new Thickness(2.5), Child = dentro }; dentro.VerticalAlignment = VerticalAlignment.Center;
    var o = new Opcao { F = f, B = b }; o.Marca = s => { b.Background = new SolidColorBrush(!s ? CAIXA : perigo ? Color.FromRgb(70, 28, 29) : Color.FromRgb(42, 42, 50)); b.BorderBrush = s ? perigo ? new SolidColorBrush(Color.FromRgb(226, 84, 78)) : Brushes.White : B(28, 255); }; int k = opcoes.Count; b.MouseLeftButtonUp += (s, e) => { opcao = k; Marcar(); f(); }; opcoes.Add(o); onde.Children.Add(b); Marcar(); return b;
  }
  void Por(string t, string dica, Action f, bool perigo = false) { var g = new DockPanel(); var x = Texto(27, FontWeights.SemiBold); x.Text = t; if (dica != null) { var y = Texto(dica, 19, FontWeights.Normal, CLARO); y.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(y, Dock.Right); g.Children.Add(y); } g.Children.Add(x); Linha(painel, g, 76, f, perigo); }
  void Marcar() { for (int i = 0; i < opcoes.Count; i++) opcoes[i].Marca(i == opcao); }
  void PeDoPainel(Panel onde = null, string ok = "Escolher") { var p = Lado(); p.Margin = new Thickness(0, onde == null ? 14 : 28, 0, 0); if (opcoes.Count > 0) Dica(p, Tecla.Ok, ok); Dica(p, Tecla.Voltar, "Voltar"); (onde ?? painel).Children.Add(p); }
  void Fechar() { if (modo == "saude") desliza.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(720, TimeSpan.FromMilliseconds(220))); modo = ""; abrindo = null; veu.Visibility = Visibility.Collapsed; lanc.Visibility = Visibility.Collapsed; Topmost = true; }
  void NoPainel(Tecla t) {
    if (t == Tecla.Voltar || t == Tecla.Quadrado && modo == "saude" || t == Tecla.Opcoes && modo == "energia") { Som(330, 45); if (abrindo != null) Pedido.Mandar(dir, "desistir"); Fechar(); return; } if (opcoes.Count == 0) return;
    if (t == Tecla.Cima || t == Tecla.Baixo) { Som(440, 28); opcao = (opcao + (t == Tecla.Baixo ? 1 : opcoes.Count - 1)) % opcoes.Count; Marcar(); } else if (t == Tecla.Ok) { Som(660, 70); opcoes[opcao].F(); }
  }
  void SemApp() { Painel("aviso", "O TelaJogos não está aberto", "Volte para o Windows, abra o TelaJogos pelo atalho da área de trabalho e tente de novo."); PeDoPainel(); }
  void Energia() {
    Som(520, 60); Painel("energia", "Energia", null); Por("Continuar aqui", null, Fechar); Por("Suspender", "Volta rápido", () => { Fechar(); System.Windows.Forms.Application.SetSuspendState(System.Windows.Forms.PowerState.Suspend, false, false); });
    Por("Reiniciar", null, () => Certeza("Reiniciar o PC?", "Reiniciar", "/r /t 0")); Por("Desligar", null, () => Certeza("Desligar o PC?", "Desligar", "/s /t 0")); PeDoPainel();
  }
  void Certeza(string p, string sim, string a) { Painel("certeza", p, "O que não estiver salvo em outros programas pode se perder."); Por("Não, voltar", null, Fechar); Por(sim, null, () => { Fechar(); Process.Start(new ProcessStartInfo("shutdown.exe", a) { UseShellExecute = false, CreateNoWindow = true }); }, true); PeDoPainel(); }

  // Desempenho: medidas de agora, a ultima partida do jogo escolhido e o que fechar ao jogar.
  readonly TextBlock[] valor = new TextBlock[4], detalhe = new TextBlock[4]; readonly ScaleTransform[] barra = new ScaleTransform[4]; List<Ocupa> programas; List<Item> avisos;
  void VerSaude() {
    Som(520, 60); programas = null; avisos = null; med.Ler(); Encher(); Placa.Atualizar();
    ThreadPool.QueueUserWorkItem(_ => { List<Ocupa> p = new List<Ocupa>(); List<Item> l; try { p = Espaco.Ver(); l = Saude.Ver(); } catch (Exception e) { l = new List<Item> { new Item("Leitura", e.Message, true) }; } Dispatcher.BeginInvoke((Action)(() => { if (modo == "saude") { programas = p; avisos = l; Encher(); } })); });
  }
  TextBlock Secao(string s) { var t = Texto(s, 21, FontWeights.SemiBold, CLARO); t.Margin = new Thickness(0, 14, 0, 12); gaveta.Children.Add(t); return t; }
  void Encher() {
    int onde = opcao; Mostrar("saude", true); gaveta.Children.Clear(); var tit = Texto(38, FontWeights.Bold); tit.Text = "Desempenho"; tit.Margin = new Thickness(0, 0, 0, 4); gaveta.Children.Add(tit);
    Secao("Agora"); var g = new UniformGrid { Columns = 2, Margin = new Thickness(-7, 0, -7, 0) }; var n = new[] { "Placa de vídeo", "Memória da placa", "Processador", "Memória RAM" };
    for (int i = 0; i < 4; i++) { var p = new StackPanel(); var c = new DockPanel(); valor[i] = Texto(27, FontWeights.Bold); DockPanel.SetDock(valor[i], Dock.Right); c.Children.Add(valor[i]); var a = Texto(n[i], 19, FontWeights.SemiBold, CLARO); a.VerticalAlignment = VerticalAlignment.Center; c.Children.Add(a); p.Children.Add(c); barra[i] = new ScaleTransform(0, 1); var tr = new Grid { Height = 8, Margin = new Thickness(0, 9, 0, 8), Clip = new RectangleGeometry(new Rect(0, 0, 262, 8), 4, 4) }; tr.Children.Add(new Rectangle { Fill = B(28, 255) }); tr.Children.Add(new Rectangle { Fill = new SolidColorBrush(viva), RenderTransform = barra[i] }); p.Children.Add(tr); detalhe[i] = Texto("", 17, FontWeights.Normal, CLARO); p.Children.Add(detalhe[i]); g.Children.Add(Ficheiro(p, new Thickness(7, 0, 7, 14))); }
    gaveta.Children.Add(g); Barras();
    var f = fichas.Count > 0 ? fichas[sel] : null; if (f != null && f.App == null) { Secao("Última partida de " + f.G.Titulo).TextTrimming = TextTrimming.CharacterEllipsis; var m = medidas.LastOrDefault(x => x.Nome == f.G.Nome);
      if (m != null) { var u = new UniformGrid { Columns = 3, Margin = new Thickness(-6, 0, -6, 0) }; foreach (var x in new[] { new[] { m.Fps.ToString(), "FPS médio" }, new[] { m.Piores.ToString(), "nos piores momentos" }, new[] { m.Travadas.ToString("0.0"), "travadas por minuto" } }) { var p = new StackPanel(); var a = Texto(32, FontWeights.Bold); a.Text = x[0]; p.Children.Add(a); p.Children.Add(Texto(x[1], 16, FontWeights.Normal, CLARO)); u.Children.Add(Ficheiro(p, new Thickness(6, 0, 6, 8))); } gaveta.Children.Add(u); }
      else { var a = Texto(f.Ultima == "" ? "Ainda sem registro. Jogue uma partida e ela aparece aqui." : f.Ultima.Replace("Última partida: ", ""), 20, FontWeights.SemiBold, Colors.White); a.TextWrapping = TextWrapping.Wrap; var p = new StackPanel(); p.Children.Add(a); if (!Permissao.Vale) { var b = Texto("Para ver o FPS aqui, ligue a medição em Meu PC, na janela do TelaJogos.", 17, FontWeights.Normal, CLARO); b.TextWrapping = TextWrapping.Wrap; b.Margin = new Thickness(0, 6, 0, 0); p.Children.Add(b); } gaveta.Children.Add(Ficheiro(p, new Thickness(0, 0, 0, 8))); } }
    Secao("Fechar ao jogar"); if (programas == null) gaveta.Children.Add(Texto("Lendo os programas abertos...", 20, FontWeights.Normal, CLARO));
    else { var ms = Espaco.Marcados(dir); var q = programas.Where(x => x.Fecha).ToList(); foreach (var x in ms.Where(x => q.All(y => !string.Equals(y.Nome, x, StringComparison.OrdinalIgnoreCase)))) q.Add(new Ocupa { Nome = x, Titulo = Espaco.Titulo(x, null) }); q = q.OrderBy(x => ms.Contains(x.Nome) ? 0 : 1).ThenByDescending(x => x.VideoMB).Take(3).ToList(); if (q.Count == 0) gaveta.Children.Add(Texto("Nenhum programa com janela aberta.", 20, FontWeights.Normal, CLARO)); foreach (var x in q) Chave(x, ms.Contains(x.Nome)); }
    if (avisos != null) { var r = avisos.Where(x => x.Ruim).ToList(); Secao("Saúde do PC"); var t = Texto(r.Count == 0 ? "Tudo certo com discos, temperatura e memória." : string.Join("\n", r.Take(2).Select(x => x.Nome + ": " + x.Texto).ToArray()), 18, FontWeights.SemiBold, r.Count == 0 ? BOM : AVISO); t.TextWrapping = TextWrapping.Wrap; t.TextTrimming = TextTrimming.CharacterEllipsis; t.MaxHeight = 74; gaveta.Children.Add(t); }
    opcao = opcoes.Count == 0 ? 0 : Math.Min(onde, opcoes.Count - 1); Marcar(); PeDoPainel(gaveta, "Ligar ou desligar");
  }
  static Border Ficheiro(FrameworkElement e, Thickness m) { return new Border { CornerRadius = new CornerRadius(14), Padding = new Thickness(20, 13, 20, 14), Margin = m, Background = new SolidColorBrush(CAIXA), BorderBrush = B(26, 255), BorderThickness = new Thickness(1), Child = e }; }
  void Chave(Ocupa o, bool sim) {
    var g = new DockPanel(); var trilho = new Border { Width = 62, Height = 34, CornerRadius = new CornerRadius(17), VerticalAlignment = VerticalAlignment.Center }; var x = new TranslateTransform(sim ? 28 : 0, 0); var bola = new Ellipse { Width = 26, Height = 26, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(4, 0, 0, 0), RenderTransform = x }; trilho.Child = bola; Action pinta = () => { trilho.Background = sim ? new SolidColorBrush(viva) : B(46, 255); bola.Fill = new SolidColorBrush(sim ? Sobre(viva) : Colors.White); }; pinta();
    DockPanel.SetDock(trilho, Dock.Right); g.Children.Add(trilho); var t = new StackPanel(); var a = Texto(22, FontWeights.SemiBold); a.Text = o.Titulo; t.Children.Add(a); t.Children.Add(Texto(o.VideoMB + o.RamMB == 0 ? "Fechado agora" : (o.VideoMB >= 10 ? "Até " + Espaco.Tam(o.VideoMB) + " da placa  ·  " : "") + Espaco.Tam(o.RamMB) + " de RAM", 16, FontWeights.Normal, CLARO)); g.Children.Add(t);
    Linha(gaveta, g, 72, () => { try { Espaco.Marcar(dir, o.Nome, !sim); sim = !sim; Anima(x, TranslateTransform.XProperty, sim ? 28 : 0, 220); pinta(); } catch (IOException) { } catch (UnauthorizedAccessException) { } }, false);
  }
  void Barras() {
    bool leu = Placa.Leitura > 0; double[] v = { Placa.Uso, Placa.MemTotal > 0 ? 100.0 * Placa.Mem / Placa.MemTotal : 0, med.Cpu, med.Ram }; var d = new[] { !leu ? "Lendo..." : Placa.Temp > 0 ? Placa.Temp + " °C" : "", Placa.MemTotal > 0 ? Espaco.Tam(Placa.Mem) + " de " + Espaco.Tam(Placa.MemTotal) : "Lendo...", Environment.ProcessorCount + " linhas", med.RamTexto };
    for (int i = 0; i < 4; i++) { valor[i].Text = v[i] < 0 || i < 2 && !leu ? "--" : Math.Round(v[i]) + "%"; detalhe[i].Text = d[i]; Anima(barra[i], ScaleTransform.ScaleXProperty, Math.Max(0, Math.Min(1, v[i] / 100)), 400); }
  }

  void Jogar(Ficha f) {
    Som(660, 80);
    if (f.App != null) {
      try { Topmost = false; Process.Start(new ProcessStartInfo(f.App) { UseShellExecute = true }); Painel("aviso", "Abrindo " + f.G.Titulo, null); var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) }; t.Tick += (s, e) => { t.Stop(); Close(); }; t.Start(); }
      catch (Exception x) { Painel("aviso", "Não consegui abrir " + f.G.Titulo, x.Message); PeDoPainel(); }
      return;
    }
    if (!Pedido.Mandar(dir, "jogar", f.G.Nome, f.Id)) { SemApp(); return; }
    abrindo = f; desde = DateTime.Now; Topmost = false; Lancar(f); // avisos da Steam precisam aparecer por cima
    try { var a = IOPath.Combine(dir, "jogados.txt"); var l = (File.Exists(a) ? File.ReadAllLines(a) : new string[0]).Where(x => !x.StartsWith(f.G.Nome + "\t")).ToList(); l.Add(f.G.Nome + "\t" + (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds); File.WriteAllLines(a, l.ToArray()); } catch (IOException) { }
  }
  // A capa escolhida cresce ate virar a tela inteira.
  void Lancar(Ficha f) {
    modo = "abrindo"; opcoes.Clear(); lanc.Children.Clear(); var arte = Img(f.Fundo, 1920); lanc.Background = arte == null ? (Brush)new LinearGradientBrush(CHAO, Cor(f), 0) : new SolidColorBrush(CHAO); if (arte != null) { var ceu = new Grid { Width = 1920, Height = 1080, ClipToBounds = true }; var im = Arte(); im.Source = arte; im.Opacity = 1; ceu.Children.Add(im); lanc.Children.Add(ceu); } lanc.Children.Add(Sombra(new Point(0, 0), new Point(0, 1), new[] { 0, 0.55, 1 }, new byte[] { 60, 150, 245 }));
    var b = new Grid { Width = 1100, Height = 300 }; var l = Logo(f.Logo); if (l != null) b.Children.Add(new Image { Source = l, MaxWidth = 700, MaxHeight = 260, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom }); else { var t = Texto(76, FontWeights.Bold); t.Text = f.G.Titulo; t.TextWrapping = TextWrapping.Wrap; t.VerticalAlignment = VerticalAlignment.Bottom; b.Children.Add(t); } Por(b, X0, 548); lanc.Children.Add(b);
    var gira = new RotateTransform(); var roda = new Ellipse { Width = 32, Height = 32, Stroke = new SolidColorBrush(viva), StrokeThickness = 4, StrokeDashArray = new DoubleCollection { 15, 30 }, StrokeDashCap = PenLineCap.Round, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = gira }; gira.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromMilliseconds(900)) { RepeatBehavior = RepeatBehavior.Forever }); Por(roda, X0, 896); lanc.Children.Add(roda);
    recado.Text = "Ajustando os gráficos e a tela"; Por(recado, X0 + 52, 888); lanc.Children.Add(recado); var p = Lado(); Dica(p, Tecla.Voltar, "Voltar"); Por(p, X0, 1002); lanc.Children.Add(p);
    double x = X0 + Lugar(sel, sel) + rolagem.X; var ec = new ScaleTransform(1, 1); var mv = new TranslateTransform(0, 0); var tg = new TransformGroup(); tg.Children.Add(ec); tg.Children.Add(mv); lanc.RenderTransform = tg; lanc.Visibility = Visibility.Visible; Action<IAnimatable, DependencyProperty, double, double> vai = (o, q, de, ate) => o.BeginAnimation(q, new DoubleAnimation(de, ate, TimeSpan.FromMilliseconds(560)) { EasingFunction = freia });
    vai(ec, ScaleTransform.ScaleXProperty, LARGA / 1920, 1); vai(ec, ScaleTransform.ScaleYProperty, ALT / 1080, 1); vai(mv, TranslateTransform.XProperty, x, 0); vai(mv, TranslateTransform.YProperty, YCAPAS, 0); lanc.BeginAnimation(OpacityProperty, new DoubleAnimation(0.2, 1, TimeSpan.FromMilliseconds(260)));
  }
  void VerAbriu() {
    var foto = Vigia.Foto(); var h = new HashSet<string>(foto.Values, StringComparer.OrdinalIgnoreCase);
    bool ab = abrindo.G.Procs.Length > 0 ? Programa.Aberto(abrindo.G, h) : Vigia.Outros(foto).Contains(abrindo.G.Nome); double seg = (DateTime.Now - desde).TotalSeconds; recado.Text = ab ? "Entrando no jogo" : seg < 5 ? "Ajustando os gráficos e a tela" : "Esperando o jogo abrir";
    if (!ab) viu = DateTime.MinValue; else if (viu == DateTime.MinValue) viu = DateTime.Now;
    if (ab && (!IsActive || (DateTime.Now - viu).TotalSeconds > 12)) { Close(); return; }
    if (!ab && opcoes.Count == 0 && seg > 60) { var g = abrindo; Painel("abrindo", g.G.Titulo + " está demorando", "A Steam pode estar atualizando o jogo ou mostrando algum aviso."); Por("Continuar esperando", null, () => { desde = DateTime.Now; opcoes.Clear(); veu.Visibility = Visibility.Collapsed; }); Por("Ver o Windows", null, Close); PeDoPainel(); }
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
    if (m == 0x7E) { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) }; t.Tick += (s, e) => { t.Stop(); Ocupar(); if (abrindo == null) Frente(); Relogio(); Dicas(); }; t.Start(); } // a tela mudou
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

  public static void Rodar(string dir, Motor m, bool abrir) {
    SetProcessDpiAwarenessContext(new IntPtr(-2)); bool nova; using (var mx = new Mutex(true, "TelaJogos_console", out nova)) {
      if (!nova) return; var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
      app.DispatcherUnhandledException += (s, e) => { m.Log("ERRO modo console: " + e.Exception); e.Handled = true; app.Shutdown(); }; app.Run(new Inicio(dir, Ficha.Todas(m, dir), abrir));
    }
  }
  // Desenha as telas em arquivos, sem mostrar nada e sem mandar pedidos.
  public static string[] Imagens(string dir, Motor m, string pasta) {
    var o = new List<string>(); Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n); var l = Ficha.Todas(m, dir); foreach (var f in l) o.Add(f.G.Titulo + " | capa " + (f.Capa != null) + " | fundo " + (f.Fundo != null) + " | logo " + (f.Logo != null) + " | " + f.Info + " | " + f.Min + " min | " + f.Sobrou + " | " + f.Ultima);
    Placa.Atualizar(); var j = new Inicio(dir, l, true); var v = (UIElement)((Viewbox)j.Content).Child; ((Viewbox)j.Content).Child = null; var hs = new HwndSource(new HwndSourceParameters("teste", 1920, 1080) { WindowStyle = unchecked((int)0x80000000) }) { RootVisual = (Visual)v }; // janela invisivel
    Action<string> foto = n => { var fim = DateTime.Now.AddMilliseconds(700); while (DateTime.Now < fim) { var q = new DispatcherFrame(); j.Dispatcher.BeginInvoke(DispatcherPriority.Background, (Action)(() => q.Continue = false)); Dispatcher.PushFrame(q); Thread.Sleep(15); }
      v.Measure(new Size(1920, 1080)); v.Arrange(new Rect(0, 0, 1920, 1080)); v.UpdateLayout(); var r = new RenderTargetBitmap(1920, 1080, 96, 96, PixelFormats.Pbgra32); r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var s = File.Create(IOPath.Combine(pasta, n + ".png"))) e.Save(s); };
    var hv = new Dictionary<string, int>(); Ficha.Minutos("\"apps\"|{|\"10\"|{|\"cloud\"|{|\"x\" \"1\"|}|\"Playtime\" \"90\"|}|\"20\"|{|\"Playtime\" \"5\"|}|}|\"30\"|{|\"Playtime\" \"7\"|}".Split('|'), hv); ok("horas da Steam lidas certo", hv.Count == 2 && hv["10"] == 90 && hv["20"] == 5); ok("tempo jogado por extenso", Ficha.Tempo(45) == "45 min" && Ficha.Tempo(90) == "1 h 30 min" && Ficha.Tempo(6000) == "100 h");
    ok("abertura: mais horas, torre mais alta", Abertura.Altura(6000, 6000) > Abertura.Altura(600, 6000) && Abertura.Altura(600, 6000) > Abertura.Altura(0, 6000) && Abertura.Altura(0, 0) > 0);
    var a = j.abertura; var pr = new Dictionary<string, KeyValuePair<string, bool>>(); Action<string, string, bool> por = (x, y, z) => pr[x] = new KeyValuePair<string, bool>(y, z); por("fundo", "25 programas deram a vez", true); por("graficos", "5 jogos prontos", true); double t = 0; Action<double> ate = f => { for (; t < f; t += 1 / 60.0) { a.Etapas(pr, t); a.Quadro(t); } };
    ate(1.9); foto("0_torres1"); ate(3.4); foto("0_torres2"); ate(7); ok("abertura: espera o preparo terminar", !a.Pronta && !a.Acabou); foto("0_torres3"); por("espaco", "5,7 GB livres de 8,0 GB", true); por("windows", "1 ajuste não deu certo", false); por("placa", "41 °C, fria", true); ate(8.4); ok("abertura: mostra as cinco etapas", a.Pronta); ate(9.55); foto("0_torres4"); ate(12); ok("abertura: termina sozinha", a.Acabou);
    var a2 = new Abertura(new List<Torre> { new Torre { Nome = "x", Cor = Colors.Gray } }); double t2 = 0; var so = new Dictionary<string, KeyValuePair<string, bool>> { { Preparo.FIM, new KeyValuePair<string, bool>("O app está pausado", false) } }; for (; t2 < 7.5; t2 += 1 / 60.0) { a2.Etapas(so, t2); a2.Quadro(t2); } ok("abertura: app pausado nao prende a tela", a2.Acabou); a2 = new Abertura(new List<Torre>()); for (t2 = 0; t2 < Abertura.DEMORA + 3; t2 += 1 / 60.0) a2.Quadro(t2); ok("abertura: sem resposta do app, segue sozinha", a2.Acabou);
    var onda = Onda.Fundo(j.abertura.Sinos()); ok("abertura: som sem estourar", onda.Max(x => Math.Abs(x)) < 0.98 && Onda.Acorde().Max(x => Math.Abs(x)) < 0.98 && onda.Max(x => Math.Abs(x)) > 0.1); var rl = Stopwatch.StartNew(); a2 = new Abertura(l.Take(10).Select(f => new Torre { Nome = f.G.Titulo, Cor = Colors.Gray, Min = f.Min })); rl.Restart(); for (int i = 0; i < 600; i++) a2.Quadro(3 + i / 1000.0); o.Add("abertura: " + (rl.Elapsed.TotalMilliseconds / 600).ToString("0.000") + " ms de conta por quadro");
    j.preparo = pr; pr["windows"] = new KeyValuePair<string, bool>("Ajustes certos", true); pr[Preparo.FIM] = new KeyValuePair<string, bool>("PC pronto", true); j.FimDaAbertura(); j.ctl.Novas(); foto("1_aquecer"); ok("abertura: sai da tela", !j.raiz.Children.Contains(a)); j.Dicas(); j.Relogio(); foto("1_inicio"); if (l.Count > 5) { j.Ir(5); foto("2_outro"); } j.Ir(l.FindIndex(f => f.G.Nome == "Overwatch")); foto("3_sem_arte"); j.Ir(l.Count - 1); foto("4_ultimo"); j.Energia(); foto("5_energia"); j.Fechar();
    j.Ir(0); j.med.Ler(); Thread.Sleep(300); j.med.Ler(); j.programas = Espaco.Ver(); j.avisos = Saude.Ver(); j.Encher(); foto("6_saude"); ok("desempenho: cabe na tela", j.gaveta.ActualHeight + 50 <= 1080); j.Fechar(); j.Lancar(l[0]); foto("7_abrindo"); j.Fechar(); return o.ToArray();
  }
}

// Processador e memoria do PC inteiro.
class Medidores {
  [StructLayout(LayoutKind.Sequential)] struct MEM { public uint tam, uso; public ulong total, livre, a, b, c, d, e; }
  [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEM m);
  [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long parado, out long nucleo, out long usuario);
  long p0, t0; public double Cpu = -1, Ram; public string RamTexto = "";
  public void Ler() { long p, n, u; if (GetSystemTimes(out p, out n, out u)) { long t = n + u; if (t0 > 0 && t > t0) Cpu = 100.0 * (1 - (double)(p - p0) / (t - t0)); p0 = p; t0 = t; } var m = new MEM { tam = (uint)Marshal.SizeOf(typeof(MEM)) }; if (GlobalMemoryStatusEx(ref m)) { Ram = m.uso; RamTexto = Espaco.Tam((int)((m.total - m.livre) >> 20)) + " de " + Espaco.Tam((int)(m.total >> 20)); } }
}
