// Tela de aplicativos: o escolhido mostra o fundo dele, o nome grande e o que esta acontecendo nele agora.
// Tambem a tela de descanso, com as horas.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

partial class Inicio
{
    // A cor de cada programa, usada bem escura no fundo e no cartao dele.
    static readonly Dictionary<string, Color> tonsApp = new Dictionary<string, Color> {
        { "Discord", Color.FromRgb(88, 101, 242) }, { "Navegador", Color.FromRgb(46, 134, 222) },
        { "Spotify", Color.FromRgb(30, 185, 84) },  { "Stremio", Color.FromRgb(123, 91, 245) },
        { "Steam", Color.FromRgb(42, 117, 187) },   { "Xbox", Color.FromRgb(52, 140, 60) },
        { "YouTube", Color.FromRgb(230, 30, 50) },  { "Netflix", Color.FromRgb(200, 16, 28) },
        { "Twitch", Color.FromRgb(145, 70, 255) },  { "Prime Video", Color.FromRgb(26, 140, 230) }
    };
    static Color Tom(Bloco b)
    {
        Color c;
        return tonsApp.TryGetValue(b.Nome, out c) ? c
               : b.Figura != null                 ? Media(b.Figura)
                                                  : Color.FromRgb(112, 114, 128);
    }
    static readonly Dictionary<BitmapSource, Color> medias = new Dictionary<BitmapSource, Color>();
    public static void LimparMedias()
    {
        lock (medias) medias.Clear();
    }
    // A cor mais viva do icone de verdade do programa.
    public static Color Media(BitmapSource f)
    {
        Color r;
        lock (medias) if (medias.TryGetValue(f, out r)) return r;
        r = Color.FromRgb(112, 114, 128);
        try
        {
            var c = new FormatConvertedBitmap(f, PixelFormats.Bgra32, null, 0);
            int w = c.PixelWidth, h = c.PixelHeight;
            var p = new byte[w * h * 4];
            c.CopyPixels(p, w * 4, 0);
            double sr = 0, sg = 0, sb = 0, n = 0;
            for (int i = 0; i < p.Length; i += 16)
            {
                if (p[i + 3] < 128)
                    continue;
                int M = Math.Max(p[i], Math.Max(p[i + 1], p[i + 2])),
                    m = Math.Min(p[i], Math.Min(p[i + 1], p[i + 2]));
                double v = (M - m) / 255.0;
                v = v * v;
                sb += p[i] * v;
                sg += p[i + 1] * v;
                sr += p[i + 2] * v;
                n += v;
            }
            if (n > 2)
                r = Color.FromRgb((byte)(sr / n), (byte)(sg / n), (byte)(sb / n));
        }
        catch (Exception)
        {
        }
        lock (medias)
        {
            if (medias.Count >= 64)
                medias.Clear();
            medias[f] = r;
        }
        return r;
    }
    static Color Escuro(Color c, double q)
    {
        return Color.FromRgb((byte)(CHAO.R + (c.R - CHAO.R) * q), (byte)(CHAO.G + (c.G - CHAO.G) * q),
                             (byte)(CHAO.B + (c.B - CHAO.B) * q));
    }

    // ---- A ultima imagem de cada programa, so na memoria, para servir de fundo dele
    readonly Dictionary<string, BitmapSource> fotosApp = new Dictionary<string, BitmapSource>();
    string nomeApp = "";
    string NomeEmUso
    {
        get {
            return noDiscord ? "Discord" : nomeApp;
        }
    }
    void Fotografar()
    {
        var k = NomeEmUso;
        if (k == "" || solta || tecAberto || !Janelas.IsWindow(daFrente) ||
            Janelas.GetForegroundWindow() != daFrente)
            return;
        if (DeLado)
            return;
        int topo = cheia ? 0 : AltBarra, w = W0, h = H0 - topo;
        System.Drawing.Bitmap b = null;
        try
        {
            b = new System.Drawing.Bitmap(960, 960 * h / w);
            using (var cheio = FotoDaTela.Tirar(0, topo, w, h))
            {
                using (var g = System.Drawing.Graphics.FromImage(b))
                {
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Bilinear;
                    g.DrawImage(cheio, 0, 0, b.Width, b.Height);
                }
            }
            var d = b.LockBits(new System.Drawing.Rectangle(0, 0, b.Width, b.Height),
                               System.Drawing.Imaging.ImageLockMode.ReadOnly,
                               System.Drawing.Imaging.PixelFormat.Format32bppRgb);
            BitmapSource s;
            try
            {
                s = BitmapSource.Create(b.Width, b.Height, 96, 96, PixelFormats.Bgr32, null, d.Scan0,
                                        d.Stride * b.Height, d.Stride);
            }
            finally
            {
                b.UnlockBits(d);
            }
            s.Freeze();
            if (Claridade(s) > 6)
                fotosApp[k] = s;
        } // video protegido sai preto: nao serve
        catch (Exception)
        {
        }
        finally
        {
            if (b != null)
                b.Dispose();
        }
    }
    public static double Claridade(BitmapSource s)
    {
        int w = s.PixelWidth, h = s.PixelHeight;
        var p = new byte[w * h * 4];
        s.CopyPixels(p, w * 4, 0);
        double t = 0;
        int n = 0;
        for (int i = 0; i < p.Length; i += 404)
        {
            t += p[i] + p[i + 1] + p[i + 2];
            n += 3;
        }
        return n == 0 ? 0 : t / n;
    }

    // ---- Fundo
    Canvas palcoA, palcoB;
    bool fundoUsaA;
    string fundoDe;
    StackPanel heroi;
    int fundoVez;
    Canvas PintarFundo(Bloco b)
    {
        var c = new Canvas { Width = 1920, Height = 1080 };
        var tom = Tom(b);
        BitmapSource v = null;
        if (b.Nome == "Spotify" && Tocador.Agora != null)
            v = Tocador.Agora.Capa;
        bool capa = v != null;
        if (v == null)
            fotosApp.TryGetValue(b.Nome, out v);
        var ch =
            new RadialGradientBrush { Center = new Point(0.78, 0.24), GradientOrigin = new Point(0.78, 0.24),
                                      RadiusX = 0.85, RadiusY = 1.05 };
        ch.GradientStops.Add(new GradientStop(Escuro(tom, 0.62), 0));
        ch.GradientStops.Add(new GradientStop(Escuro(tom, 0.26), 0.5));
        ch.GradientStops.Add(new GradientStop(Escuro(tom, 0.06), 1));
        var r = new Rectangle { Width = 2160, Height = 1320, Fill = ch };
        Canvas.SetLeft(r, -120);
        Canvas.SetTop(r, -120);
        c.Children.Add(r);
        if (v != null)
        {
            double w = capa ? 1920 : 1500, h = capa ? 1920 : w * v.PixelHeight / v.PixelWidth;
            var im = new Image { Source = v,
                                 Width = w,
                                 Height = h,
                                 Stretch = Stretch.Fill,
                                 Opacity = capa ? 0.5 : 0.85,
                                 Effect = new BlurEffect { Radius = capa ? 90 : 26,
                                                           RenderingBias = RenderingBias.Performance } };
            if (capa)
                Por(im, 0, -420);
            else
            {
                im.OpacityMask = new LinearGradientBrush(
                    new GradientStopCollection { new GradientStop(Colors.Transparent, 0),
                                                 new GradientStop(Color.FromArgb(150, 0, 0, 0), 0.35),
                                                 new GradientStop(Colors.Black, 0.8) },
                    new Point(0, 0.5), new Point(1, 0.5));
                Por(im, 1920 - w, 0);
            }
            c.Children.Add(im);
            if (capa)
            {
                var q = new Border { Width = 330, Height = 330, CornerRadius = new CornerRadius(18),
                                     Background = new ImageBrush(v) { Stretch = Stretch.UniformToFill },
                                     Effect = new DropShadowEffect { BlurRadius = 60, ShadowDepth = 12,
                                                                     Direction = 270, Opacity = 0.55 } };
                Por(q, 1920 - X0 - 330, 168);
                c.Children.Add(q);
            }
        }
        else if (b.Figura == null)
        {
            var d = Desenho(b.Des ?? b.Nome, 640);
            d.Opacity = 0.13;
            Por(d, 1190, -30);
            c.Children.Add(d);
        }
        else
        {
            var im = new Image { Source = b.Figura, Width = 260, Height = 260, Opacity = 0.9 };
            Por(im, 1920 - X0 - 290, 180);
            c.Children.Add(im);
        }
        var s1 = Sombra(new Point(0, 0), new Point(0, 1), new[] { 0, 0.3, 0.62, 1 },
                        new byte[] { 130, 40, 205, 252 });
        c.Children.Add(s1);
        c.Children.Add(
            Sombra(new Point(0, 0), new Point(1, 0), new[] { 0, 0.55, 1 }, new byte[] { 185, 40, 0 }));
        return c;
    }
    void FundoDoApp(bool ja)
    {
        if (blocos.Count == 0 || palcoA == null)
            return;
        var b = blocos[bl][bc];
        EscreverHeroi(b, ja);
        var m = Tocador.Agora;
        var de = b.Nome + (b.Nome == "Spotify" && m != null ? m.Titulo : "");
        if (de == fundoDe)
            return;
        fundoDe = de;
        int vez = ++fundoVez;
        if (ja)
        {
            PorFundo(b, 0);
            return;
        }
        var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
        t.Tick += (s, e) =>
        {
            t.Stop();
            if (vez == fundoVez && modo == "apps")
                PorFundo(b, 620);
        };
        t.Start(); // passando rapido pelos cartoes, so o ultimo troca o fundo
    }
    void PorFundo(Bloco b, int ms)
    {
        var nova = fundoUsaA ? palcoB : palcoA;
        var velha = fundoUsaA ? palcoA : palcoB;
        fundoUsaA = !fundoUsaA;
        nova.Children.Clear();
        var c = PintarFundo(b);
        // Só a animação precisa de uma textura extra. A arte original permanece nítida.
        if (!Calmo) c.CacheMode = new BitmapCache(Math.Min(1.25, Vezes));
        nova.Children.Add(c);
        Panel.SetZIndex(nova, 1);
        Panel.SetZIndex(velha, 0);
        nova.BeginAnimation(OpacityProperty, null);
        velha.BeginAnimation(OpacityProperty, null);
        velha.Opacity = 1;
        nova.Opacity = 1;
        if (ms > 0 && !Calmo)
        {
            var entra = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(ms)) { EasingFunction = freia };
            entra.Completed += (s, e) =>
            {
                // Uma troca rápida pode já ter reutilizado este painel.
                if (nova.Children.Contains(c) && Panel.GetZIndex(velha) == 0)
                    velha.Children.Clear();
            };
            nova.BeginAnimation(OpacityProperty, entra);
        }
        else velha.Children.Clear();
        if (!Calmo)
        {
            var g = new TransformGroup();
            var z = new ScaleTransform(1.035, 1.035, 960, 400);
            g.Children.Add(z);
            c.RenderTransform = g;
            var zoom = new DoubleAnimation(1.035, 1, TimeSpan.FromMilliseconds(1400)) { EasingFunction = freia };
            z.BeginAnimation(ScaleTransform.ScaleXProperty, zoom);
            zoom.Completed += (s, e) => c.CacheMode = null;
            z.BeginAnimation(ScaleTransform.ScaleYProperty, zoom);
        }
    }
    void EscreverHeroi(Bloco b, bool ja)
    {
        var velho = heroi;
        if (velho.Children.Count > 0)
        { // o nome antigo some enquanto o novo entra
            heroi = new StackPanel { RenderTransform = new TranslateTransform() };
            Por(heroi, X0, 236);
            telaApps.Children.Add(heroi);
            if (ja || Calmo)
                telaApps.Children.Remove(velho);
            else
            {
                var some = new DoubleAnimation(0, TimeSpan.FromMilliseconds(200)) { EasingFunction = freia };
                some.Completed += (s, x) => telaApps.Children.Remove(velho);
                velho.BeginAnimation(OpacityProperty, some);
            }
        }
        var nome = Texto(b.Nome, 68, FontWeights.SemiBold, Calor.CREME);
        nome.TextTrimming = TextTrimming.CharacterEllipsis;
        nome.MaxWidth = 1050;
        nome.HorizontalAlignment = HorizontalAlignment.Left;
        var m = b.Nome == "Spotify" ? Tocador.Agora : null;
        if (m != null && m.App != "Spotify")
            m = null;
        var estado = m != null ? m.Toca ? "Tocando agora" : "Pausado" : b.Estado;
        var e = new Border { CornerRadius = new CornerRadius(17),
                             Background = B(34, 255),
                             Padding = new Thickness(16, 5, 18, 7),
                             HorizontalAlignment = HorizontalAlignment.Left,
                             Margin = new Thickness(0, 0, 0, 12),
                             Visibility = estado == null ? Visibility.Hidden : Visibility.Visible };
        var el = Lado();
        el.Children.Add(new Ellipse { Width = 9, Height = 9, Fill = Calor.Creme,
                                      Margin = new Thickness(0, 3, 10, 0),
                                      VerticalAlignment = VerticalAlignment.Center });
        el.Children.Add(Texto(estado ?? "Aberto", 19, FontWeights.SemiBold, Calor.CREME));
        e.Child = el;
        heroi.Children.Add(e);
        heroi.Children.Add(nome);
        var n =
            Texto(m != null && m.Titulo != "Spotify" ? m.Titulo + (m.Artista != "" ? " · " + m.Artista : "")
                                                     : b.Nota ?? "",
                  26, FontWeights.Normal, Color.FromRgb(226, 212, 194));
        n.MaxWidth = 1050;
        n.TextTrimming = TextTrimming.CharacterEllipsis;
        n.HorizontalAlignment = HorizontalAlignment.Left;
        n.Margin = new Thickness(3, 4, 0, 0);
        heroi.Children.Add(n);
        if (!ja && !Calmo)
        {
            Entra(heroi, OpacityProperty, 0, 1, 70, 360);
            Entra(heroi.RenderTransform as TranslateTransform, TranslateTransform.XProperty, 22, 0, 70, 460);
        }
    }
    // ---- Abertura de um programa: a cor dele toma a tela, com o icone no meio, ate a janela dele aparecer
    Canvas cortina;
    void AbrirCortina(string frase, string exe)
    {
        TirarCortina(200);
        var nome = NomeEmUso;
        bool tem = desenhos.ContainsKey(nome);
        var b = new Bloco { Nome = nome, Figura = tem || exe == null ? null : Atalho.Figura(exe) };
        var tom = Tom(b);
        var c = new Canvas { Width = 1920, Height = 1080, Opacity = 0, IsHitTestVisible = false };
        var luz =
            new RadialGradientBrush { Center = new Point(0.5, 0.44), GradientOrigin = new Point(0.5, 0.44),
                                      RadiusX = 0.62, RadiusY = 0.85 };
        luz.GradientStops.Add(new GradientStop(Escuro(tom, 0.5), 0));
        luz.GradientStops.Add(new GradientStop(Escuro(tom, 0.2), 0.55));
        luz.GradientStops.Add(new GradientStop(Escuro(tom, 0.04), 1));
        c.Children.Add(new Rectangle { Width = 1920, Height = 1080, Fill = luz });
        FrameworkElement ic =
            b.Figura != null ? (FrameworkElement) new Image { Source = b.Figura, Width = 92, Height = 92 }
                             : Desenho(tem ? nome : "Janela", 92);
        ic.HorizontalAlignment = HorizontalAlignment.Center;
        ic.VerticalAlignment = VerticalAlignment.Center;
        var q =
            new Border { Width = 188,
                         Height = 188,
                         CornerRadius = new CornerRadius(38),
                         Background = new LinearGradientBrush(Escuro(tom, b.Figura != null ? 0.45 : 0.95),
                                                              Escuro(tom, b.Figura != null ? 0.22 : 0.6), 65),
                         BorderBrush = B(40, 255),
                         BorderThickness = new Thickness(1),
                         Child = ic,
                         RenderTransformOrigin = new Point(0.5, 0.5),
                         Effect = new DropShadowEffect { BlurRadius = 70, ShadowDepth = 14, Direction = 270,
                                                         Opacity = 0.5 } };
        Por(q, 866, 342);
        c.Children.Add(q);
        var t = Texto(frase, 32, FontWeights.SemiBold, Calor.CREME);
        t.Width = 1920;
        t.TextAlignment = TextAlignment.Center;
        Por(t, 0, 574);
        c.Children.Add(t);
        var trilho = new Canvas { Width = 220, Height = 4, ClipToBounds = true, Background = B(38, 255) };
        var anda = new TranslateTransform(-80, 0);
        trilho.Children.Add(new Rectangle { Width = 80, Height = 4, RadiusX = 2, RadiusY = 2,
                                            Fill = Calor.Creme, RenderTransform = anda });
        Por(trilho, 850, 652);
        c.Children.Add(trilho);
        var pe2 = Lado();
        Dica(pe2, Tecla.Voltar, "Voltar", true);
        pe2.Measure(new Size(600, 100));
        Por(pe2, 1920 - X0 - pe2.DesiredSize.Width, 996);
        c.Children.Add(pe2);
        if (Mapa.Teste == null)
        {
            c.Opacity = 1;
            AbrirTampa(c);
        }
        else
        {
            cortina = c;
            raiz.Children.Insert(raiz.Children.IndexOf(veu) + 1, c);
            Anima(c, OpacityProperty, 1, 380);
        }
        if (Calmo)
        {
            anda.X = 70;
            return;
        }
        var z = new ScaleTransform(1, 1);
        q.RenderTransform = z;
        foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty })
            Entra(z, p, 0.86, 1, 0, 620);
        Entra(t, OpacityProperty, 0, 1, 160, 420);
        anda.BeginAnimation(TranslateTransform.XProperty,
                            new DoubleAnimation(-80, 220, TimeSpan.FromMilliseconds(1500)) {
                                RepeatBehavior = RepeatBehavior.Forever,
                                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                            });
    }
    void TirarCortina(int ms)
    {
        TirarTampa(ms);
        var c = cortina;
        if (c == null)
            return;
        cortina = null;
        if (Calmo)
        {
            raiz.Children.Remove(c);
            return;
        }
        var some = new DoubleAnimation(0, TimeSpan.FromMilliseconds(ms)) { EasingFunction = freia };
        some.Completed += (s, e) => raiz.Children.Remove(c);
        c.BeginAnimation(OpacityProperty, some);
    }
    string musicaApps;
    void OlharApps()
    {
        if (modo != "apps" || blocos.Count == 0 || blocos[bl][bc].Nome != "Spotify")
            return;
        var m = Tocador.Agora;
        var k = m == null ? "" : m.Titulo + m.Toca + (m.Capa != null);
        if (k == musicaApps)
            return;
        musicaApps = k;
        fundoDe = null;
        FundoDoApp(false);
    }

    // ---- Descanso: a arte dos jogos, as horas grandes, a data e a musica
    static CultureInfo Lingua
    {
        get {
            return new CultureInfo(Idioma.Qual == "pt" ? "pt-BR" : Idioma.Qual);
        }
    }
    public static string Data(DateTime d, CultureInfo c)
    {
        var s = d.ToString(c.TwoLetterISOLanguageName == "en"   ? "dddd, MMMM d"
                           : c.TwoLetterISOLanguageName == "de" ? "dddd, d. MMMM"
                           : c.TwoLetterISOLanguageName == "fr" ? "dddd d MMMM"
                                                                : "dddd, d 'de' MMMM",
                           c);
        return s.Substring(0, 1).ToUpper(c) + s.Substring(1);
    }
    TextBlock vitData, vitMusica, vitArtista;
    Image vitCapa;
    Border vitQuadro;
    DockPanel vitToca;
    Rectangle vitEsq, vitDir;
    void MontarHoras()
    {
        vitHora = Texto(148, FontWeights.Light);
        vitHora.LineHeight = 150;
        vitHora.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        vitHora.Margin = new Thickness(-8, 0, 0, 0);
        vitData = Texto(32, FontWeights.Normal);
        vitData.Opacity = 0.9;
        vitLogo = new Image { MaxWidth = 340,
                              Height = 92,
                              Stretch = Stretch.Uniform,
                              HorizontalAlignment = HorizontalAlignment.Left,
                              Margin = new Thickness(0, 0, 0, 10),
                              Opacity = 0.92 };
        vitCapa = new Image { Stretch = Stretch.UniformToFill };
        vitQuadro =
            new Border { Width = 64, Height = 64, Margin = new Thickness(0, 0, 18, 0),
                         Clip = new RectangleGeometry(new Rect(0, 0, 64, 64), 10, 10), Child = vitCapa };
        vitMusica = Texto(24, FontWeights.SemiBold);
        vitArtista = Texto(20, FontWeights.Normal);
        vitArtista.Opacity = 0.75;
        foreach (var t in new[] { vitMusica, vitArtista })
        {
            t.MaxWidth = 440;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
        }
        var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        p.Children.Add(vitMusica);
        p.Children.Add(vitArtista);
        vitToca = new DockPanel { Margin = new Thickness(0, 26, 0, 0) };
        vitToca.Children.Add(vitQuadro);
        vitToca.Children.Add(p);
        vitTexto = new StackPanel { Opacity = 0, Width = 560,
                                    Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 30,
                                                                    ShadowDepth = 0, Opacity = 0.7 } };
        foreach (var e in new FrameworkElement[] { vitLogo, vitHora, vitData, vitToca })
            vitTexto.Children.Add(e);
        EscreverHoras();
    }
    void EscreverHoras()
    {
        var a = DateTime.Now;
        vitHora.Text = a.ToString("HH:mm");
        vitData.Text = Data(a, Lingua);
        var m = Tocador.Agora;
        bool t = m != null && m.Toca;
        Anima(vitToca, OpacityProperty, t ? 1 : 0, 700);
        if (!t)
            return;
        vitMusica.Text = m.Titulo;
        vitArtista.Text = m.Artista;
        vitCapa.Source = m.Capa;
        vitQuadro.Visibility = m.Capa == null ? Visibility.Collapsed : Visibility.Visible;
    }
}
