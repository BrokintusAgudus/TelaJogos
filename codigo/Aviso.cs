// Aviso de conquista: um cartao baixo com a imagem, o nome e a torre do jogo, que acende ate onde a pessoa
// chegou. Um relogio so para tudo. Lugar: no alto e no centro, ou em um dos cantos, por cima do aviso da
// Steam. A pessoa escolhe.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using IOPath = System.IO.Path;

static class LugarAviso
{
    // Canto: b = baixo, c = cima, d = direita, e = esquerda. A Steam vem de fabrica embaixo, a direita.
    public static readonly string[] TODOS = { "centro", "bd", "be", "cd", "ce" };
    public static string Nome(string v)
    {
        return v == "bd"   ? "Sobre a Steam: embaixo, à direita"
               : v == "be" ? "Sobre a Steam: embaixo, à esquerda"
               : v == "cd" ? "Sobre a Steam: em cima, à direita"
               : v == "ce" ? "Sobre a Steam: em cima, à esquerda"
                           : "No alto, no centro";
    }
    static string Arq(string dir)
    {
        return IOPath.Combine(Mapa.Teste ?? dir, "conquistas_lugar.txt");
    }
    public static string Ler(string dir)
    {
        try
        {
            var a = Arq(dir);
            var v = File.Exists(a) ? File.ReadAllText(a).Trim() : "";
            return TODOS.Contains(v) ? v : "centro";
        }
        catch (IOException)
        {
            return "centro";
        }
        catch (UnauthorizedAccessException)
        {
            return "centro";
        }
    }
    public static bool Por(string dir, string v)
    {
        try
        {
            File.WriteAllText(Arq(dir), v);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
    public static IEnumerable<string> Testar(string pasta)
    {
        var antes = Mapa.Teste;
        Mapa.Teste = IOPath.Combine(pasta, "lugar");
        Directory.CreateDirectory(Mapa.Teste);
        try
        {
            File.Delete(Arq(""));
            bool a = Ler("") == "centro";
            Por("", "bd");
            bool b = Ler("") == "bd";
            File.WriteAllText(Arq(""), "xx");
            yield return (a && b && Ler("") == "centro" ? "PASSOU  " : "FALHOU  ") +
                "aviso de conquista: comeca no centro e guarda o canto";
        }
        finally
        {
            Mapa.Teste = antes;
        }
    }
}

partial class Inicio
{
    public class AvisoConquista
    {
        // O aviso de conquista da Steam mede 425 por 105 aqui dentro; no canto o cartao passa so um pouco
        // dele.
        const double W = 640, H = 150, SOBRA = 30, ALT = 110, ICONE = 74, MINL = 452, MAXL = 604, TORRE = 25,
                     PREDIO = 74;
        static readonly Queue<AvisoConquista> fila = new Queue<AvisoConquista>();
        static AvisoConquista atual;
        public static bool NaTela
        {
            get {
                return atual != null;
            }
        }
        public static List<double> Ritmo;
        public static bool Copiado;
        public double SteamL, SteamA;
        public Action Surgiu;
        public readonly Canvas Tela = new Canvas { Width = W, Height = H, ClipToBounds = true };
        readonly Border caixa;
        readonly FrameworkElement falas, lado, icone;
        readonly Edificio torre;
        readonly double larg, topo;
        readonly TranslateTransform anda = new TranslateTransform(), entraFala = new TranslateTransform();
        readonly ScaleTransform cresce = new ScaleTransform(1, 1);
        readonly bool mudo, canto, direita, embaixo, festa;
        readonly string som;
        readonly int tipo;
        Faixa janela;
        static string S(string s, int n)
        {
            s = Regex.Replace(s ?? "", @"\s+", " ").Trim();
            return s.Length > n ? s.Substring(0, n - 1).TrimEnd() + "…" : s;
        }
        // A cor mais viva da imagem, clareada para se ler no escuro. Imagem sem cor: branco.
        public static Color Viva(BitmapSource im)
        {
            if (im == null)
                return Colors.White;
            var q = new FormatConvertedBitmap(
                new TransformedBitmap(im, new ScaleTransform(16.0 / im.PixelWidth, 16.0 / im.PixelHeight)),
                PixelFormats.Bgra32, null, 0);
            int w = q.PixelWidth, h = q.PixelHeight;
            var b = new byte[w * h * 4];
            q.CopyPixels(b, w * 4, 0);
            double r = 0, v = 0, a = 0, p = 0;
            for (int i = 0; i < b.Length; i += 4)
            {
                double mx = Math.Max(b[i], Math.Max(b[i + 1], b[i + 2])),
                       mn = Math.Min(b[i], Math.Min(b[i + 1], b[i + 2])), k = (mx - mn) * (mx - mn) * mx;
                a += b[i] * k;
                v += b[i + 1] * k;
                r += b[i + 2] * k;
                p += k;
            }
            if (p / (w * h) < 60000)
                return Colors.White;
            double m = Math.Max(r, Math.Max(v, a));
            Func<double, byte> c = x => (byte)(255 * (0.3 + 0.7 * x / m));
            return Color.FromRgb(c(r), c(v), c(a));
        }
        static Color A(Color c, int a)
        {
            return Color.FromArgb((byte)a, c.R, c.G, c.B);
        }
        static Brush Fixa(Brush b)
        {
            b.Freeze();
            return b;
        }
        public static int TipoDe(Feito f)
        {
            return f.Tipo >= 0 ? f.Tipo : Raridade(f);
        }
        public static string SomDe(Feito f)
        {
            int t = TipoDe(f);
            return t == 3 ? "platina" : t == 2 ? "conquistarara" : "conquista";
        }
        // A ultima do jogo ganha um segundo aviso, so da platina.
        public static Feito DaPlatina(Feito f)
        {
            return new Feito { Chave = "platina",
                               Id = f.Id,
                               Cabeca = "Platina conquistada",
                               Nome = string.IsNullOrEmpty(f.Jogo) ? "Jogo platinado" : f.Jogo,
                               Des = "Você ganhou todas as " + f.Total + " conquistas",
                               Tipo = 3 };
        }

        public AvisoConquista(Feito f, BitmapSource im, double y, bool toca, string lugar = "centro")
        {
            tipo = TipoDe(f);
            festa = tipo >= 2;
            mudo = !toca;
            som = SomDe(f);
            topo = y;
            canto = lugar != "centro";
            embaixo = lugar[0] == 'b';
            direita = canto && lugar[1] == 'd';
            var tinta = TintaPronta(f.Id);
            var viva = tinta != null ? tinta.A : Viva(im);
            var cor = festa ? Metal(tipo) : viva == Colors.White ? Calor.AMBAR : viva;
            // Nome e o que foi feito. So o que e raro, a platina e os trofeus do app ganham uma linha a mais
            // em cima.
            var fa = new StackPanel { VerticalAlignment = VerticalAlignment.Center,
                                      HorizontalAlignment = HorizontalAlignment.Left,
                                      RenderTransform = entraFala };
            falas = fa;
            double xf = im == null ? 26 : 18 + ICONE + 20;
            var alto = f.Cabeca ?? (tipo == 2 ? "Conquista rara" : null);
            if (alto != null)
            {
                var c = Lado();
                c.Children.Add(Texto(alto, 15, FontWeights.SemiBold, Mescla(cor, Calor.CREME, 0.25)));
                if (f.Cabeca == null && f.Quantos > 0)
                {
                    var q = Texto(f.Quantos.ToString("0.#") + "% dos jogadores têm", 15, FontWeights.Normal,
                                  CLARO);
                    q.Margin = new Thickness(10, 0, 0, 0);
                    c.Children.Add(q);
                }
                fa.Children.Add(c);
            }
            fa.Children.Add(Texto(S(f.Nome, 60), 24, FontWeights.SemiBold, Calor.CREME));
            fa.Children.Add(
                Texto(f.Des != "" ? S(f.Des, 110) : "Conquista desbloqueada", 17, FontWeights.Normal, CLARO));
            // A torre do jogo, pequena, com a conta do lado.
            var nums = Lado();
            nums.HorizontalAlignment = HorizontalAlignment.Right;
            nums.VerticalAlignment = VerticalAlignment.Bottom;
            nums.Margin = new Thickness(0, 0, 26, 0);
            lado = nums;
            int n1 = f.Total > 0 ? Math.Min(f.Total, 12) : 10,
                n2 = f.Total > 0 && f.Tem < f.Total
                         ? Math.Max(1, Math.Min(n1 - 1, (int)Math.Round((double)f.Tem / f.Total * n1)))
                         : n1;
            if (f.Total > 0)
            {
                var q = Texto(f.Tem.ToString(), 24, FontWeights.SemiBold, Calor.CREME);
                var de = Texto("/" + f.Total, 16, FontWeights.Normal, CLARO);
                q.VerticalAlignment = de.VerticalAlignment = VerticalAlignment.Bottom;
                q.Margin = new Thickness(0, 0, 1, 11);
                de.Margin = new Thickness(0, 0, 15, 14);
                nums.Children.Add(q);
                nums.Children.Add(de);
            }
            torre = new Edificio(n1, n2,
                                 festa                  ? CorDeTorre(cor)
                                 : tinta != null        ? tinta.A
                                 : viva != Colors.White ? CorDeTorre(cor)
                                                        : Calor.AMBAR,
                                 TORRE, PREDIO, 0, true, 34, festa || tinta == null ? (Color?)null : tinta.B);
            nums.Children.Add(torre);
            var tudo = new Size(9999, ALT);
            fa.Measure(tudo);
            nums.Measure(tudo);
            larg = Math.Max(
                MINL, Math.Min(MAXL, Math.Ceiling(xf + fa.DesiredSize.Width + nums.DesiredSize.Width + 26)));
            double cabe = larg - xf - nums.DesiredSize.Width - 26;
            fa.Margin = new Thickness(xf, 0, 0, 3);
            foreach (var x in fa.Children.OfType<TextBlock>())
            {
                x.MaxWidth = cabe;
                x.TextTrimming = TextTrimming.CharacterEllipsis;
                x.HorizontalAlignment = HorizontalAlignment.Left;
            }
            var g = new Grid { Width = larg, Height = ALT, HorizontalAlignment = HorizontalAlignment.Left,
                               VerticalAlignment = VerticalAlignment.Top };
            // A cor do jogo entra pela esquerda, atras da imagem, e some antes de chegar no texto.
            var clima = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            clima.GradientStops.Add(new GradientStop(A(cor, 74), 0));
            clima.GradientStops.Add(new GradientStop(A(cor, 26), 0.34));
            clima.GradientStops.Add(new GradientStop(A(cor, 0), 0.72));
            var pinta = new Border { Background = Fixa(clima), CornerRadius = new CornerRadius(17),
                                     Margin = new Thickness(canto && !direita ? -SOBRA : 0,
                                                            canto && !embaixo ? -SOBRA : 0, 0,
                                                            canto && embaixo ? -SOBRA : 0) };
            g.Children.Add(pinta);
            g.Children.Add(fa);
            g.Children.Add(nums);
            if (im != null)
            {
                var fo = new ImageBrush(im) { Stretch = Stretch.UniformToFill };
                RenderOptions.SetBitmapScalingMode(fo, BitmapScalingMode.HighQuality);
                icone = new Rectangle { Width = ICONE,
                                        Height = ICONE,
                                        RadiusX = 13,
                                        RadiusY = 13,
                                        Fill = fo,
                                        Stroke = Branco(0.16),
                                        StrokeThickness = 1,
                                        HorizontalAlignment = HorizontalAlignment.Left,
                                        VerticalAlignment = VerticalAlignment.Center,
                                        Margin = new Thickness(18, 0, 0, 0),
                                        RenderTransform = cresce,
                                        RenderTransformOrigin = new Point(0.5, 0.5) };
                g.Children.Add(icone);
            }
            // No canto o cartao encosta nas bordas da tela, como o da Steam: a sobra fica do lado de fora.
            double fx = canto && !direita ? SOBRA : 0, fy = canto && !embaixo ? SOBRA : 0;
            g.Margin = new Thickness(fx, fy, 0, 0);
            caixa = new Border { Width = larg + (canto ? SOBRA : 0),
                                 Height = ALT + (canto ? SOBRA : 0),
                                 CornerRadius = new CornerRadius(18),
                                 Background = Fixa(new SolidColorBrush(Calor.CAFE)),
                                 BorderThickness = new Thickness(1.2),
                                 BorderBrush = festa ? Fixa(new SolidColorBrush(A(cor, 150))) : Branco(0.13),
                                 Child = g,
                                 RenderTransform = anda };
            Canvas.SetLeft(caixa, !canto ? (W - larg) / 2 : direita ? W - larg : -SOBRA);
            Canvas.SetTop(caixa, !canto ? 20 : embaixo ? H - ALT : -SOBRA);
            Tela.Children.Add(caixa);
            Parado();
        }
        // Como fica no meio do aviso: usado nas fotos e quando as animacoes estao desligadas.
        void Parado()
        {
            caixa.Opacity = falas.Opacity = lado.Opacity = 1;
            torre.Luz = 1;
            torre.Cai = -1;
            torre.Farol = tipo == 3 ? 0.5 : 0;
        }
        static double Freia(double p)
        {
            p = Math.Max(0, Math.Min(1, p));
            return 1 - Math.Pow(1 - p, 4);
        }
        static double Macio(double p)
        {
            p = Math.Max(0, Math.Min(1, p));
            return p * p * p * (p * (p * 6 - 15) + 10);
        }
        public const double DURA = 7;
        // t em segundos. No canto o cartao vem da borda, inteiro, e chega antes de o da Steam terminar de
        // abrir.
        public void Quadro(double t)
        {
            double fim = Macio((t - DURA + 0.45) / 0.45), fora = ALT + 14,
                   abre = Freia(t / (canto ? 0.3 : 0.5));
            if (canto)
                anda.Y = (embaixo ? 1 : -1) * fora * (1 - abre + fim);
            else
            {
                anda.Y = -34 * (1 - abre) - 20 * fim;
                caixa.Opacity = Math.Min(1, t / 0.18) * (1 - fim);
            }
            double fala = Freia((t - 0.1) / 0.55);
            falas.Opacity = Macio((t - 0.08) / 0.3);
            entraFala.X = 14 * (1 - fala);
            lado.Opacity = Macio((t - 0.2) / 0.35);
            double ic = 0.86 + 0.14 * Freia((t - 0.06) / 0.5);
            cresce.ScaleX = cresce.ScaleY = ic;
            torre.Luz = Macio((t - 0.35) / 0.9);
            torre.Farol = tipo == 3 ? 0.5 * Freia((t - 1.2) / 0.6) : 0;
        }
        // Uma de cada vez: varias juntas esperam na fila.
        public void Mostrar()
        {
            fila.Enqueue(this);
            if (atual == null)
                Proximo();
        }
        static void Proximo()
        {
            if (fila.Count == 0)
            {
                atual = null;
                return;
            }
            atual = fila.Dequeue();
            atual.Ir();
        }
        void Ir()
        {
            bool calmo = Calmo;
            if (!calmo)
                Quadro(0);
            janela = new Faixa(Tela, true, !Copiado && Faixa.PodeSolta) { IsHitTestVisible = false };
            janela.SourceInitialized += (s, e) =>
            {
                var h = janela.Alca;
                Janelas.SetWindowLong(h, -20, Janelas.GetWindowLong(h, -20) | 0x20);
            };
            int tw = GetSystemMetrics(0), th = GetSystemMetrics(1);
            double k = Math.Max(th / 1080.0, canto && SteamA > 0 && SteamA < th / 5.0 && SteamL < tw / 2.0
                                                 ? Math.Max((SteamA + 3) / ALT, (SteamL + 3) / larg)
                                                 : 0);
            int w = (int)(W * k), a = (int)(H * k);
            janela.Show();
            Janelas.SetWindowPos(janela.Alca, new IntPtr(-1),
                                 !canto    ? (tw - w) / 2
                                 : direita ? tw - w
                                           : 0,
                                 !canto    ? (int)((topo - 20) * k)
                                 : embaixo ? th - a
                                           : 0,
                                 w, a, 0x10 | 0x40);
            if (!mudo)
                Toque.Tocar(som);
            var rl = System.Diagnostics.Stopwatch.StartNew();
            EventHandler passo = null;
            passo = (s, e) =>
            {
                double t = rl.Elapsed.TotalSeconds;
                if (Ritmo != null)
                    Ritmo.Add(t);
                if (Surgiu != null)
                {
                    var q = Surgiu;
                    Surgiu = null;
                    q();
                }
                if (t < DURA)
                {
                    if (!calmo)
                        Quadro(t);
                    return;
                }
                CompositionTarget.Rendering -= passo;
                janela.Close();
                Proximo();
            };
            CompositionTarget.Rendering += passo;
        }
        public static Feito Exemplo
        {
            get {
                return new Feito { Nome = "Primeira de muitas",
                                   Des = "Veja como as suas conquistas vão aparecer.", Tem = 12, Total = 40,
                                   Quantos = 48 };
            }
        }
        // As cores da torre do jogo ficam prontas antes: na hora do aviso, nada para calcular.
        public static void Preparar(string id)
        {
            try
            {
                if (!string.IsNullOrEmpty(id))
                    TintaDe(Ficha.CapaDe(new Jogo("", "") { Titulo = "", Abrir = "steam://rungameid/" + id }),
                            id);
            }
            catch (Exception)
            {
            }
        }
        // O exemplo e a ultima conquista de verdade da conta; sem nenhuma, uma inventada.
        public static void Provar(string dir, bool platina = false)
        {
            var d = Dispatcher.CurrentDispatcher;
            ThreadPool.QueueUserWorkItem(
                _ =>
                {
                    Feito f = null;
                    BitmapSource im = null;
                    try
                    {
                        f = Trofeus.Ultima(Programa.PastaSteam());
                        if (f != null)
                        {
                            im = Trofeus.Imagem(dir, f.Id, f.Icone);
                            Preparar(f.Id);
                        }
                    }
                    catch (Exception)
                    {
                        f = null;
                    }
                    f = f ?? Exemplo;
                    if (platina)
                    {
                        f = DaPlatina(f);
                        im = null;
                    }
                    var l = LugarAviso.Ler(dir);
                    d.BeginInvoke((Action)(() =>
                                           {
                                               if (!NaTela)
                                                   new AvisoConquista(f, im, 26, true, l).Mostrar();
                                           }));
                });
        }
        // So as imagens dos avisos, sem abrir janela nenhuma.
        public static void Fotos(string dir, string pasta)
        {
            Feito r = null;
            BitmapSource im = null;
            try
            {
                r = Trofeus.Ultima(Programa.PastaSteam());
                if (r != null)
                {
                    im = Trofeus.Imagem(dir, r.Id, r.Icone);
                    Preparar(r.Id);
                }
            }
            catch (Exception)
            {
                r = null;
            }
            var rara = Exemplo;
            rara.Nome = "O último a sair apaga a luz";
            rara.Des = "Termine a história sem perder nenhuma vez, no modo mais difícil.";
            rara.Quantos = 3.1;
            rara.Jogo = "Jogo de exemplo";
            Action<string, AvisoConquista> tira = (n, a) =>
            {
                var t = a.Tela;
                t.Measure(new Size(W, H));
                t.Arrange(new Rect(0, 0, W, H));
                t.UpdateLayout();
                var b = new RenderTargetBitmap((int)W * 2, (int)H * 2, 192, 192, PixelFormats.Pbgra32);
                b.Render(t);
                var e = new PngBitmapEncoder();
                e.Frames.Add(BitmapFrame.Create(b));
                using (var f = File.Create(IOPath.Combine(pasta, n + ".png"))) e.Save(f);
            };
            if (r != null)
            {
                tira("a_real", new AvisoConquista(r, im, 0, false));
                tira("a_canto", new AvisoConquista(r, im, 0, false, "bd"));
                rara.Id = r.Id;
                tira("a_rara", new AvisoConquista(rara, im, 0, false));
            }
            tira("a_simples", new AvisoConquista(Exemplo, null, 0, false));
            tira("a_platina", new AvisoConquista(DaPlatina(rara), null, 0, false));
        }
        public static void NaMesa(string dir, string[] lugares)
        {
            SetProcessDpiAwarenessContext(new IntPtr(-2));
            Mapa.Teste = null;
            Toque.Ler(dir);
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            Feito f = null;
            BitmapSource im = null;
            try
            {
                f = Trofeus.Ultima(Programa.PastaSteam());
                if (f != null)
                {
                    im = Trofeus.Imagem(dir, f.Id, f.Icone);
                    Preparar(f.Id);
                }
            }
            catch (Exception)
            {
                f = null;
            }
            f = f ?? Exemplo;
            foreach (var l in lugares)
                if (LugarAviso.TODOS.Contains(l))
                    new AvisoConquista(f, im, 26, true, l).Mostrar();
            var r = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
            r.Tick += (s, e) =>
            {
                if (!NaTela)
                    app.Shutdown();
            };
            r.Start();
            app.Run();
        }
        public static IEnumerable<string> Testar()
        {
            Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
            var f = Exemplo;
            f.Jogo = "Jogo";
            f.Tem = f.Total;
            var p = DaPlatina(f);
            yield return ok("aviso de conquista: a ultima do jogo vira platina",
                            f.Tudo && TipoDe(p) == 3 && p.Nome == "Jogo" && SomDe(p) == "platina" &&
                                SomDe(new Feito { Quantos = 3 }) == "conquistarara" &&
                                SomDe(new Feito()) == "conquista");
            bool cobre = true, some = true;
            foreach (var l in LugarAviso.TODOS)
            {
                var a = new AvisoConquista(Exemplo, null, 26, false, l);
                for (double t = 0; t <= DURA; t += 0.1)
                {
                    a.Quadro(t);
                    if (a.canto && t > 0.6 && t < DURA - 0.7 &&
                        (a.caixa.Opacity < 1 || Math.Abs(a.anda.Y) > 0.5 || a.larg < 428 || ALT < 107))
                        cobre = false;
                }
                a.Quadro(DURA);
                if (a.canto ? Math.Abs(a.anda.Y) < ALT : a.caixa.Opacity > 0.01)
                    some = false;
            }
            yield return ok("aviso de conquista: no canto cobre tudo o tempo todo e no fim sai inteiro",
                            cobre && some);
        }
    }
}
