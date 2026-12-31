// Movimento do modo console: entrada em cascata, foco, toque, zoom ao abrir o jogo e a vitrine de quando
// ninguem mexe. Se a pessoa desligou as animacoes no Windows, tudo aparece direto no lugar.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

// O ritmo de tudo no console: sai parado, pega velocidade e pousa macio, como uma mola sem balanco.
class Seda : EasingFunctionBase
{
    const double K = 7;
    static readonly double FIM = 1 - (1 + K) * Math.Exp(-K);
    public Seda()
    {
        EasingMode = EasingMode.EaseIn;
    }
    protected override double EaseInCore(double t)
    {
        return (1 - (1 + K * t) * Math.Exp(-K * t)) / FIM;
    }
    protected override Freezable CreateInstanceCore()
    {
        return new Seda();
    }
    public static IEasingFunction Pronta()
    {
        var s = new Seda();
        s.Freeze();
        return s;
    }
}
// Uma coisa que anda na tela. Se o destino muda no meio do caminho, ela segue com a velocidade que tinha:
// segurar a direcao vira um deslize so.
class Mola
{
    public double X, V, Alvo;
    public Action<double> Por;
    public bool Parada
    {
        get {
            return Math.Abs(X - Alvo) < 0.0005 * Escala && Math.Abs(V) < 0.01 * Escala;
        }
    }
    public double Escala = 100, Forca = 15;
    public void Passo(double dt)
    {
        double d = X - Alvo, e = Math.Exp(-Forca * dt), n = (V + Forca * d) * dt;
        X = Alvo + (d + n) * e;
        V = (V - Forca * n) * e;
        if (Parada)
        {
            X = Alvo;
            V = 0;
        }
    }
}

partial class Inicio
{
    // ---- Molas: um passo por quadro da tela, e nada roda quando tudo parou.
    readonly List<Mola> molas = new List<Mola>();
    bool molando;
    TimeSpan molaR;
    readonly Mola mRola = new Mola(), mAnda = new Mola(), mAnelX = new Mola { Forca = 20 },
                  mAnelY = new Mola { Forca = 20 };
    void Levar(Mola m, double alvo, bool ja = false)
    {
        m.Alvo = alvo;
        if (ja || Calmo)
        {
            m.X = alvo;
            m.V = 0;
            m.Por(alvo);
            return;
        }
        if (m.Parada)
            return;
        if (!molas.Contains(m))
            molas.Add(m);
        if (!molando)
        {
            molando = true;
            molaR = TimeSpan.Zero;
            CompositionTarget.Rendering += Molas;
        }
    }
    void Molas(object s, EventArgs e)
    {
        var rt = ((RenderingEventArgs)e).RenderingTime;
        if (rt == molaR)
            return;
        if (molaR != TimeSpan.Zero)
            Reparar((rt - molaR).TotalSeconds);
        double dt = molaR == TimeSpan.Zero ? 1 / 60.0 : Math.Min(0.1, (rt - molaR).TotalSeconds);
        molaR = rt;
        for (int i = molas.Count - 1; i >= 0; i--)
        {
            var m = molas[i];
            m.Passo(dt);
            m.Por(m.X);
            if (m.Parada)
                molas.RemoveAt(i);
        }
        if (molas.Count == 0)
        {
            molando = false;
            CompositionTarget.Rendering -= Molas;
        }
    }
    // A tela que sai continua visivel por cima, sumindo e deslizando, enquanto a nova chega por baixo: nunca
    // um corte seco.
    readonly List<Canvas> saidas = new List<Canvas>();
    void Largar(double dx, double dy, int ms = 300)
    {
        foreach (var v in saidas)
            casa.Children.Remove(v);
        saidas.Clear();
        if (Calmo || telaApps.Children.Count == 0 || telaApps.Visibility != Visibility.Visible ||
            telaApps.Opacity < 0.05)
            return;
        var c =
            new Canvas { Width = 1920, Height = 1080, IsHitTestVisible = false, Opacity = telaApps.Opacity };
        var l = telaApps.Children.Cast<UIElement>().ToList();
        telaApps.Children.Clear();
        var t = new TranslateTransform();
        var firme = new TranslateTransform();
        foreach (var x in l)
        {
            if (Fixo(x))
                x.RenderTransform = firme;
            c.Children.Add(x);
        }
        c.RenderTransform = t;
        casa.Children.Insert(casa.Children.IndexOf(telaApps) + 1, c);
        saidas.Add(c);
        if (dx != 0)
        {
            Anima(t, TranslateTransform.XProperty, dx, ms + 80);
            Anima(firme, TranslateTransform.XProperty, -dx, ms + 80);
        }
        if (dy != 0)
        {
            Anima(t, TranslateTransform.YProperty, dy, ms + 80);
            Anima(firme, TranslateTransform.YProperty, -dy, ms + 80);
        }
        var some = new DoubleAnimation(0, TimeSpan.FromMilliseconds(ms)) { EasingFunction = freia };
        some.Completed += (s, e) =>
        {
            casa.Children.Remove(c);
            saidas.Remove(c);
        };
        c.BeginAnimation(OpacityProperty, some);
    }
    // As abas, a hora, os filtros e as dicas do pe nao andam: recebem o movimento ao contrario e ficam
    // parados.
    readonly TranslateTransform contra = new TranslateTransform();
    static bool Fixo(UIElement e)
    {
        if (e is System.Windows.Shapes.Rectangle || e is Image)
            return false;
        double y = Canvas.GetTop(e);
        return y < 170 || y > 980;
    }
    void Segurar()
    {
        foreach (UIElement e in telaApps.Children)
            if (Fixo(e))
                e.RenderTransform = contra;
    }
    void Deslizar(double dx, double dy, int ms)
    {
        telaApps.RenderTransform = vem;
        foreach (var z in new[] { 1, -1 })
        {
            var t = z > 0 ? vem : contra;
            Entra(t, TranslateTransform.XProperty, dx * z, 0, 0, ms);
            Entra(t, TranslateTransform.YProperty, dy * z, 0, 0, ms);
        }
    }
    // Some devagar e so depois sai da tela. Se voltou a ser usado no caminho, fica.
    // A vida do contador acompanha a do elemento, sem reter telas descartadas.
    static readonly DependencyProperty VezDaTela = DependencyProperty.RegisterAttached(
        "VezDaTela", typeof(int), typeof(Inicio), new PropertyMetadata(0));
    int Vez(UIElement e)
    {
        int n = (int)e.GetValue(VezDaTela) + 1;
        e.SetValue(VezDaTela, n);
        return n;
    }
    void Sumir(FrameworkElement e, int ms, bool descartar = false)
    {
        int v = Vez(e);
        if (Calmo || e.Visibility != Visibility.Visible)
        {
            e.Visibility = Visibility.Collapsed;
            if (descartar) telaApps.Children.Remove(e);
            return;
        }
        e.IsHitTestVisible = false;
        var a = new DoubleAnimation(0, TimeSpan.FromMilliseconds(ms)) { EasingFunction = freia };
        a.Completed += (s, x) =>
        {
            if ((int)e.GetValue(VezDaTela) != v)
                return;
            e.Visibility = Visibility.Collapsed;
            e.IsHitTestVisible = true;
            if (descartar) telaApps.Children.Remove(e);
        };
        e.BeginAnimation(OpacityProperty, a);
    }
    void Surgir(FrameworkElement e, int ms)
    {
        Vez(e);
        e.IsHitTestVisible = true;
        if (e.Visibility != Visibility.Visible)
        {
            e.BeginAnimation(OpacityProperty, null);
            e.Opacity = 0;
            e.Visibility = Visibility.Visible;
        }
        Anima(e, OpacityProperty, 1, ms);
    }
    // Calmo, sem transicoes: pedido do Windows ou PC sem folga. Fica em Efeitos.cs.
    // Sai de um valor e chega em outro depois de esperar a vez, sem piscar antes.
    static void Entra(IAnimatable e, DependencyProperty p, double de, double ate, int espera, int ms)
    {
        if (Calmo)
        {
            Anima(e, p, ate, 0);
            return;
        }
        var k = new DoubleAnimationUsingKeyFrames();
        k.KeyFrames.Add(new DiscreteDoubleKeyFrame(de, TimeSpan.Zero));
        if (espera > 0)
            k.KeyFrames.Add(new DiscreteDoubleKeyFrame(de, TimeSpan.FromMilliseconds(espera)));
        k.KeyFrames.Add(new EasingDoubleKeyFrame(ate, TimeSpan.FromMilliseconds(espera + ms), freia));
        e.BeginAnimation(p, k);
    }
    class Jeito
    {
        public readonly ScaleTransform E = new ScaleTransform(1, 1);
        public readonly TranslateTransform T = new TranslateTransform();
        public bool Foco;
    }
    static Jeito De(FrameworkElement b)
    {
        var j = b.Tag as Jeito;
        if (j != null)
            return j;
        j = new Jeito();
        var g = new TransformGroup();
        g.Children.Add(j.E);
        g.Children.Add(j.T);
        b.RenderTransformOrigin = new Point(0.5, 0.5);
        b.RenderTransform = g;
        b.Tag = j;
        return j;
    }
    static void Escala(ScaleTransform s, double v, int ms)
    {
        Anima(s, ScaleTransform.ScaleXProperty, v, ms);
        Anima(s, ScaleTransform.ScaleYProperty, v, ms);
    }
    static void Focar(FrameworkElement b, bool sim)
    {
        var j = De(b);
        if (j.Foco == sim)
            return;
        j.Foco = sim;
        Panel.SetZIndex(b, sim ? 1 : 0);
        Escala(j.E, sim ? 1.05 : 1, 220);
    }
    static void Tocar(FrameworkElement b)
    {
        if (Calmo)
            return;
        var j = De(b);
        double v = j.Foco ? 1.05 : 1;
        Entra(j.E, ScaleTransform.ScaleXProperty, v * 0.93, v, 0, 260);
        Entra(j.E, ScaleTransform.ScaleYProperty, v * 0.93, v, 0, 260);
    }

    // Capas e atalhos sobem um depois do outro quando a tela aparece.
    void Cascata()
    {
        if (Calmo)
            return;
        int ini = Math.Max(0, Math.Min(sel, capas.Count - 1) - 5);
        for (int i = ini; i < Math.Min(capas.Count, ini + 15); i++)
        {
            int v = (i - ini) * 38;
            Entra(capas[i].T, TranslateTransform.YProperty, 70, 0, v, 520);
            Entra(capas[i].G, OpacityProperty, 0, i == sel ? 1 : 0.75, v, 420);
        }
        for (int i = 0; i < atalhos.Count; i++)
        {
            var b = atalhos[i].B;
            Entra(De(b).T, TranslateTransform.YProperty, 46, 0, 260 + i * 42, 480);
            Entra(b, OpacityProperty, 0, 1, 260 + i * 42, 380);
        }
        Entra(moldura, OpacityProperty, 0, andar == 1 ? 1 : 0, 430, 300);
    }
    // Chegou no fim da fila: ela da um tranquinho e volta.
    double rolagemAlvo;
    void Limite(int lado)
    {
        if (Calmo)
            return;
        mRola.V -= lado * 700;
        Levar(mRola, rolagemAlvo);
        Toque.Tocar("limite");
    }
    // A moldura do jogo escolhido respira devagar.
    void Respirar()
    {
        var b = new SolidColorBrush(Calor.FOCO);
        moldura.BorderBrush = b;
        if (!Calmo)
            Volta(b, Brush.OpacityProperty,
                  new DoubleAnimation(1, 0.5, TimeSpan.FromMilliseconds(1500)) {
                      AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever,
                      EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                  });
    }
    ScaleTransform zoomAgora; // o da arte que esta na tela
    void Mergulhar(bool sim)
    {
        if (zoomAgora != null && !Calmo)
            Escala(zoomAgora, sim ? 1.16 : 1.03, sim ? 2600 : 700);
    }
    int linhaNova = -1;
    void Linha(FrameworkElement b)
    {
        if (linhaNova < 0 || Calmo)
            return;
        int v = 40 + linhaNova++ * 34;
        Entra(De(b).T, TranslateTransform.YProperty, 18, 0, v, 340);
        Entra(b, OpacityProperty, 0, 1, v, 260);
    }
    // Aplicativos e capturas chegam pelo lado em que a aba esta.
    // Mais largo que a tela: ao deslizar, a tela de tras nao aparece na beirada.
    static System.Windows.Shapes.Rectangle FundoLargo()
    {
        var r = new System.Windows.Shapes.Rectangle { Width = 2160, Height = 1320,
                                                      Fill = new SolidColorBrush(Color.FromRgb(24, 15, 13)) };
        Canvas.SetLeft(r, -120);
        Canvas.SetTop(r, -120);
        return r;
    }
    readonly TranslateTransform vem = new TranslateTransform();
    void Chegar(int aba, int antes)
    {
        Deslizar(aba >= antes ? 60 : -60, 0, 460);
    }

    // ---- Vitrine: parado alguns minutos, passa devagar pela arte dos jogos. A logo muda de lugar e tudo
    // fica escuro, para nao marcar a TV.
    Canvas vitrine;
    Image vitA, vitB;
    StackPanel vitTexto;
    Image vitLogo;
    TextBlock vitHora;
    bool vitUsaA;
    int vitVez, vitJogo;
    DateTime vitTroca, vitDesde;
    const int TROCA = 14;
    static readonly double[][] cantos = { new[] { 110.0, 610 }, new[] { 1240.0, 600 }, new[] { 130.0, 130 },
                                          new[] { 1220.0, 120 } };
    void Dormir()
    {
        Dormir(Calmo || pg.Descanso == 1);
    }
    void Dormir(bool escurecer)
    {
        if (saindo != null)
        {
            raiz.Children.Remove(saindo);
            saindo = null;
        }
        dormindo = true;
        vitDesde = DateTime.Now;
        var com = fichas.Where(x => x.Fundo != null).ToList();
        if (com.Count == 0 || escurecer)
        {
            Anima(descanso, OpacityProperty, 0.88, 1500);
            return;
        }
        vitrine = new Canvas { Width = 1920,        Height = 1080, Background = Brushes.Black,
                               ClipToBounds = true, Opacity = 0,   IsHitTestVisible = false };
        vitA = Arte();
        vitB = Arte();
        vitrine.Children.Add(vitA);
        vitrine.Children.Add(vitB);
        vitrine.Children.Add(
            Sombra(new Point(0, 0), new Point(0, 1), new[] { 0, 0.45, 1 }, new byte[] { 70, 30, 170 }));
        Panel.SetZIndex(vitrine.Children[2], 2);
        MontarHoras();
        foreach (var lado in new[] { vitEsq = Sombra(new Point(0, 0), new Point(1, 0), new[] { 0, 0.3, 0.55 },
                                                     new byte[] { 225, 150, 0 }),
                                     vitDir = Sombra(new Point(1, 0), new Point(0, 0),
                                                     new[] { 0, 0.32, 0.58 }, new byte[] { 225, 160, 0 }) })
        {
            lado.Opacity = 0;
            Panel.SetZIndex(lado, 2);
            vitrine.Children.Add(lado);
        }
        vitrine.Children.Add(vitTexto);
        raiz.Children.Insert(raiz.Children.IndexOf(descanso), vitrine);
        vitJogo = sel >= 0 && sel < fichas.Count ? com.IndexOf(fichas[sel]) : -1;
        vitTroca = DateTime.MinValue;
        Anima(vitrine, OpacityProperty, 1, 1800);
        Vitrine();
    }
    void Vitrine()
    {
        if (vitrine == null)
            return;
        var agora = DateTime.Now;
        EscreverHoras();
        if ((agora - vitDesde).TotalMinutes > 30)
        {
            Anima(descanso, OpacityProperty, 0.94, 3000);
            Tirar(3200);
            return;
        }
        if ((agora - vitTroca).TotalSeconds < TROCA)
            return;
        vitTroca = agora;
        var com = fichas.Where(x => x.Fundo != null).ToList();
        if (com.Count == 0)
        {
            Tirar(300);
            Anima(descanso, OpacityProperty, 0.88, 300);
            return;
        }
        vitJogo = (vitJogo + 1) % com.Count;
        var f = com[vitJogo];
        int vez = ++vitVez;
        var dona = vitrine;
        if (Mapa.Teste != null)
        {
            var imagem = Fundo(f);
            if (imagem != null) Passar(imagem, Logo(f.Logo), vez);
            return;
        }
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                var b = Fundo(f);
                var l = Logo(f.Logo);
                Dispatcher.BeginInvoke((Action)(() =>
                                                {
                                                    if (dona == vitrine && vez == vitVez && b != null)
                                                        Passar(b, l, vez);
                                                }));
            });
    }
    void Passar(BitmapSource b, BitmapSource l, int vez)
    {
        var nova = vitUsaA ? vitB : vitA;
        var velha = vitUsaA ? vitA : vitB;
        vitUsaA = !vitUsaA;
        nova.BeginAnimation(OpacityProperty, null);
        nova.Opacity = 0;
        nova.Source = b;
        Encaixar(nova);
        var z = new ScaleTransform(1.02, 1.02, nova.Width / 2, nova.Height / 2);
        var t = new TranslateTransform();
        var g = new TransformGroup();
        g.Children.Add(z);
        g.Children.Add(t);
        nova.RenderTransform = g;
        Panel.SetZIndex(nova, 1);
        Panel.SetZIndex(velha, 0);
        Panel.SetZIndex(vitTexto, 3);
        foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty })
            z.BeginAnimation(p, new DoubleAnimation(1.03, 1.11, TimeSpan.FromSeconds(TROCA + 3)));
        t.BeginAnimation(TranslateTransform.XProperty,
                         new DoubleAnimation(vez % 2 == 0 ? 22 : -22, vez % 2 == 0 ? -22 : 22,
                                             TimeSpan.FromSeconds(TROCA + 3)));
        Anima(nova, OpacityProperty, 1, 2200);
        var c = cantos[vez % cantos.Length];
        Action muda = () =>
        {
            if (vez != vitVez || vitrine == null)
                return;
            vitLogo.Source = l;
            vitLogo.Visibility = l == null ? Visibility.Hidden : Visibility.Visible;
            Por(vitTexto, c[0], c[1]);
            Anima(vitEsq, OpacityProperty, c[0] < 960 ? 1 : 0, 1800);
            Anima(vitDir, OpacityProperty, c[0] < 960 ? 0 : 1, 1800);
            Entra(vitTexto, OpacityProperty, 0, 0.9, 200, 1600);
        };
        if (velha.Source == null)
        {
            muda();
            return;
        }
        var some = new DoubleAnimation(0, TimeSpan.FromMilliseconds(900)) { EasingFunction = freia };
        some.Completed += (s, e) => muda();
        vitTexto.BeginAnimation(OpacityProperty, some); // as horas somem devagar antes de mudar de lugar
    }
    // Se ela ja estava saindo devagar quando a pessoa mexeu, sai depressa: nunca duas telas misturadas.
    Canvas saindo;
    void Tirar(int ms)
    {
        var v = vitrine ?? saindo;
        if (v == null)
            return;
        vitrine = null;
        saindo = v;
        vitVez++;
        var some = new DoubleAnimation(0, TimeSpan.FromMilliseconds(ms));
        some.Completed += (s, e) =>
        {
            raiz.Children.Remove(v);
            if (saindo == v)
                saindo = null;
        };
        v.BeginAnimation(OpacityProperty, some);
    }
}
