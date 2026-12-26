// Aviso de conquista no alto da tela, no centro, em sincronia com a conta da Steam. O aviso dela continua no canto, e este nao o cobre.
// Quando: a Steam atualiza o total da conta neste PC 1 a 2 segundos depois da conquista. Qual: um processo curto pergunta a ela, so lendo.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using IOPath = System.IO.Path;

class Feito { public string Chave, Nome = "", Des = "", Icone = "", Jogo = "", Id = ""; public int Tem, Total; public double Quantos = -1; public DateTime Quando; public bool Rara { get { return Quantos > 0 && Quantos < 10; } } public bool Tudo { get { return Total > 0 && Tem >= Total; } } }

static class Trofeus {
  public static bool Ligado(string dir) { try { var a = IOPath.Combine(dir, "conquistas.txt"); return !File.Exists(a) || File.ReadAllText(a).Trim() != "nao"; } catch (IOException) { return true; } }
  static string Texto(Dictionary<string, object> d, string k) {
    object o; if (d == null || !d.TryGetValue(k, out o)) return ""; var s = o as string; if (s != null) return s; var v = o as Dictionary<string, object>; if (v == null) return "";
    foreach (var l in Linguas()) if (v.TryGetValue(l, out o) && !string.IsNullOrWhiteSpace(o as string)) return ((string)o).Trim(); return "";
  }
  static string[] Linguas() { switch (Idioma.Qual) { case "pt": return new[] { "brazilian", "portuguese", "english" }; case "es": return new[] { "latam", "spanish", "english" }; case "fr": return new[] { "french", "english" }; case "de": return new[] { "german", "english" }; default: return new[] { "english" }; } }
  // Todas as do jogo, pelo nome que a Steam usa por dentro.
  public static Dictionary<string, Feito> Todas(byte[] b) {
    var r = new Dictionary<string, Feito>(); var o = Contas.Binario(b); if (o == null) return r; var raiz = Contas.Sub(o, "stats") != null ? o : o.Values.OfType<Dictionary<string, object>>().FirstOrDefault(x => Contas.Sub(x, "stats") != null); if (raiz == null) return r; var jogo = Texto(raiz, "gamename");
    foreach (var g in Contas.Sub(raiz, "stats")) { var bits = Contas.Sub(g.Value as Dictionary<string, object>, "bits"); if (bits != null) foreach (var x in bits) { var d = Contas.Sub(x.Value as Dictionary<string, object>, "display"); if (d != null) { var ch = Texto(x.Value as Dictionary<string, object>, "name"); r[ch] = new Feito { Chave = ch, Nome = Texto(d, "name"), Des = Texto(d, "desc"), Icone = Texto(d, "icon"), Jogo = jogo }; } } }
    return r;
  }

  // Total de feitas de um jogo, do resumo da conta. -1 = ainda nao esta la.
  public static int[] Conta(string pasta, string id) { try { using (var f = new FileStream(IOPath.Combine(pasta, "achievement_progress.json"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var s = new StreamReader(f)) { var m = Regex.Match(s.ReadToEnd(), "\"appid\":" + id + ",\"unlocked\":(\\d+),\"total\":(\\d+)"); return m.Success ? new[] { int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value) } : new[] { -1, 0 }; } } catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; } }

  // Olha o total 4 vezes por segundo. So a data do arquivo e lida, ate ela mudar.
  public class Olheiro {
    readonly string steam, pasta, id, jogo; readonly Func<int, List<Feito>> qual; int tinha = -2; public DateTime Viu; Dictionary<string, Feito> nomes; DateTime data; readonly HashSet<string> ditas = new HashSet<string>(); // qual: pergunta a Steam; null nos jogos com protecao, em que nem isso e feito
    public string Pasta { get { return pasta; } }
    public Olheiro(string s, string p, string i, string j, Func<int, List<Feito>> q) { steam = s; pasta = p; id = i; jogo = j; qual = q; }
    public List<Feito> Passo() {
      var r = new List<Feito>(); if (id == "" || pasta == null) return r; var a = IOPath.Combine(pasta, "achievement_progress.json"); var d = File.GetLastWriteTimeUtc(a); if (tinha != -2 && d == data) return r;
      if (nomes == null) { var sq = IOPath.Combine(steam, @"appcache\stats\UserGameStatsSchema_" + id + ".bin"); try { if (File.Exists(sq)) nomes = Todas(Contas.Bytes(sq)); } catch (IOException) { } } // lido uma vez, com o jogo abrindo
      Viu = DateTime.Now; var c = Conta(pasta, id); if (c == null) return r; data = d; int antes = tinha; if (c[0] < 0) { if (tinha == -2) tinha = -1; return r; } tinha = c[0]; if (antes == -2 || c[0] <= antes) return r;
      int novas = antes < 0 ? 1 : c[0] - antes; var l = qual == null ? null : qual(c[0]); bool sabe = l != null && l.Count >= c[0]; if (l != null) r = l.Where(x => (DateTime.Now - x.Quando).TotalMinutes < 15 && !ditas.Contains(x.Chave)).OrderByDescending(x => x.Quando).Take(Math.Min(novas, 6)).OrderBy(x => x.Quando).ToList();
      if (r.Count == 0) { if (antes < 0 || sabe) return r; r.Add(new Feito { Chave = "?", Nome = novas == 1 ? "Nova conquista" : novas + " novas conquistas" }); } // chegou de outro PC: nada. Sem saber qual: avisa assim mesmo
      var t = nomes ?? new Dictionary<string, Feito>(); var ls = Conquista.Lista(pasta, id); int n = c[0] - r.Count;
      foreach (var f in r) { if (f.Chave != "?") ditas.Add(f.Chave); Feito e; if (t.TryGetValue(f.Chave, out e)) { f.Icone = e.Icone; if (e.Nome != "") f.Nome = e.Nome; if (e.Des != "") f.Des = e.Des; } f.Id = id; f.Jogo = jogo; f.Tem = Math.Max(1, ++n); f.Total = c[1]; var q = ls.FirstOrDefault(z => z.Nome == f.Nome); if (q != null && q.Quantos > 0) f.Quantos = q.Quantos; } return r;
    }
  }
  static string Arq(string dir, string id) { return IOPath.Combine(IOPath.Combine(dir, "conquistas"), "feitas_" + id + ".tsv"); }
  // --conquistas <jogo> <quantas>: processo curto que le da Steam as conquistas feitas. So com o jogo aberto, para a conta nunca mostrar um jogo que nao esta aberto.
  public static int Guardar(string dir, string id, string quantas) { uint ap; int n; if (!uint.TryParse(id, out ap) || ap == 0 || !int.TryParse(quantas, out n)) return 1; var l = new List<Feito>(); int r = Amigos.Feitas(ap, n, l); if (r != 0) return r; Directory.CreateDirectory(IOPath.Combine(dir, "conquistas")); Motor.Gravar(Arq(dir, id), Encoding.UTF8.GetBytes(string.Join("\n", l.Select(x => string.Join("\t", new[] { x.Chave, x.Quando.Ticks.ToString(), Um(x.Nome), Um(x.Des) })).ToArray()))); return 0; }
  static string Um(string s) { return Regex.Replace(s ?? "", @"\s+", " ").Trim(); }
  public static List<Feito> Perguntar(string dir, string id, int n) { if (!Amigos.SteamAberta || !Amigos.Rodar("--conquistas " + id + " " + n, 7000)) return null; try { return File.ReadAllLines(Arq(dir, id), Encoding.UTF8).Select(x => x.Split('\t')).Where(p => p.Length == 4).Select(p => new Feito { Chave = p[0], Quando = new DateTime(long.Parse(p[1])), Nome = p[2], Des = p[3] }).ToList(); } catch (IOException) { return null; } catch (FormatException) { return null; } }
  // A ultima conquista de verdade da conta, para o exemplo.
  public static Feito Ultima(string steam) {
    var p = Conquista.Pasta(steam); if (p == null) return null; Conquista m = null; string id = ""; try { foreach (var a in Directory.GetFiles(p, "*.json")) { var i = IOPath.GetFileNameWithoutExtension(a); if (!Regex.IsMatch(i, @"^\d+$")) continue; var c = Conquista.Lista(p, i).Where(x => x.Feita).OrderByDescending(x => x.Quando).FirstOrDefault(); if (c != null && (m == null || c.Quando > m.Quando)) { m = c; id = i; } } } catch (IOException) { } if (m == null) return null;
    var n = Conta(p, id) ?? new[] { 0, 0 }; return new Feito { Chave = "ultima", Id = id, Nome = m.Nome, Des = m.Des, Icone = m.Icone, Quantos = m.Quantos, Jogo = Contas.NomeDe(uint.Parse(id)), Tem = Math.Max(0, n[0]), Total = n[1], Quando = m.Quando };
  }
  // Com o jogo recem aberto, as imagens das conquistas que faltam ja ficam no PC: na hora do aviso, nada para baixar.
  public static void Adiantar(string dir, string steam, string id) {
    try { var s = IOPath.Combine(steam, @"appcache\stats\UserGameStatsSchema_" + id + ".bin"); if (!File.Exists(s)) return; var falta = Todas(Contas.Bytes(s)).Values.Select(x => x.Icone).Where(x => !string.IsNullOrEmpty(x) && !File.Exists(IOPath.Combine(IOPath.Combine(dir, "conquistas"), x))).Distinct().Take(300).ToList(); int erros = 0; foreach (var i in falta) { if (Imagem(dir, id, i) == null && ++erros > 4) return; Thread.Sleep(120); } } catch (Exception) { }
  }
  // Imagem da conquista, no endereco publico da Steam. So vao o numero do jogo e o da imagem.
  public static BitmapSource Imagem(string dir, string id, string icone) {
    if (!Regex.IsMatch(id ?? "", @"^\d{1,10}$") || !Regex.IsMatch(icone ?? "", @"^[0-9a-f]{40}\.(jpg|png)$")) return null;
    try {
      var p = IOPath.Combine(dir, "conquistas"); var a = IOPath.Combine(p, icone); if (!File.Exists(a)) { Directory.CreateDirectory(p); ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; var q = (HttpWebRequest)WebRequest.Create("https://cdn.cloudflare.steamstatic.com/steamcommunity/public/images/apps/" + id + "/" + icone); q.Timeout = q.ReadWriteTimeout = 4000; q.AllowAutoRedirect = false; var m = new MemoryStream(); using (var r = q.GetResponse()) using (var s = r.GetResponseStream()) { var b = new byte[32768]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > 2000000) return null; } } File.WriteAllBytes(a, m.ToArray()); }
      var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.DecodePixelWidth = 160; i.UriSource = new Uri(a); i.EndInit(); i.Freeze(); return i;
    } catch (Exception) { return null; } // sem internet: aparece o trofeu
  }

  static byte[] Kv(Action<BinaryWriter> f) { var m = new MemoryStream(); f(new BinaryWriter(m)); return m.ToArray(); }
  static void Nome(BinaryWriter w, byte t, string s) { w.Write(t); w.Write(Encoding.UTF8.GetBytes(s)); w.Write((byte)0); }
  static void Fim(BinaryWriter w, int n) { while (n-- > 0) w.Write((byte)8); }
  public static IEnumerable<string> Testar(string pasta) {
    Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n; var st = IOPath.Combine(pasta, "steam_trofeu"); var p = IOPath.Combine(st, @"appcache\stats"); Directory.CreateDirectory(p);
    File.WriteAllBytes(IOPath.Combine(p, "UserGameStatsSchema_77.bin"), Kv(w => { Nome(w, 0, "77"); Nome(w, 1, "gamename"); w.Write(Encoding.UTF8.GetBytes("Jogo\0")); Nome(w, 0, "stats"); Nome(w, 0, "1"); Nome(w, 0, "bits"); foreach (var i in new[] { "0", "1", "2" }) { Nome(w, 0, i); Nome(w, 1, "name"); w.Write(Encoding.UTF8.GetBytes("ACH" + i + "\0")); Nome(w, 0, "display"); Nome(w, 0, "name"); Nome(w, 1, "english"); w.Write(Encoding.UTF8.GetBytes("Win " + i + "\0")); Nome(w, 1, "brazilian"); w.Write(Encoding.UTF8.GetBytes("Vitória " + i + "\0")); Fim(w, 1); Fim(w, 2); } Fim(w, 5); }));
    var arq = IOPath.Combine(st, "achievement_progress.json"); int seg = 0; Action<int> conta = n => { File.WriteAllText(arq, "[[77,{\"appid\":77,\"unlocked\":" + n + ",\"total\":3}],[7,{\"appid\":7,\"unlocked\":9,\"total\":9}]]"); File.SetLastWriteTimeUtc(arq, DateTime.UtcNow.AddSeconds(seg += 2)); }; var l = new List<Feito>(); int perguntas = 0; Func<int, List<Feito>> qual = n => { perguntas++; return l.Select(x => new Feito { Chave = x.Chave, Quando = x.Quando, Nome = x.Nome }).ToList(); };
    conta(1); l.Add(new Feito { Chave = "ACH0", Quando = DateTime.Now.AddDays(-9) }); var o = new Olheiro(st, st, "77", "Jogo", qual); yield return ok("conquista na tela: as antigas nao avisam", o.Passo().Count == 0 && o.Passo().Count == 0 && perguntas == 0);
    conta(2); l.Add(new Feito { Chave = "ACH1", Quando = DateTime.Now }); var r = o.Passo(); yield return ok("conquista na tela: a nova avisa uma vez, com nome, jogo e total", r.Count == 1 && r[0].Nome == (Idioma.Qual == "pt" ? "Vitória 1" : "Win 1") && r[0].Jogo == "Jogo" && r[0].Tem == 2 && r[0].Total == 3 && !r[0].Tudo && o.Passo().Count == 0);
    conta(3); l.Add(new Feito { Chave = "ACH2", Quando = DateTime.Now.AddDays(-2) }); yield return ok("conquista na tela: a que veio de outro PC nao avisa", o.Passo().Count == 0); var o2 = new Olheiro(st, st, "77", "Jogo", null); conta(2); o2.Passo(); conta(3); r = o2.Passo(); yield return ok("conquista na tela: jogo com protecao avisa sem perguntar qual", r.Count == 1 && r[0].Nome == "Nova conquista" && r[0].Tudo);
    var o3 = new Olheiro(st, st, "88", "Jogo", qual); o3.Passo(); File.WriteAllText(arq, "lixo"); File.SetLastWriteTimeUtc(arq, DateTime.UtcNow.AddSeconds(seg += 2)); yield return ok("conquista na tela: arquivo estragado nao quebra", o3.Passo().Count == 0 && o.Passo().Count == 0 && Imagem(pasta, "77", "../x.jpg") == null && Guardar(pasta, "x", "1") == 1);
    int ruins = 0, lidos = 0; var de = IOPath.Combine(Programa.PastaSteam(), @"appcache\stats"); if (Directory.Exists(de)) foreach (var a in Directory.GetFiles(de, "UserGameStatsSchema_*.bin").Take(60)) { try { foreach (var x in Todas(Contas.Bytes(a)).Values) { lidos++; if (x.Nome == "") ruins++; } } catch (IOException) { } } yield return ok("conquista na tela: le as dos jogos deste PC (" + lidos + ", sem nome " + ruins + ")", ruins * 20 <= lidos);
  }
}

partial class Inicio {
  // Capsula: a imagem chega primeiro, a capsula abre, o texto aparece, um brilho passa e tudo se recolhe. A cor vem da imagem da conquista.
  public class AvisoConquista {
    const double W = 1160, H = 230, ALT = 124, DISCO = 82; static readonly Queue<AvisoConquista> fila = new Queue<AvisoConquista>(); static AvisoConquista atual; public static bool NaTela { get { return atual != null; } }
    public readonly Canvas Tela = new Canvas { Width = W, Height = H }; readonly Border caixa; readonly StackPanel falas, lado; readonly double larg; readonly Ellipse arco, onda; readonly double de, ate; readonly ScaleTransform cresce = new ScaleTransform(1, 1), pulsa = new ScaleTransform(1, 1), abreOnda = new ScaleTransform(1, 1); readonly TranslateTransform desce = new TranslateTransform(), corre = new TranslateTransform(), sobe = new TranslateTransform(); readonly bool ouro, mudo; readonly double topo; readonly List<Ellipse> faiscas = new List<Ellipse>(); Faixa janela;
    static string S(string s, int n) { s = Regex.Replace(s ?? "", @"\s+", " ").Trim(); return s.Length > n ? s.Substring(0, n - 1).TrimEnd() + "…" : s; }
    static readonly Color OURO = Color.FromRgb(244, 204, 112), CINZA = Color.FromRgb(196, 196, 204);
    // A cor mais viva da imagem, clareada para se ler no escuro. Imagem sem cor: branco.
    public static Color Viva(BitmapSource im) {
      if (im == null) return Colors.White; var q = new FormatConvertedBitmap(new TransformedBitmap(im, new ScaleTransform(16.0 / im.PixelWidth, 16.0 / im.PixelHeight)), PixelFormats.Bgra32, null, 0); int w = q.PixelWidth, h = q.PixelHeight; var b = new byte[w * h * 4]; q.CopyPixels(b, w * 4, 0); double r = 0, g = 0, a = 0, p = 0; for (int i = 0; i < b.Length; i += 4) { double mx = Math.Max(b[i], Math.Max(b[i + 1], b[i + 2])), mn = Math.Min(b[i], Math.Min(b[i + 1], b[i + 2])), k = (mx - mn) * (mx - mn) * mx; a += b[i] * k; g += b[i + 1] * k; r += b[i + 2] * k; p += k; }
      if (p / (w * h) < 60000) return Colors.White; double m = Math.Max(r, Math.Max(g, a)); Func<double, byte> c = x => (byte)(255 * (0.3 + 0.7 * x / m)); return Color.FromRgb(c(r), c(g), c(a));
    }
    static SolidColorBrush Tom(Color c, byte a) { return new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B)); }
    public AvisoConquista(Feito f, BitmapSource im, double y, bool som) {
      ouro = f.Rara || f.Tudo; mudo = !som; topo = y; var cor = ouro ? OURO : Viva(im); falas = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(ALT + 8, 0, 0, 4), RenderTransform = sobe };
      var cab = Lado(); cab.Children.Add(Texto(f.Tudo ? "Todas as conquistas" : f.Rara ? "Conquista rara" : "Conquista desbloqueada", 18, FontWeights.SemiBold, cor)); if (!string.IsNullOrEmpty(f.Jogo)) { var n = Texto(S(f.Jogo, 34), 18, FontWeights.Normal, Color.FromRgb(158, 158, 166)); n.Margin = new Thickness(16, 0, 0, 0); cab.Children.Add(n); } falas.Children.Add(cab);
      var t = Texto(S(f.Nome, 60), 32, FontWeights.SemiBold, Colors.White); t.Margin = new Thickness(0, 0, 0, 1); falas.Children.Add(t); if (f.Des != "") falas.Children.Add(Texto(S(f.Des, 110), 18, FontWeights.Normal, CINZA)); foreach (var x in falas.Children.OfType<TextBlock>()) { x.MaxWidth = 640; x.TextTrimming = TextTrimming.CharacterEllipsis; x.HorizontalAlignment = HorizontalAlignment.Left; }
      lado = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 48, 3) }; if (f.Total > 0) lado.Children.Add(Texto(f.Tem + " de " + f.Total, 28, FontWeights.SemiBold, Colors.White)); if (f.Quantos > 0) lado.Children.Add(Texto((f.Quantos < 10 ? f.Quantos.ToString("0.#") : Math.Round(f.Quantos).ToString()) + "% dos jogadores têm", 17, FontWeights.Normal, f.Rara ? cor : CINZA)); foreach (var x in lado.Children.OfType<TextBlock>()) x.HorizontalAlignment = HorizontalAlignment.Right;
      falas.Measure(new Size(W, ALT)); lado.Measure(new Size(W, ALT)); larg = Math.Min(W - 60, Math.Ceiling(falas.DesiredSize.Width + (lado.Children.Count > 0 ? lado.DesiredSize.Width + 56 : 52))); de = f.Total > 0 ? (double)Math.Max(0, f.Tem - 1) / f.Total : 0; ate = f.Total > 0 ? (double)f.Tem / f.Total : 1;
      const double AN = DISCO + 16; var disco = new Grid { Width = ALT, Height = ALT, HorizontalAlignment = HorizontalAlignment.Left, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = pulsa }; disco.Children.Add(new Ellipse { Width = AN, Height = AN, Stroke = Branco(0.16), StrokeThickness = 4 }); arco = new Ellipse { Width = AN, Height = AN, Stroke = new SolidColorBrush(cor), StrokeThickness = 4, StrokeDashCap = PenLineCap.Round, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new RotateTransform(-90) }; disco.Children.Add(arco);
      if (im != null) { var fo = new ImageBrush(im) { Stretch = Stretch.UniformToFill }; RenderOptions.SetBitmapScalingMode(fo, BitmapScalingMode.HighQuality); disco.Children.Add(new Ellipse { Width = DISCO, Height = DISCO, Fill = fo }); } else { var tr = Desenho("Trofeu", 44); Pintar(tr, new SolidColorBrush(cor)); disco.Children.Add(tr); }
      var luz = new RadialGradientBrush { MappingMode = BrushMappingMode.Absolute, Center = new Point(ALT / 2, ALT / 2), GradientOrigin = new Point(ALT / 2, ALT / 2), RadiusX = 420, RadiusY = 230 }; luz.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(cor == Colors.White ? 26 : 84), cor.R, cor.G, cor.B), 0)); luz.GradientStops.Add(new GradientStop(Color.FromArgb(0, cor.R, cor.G, cor.B), 1)); luz.Freeze();
      var br = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) }; br.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0)); br.GradientStops.Add(new GradientStop(Color.FromArgb(44, 255, 255, 255), 0.5)); br.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 1)); br.Freeze(); var tb = new TransformGroup(); tb.Children.Add(new SkewTransform(-22, 0)); tb.Children.Add(corre);
      var g = new Grid { Width = larg, Height = ALT, HorizontalAlignment = HorizontalAlignment.Left }; g.Children.Add(new System.Windows.Shapes.Rectangle { Width = larg, Height = ALT, Fill = luz }); g.Children.Add(new System.Windows.Shapes.Rectangle { Width = 170, Height = ALT, HorizontalAlignment = HorizontalAlignment.Left, Fill = br, RenderTransform = tb }); g.Children.Add(falas); g.Children.Add(lado); g.Children.Add(disco);
      caixa = new Border { Height = ALT, CornerRadius = new CornerRadius(ALT / 2), Background = new SolidColorBrush(Color.FromRgb(15, 15, 19)), RenderTransformOrigin = new Point(0.5, 0.5) }; var dentro = new Grid(); dentro.Children.Add(g); caixa.Child = dentro; dentro.SizeChanged += (s, e) => dentro.Clip = new RectangleGeometry(new Rect(0, 0, e.NewSize.Width, e.NewSize.Height), ALT / 2, ALT / 2); dentro.ClipToBounds = false; var fio = new Border { CornerRadius = new CornerRadius(ALT / 2), BorderThickness = new Thickness(1.5), BorderBrush = cor == Colors.White ? Branco(0.2) : Tom(cor, (byte)(ouro ? 150 : 90)) }; dentro.Children.Add(fio);
      var tg = new TransformGroup(); tg.Children.Add(cresce); tg.Children.Add(desce); caixa.RenderTransform = tg; var meio = new Grid { Width = W, Height = H };
      onda = new Ellipse { Width = ALT, Height = ALT, Stroke = Tom(cor, 200), StrokeThickness = 2.5, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = abreOnda, Opacity = 0 }; meio.Children.Add(onda); if (ouro) for (int i = 0; i < 18; i++) { double d = i % 3 == 0 ? 7 : 4.5; var z = new Ellipse { Width = d, Height = d, Fill = Tom(cor, 255), Opacity = 0, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransform = new TranslateTransform() }; faiscas.Add(z); meio.Children.Add(z); }
      caixa.HorizontalAlignment = HorizontalAlignment.Center; caixa.VerticalAlignment = VerticalAlignment.Center; meio.Children.Add(caixa); Tela.Children.Add(meio); Parado();
    }
    void Arco(double p) { arco.StrokeDashArray = new DoubleCollection { Math.PI * (DISCO + 12) / 4 * Math.Max(0.004, Math.Min(1, p)), 200 }; }
    // Como fica no meio do aviso: usado nas fotos e quando as animacoes estao desligadas.
    void Parado() { caixa.Width = larg; falas.Opacity = lado.Opacity = 1; corre.X = -400; Arco(ate); }
    static double Freia(double p) { p = Math.Max(0, Math.Min(1, p)); return 1 - Math.Pow(1 - p, 4); }
    static double Macio(double p) { p = Math.Max(0, Math.Min(1, p)); return p * p * p * (p * (p * 6 - 15) + 10); }
    public const double DURA = 7.2;
    // Um relogio so para tudo, para as partes nunca se desencontrarem. t em segundos.
    public void Quadro(double t) {
      double fim = Macio((t - DURA + 0.75) / 0.75), entra = Freia(t / 0.5), abre = Macio((t - 0.40) / 0.70) * (1 - Macio((t - DURA + 1.2) / 0.6)), some = 1 - Macio((t - DURA + 1.4) / 0.35); caixa.Opacity = Math.Min(1, t / 0.2) * (1 - fim); desce.Y = -50 * (1 - entra) - 26 * fim; cresce.ScaleX = cresce.ScaleY = 0.66 + 0.34 * entra;
      caixa.Width = ALT + (larg - ALT) * abre; double fala = Macio((t - 0.80) / 0.45); falas.Opacity = fala * some; sobe.Y = 10 * (1 - fala); lado.Opacity = Macio((t - 1.05) / 0.45) * some; Arco(de + (ate - de) * Macio((t - 1.1) / 1.1)); corre.X = -260 + (larg + 420) * Macio((t - 1.15) / 1.3);
      double b = Math.Max(0, Math.Min(1, (t - 2.05) / 0.5)); pulsa.ScaleX = pulsa.ScaleY = 1 + 0.055 * Math.Sin(Math.PI * b); // o anel chegou: um toque
      double o = Freia((t - 0.22) / 0.8); onda.Opacity = t < 0.22 ? 0 : 0.55 * (1 - o); abreOnda.ScaleX = abreOnda.ScaleY = 1 + 0.55 * o;
      for (int i = 0; i < faiscas.Count; i++) { double u = (t - 0.2 - (i % 4) * 0.03) / (0.95 + (i % 5) * 0.12); var z = faiscas[i]; if (u <= 0 || u >= 1) { z.Opacity = 0; continue; } double an = i * Math.PI * 2 / faiscas.Count + 0.3, ds = 46 + (56 + (i * 37 % 50)) * Freia(u); var tr = (TranslateTransform)z.RenderTransform; tr.X = Math.Cos(an) * ds * 1.7; tr.Y = Math.Sin(an) * ds * 0.86 + 16 * u * u; z.Opacity = (1 - u) * 0.95; }
    }
    // Uma de cada vez: varias juntas esperam na fila.
    public void Mostrar() { fila.Enqueue(this); if (atual == null) Proximo(); }
    static void Proximo() { if (fila.Count == 0) { atual = null; return; } atual = fila.Dequeue(); atual.Ir(); }
    void Ir() {
      bool calmo = Calmo; if (!calmo) Quadro(0); janela = new Faixa(Tela, true) { IsHitTestVisible = false }; janela.SourceInitialized += (s, e) => { var h = janela.Alca; Janelas.SetWindowLong(h, -20, Janelas.GetWindowLong(h, -20) | 0x20); }; double k = GetSystemMetrics(1) / 1080.0; int w = (int)(W * k), a = (int)(H * k); janela.Show(); Janelas.SetWindowPos(janela.Alca, new IntPtr(-1), (GetSystemMetrics(0) - w) / 2, (int)((topo - 40) * k), w, a, 0x10 | 0x40);
      if (!mudo) Toque.Tocar(ouro ? "conquistarara" : "conquista"); var rl = System.Diagnostics.Stopwatch.StartNew(); EventHandler passo = null; passo = (s, e) => { double t = rl.Elapsed.TotalSeconds; if (t < DURA) { if (!calmo) Quadro(t); return; } CompositionTarget.Rendering -= passo; janela.Close(); Proximo(); }; CompositionTarget.Rendering += passo;
    }
    public static Feito Exemplo { get { return new Feito { Nome = "Primeira de muitas", Des = "Veja como as suas conquistas vão aparecer.", Tem = 12, Total = 40, Quantos = 48 }; } }
    // O exemplo e a ultima conquista de verdade da conta; sem nenhuma, uma inventada.
    public static void Provar(string dir) { var d = Dispatcher.CurrentDispatcher; ThreadPool.QueueUserWorkItem(_ => { Feito f = null; BitmapSource im = null; try { f = Trofeus.Ultima(Programa.PastaSteam()); if (f != null) im = Trofeus.Imagem(dir, f.Id, f.Icone); } catch (Exception) { f = null; } d.BeginInvoke((Action)(() => { if (!NaTela) new AvisoConquista(f ?? Exemplo, im, 26, true).Mostrar(); })); }); }
  }

  partial class MenuJogo {
    Trofeus.Olheiro olheiro; bool olhando;
    // Fora da linha da tela: ler o arquivo e buscar a imagem nunca segura o jogo.
    void PassoTrofeu() {
      if (id == "" || olhando) return; olhando = true; ThreadPool.QueueUserWorkItem(_ => { try {
        if (olheiro == null) { var st = SteamPasta(); bool prot = Mapa.Protegido(nome, null) || procs.Any(x => Mapa.Protegido(x, null)); olheiro = new Trofeus.Olheiro(st, Conquista.Pasta(st), id, titulo, prot ? (Func<int, List<Feito>>)null : n => Trofeus.Perguntar(dir, id, n)); var fi = new Thread(() => Trofeus.Adiantar(dir, st, id)) { IsBackground = true, Priority = ThreadPriority.Lowest }; fi.Start(); }
        foreach (var f0 in olheiro.Passo()) { var f = f0; if (!Trofeus.Ligado(dir)) continue; var t1 = DateTime.Now; var im = Trofeus.Imagem(dir, id, f.Icone); try { File.AppendAllText(IOPath.Combine(IOPath.Combine(dir, "conquistas"), "tempos.txt"), string.Format("{0:dd/MM HH:mm:ss} jogo {1}: arquivo da Steam {2:HH:mm:ss.fff}, percebi em {3:0} ms, nome em {4:0} ms, imagem em {5:0} ms\r\n", DateTime.Now, id, File.GetLastWriteTime(IOPath.Combine(olheiro.Pasta, "achievement_progress.json")), (olheiro.Viu - File.GetLastWriteTime(IOPath.Combine(olheiro.Pasta, "achievement_progress.json"))).TotalMilliseconds, (t1 - olheiro.Viu).TotalMilliseconds, (DateTime.Now - t1).TotalMilliseconds)); } catch (Exception) { } rel.Dispatcher.BeginInvoke((Action)(() => PorTrofeu(f, im))); }
      } catch (Exception) { } finally { olhando = false; } });
    }
    void PorTrofeu(Feito f, BitmapSource im) { if (!aberto && TelaExclusiva()) { Toque.Tocar(f.Rara || f.Tudo ? "conquistarara" : "conquista"); return; } new AvisoConquista(f, im, aberto ? 150 : fRecado != null ? 122 : 26, true).Mostrar(); } // tela cheia exclusiva: so o som, para nao minimizar o jogo
  }
}
