// A musica que esta tocando no PC, em qualquer programa: quem informa e o proprio Windows. Nada sai do
// computador.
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
using Point = System.Windows.Point;
using Size = System.Windows.Size;
using Rect = System.Windows.Rect;

class Musica
{
    public string Titulo = "", Artista = "", App = "";
    public bool Toca, PodeAleatorio, PodeRepetir, Aleatorio;
    public int Repete;
    public double Pos, Fim;
    public DateTime Lida;
    public BitmapSource Capa;
    // Quanto ja tocou, de 0 a 1. Entre uma leitura e outra, o relogio completa.
    public double Parte(DateTime agora)
    {
        return Fim <= 0 ? 0
                        : Math.Max(0, Math.Min(1, (Pos + (Toca ? (agora - Lida).TotalSeconds : 0)) / Fim));
    }
    public static string Programa(string id)
    {
        id = id ?? "";
        var m = id.ToLowerInvariant();
        if (m.Contains("spotify"))
            return "Spotify";
        if (m.Contains("msedge"))
            return "Edge";
        if (m.Contains("chrome"))
            return "Chrome";
        if (m.Contains("opera"))
            return "Opera";
        if (m.Contains("brave"))
            return "Brave";
        if (m.Contains("firefox") || m == "308046b0af4a39cb")
            return "Firefox";
        if (m.Contains("zunemusic"))
            return "Media Player";
        if (m.Contains("discord"))
            return "Discord";
        if (m.Contains("stremio"))
            return "Stremio";
        var n = id.Contains("!") ? id.Substring(id.IndexOf('!') + 1) : id;
        return n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? n.Substring(0, n.Length - 4) : n;
    }
    // Com mais de um programa: o que esta tocando ganha; no empate, o Spotify.
    public static int Escolher(IList<string> ids, IList<bool> toca)
    {
        int m = -1, melhor = -1;
        for (int i = 0; i < ids.Count; i++)
        {
            int v = (toca[i] ? 2 : 0) + (Programa(ids[i]) == "Spotify" ? 1 : 0);
            if (v > melhor)
            {
                melhor = v;
                m = i;
            }
        }
        return m;
    }
    public static string Spotify()
    {
        var a = IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                               @"Spotify\Spotify.exe");
        if (File.Exists(a))
            return a;
        try
        {
            var p = IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                   "Packages");
            return Directory.Exists(p) && Directory.GetDirectories(p, "SpotifyAB.SpotifyMusic_*").Length > 0
                       ? @"shell:AppsFolder\SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify"
                       : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
    // Video parado no navegador nao toma o lugar do Spotify. O que a pessoa viu tocando continua, para poder
    // voltar a tocar.
    public static Musica Vale(Musica m, bool temSpotify, string visto)
    {
        return m == null || m.Toca || m.App == "Spotify" || !temSpotify || m.App == visto ? m : null;
    }
    public static IEnumerable<string> Testar()
    {
        {
            var pv = new Musica { App = "Edge", Titulo = "x" };
            yield return (Vale(pv, true, null) == null && Vale(pv, false, null) == pv &&
                                  Vale(pv, true, "Edge") == pv &&
                                  Vale(new Musica { App = "Edge", Toca = true }, true, null) != null &&
                                  Vale(new Musica { App = "Spotify" }, true, null) != null
                              ? "PASSOU  "
                              : "FALHOU  ") +
                "musica: video parado nao toma o lugar do Spotify";
        }
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var t = DateTime.Now;
        yield return r("musica: o que toca ganha; no empate, o Spotify",
                       Escolher(new[] { "Spotify.exe", "MSEdge" }, new[] { false, true }) == 1 &&
                           Escolher(new[] { "MSEdge", "Spotify.exe" }, new[] { true, true }) == 1 &&
                           Escolher(new string[0], new bool[0]) == -1);
        yield return r(
            "musica: Spotify sem fila nao e musica",
            Tocador.Vazio(new Musica { Titulo = "Spotify", App = "Spotify" }) &&
                !Tocador.Vazio(new Musica { Titulo = "Spotify", Artista = "x", App = "Spotify" }) &&
                Inicio.Relogio(65) == "1:05" && Inicio.Relogio(3725) == "1:02:05");
        yield return r("musica: nome do programa",
                       Programa("SpotifyAB.SpotifyMusic_x!Spotify") == "Spotify" &&
                           Programa("MSEdge") == "Edge" && Programa("vlc.exe") == "vlc");
        var m = new Musica { Pos = 30, Fim = 100, Lida = t, Toca = true };
        yield return r("musica: a barra anda so tocando",
                       Math.Abs(m.Parte(t.AddSeconds(20)) - 0.5) < 0.001 && m.Parte(t.AddHours(1)) == 1 &&
                           new Musica { Pos = 30, Fim = 100, Lida = t }.Parte(t.AddSeconds(20)) == 0.3);
    }
}

// Le uma vez por segundo, fora da linha da tela. PC sem esse recurso so fica sem o quadro.
static class Tocador
{
    public static volatile Musica Agora;
    public static volatile int Vez;
    public static volatile bool Parado;
    static volatile bool fim;
    static Thread fio;
    static readonly AutoResetEvent ja = new AutoResetEvent(false);
    static volatile string ordem;
    static string capaDe;
    static BitmapSource capa;
    static int semCapa;
    public static bool Teste;
    public static void Ligar()
    {
        if (fio != null || Teste)
            return;
        fio = new Thread(Rodar) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
        fio.SetApartmentState(ApartmentState.MTA);
        fio.Start();
    }
    // Abriu um jogo: o que estiver tocando no PC pausa. Devolve os programas que pararam.
    public static void PausarTudo(Action<string> fim)
    {
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                try
                {
                    var n = Pausar();
                    if (n != "" && fim != null)
                        fim(n);
                }
                catch (Exception)
                {
                }
            });
    }
    // O Spotify do PC tambem comanda o celular e a caixa de som. Se nenhum som dele sai daqui, a musica e de
    // outro aparelho: nao e para pausar.
    public static bool EmOutroAparelho(string app, IEnumerable<string> tocandoAqui)
    {
        return app == "Spotify" &&
               !tocandoAqui.Any(x => string.Equals(x, "Spotify", StringComparison.OrdinalIgnoreCase));
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static string Pausar()
    {
        var aqui = Audio.Canais().Where(c => c.Toca).Select(c => c.Exe).ToList();
        var g = Espera(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
        if (g == null)
            return "";
        var n = new List<string>();
        foreach (var s in g.GetSessions())
            if (s.GetPlaybackInfo().PlaybackStatus ==
                    GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing &&
                !EmOutroAparelho(Musica.Programa(s.SourceAppUserModelId), aqui) && Espera(s.TryPauseAsync()))
                n.Add(Musica.Programa(s.SourceAppUserModelId));
        return string.Join(", ", n.ToArray());
    }
    static string ArqPausa(string dir)
    {
        return IOPath.Combine(Mapa.Teste ?? dir, "pausar_musica.txt");
    }
    public static bool PausaNoJogo(string dir)
    {
        try
        {
            return !File.Exists(ArqPausa(dir)) || File.ReadAllText(ArqPausa(dir)).Trim() != "nao";
        }
        catch (IOException)
        {
            return true;
        }
    }
    public static void PorPausa(string dir, bool v)
    {
        try
        {
            File.WriteAllText(ArqPausa(dir), v ? "sim" : "nao");
        }
        catch (IOException)
        {
        }
    }
    public static void Desligar()
    {
        fim = true;
        ja.Set();
    }
    public static void Mandar(string o)
    {
        ordem = o;
        ja.Set();
    }
    static void Rodar()
    {
        try
        {
            while (!fim)
            {
                if (!Parado || ordem != null)
                {
                    try
                    {
                        Passo();
                    }
                    catch (System.Runtime.InteropServices.COMException) { sessoes = null; }
                    catch (InvalidOperationException) { sessoes = null; }
                    catch (UnauthorizedAccessException) { sessoes = null; }
                }
                ja.WaitOne(1000);
            }
        }
        catch (Exception)
        {
            Agora = null;
        } // Windows antigo: sem leitura de musica
    }
    // O Spotify aberto, sem nada na fila, se anuncia como musica: nao e uma.
    public static bool Vazio(Musica m)
    {
        return m.App == "Spotify" && !m.Toca && m.Artista == "" &&
               (m.Titulo == "" || m.Titulo.StartsWith("Spotify"));
    }
    static R Espera<R>(IAsyncOperation<R> o)
    {
        for (int i = 0; i < 300 && o.Status == AsyncStatus.Started; i++)
            Thread.Sleep(5);
        return o.Status == AsyncStatus.Completed ? o.GetResults() : default(R);
    }
    static bool SemFila(GlobalSystemMediaTransportControlsSession s)
    {
        if (Musica.Programa(s.SourceAppUserModelId) != "Spotify" ||
            s.GetPlaybackInfo().PlaybackStatus ==
                GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
            return false;
        var p = Espera(s.TryGetMediaPropertiesAsync());
        return p == null ||
               Vazio(new Musica { App = "Spotify", Titulo = p.Title ?? "", Artista = p.Artist ?? "" });
    }
    // Reutilizar o gerenciador nesta thread. As sessões são consultadas a cada passo.
    static GlobalSystemMediaTransportControlsSessionManager sessoes;
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Passo()
    {
        if (sessoes == null) sessoes = Espera(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
        var g = sessoes;
        if (g == null)
            return;
        if (ordem == "tocar")
        {
            ordem = null;
            var sp =
                g.GetSessions().FirstOrDefault(x => Musica.Programa(x.SourceAppUserModelId) == "Spotify");
            if (sp != null)
            {
                Espera(sp.TryPlayAsync());
                Thread.Sleep(150);
            }
        } /* so o Spotify: nunca comeca um video parado no navegador */
        var l = g.GetSessions().Where(x => !SemFila(x)).ToList();
        int i = Musica.Escolher(l.Select(x => x.SourceAppUserModelId).ToList(),
                                l.Select(x => x.GetPlaybackInfo().PlaybackStatus ==
                                              GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
                                    .ToList());
        if (i < 0)
        {
            ordem = null;
            if (Agora != null)
            {
                Agora = null;
                Vez++;
            }
            return;
        }
        var s = l[i];
        var o = ordem;
        if (o != null)
        {
            ordem = null;
            Espera(o == "proxima"    ? s.TrySkipNextAsync()
                   : o == "anterior" ? s.TrySkipPreviousAsync()
                   : o == "aleatorio"
                       ? s.TryChangeShuffleActiveAsync(s.GetPlaybackInfo().IsShuffleActive != true)
                   : o == "repetir"
                       ? s.TryChangeAutoRepeatModeAsync(Depois(s.GetPlaybackInfo().AutoRepeatMode))
                       : s.TryTogglePlayPauseAsync());
            Thread.Sleep(o == "proxima" || o == "anterior" ? 450 : 150);
        }
        var p = Espera(s.TryGetMediaPropertiesAsync());
        if (p == null)
            return;
        var t = s.GetTimelineProperties();
        var m = new Musica { Titulo = p.Title ?? "",
                             Artista = p.Artist ?? "",
                             App = Musica.Programa(s.SourceAppUserModelId),
                             Toca = s.GetPlaybackInfo().PlaybackStatus ==
                                    GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,
                             Fim = t.EndTime.TotalSeconds,
                             Pos = t.Position.TotalSeconds,
                             Lida = DateTime.Now };
        var pi = s.GetPlaybackInfo();
        m.PodeAleatorio = pi.Controls.IsShuffleEnabled;
        m.PodeRepetir = pi.Controls.IsRepeatEnabled;
        m.Aleatorio = pi.IsShuffleActive == true;
        m.Repete = pi.AutoRepeatMode == null                                              ? 0
                   : pi.AutoRepeatMode == Windows.Media.MediaPlaybackAutoRepeatMode.List  ? 1
                   : pi.AutoRepeatMode == Windows.Media.MediaPlaybackAutoRepeatMode.Track ? 2
                                                                                          : 0;
        if (m.Toca && t.LastUpdatedTime.Year > 2000)
            m.Pos += Math.Max(0, (DateTimeOffset.Now - t.LastUpdatedTime).TotalSeconds);
        if (Vazio(m))
        {
            capaDe = null;
            if (Agora != null)
            {
                Agora = null;
                Vez++;
            }
            return;
        }
        if (m.Titulo == "")
            m.Titulo = m.App;
        m.Titulo = System.Text.RegularExpressions.Regex.Replace(
            m.Titulo, @"^\(\d+\+?\)\s*(?=\S)", ""); // sites poem o numero de avisos antes do nome
        var k = m.Titulo + "|" + m.Artista + "|" + m.App;
        if (capaDe != k)
        {
            capaDe = k;
            capa = null;
            semCapa = 0;
        }
        if (capa == null && semCapa < 6)
        {
            semCapa++;
            capa = Capa(p.Thumbnail);
        }
        m.Capa = capa; // a capa as vezes chega depois do nome
        var a = Agora;
        Agora = m;
        if (a == null || a.Titulo != m.Titulo || a.Artista != m.Artista || a.Toca != m.Toca ||
            a.Aleatorio != m.Aleatorio || a.Repete != m.Repete || a.PodeAleatorio != m.PodeAleatorio ||
            a.PodeRepetir != m.PodeRepetir || a.Capa != m.Capa)
            Vez++;
    }
    // Sem repetir, repetir a lista, repetir a musica.
    static Windows.Media.MediaPlaybackAutoRepeatMode Depois(Windows.Media.MediaPlaybackAutoRepeatMode? r)
    {
        return r == Windows.Media.MediaPlaybackAutoRepeatMode.List
                   ? Windows.Media.MediaPlaybackAutoRepeatMode.Track
               : r == Windows.Media.MediaPlaybackAutoRepeatMode.Track
                   ? Windows.Media.MediaPlaybackAutoRepeatMode.None
                   : Windows.Media.MediaPlaybackAutoRepeatMode.List;
    }
    static BitmapSource Capa(IRandomAccessStreamReference r)
    {
        if (r == null)
            return null;
        try
        {
            var s = Espera(r.OpenReadAsync());
            if (s == null || s.Size == 0 || s.Size > 8000000)
                return null;
            var d = new DataReader(s.GetInputStreamAt(0));
            var c = d.LoadAsync((uint)s.Size);
            for (int i = 0; i < 300 && c.Status == AsyncStatus.Started; i++)
                Thread.Sleep(5);
            if (c.Status != AsyncStatus.Completed)
                return null;
            var b = new byte[c.GetResults()];
            d.ReadBytes(b);
            var im = new BitmapImage();
            im.BeginInit();
            im.CacheOption = BitmapCacheOption.OnLoad;
            im.DecodePixelHeight = 360;
            im.StreamSource = new MemoryStream(b);
            im.EndInit();
            im.Freeze();
            return im;
        }
        catch (Exception)
        {
            return null;
        }
    }
}

partial class Inicio
{
    readonly Canvas telaToca = new Canvas();
    string tocaTipo;
    double tocaY;
    Alvo tocaAlvo;
    Image tocaCapa;
    Border tocaMoldura;
    FrameworkElement tocaMarca;
    StackPanel tocaPula;
    Grid tocaTrilho;
    ScaleTransform tocaBarra;
    int tocaVez = -1;
    bool tocaTem;
    const double LTOCA = 420, ATOCA = 100;
    // O quadro da musica, no canto direito, na altura dos botoes do jogo: capa colada na borda e o fundo na
    // cor dela.
    void PorMusica(double fimX)
    {
        if (!pg.Musica)
        {
            telaToca.Children.Clear();
            tocaAlvo = null;
            tocaTipo = null;
            tocaVez = Tocador.Vez;
            tocaTem = Tocador.Agora != null;
            return;
        }
        // O quadro fica parado ao trocar de jogo: so e refeito quando muda o que toca.
        var m = Tocador.Agora; /* sem musica, nada: o Spotify ja tem botao na barra */
        var tipo = m == null ? null : m.App == "Spotify" ? "Spotify" : "Som";
        double cx = 1920 - 2 * X0 - LTOCA, cy = fimX > cx - 20 ? 56 - ATOCA - 76 : 56 - ATOCA;
        if (tipo != null && tocaAlvo != null && tocaTipo == tipo && tocaTem == (m != null))
        {
            acoes.Add(tocaAlvo);
            if (tocaVez != Tocador.Vez)
            {
                tocaVez = Tocador.Vez;
                EscreverMusica();
            }
            if (cy != tocaY)
            {
                tocaY = cy;
                tocaAlvo.B.BeginAnimation(Canvas.TopProperty,
                                          new System.Windows.Media.Animation.DoubleAnimation(
                                              cy, TimeSpan.FromMilliseconds(Calmo ? 1 : 420)) {
                                              EasingFunction = new System.Windows.Media.Animation.SineEase()
                                          });
            }
            return;
        }
        telaToca.Children.Clear();
        tocaVez = Tocador.Vez;
        tocaAlvo = null;
        tocaTipo = tipo;
        tocaTem = m != null;
        if (tipo == null)
            return;
        var a = new Alvo { Nome = "musica", Des = m == null || m.App == "Spotify" ? "Spotify" : "Som",
                           F = () =>
                           {
                               if (Tocador.Agora != null)
                                   VerMusica(0);
                               else
                                   AbrirSpotify();
                           } };
        a.I = new Border();
        a.T = Texto("", 21, FontWeights.SemiBold, Calor.CREME);
        a.T.TextTrimming = TextTrimming.CharacterEllipsis;
        a.N = Texto("", 17, FontWeights.Normal, Calor.CREME);
        a.N.TextTrimming = TextTrimming.CharacterEllipsis;
        tocaCapa = new Image { Stretch = Stretch.UniformToFill, Width = 78, Height = 78 };
        tocaMarca = Desenho(a.Des, 40);
        tocaMarca.HorizontalAlignment = HorizontalAlignment.Center;
        tocaMarca.VerticalAlignment = VerticalAlignment.Center;
        var gc = new Grid();
        gc.Children.Add(tocaMarca);
        gc.Children.Add(tocaCapa);
        tocaMoldura = new Border { Width = 78,
                                   Height = 78,
                                   CornerRadius = new CornerRadius(12),
                                   Margin = new Thickness(10, 0, 18, 0),
                                   Clip = new RectangleGeometry(new Rect(0, 0, 78, 78), 12, 12),
                                   Child = gc };
        tocaBarra = new ScaleTransform(0, 1);
        tocaTrilho = new Grid { Height = 4, Margin = new Thickness(0, 9, 0, 0) };
        foreach (bool cheia in new[] { false, true })
        {
            var r = new Rectangle { RadiusX = 2, RadiusY = 2, Opacity = cheia ? 0.95 : 0.25 };
            r.SetBinding(Shape.FillProperty, new System.Windows.Data.Binding("Foreground") { Source = a.T });
            if (cheia)
                r.RenderTransform = tocaBarra;
            tocaTrilho.Children.Add(r);
        }
        tocaPula = Barrinhas(a.T, 24);
        tocaPula.VerticalAlignment = VerticalAlignment.Center;
        tocaPula.Margin = new Thickness(16, 0, 22, 0);
        var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        p.Children.Add(a.T);
        p.Children.Add(a.N);
        p.Children.Add(tocaTrilho);
        var g = new DockPanel();
        DockPanel.SetDock(tocaMoldura, Dock.Left);
        DockPanel.SetDock(tocaPula, Dock.Right);
        g.Children.Add(tocaMoldura);
        g.Children.Add(tocaPula);
        g.Children.Add(p);
        a.B = new Border { Width = LTOCA, Height = ATOCA, CornerRadius = new CornerRadius(20),
                           BorderThickness = new Thickness(1), Child = g };
        tocaY = cy;
        Por(a.B, cx, cy);
        telaToca.Children.Add(a.B);
        acoes.Add(a);
        a.B.MouseLeftButtonUp += (s, e) =>
        {
            if (modo != "")
                return;
            e.Handled = true;
            andar = 0;
            iAcao = acoes.IndexOf(a);
            Andares();
            a.F();
        };
        tocaAlvo = a;
        EscreverMusica();
    }
    void EscreverMusica()
    {
        var a = tocaAlvo;
        if (a == null)
            return;
        var m = Tocador.Agora;
        var tom = TomDa(m);
        a.Fundo = new LinearGradientBrush(
            Color.FromArgb(236, Escuro(tom, 0.5).R, Escuro(tom, 0.5).G, Escuro(tom, 0.5).B),
            Color.FromArgb(226, 33, 22, 19), 0);
        tocaMoldura.Background = new LinearGradientBrush(Escuro(tom, 1), Escuro(tom, 0.6), 60);
        a.B.Background = a.Fundo;
        tocaMarca.Visibility = m == null || m.Capa == null ? Visibility.Visible : Visibility.Collapsed;
        tocaCapa.Source = m == null ? null : m.Capa;
        if (m != null && m.Capa != null && !Calmo)
            Entra(tocaCapa, OpacityProperty, 0, 1, 0, 420);
        a.T.Text = m == null ? "Spotify" : m.Titulo;
        a.N.Text = m == null ? "Abrir para ouvir"
                   : m.Toca  ? (m.Artista != "" ? m.Artista : m.App)
                             : "Pausado";
        tocaTrilho.Visibility = m != null && m.Fim > 0 ? Visibility.Visible : Visibility.Collapsed;
        tocaPula.Visibility = m == null ? Visibility.Collapsed : Visibility.Visible;
        Pular(tocaPula, m != null && m.Toca);
        if (m != null)
            tocaBarra.ScaleX = m.Parte(DateTime.Now);
    }
    // Chamado varias vezes por segundo pela tela: so mexe quando algo mudou.
    void OlharMusica()
    {
        if (modo == "musica" && Tocador.Vez != tocaVez)
        {
            if (Tocador.Agora == null)
            {
                Fechar();
                MontarAcoes();
            }
            else
            {
                tocaVez = Tocador.Vez;
                VerMusica(opcao);
                EscreverMusica();
            }
            return;
        }
        if (modo == "musica")
        {
            AndarMusica();
            return;
        }
        if (modo != "")
            return;
        if (Tocador.Vez != tocaVez)
        {
            if (tocaTem != (Tocador.Agora != null) || tocaAlvo == null)
                MontarAcoes();
            else
            {
                tocaVez = Tocador.Vez;
                EscreverMusica();
            }
        }
        else if (tocaAlvo != null && Tocador.Agora != null)
            tocaBarra.ScaleX = Tocador.Agora.Parte(DateTime.Now);
    }
    void AbrirSpotify()
    {
        daCasa = true;
        var s = Musica.Spotify();
        AbrirPrograma("Spotify", s, "Spotify", EscalaSpotify(s));
    }
}
