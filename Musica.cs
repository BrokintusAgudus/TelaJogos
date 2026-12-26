// A musica que esta tocando no PC, em qualquer programa: quem informa e o proprio Windows. Nada sai do computador.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;
using IOPath = System.IO.Path;
using Point = System.Windows.Point; using Size = System.Windows.Size; using Rect = System.Windows.Rect;

class Musica {
  public string Titulo = "", Artista = "", App = ""; public bool Toca; public double Pos, Fim; public DateTime Lida; public BitmapSource Capa;
  // Quanto ja tocou, de 0 a 1. Entre uma leitura e outra, o relogio completa.
  public double Parte(DateTime agora) { return Fim <= 0 ? 0 : Math.Max(0, Math.Min(1, (Pos + (Toca ? (agora - Lida).TotalSeconds : 0)) / Fim)); }
  public static string Programa(string id) {
    id = id ?? ""; var m = id.ToLowerInvariant(); if (m.Contains("spotify")) return "Spotify"; if (m.Contains("msedge")) return "Edge"; if (m.Contains("chrome")) return "Chrome"; if (m.Contains("opera")) return "Opera"; if (m.Contains("brave")) return "Brave"; if (m.Contains("firefox") || m == "308046b0af4a39cb") return "Firefox"; if (m.Contains("zunemusic")) return "Media Player"; if (m.Contains("discord")) return "Discord"; if (m.Contains("stremio")) return "Stremio";
    var n = id.Contains("!") ? id.Substring(id.IndexOf('!') + 1) : id; return n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? n.Substring(0, n.Length - 4) : n;
  }
  // Com mais de um programa: o que esta tocando ganha; no empate, o Spotify.
  public static int Escolher(IList<string> ids, IList<bool> toca) { int m = -1, melhor = -1; for (int i = 0; i < ids.Count; i++) { int v = (toca[i] ? 2 : 0) + (Programa(ids[i]) == "Spotify" ? 1 : 0); if (v > melhor) { melhor = v; m = i; } } return m; }
  public static string Spotify() { var a = IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Spotify\Spotify.exe"); if (File.Exists(a)) return a; try { var p = IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages"); return Directory.Exists(p) && Directory.GetDirectories(p, "SpotifyAB.SpotifyMusic_*").Length > 0 ? @"shell:AppsFolder\SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify" : null; } catch (Exception) { return null; } }
  public static IEnumerable<string> Testar() {
    Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n; var t = DateTime.Now;
    yield return r("musica: o que toca ganha; no empate, o Spotify", Escolher(new[] { "Spotify.exe", "MSEdge" }, new[] { false, true }) == 1 && Escolher(new[] { "MSEdge", "Spotify.exe" }, new[] { true, true }) == 1 && Escolher(new string[0], new bool[0]) == -1);
    yield return r("musica: nome do programa", Programa("SpotifyAB.SpotifyMusic_x!Spotify") == "Spotify" && Programa("MSEdge") == "Edge" && Programa("vlc.exe") == "vlc"); var m = new Musica { Pos = 30, Fim = 100, Lida = t, Toca = true }; yield return r("musica: a barra anda so tocando", Math.Abs(m.Parte(t.AddSeconds(20)) - 0.5) < 0.001 && m.Parte(t.AddHours(1)) == 1 && new Musica { Pos = 30, Fim = 100, Lida = t }.Parte(t.AddSeconds(20)) == 0.3);
  }
}

// Le uma vez por segundo, fora da linha da tela. PC sem esse recurso so fica sem o quadro.
static class Tocador {
  public static volatile Musica Agora; public static volatile int Vez; public static volatile bool Parado; static volatile bool fim; static Thread fio; static readonly AutoResetEvent ja = new AutoResetEvent(false); static volatile string ordem; static string capaDe; static BitmapSource capa; static int semCapa;
  public static void Ligar() { if (fio != null) return; fio = new Thread(Rodar) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; fio.SetApartmentState(ApartmentState.MTA); fio.Start(); }
  // Abriu um jogo: o que estiver tocando no PC pausa. Devolve os programas que pararam.
  public static void PausarTudo(Action<string> fim) { ThreadPool.QueueUserWorkItem(_ => { try { var n = Pausar(); if (n != "" && fim != null) fim(n); } catch (Exception) { } }); }
  [MethodImpl(MethodImplOptions.NoInlining)] static string Pausar() { var g = Espera(GlobalSystemMediaTransportControlsSessionManager.RequestAsync()); if (g == null) return ""; var n = new List<string>(); foreach (var s in g.GetSessions()) if (s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing && Espera(s.TryPauseAsync())) n.Add(Musica.Programa(s.SourceAppUserModelId)); return string.Join(", ", n.ToArray()); }
  static string ArqPausa(string dir) { return IOPath.Combine(Mapa.Teste ?? dir, "pausar_musica.txt"); }
  public static bool PausaNoJogo(string dir) { try { return !File.Exists(ArqPausa(dir)) || File.ReadAllText(ArqPausa(dir)).Trim() != "nao"; } catch (IOException) { return true; } }
  public static void PorPausa(string dir, bool v) { try { File.WriteAllText(ArqPausa(dir), v ? "sim" : "nao"); } catch (IOException) { } }
  public static void Desligar() { fim = true; ja.Set(); }
  public static void Mandar(string o) { ordem = o; ja.Set(); }
  static void Rodar() {
    try { while (!fim) { if (!Parado || ordem != null) { try { Passo(); } catch (System.Runtime.InteropServices.COMException) { } catch (InvalidOperationException) { } } ja.WaitOne(1000); } } catch (Exception) { Agora = null; } // Windows antigo: sem leitura de musica
  }
  static R Espera<R>(IAsyncOperation<R> o) { for (int i = 0; i < 300 && o.Status == AsyncStatus.Started; i++) Thread.Sleep(5); return o.Status == AsyncStatus.Completed ? o.GetResults() : default(R); }
  [MethodImpl(MethodImplOptions.NoInlining)] static void Passo() {
    var g = Espera(GlobalSystemMediaTransportControlsSessionManager.RequestAsync()); if (g == null) return; var l = g.GetSessions().ToList(); int i = Musica.Escolher(l.Select(x => x.SourceAppUserModelId).ToList(), l.Select(x => x.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing).ToList());
    if (i < 0) { ordem = null; if (Agora != null) { Agora = null; Vez++; } return; } var s = l[i]; var o = ordem; if (o != null) { ordem = null; Espera(o == "proxima" ? s.TrySkipNextAsync() : o == "anterior" ? s.TrySkipPreviousAsync() : s.TryTogglePlayPauseAsync()); Thread.Sleep(o == "pausar" ? 120 : 450); }
    var p = Espera(s.TryGetMediaPropertiesAsync()); if (p == null) return; var t = s.GetTimelineProperties(); var m = new Musica { Titulo = p.Title ?? "", Artista = p.Artist ?? "", App = Musica.Programa(s.SourceAppUserModelId), Toca = s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing, Fim = t.EndTime.TotalSeconds, Pos = t.Position.TotalSeconds, Lida = DateTime.Now };
    if (m.Toca && t.LastUpdatedTime.Year > 2000) m.Pos += Math.Max(0, (DateTimeOffset.Now - t.LastUpdatedTime).TotalSeconds); if (m.Titulo == "") m.Titulo = m.App;
    var k = m.Titulo + "|" + m.Artista + "|" + m.App; if (capaDe != k) { capaDe = k; capa = null; semCapa = 0; } if (capa == null && semCapa < 6) { semCapa++; capa = Capa(p.Thumbnail); } m.Capa = capa; // a capa as vezes chega depois do nome
    var a = Agora; Agora = m; if (a == null || a.Titulo != m.Titulo || a.Artista != m.Artista || a.Toca != m.Toca || a.Capa != m.Capa) Vez++;
  }
  static BitmapSource Capa(IRandomAccessStreamReference r) {
    if (r == null) return null; try { var s = Espera(r.OpenReadAsync()); if (s == null || s.Size == 0 || s.Size > 8000000) return null; var d = new DataReader(s.GetInputStreamAt(0)); var c = d.LoadAsync((uint)s.Size); for (int i = 0; i < 300 && c.Status == AsyncStatus.Started; i++) Thread.Sleep(5); if (c.Status != AsyncStatus.Completed) return null; var b = new byte[c.GetResults()]; d.ReadBytes(b);
      var im = new BitmapImage(); im.BeginInit(); im.CacheOption = BitmapCacheOption.OnLoad; im.DecodePixelHeight = 360; im.StreamSource = new MemoryStream(b); im.EndInit(); im.Freeze(); return im; } catch (Exception) { return null; }
  }
}

partial class Inicio {
  Alvo tocaAlvo; Image tocaCapa; Border tocaMoldura; ScaleTransform tocaBarra; int tocaVez = -1; bool tocaTem; const double LTOCA = 380, ATOCA = 84;
  // O quadro da musica, no canto direito, na altura dos botoes do jogo.
  void PorMusica(double fimX) {
    var m = Tocador.Agora; tocaVez = Tocador.Vez; tocaAlvo = null; var sp = Musica.Spotify(); tocaTem = m != null; if (m == null && sp == null) return;
    var a = new Alvo { Nome = "musica", Des = m == null || m.App == "Spotify" ? "Spotify" : "Som", F = () => { if (Tocador.Agora != null) VerMusica(0); else AbrirSpotify(); } }; a.I = Desenho(a.Des, 24); a.I.Margin = new Thickness(12, 0, 20, 0); a.I.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(a.I, Dock.Right);
    a.T = Texto("", 20, FontWeights.SemiBold, Colors.White); a.T.TextTrimming = TextTrimming.CharacterEllipsis; a.N = Texto("", 17, FontWeights.Normal, Colors.White); a.N.TextTrimming = TextTrimming.CharacterEllipsis;
    tocaCapa = new Image { Stretch = Stretch.UniformToFill }; tocaMoldura = new Border { Width = 60, Height = 60, CornerRadius = new CornerRadius(9), Margin = new Thickness(11, 0, 16, 0), Clip = new RectangleGeometry(new Rect(0, 0, 60, 60), 9, 9), Child = tocaCapa, Background = B(30, 128) };
    tocaBarra = new ScaleTransform(0, 1); var tr = new Grid { Height = 3, Margin = new Thickness(0, 7, 0, 0) }; tr.Children.Add(new Rectangle { Fill = new SolidColorBrush(Color.FromArgb(70, 150, 150, 158)), RadiusX = 1.5, RadiusY = 1.5 }); tr.Children.Add(new Rectangle { Fill = new SolidColorBrush(Color.FromRgb(150, 150, 158)), RadiusX = 1.5, RadiusY = 1.5, RenderTransform = tocaBarra }); if (m == null) tr.Visibility = Visibility.Collapsed;
    var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; p.Children.Add(a.T); p.Children.Add(a.N); p.Children.Add(tr); var g = new DockPanel(); DockPanel.SetDock(tocaMoldura, Dock.Left); g.Children.Add(tocaMoldura); g.Children.Add(a.I); g.Children.Add(p);
    a.B = new Border { Width = LTOCA, Height = ATOCA, CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(1), Child = g }; double x = 1920 - 2 * X0 - LTOCA; Por(a.B, x, fimX > x - 20 ? 56 - ATOCA - 76 : 56 - ATOCA); telaAcoes.Children.Add(a.B); Clicar(a, acoes); tocaAlvo = a; EscreverMusica();
  }
  void EscreverMusica() {
    var a = tocaAlvo; if (a == null) return; var m = Tocador.Agora; if (m == null) { a.T.Text = "Spotify"; a.N.Text = "Abrir para ouvir"; tocaMoldura.Visibility = Visibility.Collapsed; a.T.Margin = a.N.Margin = new Thickness(24, 0, 0, 0); return; }
    a.T.Text = m.Titulo; a.N.Text = m.Toca ? (m.Artista != "" ? m.Artista : m.App) : "Pausado"; tocaCapa.Source = m.Capa; tocaMoldura.Visibility = m.Capa != null ? Visibility.Visible : Visibility.Collapsed; a.T.Margin = a.N.Margin = new Thickness(m.Capa != null ? 0 : 24, 0, 0, 0); tocaBarra.ScaleX = m.Parte(DateTime.Now);
  }
  // Chamado varias vezes por segundo pela tela: so mexe quando algo mudou.
  void OlharMusica() {
    if (modo == "musica" && Tocador.Vez != tocaVez) { if (Tocador.Agora == null) { Fechar(); MontarAcoes(); } else { tocaVez = Tocador.Vez; VerMusica(opcao); EscreverMusica(); } return; }
    if (modo != "") return; if (Tocador.Vez != tocaVez) { if (tocaTem != (Tocador.Agora != null) || tocaAlvo == null) MontarAcoes(); else { tocaVez = Tocador.Vez; EscreverMusica(); } } else if (tocaAlvo != null && Tocador.Agora != null) tocaBarra.ScaleX = Tocador.Agora.Parte(DateTime.Now);
  }
  void VerMusica(int qual) {
    var m = Tocador.Agora; if (m == null) return; if (modo != "musica") Toque.Tocar("abrir"); Painel("musica", null, null); var c = new DockPanel { Margin = new Thickness(0, 0, 0, 28) };
    if (m.Capa != null) { var b = new Border { Width = 150, Height = 150, Margin = new Thickness(0, 0, 28, 0), Clip = new RectangleGeometry(new Rect(0, 0, 150, 150), 14, 14), Child = new Image { Source = m.Capa, Stretch = Stretch.UniformToFill } }; c.Children.Add(b); }
    var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; var t = Texto(m.Titulo, 32, FontWeights.SemiBold, Colors.White); t.TextWrapping = TextWrapping.Wrap; t.MaxHeight = 88; t.TextTrimming = TextTrimming.CharacterEllipsis; p.Children.Add(t); if (m.Artista != "") { var r = Texto(m.Artista, 22, FontWeights.Normal, CLARO); r.TextTrimming = TextTrimming.CharacterEllipsis; p.Children.Add(r); } p.Children.Add(Texto(m.App, 18, FontWeights.Normal, CLARO)); c.Children.Add(p); painel.Children.Add(c);
    Por(m.Toca ? "Pausar" : "Tocar", () => Tocador.Mandar("pausar"), m.Toca ? "Pausa" : "Jogar"); Por("Próxima", () => Tocador.Mandar("proxima"), "Proxima"); Por("Anterior", () => Tocador.Mandar("anterior"), "Anterior"); if (Musica.Spotify() != null) Por("Abrir o Spotify", () => { Fechar(); AbrirSpotify(); }, "Spotify"); PeDoPainel(); opcao = Math.Min(qual, opcoes.Count - 1); Marcar();
  }
  void AbrirSpotify() { daCasa = true; AbrirPrograma("Spotify", Musica.Spotify(), "Spotify"); }
}
