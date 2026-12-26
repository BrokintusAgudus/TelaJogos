// Aviso de conquista no alto da tela, no centro. A Steam anota cada conquista num arquivo deste PC; o aviso dela continua no canto, e este nao o cobre.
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

class Feito { public string Chave, Nome = "", Des = "", Icone = "", Jogo = ""; public int Tem, Total; public double Quantos = -1; public DateTime Quando; public bool Rara { get { return Quantos >= 0 && Quantos < 10; } } }

static class Trofeus {
  public static bool Ligado(string dir) { try { var a = IOPath.Combine(dir, "conquistas.txt"); return !File.Exists(a) || File.ReadAllText(a).Trim() != "nao"; } catch (IOException) { return true; } }
  static string Achar(string steam, string id) { try { var p = IOPath.Combine(steam, @"appcache\stats"); return !Directory.Exists(p) ? null : Directory.GetFiles(p, "UserGameStats_*_" + id + ".bin").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault(); } catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; } }
  static string Texto(Dictionary<string, object> d, string k) {
    object o; if (d == null || !d.TryGetValue(k, out o)) return ""; var s = o as string; if (s != null) return s; var v = o as Dictionary<string, object>; if (v == null) return "";
    foreach (var l in Linguas()) if (v.TryGetValue(l, out o) && !string.IsNullOrWhiteSpace(o as string)) return ((string)o).Trim(); return "";
  }
  static string[] Linguas() { switch (Idioma.Qual) { case "pt": return new[] { "brazilian", "portuguese", "english" }; case "es": return new[] { "latam", "spanish", "english" }; case "fr": return new[] { "french", "english" }; case "de": return new[] { "german", "english" }; default: return new[] { "english" }; } }
  // As ja ganhas: chave "grupo/numero" -> quando.
  public static Dictionary<string, DateTime> Ganhas(byte[] b) {
    var r = new Dictionary<string, DateTime>(); var o = Contas.Binario(b); if (o == null) return r; o = Contas.Sub(o, "cache") ?? o;
    foreach (var g in o) { var t = Contas.Sub(g.Value as Dictionary<string, object>, "AchievementTimes"); if (t != null) foreach (var x in t) if (x.Value is uint && (uint)x.Value > 0) r[g.Key + "/" + x.Key] = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds((uint)x.Value).ToLocalTime(); }
    return r;
  }
  public static Dictionary<string, Feito> Todas(byte[] b) {
    var r = new Dictionary<string, Feito>(); var o = Contas.Binario(b); if (o == null) return r; var raiz = Contas.Sub(o, "stats") != null ? o : o.Values.OfType<Dictionary<string, object>>().FirstOrDefault(x => Contas.Sub(x, "stats") != null); if (raiz == null) return r; var jogo = Texto(raiz, "gamename");
    foreach (var g in Contas.Sub(raiz, "stats")) { var bits = Contas.Sub(g.Value as Dictionary<string, object>, "bits"); if (bits != null) foreach (var x in bits) { var d = Contas.Sub(x.Value as Dictionary<string, object>, "display"); if (d != null) r[g.Key + "/" + x.Key] = new Feito { Chave = g.Key + "/" + x.Key, Nome = Texto(d, "name"), Des = Texto(d, "desc"), Icone = Texto(d, "icon"), Jogo = jogo }; } }
    return r;
  }

  // Olha um jogo uma vez por segundo. So a data do arquivo e lida, ate ela mudar.
  public class Olheiro {
    readonly string steam, id; readonly DateTime comeco = DateTime.Now; HashSet<string> tinha; DateTime data; readonly HashSet<string> ditas = new HashSet<string>();
    public Olheiro(string s, string i) { steam = s; id = i; }
    public List<Feito> Passo() {
      var r = new List<Feito>(); if (id == "") return r; var a = Achar(steam, id); if (a == null) return r;
      try {
        var q = File.GetLastWriteTimeUtc(a); if (tinha != null && q == data) return r; var g = Ganhas(Contas.Bytes(a)); data = q; if (tinha == null) { tinha = new HashSet<string>(g.Keys.Where(k => g[k] < comeco)); if (tinha.Count == g.Count) return r; }
        var novas = g.Where(x => !tinha.Contains(x.Key)).OrderBy(x => x.Value).ToList(); foreach (var x in novas) tinha.Add(x.Key); novas = novas.Where(x => (DateTime.Now - x.Value).TotalMinutes < 15).ToList(); if (novas.Count == 0) return r; // conquistas de outro PC chegando agora nao viram aviso
        var s = IOPath.Combine(steam, @"appcache\stats\UserGameStatsSchema_" + id + ".bin"); var t = File.Exists(s) ? Todas(Contas.Bytes(s)) : new Dictionary<string, Feito>(); var raras = Conquista.Lista(Conquista.Pasta(steam), id); int n = g.Count - novas.Count;
        foreach (var x in novas) { Feito f; n++; if (!t.TryGetValue(x.Key, out f) || f.Nome == "" || !ditas.Add(x.Key)) continue; f.Quando = x.Value; f.Tem = n; f.Total = Math.Max(t.Count, n); var c = raras.FirstOrDefault(z => z.Nome == f.Nome); if (c != null && c.Quantos > 0) f.Quantos = c.Quantos; r.Add(f); }
      } catch (IOException) { data = DateTime.MinValue; } catch (UnauthorizedAccessException) { } // a Steam esta gravando: tenta de novo no proximo segundo
      return r;
    }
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
  static byte[] ArqGanhas(params KeyValuePair<string, DateTime>[] l) { return Kv(w => { Nome(w, 0, "cache"); Nome(w, 0, "1"); Nome(w, 0, "AchievementTimes"); foreach (var x in l) { Nome(w, 2, x.Key); w.Write((uint)(x.Value.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds); } Fim(w, 4); }); }
  public static IEnumerable<string> Testar(string pasta) {
    Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n; var st = IOPath.Combine(pasta, "steam_trofeu"); var p = IOPath.Combine(st, @"appcache\stats"); Directory.CreateDirectory(p); foreach (var f in Directory.GetFiles(p)) File.Delete(f); Func<string, DateTime, KeyValuePair<string, DateTime>> k = (a, b) => new KeyValuePair<string, DateTime>(a, b);
    File.WriteAllBytes(IOPath.Combine(p, "UserGameStatsSchema_77.bin"), Kv(w => { Nome(w, 0, "77"); Nome(w, 1, "gamename"); w.Write(Encoding.UTF8.GetBytes("Jogo\0")); Nome(w, 0, "stats"); Nome(w, 0, "1"); Nome(w, 0, "bits"); foreach (var i in new[] { "0", "1", "2" }) { Nome(w, 0, i); Nome(w, 0, "display"); Nome(w, 0, "name"); Nome(w, 1, "english"); w.Write(Encoding.UTF8.GetBytes("Win " + i + "\0")); Nome(w, 1, "brazilian"); w.Write(Encoding.UTF8.GetBytes("Vitória " + i + "\0")); Fim(w, 1); Fim(w, 2); } Fim(w, 5); }));
    var arq = IOPath.Combine(p, "UserGameStats_9_77.bin"); var velha = DateTime.Now.AddDays(-9); File.WriteAllBytes(arq, ArqGanhas(k("0", velha))); var o = new Olheiro(st, "77"); yield return ok("conquista na tela: as antigas nao avisam", o.Passo().Count == 0 && o.Passo().Count == 0);
    File.WriteAllBytes(arq, ArqGanhas(k("0", velha), k("1", DateTime.Now))); File.SetLastWriteTimeUtc(arq, DateTime.UtcNow.AddSeconds(2)); var l = o.Passo(); yield return ok("conquista na tela: a nova avisa uma vez, com nome e total", l.Count == 1 && l[0].Nome == (Idioma.Qual == "pt" ? "Vitória 1" : "Win 1") && l[0].Tem == 2 && l[0].Total == 3 && o.Passo().Count == 0);
    File.WriteAllBytes(arq, ArqGanhas(k("0", velha), k("1", DateTime.Now), k("2", velha))); File.SetLastWriteTimeUtc(arq, DateTime.UtcNow.AddSeconds(4)); yield return ok("conquista na tela: a que veio de outro PC nao avisa", o.Passo().Count == 0); File.WriteAllText(arq, "lixo"); File.SetLastWriteTimeUtc(arq, DateTime.UtcNow.AddSeconds(6)); yield return ok("conquista na tela: arquivo estragado nao quebra", o.Passo().Count == 0 && Imagem(pasta, "77", "../x.jpg") == null);
    int ruins = 0, lidos = 0; var de = IOPath.Combine(Programa.PastaSteam(), @"appcache\stats"); if (Directory.Exists(de)) foreach (var a in Directory.GetFiles(de, "UserGameStatsSchema_*.bin").Take(60)) { try { foreach (var x in Todas(Contas.Bytes(a)).Values) { lidos++; if (x.Nome == "") ruins++; } } catch (IOException) { } } yield return ok("conquista na tela: le as dos jogos deste PC (" + lidos + ", sem nome " + ruins + ")", ruins * 20 <= lidos);
  }
}

partial class Inicio {
  // Capsula de vidro: a imagem chega primeiro, a capsula abre, o texto aparece e tudo se recolhe.
  public class AvisoConquista {
    const double W = 900, H = 150, ALT = 104; static readonly Queue<AvisoConquista> fila = new Queue<AvisoConquista>(); static AvisoConquista atual; public static bool NaTela { get { return atual != null; } }
    public readonly Canvas Tela = new Canvas { Width = W, Height = H }; readonly Border caixa; readonly StackPanel falas; readonly double larg; readonly Ellipse arco; readonly double de, ate; readonly ScaleTransform cresce = new ScaleTransform(1, 1); readonly TranslateTransform desce = new TranslateTransform(); readonly bool rara, mudo; readonly double topo; Faixa janela;
    static string S(string s, int n) { s = Regex.Replace(s ?? "", @"\s+", " ").Trim(); return s.Length > n ? s.Substring(0, n - 1).TrimEnd() + "…" : s; }
    public AvisoConquista(Feito f, BitmapSource im, double y, bool som) {
      rara = f.Rara; mudo = !som; topo = y; var cor = rara ? Color.FromRgb(240, 200, 108) : Colors.White; falas = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(ALT + 6, 0, 44, 3) };
      var cab = Lado(); var a = Texto(rara ? "Conquista rara" : "Conquista desbloqueada", 18, FontWeights.SemiBold, rara ? cor : Color.FromRgb(196, 196, 204)); cab.Children.Add(a); if (f.Total > 0) { var n = Texto(f.Tem + " de " + f.Total, 18, FontWeights.Normal, Color.FromRgb(150, 150, 158)); n.Margin = new Thickness(16, 0, 0, 0); cab.Children.Add(n); } falas.Children.Add(cab);
      var t = Texto(S(f.Nome, 48), 28, FontWeights.SemiBold, Colors.White); t.TextTrimming = TextTrimming.CharacterEllipsis; t.MaxWidth = 620; t.Margin = new Thickness(0, 1, 0, 0); falas.Children.Add(t); if (f.Des != "") { var d = Texto(S(f.Des, 90), 18, FontWeights.Normal, Color.FromRgb(196, 196, 204)); d.TextTrimming = TextTrimming.CharacterEllipsis; d.MaxWidth = 620; falas.Children.Add(d); }
      foreach (FrameworkElement x in falas.Children) x.HorizontalAlignment = HorizontalAlignment.Left; falas.Measure(new Size(W, ALT)); larg = Math.Min(W - 20, Math.Max(380, Math.Ceiling(falas.DesiredSize.Width))); de = f.Total > 0 ? (double)Math.Max(0, f.Tem - 1) / f.Total : 0; ate = f.Total > 0 ? (double)f.Tem / f.Total : 1;
      var disco = new Grid { Width = ALT, Height = ALT, HorizontalAlignment = HorizontalAlignment.Left }; disco.Children.Add(new Ellipse { Width = 82, Height = 82, Stroke = Branco(0.16), StrokeThickness = 3 }); arco = new Ellipse { Width = 82, Height = 82, Stroke = new SolidColorBrush(cor), StrokeThickness = 3, StrokeDashCap = PenLineCap.Round, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new RotateTransform(-90) }; disco.Children.Add(arco);
      if (im != null) disco.Children.Add(new Ellipse { Width = 68, Height = 68, Fill = new ImageBrush(im) { Stretch = Stretch.UniformToFill } }); else { var tr = Desenho("Trofeu", 38); Pintar(tr, new SolidColorBrush(cor)); disco.Children.Add(tr); }
      var g = new Grid { Width = larg, Height = ALT, HorizontalAlignment = HorizontalAlignment.Left }; g.Children.Add(falas); g.Children.Add(disco); caixa = new Border { Height = ALT, CornerRadius = new CornerRadius(ALT / 2), Background = new SolidColorBrush(Color.FromArgb(240, 14, 14, 18)), BorderBrush = rara ? new SolidColorBrush(Color.FromArgb(120, cor.R, cor.G, cor.B)) : Branco(0.18), BorderThickness = new Thickness(1.5), ClipToBounds = true, Child = g, RenderTransformOrigin = new Point(0.5, 0.5) }; var tg = new TransformGroup(); tg.Children.Add(cresce); tg.Children.Add(desce); caixa.RenderTransform = tg;
      var meio = new Grid { Width = W, Height = H }; caixa.HorizontalAlignment = HorizontalAlignment.Center; caixa.VerticalAlignment = VerticalAlignment.Center; meio.Children.Add(caixa); Tela.Children.Add(meio); Parado();
    }
    void Arco(double p) { arco.StrokeDashArray = new DoubleCollection { Math.PI * 79 / 3 * Math.Max(0.004, Math.Min(1, p)), 200 }; }
    // Como fica no meio do aviso: usado nas fotos e quando as animacoes estao desligadas.
    void Parado() { caixa.Width = larg; falas.Opacity = 1; Arco(ate); }
    static double Freia(double p) { p = Math.Max(0, Math.Min(1, p)); return 1 - Math.Pow(1 - p, 4); }
    static double Macio(double p) { p = Math.Max(0, Math.Min(1, p)); return p * p * p * (p * (p * 6 - 15) + 10); }
    public const double DURA = 6.4;
    // Um relogio so para tudo, para as partes nunca se desencontrarem. t em segundos.
    public void Quadro(double t) {
      double fim = Macio((t - DURA + 0.75) / 0.75), entra = Freia(t / 0.5), abre = Macio((t - 0.34) / 0.62) * (1 - Macio((t - DURA + 1.15) / 0.55)); caixa.Opacity = Math.Min(1, t / 0.22) * (1 - fim); desce.Y = -46 * (1 - entra) - 26 * fim; cresce.ScaleX = cresce.ScaleY = 0.72 + 0.28 * entra;
      caixa.Width = ALT + (larg - ALT) * abre; falas.Opacity = Macio((t - 0.72) / 0.4) * (1 - Macio((t - DURA + 1.3) / 0.3)); Arco(de + (ate - de) * Macio((t - 1.0) / 1.1));
    }
    // Uma de cada vez: varias juntas esperam na fila.
    public void Mostrar() { fila.Enqueue(this); if (atual == null) Proximo(); }
    static void Proximo() { if (fila.Count == 0) { atual = null; return; } atual = fila.Dequeue(); atual.Ir(); }
    void Ir() {
      bool calmo = Calmo; if (!calmo) Quadro(0); janela = new Faixa(Tela, true) { IsHitTestVisible = false }; janela.SourceInitialized += (s, e) => { var h = janela.Alca; Janelas.SetWindowLong(h, -20, Janelas.GetWindowLong(h, -20) | 0x20); }; double k = GetSystemMetrics(1) / 1080.0; int w = (int)(W * k), a = (int)(H * k); janela.Show(); Janelas.SetWindowPos(janela.Alca, new IntPtr(-1), (GetSystemMetrics(0) - w) / 2, (int)(topo * k), w, a, 0x10 | 0x40);
      if (!mudo) Toque.Tocar(rara ? "conquistarara" : "conquista"); var rl = System.Diagnostics.Stopwatch.StartNew(); EventHandler passo = null; passo = (s, e) => { double t = rl.Elapsed.TotalSeconds; if (t < DURA) { if (!calmo) Quadro(t); return; } CompositionTarget.Rendering -= passo; janela.Close(); Proximo(); }; CompositionTarget.Rendering += passo;
    }
    public static Feito Exemplo { get { return new Feito { Nome = "Primeira de muitas", Des = "Veja como as suas conquistas vão aparecer.", Tem = 12, Total = 40 }; } }
  }

  partial class MenuJogo {
    Trofeus.Olheiro olheiro; bool olhando;
    // Fora da linha da tela: ler o arquivo e buscar a imagem nunca segura o jogo.
    void PassoTrofeu() {
      if (id == "" || olhando) return; olhando = true; ThreadPool.QueueUserWorkItem(_ => { try {
        if (olheiro == null) olheiro = new Trofeus.Olheiro(SteamPasta(), id); foreach (var f0 in olheiro.Passo()) { var f = f0; if (!Trofeus.Ligado(dir)) continue; var im = Trofeus.Imagem(dir, id, f.Icone); rel.Dispatcher.BeginInvoke((Action)(() => PorTrofeu(f, im))); }
      } catch (Exception) { } finally { olhando = false; } });
    }
    void PorTrofeu(Feito f, BitmapSource im) { if (!aberto && TelaExclusiva()) { Toque.Tocar(f.Rara ? "conquistarara" : "conquista"); return; } new AvisoConquista(f, im, aberto ? 150 : fRecado != null ? 122 : 26, true).Mostrar(); } // tela cheia exclusiva: so o som, para nao minimizar o jogo
  }
}
