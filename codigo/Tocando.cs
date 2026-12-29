// A musica em tela cheia: capa grande, tempo, botoes e volume. E o quadro da tela inicial, com as barrinhas
// que mexem enquanto toca.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

partial class Inicio
{
    static readonly Color VERDE = Color.FromRgb(30, 185, 84);
    static Color TomDa(Musica m)
    {
        return m != null && m.Capa != null       ? Media(m.Capa)
               : m == null || m.App == "Spotify" ? VERDE
                                                 : Color.FromRgb(112, 114, 128);
    }
    public static string Relogio(double s)
    {
        if (s < 0 || double.IsNaN(s))
            s = 0;
        int t = (int)s;
        return t >= 3600 ? t / 3600 + ":" + (t / 60 % 60).ToString("00") + ":" + (t % 60).ToString("00")
                         : t / 60 + ":" + (t % 60).ToString("00");
    }

    // Quatro barrinhas. A cor acompanha o texto do quadro; paradas quando a musica para.
    static StackPanel Barrinhas(TextBlock cor, double alt)
    {
        var p = Lado();
        p.Height = alt;
        for (int i = 0; i < 4; i++)
        {
            var r = new Rectangle { Width = 4,
                                    Height = alt,
                                    RadiusX = 2,
                                    RadiusY = 2,
                                    Margin = new Thickness(i == 0 ? 0 : 4, 0, 0, 0),
                                    RenderTransformOrigin = new Point(0.5, 1),
                                    RenderTransform = new ScaleTransform(1, 0.2) };
            r.SetBinding(Shape.FillProperty, new Binding("Foreground") { Source = cor });
            p.Children.Add(r);
        }
        return p;
    }
    static void Pular(StackPanel p, bool sim)
    {
        int[] ms = { 460, 620, 520, 700 };
        double[] ate = { 0.95, 0.7, 1, 0.6 };
        for (int i = 0; i < p.Children.Count; i++)
        {
            var e = (ScaleTransform)((Rectangle)p.Children[i]).RenderTransform;
            if (!sim || Calmo)
                Anima(e, ScaleTransform.ScaleYProperty, 0.2, 300);
            else
                e.BeginAnimation(ScaleTransform.ScaleYProperty,
                                 new DoubleAnimation(0.22, ate[i], TimeSpan.FromMilliseconds(ms[i])) {
                                     AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever,
                                     EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                                 });
        }
    }

    // ---- Tela cheia
    Canvas player, discoVivo;
    Rectangle somCheio, andouM;
    TextBlock tempoA, tempoB, somTexto;
    readonly List<Border> teclas = new List<Border>();
    FrameworkElement playIcone;
    string playDe;
    bool playToca;
    const double LTEMPO = 1010, XTEXTO = 718, LSOM = 200;
    void VerMusica(int qual)
    {
        var m = Tocador.Agora;
        if (m == null)
            return;
        if (modo == "musica" && player != null)
        {
            TrocarDisco(m);
            return;
        }
        Toque.Tocar("abrir");
        linhaNova = -1;
        modo = "musica";
        opcoes.Clear();
        teclas.Clear();
        TirarPlayer(200);
        player =
            new Canvas { Width = 1920, Height = 1080, Opacity = 0, Background = new SolidColorBrush(CHAO) };
        raiz.Children.Insert(raiz.Children.IndexOf(veu) + 1, player);
        playDe = null;
        discoVivo = null;
        TrocarDisco(m);
        var trilho = new Border { Width = LTEMPO, Height = 6, CornerRadius = new CornerRadius(3),
                                  Background = B(56, 255) };
        Por(trilho, XTEXTO, 606);
        player.Children.Add(trilho);
        andouM = new Rectangle { Width = 0, Height = 6, RadiusX = 3, RadiusY = 3, Fill = Calor.Creme };
        Por(andouM, XTEXTO, 606);
        player.Children.Add(andouM);
        tempoA = Texto(20, FontWeights.Normal);
        tempoB = Texto(20, FontWeights.Normal);
        tempoA.Opacity = tempoB.Opacity = 0.75;
        tempoB.Width = 160;
        tempoB.TextAlignment = TextAlignment.Right;
        Por(tempoA, XTEXTO, 624);
        Por(tempoB, XTEXTO + LTEMPO - 160, 624);
        player.Children.Add(tempoA);
        player.Children.Add(tempoB);
        double x = XTEXTO;
        Action<string, double, Action> tecla = (d, t, f) =>
        {
            var ic = Desenho(d, t * 0.36);
            ic.HorizontalAlignment = HorizontalAlignment.Center;
            ic.VerticalAlignment = VerticalAlignment.Center;
            Redonda(new Border { Width = t, Height = t, CornerRadius = new CornerRadius(t / 2), Child = ic },
                    x, 744 - t / 2, f);
            x += t + 22;
        };
        tecla("Anterior", 76, () => Tocador.Mandar("anterior"));
        tecla(m.Toca ? "Pausa" : "Jogar", 100, () => Tocador.Mandar("pausar"));
        playToca = m.Toca;
        tecla("Proxima", 76, () => Tocador.Mandar("proxima"));
        if (Musica.Spotify() != null)
        {
            x += 14;
            var g = Lado();
            g.VerticalAlignment = VerticalAlignment.Center;
            g.HorizontalAlignment = HorizontalAlignment.Center;
            var ic = Desenho("Spotify", 28);
            ic.Margin = new Thickness(0, 1, 12, 0);
            g.Children.Add(ic);
            var tx = Texto("Abrir o Spotify", 21, FontWeights.SemiBold, Calor.CREME);
            tx.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(tx);
            Redonda(new Border { Height = 76, Padding = new Thickness(30, 0, 32, 2),
                                 CornerRadius = new CornerRadius(38), Child = g },
                    x, 706,
                    () =>
                    {
                        Fechar();
                        AbrirSpotify();
                    });
        }
        volume = Audio.Volume();
        if (volume >= 0)
        {
            var si = Desenho("Som", 28);
            Por(si, XTEXTO + LTEMPO - LSOM - 116, 730);
            player.Children.Add(si);
            var st = new Border { Width = LSOM, Height = 6, CornerRadius = new CornerRadius(3),
                                  Background = B(56, 255) };
            Por(st, XTEXTO + LTEMPO - LSOM - 70, 741);
            player.Children.Add(st);
            somCheio = new Rectangle { Height = 6, RadiusX = 3, RadiusY = 3, Fill = Calor.Creme,
                                       Width = LSOM * volume / 100 };
            Por(somCheio, XTEXTO + LTEMPO - LSOM - 70, 741);
            player.Children.Add(somCheio);
            somTexto = Texto(20, FontWeights.SemiBold);
            somTexto.Width = 62;
            somTexto.TextAlignment = TextAlignment.Right;
            somTexto.Text = volume + "%";
            Por(somTexto, XTEXTO + LTEMPO - 62, 729);
            player.Children.Add(somTexto);
        }
        var pe2 = Lado();
        Dica(pe2, Tecla.Ok, "Escolher");
        if (volume >= 0)
        {
            var v = Texto("\u2191  \u2193   Volume", 20, FontWeights.Normal, Color.FromRgb(238, 224, 206));
            v.VerticalAlignment = VerticalAlignment.Center;
            v.Margin = new Thickness(0, 0, 30, 0);
            pe2.Children.Add(v);
        }
        Dica(pe2, Tecla.Voltar, "Voltar", true);
        pe2.Measure(new Size(1200, 100));
        Por(pe2, 1920 - X0 - pe2.DesiredSize.Width, 996);
        player.Children.Add(pe2);
        opcao = 1;
        Marcar();
        AndarMusica();
        Anima(player, OpacityProperty, 1, 420);
    }
    void Redonda(Border b, double x, double y, Action f)
    {
        b.BorderThickness = new Thickness(1);
        Por(b, x, y);
        teclas.Add(b);
        Opcoes(player, b, f,
               s =>
               {
                   b.Background = s ? Calor.Aceso : B(30, 255);
                   b.BorderBrush = s ? Calor.Aceso : B(36, 255);
                   var cor = s ? new SolidColorBrush(CHAO) : Calor.Creme;
                   var g = b.Child as StackPanel;
                   if (g == null)
                       Pintar((FrameworkElement)b.Child, cor);
                   else
                   {
                       Pintar((FrameworkElement)g.Children[0], cor);
                       ((TextBlock)g.Children[1]).Foreground = cor;
                   }
                   Focar(b, s);
               });
    }
    // Musica nova: a capa, o nome e o fundo antigos somem enquanto os novos entram. So pausou: troca o
    // desenho do botao.
    void TrocarDisco(Musica m)
    {
        if (teclas.Count > 1 && playToca != m.Toca)
        {
            playToca = m.Toca;
            var novo = Desenho(m.Toca ? "Pausa" : "Jogar", 36);
            novo.HorizontalAlignment = HorizontalAlignment.Center;
            novo.VerticalAlignment = VerticalAlignment.Center;
            teclas[1].Child = novo;
            Pintar(novo, opcao == 1 ? new SolidColorBrush(CHAO) : Calor.Creme);
            Entra(novo, OpacityProperty, 0, 1, 0, 220);
        }
        var k = m.Titulo + "|" + m.Artista + "|" + (m.Capa != null);
        if (k == playDe)
        {
            EstadoDoDisco(m);
            return;
        }
        bool primeira = playDe == null;
        playDe = k;
        var velho = discoVivo;
        var c = new Canvas { Width = 1920, Height = 1080 };
        discoVivo = c;
        var tom = TomDa(m);
        var luz =
            new RadialGradientBrush { Center = new Point(0.24, 0.42), GradientOrigin = new Point(0.24, 0.42),
                                      RadiusX = 0.9, RadiusY = 1.1 };
        luz.GradientStops.Add(new GradientStop(Escuro(tom, 0.62), 0));
        luz.GradientStops.Add(new GradientStop(Escuro(tom, 0.28), 0.5));
        luz.GradientStops.Add(new GradientStop(Escuro(tom, 0.08), 1));
        c.Children.Add(new Rectangle { Width = 1920, Height = 1080, Fill = luz });
        if (m.Capa != null)
        {
            var f = new Canvas { Width = 1920, Height = 1080, ClipToBounds = true,
                                 CacheMode = new BitmapCache() };
            var im = new Image {
                Source = m.Capa,
                Width = 2300,
                Height = 2300,
                Stretch = Stretch.UniformToFill,
                Opacity = 0.42,
                Effect = new BlurEffect { Radius = 110, RenderingBias = RenderingBias.Performance }
            };
            Por(im, -190, -610);
            f.Children.Add(im);
            c.Children.Add(f);
        }
        c.Children.Add(
            Sombra(new Point(0, 0), new Point(0, 1), new[] { 0, 0.5, 1 }, new byte[] { 90, 60, 215 }));
        var q = new Border { Width = 500, Height = 500, CornerRadius = new CornerRadius(22),
                             Effect = new DropShadowEffect { BlurRadius = 80, ShadowDepth = 18,
                                                             Direction = 270, Opacity = 0.6 } };
        if (m.Capa != null)
            q.Background = new ImageBrush(m.Capa) { Stretch = Stretch.UniformToFill };
        else
        {
            q.Background = new LinearGradientBrush(Escuro(tom, 1), Escuro(tom, 0.5), 60);
            var ic = Desenho(m.App == "Spotify" ? "Spotify" : "Som", 210);
            ic.HorizontalAlignment = HorizontalAlignment.Center;
            ic.VerticalAlignment = VerticalAlignment.Center;
            q.Child = ic;
        }
        Por(q, 152, 282);
        c.Children.Add(q);
        var p = new StackPanel { Width = LTEMPO, Height = 300 };
        var e = Lado();
        e.Margin = new Thickness(2, 0, 0, 14);
        discoEstado = Texto(21, FontWeights.SemiBold);
        discoEstado.VerticalAlignment = VerticalAlignment.Center;
        discoBarras = Barrinhas(discoEstado, 22);
        discoBarras.Margin = new Thickness(0, 0, 14, 0);
        e.Children.Add(discoBarras);
        e.Children.Add(discoEstado);
        p.Children.Add(e);
        var t = Texto(m.Titulo, m.Titulo.Length > 44 ? 46 : 62, FontWeights.SemiBold, Calor.CREME);
        t.TextWrapping = TextWrapping.Wrap;
        t.TextTrimming = TextTrimming.CharacterEllipsis;
        t.MaxHeight = m.Titulo.Length > 44 ? 124 : 166;
        p.Children.Add(t);
        if (m.Artista != "")
        {
            var r = Texto(m.Artista, 30, FontWeights.Normal, Color.FromRgb(232, 218, 200));
            r.TextTrimming = TextTrimming.CharacterEllipsis;
            r.Margin = new Thickness(2, 6, 0, 0);
            p.Children.Add(r);
        }
        p.VerticalAlignment = VerticalAlignment.Bottom;
        p.Height = double.NaN;
        p.Measure(new Size(LTEMPO, 400));
        Por(p, XTEXTO, 568 - p.DesiredSize.Height);
        c.Children.Add(p);
        player.Children.Insert(velho == null ? 0 : player.Children.IndexOf(velho) + 1, c);
        toca2 = null;
        EstadoDoDisco(m);
        if (Calmo)
        {
            if (velho != null)
                player.Children.Remove(velho);
            return;
        }
        var z = new ScaleTransform(1, 1);
        q.RenderTransformOrigin = new Point(0.5, 0.5);
        q.RenderTransform = z;
        foreach (var d in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty })
            Entra(z, d, 0.94, 1, 0, 620);
        var tr = new TranslateTransform();
        p.RenderTransform = tr;
        Entra(tr, TranslateTransform.XProperty, 26, 0, 0, 560);
        if (primeira)
            return;
        var entra = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(560)) { EasingFunction = freia };
        entra.Completed += (s, x) =>
        {
            if (velho != null && player != null)
                player.Children.Remove(velho);
        };
        c.BeginAnimation(OpacityProperty, entra);
    }
    TextBlock discoEstado;
    StackPanel discoBarras;
    bool? toca2;
    void EstadoDoDisco(Musica m)
    {
        if (toca2 == m.Toca)
            return;
        toca2 = m.Toca;
        discoEstado.Text = m.Toca ? "Tocando agora" : "Pausado";
        Pular(discoBarras, m.Toca);
    }
    void AndarMusica()
    {
        var m = Tocador.Agora;
        if (player == null || m == null)
            return;
        double parte = m.Parte(DateTime.Now);
        bool tem = m.Fim > 0;
        andouM.Width = LTEMPO * parte;
        tempoA.Text = tem ? Relogio(parte * m.Fim) : "";
        tempoB.Text = tem ? Relogio(m.Fim) : "";
    }
    void TirarPlayer(int ms)
    {
        var c = player;
        if (c == null)
            return;
        player = null;
        c.IsHitTestVisible = false;
        if (Calmo)
        {
            raiz.Children.Remove(c);
            return;
        }
        var some = new DoubleAnimation(0, TimeSpan.FromMilliseconds(ms)) { EasingFunction = freia };
        some.Completed += (s, e) => raiz.Children.Remove(c);
        c.BeginAnimation(OpacityProperty, some);
    }
    bool NaMusica(Tecla t)
    {
        if (modo != "musica" || player == null)
            return false;
        if (t == Tecla.Esq || t == Tecla.Dir)
        {
            int n = Math.Max(0, Math.Min(opcoes.Count - 1, opcao + (t == Tecla.Dir ? 1 : -1)));
            if (n != opcao)
            {
                Toque.Tocar("mover");
                opcao = n;
                Marcar();
            }
            return true;
        }
        if (t == Tecla.L1 || t == Tecla.R1)
        {
            Toque.Tocar("escolher");
            Tocador.Mandar(t == Tecla.R1 ? "proxima" : "anterior");
            return true;
        }
        if (t != Tecla.Cima && t != Tecla.Baixo)
            return false;
        if (volume < 0)
            return true;
        volume = Math.Max(0, Math.Min(100, volume + (t == Tecla.Cima ? 5 : -5)));
        Audio.Volume(volume);
        if (volume > 0 && Audio.Mudo())
            Audio.Mudo(false);
        Anima(somCheio, WidthProperty, LSOM * volume / 100, 180);
        somTexto.Text = volume + "%";
        return true;
    }
}
