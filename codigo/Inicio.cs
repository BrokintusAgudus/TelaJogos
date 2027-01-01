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
// O modo console abre junto com o Windows. Quem grava e a janela; aqui so se le. Marca = o que a pessoa
// acabou de escolher.
static class Junto
{
    public static bool? Marca;
    public static string Arq(string dir)
    {
        return IOPath.Combine(dir, "direto.txt");
    }
    public static bool Ligado(string dir)
    {
        if (Marca != null)
            return Marca.Value;
        try
        {
            return File.Exists(Arq(dir)) && File.ReadAllText(Arq(dir)).Trim() == "sim";
        }
        catch (IOException)
        {
            return false;
        }
    }
}

class Ficha
{ // um jogo na tela de inicio
    public Jogo G;
    public string Id, Capa, Fundo, Logo, Info, Ultima, App, Icone, Res, Sobrou = "";
    public ImageSource Figura;
    public bool Vista, Nitida, Fav, Fora;
    public Color? Tinta;
    public int Min, Feitas, Total;
    public long Jogado; // App = aplicativo comum, nao e jogo
    static string Achar(string pasta, string filtro, string fora)
    {
        try
        {
            return Directory.Exists(pasta) ? Directory.GetFiles(pasta, filtro, SearchOption.AllDirectories)
                                                 .Where(f => fora == null || !f.Contains(fora))
                                                 .OrderBy(f => f.Contains("_brazilian") ? 0 : 1)
                                                 .FirstOrDefault()
                                           : null;
        }
        catch (IOException)
        {
            return null;
        }
    }
    public static string Numero(Jogo g)
    {
        var id = Regex.Match(g.Abrir ?? "", @"rungameid/(\d+)").Groups[1].Value;
        return id != "" ? id : Contas.NumeroDe(g.Titulo);
    } // outra loja: usa a arte do mesmo jogo na Steam
    public static string CapaDe(Jogo g)
    {
        var id = Numero(g);
        if (id == "")
            return Artista.Arquivo(g.Titulo, "capa");
        var p = IOPath.Combine(Programa.PastaSteam(), @"appcache\librarycache\" + id);
        return Achar(p, "library_capsule*.jpg", null) ?? Achar(p, "library_600x900*.jpg", null) ??
               Artista.Arquivo(g.Titulo, "capa");
    }
    public static string FundoDe(string id)
    {
        return id == "" ? null
                        : Achar(IOPath.Combine(Programa.PastaSteam(), @"appcache\librarycache\" + id),
                                "library_hero*.jpg", "_blur");
    }
    public static string CapaLarga(Jogo g)
    {
        var id = Numero(g);
        if (id == "")
            return Artista.Arquivo(g.Titulo, "deitada");
        var p = IOPath.Combine(Programa.PastaSteam(), @"appcache\librarycache\" + id);
        return Achar(p, "library_header*.jpg", "_blur") ?? Achar(p, "header*.jpg", null) ??
               Achar(p, "library_hero*.jpg", "_blur") ?? CapaDe(g);
    }
    public static List<Ficha> Todas(Motor m, string dir)
    {
        if (Mapa.Teste == null)
            Artista.Pasta = dir;
        var steam = Programa.PastaSteam();
        var horas = Horas(steam);
        var conq = Conquista.Progresso(Conquista.Pasta(steam));
        var quando = new Dictionary<string, long>();
        var nomes = new Dictionary<string, string[]>();
        foreach (var ap in Programa.Bibliotecas())
            try
            {
                foreach (var f in Directory.GetFiles(ap, "appmanifest_*.acf"))
                {
                    var t = File.ReadAllText(f);
                    Func<string, string> v = k =>
                        Regex.Match(t, "\"" + k + "\"\\s+\"([^\"]*)\"").Groups[1].Value;
                    long q;
                    long.TryParse(v("LastPlayed"), out q);
                    quando[v("appid")] = q;
                    nomes[v("appid")] = new[] { v("name"), v("installdir") };
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        var telas = new Dictionary<string, string>();
        var meus = new Dictionary<string, long>();
        string[] part = new string[0];
        try
        {
            var f = IOPath.Combine(dir, "telas.txt");
            if (File.Exists(f))
                foreach (var p in File.ReadAllLines(f).Select(x => x.Split('\t')).Where(x => x.Length == 2))
                    telas[p[0]] = p[1];
            f = IOPath.Combine(dir, "jogados.txt");
            if (File.Exists(f))
                foreach (var p in File.ReadAllLines(f).Select(x => x.Split('\t')).Where(x => x.Length == 2))
                {
                    long q;
                    if (long.TryParse(p[1], out q))
                        meus[p[0]] = q;
                }
            f = IOPath.Combine(dir, "partidas.txt");
            if (File.Exists(f))
                part = File.ReadAllLines(f);
        }
        catch (IOException)
        {
        }
        var r = new List<Ficha>();
        foreach (var g in m.Jogos.Where(x => x.Abrir != null))
        {
            var id = Regex.Match(g.Abrir, @"rungameid/(\d+)").Groups[1].Value;
            if (id != "" ? !nomes.ContainsKey(id) : !g.Abrir.Contains("://") && !File.Exists(g.Abrir))
                continue;
            r.Add(new Ficha { G = g, Id = id });
        }
        foreach (var n in nomes)
            if (r.All(x => x.Id != n.Key) && Vigia.EhJogo(n.Value[1]) &&
                !m.Jogos.Any(j => (j.Abrir ?? "").EndsWith("/" + n.Key)))
                r.Add(
                    new Ficha { G = new Jogo(n.Value[1], "") { Titulo = Regex.Replace(n.Value[0], "[®™]", ""),
                                                               Abrir = "steam://rungameid/" + n.Key },
                                Id = n.Key });
        foreach (var j in Programa.Instalados().Where(x => x.Loja != "Steam"))
            r.Add(new Ficha { G = new Jogo(j.Nome, "") { Titulo = j.Titulo, Abrir = j.Abrir, Args = j.Args },
                              Id = "", Icone = File.Exists(j.Abrir) ? j.Abrir : null });
        var ativa = Tela.Atual();
        foreach (var x in r)
        {
            string c;
            if (telas.TryGetValue(x.G.Nome, out c))
                x.G.Casa = c;
            else if (ativa != null && !m.Jogos.Contains(x.G))
                x.G.Casa = ativa;
            if (x.Id != "")
            {
                var p = IOPath.Combine(steam, @"appcache\librarycache\" + x.Id);
                x.Capa = Achar(p, "library_capsule*.jpg", null) ?? Achar(p, "library_600x900*.jpg", null);
                x.Fundo = Achar(p, "library_hero*.jpg", "_blur");
                x.Logo = Achar(p, "logo*.png", null);
                quando.TryGetValue(x.Id, out x.Jogado);
            }
            else
            {
                var p = IOPath.Combine(steam, @"appcache\librarycache\" + Numero(x.G));
                if (Numero(x.G) != "")
                {
                    x.Capa = Achar(p, "library_capsule*.jpg", null) ?? Achar(p, "library_600x900*.jpg", null);
                    x.Fundo = Achar(p, "library_hero*.jpg", "_blur");
                    x.Logo = Achar(p, "logo*.png", null);
                }
            }
            if (x.Capa == null || x.Fundo == null || x.Logo == null)
            {
                x.Capa = x.Capa ?? Artista.Arquivo(x.G.Titulo, "capa");
                x.Fundo = x.Fundo ?? Artista.Arquivo(x.G.Titulo, "fundo");
                x.Logo = x.Logo ?? Artista.Arquivo(x.G.Titulo, "logo");
            }
            long q;
            if (meus.TryGetValue(x.G.Nome, out q) && q > x.Jogado)
                x.Jogado = q;
            var res = m.Jogos.Contains(x.G) ? m.Resolucao(x.G) : null;
            x.Res = res != null && Regex.IsMatch(res, @"^\d+x\d+$") ? res : null;
            x.Info = Abre(x.G.Casa) + (res == null ? "" : "   •   " + res.Replace("x", " x "));
            int min;
            var u = part.LastOrDefault(l => l.Contains("  " + x.G.Titulo + ": "));
            x.Ultima = u == null
                           ? ""
                           : "Última partida: " + Regex.Match(u, @": (.*?), uso").Groups[1].Value + Sobra(u);
            if (u != null)
            {
                var so = Sobra(u);
                x.Sobrou = so == "" ? "" : so.Contains("sobrou") ? "Placa com folga" : "P" + so.Substring(3);
            }
            int[] cq;
            if (conq.TryGetValue(x.Id, out cq))
            {
                x.Feitas = cq[0];
                x.Total = cq[1];
            }
            if (horas.TryGetValue(x.Id, out min))
                x.Min = min; // so a Steam sabe o total de verdade
            DateTime dq;
            if (u != null && DateTime.TryParseExact(u.Substring(0, Math.Min(11, u.Length)), "dd/MM HH:mm",
                                                    System.Globalization.CultureInfo.InvariantCulture,
                                                    System.Globalization.DateTimeStyles.None, out dq))
            {
                if (dq > DateTime.Now.AddDays(1))
                    dq = dq.AddYears(-1);
                x.Jogado =
                    Math.Max(x.Jogado, (long)(dq.ToUniversalTime() - new DateTime(1970, 1, 1)).TotalSeconds);
            }
        }
        return r.OrderByDescending(x => x.Jogado).ThenBy(x => x.G.Titulo).Concat(Aplicativos(steam)).ToList();
    }
    // Leitura simples da ultima partida: a placa sobrou ou ficou no limite?
    public static string Sobra(string u)
    {
        int p;
        if (!int.TryParse(Regex.Match(u, @"uso médio (\d+)%").Groups[1].Value, out p))
            return "";
        return p >= 92 ? ", placa no limite" : p < 60 ? ", sobrou placa" : ", placa bem usada";
    }
    public static string Abre(string id)
    {
        var d = Tela.De(id);
        return "Abre n" + Tela.Frase(id) + (d != null && d.Hz >= 90 ? " de " + d.Hz + " Hz" : "");
    }
    public static string Tempo(int min)
    {
        return min < 60                    ? min + " min"
               : min < 600 && min % 60 > 0 ? min / 60 + " h " + min % 60 + " min"
                                           : min / 60 + " h";
    }
    // Minutos que a Steam contou para cada jogo, em todas as contas deste PC.
    public static Dictionary<string, int> Horas(string steam)
    {
        var r = new Dictionary<string, int>();
        try
        {
            var u = IOPath.Combine(steam, "userdata");
            if (Directory.Exists(u))
                foreach (var c in Directory.GetDirectories(u))
                {
                    var f = IOPath.Combine(c, @"config\localconfig.vdf");
                    if (File.Exists(f))
                        Minutos(File.ReadAllLines(f), r);
                }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return r;
    }
    public static void Minutos(string[] linhas, Dictionary<string, int> r)
    {
        var pilha = new Stack<string>();
        string nome = "";
        foreach (var l in linhas)
        {
            var t = l.Trim();
            if (t == "{")
                pilha.Push(nome);
            else if (t == "}")
            {
                if (pilha.Count > 0)
                    pilha.Pop();
            }
            else
            {
                var p = t.Split('"');
                if (p.Length == 3)
                    nome = p[1];
                else if (p.Length == 5 && p[1] == "Playtime" && pilha.Count > 1)
                {
                    int m, a;
                    if (pilha.ElementAt(1) == "apps" && int.TryParse(p[3], out m))
                    {
                        r.TryGetValue(pilha.Peek(), out a);
                        r[pilha.Peek()] = Math.Max(a, m);
                    }
                }
            }
        }
    }
    static List<Ficha> Aplicativos(string steam)
    {
        var r = new List<Ficha>();
        var la = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        Action<string, string, string, string> por = (n, app, ico, info) =>
            r.Add(new Ficha { G = new Jogo("app:" + n, "") { Titulo = n }, Id = "", App = app, Icone = ico,
                              Info = info, Ultima = "" });
        var st = IOPath.Combine(la, @"Programs\Stremio\stremio-shell-ng.exe");
        if (File.Exists(st))
            por("Stremio", st, st, "Filmes e séries");
        var se = IOPath.Combine(steam, "steam.exe");
        if (File.Exists(se))
            por("Steam em tela cheia", "steam://open/bigpicture", se,
                "Loja, amigos e biblioteca, feita para o controle");
        if (Directory.Exists(IOPath.Combine(la, @"Packages\Microsoft.GamingApp_8wekyb3d8bbwe")))
            por("Xbox", @"shell:AppsFolder\Microsoft.GamingApp_8wekyb3d8bbwe!Microsoft.Xbox.App", null,
                "Aplicativo do Xbox");
        return r;
    }
}

partial class Inicio : Window
{
    public static readonly Color BOM = Color.FromRgb(88, 184, 130), AVISO = Color.FromRgb(232, 162, 66);
    static readonly Color CHAO = Color.FromRgb(20, 12, 10), CLARO = Color.FromRgb(190, 176, 158);
    static readonly FontFamily Letra = new FontFamily("Segoe UI Variable Display, Segoe UI");
    const double X0 = 96, VAO = 16;
    const int MAX_IMAGENS = 48;
    readonly Dictionary<string, BitmapImage> imagens = new Dictionary<string, BitmapImage>();
    const long LimiteArtes = 32L * 1024 * 1024;
    readonly LinkedList<string> ordemImagens = new LinkedList<string>();
    readonly Dictionary<string, BitmapSource> limpas = new Dictionary<string, BitmapSource>();
    readonly string dir;
    readonly List<Ficha> fichas;
    readonly List<Registro> medidas;
    readonly Controle ctl = new Controle();
    readonly Canvas raiz = new Canvas { Width = 1920, Height = 1080, ClipToBounds = true },
                    casa = new Canvas { Width = 1920, Height = 1080 },
                    frente = new Canvas { Width = 1920, Height = 1080 };
    readonly Canvas artesDaFila = new Canvas { Width = 1920, Height = 1080, IsHitTestVisible = false };
    readonly Image fundoA = Arte(), fundoB = Arte(),
                   fundoWeImg = new Image { Width = 1920, Height = 1080, Stretch = Stretch.UniformToFill,
                                            Visibility = Visibility.Collapsed },
                   grande = new Image { Width = 300, Height = 300, Opacity = 0 },
                   logo = new Image { Width = 460, Height = 150, Stretch = Stretch.Uniform,
                                      HorizontalAlignment = HorizontalAlignment.Left,
                                      VerticalAlignment = VerticalAlignment.Bottom };
    bool usaA;
    readonly Canvas fila = new Canvas();
    readonly TranslateTransform rolagem = new TranslateTransform(), entra = new TranslateTransform(),
                                anda = new TranslateTransform();
    readonly List<Capa> capas = new List<Capa>();
    readonly Canvas bloco = new Canvas();
    readonly Border moldura =
        new Border { CornerRadius = new CornerRadius(20), BorderThickness = new Thickness(3),
                     BorderBrush = Calor.Ambar, Effect = Calor.Brilho(28, 0.55), IsHitTestVisible = false };
    readonly TextBlock titulo = Texto(66, FontWeights.SemiBold), info = Texto(25, FontWeights.Normal),
                       hora = Texto(27, FontWeights.SemiBold), estado = Texto(23, FontWeights.Normal);
    readonly StackPanel dicas = Lado();
    Canvas marca;
    bool dicasVisiveis = true;
    readonly Grid veu = new Grid { Width = 1920, Height = 1080, Visibility = Visibility.Collapsed };
    readonly StackPanel painel = new StackPanel { Width = LP, VerticalAlignment = VerticalAlignment.Top };
    readonly Border cartao = new Border { HorizontalAlignment = HorizontalAlignment.Right,
                                          Width = GAV,
                                          Height = 1032,
                                          Margin = new Thickness(0, 0, 24, 0),
                                          CornerRadius = new CornerRadius(30),
                                          BorderThickness = new Thickness(1),
                                          Padding = new Thickness(35, 60, 35, 0) };
    const double LP = 692, GAV = 764;
    readonly StackPanel gaveta = new StackPanel { Margin = new Thickness(56, 60, 56, 0) };
    readonly Border lateral;
    readonly TranslateTransform desliza = new TranslateTransform(660, 0), sobe = new TranslateTransform();
    readonly Canvas lanc = new Canvas { Width = 1920, Height = 1080, Background = new SolidColorBrush(CHAO),
                                        Visibility = Visibility.Collapsed, ClipToBounds = true };
    readonly TextBlock recado = Texto(25, FontWeights.Normal);
    readonly Rectangle descanso = new Rectangle { Width = 1920, Height = 1080, Fill = Brushes.Black,
                                                  Opacity = 0, IsHitTestVisible = false };
    DateTime mexeu = DateTime.Now;
    bool dormindo;
    Abertura abertura;
    readonly Onda fundoSom = new Onda(), acordeSom = new Onda();
    Dictionary<string, KeyValuePair<string, bool>> preparo =
        new Dictionary<string, KeyValuePair<string, bool>>();
    readonly DispatcherTimer rel =
        new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(16) };
    int sel, opcao, tique;
    Ficha abrindo;
    DateTime desde, viu;
    string modo = "";
    readonly List<Opcao> opcoes = new List<Opcao>();
    bool sonyAntes = true, ligadoAntes;
    readonly Medidores med = new Medidores();
    class Opcao
    {
        public Action F;
        public Action<bool> Marca;
    }
    class Capa
    {
        public Grid G;
        public TranslateTransform T;
        public ScaleTransform E;
        public Mola MX, ME;
    }

    static Image Arte()
    {
        return new Image { Stretch = Stretch.Fill, Opacity = 0 };
    }
    static StackPanel Lado()
    {
        return new StackPanel { Orientation = Orientation.Horizontal };
    }
    public static TextBlock Texto(double t, FontWeight p)
    {
        return new TextBlock { FontFamily = Letra, FontSize = t, FontWeight = p, Foreground = Calor.Creme };
    }
    static TextBlock Texto(string s, double t, FontWeight p, Color c)
    {
        var x = Texto(t, p);
        x.Text = s;
        x.Foreground = new SolidColorBrush(c);
        return x;
    }
    static void Por(UIElement e, double x, double y)
    {
        Canvas.SetLeft(e, x);
        Canvas.SetTop(e, y);
    }
    // A luz de um abajur aceso no canto de baixo. Parada: animar a tela toda gastaria a placa a toa.
    static Rectangle Abajur()
    {
        var g =
            new RadialGradientBrush { Center = new Point(0.1, 1.06), GradientOrigin = new Point(0.1, 1.06),
                                      RadiusX = 0.62, RadiusY = 0.72 };
        g.GradientStops.Add(new GradientStop(Color.FromArgb(84, 255, 158, 84), 0));
        g.GradientStops.Add(new GradientStop(Color.FromArgb(34, 232, 116, 62), 0.45));
        g.GradientStops.Add(new GradientStop(Color.FromArgb(0, 200, 90, 50), 1));
        g.Freeze();
        return new Rectangle { Width = 1920, Height = 1080, Fill = g, IsHitTestVisible = false };
    }
    static Brush B(byte a, byte v)
    {
        return new SolidColorBrush(Calor.De(a, v));
    }
    public Inicio(string d, List<Ficha> f, bool abrir)
    {
        programasTV = f.Where(x => x.App != null).ToList();
        f = f.Where(x => x.App == null).ToList();
        dir = d;
        LerPreferenciasDS5();
        Controle.LerFolga(d);
        Toque.Ler(d);
        ThreadPool.QueueUserWorkItem(
            _ => Toque.Aquecer());
        todas = f;
        Gosto.Marcar(f, Gosto.Ler(d));
        pg = Pagina.Ler(d);
        colecoes = Colecao.Ler(d);
        if (Mapa.Teste == null && colecoes.Count == 0 && !File.Exists(IOPath.Combine(d, "colecoes.txt")))
        {
            var basePC = f.ToList();
            ThreadPool.QueueUserWorkItem(
                _ =>
                {
                    try
                    {
                        var ls = Livro.Juntar(basePC, Contas.ParaBaixar());
                        Dispatcher.BeginInvoke((Action)(() => AutoClassificar(ls)));
                    }
                    catch (Exception)
                    {
                    }
                });
        }
        f = Gosto.Ordenar(Colecao.Do(f, pg.Grupo, colecoes));
        fichas = f;
        Medir();
        Mostrados();
        medidas = Historico.Ler(d);
        Title = "TelaJogos - Modo imersão";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        Background = Brushes.Black;
        Cursor = Cursors.None;
        Topmost = true;
        ShowInTaskbar = true;
        Efeitos.Ler(d);
        RenderOptions.SetBitmapScalingMode(raiz, BitmapScalingMode.HighQuality);
        foreach (var im in new[] { fundoA, fundoB, fundoWeImg })
            RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.Linear);
        PorEfeitos();
        TextOptions.SetTextFormattingMode(raiz, TextFormattingMode.Ideal);
        raiz.Background = new SolidColorBrush(CHAO); // a arte de tras muda de tamanho o tempo todo: em alta
                                                     // qualidade ela era refeita a cada quadro
        artesDaFila.Children.Add(fundoA);
        artesDaFila.Children.Add(fundoB);
        casa.Children.Add(artesDaFila);
        casa.Children.Add(fundoWeImg);
        fundoVideo = new MediaElement { Width = 1920,
                                        Height = 1080,
                                        Stretch = Stretch.UniformToFill,
                                        LoadedBehavior = MediaState.Manual,
                                        UnloadedBehavior = MediaState.Manual,
                                        ScrubbingEnabled = false,
                                        IsMuted = true,
                                        Volume = 0,
                                        Visibility = Visibility.Collapsed };
        RenderOptions.SetBitmapScalingMode(fundoVideo, BitmapScalingMode.Linear);
        fundoVideo.MediaEnded += (s, e) =>
        {
            if (wpEstado != 2)
                return;
            try
            {
                fundoVideo.Position = TimeSpan.Zero;
                fundoVideo.Play();
            }
            catch (Exception)
            {
            }
        };
        casa.Children.Add(fundoVideo);
        AplicarWallpaper();
        Por(inicial, 900, -60);
        casa.Children.Add(inicial);
        Por(grande, 1160, 150);
        casa.Children.Add(grande);
        casa.Children.Add(Tom(Sombra(new Point(0, 0), new Point(0, 1), new[] { 0, 0.16, 0.32, 0.56, 0.8, 1 },
                                     new byte[] { 205, 50, 0, 140, 236, 252 })));
        casa.Children.Add(Tom(
            Sombra(new Point(0, 0), new Point(1, 0), new[] { 0, 0.26, 0.56 }, new byte[] { 176, 116, 0 })));
        casa.Children.Add(Abajur());
        var alto = Lado();
        estado.Foreground = new SolidColorBrush(Color.FromRgb(234, 220, 202));
        estado.Margin = new Thickness(0, 3, 30, 0);
        alto.Children.Add(estado);
        chipBaixa = Lado();
        chipBaixa.Margin = new Thickness(0, 0, 34, 0);
        chipBaixa.Visibility = Visibility.Collapsed;
        chipBaixa.Cursor = System.Windows.Input.Cursors.Hand;
        chipBaixa.Background = Brushes.Transparent;
        ToolTipService.SetInitialShowDelay(chipBaixa, 180);
        ToolTipService.SetShowDuration(chipBaixa, 15000);
        chipBaixa.MouseLeftButtonUp += (o, e) =>
        {
            e.Handled = true;
            if (modo == "")
                VerStandby();
        };
        var cb = Desenho("Baixar", 26);
        cb.Margin = new Thickness(0, 3, 9, 0);
        Pintar(cb, Calor.Creme);
        chipBaixa.Children.Add(cb);
        chipTexto = Texto(23, FontWeights.SemiBold);
        chipTexto.Margin = new Thickness(0, 3, 0, 0);
        chipBaixa.Children.Add(chipTexto);
        alto.Children.Add(chipBaixa);
        chipTimer = Lado();
        chipTimer.Margin = new Thickness(0, 0, 34, 0);
        chipTimer.Visibility = Visibility.Collapsed;
        chipTimer.Cursor = System.Windows.Input.Cursors.Hand;
        chipTimer.MouseLeftButtonUp += (o, e) =>
        {
            e.Handled = true;
            if (modo == "")
                VerTimer(0);
        };
        var ct = Desenho("Relogio", 24);
        ct.Margin = new Thickness(0, 4, 9, 0);
        Pintar(ct, new SolidColorBrush(Color.FromRgb(255, 168, 152)));
        chipTimer.Children.Add(ct);
        chipTimerTexto = Texto(23, FontWeights.SemiBold);
        chipTimerTexto.Margin = new Thickness(0, 3, 0, 0);
        chipTimer.Children.Add(chipTimerTexto);
        alto.Children.Add(chipTimer);
        pilha = Lado();
        pilha.Margin = new Thickness(0, 0, 34, 0);
        pilha.Visibility = Visibility.Collapsed;
        var pi = Bateria.Desenho(out pilhaCarga);
        pi.Margin = new Thickness(0, 5, 11, 0);
        pilha.Children.Add(pi);
        pilhaTexto = Texto(23, FontWeights.SemiBold);
        pilhaTexto.Margin = new Thickness(0, 3, 0, 0);
        pilha.Children.Add(pilhaTexto);
        alto.Children.Add(pilha);
        alto.Children.Add(hora);
        if (abrir || Mapa.Teste != null || sobre == null)
            alto.Children.Insert(0, NoAlto());
        alto.HorizontalAlignment = HorizontalAlignment.Right;
        var alto2 = new Grid { Width = 1920 - 2 * X0 };
        alto2.Children.Add(alto);
        Por(alto2, X0, 68);
        frente.Children.Add(alto2);
        titulo.TextWrapping = TextWrapping.Wrap;
        titulo.LineHeight = 70;
        titulo.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        titulo.VerticalAlignment = VerticalAlignment.Bottom;
        var topo = new Grid { Width = 1000, Height = 210 };
        topo.Children.Add(titulo);
        topo.Children.Add(logo);
        Por(topo, X0, 184);
        bloco.Children.Add(topo);
        info.Foreground = new SolidColorBrush(Color.FromRgb(240, 226, 208));
        Por(info, X0, 430);
        bloco.Children.Add(info);
        Por(placar, X0, 416);
        bloco.Children.Add(placar);
        Por(telaAcoes, X0, YACOES);
        Por(telaAtalhos, X0, YATALHOS);
        bloco.Children.Add(telaAcoes);
        bloco.RenderTransform = entra;
        Por(telaToca, X0, YACOES);
        frente.Children.Add(telaToca);
        topo.Effect =
            new DropShadowEffect { Color = Colors.Black, BlurRadius = 26, ShadowDepth = 0, Opacity = 0.6 };
        frente.Children.Add(bloco);
        MontarGaveta();
        Medir();
        fila.RenderTransform = rolagem;
        Por(fila, X0, YCAPAS);
        frente.Children.Add(fila);
        MontarCapas();
        Respirar();
        mRola.Por = v => rolagem.X = v;
        mAnda.Por = v => anda.X = v;
        moldura.RenderTransform = anda;
        Por(moldura, -6, -6);
        if (f.Count > 0)
            fila.Children.Add(moldura);
        var baixo = new Grid { Width = 1920 - 2 * X0 };
        dicas.HorizontalAlignment = HorizontalAlignment.Right;
        baixo.Children.Add(dicas);
        baixo.RenderTransform = descePe;
        telaAtalhos.RenderTransform = desceDoca;
        telaToca.RenderTransform = desceToca;
        Por(baixo, X0, 963);
        frente.Children.Add(baixo);
        frente.Children.Add(telaAtalhos);
        AbasDaCasa();
        casa.Children.Add(frente);
        marca = Abertura.Marca(Abertura.CANTO);
        Por(marca, Abertura.CANTOX, Abertura.CANTOY);
        casa.Children.Add(telaApps);
        casa.Children.Add(marca);
        raiz.Children.Add(casa);
        raiz.Children.Add(lanc);
        lateral = new Border { Width = 660,
                               Height = 1032,
                               Margin = new Thickness(0, 0, 24, 0),
                               CornerRadius = new CornerRadius(30),
                               BorderThickness = new Thickness(1),
                               BorderBrush = B(30, 255),
                               HorizontalAlignment = HorizontalAlignment.Right,
                               Child = ComPe(gaveta, peLado, 56),
                               RenderTransform = desliza };
        cartao.BorderBrush = B(30, 255);
        cartao.Child = ComPe(painel, pePainel, 0);
        cartao.RenderTransform = sobe;
        veu.Children.Add(cartao);
        veu.Children.Add(lateral);
        raiz.Children.Add(veu);
        Content = new Viewbox { Stretch = Stretch.Uniform, Child = raiz };
        sonyAntes = ctl.Sony;
        volume = Audio.Volume();
        MontarAtalhos();
        if (f.Count > 0)
            Ir(0, true);
        else
        {
            titulo.Text = "Nenhum jogo encontrado";
            info.Text = "Instale um jogo ou deixe o app procurar os que já estão neste PC.";
            MontarAcoes();
            andar = 0;
            Andares();
        }
        Relogio();
        Dicas();
        if (abrir && f.Any(x => x.App == null))
        {
            abertura = new Abertura(
                f.Where(x => x.App == null)
                    .Take(10)
                    .Select(x => new Torre { Nome = x.G.Titulo,
                                             Cor = x.Fundo != null ? CorDa(x.Fundo) : Cor(x), Min = x.Min })
                    .ToList());
            raiz.Children.Add(abertura);
            casa.Opacity = marca.Opacity = frente.Opacity = 0;
        }
        raiz.Children.Add(descanso);
        KeyDown += (s, e) =>
        {
            if (TeclaReal(e.Key))
            {
                e.Handled = true;
                return;
            }
            if (tecAberto && tec.Campo != null && !dentro && DaTecla(e.Key) != Tecla.Nada && e.Key >= Key.A &&
                e.Key <= Key.Z)
                return;
            var t = DaTecla(e.Key);
            if (abertura != null)
            {
                e.Handled = true;
                if (!e.IsRepeat && !ctl.EmUso())
                    Receber(t);
            }
            else if (t != Tecla.Nada)
            {
                e.Handled = true;
                if (!ctl.EmUso())
                    Receber(t);
            }
        };
        TextInput += (s, e) =>
        {
            if (tecAberto && tec.Campo != null && !dentro && !ctl.EmUso() && e.Text.Length > 0 &&
                e.Text[0] > ' ')
            {
                tec.Escrever(e.Text);
                e.Handled = true;
            }
        };
        LigarRato();
        PreviewMouseLeftButtonUp += (s, e) =>
        {
            if (ctl.EmUso() || !comRato)
                e.Handled = true;
            else if (abertura != null)
            {
                e.Handled = true;
                Apressar();
            }
        };
        PreviewMouseMove += (s, e) =>
        {
            if (comRato && IsActive && Mouse.GetPosition(this) != mouse)
            {
                if (mouseVisto)
                {
                    mouseAndou = DateTime.Now;
                    Cursor = Cursors.Arrow;
                    Acordar();
                }
                mouse = Mouse.GetPosition(this);
                mouseVisto = true;
            }
        };
        rel.Tick += (s, e) =>
        {
            OlharJogo();
            Tique();
        };
        SourceInitialized += (s, e) =>
        {
            Ocupar();
            HwndSource.FromHwnd(new WindowInteropHelper(this).Handle).AddHook(Mensagem);
        };
        Deactivated += (s, e) => Topmost = false;
        Activated += (s, e) => Topmost =
            abrindo == null &&
            !dentro; // outra janela na frente (Game Bar, Steam, Alt+Tab) nao fica escondida
        if (ProvaSite != null)
            Loaded += (s, e) => ProvarSite();
        Loaded += (s, e) =>
        {
            querNovas = Mapa.Teste == null && sobre == null && Atualiza.TemNovidade(dir);
            Ocupar();
            if (sobre == null && Mapa.Teste == null)
                LerVivo();
            Frente();
            rel.Start();
            if (abertura != null)
                Abrir();
            else if (sobre == null)
            {
                Toque.Tocar("abrir");
                Cascata();
                AquecerDepois();
            }
            if (sobre != null)
                SobreJogo();
            else
            {
                Adiantar();
                BuscarCapas();
                LerFotos();
                DaquiAPouco(9, () => LerPlatina());
                Tocador.Ligar();
                ThreadPool.QueueUserWorkItem(
                    _ =>
                    {
                        if (Mapa.Teste == null)
                            faltaTelas = Quantas.Falta(dir);
                        foreach (var fd in fichas.ToList())
                            Direto.Caso_(fd.G);
                        Dispatcher.BeginInvoke((Action)(() =>
                                                        {
                                                            if (modo == "" && andar == 1)
                                                                MontarAcoes();
                                                        }));
                    });
            }
            foreach (var hn in LerNossos(ArqNossos, Janelas.Dono))
                nossos.Add(hn);
        };
        Closed += (s, e) =>
        {
            rel.Stop();
            if (tampa != null)
                tampa.Close();
            Tocador.Desligar();
            if (foraRel != null)
                foraRel.Stop();
            PararWallpaper();
            CompositionTarget.Rendering -= Filme;
            fundoSom.Parar();
            lock (acordeSom) acordeSom.Parar();
            SoltarApps(abrindo != null);
            if (sobre != null && Janelas.IsWindow(jogoAtras))
                SetForegroundWindow(jogoAtras);
            if (!praWindows && Janelas.IsWindow(vivo))
            {
                if (Janelas.IsIconic(vivo))
                    Janelas.Restaurar(vivo);
                SetForegroundWindow(vivo);
            }
        };
    }
    Point mouse;
    bool mouseVisto;
    DateTime mouseAndou;
    // Aplicativos ficam um pouco separados dos jogos; quem vem depois do escolhido abre espaco para a capa
    // maior.
    double Lugar(int i, int s)
    {
        return i * (LARG + VAO) + (i > s ? LARGA - LARG : 0) + (fichas[i].App != null ? 30 : 0);
    }
    static Rectangle Sombra(Point a, Point b, double[] onde, byte[] quanto)
    {
        var g = new LinearGradientBrush { StartPoint = a, EndPoint = b };
        for (int i = 0; i < onde.Length; i++)
            g.GradientStops.Add(new GradientStop(Color.FromArgb(quanto[i], CHAO.R, CHAO.G, CHAO.B), onde[i]));
        return new Rectangle { Width = 1920, Height = 1080, Fill = g, IsHitTestVisible = false };
    }

    // Abertura: um relogio so para o filme, e o preparo entra conforme acontece.
    void Abrir()
    {
        var a = abertura;
        float ga = Toque.Ganho;
        if (pg.Abertura == "nenhuma")
            ga = 0;
        else if (ComMinha)
        {
            TocarMinha();
            ga = 0;
        }
        if (ga > 0)
        {
            float[] ac = null;
            ThreadPool.QueueUserWorkItem(
                _ => ac = Onda.Acorde());
            a.TocarLogo = () =>
            {
                var v = ac;
                if (v != null)
                    ThreadPool.QueueUserWorkItem(
                        _ =>
                        { lock (acordeSom) if (abertura == a) acordeSom.Tocar(v, ga); });
            };
        } // o acorde fica pronto antes: calcular na hora travava a tela por um quarto de segundo
        try
        {
            if (ga > 0)
                fundoSom.Tocar(pg.Abertura == "calma" ? Onda.Calma() : Onda.Fundo(a.Sinos()), ga);
        }
        catch (OutOfMemoryException)
        {
        }
        ctl.EmUso();
        filmeTudo.Restart();
        CompositionTarget.Rendering += Filme;
        if (Efeitos.Leve >= 2)
            Apressar(); // PC sem folga: a abertura vai direto ao fim
    }
    void Filme(object s, EventArgs e)
    {
        if (abertura == null)
            return;
        var rt = ((RenderingEventArgs)e).RenderingTime;
        if (rt == filmeR)
            return;
        double de = filmeR == TimeSpan.Zero ? 0 : (rt - filmeR).TotalSeconds;
        filmeR = rt;
        filmeN++; // hora do quadro na tela, nao a do relogio: o passo fica sempre igual
        if (filmeN > 5)
            Reparar(de);
        if (filmeN > 5 && de > filmePior)
        {
            filmePior = de;
            filmeOnde = filmeT;
        }
        double t = filmeT += Math.Min(0.05, de) * (pressa ? 3 : 1);
        abertura.Etapas(preparo, t);
        abertura.Quadro(t);
        if (abertura.Saindo && casa.Opacity == 0)
        {
            casa.Opacity = 1;
            Anima(frente, OpacityProperty, 1, 1100);
            Cascata();
        }
        if (abertura.Acabou)
            FimDaAbertura();
    }
    // Um botao na abertura: ela corre ate o fim, com a logo indo para o lugar. O segundo corta.
    TimeSpan filmeR;
    double filmeT, filmePior, filmeOnde;
    int filmeN;
    readonly Stopwatch filmeTudo = new Stopwatch();
    bool pressa;
    void Apressar()
    {
        if (abertura == null)
            return;
        if (pressa)
        {
            FimDaAbertura();
            return;
        }
        pressa = true;
        abertura.Pular();
        fundoSom.Parar();
    }
    void FimDaAbertura()
    {
        try
        {
            Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.Normal;
        }
        catch (Exception)
        {
        }
        Casca.Pronto();
        AquecerDepois();
        var tl = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        tl.Tick += (x, y) =>
        {
            if ((DateTime.Now - mexeu).TotalSeconds < 1.5)
                return;
            tl.Stop();
            GC.Collect(2, GCCollectionMode.Forced, false);
        };
        tl.Start(); // o filme em 3D ocupa muita memoria; devolve sem travar a tela
        var a = abertura;
        if (a == null)
            return;
        abertura = null;
        if (filmeN > 30)
            try
            {
                File.WriteAllText(IOPath.Combine(dir, "abertura.txt"),
                                  (filmeN / filmeTudo.Elapsed.TotalSeconds).ToString("0") +
                                      " quadros por segundo; maior espera " +
                                      (filmePior * 1000).ToString("0") + " ms, aos " +
                                      filmeOnde.ToString("0.0") + " s");
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        CompositionTarget.Rendering -= Filme;
        mexeu = DateTime.Now;
        casa.Opacity = marca.Opacity = 1;
        if (a.Acabou)
        {
            raiz.Children.Remove(a);
            if (frente.Opacity == 0)
            {
                Anima(frente, OpacityProperty, 1, 400);
                Cascata();
            }
            return;
        }
        fundoSom.Parar();
        lock (acordeSom) acordeSom.Parar();
        Anima(frente, OpacityProperty, 1, 520);
        Cascata();
        a.IsHitTestVisible = false;
        var some = new DoubleAnimation(0, TimeSpan.FromMilliseconds(420));
        some.Completed += (x, y) => raiz.Children.Remove(a);
        a.BeginAnimation(OpacityProperty, some);
    }

    // Limita apenas a textura decorativa. Nunca muda a resolução do monitor ou do jogo.
    static int LarguraTextura(int alvo, int w, int h, int altura, string modoVisual)
    {
        double largura = altura * Math.Max(16.0 / 9, (double)w / h);
        if (modoVisual == "completos") largura *= 1.06;
        else largura = Math.Min(largura, modoVisual == "leves" ? 1600 : 2560);
        return Math.Max(1, Math.Min(alvo, (int)Math.Ceiling(largura)));
    }
    static long BytesArte(BitmapSource b)
    {
        return (long)b.PixelWidth * b.PixelHeight * 4;
    }
    void RetirarArte(string chave)
    {
        imagens.Remove(chave);
        ordemImagens.Remove(chave);
    }
    BitmapImage Img(string f, int larg)
    {
        if (string.IsNullOrEmpty(f)) return null;
        var k = f + "|" + larg;
        BitmapImage b;
        lock (imagens)
        {
            if (imagens.TryGetValue(k, out b))
            {
                ordemImagens.Remove(k);
                ordemImagens.AddLast(k);
                return b;
            }
        }
        try
        {
            using (var s = File.OpenRead(f))
            {
                // Ampliar no desenho, nunca reservar uma textura maior do que o arquivo.
                var info = BitmapDecoder.Create(s, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0];
                int w = info.PixelWidth, h = info.PixelHeight;
                if (w <= 0 || h <= 0) return null;
                int alvo = larg <= 0 ? w : Math.Min(w, larg);
                if (larg >= 1920)
                    alvo = LarguraTextura(alvo, w, h, AltTela, Efeitos.Modo);
                s.Position = 0;
                b = new BitmapImage();
                b.BeginInit();
                b.CacheOption = BitmapCacheOption.OnLoad;
                b.DecodePixelWidth = Math.Max(1, alvo);
                b.StreamSource = s;
                b.EndInit();
                b.Freeze();
            }
        }
        catch (Exception) { return null; }
        lock (imagens)
        {
            BitmapImage outra;
            if (imagens.TryGetValue(k, out outra)) return outra;
            long total = BytesArte(b);
            if (total > LimiteArtes) return b;
            total += imagens.Values.Sum(x => BytesArte(x));
            while ((imagens.Count >= MAX_IMAGENS || total > LimiteArtes) && ordemImagens.Count > 0)
            {
                string velha = ordemImagens.First.Value;
                total -= BytesArte(imagens[velha]);
                RetirarArte(velha);
            }
            ordemImagens.AddLast(k);
            imagens[k] = b;
        }
        return b;
    }
    int PesoDasImagens()
    {
        lock (imagens) return (
            int)(imagens.Values.Where(x => x != null).Sum(x => (long)x.PixelWidth * x.PixelHeight * 4) /
                 1048576);
    }
    // A logo da Steam vem com borda vazia: corta, para ela alinhar com o resto.
    BitmapSource Logo(string f)
    {
        if (f == null)
            return null;
        BitmapSource b;
        lock (limpas) if (limpas.TryGetValue(f, out b)) return b;
        b = Img(f, Pontos(f, 640, 560));
        if (b != null)
            try
            {
                var c = new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0);
                int w = c.PixelWidth, h = c.PixelHeight, x0 = w, y0 = h, x1 = -1, y1 = -1;
                int linhas = Math.Max(1, 16384 / w);
                var p = new byte[w * linhas * 4];
                for (int top = 0; top < h; top += linhas)
                {
                    int n = Math.Min(linhas, h - top);
                    c.CopyPixels(new Int32Rect(0, top, w, n), p, w * 4, 0);
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < w; x++)
                            if (p[(y * w + x) * 4 + 3] > 24)
                            {
                                if (x < x0) x0 = x;
                                if (x > x1) x1 = x;
                                if (top + y < y0) y0 = top + y;
                                y1 = top + y;
                            }
                }
                if (x1 > x0 && y1 > y0)
                {
                    b = new CroppedBitmap(c, new Int32Rect(x0, y0, x1 - x0 + 1, y1 - y0 + 1));
                    b.Freeze();
                }
            }
            catch (Exception)
            {
            }
        if (b != null) lock (limpas)
        {
            if (limpas.Count >= 12 && !limpas.ContainsKey(f)) limpas.Remove(limpas.Keys.First());
            limpas[f] = b;
        }
        return b;
    }
    // Arte da tela inteira: a do dobro do tamanho, se ja foi buscada, ou a que a Steam guarda no PC.
    // Lida so depois que a janela ja sabe o tamanho verdadeiro da tela: antes disso o Windows responde com a
    // tela encolhida pelo zoom dele.
    static int LARGURA
    {
        get { return Math.Min(3840, Math.Max(1920, AltTela * 31 / 10)); }
    }
    public static bool Em4K;
    static int AltTela
    {
        get {
            return Em4K ? 2160 : GetSystemMetrics(1);
        }
    } // Em4K: so os testes ligam
    static double Vezes
    {
        get {
            return Math.Min(2, Math.Max(1, AltTela / 1080.0));
        }
    } // 1 em Full HD, 2 em 4K
    // Quantos pontos carregar de uma imagem que ocupa "ocupa" pontos em Full HD. Nunca mais do que ela tem:
    // so gastaria memoria.
    public static int Pontos(string f, int hoje, int ocupa)
    {
        int quer = (int)Math.Ceiling(ocupa * Vezes);
        if (quer <= hoje)
            return hoje;
        try
        {
            using (var s = File.OpenRead(f)) return Math.Max(
                hoje, Math.Min(quer, BitmapDecoder
                                         .Create(s, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None)
                                         .Frames[0]
                                         .PixelWidth));
        }
        catch (Exception)
        {
            return hoje;
        }
    }
    static RenderTargetBitmap Folha(double w, double h)
    {
        int v = Em4K ? 2 : 1;
        return new RenderTargetBitmap((int)w * v, (int)h * v, 96 * v, 96 * v, PixelFormats.Pbgra32);
    } // papel das fotos de teste
    string Melhor(Ficha f)
    {
        if (f.Fundo == null)
            return null;
        var g = Artes.Arq(dir, Ficha.Numero(f.G));
        return File.Exists(g) ? g : f.Fundo;
    }
    BitmapImage Fundo(Ficha f)
    {
        return Img(Melhor(f), LARGURA) ?? Img(f.Fundo, LARGURA);
    }
    // So os vizinhos ficam prontos na memoria: a troca nao da tranco e as artes grandes nao se acumulam.
    volatile int perto;
    void Vizinhos()
    {
        int s = sel, vez = ++perto;
        if (s < 0 || s >= fichas.Count) return;
        var selecionada = fichas[s];
        if (wpAtivo != null) return;
        // No automático só a arte em uso precisa de textura em tamanho de tela.
        int raio = Efeitos.Modo == "completos" ? 1 : 0;
        int inicio = Math.Max(0, s - raio);
        var vizinhas = fichas.GetRange(inicio, Math.Min(fichas.Count, s + raio + 1) - inicio);
        int larguraArte = LARGURA;
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                var fica = new HashSet<string>();
                foreach (var vizinha in vizinhas)
                    {
                        if (vez != perto)
                            return;
                        var a = Melhor(vizinha);
                        if (a == null)
                            continue;
                        if (vizinha != selecionada)
                        {
                            Img(a, larguraArte);
                            if (vez != perto) return;
                            Logo(vizinha.Logo);
                        }
                        fica.Add(a + "|" + larguraArte);
                    }
                if (vez != perto) return;
                if (selecionada.Fundo != null) TomDe(selecionada);
                if (vez != perto) return;
                lock (imagens) foreach (var k in imagens.Keys
                                            .Where(k => k.EndsWith("|" + larguraArte) && !fica.Contains(k))
                                            .ToList()) RetirarArte(k);
            });
    }
    // Busca na Steam, uma vez so, as artes grandes que faltam. Sem internet, fica com as do PC.
    void Adiantar()
    {
        var pendentes = fichas.Where(x => x.Fundo != null).ToArray();
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                foreach (var f in pendentes)
                    if (Artes.Buscar(dir, Ficha.Numero(f.G)))
                    {
                        var x = f;
                        Dispatcher.BeginInvoke((Action)(() =>
                                                        {
                                                            if (sel >= 0 && sel < fichas.Count && fichas[sel] == x &&
                                                                wpAtivo == null && (assenta == null || !assenta.IsEnabled))
                                                            {
                                                                TrocarFundo(x, 0, false);
                                                            }
                                                        }));
                    }
            });
    }
    // Cobre a tela sem esticar, com o personagem um pouco para a direita, longe da logo.
    static void Encaixar(Image im)
    {
        var b = im.Source as BitmapSource;
        if (b == null)
            return;
        double e = Math.Max(1920.0 / b.PixelWidth, 1080.0 / b.PixelHeight);
        im.Width = b.PixelWidth * e;
        im.Height = b.PixelHeight * e;
        Por(im, -(im.Width - 1920) * 0.4, -(im.Height - 1080) * 0.25);
    }
    // A mesma cor que a janela usa: sai da arte do jogo.
    static Color CorDa(string f)
    {
        try
        {
            using (var i = System.Drawing.Image.FromFile(f))
            {
                var d = Forma.Brilho(Forma.CorDaArte(i));
                return Color.FromRgb(d.R, d.G, d.B);
            }
        }
        catch (Exception)
        {
            return Color.FromRgb(213, 199, 181);
        }
    }
    static Color Cor(Ficha f)
    {
        if (f.G.Titulo == "Xbox")
            return Color.FromRgb(16, 100, 38);
        Olhar(f);
        if (f.Tinta != null)
            return f.Tinta.Value;
        return new[] { Color.FromRgb(44, 62, 110), Color.FromRgb(96, 58, 34),
                       Color.FromRgb(30, 84, 84) }[Math.Abs(f.G.Nome.Sum(c => (int)c)) % 3];
    }

    // Icone do jogo sem arte: diz a cor dele, e se e bom o bastante para aparecer grande. Icone pequeno
    // esticado fica borrado, entao so o nome aparece.
    static void Olhar(Ficha f)
    {
        if (f.Vista)
            return;
        f.Vista = true;
        if (f.Fundo != null && f.Capa != null)
            return;
        var b = Icone(f) as BitmapSource;
        if (b == null)
            return;
        f.Figura = b;
        f.Nitida = Nitido(b);
        var c = new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0);
        int w = c.PixelWidth, h = c.PixelHeight;
        var p = new byte[w * h * 4];
        c.CopyPixels(p, w * 4, 0);
        double r = 0, g = 0, a = 0, n = 0;
        for (int i = 0; i < p.Length; i += 16)
        {
            int mx = Math.Max(p[i], Math.Max(p[i + 1], p[i + 2])),
                mn = Math.Min(p[i], Math.Min(p[i + 1], p[i + 2]));
            if (p[i + 3] < 200 || mx - mn < 70)
                continue;
            a += p[i];
            g += p[i + 1];
            r += p[i + 2];
            n++;
        }
        if (n < w * h / 80.0)
            return;
        double e = 104 / Math.Max(r, Math.Max(g, a));
        f.Tinta = Color.FromRgb((byte)(r * e), (byte)(g * e), (byte)(a * e));
    }
    static bool Nitido(BitmapSource b)
    {
        var c = new FormatConvertedBitmap(b, PixelFormats.Pbgra32, null, 0);
        int w = c.PixelWidth, h = c.PixelHeight, n = 0;
        if (w < 128)
            return false;
        var p = new byte[w * h * 4];
        c.CopyPixels(p, w * 4, 0);
        for (int y = 0; y < h; y++)
            for (int x = 1; x < w; x++)
            {
                int i = (y * w + x) * 4;
                if (Math.Abs(p[i] - p[i - 4]) > 80 || Math.Abs(p[i + 1] - p[i - 3]) > 80 ||
                    Math.Abs(p[i + 2] - p[i - 2]) > 80)
                    n++;
            }
        return n > h / 2;
    }

    Capa NovaCapa(Ficha f)
    {
        var c = new Capa { G = new Grid { Width = LARGA, Height = ALT, Opacity = 0.75,
                                          Clip = new RectangleGeometry(new Rect(0, 0, LARGA, ALT), 15, 15) },
                           T = new TranslateTransform(),
                           E = new ScaleTransform(LARG / LARGA, LARG / LARGA, 0, ALT) };
        var tg = new TransformGroup();
        tg.Children.Add(c.E);
        tg.Children.Add(c.T);
        c.G.RenderTransform = tg;
        c.G.Background = new LinearGradientBrush(Cor(f), Color.FromRgb(35, 24, 21), 75);
        var img = Img(f.Capa, f.Capa == null ? 400 : Pontos(f.Capa, 400, (int)LARGA));
        if (img != null)
            c.G.Children.Add(new Image { Source = img, Stretch = Stretch.UniformToFill,
                                         HorizontalAlignment = HorizontalAlignment.Center });
        else
        {
            Olhar(f);
            var ic = f.Nitida ? f.Figura : null;
            var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            if (ic != null)
                p.Children.Add(
                    new Image { Source = ic, Width = 86, Height = 86, Margin = new Thickness(0, 0, 0, 18) });
            else
            {
                var le = Texto(104, FontWeights.Bold);
                le.Text = Inicial(f.G.Titulo);
                le.Opacity = 0.9;
                le.TextAlignment = TextAlignment.Center;
                le.Margin = new Thickness(0, -20, 0, 2);
                p.Children.Add(le);
            }
            var t = Texto(22, FontWeights.SemiBold);
            t.Text = NomeBonito(f.G.Titulo);
            t.TextWrapping = TextWrapping.Wrap;
            t.TextAlignment = TextAlignment.Center;
            t.Margin = new Thickness(10, 0, 10, 0);
            p.Children.Add(t);
            c.G.Children.Add(p);
        }
        c.G.Children.Add(new Border { BorderBrush = B(34, 255), BorderThickness = new Thickness(1),
                                      CornerRadius = new CornerRadius(15) });
        return c; // a linha fina segura as capas escuras
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int PrivateExtractIconsW(string f, int i, int l, int a, IntPtr[] h, int[] id, int n,
                                           int fl);
    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr h);
    static ImageSource Icone(Ficha f)
    {
        try
        {
            var exe = f.Icone != null ? f.Icone : f.G.Onde != null ? f.G.Onde() : f.G.Abrir;
            if (!File.Exists(exe))
                return null;
            var h = new IntPtr[1];
            if (PrivateExtractIconsW(exe, 0, 256, 256, h, new int[1], 1, 0) == 1 && h[0] != IntPtr.Zero)
                try
                {
                    var g = Imaging.CreateBitmapSourceFromHIcon(h[0], Int32Rect.Empty,
                                                                BitmapSizeOptions.FromEmptyOptions());
                    g.Freeze();
                    return g;
                }
                finally
                {
                    DestroyIcon(h[0]);
                }
            using (var i = System.Drawing.Icon.ExtractAssociatedIcon(exe))
            {
                var s = Imaging.CreateBitmapSourceFromHIcon(i.Handle, Int32Rect.Empty,
                                                            BitmapSizeOptions.FromEmptyOptions());
                s.Freeze();
                return s;
            }
        }
        catch (Exception)
        {
            return null;
        }
    }

    static readonly IEasingFunction freia = Seda.Pronta();
    static void Anima(IAnimatable e, DependencyProperty p, double v, int ms)
    {
        e.BeginAnimation(
            p, new DoubleAnimation(v, TimeSpan.FromMilliseconds(Calmo ? 0 : ms)) { EasingFunction = freia });
    }
    void Ir(int k, bool ja = false)
    {
        if (fichas.Count == 0)
        {
            if (assenta != null) assenta.Stop();
            ++perto;
            return;
        }
        int antes = sel;
        sel = Math.Max(0, Math.Min(fichas.Count - 1, k));
        var f = fichas[sel];
        int ms = ja ? 0 : 420;
        double lado = sel >= antes ? 24 : -24;
        for (int i = 0; i < capas.Count; i++)
        {
            var c = capas[i];
            bool s = i == sel;
            Levar(c.MX, Lugar(i, sel), ja);
            if (!s && i != antes && !ja)
                continue;
            Levar(c.ME, s ? 1 : LARG / LARGA, ja);
            Anima(c.G, OpacityProperty, s ? 1 : 0.75, ms);
        }
        Levar(mAnda, Lugar(sel, sel), ja);
        double max = Math.Max(0, Lugar(fichas.Count - 1, sel) + (sel == fichas.Count - 1 ? LARGA : LARG) -
                                     (1920 - 2 * X0));
        rolagemAlvo = -Math.Min(max, Math.Max(0, sel - 4) * (LARG + VAO));
        Levar(mRola, rolagemAlvo, ja);
        // Passando depressa, a arte de tras e os textos esperam a pessoa parar: piscar um por um cansa a
        // vista.
        if (assenta == null)
        {
            assenta = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(170) };
            assenta.Tick += (s, e) =>
            {
                assenta.Stop();
                if (sel >= 0 && sel < fichas.Count) Assentar(fichas[sel], assentaLado, false);
            };
        }
        assenta.Stop();
        bool corre = !ja && (DateTime.Now - andou).TotalMilliseconds < 200;
        andou = DateTime.Now;
        assentaLado = lado;
        if (corre)
        {
            Anima(bloco, OpacityProperty, 0, 140);
            assenta.Start();
        }
        else
            Assentar(f, lado, ja);
    }
    DispatcherTimer assenta;
    DateTime andou;
    double assentaLado;
    void TrocarFundo(Ficha f, double lado, bool ja)
    {
        if (wpAtivo != null)
        {
            fundoA.Source = null;
            fundoB.Source = null;
            return;
        }
        var nova = usaA ? fundoB : fundoA;
        var velha = usaA ? fundoA : fundoB;
        usaA = !usaA;
        nova.BeginAnimation(OpacityProperty, null);
        nova.Opacity = 0;
        nova.Source = Fundo(f);
        Encaixar(nova);
        // A opacidade do conjunto não cai no meio da troca. A imagem anterior cobre
        // a tela até a próxima ficar opaca, mesmo se a direção da fila mudar.
        Panel.SetZIndex(velha, 0);
        Panel.SetZIndex(nova, 1);
        artesDaFila.Opacity = FORCA[pg.Fundo];
        bool animar = !ja && !Calmo;
        velha.BeginAnimation(OpacityProperty, null);
        velha.Opacity = animar && velha.Source != null ? 1 : 0;
        if (!animar)
        {
            nova.Opacity = nova.Source == null ? 0 : 1;
            velha.Source = null;
        }
        else if (nova.Source == null)
            Anima(velha, OpacityProperty, 0, 240);
        else
        {
            var mostrar = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(170)) { EasingFunction = freia };
            mostrar.Completed += (s, e) =>
            {
                if (Panel.GetZIndex(velha) == 0)
                {
                    velha.Opacity = 0;
                    velha.Source = null;
                }
            };
            nova.BeginAnimation(OpacityProperty, mostrar);
        }
        var zoom = zoomAgora = new ScaleTransform(1, 1, 960 + (nova.Width - 1920) * 0.4, 460);
        var passo = new TranslateTransform();
        var tg = new TransformGroup();
        if (nova.Source != null)
        {
            tg.Children.Add(zoom);
            tg.Children.Add(passo);
        }
        nova.RenderTransform = tg;
        LargarZoom();
        if (!Calmo && nova.Source != null && Efeitos.Modo == "completos")
        {
            foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty })
                doZoom.Add(Volta(zoom, p,
                                 new DoubleAnimation(1.015, 1.055, TimeSpan.FromSeconds(20)) {
                                     AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever,
                                     EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                                 }));
        }
        if (!ja && !Calmo)
            passo.BeginAnimation(
                TranslateTransform.XProperty,
                new DoubleAnimation(lado / 2, 0, TimeSpan.FromMilliseconds(760)) { EasingFunction = freia });
    }
    void Assentar(Ficha f, double lado, bool ja)
    {
        TrocarFundo(f, lado, ja);
        CorDaMoldura(f);
        bool sem = wpAtivo == null && (usaA ? fundoA : fundoB).Source == null;
        casa.Background = sem ? (Brush) new RadialGradientBrush(new GradientStopCollection {
            new GradientStop(Mescla(CHAO, Cor(f), 0.8), 0), new GradientStop(CHAO, 1)
        }) { Center = new Point(0.68, 0.44), GradientOrigin = new Point(0.68, 0.44), RadiusX = 0.6,
                                RadiusY = 0.8 }
                              : new SolidColorBrush(CHAO);
        if (sem)
        {
            Olhar(f);
            grande.Source = f.Nitida ? f.Figura : null;
        }
        Anima(grande, OpacityProperty, sem ? 1 : 0, ja ? 0 : 300);
        SemArte(f, sem, ja);
        var l = Logo(f.Logo);
        logo.Source = l;
        titulo.Text = l == null ? NomeBonito(f.G.Titulo) : "";
        Detalhe();
        Tingir(f, ja ? 0 : 500);
        if (!ja && !Calmo)
        {
            entra.BeginAnimation(
                TranslateTransform.XProperty,
                new DoubleAnimation(lado, 0, TimeSpan.FromMilliseconds(480)) { EasingFunction = freia });
            bloco.BeginAnimation(
                OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(420)) { EasingFunction = freia });
        }
        else
            Anima(bloco, OpacityProperty, 1, 0);
        Vizinhos();
    }
    static Color Mescla(Color a, Color b, double k)
    {
        return Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k),
                             (byte)(a.B + (b.B - a.B) * k));
    }
    void Detalhe()
    {
        Placar(fichas[sel]);
        MontarAcoes();
    }

    // Desenho dos botoes: simbolos do PlayStation ou letras do Xbox, conforme o controle ligado.
    FrameworkElement Botao(Tecla t)
    {
        return Desenhar(t, ctl.Sony || !ctl.Ligado);
    }
    static FrameworkElement Desenhar(Tecla t, bool ps)
    {
        var g = new Grid { Width = 40, Height = 40, Margin = new Thickness(0, 0, 11, 0) };
        if (t == Tecla.PS || t == Tecla.L1 || t == Tecla.R1 || t == Tecla.Opcoes || t == Tecla.Criar ||
            t == Tecla.L3 || t == Tecla.L2 || t == Tecla.R2)
        {
            var n = t == Tecla.PS       ? (ps ? "PS" : "XBOX")
                    : t == Tecla.L2     ? (ps ? "L2" : "LT")
                    : t == Tecla.R2     ? (ps ? "R2" : "RT")
                    : t == Tecla.L3     ? (ps ? "L3" : "LS")
                    : t == Tecla.L1     ? (ps ? "L1" : "LB")
                    : t == Tecla.R1     ? (ps ? "R1" : "RB")
                    : t == Tecla.Opcoes ? (ps ? "OPTIONS" : "MENU")
                                        : (ps ? "CREATE" : "VIEW");
            g.Width = n.Length > 2 ? 104 : 54;
            var x = Texto(17, FontWeights.Bold);
            x.Text = n;
            x.HorizontalAlignment = HorizontalAlignment.Center;
            x.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(new Border { CornerRadius = new CornerRadius(10), BorderBrush = B(170, 255),
                                        BorderThickness = new Thickness(1.5), Height = 34,
                                        Background = new SolidColorBrush(Color.FromArgb(170, 42, 29, 26)),
                                        Child = x });
            return g;
        }
        g.Children.Add(new Ellipse { Fill = B(18, 255), Stroke = B(125, 255), StrokeThickness = 1.5 });
        if (t == Tecla.Baixo)
        {
            g.Children.Add(new Path { Data = Geometry.Parse("M13,16 L20,25 L27,16 Z"), Fill = Calor.Creme });
            return g;
        }
        if (t == Tecla.Dir)
        {
            g.Children.Add(new Path { Data = Geometry.Parse("M16,13 L25,20 L16,27 Z"), Fill = Calor.Creme });
            return g;
        }
        if (t == Tecla.Cima)
        {
            g.Children.Add(new Path { Data = Geometry.Parse("M20,9 L26,17 H14 Z M20,31 L26,23 H14 Z"),
                                      Fill = Calor.Creme });
            return g;
        }
        if (!ps)
        {
            var x = Texto(22, FontWeights.Bold);
            x.Text = t == Tecla.Ok ? "A" : t == Tecla.Voltar ? "B" : t == Tecla.Quadrado ? "X" : "Y";
            x.HorizontalAlignment = HorizontalAlignment.Center;
            x.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(x);
            return g;
        }
        var d = t == Tecla.Ok         ? "M13,13 L27,27 M27,13 L13,27"
                : t == Tecla.Voltar   ? "M20,11.5 A8.5,8.5 0 1 1 19.99,11.5 Z"
                : t == Tecla.Quadrado ? "M12.5,12.5 H27.5 V27.5 H12.5 Z"
                                      : "M20,10.5 L29,26 H11 Z";
        g.Children.Add(new Path { Data = Geometry.Parse(d), Stroke = Calor.Creme, StrokeThickness = 2.6,
                                  StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round,
                                  StrokeEndLineCap = PenLineCap.Round });
        return g;
    }
    void Dica(Panel p, Tecla t, string s, bool fim = false)
    {
        var g = Lado();
        g.Background = Brushes.Transparent;
        g.Margin = new Thickness(0, 0, fim ? 0 : 30, 0);
        var b = Botao(t);
        b.LayoutTransform = new ScaleTransform(0.78, 0.78);
        g.Children.Add(b);
        var x = Texto(s, 20, FontWeights.Normal, Color.FromRgb(238, 224, 206));
        x.VerticalAlignment = VerticalAlignment.Center;
        x.Margin = new Thickness(0, 0, 0, 2);
        g.Children.Add(x);
        g.MouseLeftButtonUp += (o, e) =>
        {
            e.Handled = true;
            Usar(t);
        };
        p.Children.Add(g);
    }
    // Em cima da capa escolhida: o botao do controle e o que ele faz. A capa nunca inicia o jogo: abre a
    // pagina dele, e o Jogar de la e que inicia.
    readonly Border chamada =
        new Border { Height = 46, Margin = new Thickness(9, 0, 9, 10), CornerRadius = new CornerRadius(23),
                     Background = Calor.Aceso, VerticalAlignment = VerticalAlignment.Bottom };
    string chamadaDe;
    string AoAbrir
    {
        get {
            return EhVivo(fichas[sel]) ? "Voltar ao jogo" : "Ver o jogo";
        }
    }
    DateTime escolheu;
    // O botao de confirmar num disco escuro, para aparecer em cima do que esta aceso.
    Grid Disco()
    {
        var d = new Grid();
        d.Children.Add(new Ellipse { Width = 40, Height = 40, Fill = new SolidColorBrush(CHAO) });
        var b = Botao(Tecla.Ok);
        b.Margin = new Thickness(0);
        d.Children.Add(b);
        d.LayoutTransform = new ScaleTransform(0.8, 0.8);
        return d;
    }
    void Chamar()
    {
        if (fichas.Count == 0)
            return;
        var k = AoAbrir + (ctl.Sony || !ctl.Ligado);
        if (k == chamadaDe)
            return;
        chamadaDe = k;
        moldura.Child = chamada;
        var disco = Disco();
        disco.Margin = new Thickness(0, 0, 10, 0);
        var p = Lado();
        p.Children.Add(disco);
        var t = Texto(AoAbrir, 21, FontWeights.SemiBold, CHAO);
        t.VerticalAlignment = VerticalAlignment.Center;
        t.Margin = new Thickness(0, 0, 6, 2);
        p.Children.Add(t);
        chamada.Child = new Viewbox { Child = p, StretchDirection = StretchDirection.DownOnly,
                                      Margin = new Thickness(8, 0, 8, 0),
                                      HorizontalAlignment = HorizontalAlignment.Center,
                                      VerticalAlignment = VerticalAlignment.Center };
    }
    void Dicas()
    {
        Chamar();
        dicas.Children.Clear();
        bool jogo = fichas.Count > 0;
        if (jogo || andar == 2)
            Dica(dicas, Tecla.Ok,
                 jogo && andar == 1                 ? AoAbrir
                 : jogo && andar == 0 && iAcao == 0 ? acoes[0].Nome
                                                    : "Escolher");
        if (vivo != IntPtr.Zero && !(jogo && andar == 1 && EhVivo(fichas[sel])))
            Dica(dicas, Tecla.PS, "Voltar ao jogo");
        if (jogo && andar == 1 && !Tela.Uma)
            Dica(dicas, Tecla.Triangulo, "Trocar tela");
        if (andar == 1 || !jogo)
            Dica(dicas, Tecla.Opcoes, "Energia", true);
        else
            Dica(dicas, Tecla.Voltar, "Jogos", true);
        CaberDicas();
    }
    // Barra cheia de atalhos ou idioma comprido: as dicas mais obvias saem antes de encostar na barra.
    public static int Tirar(double barra, double[] d, double cabe)
    {
        int n = 0;
        while (n < d.Length && barra + d.Skip(n).Sum() + 36 > cabe)
            n++;
        return n;
    }
    void CaberDicas()
    {
        var doca = telaAtalhos.Children.OfType<Border>().FirstOrDefault();
        if (doca == null)
            return;
        var tudo = new Size(9999, 9999);
        doca.Measure(tudo);
        foreach (UIElement e in dicas.Children)
            e.Measure(tudo);
        int n =
            Tirar(doca.DesiredSize.Width - 9,
                  dicas.Children.Cast<UIElement>().Select(e => e.DesiredSize.Width).ToArray(), 1920 - 2 * X0);
        if (n > 0)
            dicas.Children.RemoveRange(0, n);
    }
    void VerDicas(bool sim)
    {
        if (dicasVisiveis == sim)
            return;
        dicasVisiveis = sim;
        Anima(dicas, OpacityProperty, sim ? 1 : 0, sim ? 200 : 700);
    }

    // No alto fica so a hora. O resto aparece quando ha algo para saber.
    StackPanel pilha;
    System.Windows.Shapes.Rectangle pilhaCarga;
    TextBlock pilhaTexto;
    void Pilha(Carga c)
    {
        bool sim = c.Nivel >= 0;
        pilha.Visibility = sim ? Visibility.Visible : Visibility.Collapsed;
        if (!sim)
            return;
        pilhaTexto.Text = c.Texto;
        pilhaCarga.Width = 22.0 * Math.Max(6, c.Nivel) / 100;
        pilhaCarga.Fill = c.Baixa ? new SolidColorBrush(AVISO) : Calor.Creme;
    }
    void Relogio()
    {
        Bateria.Atualizar(ctl);
        Pilha(Bateria.Agora);
        hora.Text = HoraDe(DateTime.Now, pg.Data);
        if (horaApps != null)
            horaApps.Text = DateTime.Now.ToString("HH:mm");
        bool fim = preparo.ContainsKey(Preparo.FIM), ruim = preparo.Values.Any(x => !x.Value);
        bool quente = Placa.Leitura > 0 && Placa.Temp >= 85;
        estado.Text = quente                                    ? "Placa de vídeo a " + Placa.Temp + " °C"
                      : !fim                                    ? "Preparando o PC"
                      : preparo[Preparo.FIM].Key != "PC pronto" ? preparo[Preparo.FIM].Key
                      : ruim                                    ? "Um ajuste do Windows não deu certo"
                                                                : "";
    }
    void Tique()
    {
        Ritmo();
        AtualizarLuz();
        if (tique % 30 == 0)
            EsconderRato();
        if (minha != null || pg.Segue)
            OlharMinha();
        if (sonyAntes != ctl.Sony || ligadoAntes != ctl.Ligado)
            TrocouControle();
        if (SemSteam.Ativo && tique % 4 == 0 && SemSteam.Passo() && !dentro)
        {
            Topmost = true;
            Frente();
        }
        if (dentro)
        {
            tique++;
            return;
        }
        if (tique % 36000 == 900)
            OlharNova();
        if (achar != null && tique % 12 == 0)
            Procurar();
        if (dentro)
            return;
        if (!preparo.ContainsKey(Preparo.FIM) && tique % 8 == 0)
        {
            preparo = Preparo.Ler(dir);
            if (preparo.ContainsKey(Preparo.FIM))
                Relogio();
        }
        if (tique++ % 60 == 0)
        {
            Relogio();
            Baixas();
            if (modo == "saude")
            {
                Placa.Atualizar();
                med.Ler();
                Numeros();
            }
            else if (modo == "" && !dormindo && abertura == null && abrindo == null && tique % 300 < 60)
                Notas();
        }
        if (tique % 10 == 0)
            Adotar();
        if (tique % 15 == 0 && !dormindo && abertura == null && abrindo == null && fichas.Count > 0 &&
            (tique % 60 == 0 || (DateTime.Now - mexeu).TotalSeconds < 3))
        {
            OlharMusica();
            OlharApps();
            if (modo == "")
                OlharTelas();
        }
        if (tique % 600 == 1)
            Placa.Atualizar();
        if (abrindo != null && tique % 30 == 0)
        {
            VerAbriu();
            if (fechou || emSaida)
                return;
        }
        if (vivo != IntPtr.Zero && tique % 30 == 0)
            OlharVivo();
        if (lancMouse)
            return;
        if (querNovas && abertura == null && abrindo == null && modo == "" && !dormindo && IsActive &&
            (DateTime.Now - mexeu).TotalSeconds > 1.5)
        {
            VerNovidades();
            return;
        }
        if (querBib && abertura == null && abrindo == null && modo == "" && fichas.Count > 0)
        {
            querBib = false;
            VerBiblioteca();
            return;
        }
        if (dicasVisiveis && abertura == null && (DateTime.Now - mexeu).TotalSeconds > 4)
            VerDicas(false);
        if (VoltaSozinho())
            return;
        if (AvisoFone.Aberto)
        {
            ctl.Novas();
            return;
        }
        ctl.EmUso();
        var novas = ctl.Novas();
        if (IsActive && (abrindo == null || modo != ""))
            foreach (var t in novas)
            {
                SetThreadExecutionState(1 | 2);
                Receber(t);
            }
        else if (Coberto && modo == "abrindoapp" && novas.Contains(Tecla.Voltar))
        {
            Frente();
            Receber(Tecla.Voltar);
        }
        else if (!IsActive && abrindo != null && lancador == IntPtr.Zero && Topmost &&
                 palcoCancela != null && palcoCancela.IsVisible && novas.Contains(Tecla.Voltar))
        {
            CancelarJogo();
            Frente();
        }
        else if (!IsActive && !dentro && sobre == null && abrindo == null && achar == null && !foraSteam &&
                 novas.Contains(Tecla.PS) && !MenuDoJogoAtivo())
        {
            VoltarDeFora();
            Acordar();
            Topmost = true;
            Frente();
            VerCentral();
            deOnde = "";
        } // o Windows nao conta o controle como uso e apagaria a tela
        if (!dormindo && pg.Descanso != 2 && abrindo == null && abertura == null && modo == "" &&
            (DateTime.Now - mexeu).TotalMinutes >= pg.Espera)
            Dormir();
        else if (dormindo && tique % 30 == 0)
            Vitrine();
    }
    // Pegou o outro controle: os desenhos dos botoes mudam na hora.
    void TrocouControle()
    {
        sonyAntes = ctl.Sony;
        ligadoAntes = ctl.Ligado;
        MontarAcoes();
        AbasDaCasa();
        if (barraDicas != null)
            DicasDaBarra();
        if (tec != null)
            DicasDoTeclado();
        if (modo == "apps")
            MontarApps();
        else if (modo == "config")
            MarcarConfig(false);
        else if (modo == "capturas")
            MontarFotos();
        else if (modo == "biblioteca")
            MontarLivros();
        else if (modo == "trofeus")
            MontarTrofeus();
        else if (modo == "caminho")
            MontarCaminho();
        else if (modo == "jogo")
            MontarJogo();
        else if (modo == "testador")
        {
            prova = new ProvaControle { Sony = ctl.Sony || !ctl.Ligado };
            MontarTestador();
        }
    }
    [DllImport("kernel32.dll")]
    static extern uint SetThreadExecutionState(uint f);
    // Parado 5 minutos, escurece para nao marcar a TV. O primeiro toque so acorda.
    void Receber(Tecla t)
    {
        if (abertura != null)
        {
            if (t == Tecla.Ok || t == Tecla.Voltar || t == Tecla.Opcoes)
                Apressar();
            return;
        }
        bool d = dormindo;
        Acordar();
        if (!d)
            Usar(t);
    }
    void Acordar()
    {
        mexeu = DateTime.Now;
        VerDicas(true);
        if (dormindo)
        {
            dormindo = false;
            Anima(descanso, OpacityProperty, 0, 250);
            Tirar(200);
        }
    }
    static Tecla DaTecla(Key k)
    {
        switch (k)
        {
        case Key.Left:
            return Tecla.Esq;
        case Key.Right:
            return Tecla.Dir;
        case Key.Up:
            return Tecla.Cima;
        case Key.Down:
            return Tecla.Baixo;
        case Key.Enter:
        case Key.Space:
            return Tecla.Ok;
        case Key.Escape:
        case Key.Back:
            return Tecla.Voltar;
        case Key.T:
            return Tecla.Triangulo;
        case Key.S:
            return Tecla.Quadrado;
        case Key.Tab:
            return Tecla.L1;
        case Key.A:
            return Tecla.R1;
        case Key.O:
            return Tecla.Opcoes;
        case Key.PageUp:
            return Tecla.L2;
        case Key.PageDown:
            return Tecla.R2;
        }
        return Tecla.Nada;
    }
    void Usar(Tecla t)
    {
        if (modo == "testador")
        {
            if (t == Tecla.Voltar && (ctl.Bruto().Bot & 2) == 0)
                SairTestador();
            return;
        } // no testador os botoes so acendem; o teclado sai com Esc
        if (t == Tecla.PS)
        {
            if (sobre != null || achar != null || abrindo != null)
                return;
            if (dentro)
            {
                AbertosDoApp();
                return;
            }
            if (tecAberto)
                FecharTeclado();
            if (Retomar())
                return;
            if (vivo != IntPtr.Zero)
            {
                VoltarAoJogo();
                return;
            }
            if (modo == "abertos")
            {
                Toque.Tocar("voltar");
                SairCentral();
            }
            else
                VerCentral();
            return;
        }
        if (tecAberto)
        {
            NoTeclado(t);
            return;
        }
        if (dentro)
        {
            if (t == Tecla.Voltar && solta)
                SairDoApp();
            else if (t == Tecla.Voltar)
                Rato.Tecla(0x25, 0x12);
            else if (t != Tecla.Ok)
                Apertar(t);
            return;
        }
        if (modo == "biblioteca")
        {
            NosLivros(t);
            return;
        }
        if (modo == "apps")
        {
            NosApps(t);
            return;
        }
        if (modo == "config")
        {
            NaConfig(t);
            return;
        }
        if (modo == "capturas" || modo == "foto")
        {
            NasFotos(t);
            return;
        }
        if (modo == "trofeus" || modo == "caminho")
        {
            NosTrofeus(t);
            return;
        }
        if (modo == "jogo")
        {
            NoJogo(t);
            return;
        }
        if (modo == "volume" && (t == Tecla.Esq || t == Tecla.Dir))
        {
            AjustarVolume(t == Tecla.Dir ? 5 : -5);
            return;
        }
        if (modo != "")
        {
            NoPainel(t);
            return;
        }
        if (abrindo != null)
            return;
        if (t == Tecla.L2 || t == Tecla.R2)
        {
            if (fichas.Count == 0)
                return;
            if (andar != 1)
            {
                andar = 1;
                Andares();
            }
            t = t == Tecla.R2 ? Tecla.Dir : Tecla.Esq;
        } // na tela Jogos os gatilhos passam os jogos, esteja onde estiver
        if (NaCasa(t))
            return;
        if (t == Tecla.Voltar)
        {
            Energia();
            return;
        } // ir para o Windows so de proposito, pelo menu
        if (t == Tecla.Opcoes)
        {
            Energia();
            return;
        }
        if (t == Tecla.Quadrado)
        {
            VerSaude();
            return;
        }
        if (t == Tecla.R1 || t == Tecla.L1)
        {
            Aba(t == Tecla.R1 ? 1 : 3);
            return;
        }
        if (fichas.Count == 0)
            return;
        if (t == Tecla.Esq && sel > 0)
        {
            Toque.Tocar("mover");
            Ir(sel - 1);
        }
        else if (t == Tecla.Dir && sel < fichas.Count - 1)
        {
            Toque.Tocar("mover");
            Ir(sel + 1);
        }
        else if (t == Tecla.Esq || t == Tecla.Dir)
            Limite(t == Tecla.Dir ? 1 : -1);
        else if (t == Tecla.Triangulo && fichas[sel].App == null)
            TrocarTela();
        else if (t == Tecla.Ok)
        {
            if (EhVivo(fichas[sel]))
                Jogar(fichas[sel]);
            else
            {
                escolheu = DateTime.Now;
                VerJogo(fichas[sel]);
            }
        } // a capa abre a pagina do jogo; quem inicia e o Jogar
    }

    // Perguntas e opcoes no meio da tela, so com palavras: a escolhida fica branca.
    // Cartao solto da borda, com um toque da cor do jogo escolhido. Nas configuracoes, que nao sao de um
    // jogo, fica neutro.
    static readonly Dictionary<string, Color> tonsJogo = new Dictionary<string, Color>();
    static Color TomDe(Ficha f)
    {
        if (f.Fundo == null)
            return Cor(f);
        Color c;
        lock (tonsJogo) if (tonsJogo.TryGetValue(f.Fundo, out c)) return c;
        c = CorDa(f.Fundo);
        lock (tonsJogo) tonsJogo[f.Fundo] = c;
        return c;
    }
    Brush Vidro0()
    {
        var c = fichas.Count > 0 && telaApps.Visibility != Visibility.Visible ? TomDe(fichas[sel])
                                                                              : Color.FromRgb(105, 90, 75);
        double m = Math.Max(1.0, Math.Max((double)c.R, Math.Max((double)c.G, (double)c.B)));
        Func<double, double, byte, Color> t = (q, l, a) =>
            Color.FromArgb(a, (byte)(27 * l + 70 * q * c.R / m), (byte)(18 * l + 70 * q * c.G / m),
                           (byte)(16 * l + 70 * q * c.B / m)); // cafe, com um toque da cor do jogo
        var b = new LinearGradientBrush { StartPoint = new Point(1, 0), EndPoint = new Point(0.3, 1) };
        b.GradientStops.Add(new GradientStop(t(0.2, 1.7, 246), 0));
        b.GradientStops.Add(new GradientStop(t(0.05, 1.25, 248), 0.55));
        b.GradientStops.Add(new GradientStop(t(0, 1, 250), 1));
        b.Freeze();
        return b;
    }
    void Mostrar(string m, bool lado)
    {
        modo = m;
        cartao.Background = lateral.Background = Vidro0();
        opcoes.Clear();
        opcao = 0;
        bool ja = !lado && veu.Visibility == Visibility.Visible && veu.IsHitTestVisible &&
                  cartao.Visibility == Visibility.Visible;
        veu.Background =
            new LinearGradientBrush(Color.FromArgb(90, 15, 8, 7), Color.FromArgb(200, 15, 8, 7), 0);
        Anima(frente, OpacityProperty,
              lado || telaApps.Visibility != Visibility.Visible && lanc.Visibility != Visibility.Visible ? 1
                                                                                                         : 0,
              220);
        if (!lado)
            Anima(grande, OpacityProperty, 0, 200);
        cartao.Visibility = lado ? Visibility.Collapsed : Visibility.Visible;
        lateral.Visibility = lado ? Visibility.Visible : Visibility.Collapsed;
        Surgir(veu, 300);
        if (lado)
            Anima(desliza, TranslateTransform.XProperty, 0, 380);
        else
            sobe.BeginAnimation(
                TranslateTransform.XProperty,
                new DoubleAnimation(ja ? 0 : 140, 0,
                                    TimeSpan.FromMilliseconds(Calmo ? 1 : 420)) { EasingFunction = freia });
    }
    // As dicas dos botoes ficam sempre no mesmo lugar, no pe do painel.
    readonly Grid pePainel = new Grid(), peLado = new Grid();
    static Grid ComPe(FrameworkElement corpo, Grid pe, double lado)
    {
        var g = new Grid();
        pe.VerticalAlignment = VerticalAlignment.Bottom;
        pe.Margin = new Thickness(lado, 0, lado, 34);
        g.Children.Add(corpo);
        g.Children.Add(pe);
        return g;
    }
    void AoPe(FrameworkElement p, Grid pe = null)
    {
        pe = pe ?? pePainel;
        p.Margin = new Thickness(0);
        pe.Children.Clear();
        pe.Children.Add(p);
    }
    // A explicacao de uma linha: aparece quando a linha e escolhida e some quando deixa de ser.
    static void Explica(TextBlock n, bool sim, bool ja)
    {
        Anima(n, FrameworkElement.HeightProperty, sim ? 25 : 0, ja ? 0 : 190);
        Anima(n, OpacityProperty, sim ? 0.62 : 0, ja ? 0 : sim ? 230 : 110);
    }
    DateTime painelEm;
    void Painel(string m, string tit, string sub)
    {
        painelEm = DateTime.Now;
        pePainel.Children.Clear();
        linhaNova = modo == m ? -1 : 0;
        Mostrar(m, false);
        painel.Children.Clear();
        if (tit != null)
        {
            var a = Texto(38, FontWeights.SemiBold);
            a.Text = tit;
            a.TextWrapping = TextWrapping.Wrap;
            a.Margin = new Thickness(0, 0, 0, sub == null ? 26 : 8);
            painel.Children.Add(a);
        }
        if (sub != null)
        {
            var b = Texto(sub, 22, FontWeights.Normal, CLARO);
            b.TextWrapping = TextWrapping.Wrap;
            b.LineHeight = 31;
            b.Margin = new Thickness(0, 0, 0, 28);
            painel.Children.Add(b);
        }
    }
    void Opcoes(Panel onde, FrameworkElement e, Action f, Action<bool> marca)
    {
        int k = opcoes.Count;
        e.MouseLeftButtonUp += (s, x) =>
        {
            opcao = k;
            Marcar();
            f();
        };
        MouseEventHandler passou = (s, x) =>
        {
            if (opcao != k && (DateTime.Now - mouseAndou).TotalMilliseconds < 150)
            {
                opcao = k;
                Marcar();
            }
        };
        e.MouseEnter += passou;
        e.MouseMove += passou; /* so o mouse que anda escolhe: parado embaixo do painel, nao */
        opcoes.Add(new Opcao { F = f, Marca = marca });
        onde.Children.Add(e);
        Marcar();
    }
    // Uma opcao: desenho, nome e uma explicacao curta. A escolhida fica branca.
    Image figuraPor;
    void Por(string t, Action f, string des = null, string nota = null, ImageSource figura = null,
             string valor = null, bool fica = false)
    {
        var g = new DockPanel { VerticalAlignment = VerticalAlignment.Center,
                                Margin = new Thickness(22, 0, 22, 2) };
        FrameworkElement ic = null;
        if (des != null)
        {
            ic = Desenho(des, 30);
            ic.Margin = new Thickness(0, 1, 20, 0);
            g.Children.Add(ic);
        }
        if (figura != null)
            g.Children.Add(figuraPor = new Image { Source = figura, Width = 34, Height = 34,
                                                   Margin = new Thickness(-2, 1, 18, 0) });
        TextBlock va = null;
        if (valor != null)
        {
            va = Texto(valor, 22, FontWeights.Normal, Calor.CREME);
            va.MaxWidth = 330;
            va.Opacity = 0.72;
            va.TextTrimming = TextTrimming.CharacterEllipsis;
            va.VerticalAlignment = VerticalAlignment.Center;
            va.Margin = new Thickness(20, 0, 0, 0);
            DockPanel.SetDock(va, Dock.Right);
            g.Children.Add(va);
        }
        var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var x = Texto(t, 25, FontWeights.SemiBold, Calor.CREME);
        x.TextTrimming = TextTrimming.CharacterEllipsis;
        p.Children.Add(x);
        TextBlock n = null;
        if (nota != null)
        {
            n = Texto(nota, 18, FontWeights.Normal, Calor.CREME);
            n.TextTrimming = TextTrimming.CharacterEllipsis;
            p.Children.Add(n);
        }
        valorPor = va;
        g.Children.Add(p);
        var b = new Border { Height = nota != null && fica ? 78 : 66, CornerRadius = new CornerRadius(14),
                             Margin = new Thickness(0, 0, 0, 8), Child = g };
        Linha(b);
        var chapa = new SolidColorBrush(Color.FromArgb(15, 255, 243, 226));
        var tinta = new SolidColorBrush(Calor.CREME);
        b.Background = chapa;
        x.Foreground = tinta;
        if (n != null)
        {
            n.Foreground = tinta;
            n.Opacity = fica ? 0.62 : 0;
            if (!fica)
                n.Height = 0;
        }
        if (va != null)
            va.Foreground = tinta;
        if (ic != null)
            Pintar(ic, tinta);
        Opcoes(painel, b, f,
               s =>
               {
                   if (n != null && !fica)
                       Explica(n, s, (DateTime.Now - painelEm).TotalMilliseconds < 120);
                   Cobrir(chapa, s ? Calor.FOCO : Color.FromArgb(15, 255, 243, 226));
                   Cobrir(tinta, s ? CHAO : Calor.CREME);
               });
    }
    static void Cobrir(SolidColorBrush b, Color c)
    {
        b.BeginAnimation(
            SolidColorBrush.ColorProperty,
            new ColorAnimation(c, TimeSpan.FromMilliseconds(Calmo ? 0 : 170)) { EasingFunction = freia });
    }
    void Marcar()
    {
        for (int i = 0; i < opcoes.Count; i++)
            opcoes[i].Marca(i == opcao);
    }
    void PeDoPainel(Panel onde = null, string ok = "Escolher")
    {
        var p = Lado();
        if (opcoes.Count > 0)
            Dica(p, Tecla.Ok, ok);
        Dica(p, Tecla.Voltar, "Voltar", true);
        AoPe(p, onde == null ? null : peLado);
    }
    void Fechar()
    {
        daMais = false;
        veio = IntPtr.Zero;
        if (abrindo != null)
            Mergulhar(false);
        if (modo == "saude")
            Anima(desliza, TranslateTransform.XProperty, 700, 340);
        else if (veu.Visibility == Visibility.Visible)
            Anima(sobe, TranslateTransform.XProperty, 140, 340);
        modo = "";
        abrindo = null;
        TirarCortina(300);
        TirarPlayer(300);
        Sumir(veu, 260);
        Sumir(lanc, 260);
        Anima(frente, OpacityProperty, 1, 340);
        Anima(marca, OpacityProperty, 1, 260);
        if (fichas.Count > 0 && fichas[sel].Fundo == null)
            Anima(grande, OpacityProperty, 1, 260);
        Topmost = true;
        if (pagina != null)
        {
            modo = "jogo";
            opcoes.Clear();
            Anima(frente, OpacityProperty, 0, 0);
            MontarJogo();
        }
    }
    void NoPainel(Tecla t)
    {
        if (modo == "ds5hub" && t == Tecla.Voltar)
        {
            SairDS5();
            return;
        }
        if (VoltarParaMais(t) || NoRecomp(t) || NoVarrer(t) || NaPagina(t) || NaMusica(t) || NosBotoes(t) ||
            NosAtalhos(t) || NosAmigos(t))
            return;
        if (modo == "abertos" && t == Tecla.Quadrado)
        {
            FecharAberto();
            return;
        }
        if (modo == "abertos" && iSom >= 0 && opcao == iSom && (t == Tecla.Esq || t == Tecla.Dir))
        {
            volume = Math.Max(0, Math.Min(100, volume + (t == Tecla.Dir ? 5 : -5)));
            Audio.Volume(volume);
            if (t == Tecla.Dir && Audio.Mudo())
                Audio.Mudo(false);
            valorSom.Text = volume + "%";
            Anima(cheioSom, FrameworkElement.WidthProperty, TRILHO * volume / 100.0, 140);
            Toque.Tocar("trocar");
            return;
        }
        if (t == Tecla.Voltar || t == Tecla.Quadrado && modo == "saude" ||
            t == Tecla.Opcoes && modo == "energia")
        {
            Toque.Tocar("voltar");
            if (Retomar())
                return;
            if (modo == "abertos" && central)
            {
                SairCentral();
                return;
            }
            if (modo == "livro")
            {
                Largar(0, 0);
                Fechar();
                modo = "biblioteca";
                VerBiblioteca();
                return;
            }
            if (modo == "abrindoapp")
            {
                achar = null;
                solta = false;
                Pedido.Mandar(dir, "app", "0");
                Fechar();
                VoltarDosApps();
                return;
            }
            if (abrindo != null)
            {
                if (opcoes.Count > 0)
                    opcoes[0].F();
                else
                    CancelarJogo();
                return;
            }
            bool apps = modo == "partilhar" || sobre != null;
            bool som = modo == "volume";
            Fechar();
            if (som)
                Notas();
            if (apps)
                VoltarDosApps();
            return;
        }
        if (opcoes.Count == 0)
            return;
        if (modo == "otimo" && doisLados)
        {
            if (t == Tecla.Esq || t == Tecla.Dir)
            {
                int k = t == Tecla.Dir ? 1 : 0;
                if (opcao < 2 && opcao != k)
                {
                    Toque.Tocar("mover");
                    opcao = k;
                    Marcar();
                }
                return;
            }
            if (t == Tecla.Baixo && opcao < 2)
            {
                Toque.Tocar("mover");
                opcao = opcoes.Count > 2 ? 2 : opcao;
                Marcar();
                return;
            }
            if (t == Tecla.Cima && opcao == 2)
            {
                Toque.Tocar("mover");
                opcao = usoOtimo;
                Marcar();
                return;
            }
        }
        if (modo == "timer" && opcao == 0 && opcoes.Count > 1 && (t == Tecla.Esq || t == Tecla.Dir))
        {
            MudarTimer(t == Tecla.Dir ? 1 : -1);
            return;
        }
        if (t == Tecla.Cima || t == Tecla.Baixo)
        {
            Toque.Tocar("mover");
            opcao = (opcao + (t == Tecla.Baixo ? 1 : opcoes.Count - 1)) % opcoes.Count;
            Marcar();
        }
        else if (t == Tecla.Ok)
        {
            Toque.Tocar("escolher");
            opcoes[opcao].F();
        }
    }
    void SemApp()
    {
        Painel("aviso", "O TelaJogos não está aberto",
               "Volte para o Windows, abra o TelaJogos pelo atalho da área de trabalho e tente de novo.");
        PeDoPainel();
    }
    void DesligarCtl(Action<string> diz)
    {
        if (Mapa.Teste != null)
            return;
        bool l = ctl.Ligado, so = ctl.Sony;
        int id = ctl.Numero;
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                var f = DesligaControle.Agora(l, so, id);
                Dispatcher.BeginInvoke((Action)(() =>
                                                {
                                                    Toque.Tocar(f == DesligaControle.Fim.Foi ? "pronto"
                                                                                             : "erro");
                                                    diz(DesligaControle.Frase(f, false));
                                                }));
            });
    }
    void Energia()
    {
        Toque.Tocar("abrir");
        Painel("energia", "Energia", null);
        if (vivo != IntPtr.Zero)
            Por("Voltar ao jogo", VoltarAoJogo, "Jogar", VivoTitulo);
        timer = Cronometro.Ler(dir, DateTime.Now);
        Por("Suspender",
            () =>
            {
                Fechar();
                Forca.Suspender();
            },
            "Lua", "Volta rápido, de onde parou");
        Por("Desligar", () => Certeza("Desligar o PC?", "Desligar", "/s /t 0"), "Sair");
        Por("Reiniciar", () => Certeza("Reiniciar o PC?", "Reiniciar", "/r /t 0"), "Reiniciar");
        Por("Timer para desligar", () => VerTimer(0), "Relogio",
            timer.Ligada ? timer.Frase(DateTime.Now) : "Para dormir assistindo ou jogando", null, null,
            timer.Ligada);
        Por("Desligar o controle",
            () => DesligarCtl(s =>
                              {
                                  if (modo == "energia")
                                  {
                                      Painel("energia", s, null);
                                      Por("Voltar", Energia, "Desfazer");
                                      PeDoPainel();
                                      Marcar();
                                  }
                              }),
            "Controle", "Ou segure PS por 3 segundos, em qualquer tela");
        Por("Voltar para o Windows",
            () =>
            {
                if (vivo != IntPtr.Zero)
                {
                    praWindows = true;
                    Pedido.Mandar(dir, "windows");
                }
                Close();
            },
            "Janela", "Área de trabalho e barra de tarefas");
        PeDoPainel();
    }
    // Timer: quanto tempo e o que fazer no fim. Esquerda e direita tambem trocam o tempo.
    Cronometro timer = new Cronometro();
    int timerMin = 60;
    string timerFim = "desligar";
    void VerTimer(int qual)
    {
        Toque.Tocar("abrir");
        timer = Cronometro.Ler(dir, DateTime.Now);
        if (timer.Ligada)
        {
            Painel("timer", "Timer para desligar", timer.Frase(DateTime.Now));
            Por("Cancelar o timer",
                () =>
                {
                    if (!Pedido.Mandar(dir, "timer", "", "0"))
                    {
                        SemApp();
                        return;
                    }
                    Fechar();
                },
                "Desfazer");
            PeDoPainel();
            return;
        }
        Painel(
            "timer", "Timer para desligar",
            "Um aviso aparece 60 segundos antes. Se você estiver usando o controle, qualquer botão cancela.");
        Por("Tempo: " + Cronometro.Tempo(timerMin), () => MudarTimer(1), "Relogio", "Aperte para trocar");
        Por(timerFim == "desligar" ? "No fim: desligar o PC" : "No fim: suspender o PC",
            () =>
            {
                timerFim = timerFim == "desligar" ? "suspender" : "desligar";
                VerTimer(1);
            },
            timerFim == "desligar" ? "Sair" : "Lua", "Aperte para trocar");
        Por("Começar",
            () =>
            {
                if (!Pedido.Mandar(dir, "timer", timerFim, timerMin.ToString()))
                {
                    SemApp();
                    return;
                }
                Fechar();
            },
            "Jogar");
        opcao = qual;
        PeDoPainel();
        Marcar();
    }
    void MudarTimer(int passo)
    {
        timerMin = Cronometro.Proximo(timerMin, passo);
        VerTimer(0);
    }
    // Downloads: o que baixa agora, o que esta na fila e o que o PC faz no fim.
    StackPanel listaBaixa;
    string fimBaixa = "";
    Download baixando;
    List<Baixa> naFila = new List<Baixa>();
    StackPanel chipBaixa, chipTimer;
    TextBlock chipTexto, chipTimerTexto;
    void VerStandby()
    {
        Toque.Tocar("abrir");
        naFila = Standby.Pendentes();
        baixando = Download.Ler(dir, out fimBaixa);
        MontarDownloads(0);
    }
    void MontarDownloads(int qual)
    {
        Painel("standby", "Downloads", null);
        listaBaixa = new StackPanel { Margin = new Thickness(0, 0, 0, 26) };
        painel.Children.Add(listaBaixa);
        PorBaixando();
        bool gerenciar = baixando != null || naFila.Count > 0;
        if (gerenciar)
            Por(Idioma.Qual == "en" ? "Manage Steam downloads" : "Gerenciar na Steam",
                () =>
                {
                    if (Mapa.Teste != null) return;
                    try
                    {
                        Process.Start("steam://nav/downloads");
                        Close();
                    }
                    catch (Exception) { AvisoRecado.Mostrar("Steam", "Não foi possível abrir os downloads.", false); }
                }, "Baixar", "Ver, pausar ou retomar na janela da Steam");
        Por(Depois.Frase(fimBaixa),
            () =>
            {
                var f = Depois.Proximo(fimBaixa);
                if (!Pedido.Mandar(dir, "fim", f))
                {
                    SemApp();
                    return;
                }
                fimBaixa = f;
                MontarDownloads(gerenciar ? 1 : 0);
            },
            "Sair", "Aperte para trocar");
        Por("Apagar a tela agora",
            () =>
            {
                Fechar();
                if (!Pedido.Mandar(dir, "standby", fimBaixa == "desligar" ? "desligar" : "suspender"))
                    SemApp();
            },
            "Lua",
            fimBaixa == "desligar" ? "Os downloads continuam e o PC desliga no fim"
                                   : "Os downloads continuam e o PC suspende no fim");
        Por("Procurar jogos neste PC", () => VerVarrer(), "Grade", "Varre os discos e olha as suas lojas");
        Por("Jogos recompilados", () => VerRecomp(VerStandby), "Console", "Versões para PC feitas por fãs");
        Por("Voltar", Fechar, "Desfazer");
        opcao = qual;
        PeDoPainel();
        Marcar();
    }
    // Uma vez por segundo.
    void Baixas()
    {
        string f;
        var ant = baixando;
        baixando = Download.Ler(dir, out f);
        // Sumir do rastreio também pode significar pausa. Só a bandeja confirma o fim.
        if (modo == "standby")
        {
            bool tinhaAcao = opcoes.Count == 6;
            if (tique % 300 < 60 || (ant != null && baixando == null))
                naFila = Standby.Pendentes();
            bool temAcao = baixando != null || naFila.Count > 0;
            if (temAcao != tinhaAcao)
                MontarDownloads(temAcao ? opcao + 1 : opcao == 0 ? 4 : opcao - 1);
            else PorBaixando();
        }
        else
        {
            fimBaixa = f;
            if (tique % 1800 < 60 && modo == "" && abrindo == null)
                naFila = Standby.Pendentes();
        }
        if (modo == "biblioteca" && !dormindo)
            DizerLivro();
        MostrarTransferencia();
        if (tique % 300 < 60 || modo == "timer" || modo == "energia")
            timer = Cronometro.Ler(dir, DateTime.Now);
        chipTimer.Visibility = timer.Ligada ? Visibility.Visible : Visibility.Collapsed;
        if (timer.Ligada)
            chipTimerTexto.Text =
                Cronometro.Tempo(Math.Max(1, (int)Math.Ceiling((timer.Ate - DateTime.Now).TotalMinutes)));
        var a = atalhos.FirstOrDefault(x => x.Nome == "Downloads");
        if (a != null && a.N != null)
        {
            var s = NotaBaixa();
            if (a.N.Text != s)
            {
                a.N.Text = s;
                if (a.Aberto)
                {
                    double nw = Aberta(a);
                    if (Math.Abs(a.AlvoW - nw) > 0.5)
                    {
                        a.AlvoW = nw;
                        Anima(a.B, FrameworkElement.WidthProperty, nw, 240);
                    }
                }
            }
        }
    }
    void MostrarTransferencia()
    {
        // A fila continua acessível na doca, mas só a atividade atual ocupa o canto.
        chipBaixa.Visibility = baixando == null ? Visibility.Collapsed : Visibility.Visible;
        chipTexto.Text = baixando == null ? "" : baixando.Porcento;
        chipBaixa.ToolTip = baixando == null ? null : baixando.Resumo;
    }
    string NotaBaixa()
    {
        return baixando != null
                   ? (baixando.Nome.Length > 24 ? baixando.Nome.Substring(0, 23) + "…" : baixando.Nome) +
                     "  ·  " + baixando.Porcento
               : naFila.Count == 0 ? "Nada na fila"
                                   : naFila.Count + " na fila";
    }
    void PorBaixando()
    {
        var c = listaBaixa;
        c.Children.Clear();
        int q = 0;
        Action<string, string, int, string> um = (nome, dir1, pc, det) =>
        {
            var g = new DockPanel { Margin = new Thickness(0, 0, 0, pc < -1 ? 12 : 9) };
            var d = Texto(dir1, 21, FontWeights.SemiBold, Calor.CREME);
            DockPanel.SetDock(d, Dock.Right);
            g.Children.Add(d);
            var n = Texto(nome, 21, FontWeights.SemiBold, Calor.CREME);
            n.TextTrimming = TextTrimming.CharacterEllipsis;
            n.Margin = new Thickness(0, 0, 20, 0);
            g.Children.Add(n);
            c.Children.Add(g);
            q++;
            if (pc < -1)
            {
                d.Opacity = 0.7;
                return;
            }
            var t = new Grid { Height = 8, Margin = new Thickness(0, 0, 0, det == "" ? 18 : 8) };
            t.Children.Add(new Rectangle { Fill = B(40, 255), RadiusX = 4, RadiusY = 4 });
            if (pc >= 0)
                t.Children.Add(new Rectangle { Fill = Calor.Creme, RadiusX = 4, RadiusY = 4,
                                               Width = LP * Math.Max(1.2, pc) / 100,
                                               HorizontalAlignment = HorizontalAlignment.Left });
            c.Children.Add(t);
            if (det == "")
                return;
            var e = Texto(det, 18, FontWeights.Normal, CLARO);
            e.Margin = new Thickness(0, 0, 0, 20);
            c.Children.Add(e);
        };
        if (baixando != null)
            um(baixando.Nome, baixando.Porcento, baixando.Feito, baixando.Detalhe);
        var l = naFila.Where(x => baixando == null || x.Nome != baixando.Nome).ToList();
        foreach (var x in l.Take(3))
            if (x.Quando != null || x.Feito == 0)
                um(x.Nome, x.Quando == null ? "Na fila" : x.Texto(DateTime.Now), -2, "");
            else
                um(x.Nome, x.Texto(DateTime.Now), x.Feito, "Pausado");
        if (l.Count > 3)
            c.Children.Add(Texto("e mais " + (l.Count - 3) + " na fila", 18, FontWeights.Normal, CLARO));
        if (q > 0)
            return;
        var v = Texto("Nada baixando na Steam agora. Downloads de outras lojas o app percebe pela internet.",
                      21, FontWeights.Normal, CLARO);
        v.TextWrapping = TextWrapping.Wrap;
        v.LineHeight = 30;
        c.Children.Add(v);
    }
    void Certeza(string p, string sim, string a)
    {
        Painel("certeza", p, "O que não estiver salvo em outros programas pode se perder.");
        Por("Voltar", Fechar, "Desfazer");
        Por(sim,
            () =>
            {
                Fechar();
                Forca.Desligar(a);
            },
            a.StartsWith("/r") ? "Reiniciar" : "Sair");
        PeDoPainel();
    }

    // Desempenho: medidas de agora, a ultima partida do jogo escolhido e o que fechar ao jogar.
    readonly TextBlock[] valor = new TextBlock[4], detalhe = new TextBlock[4];
    List<Ocupa> programas;
    List<Item> avisos;
    void VerSaude()
    {
        Toque.Tocar("abrir");
        programas = null;
        avisos = null;
        med.Ler();
        Encher();
        Placa.Atualizar();
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                List<Ocupa> p = new List<Ocupa>();
                List<Item> l;
                try
                {
                    p = Espaco.Ver();
                    l = Saude.Ver();
                }
                catch (Exception e)
                {
                    l = new List<Item> { new Item("Leitura", e.Message, true) };
                }
                Dispatcher.BeginInvoke((Action)(() =>
                                                {
                                                    if (modo == "saude")
                                                    {
                                                        programas = p;
                                                        avisos = l;
                                                        Encher();
                                                    }
                                                }));
            });
    }
    void Secao(string s)
    {
        var t = Texto(s, 20, FontWeights.SemiBold, Calor.CREME);
        t.TextTrimming = TextTrimming.CharacterEllipsis;
        t.Margin = new Thickness(0, 30, 0, 12);
        gaveta.Children.Add(t);
    }
    void Frase(string s, Color c)
    {
        var t = Texto(s, 20, FontWeights.Normal, c);
        t.TextWrapping = TextWrapping.Wrap;
        gaveta.Children.Add(t);
    }
    readonly Rectangle[] barraNum = new Rectangle[4];
    const double LAD = 548, CEL = (LAD - 14) / 2;
    void Encher()
    {
        int onde = opcao;
        Mostrar("saude", true);
        gaveta.Children.Clear();
        var ti = Texto("O PC agora", 34, FontWeights.SemiBold, Calor.CREME);
        ti.Margin = new Thickness(0, -14, 0, 22);
        gaveta.Children.Add(ti);
        var g = new UniformGrid { Columns = 2, Margin = new Thickness(-7, 0, -7, 0) };
        var n = new[] { "Placa de vídeo", "Memória da placa", "Processador", "Memória RAM" };
        for (int i = 0; i < 4; i++)
        {
            var p = new StackPanel { Margin = new Thickness(22, 16, 22, 18) };
            p.Children.Add(Texto(n[i], 18, FontWeights.Normal, CLARO));
            var ln = new DockPanel { Margin = new Thickness(0, 2, 0, 10) };
            detalhe[i] = Texto("", 17, FontWeights.Normal, CLARO);
            detalhe[i].VerticalAlignment = VerticalAlignment.Bottom;
            detalhe[i].Margin = new Thickness(8, 0, 0, 7);
            DockPanel.SetDock(detalhe[i], Dock.Right);
            valor[i] = Texto(40, FontWeights.SemiBold);
            valor[i].Foreground = Calor.Creme;
            ln.Children.Add(detalhe[i]);
            ln.Children.Add(valor[i]);
            p.Children.Add(ln);
            var tr = new Grid { Height = 6 };
            tr.Children.Add(new Rectangle { RadiusX = 3, RadiusY = 3, Fill = Branco(0.13) });
            barraNum[i] = new Rectangle { RadiusX = 3, RadiusY = 3, Fill = Calor.Creme, Width = 0,
                                          HorizontalAlignment = HorizontalAlignment.Left };
            tr.Children.Add(barraNum[i]);
            p.Children.Add(tr);
            g.Children.Add(new Border { CornerRadius = new CornerRadius(16), Background = Branco(0.05),
                                        Margin = new Thickness(7, 0, 7, 14), Child = p });
        }
        gaveta.Children.Add(g);
        Numeros();
        var f = fichas.Count > 0 ? fichas[sel] : null;
        if (f != null && f.App == null)
        {
            var m = medidas.LastOrDefault(x => x.Nome == f.G.Nome);
            if (m != null || f.Ultima != "")
            {
                Secao("Última partida de " + f.G.Titulo);
                Frase(m != null ? m.Fps + " FPS, " + m.Piores + " nos piores momentos"
                                : f.Ultima.Replace("Última partida: ", ""),
                      CLARO);
            }
        }
        Secao("Fechar ao jogar");
        if (programas == null)
            Frase("Lendo os programas abertos", CLARO);
        else
        {
            var ms = Espaco.Marcados(dir);
            var q = programas.Where(x => x.Fecha).ToList();
            foreach (var x in ms.Where(
                         x => q.All(y => !string.Equals(y.Nome, x, StringComparison.OrdinalIgnoreCase))))
                q.Add(new Ocupa { Nome = x, Titulo = Espaco.Titulo(x, null) });
            q = q.OrderBy(x => ms.Contains(x.Nome) ? 0 : 1).ThenByDescending(x => x.VideoMB).Take(4).ToList();
            if (q.Count == 0)
                Frase("Nenhum programa aberto", CLARO);
            foreach (var x in q)
                Chave(x, ms.Contains(x.Nome));
        }
        var r = avisos == null ? new List<Item>() : avisos.Where(x => x.Ruim).ToList();
        if (r.Count > 0)
        {
            Secao("Atenção");
            var t = Texto(string.Join("\n", r.Take(2).Select(x => x.Nome + ": " + x.Texto).ToArray()), 19,
                          FontWeights.Normal, AVISO);
            t.TextWrapping = TextWrapping.Wrap;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            t.MaxHeight = 78;
            gaveta.Children.Add(t);
        }
        opcao = opcoes.Count == 0 ? 0 : Math.Min(onde, opcoes.Count - 1);
        Marcar();
        PeDoPainel(gaveta, "Ligar ou desligar");
    }
    // A linha escolhida acende inteira, como nas outras telas.
    void Chave(Ocupa o, bool sim)
    {
        var chapa = new SolidColorBrush(Color.FromArgb(15, 255, 243, 226));
        var tinta = new SolidColorBrush(Calor.CREME);
        bool aceso = false;
        var g = new DockPanel { Margin = new Thickness(22, 0, 20, 0) };
        var x = new TranslateTransform(sim ? 26 : 0, 0);
        var bola = new Ellipse { Width = 22, Height = 22, HorizontalAlignment = HorizontalAlignment.Left,
                                 Margin = new Thickness(4, 0, 0, 0), RenderTransform = x };
        var trilho = new Border { Width = 56, Height = 30, CornerRadius = new CornerRadius(15),
                                  VerticalAlignment = VerticalAlignment.Center, Child = bola };
        Action pinta = () =>
        {
            var c = aceso ? CHAO : Calor.CREME;
            trilho.Background = new SolidColorBrush(Color.FromArgb((byte)(sim ? 255 : 60), c.R, c.G, c.B));
            bola.Fill = new SolidColorBrush(sim ? aceso ? Calor.CREME : CHAO : c);
        };
        pinta();
        DockPanel.SetDock(trilho, Dock.Right);
        g.Children.Add(trilho);
        var t = Lado();
        t.VerticalAlignment = VerticalAlignment.Center;
        var a = Texto(o.Titulo, 23, FontWeights.SemiBold, Calor.CREME);
        a.MaxWidth = 270;
        a.TextTrimming = TextTrimming.CharacterEllipsis;
        a.Foreground = tinta;
        t.Children.Add(a);
        if (o.VideoMB >= 10)
            t.Children.Add(new TextBlock { Text = Espaco.Tam(o.VideoMB) + " da placa", FontFamily = Letra,
                                           FontSize = 17, Foreground = tinta, Opacity = 0.62,
                                           Margin = new Thickness(14, 6, 0, 0) });
        g.Children.Add(t);
        var b = new Border { Height = 60, CornerRadius = new CornerRadius(14), Background = chapa,
                             Margin = new Thickness(0, 0, 0, 8), Child = g };
        Opcoes(gaveta, b,
               () =>
               {
                   try
                   {
                       Espaco.Marcar(dir, o.Nome, !sim);
                       sim = !sim;
                       Anima(x, TranslateTransform.XProperty, sim ? 26 : 0, 220);
                       pinta();
                   }
                   catch (IOException)
                   {
                   }
                   catch (UnauthorizedAccessException)
                   {
                   }
               },
               s =>
               {
                   aceso = s;
                   Cobrir(chapa, s ? Calor.FOCO : Color.FromArgb(15, 255, 243, 226));
                   Cobrir(tinta, s ? CHAO : Calor.CREME);
                   pinta();
               });
    }
    void Numeros()
    {
        bool leu = Placa.Leitura > 0;
        double[] v = { Placa.Uso, Placa.MemTotal > 0 ? 100.0 * Placa.Mem / Placa.MemTotal : 0, med.Cpu,
                       med.Ram };
        var d =
            new[] { leu && Placa.Temp > 0 ? Placa.Temp + " °C" : " ",
                    Placa.MemTotal > 0 ? Espaco.Tam(Placa.Mem) + " de " + Espaco.Tam(Placa.MemTotal) : " ",
                    " ", med.RamTexto };
        for (int i = 0; i < 4; i++)
        {
            bool sem = v[i] < 0 || i < 2 && !leu;
            valor[i].Text = sem ? "--" : Math.Round(v[i]) + "%";
            detalhe[i].Text = d[i];
            bool alto = i == 0 ? Placa.Temp >= 85 : (i == 1 || i == 3) && v[i] >= 92;
            barraNum[i].Fill = alto ? new SolidColorBrush(AVISO) : Calor.Creme;
            Anima(barraNum[i], FrameworkElement.WidthProperty,
                  sem ? 0 : (CEL - 44) * Math.Max(0, Math.Min(100, v[i])) / 100, 300);
        }
    }

    void Jogar(Ficha f)
    {
        if (Atalho.HubDS5(f.App))
        {
            bool apps = modo == "apps";
            if (apps) SairApps();
            VerDS5Hub(0, null, apps);
            return;
        }
        if (pagina != null)
            SairDaPagina();
        if (OutroVivo(f))
            return;
        Toque.Tocar("jogar");
        if (f.App != null)
        {
            if (f.App.StartsWith("steam:"))
                AbrirFora("a Steam", f.App);
            else
                AbrirPrograma(f.G.Titulo, f.App, f.G.Titulo == "Stremio" ? "stremio-shell-ng" : null);
            return;
        }
        // Janela.Jogar prepara a ponte no próprio pedido de abertura, após a confirmação.
        // Com o controle na mao e um jogo que nao aceita controle, pergunta uma vez.
        if (ctl.Ligado && !EhLol(f) && Contas.Suporte(Ficha.Numero(f.G)) == "" &&
            !Mapa.Todos(dir).ContainsKey(f.G.Nome) && !Mapa.Protegido(f.G.Titulo, null) &&
            !Mapa.Protegido(f.G.Nome, PastaDe(f)))
        {
            VerControle(f, true);
            return;
        }
        Lancou(f);
    }
    void Lancou(Ficha f)
    {
        recolhi = 0;
        RecolherSteam();
        try
        {
            File.WriteAllText(Cena.Arq(dir), f.Fundo ?? "");
        }
        catch (IOException)
        {
        }
        if (!Pedido.Mandar(dir, "jogar", f.G.Nome, f.Id))
        {
            SemApp();
            return;
        }
        abrindo = f;
        viu = DateTime.MinValue;
        desde = cliquei = DateTime.Now;
        ComecarPalco(f);
        Topmost = true;
        Lancar(f); // a tela de carregamento tapa tudo; so o launcher e os avisos passam na frente
        try
        {
            var a = IOPath.Combine(dir, "jogados.txt");
            var l = (File.Exists(a) ? File.ReadAllLines(a) : new string[0])
                        .Where(x => !x.StartsWith(f.G.Nome + "\t"))
                        .ToList();
            l.Add(f.G.Nome + "\t" + (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds);
            File.WriteAllLines(a, l.ToArray());
        }
        catch (IOException)
        {
        }
    }
    // Tudo sai da frente: fica a arte, a logo no centro e uma linha fina andando enquanto o jogo abre.
    void Lancar(Ficha f)
    {
        costuma = Cancelar.Costuma(dir, f.G.Nome);
        Mergulhar(true);
        modo = "abrindo";
        opcoes.Clear();
        lanc.Children.Clear();
        lanc.Background = new SolidColorBrush(Color.FromArgb(120, 15, 8, 7));
        Anima(frente, OpacityProperty, 0, 260);
        Anima(marca, OpacityProperty, 0, 260);
        var b = new Grid { Width = 1920, Height = 300 };
        var l = Logo(f.Logo);
        if (l != null)
            b.Children.Add(new Image { Source = l, MaxWidth = 560, MaxHeight = 200,
                                       HorizontalAlignment = HorizontalAlignment.Center,
                                       VerticalAlignment = VerticalAlignment.Bottom,
                                       Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 30,
                                                                       ShadowDepth = 0, Opacity = 0.6 } });
        else
        {
            var t = Texto(70, FontWeights.SemiBold);
            t.Text = f.G.Titulo;
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.VerticalAlignment = VerticalAlignment.Bottom;
            b.Children.Add(t);
        }
        Por(b, 0, 296);
        lanc.Children.Add(b);
        palcoLogo = b;
        Movel(b, 960, 300);
        var trilho = new Canvas { Width = 360, Height = 3, ClipToBounds = true, Background = B(60, 255) };
        var corre = new TranslateTransform(-130, 0);
        trilho.Children.Add(
            new Rectangle { Width = 130, Height = 3, Fill = Calor.Creme, RenderTransform = corre });
        corre.BeginAnimation(TranslateTransform.XProperty,
                             new DoubleAnimation(-130, 360, TimeSpan.FromMilliseconds(1500)) {
                                 RepeatBehavior = RepeatBehavior.Forever,
                                 EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                             });
        Por(trilho, 780, 650);
        lanc.Children.Add(trilho);
        palcoTrilho = trilho;
        Movel(trilho, 180, 0);
        Movel(recado, 960, 0);
        recado.Text = "Ajustando os gráficos e a tela";
        recado.Width = 1920;
        recado.TextAlignment = TextAlignment.Center;
        Por(recado, 0, 680);
        lanc.Children.Add(recado);
        BotaoCancelar();
        var g = new Grid { Width = 1920 - 2 * X0 };
        var p = Lado();
        p.HorizontalAlignment = HorizontalAlignment.Right;
        palcoPe = p;
        g.Children.Add(p);
        Por(g, X0, 996);
        lanc.Children.Add(g);
        Vez(lanc);
        lanc.IsHitTestVisible = true;
        lanc.Visibility = Visibility.Visible;
        lanc.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(360)));
    }
    void VerAbriu()
    {
        var foto = Vigia.Foto();
        var h = new HashSet<string>(foto.Values, StringComparer.OrdinalIgnoreCase);
        bool ab = abrindo.G.Procs.Length > 0 ? Programa.Aberto(abrindo.G, h)
                                             : Vigia.Outros(foto).Contains(abrindo.G.Nome);
        double seg = (DateTime.Now - desde).TotalSeconds;
        double total = (DateTime.Now - cliquei).TotalSeconds;
        recado.Text = Cena.Estado(ab, total, costuma);
        if (!ab)
            viu = DateTime.MinValue;
        else if (viu == DateTime.MinValue)
            viu = DateTime.Now;
        if (OlharPalco(ab))
        {
            if (ab)
                Cancelar.Guardar(dir, abrindo.G.Nome, (DateTime.Now - cliquei).TotalSeconds);
            LargarLancador();
            SairLiso();
            return;
        }
        if (lancador != IntPtr.Zero)
            recado.Text = "Continue na janela que abriu";
        if (lancador == IntPtr.Zero && opcoes.Count == 0 &&
            Cena.Demorou(ab, seg, (DateTime.Now - viu).TotalSeconds, costuma))
        {
            var g = abrindo;
            Painel("abrindo", g.G.Titulo + " está demorando",
                   ab ? "O jogo iniciou, mas a tela ainda não está pronta." :
                        "A loja pode estar atualizando o jogo ou aguardando uma confirmação.");
            Por("Continuar esperando", () =>
                                       {
                                           desde = DateTime.Now;
                                           opcoes.Clear();
                                           veu.Visibility = Visibility.Collapsed;
                                       });
            Por("Cancelar", CancelarJogo, "Desfazer");
            Por("Ver o Windows", Close);
            PeDoPainel();
        }
    }

    // Janela sempre do tamanho da tela principal, mesmo quando a imagem muda da TV para o LG.
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int l, int a, uint f);
    [DllImport("user32.dll")]
    static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")]
    static extern void keybd_event(byte vk, byte s, uint f, UIntPtr e);
    [DllImport("user32.dll")]
    static extern bool SetProcessDpiAwarenessContext(IntPtr c);
    void Ocupar()
    {
        var h = new WindowInteropHelper(this).Handle;
        if (h != IntPtr.Zero && Em4K)
        {
            SetWindowPos(h, IntPtr.Zero, -9000, 0, 3840, 2160, 0x4 | 0x10);
            return;
        } /* teste: 4K fora da tela, sem cobrir nada */
        if (h != IntPtr.Zero)
        {
            int tw = GetSystemMetrics(0), tl = Largo(tw);
            SetWindowPos(h, IntPtr.Zero, tw - tl, 0, tl, GetSystemMetrics(1), 0x4 | 0x10);
        }
    }
    void Frente()
    {
        if (Em4K)
            return;
        if (vivo != IntPtr.Zero)
        {
            SetForegroundWindow(Alca0);
            if (Janelas.GetForegroundWindow() != Alca0 &&
                (Mapa.Protegido(VivoTitulo, null) || Mapa.Protegido(vivoNome, null)))
            {
                Janelas.Esconder(vivo);
                SetForegroundWindow(Alca0);
                Activate();
                Focus();
                return;
            } /* protegido: nenhuma tecla simulada, ele so recolhe */
        }
        keybd_event(0xE8, 0, 0, UIntPtr.Zero);
        keybd_event(0xE8, 0, 2, UIntPtr.Zero);
        SetForegroundWindow(new WindowInteropHelper(this).Handle);
        Activate();
        Focus();
    }
    IntPtr Mensagem(IntPtr h, int m, IntPtr w, IntPtr l, ref bool feito)
    {
        if (m == 0x24 && Em4K)
        {
            System.Runtime.InteropServices.Marshal.WriteInt32(l, 32, 3840);
            System.Runtime.InteropServices.Marshal.WriteInt32(l, 36, 2160);
            feito = true;
        } // teste: o Windows nao deixa a janela passar do tamanho da tela sem isto
        if (m == 0x7E)
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
            t.Tick += (s, e) =>
            {
                t.Stop();
                Ocupar();
                if (abrindo == null && !dentro)
                    Frente();
                Relogio();
                Dicas();
            };
            t.Start();
        } // a tela mudou
        return IntPtr.Zero;
    }

    // sobre = "discord:123", "apps:123" ou "remoto:123": aberto pelo menu do jogo; o numero e a janela do
    // jogo, para voltar para ela.
    public static string Tempos(string dir, Func<Motor> motor)
    {
        double p;
        using (var eu = Process.GetCurrentProcess()) p = (DateTime.Now - eu.StartTime).TotalMilliseconds;
        var r = Stopwatch.StartNew();
        var s = "ate comecar " + (int)p;
        new Application();
        for (int i = 0; i < 3; i++)
        {
            r.Restart();
            var m = motor();
            s += "\r\nmotor " + r.ElapsedMilliseconds;
            r.Restart();
            var f = Ficha.Todas(m, dir);
            s += ", fichas " + r.ElapsedMilliseconds;
            r.Restart();
            var t = new Inicio(dir, f, false);
            s += ", tela " + r.ElapsedMilliseconds;
            r.Restart();
            t.raiz.Measure(new Size(1920, 1080));
            t.raiz.Arrange(new Rect(0, 0, 1920, 1080));
            t.raiz.UpdateLayout();
            s += ", medidas " + r.ElapsedMilliseconds;
        }
        return s;
    }
    // Adiantado: tudo ja carregado, escondido, esperando so a ordem de aparecer. Sem ordem, sai quieto.
    public const string VAI = "TelaJogos_console_vai", DESISTE = "TelaJogos_console_desiste";
    public const string PREPARA = "TelaJogos_prepara";
    static bool EsperarOrdem(string qual)
    {
        using (var a = new EventWaitHandle(false, EventResetMode.ManualReset, qual)) using (
            var b = new EventWaitHandle(false, EventResetMode.ManualReset, DESISTE)) while (true)
        {
            int q = WaitHandle.WaitAny(new WaitHandle[] { a, b }, 10000);
            if (q != WaitHandle.WaitTimeout)
                return q == 0;
            Mutex dono;
            if (!Mutex.TryOpenExisting("TelaJogos_unico", out dono))
                return false;
            dono.Dispose();
        }
    } // dorme ate a ordem; se o app principal sumiu, sai
    public static void Rodar(string dir, Func<Motor> motor, bool abrir, string sobre = null,
                             bool adianta = false)
    {
        if (adianta && !EsperarOrdem(PREPARA)) return;
        var m = motor();
        DateTime desde0;
        using (var eu = Process.GetCurrentProcess()) desde0 = eu.StartTime;
        SetProcessDpiAwarenessContext(new IntPtr(-2));
        Application app = null;
        Inicio tela = null;
        // Preparar a janela uma única vez, durante a saída do jogo.
        if (adianta)
        {
            app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            tela = new Inicio(dir, Ficha.Todas(m, dir), false);
            if (!EsperarOrdem(VAI))
                return;
            desde0 = DateTime.Now;
        } // a janela do jogo sumiu: monta a tela; o jogo encerrou: mostra
        bool nova;
        using (var mx = new Mutex(true, "TelaJogos_console", out nova))
        {
            if (!nova)
            {
                if (abrir || sobre != null)
                    return;
                try
                {
                    if (!mx.WaitOne(8000))
                        return;
                }
                catch (AbandonedMutexException)
                {
                }
            } // volta do jogo: o app que estava por cima dele ainda pode estar saindo
            if (app == null)
                app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.DispatcherUnhandledException += (s, e) =>
            {
                m.Log("ERRO modo console: " + e.Exception);
                e.Handled = true;
                if (tela != null)
                    try
                    {
                        tela.SoltarApps(false);
                    }
                    catch (Exception)
                    {
                    }
                app.Shutdown();
            };
            if (tela == null)
                tela = new Inicio(dir, Ficha.Todas(m, dir), abrir);
            app.MainWindow = tela;
            tela.ContentRendered += (s, e) =>
            {
                if (sobre == null)
                    m.Log("Modo console na tela em " + (int)(DateTime.Now - desde0).TotalMilliseconds +
                          " ms");
            };
            if (sobre != null)
            {
                var q = sobre.Split(':');
                long h;
                if (q.Length == 2 && long.TryParse(q[1], out h))
                {
                    tela.sobre = q[0];
                    tela.jogoAtras = new IntPtr(h);
                    tela.casa.Opacity = 0;
                }
            }
            Travada.Onde = "modo imersao";
            Travada.Vigiar("modo imersao", f => tela.Dispatcher.BeginInvoke(f), m.Log);
            app.Run(tela);
        }
    }
    static bool TemFundo(Canvas c)
    {
        var b = c.Background as SolidColorBrush;
        return b != null && b.Color == CHAO;
    }
    // Desenha as telas em arquivos, sem mostrar nada e sem mandar pedidos.
    public static string[] Imagens(string dir, Motor m, string pasta, int parte = 0)
    {
        Efeitos.Quieto = true;
        var o = new List<string>();
        Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
        var l = Ficha.Todas(m, dir);
        foreach (var f in l)
            o.Add(f.G.Titulo + " | capa " + (f.Capa != null) + " | fundo " + (f.Fundo != null) + " | logo " +
                  (f.Logo != null) + " | " + f.Info + " | " + f.Min + " min | " + f.Sobrou + " | " +
                  f.Ultima);
        Placa.Atualizar();
        var j = new Inicio(dir, l, true);
        var v = (UIElement)((Viewbox)j.Content).Child;
        ((Viewbox)j.Content).Child = null;
        var hs = new HwndSource(new HwndSourceParameters("teste", 1920, 1080) {
            WindowStyle = unchecked((int)0x80000000)
        }) { RootVisual = (Visual)v }; // janela invisivel
        Action<string> foto = n =>
        {
            var fim = DateTime.Now.AddMilliseconds(700);
            while (DateTime.Now < fim)
            {
                var q = new DispatcherFrame();
                j.Dispatcher.BeginInvoke(DispatcherPriority.Background, (Action)(() => q.Continue = false));
                Dispatcher.PushFrame(q);
                Thread.Sleep(15);
            }
            v.Measure(new Size(1920, 1080));
            v.Arrange(new Rect(0, 0, 1920, 1080));
            v.UpdateLayout();
            var r = Folha(1920, 1080);
            r.Render(v);
            var e = new PngBitmapEncoder();
            e.Frames.Add(BitmapFrame.Create(r));
            using (var s = File.Create(IOPath.Combine(pasta, n + ".png"))) e.Save(s);
        };
        if (parte != 2)
        { // parte 1: abertura, paineis e vitrine. Parte 2: musica, amigos, biblioteca e aplicativos. Em dois
          // processos, terminam na metade do tempo
            var hv = new Dictionary<string, int>();
            Ficha.Minutos(
                ("\"apps\"|{|\"10\"|{|\"cloud\"|{|\"x\" \"1\"|}|\"Playtime\" " +
                 "\"90\"|}|\"20\"|{|\"Playtime\" \"5\"|}|}|\"30\"|{|\"Playtime\" \"7\"|}").Split('|'),
                hv);
            ok("horas da Steam lidas certo", hv.Count == 2 && hv["10"] == 90 && hv["20"] == 5);
            ok("fundo: a tela nunca fica vazia atras", TemFundo(j.raiz));
            ok("tempo jogado por extenso", Ficha.Tempo(45) == "45 min" && Ficha.Tempo(90) == "1 h 30 min" &&
                                               Ficha.Tempo(6000) == "100 h");
            ok("abertura: mais horas, torre mais alta",
               Abertura.Altura(6000, 6000) > Abertura.Altura(600, 6000) &&
                   Abertura.Altura(600, 6000) > Abertura.Altura(0, 6000) && Abertura.Altura(0, 0) > 0);
            var a = j.abertura;
            int quantas = l.Count(f => f.Fundo != null && Artes.Buscar(dir, Ficha.Numero(f.G)));
            o.Add("artes grandes buscadas agora: " + quantas);
            j.Ir(0, true);
            ok("arte grande: numero estranho nao vira endereco",
               !Artes.Buscar(dir, "../x") && !Artes.Buscar(dir, ""));
            var pr = new Dictionary<string, KeyValuePair<string, bool>>();
            Action<string, string, bool> por = (x, y, z) => pr[x] = new KeyValuePair<string, bool>(y, z);
            por("fundo", "25 programas deram a vez", true);
            por("graficos", "5 jogos prontos", true);
            double t = 0;
            Action<double> ate = f =>
            {
                for (; t < f; t += 1 / 60.0)
                {
                    a.Etapas(pr, t);
                    a.Quadro(t);
                }
            };
            ate(1.7);
            foto("0_torres1");
            ate(3.3);
            foto("0_torres2");
            ate(7);
            ok("abertura: espera o preparo terminar", !a.Pronta && !a.Acabou);
            foto("0_torres3");
            por("espaco", "5,7 GB livres de 8,0 GB", true);
            por("windows", "1 ajuste não deu certo", false);
            por("placa", "41 °C, fria", true);
            ate(8.75);
            ok("abertura: mostra as cinco etapas", a.Pronta);
            foto("0_torres4");
            ate(10.2);
            foto("0_torres5");
            ate(12.2);
            foto("0_torres6");
            j.casa.Opacity = 1;
            ate(13.9);
            foto("0_torres7");
            ate(16);
            ok("abertura: termina sozinha", a.Acabou);
            var a2 = new Abertura(new List<Torre> { new Torre { Nome = "x", Cor = Colors.Gray } });
            double t2 = 0;
            var so = new Dictionary<string, KeyValuePair<string, bool>> {
                { Preparo.FIM, new KeyValuePair<string, bool>("O app está pausado", false) }
            };
            for (; t2 < Abertura.SOBEM + Abertura.LOGO + Abertura.SAI + 0.8; t2 += 1 / 60.0)
            {
                a2.Etapas(so, t2);
                a2.Quadro(t2);
            }
            ok("abertura: app pausado nao prende a tela", a2.Acabou);
            a2 = new Abertura(new List<Torre>());
            for (t2 = 0; t2 < Abertura.DEMORA + Abertura.LOGO + Abertura.SAI + 0.1; t2 += 1 / 60.0)
                a2.Quadro(t2);
            ok("abertura: sem resposta do app, segue sozinha", a2.Acabou);
            var onda = Onda.Fundo(j.abertura.Sinos());
            ok("abertura: som sem estourar", onda.Max(x => Math.Abs(x)) < 0.98 &&
                                                 Onda.Acorde().Max(x => Math.Abs(x)) < 0.98 &&
                                                 onda.Max(x => Math.Abs(x)) > 0.1);
            var rl = Stopwatch.StartNew();
            a2 = new Abertura(
                l.Take(10).Select(f => new Torre { Nome = f.G.Titulo, Cor = Colors.Gray, Min = f.Min }));
            rl.Restart();
            for (int i = 0; i < 600; i++)
                a2.Quadro(3 + i / 1000.0);
            o.Add("abertura: " + (rl.Elapsed.TotalMilliseconds / 600).ToString("0.000") +
                  " ms de conta por quadro");
            j.preparo = pr;
            pr["windows"] = new KeyValuePair<string, bool>("Ajustes certos", true);
            pr[Preparo.FIM] = new KeyValuePair<string, bool>("PC pronto", true);
            j.FimDaAbertura();
            j.ctl.Novas();
            foto("1_aquecer");
            ok("abertura: sai da tela", !j.raiz.Children.Contains(a));
            j.Dicas();
            j.Relogio();
            foto("1_inicio");
            if (l.Count > 5)
            {
                j.Ir(5);
                foto("2_outro");
            }
            j.Ir(Math.Max(0, l.FindIndex(f => f.Fundo == null)));
            foto("3_sem_arte");
            j.Ir(l.FindIndex(f => f.G.Titulo.StartsWith("Cyberpunk")));
            foto("3_claro");
            {
                j.volume = Math.Max(0, j.volume);
                j.VerVolume();
                foto("5_volume");
                ok("sons: escolhas no painel de volume", j.opcoes.Count == 4 && j.painel.ActualHeight < 880);
                j.Fechar();
                Mapa.Teste = pasta;
                Pedido.Testar(ok);
                var pz = j.fichas[j.sel];
                j.VerControle(pz);
                foto("3_controle");
                if (j.opcoes.Count > 0)
                {
                    j.opcoes[0].F();
                    ok("controle no teclado: escolher liga e mostra os botoes",
                       j.opcoes.Count == 5 && j.painel.ActualHeight < 880);
                    foto("3_controle2");
                    j.VerBotoes(0);
                    foto("3_botoes");
                    j.NoPainel(Tecla.Dir);
                    ok("controle no teclado: trocar a tecla de um botao",
                       j.mapa.Bot[0] == "Enter" && Mapa.Todos(dir)[pz.G.Nome].Bot[0] == "Enter" &&
                           j.painel.ActualHeight < 880);
                    j.NoPainel(Tecla.Quadrado);
                    j.NoPainel(Tecla.Voltar);
                    j.Fechar();
                }
                var lo = j.fichas.FirstOrDefault(EhLol);
                if (lo != null)
                {
                    j.VerLol(lo);
                    foto("3_lol");
                    ok("LoL: painel cabe na tela", j.painel.ActualHeight < 880);
                    j.Fechar();
                }
                File.Delete(IOPath.Combine(pasta, "controles.txt"));
            }
            {
                j.VerTrofeus();
                j.tFiltro = 0;
                j.ArrumarTrofeus();
                foto("9_trofeus0");
                ok("trofeus: aba propria, e L1 e R1 passam por todas", j.modo == "trofeus" && j.Onde == 4);
                for (int k = 1; k < 4; k++)
                {
                    j.NosTrofeus(Tecla.Quadrado);
                    foto("9_trofeus" + k);
                }
                ok("trofeus: trofeu do app nao abre tela de jogo", j.tFiltro == 3 && j.premios.Count == 15);
                j.AbrirTrofeu();
                j.NosTrofeus(Tecla.Quadrado);
                j.NosTrofeus(Tecla.Ok);
                foto("9_caminho0");
                int antesC = j.cLista.Count;
                j.NosTrofeus(Tecla.Baixo);
                ok("trofeus: abre o que falta do jogo", j.modo == "caminho" && antesC == 9 && j.cSel == 1);
                j.NosTrofeus(Tecla.Dir);
                bool pg = j.cSel == CPAG;
                j.cSel = j.cLista.Count - 1;
                bool sec = j.Secreta(j.cLista[j.cSel]);
                j.MontarCaminho();
                foto("9_caminho1");
                j.NosTrofeus(Tecla.Ok);
                ok("trofeus: a secreta so aparece quando a pessoa pede",
                   pg && sec && !j.Secreta(j.cLista[j.cSel]));
                j.NosTrofeus(Tecla.Quadrado);
                foto("9_caminho2");
                ok("trofeus: as ganhas em outra lista", j.camFeitas && j.cLista.Count == 45);
                j.NosTrofeus(Tecla.Voltar);
                ok("trofeus: voltar cai na aba", j.modo == "trofeus");
                j.FiltrarTrofeus(1);
                j.AbrirTrofeu();
                foto("9_caminho3");
                ok("trofeus: jogo platinado mostra as ganhas", j.cam.Completo && j.camFeitas);
                j.NosTrofeus(Tecla.Voltar);
                j.NosTrofeus(Tecla.Voltar);
                ok("trofeus: voltar de novo cai nos jogos", j.modo == "");
                ok("trofeus: procura de dica com espacos e acentos",
                   Procura("Jogo & cia", "Olá") ==
                       "https://www.youtube.com/results?search_query=Jogo%20%26%20cia%20Ol%C3%A1");
                if (j.fichas.Count > 0)
                {
                    j.VerConquistas(j.fichas[j.sel]);
                    ok("trofeus: aberto pela pagina do jogo, volta para ela", j.modo == "caminho");
                    j.NosTrofeus(Tecla.Voltar);
                    ok("trofeus: e volta para a tela inicial", j.modo == "");
                }
            }
            {
                var sm = new Semana { Dia = new[] { 0, 95, 42, 180, 0, 260, 75 }, Total = 652, Antes = 500,
                                      Jogos = j.fichas.Take(5)
                                                  .Select((q, i) => new KeyValuePair<string, int>(
                                                              q.G.Titulo, 300 - i * 62))
                                                  .ToList() };
                j.VerSemana(sm, new DateTime(2026, 12, 26));
                foto("3_semana");
                ok("semana: cabe na tela",
                   j.painel.ActualHeight < 880 && j.opcoes.Count == Math.Min(5, j.fichas.Count));
                j.Fechar();
            }
            {
                var po = j.fichas[j.sel];
                j.VerOtimo(po);
                foto("3_otimo");
                ok("otimizar: painel com os dois jeitos cabe na tela",
                   j.opcoes.Count >= 1 && j.painel.ActualHeight < 880);
                j.Fechar();
                var camada = Antigo.LerCamada;
                Antigo.LerCamada = x => null;
                Antigo.Guardar(po.G.Nome, new Exame { Exe = "antigo.exe", Ano = 2012, Bits = 32, Velho = true,
                                                      Dx = "DirectX 9", Motor = "Unreal Engine 3" });
                j.VerOtimo(po);
                foto("3_otimo_antigo");
                ok("jogo antigo: analise e preparo cabem na tela",
                   j.opcoes.Count >= 3 && j.painel.ActualHeight < 880);
                j.MostrarRaiox(po, null, 0, Raiox.Pensar(new Raiox.Dados {
                    Hz = 100, Fps = 136, Travadas = 39.8, Mem = 7.6, Cheia = true, Disco = "E", Tipo = "ssd",
                    Melhor = "F|nvme", LivreMelhor = 124, Tam = 90, Livre = 325, Total = 953, Erros = 4,
                    Criando = true }));
                foto("3_mudou");
                j.MostrarRaios(Enumerable.Range(0, 8).Select(k => new Medido {
                    F = po, D = new Raiox.Dados { Travadas = 9 + k * 4, Cheia = k % 2 == 0, Tipo = "hdd" } }).ToList());
                foto("3_raios");
                ok("raio-x dos jogos: seis piores primeiro, e cabe",
                   j.modo == "raios" && j.opcoes.Count == 7 && j.painel.ActualHeight < 880);
                j.MostrarRaiox(po, null, 0, Raiox.Pensar(new Raiox.Dados {
                    Hz = 100, Fps = 136, Travadas = 39.8, Mem = 7.6, Cheia = true, Disco = "E", Tipo = "ssd",
                    Melhor = "F|nvme", LivreMelhor = 124, Tam = 90, Livre = 325, Total = 953, Erros = 4,
                    Criando = true }));
                ok("raio-x do jogo: abre e cabe com quatro dicas", j.modo == "mudou" && j.opcoes.Count == 1 &&
                                                         j.painel.ActualHeight < 880);
                Antigo.Guardar(po.G.Nome, null);
                Antigo.LerCamada = camada;
                j.Fechar();
                j.VerMais(po);
                foto("3_mais");
                {
                    var cs0 = Saves.Casa;
                    Saves.Casa = IOPath.Combine(pasta, "saves_tela");
                    var ds = IOPath.Combine(Saves.Casa, Regex.Replace(po.G.Titulo, @"[^\w \-]", "").Trim());
                    Directory.CreateDirectory(ds);
                    for (int i = 0; i < 6; i++)
                        File.WriteAllBytes(
                            IOPath.Combine(ds, DateTime.Now.Date.AddDays(-i).AddHours(14 + i).ToString(
                                                   "yyyyMMdd_HHmmss") +
                                                   ".zip"),
                            new byte[900000 * (i + 1)]);
                    j.VerSaves(po);
                    foto("5_saves");
                    ok("jogos salvos: copiar e as copias cabem na tela",
                       j.opcoes.Count == 7 && j.painel.ActualHeight < 880);
                    j.VoltarSave(po, Saves.Copias(po.G.Titulo)[1]);
                    foto("5_saves_certeza");
                    ok("jogos salvos: pergunta antes, com nao mexer primeiro",
                       j.opcoes.Count == 2 && j.opcao == 0);
                    Saves.Casa = cs0;
                    j.VerMais(po);
                }
                ok("mais: as opcoes do jogo num lugar so",
                   j.opcoes.Count >= 1 && j.painel.ActualHeight < 880);
                j.Fechar();
            }
            j.Ir(l.Count - 1);
            foto("4_ultimo");
            j.Energia();
            foto("5_energia");
            j.timer = new Cronometro();
            j.VerTimer(0);
            if (j.opcoes.Count == 3)
            {
                ok("timer: controle troca o tempo e o fim", j.timerMin == 60);
                j.NoPainel(Tecla.Dir);
                j.opcoes[1].F();
                ok("timer: escolhas aparecem", j.timerMin == 90 && j.timerFim == "suspender" && j.opcao == 1);
            }
            foto("5_timer");
            j.VerAbertos(new List<ProgramaAberto> {
                new ProgramaAberto { Nome = "Discord", Titulo = "Sala de voz",
                                     Exe = System.Reflection.Assembly.GetExecutingAssembly().Location },
                new ProgramaAberto { Nome = "Google Chrome", Titulo = "Guia do jogo - Google Chrome",
                                     Exe = "" }
            });
            foto("5_abertos");
            ok("abertos: lista cabe na tela e da para fechar",
               j.opcoes.Count == 2 && j.painel.ActualHeight < 880);
            j.Usar(Tecla.PS);
            ok("abertos: o mesmo botao fecha a lista", j.modo == "");
            j.VerAbertos(new List<ProgramaAberto>());
            foto("5_abertos_vazio");
            ok("abertos: sem programas", j.opcoes.Count == 0);
            j.Energia();
            {
                int fb = Forca.Barrados;
                j.opcoes[0].F();
                ok("energia: teste nunca suspende nem desliga o PC",
                   !Forca.Pode && Forca.Barrados == fb + 1 && !Forca.Desligar("/s /t 0"));
            }
            j.VerStandby();
            foto("5_standby");
            j.Fechar();
            j.naFila =
                new List<Baixa> { new Baixa { Nome = "Baldur's Gate 3", Feito = 0 },
                                  new Baixa { Nome = "Hades II", Quando = DateTime.Today.AddHours(23.5) },
                                  new Baixa { Nome = "Elden Ring", Quando = DateTime.Today.AddDays(9) } };
            j.baixando =
                new Download { Id = "1", Nome = "Baldur's Gate 3", Feito = 64, Vel = 23 << 20, Falta = 1500 };
            j.fimBaixa = "desligar";
            j.MontarDownloads(0);
            j.chipBaixa.Visibility = Visibility.Visible;
            j.chipTexto.Text = "64%";
            foto("5_standby2");
            j.Certeza("Desligar o PC?", "Desligar", "/s /t 0");
            foto("5_certeza");
            j.Fechar();
            j.VerStandby();
            ok("standby: explica antes de comecar",
               j.modo == "standby" && j.opcoes.Count == (j.baixando != null || j.naFila.Count > 0 ? 6 : 5) &&
                   j.painel.ActualHeight < 880);
            j.Fechar();
            j.Ir(0);
            j.med.Ler();
            Thread.Sleep(300);
            j.med.Ler();
            j.programas = Espaco.Ver();
            j.avisos = Saude.Ver();
            j.Encher();
            foto("6_saude0");
            j.programas =
                new List<Ocupa> { new Ocupa { Nome = "a", Titulo = "Google Chrome", VideoMB = 410,
                                              Fecha = true },
                                  new Ocupa { Nome = "b", Titulo = "Discord", VideoMB = 180, Fecha = true },
                                  new Ocupa { Nome = "c", Titulo = "Stremio", VideoMB = 60, Fecha = true } };
            j.Encher();
            j.NoPainel(Tecla.Baixo);
            foto("6_saude");
            foto("6_saude");
            j.Fechar();
            foreach (var x in TestarTestador())
                o.Add(x);
            {
                var mu = Tocador.Agora;
                Tocador.Agora =
                    new Musica { Titulo = "Noite na cidade", Artista = "Banda de exemplo", Toca = true };
                j.VerCentral();
                foto("6_central");
                foto("6_central");
                Tocador.Agora = mu;
                j.Fechar();
            }
            foreach (var sy in new[] { true, false })
            {
                j.VerTestador();
                j.prova.Sony = sy;
                j.MontarTestador();
                foto("6_testador");
                var tq = DateTime.Now;
                for (int q = 0; q < 8; q++)
                {
                    var cq = new Controle.Cru { Tem = true,
                                                Sony = sy,
                                                Bot = 1 << q | 1 << 12,
                                                Lx = Math.Cos(q * Math.PI / 4),
                                                Ly = Math.Sin(q * Math.PI / 4),
                                                Rx = 0.3,
                                                Ry = 0.1,
                                                L2 = 1,
                                                R2 = 0.4 };
                    j.prova.Passo(cq, tq = tq.AddSeconds(1));
                    j.PintarTeste(cq);
                }
                foto(sy ? "6_testador_ps" : "6_testador_xbox");
                foto(sy ? "6_testador_ps" : "6_testador_xbox");
                j.SairTestador();
            }
            j.Dormir(true);
            ok("vitrine: modo leve escurece sem carregar imagens", j.dormindo && j.vitrine == null);
            j.Acordar();
            j.Dormir(false);
            foto("9_vitrine0");
            j.vitTroca = DateTime.MinValue;
            j.Vitrine();
            foto("9_vitrine0");
            foto("9_vitrine0");
            foto("9_vitrine1");
            foto("9_vitrine2");
            ok("vitrine: mostra arte de um jogo",
               j.vitrine != null && (j.vitA.Source != null || j.vitB.Source != null));
            j.vitDesde = DateTime.Now.AddMinutes(-31);
            j.Vitrine();
            ok("vitrine: depois de 30 minutos so escurece", j.vitrine == null);
            j.Acordar();
            ok("vitrine: acorda no primeiro toque", !j.dormindo && j.vitrine == null);
            foto("9_acordou");
            ok("vitrine: some depressa, sem misturar duas telas",
               j.saindo == null && !j.raiz.Children.OfType<Canvas>().Any(c => c.Background == Brushes.Black));
            j.Cascata();
            foto("9_cascata");
            foto("9_cascata2");
            ok("cascata: tudo termina no lugar",
               j.capas.All(c => Math.Abs(c.T.Y) < 0.5) &&
                   j.atalhos.All(x => Math.Abs(De(x.B).T.Y) < 0.5 && x.B.Opacity > 0.99));
            int guarda = j.sel;
            j.Ir(j.fichas.Count - 1, true);
            j.Limite(1);
            j.Limite(1);
            foto("9_limite");
            for (int fl = 0; fl < 4 && Math.Abs(j.rolagem.X - j.rolagemAlvo) >= 0.5; fl++)
                foto("9_limite");
            ok("fim da fila: volta para o lugar", Math.Abs(j.rolagem.X - j.rolagemAlvo) < 0.5);
            j.Ir(guarda, true);
            j.Encher();
            ok("desempenho: cabe na tela", j.gaveta.ActualHeight + 50 <= 1080);
            j.Fechar();
            j.Lancar(l[0]);
            foto("7_abrindo");
            ok("abertura: tem o botao Cancelar", j.palcoCancela != null && j.palcoCancela.IsVisible);
            {
                j.abrindo = l[0];
                j.recado.Text = Cena.Estado(false, 12, 26);
                foto("7_aguardando");
                ok("abertura: tempo visível sem cortar o texto", j.recado.Text.Contains("00:12") &&
                   j.recado.ActualHeight <= 80 && j.recado.ActualWidth <= 1920);
                j.NoPainel(Tecla.Voltar);
                var pd = Pedido.Ler().LastOrDefault();
                ok("abertura: cancelar volta para os jogos e avisa o app",
                   j.abrindo == null && j.modo == "" && pd != null && pd[0] == "cancelar" &&
                       pd[1] == l[0].G.Nome);
                j.Lancar(l[0]);
            }
            j.Painel("abrindo", "Jogo está demorando", null);
            j.Por("Continuar esperando", () =>
                                         {});
            j.PeDoPainel();
            foto("7_demora");
            ok("demora: a tela de inicio nao aparece por baixo", j.frente.Opacity < 0.02);
            j.Fechar();
            foto("1_volta");
            j.LerFotos();
            foto("1_volta2");
            ok("inicio: botoes do jogo e atalhos na tela",
               j.acoes.Count >= 1 && j.atalhos.Count >= 4 && j.andar == 1);
            j.Pilha(new Carga { Nivel = 75, Carregando = true });
            j.NaCasa(Tecla.Cima);
            foto("1_acoes");
            j.Pilha(new Carga { Nivel = 15 });
            ok("inicio: para cima chega nos botoes do jogo", j.andar == 0);
            j.NaCasa(Tecla.Dir);
            j.NaCasa(Tecla.Voltar);
            ok("inicio: voltar desce para os jogos", j.andar == 1);
            j.NaCasa(Tecla.Baixo);
            foto("1_atalhos");
            ok("inicio: para baixo chega nos atalhos", j.andar == 2 && !j.NaCasa(Tecla.L1));
            j.NaCasa(Tecla.Cima);
            j.VerVolume();
            foto("5_volume");
            j.Fechar();
            j.VerFotos();
            foto("8_capturas");
            foto("8_capturas");
            if (j.vistas.Count > 0)
            {
                j.AbrirFoto();
                foto("8_foto");
            }
            {
                j.modo = "capturas";
                j.vistas = j.fichas.Where(x => x.Fundo != null)
                               .Take(11)
                               .Select((x, i) => new Foto { Arq = x.Fundo, Jogo = x.G.Titulo,
                                                            Quando = DateTime.Now.AddHours(-7 * i) })
                               .ToList();
                j.foto = 0;
                j.MontarFotos();
                if (j.vistas.Count > 9)
                {
                    j.NasFotos(Tecla.Dir);
                    j.NasFotos(Tecla.Dir);
                    foto("8_galeria");
                    foto("8_galeria");
                    ok("capturas: a grande acompanha a fita",
                       j.galNome.Text == j.vistas[2].Jogo && j.galA.Source != null);
                    ok("clima: o fundo pega a cor da imagem",
                       j.climaA.Source != null && j.climaDe == j.vistas[2].Arq);
                    j.NasFotos(Tecla.Baixo);
                    foto("8_galeria2");
                    ok("capturas: baixo vira a pagina da fita",
                       j.foto == Math.Min(10, j.vistas.Count - 1) &&
                           j.quadros.Count == Math.Min(8, j.vistas.Count - 8));
                }
                var md = new byte[4 * 9];
                md[16] = 90;
                var me = Media(md, 9, 1, 1, 0, 1);
                ok("clima: o borrado espalha a luz sem criar brilho",
                   me[12] == 30 && me[16] == 30 && me[20] == 30 && me[8] == 0);
            }
            j.vistas = new List<Foto>();
            j.modo = "capturas";
            j.MontarFotos();
            foto("8_sem_capturas");
            j.SairApps();
        }
        else
        {
            j.preparo = new Dictionary<string, KeyValuePair<string, bool>> {
                { Preparo.FIM, new KeyValuePair<string, bool>("PC pronto", true) }
            };
            j.FimDaAbertura();
            j.ctl.Novas();
            j.Ir(0);
            j.med.Ler();
            Thread.Sleep(300);
            j.med.Ler();
            j.Encher();
            foto("1_parte2");
            ok("parte 2: comeca na tela inicial", !j.raiz.Children.Contains(j.abertura));
            if (j.fichas.Count > 1)
            {
                j.vivo = new IntPtr(1);
                j.vivoNome = j.fichas[0].G.Nome;
                j.MontarAcoes();
                j.Dicas();
                foto("1_vivo");
                ok("jogo aberto atras: o botao vira Voltar ao jogo",
                   j.acoes[0].Nome == "Voltar ao jogo" &&
                       !j.OutroVivo(new Ficha { G = j.fichas[0].G, App = "x" }));
                var ov = j.fichas.First(x => x.App == null && x.G.Nome != j.vivoNome);
                ok("jogo aberto atras: nao abre outro por cima",
                   j.OutroVivo(ov) && j.modo == "jogovivo" && j.opcoes.Count == 2 && j.abrindo == null);
                foto("5_vivo_outro");
                j.Fechar();
                j.Energia();
                ok("jogo aberto atras: energia oferece a volta", j.opcoes.Count == 7);
                foto("5_vivo_energia");
                j.Fechar();
                for (int kv = 0; kv < 3; kv++)
                    j.OlharVivo();
                ok("jogo aberto atras: fechou, volta a ser Jogar",
                   j.vivo == IntPtr.Zero && j.acoes[0].Nome == "Jogar");
            }
        }
        if (parte == 1)
            return o.ToArray();
        o.AddRange(TestarCasa(pasta));
        o.AddRange(TestarApps());
        o.AddRange(TestarLeve(pasta));
        o.AddRange(TelaConsole.Testar(pasta));
        o.AddRange(OutraTela.Testar());
        o.AddRange(Atualiza.Testar(pasta));
        o.AddRange(Semana.Testar());
        o.AddRange(Gosto.Testar(pasta));
        o.AddRange(Pagina.Testar(pasta));
        o.AddRange(Colecao.Testar(pasta));
        o.AddRange(Recomp.Testar(pasta));
        {
            var ta = Mapa.Teste;
            Mapa.Teste = pasta;
            var rz = Recomp.Todos[0];
            j.VerRecomp(j.Fechar);
            foto("9_recomp");
            ok("recomp: a lista cabe na tela",
               j.opcoes.Count == Recomp.Todos.Length && j.painel.ActualHeight < 880);
            j.rec = rz;
            j.recArqs =
                Enumerable.Range(1, 7).Select(x => "C:\\Downloads\\Meu arquivo " + x + ".z64").ToList();
            j.VerUmRecomp(rz);
            foto("9_recomp_arquivos");
            ok("recomp: escolher o arquivo original",
               j.modo == "recompum" && j.opcoes.Count >= 7 && j.painel.ActualHeight < 880);
            j.recArqs = new List<string>();
            rz.Fase = "errado";
            j.VerUmRecomp(rz);
            foto("9_recomp_errado");
            ok("recomp: sem arquivo nao ha o que instalar", j.opcoes.Count <= 2);
            rz.Fase = "baixando";
            rz.Pct = 42;
            j.VerUmRecomp(rz);
            foto("9_recomp_baixando");
            ok("recomp: mostra o andamento", j.modo == "recompvai");
            rz.Fase = "pronto";
            int nt = j.todas.Count;
            j.MudouRecomp(rz);
            ok("recomp: entra nos jogos do console", j.todas.Count == nt + 1);
            j.todas.RemoveAt(nt);
            j.Rearrumar(j.fichas[0]);
            rz.Fase = "";
            rz.Pct = 0;
            j.modo = "recompum";
            j.NoPainel(Tecla.Voltar);
            ok("recomp: voltar cai na lista", j.modo == "recomp");
            j.NoPainel(Tecla.Voltar);
            ok("recomp: e depois sai", j.modo == "");
            Mapa.Teste = ta;
        }
        if (j.fichas.Count > 4)
        {
            var gf = j.fichas[3];
            var g0 = j.fichas[1];
            var antes = j.todas.Select(x => x.Fav).ToList();
            gf.Fav = true;
            g0.Fora = true;
            j.Rearrumar(gf);
            ok("favoritos: a fileira muda na hora e o jogo segue escolhido",
               j.fichas.IndexOf(gf) == j.sel && j.sel <= antes.Count(x => x) && !j.fichas.Contains(g0) &&
                   j.capas.Count == j.fichas.Count);
            foto("3_favorito");
            j.VerMais(gf);
            foto("3_mais_fav");
            ok("mais: o painel cabe na tela", j.painel.ActualHeight < 880);
            j.VerGosto(gf);
            foto("3_gosto");
            j.Fechar();
            j.livros = Livro.Juntar(j.todas.Concat(j.programasTV), Contas.ParaBaixar());
            j.leuLivros = DateTime.Now;
            j.VerBiblioteca();
            foto("8_bib_fav");
            j.filtro = 5;
            j.Arrumar();
            foto("8_bib_fora");
            j.filtro = 0;
            j.SairApps();
            gf.Fav = false;
            g0.Fora = false;
            Gosto.Marcar(j.todas, Gosto.Ler(dir));
            j.Rearrumar(j.todas[0]);
        }
        o.Add((Tirar(1000, new[] { 200.0, 250, 200 }, 1744) == 0 &&
                       Tirar(1100, new[] { 200.0, 250, 200 }, 1744) == 1 &&
                       Tirar(1740, new[] { 200.0, 250, 200 }, 1744) == 3
                   ? "PASSOU  "
                   : "FALHOU  ") +
              "inicio: dicas nunca encostam na barra de atalhos");
        o.AddRange(MenuJogo.Testar(pasta, dir));
        o.AddRange(Livro.Testar());
        o.AddRange(Musica.Testar());
        o.AddRange(Atalho.Testar(pasta));
        o.AddRange(Ouvido.Testar());
        o.AddRange(Botoes.Testar(pasta));
        o.AddRange(Pulo.Testar());
        o.AddRange(Foco.Testar());
        o.AddRange(DesligaControle.Testar());
        o.AddRange(Leitor.Testar());
        o.AddRange(Direto.Testar(pasta));
        {
            var au = Audio.Padrao();
            var fu = Audio.EmUso(au);
            var rs = Stopwatch.StartNew();
            var ac = Audio.Aceitos();
            o.Add("som: em uso " + (fu == null ? "nada" : fu.Som + ", " + fu.Nivel) + "; aceita " +
                  string.Join(" / ", ac.Select(x => x.Som + " " + x.Nivel).ToArray()) + "; " +
                  rs.ElapsedMilliseconds + " ms");
        }
        {
            Mapa.Teste = pasta;
            File.Delete(IOPath.Combine(pasta, "atalhos.txt"));
            File.Delete(IOPath.Combine(pasta, "botoes.txt"));
            File.Delete(IOPath.Combine(pasta, "colecoes.txt"));
            j.colecoes.Clear();
            j.pg.Grupo = "";
            j.Rearrumar(j.fichas.Count > 0 ? j.fichas[0] : null);
            Tocador.Agora =
                new Musica { Titulo = "Noite na cidade",
                             Artista = "Banda de exemplo",
                             App = "Spotify",
                             Toca = true,
                             Pos = 80,
                             Fim = 200,
                             Lida = DateTime.Now,
                             Capa = j.fichas[0].Capa == null ? null : j.Img(j.fichas[0].Capa, 200) };
            Tocador.Vez++;
            j.OlharMusica();
            foto("1_musica");
            j.Fechar();
            ok("nome: pasta volta a ter dois-pontos",
               NomeBonito("Jogo- Parte Dois") == "Jogo: Parte Dois" &&
                   NomeBonito("Spider-Man 2 - X") == "Spider-Man 2 - X");
            j.Ir(j.fichas.Count - 1);
            foto("3_sem_icone");
            j.Ir(0);
            j.PorEstilo("gaveta");
            foto("1_gaveta");
            ok("gaveta: comeca fechada, nos botoes do jogo",
               j.andar == 0 && j.mGaveta.Alvo == 0 && LerEstilo(pasta) == "gaveta");
            j.NaCasa(Tecla.Baixo);
            foto("1_gaveta_aberta");
            ok("gaveta: direcional para baixo sobe os jogos", j.andar == 1 && j.mGaveta.Alvo == 1);
            j.NaCasa(Tecla.Voltar);
            ok("gaveta: voltar recolhe", j.andar == 0 && j.mGaveta.Alvo == 0);
            {
                var gc = j.fichas[2];
                int nf = j.fichas.Count;
                j.VerGosto(gc);
                foto("3_gosto");
                j.VerColecoes(gc.G.Titulo, () => j.VerGosto(gc));
                foto("8_col_vazia");
                ok("colecoes: comeca com a nova", j.opcoes.Count == 3);
                j.NovaColecao("Com amigos");
                j.NovaColecao("Zerar");
                j.NovaColecao("com AMIGOS");
                foto("8_col");
                ok("colecoes: cria, nao repete e marca o jogo",
                   j.colecoes.Count == 2 && j.colecoes.All(c => c.Jogos.Contains(gc.G.Titulo)) &&
                       j.opcoes.Count == 5 && j.painel.ActualHeight < 880);
                j.opcoes[1].F();
                ok("colecoes: tirar o jogo", j.colecoes[1].Jogos.Count == 0 && j.modo == "colecoes");
                j.VerAparece();
                j.NoPainel(Tecla.Esq);
                ok("colecoes: grupo sem jogo mostra todos", j.pg.Grupo == "Zerar" && j.fichas.Count == nf);
                foto("7_grupo_vazio");
                j.NoPainel(Tecla.Esq);
                foto("7_grupo");
                ok("colecoes: a tela inicial mostra so o grupo",
                   j.pg.Grupo == "Com amigos" && j.fichas.Count == 1 && j.fichas[0] == gc &&
                       j.painel.ActualHeight < 880);
                j.Fechar();
                foto("1_grupo");
                j.VerForaDoGrupo(j.todas.First(x => x != gc));
                foto("8_livro_grupo");
                j.Fechar();
                j.livros = Livro.Juntar(j.todas, new Titulo[0]);
                j.leuLivros = DateTime.Now;
                foreach (var nc in new[] { "Corrida em família", "Terror com a luz apagada",
                                           "Jogar no fim de semana", "Jogos curtos para relaxar" })
                    j.colecoes.Add(new Colecao { Nome = nc });
                j.filtro = Livro.FILTROS.Length;
                j.VerBiblioteca();
                foto("8_bib_col");
                foto("8_bib_col");
                ok("colecoes: viram filtro da biblioteca", j.estante.Count == 1 && j.estante[0].F == gc);
                j.Filtrar(j.Filtros - 1);
                foto("8_bib_col2");
                ok("colecoes: muitos filtros cabem na tela",
                   j.filtro == j.Filtros - 1 && j.estante.Count == 0);
                j.filtro = 0;
                j.SairApps();
                {
                    var lx = new Livro { Nome = "Jogo de fora", Id = "", Loja = "Epic", Olhou = true };
                    j.livros = new List<Livro> { lx };
                    j.leuLivros = DateTime.Now;
                    j.VerBiblioteca();
                    j.AbrirLivro();
                    j.opcoes[j.opcoes.Count - 1].F();
                    bool abriu = j.modo == "colecoes";
                    j.NoPainel(Tecla.Voltar);
                    foto("8_col_volta");
                    ok("colecoes: voltar para a biblioteca tira o painel",
                       abriu && j.modo == "biblioteca" && j.veu.Visibility != Visibility.Visible ||
                           j.veu.Opacity < 0.05);
                    j.SairApps();
                }
                j.VerColecoes(gc.G.Titulo, null);
                j.NoPainel(Tecla.Quadrado);
                foto("8_col_apagar");
                ok("colecoes: apagar pergunta antes", j.modo == "colapagar" && j.colecoes.Count == 6);
                j.opcoes[1].F();
                ok("colecoes: apagada, a tela inicial volta a mostrar todos",
                   j.colecoes.Count == 5 && j.pg.Grupo == "" && j.fichas.Count == nf);
                j.colecoes.Clear();
                Colecao.Guardar(dir, j.colecoes);
                j.livros = null;
                j.Fechar();
                j.pg.Descanso = 1;
                j.Dormir();
                ok("descanso: so escurecer nao monta a arte", j.dormindo && j.vitrine == null);
                j.Acordar();
                j.pg.Descanso = 0;
                j.Ir(0, true);
            }
            {
                j.PorEstilo("fileira");
                j.MontarAtalhos();
                j.VerPersonalizar();
                foto("7_pers");
                foto("7_pers");
                ok("personalizar: o painel cabe na tela", j.opcoes.Count == 9 && j.painel.ActualHeight < 880);
                j.NoPainel(Tecla.Baixo);
                j.NoPainel(Tecla.Dir);
                foto("7_pers_grandes");
                ok("personalizar: capas crescem na hora", j.pg.Capas == 2 && j.ALT > 340 &&
                                                              j.capas.Count == j.fichas.Count &&
                                                              Pagina.Ler(pasta).Capas == 2);
                j.NoPainel(Tecla.Dir);
                foto("7_pers_pequenas");
                j.NoPainel(Tecla.Baixo);
                j.NoPainel(Tecla.Dir);
                j.NoPainel(Tecla.Dir);
                j.NoPainel(Tecla.Baixo);
                j.NoPainel(Tecla.Dir);
                foto("7_pers_escuro");
                ok("personalizar: fundo escuro e moldura colorida", j.pg.Fundo == 2 && j.pg.Moldura == 1);
                j.VerAparece();
                j.opcoes[1].F();
                j.opcoes[3].F();
                foto("7_aparece");
                ok("personalizar: esconde os numeros e mostra a data",
                   !j.pg.Numeros && j.placar.Visibility == Visibility.Collapsed && j.pg.Data &&
                       j.hora.Text.Length > 8);
                j.NoPainel(Tecla.Voltar);
                int na = j.atalhos.Count;
                j.VerBarra();
                var pr = j.Ordem();
                j.NoPainel(Tecla.R1);
                ok("personalizar: botao muda de lugar", j.Ordem()[1] == pr[0] && j.atalhos[1].Nome == pr[0]);
                j.NoPainel(Tecla.Ok);
                foto("7_barra");
                ok("inicio: a barra fica com o essencial e mostra Downloads e Energia",
                   na <= 11 && j.naBarra.Contains("Energia") && j.atalhos.Any(a => a.Nome == "Energia") &&
                       j.atalhos.Any(a => a.Nome == "Downloads"));
                ok("personalizar: botao sai da barra",
                   j.atalhos.Count == na - 1 && j.painel.ActualHeight < 880);
                j.NoPainel(Tecla.Voltar);
                j.VerAbertura();
                foto("7_abertura");
                ok("personalizar: musica de abertura", j.opcoes.Count == 4);
                j.minhas =
                    Enumerable.Range(1, 12).Select(x => "C:\\m\\Música de exemplo " + x + ".mp3").ToList();
                j.EscolherMusica(0);
                j.NoPainel(Tecla.Ok);
                foto("7_minhas");
                j.NoPainel(Tecla.Dir);
                ok("personalizar: escolhe a musica e vira a pagina",
                   j.pg.Abertura == "minha" && j.pagMinhas == 1 && j.painel.ActualHeight < 880);
                j.NoPainel(Tecla.Voltar);
                foto("7_abertura2");
                ok("personalizar: a minha pode continuar na tela", j.opcoes.Count == 5);
                j.NoPainel(Tecla.Voltar);
                ok("musica minha: cheia na abertura, baixa na tela e muda fora dela",
                   Alvo0(true, false, false, true, true) > 0.5 &&
                       Alvo0(false, false, true, true, false) == 0.2 &&
                       Alvo0(false, false, true, false, false) == 0 &&
                       Alvo0(false, false, true, true, true) == 0);
                j.opcoes[8].F();
                ok("personalizar: voltar ao original", j.pg.Capas == 1 && j.ALT == 279 &&
                                                           j.atalhos.Count == na &&
                                                           j.placar.Visibility == Visibility.Visible);
                j.Fechar();
                j.andar = 0;
                j.Andares();
                j.NaCasa(Tecla.Cima);
                foto("7_alto");
                ok("atualizar: botao no alto, acima dos botoes do jogo", j.andar == 3);
                j.NaCasa(Tecla.Ok);
                foto("7_nova");
                ok("atualizar: painel abre pelo alto",
                   j.modo == "nova" && j.opcoes.Count == 1 && j.painel.ActualHeight < 880);
                j.VerNovidades();
                foto("7_novidades");
                ok("novidades: aparecem uma vez so",
                   j.modo == "novidades" && !Atualiza.TemNovidade(pasta) && j.painel.ActualHeight < 880);
                File.WriteAllText(IOPath.Combine(pasta, "visto.txt"), "60");
                ok("novidades: voltam na versao seguinte", Atualiza.TemNovidade(pasta));
                File.Delete(IOPath.Combine(pasta, "visto.txt"));
                j.Fechar();
                j.VerMais();
                foto("5_mais");
                foto("5_mais");
                ok("mais: guarda tudo o que saiu da barra",
                   Pagina.GUARDADOS.All(x => j.guardados.Any(a => a.Nome == x) ||
                                             j.atalhos.Any(a => a.Nome == x)) &&
                       j.opcoes.Count == j.guardados.Count && j.painel.ActualHeight < 880);
                {
                    int me = j.guardados.FindIndex(a => a.Nome == "Desempenho");
                    j.opcoes[me].F();
                    bool foi = j.modo == "saude";
                    j.NoPainel(Tecla.Voltar);
                    ok("mais: voltar de Desempenho cai em Mais", foi && j.modo == "mais" && j.opcao == me);
                }
                j.Fechar();
                j.NaCasa(Tecla.Baixo);
                ok("atualizar: descer volta ao jogo", j.andar == 0);
                j.andar = 1;
                j.Andares();
            }
            j.PorEstilo("biblioteca");
            ok("estilo: biblioteca fica guardada", LerEstilo(pasta) == "biblioteca" && j.mGaveta.Alvo == 1);
            j.PorEstilo("fileira");
            ok("estilo: volta para a fileira", j.andar == 1 && j.bandeja.Visibility == Visibility.Collapsed);
            {
                j.andar = 1;
                j.Andares();
                ok("jogos: a capa escolhida diz o que o botao faz, e so ela fica acesa",
                   j.moldura.Child == j.chamada && j.chamadaDe.StartsWith("Ver o jogo") &&
                       j.acoes[0].B.Background != Calor.Aceso);
                j.Mudar(0);
                ok("jogos: em cima, o Jogar so acende quando escolhido",
                   j.acoes[0].B.Background == Calor.Aceso);
                j.Mudar(1);
                j.Usar(Tecla.Ok);
                bool foi = j.modo == "jogo" && j.pagina == j.fichas[j.sel] && j.abrindo == null;
                j.Usar(Tecla.Ok);
                ok("jogos: a capa abre a pagina do jogo, e um toque duplo nao inicia",
                   foi && j.abrindo == null && j.modo == "jogo");
                bool abriu = false;
                j.escolheu = DateTime.MinValue;
                j.jBotoes[0].F = () => abriu = true;
                j.Usar(Tecla.Ok);
                ok("jogos: na pagina, o Jogar inicia", abriu);
                foto("1_jogo");
                foto("1_jogo");
                ok("pagina do jogo: tudo cabe e so um aceso",
                   j.jCartoes.Count >= 3 && j.jCartoes.Count <= 4 &&
                       j.jBotoes.Count(b => b.B.Background == Calor.Aceso) == 1);
                j.Usar(Tecla.Baixo);
                foto("1_jogo_cartao");
                ok("pagina do jogo: desce para os cartoes",
                   j.jLinha == 1 && j.jBotoes.All(b => b.B.Background != Calor.Aceso));
                j.Usar(Tecla.Ok);
                foto("1_jogo_painel");
                bool pn = j.modo == "otimo";
                j.Usar(Tecla.Voltar);
                ok("pagina do jogo: o painel abre e volta para ela", pn && j.modo == "jogo" && j.jLinha == 1);
                {
                    var fv = j.fotos;
                    var pf = j.pagina;
                    j.fotos = new List<Foto> { new Foto { Arq = pf.Fundo ?? pf.Capa, Jogo = pf.G.Titulo,
                                                          Id = pf.Id, Quando = DateTime.Now } };
                    j.MontarJogo();
                    foto("1_jogo_captura");
                    foto("1_jogo_captura");
                    ok("pagina do jogo: a captura entra num cartao e a pagina fica no lugar",
                       j.jCartoes.Any(x => x.Id == "capturas") && j.jCartoes.Count == 4 &&
                           j.telaApps.RenderTransform.Value.OffsetX == 0);
                    j.fotos = fv;
                    j.MontarJogo();
                    var lon = string.Join(" ", Enumerable.Repeat("palavra comprida", 12));
                    foreach (double pt in new[] { 0.5, -1.0 })
                    {
                        var mi = (Grid)j.Miolo("Trofeu", "Conquistas", new Border { Width = 58, Height = 58 },
                                               lon, lon, lon, pt);
                        mi.Measure(new Size(413, JH - 4));
                        double alto = 0;
                        foreach (FrameworkElement e in mi.Children)
                        {
                            e.Measure(new Size(367, 999));
                            alto += e.DesiredSize.Height;
                        }
                        ok("pagina do jogo: texto comprido nao encosta no pe do cartao " + pt,
                           alto <= JH - 4 - 40);
                    }
                }
                int kc = j.jCartoes.FindIndex(x => x.Id == "conquistas");
                if (kc >= 0)
                {
                    j.jCol = kc;
                    j.Usar(Tecla.Ok);
                    bool cm = j.modo == "caminho";
                    j.Usar(Tecla.Voltar);
                    ok("pagina do jogo: das conquistas volta para ela", cm && j.modo == "jogo");
                }
                int s0 = j.sel;
                j.Usar(Tecla.R1);
                foto("1_jogo_outro");
                ok("pagina do jogo: R1 passa para o proximo",
                   j.modo == "jogo" && j.sel == (s0 + 1) % j.fichas.Count && j.pagina == j.fichas[j.sel]);
                j.Usar(Tecla.PS);
                ok("pagina do jogo: o botao PS abre o menu", j.modo == "abertos" && j.pagina == null);
                j.Usar(Tecla.Voltar);
                j.Ir(s0, true);
                j.Usar(Tecla.Ok);
                j.Usar(Tecla.Voltar);
                ok("pagina do jogo: voltar mostra os jogos",
                   j.modo == "" && j.pagina == null && j.volta == null && j.andar == 1);
                j.MontarAcoes();
                j.Mudar(1);
            }
            {
                j.Ir(0);
                j.Usar(Tecla.R2);
                int g1 = j.sel;
                j.Usar(Tecla.L2);
                int g0 = j.sel;
                j.Mudar(0);
                j.Usar(Tecla.R2);
                ok("jogos: L2 e R2 passam os jogos, tambem de fora da fileira",
                   g1 == 1 && g0 == 0 && j.sel == 1 && j.andar == 1);
                j.Ir(0);
            }
            j.VerTelas();
            foto("5_telas");
            ok("telas: a pergunta tem os dois jeitos", j.modo == "telas" && j.opcoes.Count == 2);
            j.opcoes[0].F();
            ok("telas: guarda a resposta e fecha", Quantas.Ler(pasta) == "uma" && j.modo == "");
            ok("musica: quadro na tela inicial", j.tocaAlvo != null && j.acoes.Contains(j.tocaAlvo));
            j.Mudar(0);
            j.iAcao = j.acoes.Count - 1;
            j.Andares();
            foto("1_musica2");
            j.NaCasa(Tecla.Ok);
            foto("5_musica");
            foto("5_musica");
            j.NaMusica(Tecla.Dir);
            ok("musica: esquerda e direita andam nos botoes", j.opcao == 2);
            {
                var mc = Tocador.Agora;
                Tocador.Agora =
                    new Musica { Titulo = "Outra canção com um nome bem mais comprido que o normal",
                                 Artista = "Dupla de exemplo",
                                 App = "Spotify",
                                 Pos = 20,
                                 Fim = 200,
                                 Lida = DateTime.Now };
                Tocador.Vez++;
                j.OlharMusica();
                foto("5_musica2");
                foto("5_musica2");
                Tocador.Agora = mc;
            }
            ok("musica: painel com pausar, proxima e anterior",
               j.modo == "musica" && j.opcoes.Count >= 3 && j.painel.ActualHeight < 880);
            j.Fechar();
            j.amigos = Amigos.Faz();
            j.VerAmigos();
            foto("5_amigos");
            ok("amigos: pagina e estado no console",
               j.modo == "amigos" && j.opcoes.Count == PAM && j.painel.ActualHeight < 880);
            j.NoPainel(Tecla.Dir);
            ok("amigos: vira a pagina", j.pagAm == 1 && j.opcoes.Count == 1);
            j.NoPainel(Tecla.Esq);
            j.NoPainel(Tecla.Ok);
            foto("5_amigo");
            ok("amigos: o que da para fazer", j.modo == "amigo" && j.opcoes.Count >= 4);
            j.VerProntas(j.amigo);
            foto("5_amigo_prontas");
            j.NoPainel(Tecla.Voltar);
            ok("amigos: voltar cai na pessoa", j.modo == "amigo");
            j.NoPainel(Tecla.Voltar);
            ok("amigos: e depois na lista", j.modo == "amigos");
            j.redes = Amigos.Redes();
            j.MontarAbasAm();
            j.NoPainel(Tecla.R1);
            foto("5_amigos_steam");
            ok("amigos: aba da Steam", j.abasAm[j.abaAm].Tipo == "steam" && j.opcoes.Count == PAM);
            j.NoPainel(Tecla.R1);
            foto("5_amigos_redes");
            ok("amigos: app que nao deixa ler abre na tela dele",
               j.abasAm.Count < 3 || !j.abasAm[j.abaAm].Le && j.opcoes.Count == 1);
            while (j.abaAm != 0)
                j.NoPainel(Tecla.R1);
            ok("amigos: as abas dao a volta ate Todos", j.opcoes.Count == PAM);
            {
                var ab = AbaAmigo.Montar(
                    true, Enumerable.Range(0, 9).Select(i => new Atalho { Nome = "App " + i, Alvo = "x" }));
                ok("amigos: no maximo sete abas, geral primeiro",
                   ab.Count == AbaAmigo.MAX && ab[0].Tipo == "todos" && ab[1].Tipo == "steam" &&
                       ab[2].Tipo == "discord");
            }
            j.Fechar();
            j.doPC = new List<Atalho>();
            for (int i = 1; i < 21; i++)
                j.doPC.Add(new Atalho { Nome = i == 1 ? "Calculadora" : "Programa " + i, Alvo = "x" + i });
            j.VerAtalhos();
            ok("atalhos: adicionar programa ou site", j.opcoes.Count == 2);
            j.opcoes[0].F();
            foto("5_programas");
            ok("atalhos: lista em paginas",
               j.modo == "programas" && j.opcoes.Count == PPC && j.painel.ActualHeight < 880);
            j.NoPainel(Tecla.Dir);
            ok("atalhos: vira a pagina", j.pagPC == 1);
            j.NoPainel(Tecla.Esq);
            j.NoPainel(Tecla.Ok);
            ok("atalhos: adicionou, volta para a tela com ele escolhido",
               j.modo == "" && j.andar == 2 && Atalho.Ler(dir).Any(x => x.Nome == j.atalhos[j.iAtalho].Nome));
            int tinha = Atalho.Ler(dir).Count;
            j.VerAtalhos();
            j.opcoes[2].F();
            foto("5_atalho");
            ok("atalhos: o primeiro toque nao tira",
               j.modo == "atalho" && j.opcoes.Count == 2 && Atalho.Ler(dir).Count == tinha);
            j.NoPainel(Tecla.Voltar);
            ok("atalhos: volta para a lista", j.modo == "atalhos" && j.opcao == 2);
            j.VerApps();
            j.atApps = true;
            j.VerAtalhos();
            j.NoPainel(Tecla.Voltar);
            ok("atalhos: aberto pela pagina Aplicativos, volta para ela", j.modo == "apps" && !j.atApps);
            j.SairApps();
            Atalho.Por(dir, "youtube.com", "https://www.youtube.com/");
            j.VerAtalhos();
            foto("5_atalhos");
            j.Fechar();
            j.MontarAtalhos();
            j.andar = 2;
            j.iAtalho = j.atalhos.FindIndex(x => x.Nome == "Calculadora");
            j.Andares();
            foto("1_atalhos2");
            ok("atalhos: aparece na tela inicial", j.iAtalho > 0);
            j.daCasa = false;
            j.VerConfig();
            foto("4_config0");
            foto("4_config0");
            ok("config: som com volume e saida", j.ajustes.Count >= 6);
            j.cfgLinha = 1;
            j.NaConfig(Tecla.Ok);
            foto("4_config_apps");
            ok("config: volume de cada app abre e volta",
               j.cfgMesa && j.ajustes.Count >= 1 && j.ajustes.All(x => x.Barra != null));
            j.NaConfig(Tecla.Voltar);
            ok("config: voltar dos apps cai na linha do som",
               !j.cfgMesa && j.cfgLinha == 1 && j.ajustes.Count >= 6);
            j.cfgLinha = -1;
            j.MarcarConfig(true);
            for (int i = 1; i < ASSUNTOS.Length; i++)
            {
                j.NaConfig(Tecla.Baixo);
                if (i == 1)
                    j.NaConfig(Tecla.Ok);
                foto("4_config" + i);
                ok("config: assunto " + i + " cabe na tela", j.ajustes.Count >= 2 &&
                   j.ajustes.All(a => a.B.Height >= 54 && Canvas.GetTop(a.B) >= 0 &&
                       Canvas.GetTop(a.B) + a.B.Height <= j.cfgLado.Height + .01) &&
                   j.ajustes.Zip(j.ajustes.Skip(1), (a, b) =>
                       Canvas.GetTop(a.B) + a.B.Height <= Canvas.GetTop(b.B)).All(c => c));
                if (i == 1)
                    j.NaConfig(Tecla.Voltar);
            }
            j.VerConfig(ASSUNTOS.Length - 1, 2);
            j.NaConfig(Tecla.Ok);
            foto("5_apoio");
            ok("apoio: abre so pelas configuracoes e cabe na tela",
               j.modo == "apoio" && j.opcoes.Count == 1 && j.painel.ActualHeight < 880);
            j.NoPainel(Tecla.Voltar);
            ok("apoio: voltar cai em Sobre", j.modo == "config" && j.cfgQual == ASSUNTOS.Length - 1);
            j.VerConfig(3, 1);
            j.NaConfig(Tecla.Ok);
            foto("5_botoesapp");
            j.opcao = 2;
            j.NoPainel(Tecla.Dir);
            ok("botoes: troca pelo controle",
               Botoes.Ler(dir).Faz[2] == "Pesquisar" && j.painel.ActualHeight < 880);
            j.NoPainel(Tecla.Quadrado);
            ok("botoes: volta ao padrao", Botoes.Ler(dir).Faz[2] == "Teclado");
            j.NoPainel(Tecla.Voltar);
            ok("botoes: voltar cai nas configuracoes", j.modo == "config" && j.cfgQual == 3);
            j.NaConfig(Tecla.Voltar);
            j.NaConfig(Tecla.Voltar);
            ok("config: voltar duas vezes sai", j.modo == "");
            j.VerLauncher(j.fichas[0]);
            foto("5_launcher");
            j.Fechar();
            {
                var fn = j.fichas[2];
                var nb = IOPath.Combine(pasta, "nivel_tela");
                Directory.CreateDirectory(nb);
                var bu = NivelConsole.Buscar;
                NivelConsole.Buscar = (dd, n) =>
                {
                    var fx = IOPath.Combine(pasta, "peca_tela_" + n);
                    File.WriteAllText(fx, n);
                    return fx;
                };
                try
                {
                    j.VerOtimo(fn);
                    foto("5_nivel_entrada");
                    ok("nivel: entra por Otimizar", j.opcoes.Count >= 2 && j.painel.ActualHeight < 880);
                    j.casoTeste = new NivelConsole.Caso { Tipo = "online" };
                    j.VerNivel(fn);
                    foto("5_nivel_online");
                    ok("nivel: jogo online so tem os graficos", j.opcoes.Count == 1);
                    j.casoTeste =
                        new NivelConsole.Caso { Tipo = "dlss", Pasta = nb, Exe = IOPath.Combine(nb, "a.exe"),
                                                Dll = "version.dll" };
                    j.VerNivel(fn);
                    foto("5_nivel");
                    ok("nivel: explica antes de ligar", j.opcoes.Count == 3 && j.painel.ActualHeight < 880);
                    j.casoTeste.Meu = true;
                    j.casoTeste.MinhaDll = "version.dll";
                    j.VerNivel(fn);
                    foto("5_meu");
                    ok("meu: aparece como escolha", j.opcoes.Count == 4 && j.painel.ActualHeight < 880);
                    {
                        var soMeu = j.casoTeste;
                        j.casoTeste = new NivelConsole.Caso { Tipo = "placa", Pasta = nb, Exe = soMeu.Exe,
                                                              MinhaDll = "version.dll", Meu = true };
                        j.VerNivel(fn);
                        foto("5_meu_so");
                        ok("meu: serve na placa que nao tem outro jeito",
                           j.opcoes.Count == 2 && j.painel.ActualHeight < 880);
                        NivelConsole.Por(j.dir, fn.G, j.casoTeste.ComMeu(), NivelConsole.AUTO,
                                         s =>
                                         {});
                        j.VerNivel(fn, 0, "Pronto. O jogo já abre com a otimização máxima.");
                        foto("5_meu_ligado");
                        ok("meu: ligado mostra as escolhas e cabe na tela",
                           j.opcoes.Count >= 4 && j.painel.ActualHeight < 880);
                        NivelConsole.Tirar(j.dir, fn.G.Nome);
                        j.casoTeste = soMeu;
                        j.casoTeste.Meu = false;
                    }
                    j.VerTodos();
                    foto("5_todos");
                    ok("todos: explica e vem desligado",
                       !Todos.Ligado(j.dir) && j.opcoes.Count == 2 && j.painel.ActualHeight < 880);
                    Todos.PorLigado(j.dir, true);
                    Todos.Marcar(j.dir, "a", "certo");
                    Todos.Marcar(j.dir, "b", "graficos");
                    Todos.Marcar(j.dir, "c", "online");
                    j.VerTodos("Ligado. Pode sair desta tela, o app vai ajustando os jogos.");
                    foto("5_todos_ligado");
                    ok("todos: ligado mostra o resumo", j.opcoes.Count == 2 && j.painel.ActualHeight < 880);
                    foreach (var z in "abc")
                        Todos.Marcar(j.dir, z.ToString(), "");
                    Todos.PorLigado(j.dir, false);
                    NivelConsole.Por(j.dir, fn.G, j.casoTeste, NivelConsole.AUTO,
                                     s =>
                                     {});
                    j.VerNivel(fn, 0, "Pronto. O jogo já abre com a otimização máxima.");
                    foto("5_nivel_ligado");
                    ok("nivel: ligado mostra 2x, 3x, 4x e DLSS 5 opcional e cabe na tela",
                       j.opcoes.Count == 7 && j.painel.ActualHeight < 880);
                    j.opcoes[3].F();
                    ok("nivel: escolher 4x na lista",
                       NivelConsole.Fator(j.dir, fn.G.Nome) == 4 &&
                           File.ReadAllText(IOPath.Combine(nb, NivelConsole.PASTA, "RTXMFG-Universal.json"))
                               .Contains(":4}") &&
                           NivelConsole.Ajuste("dlss", 4, true).Contains("\"dlss5\":true"));
                    NivelConsole.Tirar(j.dir, fn.G.Nome);
                    ok("nivel: tirar limpa a pasta", Directory.GetFileSystemEntries(nb).Length == 0);
                }
                finally
                {
                    NivelConsole.Buscar = bu;
                    j.casoTeste = null;
                }
                j.Fechar();
            }
            File.Delete(IOPath.Combine(pasta, "sem_launcher.txt"));
            File.Delete(IOPath.Combine(pasta, "atalhos.txt"));
            j.MontarAtalhos();
            Tocador.Agora = null;
            Tocador.Vez++;
            j.OlharMusica();
            j.andar = 1;
            j.iAtalho = 0;
            j.Andares();
        }
        {
            ok("biblioteca: anda entre linhas e paginas",
               Passo(12, Tecla.Baixo, 40) == 20 && Passo(3, Tecla.Baixo, 10) == 9 &&
                   Passo(9, Tecla.Baixo, 10) == 9 && Passo(0, Tecla.Esq, 10) == 0 &&
                   Passo(15, Tecla.Dir, 40) == 16);
            j.livros = Livro.Juntar(j.fichas.Concat(j.programasTV), Contas.ParaBaixar());
            j.leuLivros = DateTime.Now;
            o.Add("biblioteca: " + j.livros.Count + " jogos");
            j.VerBiblioteca();
            foto("8_biblioteca");
            foto("8_biblioteca");
            j.NosLivros(Tecla.Quadrado);
            j.NosLivros(Tecla.Quadrado);
            foto("8_biblioteca2");
            ok("biblioteca: filtro mostra so o que esta fora do PC",
               j.filtro == 2 && j.estante.All(x => x.F == null));
            if (j.estante.Count > 20)
            {
                j.livro = j.estante.Count - 1;
                j.MontarLivros();
                foto("8_biblioteca3");
                j.NosLivros(Tecla.Opcoes);
                j.livro = 0;
                j.AbrirLivro();
                foto("8_livro");
                ok("biblioteca: jogo de fora do PC pode ser baixado",
                   j.modo == "livro" && j.opcoes.Count >= 1);
                j.NoPainel(Tecla.Voltar);
                ok("biblioteca: voltar do jogo cai na biblioteca", j.modo == "biblioteca");
            }
            j.filtro = 0;
            j.procura = "zzqx";
            j.Arrumar();
            foto("8_biblioteca4");
            j.NosLivros(Tecla.Voltar);
            ok("biblioteca: voltar limpa a busca antes de sair",
               j.procura == "" && j.modo == "biblioteca" && j.estante.Count == j.livros.Count);
            {
                int f0 = j.filtro;
                j.Usar(Tecla.R2);
                int f1 = j.filtro;
                j.Usar(Tecla.L2);
                ok("biblioteca: L2 e R2 trocam o filtro", f1 == (f0 + 1) % j.Filtros && j.filtro == f0);
                j.Usar(Tecla.L2);
                bool volta = j.filtro == (f0 + j.Filtros - 1) % j.Filtros;
                j.Usar(Tecla.R2);
                ok("biblioteca: os filtros dao a volta", volta && j.filtro == f0);
            }
            j.NosLivros(Tecla.R1);
            ok("abas: biblioteca fica entre jogos e aplicativos", j.modo == "apps");
            j.NosApps(Tecla.L1);
            ok("abas: volta para a biblioteca", j.modo == "biblioteca");
            j.NosLivros(Tecla.L1);
            ok("abas: volta para os jogos", j.modo == "");
        }
        j.VerApps();
        foto("8_apps");
        for (int ap = 0; ap < 3; ap++)
        {
            j.NosApps(ap < 2 ? Tecla.Dir : Tecla.Baixo);
            foto("8_apps" + ap);
            foto("8_apps" + ap);
        }
        j.bl = j.bc = 0;
        j.nomeApp = "Stremio";
        j.AbrirCortina("Abrindo Stremio", null);
        foto("8_cortina");
        foto("8_cortina");
        j.TirarCortina(1);
        ok("aplicativos: acha o programa que ja estava aberto",
           MesmoNome("Stremio", @"C:\x\stremio-shell-ng.exe", "") && MesmoNome("Xbox", "XboxPcApp.exe", "") &&
               !MesmoNome("Steam em tela cheia", "steamwebhelper.exe", "") &&
               !MesmoNome("Stremio", "chrome.exe", "Google Chrome"));
        ok("aplicativos: a cor sai do icone",
           Media(BitmapSource.Create(8, 8, 96, 96, PixelFormats.Bgr32, null,
                                     Enumerable.Repeat(0x00C81E1E, 64).ToArray(), 32))
                   .R > 150);
        ok("descanso: data por extenso",
           Data(new DateTime(2026, 12, 25), new System.Globalization.CultureInfo("pt-BR")) ==
                   "Sexta-feira, 25 de dezembro" &&
               Data(new DateTime(2026, 12, 25), new System.Globalization.CultureInfo("en")) ==
                   "Friday, December 25");
        ok("aplicativos: Discord e navegador na tela",
           j.blocos.Count > 1 && j.blocos[0].Any(x => x.Nome == "Navegador"));
        ok("aplicativos: compartilhar a tela fica no topo",
           j.blocos[0].Any(x => x.Nome == "Compartilhar tela"));
        j.Partilhar();
        foto("8_partilha");
        ok("compartilhar: tem pelo menos a tela sem fio", j.opcoes.Count >= 1);
        j.Fechar();
        j.VerApps();
        j.SairApps();
        foto("8_volta");
        j.tec = new Teclado();
        j.tec.Abrir("youtube.com");
        j.DicasDoTeclado();
        j.MontarBarra();
        j.barraNome.Text = "YouTube";
        j.DicasDaBarra();
        foreach (var u in new[] { new KeyValuePair<string, Canvas>("9_teclado", j.tec.Tela),
                                  new KeyValuePair<string, Canvas>("9_barra", j.barraTela) })
        {
            u.Value.Measure(new Size(1920, 1080));
            u.Value.Arrange(new Rect(0, 0, 1920, u.Value.Height));
            u.Value.UpdateLayout();
            var r = new RenderTargetBitmap(1920, (int)u.Value.Height, 96, 96, PixelFormats.Pbgra32);
            r.Render(u.Value);
            var pe = new PngBitmapEncoder();
            pe.Frames.Add(BitmapFrame.Create(r));
            using (var fs = File.Create(IOPath.Combine(pasta, u.Key + ".png"))) pe.Save(fs);
        }
        ok("tela volta inteira depois de cancelar", j.frente.Opacity > 0.99 && j.marca.Opacity > 0.99);
        return o.ToArray();
    }
}

// Artes grandes dos jogos, buscadas no endereco publico da Steam e guardadas no PC. So vai o numero do jogo.
static class Artes
{
    public static string Arq(string dir, string id)
    {
        return IOPath.Combine(dir, "artes", id + ".jpg");
    }
    // Diz se guardou uma arte nova. Quem nao tem arte grande so e procurado de novo depois de 30 dias.
    public static bool Buscar(string dir, string id)
    {
        if (!Regex.IsMatch(id ?? "", @"^\d{1,10}$"))
            return false;
        var a = Arq(dir, id);
        var sem = a + ".sem";
        try
        {
            if (File.Exists(a) ||
                File.Exists(sem) && (DateTime.Now - File.GetLastWriteTime(sem)).TotalDays < 30)
                return false;
            Directory.CreateDirectory(IOPath.GetDirectoryName(a));
            System.Net.ServicePointManager.SecurityProtocol |= (System.Net.SecurityProtocolType)3072;
            var p = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(
                "https://cdn.cloudflare.steamstatic.com/steam/apps/" + id + "/library_hero_2x.jpg");
            p.Timeout = p.ReadWriteTimeout = 8000;
            p.AllowAutoRedirect = false;
            var m = new MemoryStream();
            using (var r = p.GetResponse()) using (var s = r.GetResponseStream())
            {
                var b = new byte[65536];
                int n;
                while ((n = s.Read(b, 0, b.Length)) > 0)
                {
                    m.Write(b, 0, n);
                    if (m.Length > 12000000)
                        return false;
                }
            }
            m.Position = 0;
            var q =
                BitmapDecoder.Create(m, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0];
            if (q.PixelWidth <= 1920 || q.PixelWidth > 8000 || q.PixelHeight > 8000)
            {
                File.WriteAllText(sem, "");
                return false;
            }
            File.WriteAllBytes(a + ".parte", m.ToArray());
            File.Move(a + ".parte", a);
            return true;
        }
        catch (System.Net.WebException e)
        {
            var r = e.Response as System.Net.HttpWebResponse;
            if (r != null && r.StatusCode == System.Net.HttpStatusCode.NotFound)
                try
                {
                    File.WriteAllText(sem, "");
                }
                catch (IOException)
                {
                }
            return false;
        }
        catch (Exception)
        {
            return false;
        } // sem internet ou arquivo ruim: usa a arte do PC
    }
}

// Processador e memoria do PC inteiro.
class Medidores
{
    [StructLayout(LayoutKind.Sequential)]
    struct MEM
    {
        public uint tam, uso;
        public ulong total, livre, a, b, c, d, e;
    }
    [DllImport("kernel32.dll")]
    static extern bool GlobalMemoryStatusEx(ref MEM m);
    [DllImport("kernel32.dll")]
    static extern bool GetSystemTimes(out long parado, out long nucleo, out long usuario);
    public static double LivreGB()
    {
        var m = new MEM { tam = (uint)Marshal.SizeOf(typeof(MEM)) };
        return GlobalMemoryStatusEx(ref m) ? m.livre / 1073741824.0 : 0;
    }
    long p0, t0;
    public double Cpu = -1, Ram;
    public string RamTexto = "";
    public void Ler()
    {
        long p, n, u;
        if (GetSystemTimes(out p, out n, out u))
        {
            long t = n + u;
            if (t0 > 0 && t > t0)
                Cpu = 100.0 * (1 - (double)(p - p0) / (t - t0));
            p0 = p;
            t0 = t;
        }
        var m = new MEM { tam = (uint)Marshal.SizeOf(typeof(MEM)) };
        if (GlobalMemoryStatusEx(ref m))
        {
            Ram = m.uso;
            RamTexto =
                Espaco.Tam((int)((m.total - m.livre) >> 20)) + " de " + Espaco.Tam((int)(m.total >> 20));
        }
    }
}
