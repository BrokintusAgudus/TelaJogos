// Testador de controle: mostra na hora o que a pessoa aperta, mede os analogicos e acerta a folga do ponteiro
// para o controle dela.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

// A conta, sem nenhuma tela.
class ProvaControle
{
    public class Alav
    {
        public double Folga = -1;
        public readonly bool[] Lados = new bool[8];
        double ax, ay;
        DateTime desde;
        public int Voltas
        {
            get {
                return Lados.Count(x => x);
            }
        }
        public void Passo(double x, double y, DateTime t)
        {
            double f = Math.Sqrt(x * x + y * y);
            if (f > 0.85)
                Lados[((int)Math.Round(Math.Atan2(y, x) / (Math.PI / 4)) + 8) % 8] = true;
            if (desde == DateTime.MinValue || Math.Abs(x - ax) > 0.02 || Math.Abs(y - ay) > 0.02)
            {
                ax = x;
                ay = y;
                desde = t;
                return;
            }
            if (f < 0.4 && (t - desde).TotalSeconds > 0.8)
                Folga = f;
        }
    } // parado de verdade: quanto ele puxa sozinho
    public readonly Alav Esq = new Alav(), Dir = new Alav();
    public double L2, R2;
    public int Vistos;
    public bool Casa, Toque, Sony;
    DateTime sai = DateTime.MinValue;
    bool livre;
    public int Total
    {
        get {
            return Sony ? 18 : 17;
        }
    }
    public int Quantos
    {
        get {
            int n = 0;
            for (int k = 0; k < 16; k++)
                if ((Vistos & 1 << k) != 0)
                    n++;
            return n + (Casa ? 1 : 0) + (Sony && Toque ? 1 : 0);
        }
    }
    public double Saindo; // 0 a 1 enquanto a pessoa segura voltar
    public void Passo(Controle.Cru c, DateTime t)
    {
        if (!c.Tem)
        {
            sai = DateTime.MinValue;
            Saindo = 0;
            return;
        }
        Sony = c.Sony;
        Vistos |= c.Bot;
        Casa |= c.Casa;
        Toque |= c.Toque;
        L2 = Math.Max(L2, c.L2);
        R2 = Math.Max(R2, c.R2);
        Esq.Passo(c.Lx, c.Ly, t);
        Dir.Passo(c.Rx, c.Ry, t);
        bool v = (c.Bot & 2) != 0;
        if (!v)
        {
            livre = true;
            sai = DateTime.MinValue;
            Saindo = 0;
        }
        else if (livre)
        {
            if (sai == DateTime.MinValue)
                sai = t;
            Saindo = Math.Min(1, (t - sai).TotalSeconds / 1.1);
        }
    }
    public double Puxa
    {
        get {
            return Math.Max(Esq.Folga, Dir.Folga);
        }
    }
    public bool Mediu
    {
        get {
            return Esq.Folga >= 0 && Dir.Folga >= 0;
        }
    }
    public static double FolgaPara(double puxa)
    {
        return Math.Round(Math.Max(0.10, Math.Min(0.32, puxa + 0.05)), 2);
    }
    public bool Pronto
    {
        get {
            return Quantos >= Total && Esq.Voltas == 8 && Dir.Voltas == 8 && Mediu && L2 > 0.95 && R2 > 0.95;
        }
    }
}

partial class Inicio
{
    class Peca
    {
        public SolidColorBrush Chapa, Traco, Tinta;
        public bool Aperta, Viu;
        public Func<Controle.Cru, bool> Le;
    }
    class Medida
    {
        public TextBlock V, N;
        public Ellipse Ponto;
        public string S;
        public int K = -1;
    }
    ProvaControle prova;
    readonly List<Peca> pecas = new List<Peca>();
    readonly List<Medida> medidasCtl = new List<Medida>();
    TranslateTransform bolaE, bolaD;
    Rectangle enche2, enche3, encheSai;
    TextBlock falaTeste, nome2, nome3;
    string falaAntes;
    readonly SolidColorBrush escuro = new SolidColorBrush(CHAO);
    bool testeLigado;
    const double TB = 1.22, TX = 740, TY = 330;

    void VerTestador()
    {
        Toque.Tocar("abrir");
        prova = new ProvaControle { Sony = ctl.Sony || !ctl.Ligado };
        modo = "testador";
        opcoes.Clear();
        telaApps.RenderTransform = Transform.Identity;
        MontarTestador();
        Sumir(veu, 260);
        Surgir(telaApps, 380);
        Anima(frente, OpacityProperty, 0, 220);
        Anima(marca, OpacityProperty, 1, 260);
        if (!testeLigado && Mapa.Teste == null)
        {
            testeLigado = true;
            CompositionTarget.Rendering += PassoTeste;
        }
    }
    void SairTestador()
    {
        if (modo != "testador")
            return;
        Toque.Tocar("voltar");
        if (testeLigado)
        {
            testeLigado = false;
            CompositionTarget.Rendering -= PassoTeste;
        }
        if (prova.Mediu)
            Controle.PorFolga(dir, prova.Sony, ProvaControle.FolgaPara(prova.Puxa));
        if (daConfig)
        {
            modo = "";
            VerConfig(cfgQual, cfgLinha);
        }
        else
            SairApps();
    }
    void PassoTeste(object s, EventArgs e)
    {
        if (modo != "testador")
        {
            testeLigado = false;
            CompositionTarget.Rendering -= PassoTeste;
            return;
        }
        var c = ctl.Bruto();
        if (c.Tem)
            mexeu = DateTime.Now;
        prova.Passo(c, DateTime.Now);
        PintarTeste(c);
        if (prova.Saindo >= 1)
            SairTestador();
    }

    Peca Botaozinho(Canvas onde, double x, double y, double w, double h, double raio, UIElement dentro,
                    Func<Controle.Cru, bool> le)
    {
        var p = new Peca { Le = le, Chapa = new SolidColorBrush(Color.FromArgb(16, 255, 243, 226)),
                           Traco = new SolidColorBrush(Color.FromArgb(70, 255, 243, 226)),
                           Tinta = new SolidColorBrush(Color.FromArgb(200, 255, 243, 226)) };
        var b = new Border { Width = w,
                             Height = h,
                             CornerRadius = new CornerRadius(raio),
                             Background = p.Chapa,
                             BorderBrush = p.Traco,
                             BorderThickness = new Thickness(1.6),
                             Child = dentro };
        Por(b, x - w / 2, y - h / 2);
        onde.Children.Add(b);
        var t = dentro as TextBlock;
        if (t != null)
            t.Foreground = p.Tinta;
        var d = dentro as Path;
        if (d != null)
            d.Stroke = p.Tinta;
        pecas.Add(p);
        return p;
    }
    TextBlock Letrinha(string s, double tam)
    {
        var t = Texto(s, tam, FontWeights.SemiBold, Calor.CREME);
        t.HorizontalAlignment = HorizontalAlignment.Center;
        t.VerticalAlignment = VerticalAlignment.Center;
        return t;
    }
    static Path Risco(string d, double tam)
    {
        return new Path { Data = Geometry.Parse(d),
                          StrokeThickness = 2.4,
                          StrokeLineJoin = PenLineJoin.Round,
                          StrokeStartLineCap = PenLineCap.Round,
                          StrokeEndLineCap = PenLineCap.Round,
                          Stretch = Stretch.Uniform,
                          Width = tam,
                          Height = tam,
                          HorizontalAlignment = HorizontalAlignment.Center,
                          VerticalAlignment = VerticalAlignment.Center };
    }

    void MontarTestador()
    {
        bool ps = prova.Sony;
        pecas.Clear();
        medidasCtl.Clear();
        telaApps.Children.Clear();
        telaApps.Children.Add(FundoLargo());
        telaApps.Children.Add(
            new Rectangle { Width = 1920, Height = 1080, IsHitTestVisible = false,
                            Fill = new RadialGradientBrush(Color.FromArgb(70, 214, 150, 84),
                                                           Color.FromArgb(0, 214, 150, 84)) {
                                Center = new Point(0.62, 0.52), GradientOrigin = new Point(0.62, 0.52),
                                RadiusX = 0.42, RadiusY = 0.55
                            } });
        var ti = Texto("Testar o controle", 30, FontWeights.SemiBold, Calor.CREME);
        Por(ti, X0 + 62, 62);
        telaApps.Children.Add(ti);
        var no =
            Texto(!ctl.Ligado ? "Nenhum controle ligado" : ctl.Nome, 26, FontWeights.SemiBold, Calor.CREME);
        Por(no, X0, 186);
        telaApps.Children.Add(no);
        var ba = Texto(!ctl.Ligado                ? "Ligue um controle e ele aparece aqui"
                       : Bateria.Agora.Nivel >= 0 ? "Bateria em " + Bateria.Agora.Texto
                                                  : "Aperte tudo e gire os dois analógicos",
                       19, FontWeights.Normal, CLARO);
        Por(ba, X0, 224);
        telaApps.Children.Add(ba);
        var nomes = new[] { "Botões", "Analógico esquerdo", "Analógico direito", "Gatilhos" };
        double y = 300;
        foreach (var n in nomes)
        {
            var g = new DockPanel { Width = 470, Height = 66 };
            var pt = new Ellipse { Width = 12, Height = 12, VerticalAlignment = VerticalAlignment.Top,
                                   Margin = new Thickness(0, 11, 20, 0), Fill = Branco(0.18) };
            g.Children.Add(pt);
            var col = new StackPanel();
            var a = Texto(n, 23, FontWeights.SemiBold, Calor.CREME);
            col.Children.Add(a);
            var v = Texto(" ", 18, FontWeights.Normal, CLARO);
            col.Children.Add(v);
            g.Children.Add(col);
            Por(g, X0, y);
            telaApps.Children.Add(g);
            medidasCtl.Add(new Medida { V = v, N = a, Ponto = pt });
            y += 84;
        }
        falaAntes = "";
        falaTeste = Texto("", 21, FontWeights.Normal, Calor.CREME);
        falaTeste.Width = 470;
        falaTeste.TextWrapping = TextWrapping.Wrap;
        falaTeste.LineHeight = 30;
        Por(falaTeste, X0, y + 18);
        telaApps.Children.Add(falaTeste);

        // O controle, desenhado numa area de 760 por 470.
        var c = new Canvas { Width = 760, Height = 470, RenderTransform = new ScaleTransform(TB, TB) };
        Por(c, TX, TY);
        telaApps.Children.Add(c);
        // Casco em duas camadas: o corpo e, por cima, um painel central um pouco mais claro.
        c.Children.Add(new Path {
            Data = Geometry.Parse(
                ps ? "M176,34 C214,28 262,40 300,42 L460,42 C498,40 546,28 584,34 C640,42 676,86 698,152 " +
                     "C720,220 742,300 744,362 C746,416 724,450 690,452 C654,454 632,424 610,388 C590,354 " +
                     "566,330 530,326 C500,323 480,330 460,334 L300,334 C280,330 260,323 230,326 C194,330 " +
                     "170,354 150,388 C128,424 106,454 70,452 C36,450 14,416 16,362 C18,300 40,220 62,152 " +
                     "C84,86 120,42 176,34 Z"
                   : "M190,36 C226,24 262,34 296,38 C324,41 436,41 464,38 C498,34 534,24 570,36 C632,56 " +
                     "668,110 692,178 C716,246 736,312 734,368 C732,416 708,444 676,444 C644,444 620,418 " +
                     "594,384 C566,348 540,322 500,318 L260,318 C220,322 194,348 166,384 C140,418 116,444 " +
                     "84,444 C52,444 28,416 26,368 C24,312 44,246 68,178 C92,110 128,56 190,36 Z"),
            Fill = new LinearGradientBrush(Color.FromRgb(52, 36, 30), Color.FromRgb(30, 20, 17), 90),
            Stroke = new SolidColorBrush(Color.FromArgb(64, 255, 243, 226)), StrokeThickness = 1.6
        });
        if (ps)
            c.Children.Add(new Path {
                Data = Geometry.Parse(
                    "M196,44 C206,150 196,214 232,262 C262,302 300,318 380,318 C460,318 498,302 528,262 " +
                    "C564,214 554,150 564,44 C530,46 494,52 460,52 L300,52 C266,52 230,46 196,44 Z"),
                Fill = Branco(0.022), Stroke = Branco(0.05), StrokeThickness = 1.2
            });
        Func<int, Func<Controle.Cru, bool>> bit = k => q => (q.Bot & 1 << k) != 0;
        Action<double, int, bool> gatilho = (x, k, dir2) =>
        {
            var g = new Grid { ClipToBounds = true };
            var r = new Rectangle { VerticalAlignment = VerticalAlignment.Bottom,
                                    Height = 0,
                                    Fill = new SolidColorBrush(Calor.FOCO),
                                    RadiusX = 6,
                                    RadiusY = 6,
                                    Margin = new Thickness(3) };
            g.Children.Add(r);
            if (dir2)
                enche3 = r;
            else
                enche2 = r;
            var nome = Letrinha(k == 6 ? (ps ? "L2" : "LT") : ps ? "R2" : "RT", 17);
            nome.Foreground = Calor.Creme;
            nome.VerticalAlignment = VerticalAlignment.Top;
            nome.Margin = new Thickness(0, 6, 0, 0);
            g.Children.Add(nome);
            if (dir2)
                nome3 = nome;
            else
                nome2 = nome;
            Botaozinho(c, x, -44, 104, 78, 16, g, q => false);
        };
        gatilho(150, 6, false);
        gatilho(610, 7, true);
        Botaozinho(c, 150, 22, 128, 34, 14, Letrinha(ps ? "L1" : "LB", 16), bit(4));
        Botaozinho(c, 610, 22, 128, 34, 14, Letrinha(ps ? "R1" : "RB", 16), bit(5));
        double lx = ps ? 268 : 160, ly = ps ? 248 : 146, dx = ps ? 156 : 272,
               dy = ps ? 150 : 244; // no PlayStation os dois analogicos ficam embaixo
        var seta = new[] { "M0,8 L7,0 L14,8", "M0,0 L7,8 L14,0", "M8,0 L0,7 L8,14", "M0,0 L8,7 L0,14" };
        for (int k = 0; k < 4; k++)
            Botaozinho(c,
                       dx + (k == 2   ? -33
                             : k == 3 ? 33
                                      : 0),
                       dy + (k == 0   ? -33
                             : k == 1 ? 33
                                      : 0),
                       36, 36, 9, Risco(seta[k], 13), bit(12 + k));
        var forma = new[] { "M0,0 L14,14 M14,0 L0,14", "M7,0 A7,7 0 1 1 6.99,0 Z", "M0,0 H14 V14 H0 Z",
                            "M7,0 L15,13 H-1 Z" };
        var letra = new[] { "A", "B", "X", "Y" };
        for (int k = 0; k < 4; k++)
            Botaozinho(c,
                       604 + (k == 1   ? 45
                              : k == 2 ? -45
                                       : 0),
                       148 + (k == 0   ? 45
                              : k == 3 ? -45
                                       : 0),
                       48, 48, 24, ps ? (UIElement)Risco(forma[k], 17) : Letrinha(letra[k], 20), bit(k));
        if (ps)
        {
            {
                var tq = Botaozinho(c, 380, 112, 10, 10, 5, null, q => q.Toque);
                c.Children.RemoveAt(c.Children.Count - 1);
                c.Children.Add(new Path {
                    Data = Geometry.Parse(
                        "M288,58 L472,58 C480,58 485,63 484,71 L472,150 C470,162 463,168 452,168 L308,168 " +
                        "C297,168 290,162 288,150 L276,71 C275,63 280,58 288,58 Z"),
                    Fill = tq.Chapa, Stroke = tq.Traco, StrokeThickness = 1.6
                });
            }
            Botaozinho(c, 254, 84, 16, 34, 8, null, bit(10));
            Botaozinho(c, 506, 84, 16, 34, 8, null, bit(11));
            Botaozinho(c, 380, 246, 40, 40, 20, Letrinha("PS", 13), q => q.Casa);
        }
        else
        {
            Botaozinho(c, 380, 88, 54, 54, 27, Risco("M0,0 C6,4 14,12 18,18 M18,0 C12,4 4,12 0,18", 20),
                       q => q.Casa);
            Botaozinho(c, 318, 152, 32, 32, 16, Risco("M0,0 H9 V9 H0 Z", 11), bit(10));
            Botaozinho(c, 442, 152, 32, 32, 16, Risco("M0,0 H12 M0,5 H12 M0,10 H12", 12), bit(11));
        }
        Func<double, double, int, TranslateTransform> alav = (x, z, k) =>
        {
            var m = new Ellipse { Width = 112, Height = 112, Stroke = Branco(0.22), StrokeThickness = 1.4,
                                  Fill = Branco(0.03) };
            Por(m, x - 56, z - 56);
            c.Children.Add(m);
            var mv = new TranslateTransform();
            var o = new Canvas { RenderTransform = mv };
            Por(o, x, z);
            c.Children.Add(o);
            Botaozinho(o, 0, 0, 66, 66, 33,
                       Letrinha(k == 8 ? (ps ? "L3" : "LS")
                                : ps   ? "R3"
                                       : "RS",
                                15),
                       bit(k));
            return mv;
        };
        bolaE = alav(lx, ly, 8);
        bolaD = alav(ps ? 492 : 488, ps ? 248 : 244, 9);

        var pe = Lado();
        Dica(pe, Tecla.Voltar, "Segure para sair", true);
        var tr = new Grid { Width = 150, Height = 4, Margin = new Thickness(16, 2, 0, 0),
                            VerticalAlignment = VerticalAlignment.Center };
        tr.Children.Add(new Rectangle { RadiusX = 2, RadiusY = 2, Fill = Branco(0.16) });
        encheSai = new Rectangle { RadiusX = 2, RadiusY = 2, Fill = Calor.Creme, Width = 0,
                                   HorizontalAlignment = HorizontalAlignment.Left };
        tr.Children.Add(encheSai);
        pe.Children.Add(tr);
        var gp = new Grid { Width = 1920 - 2 * X0 };
        pe.HorizontalAlignment = HorizontalAlignment.Right;
        gp.Children.Add(pe);
        Por(gp, X0, 996);
        telaApps.Children.Add(gp);
        PintarTeste(new Controle.Cru { Sony = ps });
    }
    void PintarTeste(Controle.Cru c)
    {
        foreach (var p in pecas)
        {
            bool a = c.Tem && p.Le(c);
            if (a == p.Aperta && (!a || p.Viu))
                continue;
            p.Aperta = a;
            p.Viu |= a;
            p.Chapa.Color = a ? Calor.FOCO : Color.FromArgb((byte)(p.Viu ? 44 : 16), 255, 243, 226);
            p.Traco.Color = a ? Calor.FOCO : Color.FromArgb((byte)(p.Viu ? 190 : 70), 255, 243, 226);
            p.Tinta.Color = a ? CHAO : Color.FromArgb((byte)(p.Viu ? 255 : 170), 255, 243, 226);
        }
        bolaE.X = c.Lx * 27;
        bolaE.Y = c.Ly * 27;
        bolaD.X = c.Rx * 27;
        bolaD.Y = c.Ry * 27;
        enche2.Height = 70 * c.L2;
        enche3.Height = 70 * c.R2;
        nome2.Foreground = c.L2 > 0.72 ? escuro : (Brush)Calor.Creme;
        nome3.Foreground = c.R2 > 0.72 ? escuro : (Brush)Calor.Creme;
        encheSai.Width = 150 * prova.Saindo;
        if (medidasCtl.Count < 4)
            return;
        Action<int, string, int> por = (k, s, nota) =>
        {
            var m = medidasCtl[k];
            if (m.S != s)
                m.V.Text = m.S = s;
            if (m.K == nota)
                return;
            m.K = nota;
            m.Ponto.Fill = nota == 0   ? Branco(0.18)
                           : nota == 1 ? (Brush)Calor.Creme
                                       : new SolidColorBrush(AVISO);
        };
        por(0, prova.Quantos + " de " + prova.Total, prova.Quantos >= prova.Total ? 1 : 0);
        Action<int, ProvaControle.Alav> al = (k, a) =>
        {
            bool ruim = a.Folga > 0.14, roda = a.Voltas == 8;
            por(k,
                a.Folga < 0 ? "Solte para medir o centro"
                : ruim      ? "Puxa " + (int)Math.Round(a.Folga * 100) + "% sozinho"
                : !roda     ? "Centro certo. Agora gire até a borda"
                            : "Centro certo, chega em todos os lados",
                ruim                   ? 2
                : a.Folga >= 0 && roda ? 1
                                       : 0);
        };
        al(1, prova.Esq);
        al(2, prova.Dir);
        por(3,
            "Esquerdo " + (int)Math.Round(prova.L2 * 100) + "%, direito " + (int)Math.Round(prova.R2 * 100) +
                "%",
            prova.L2 > 0.95 && prova.R2 > 0.95 ? 1 : 0);
        var f = prova.Puxa > 0.14 ? "O analógico pode estar gasto ou sujo. Ao sair, o ponteiro do " +
                                    "TelaJogos passa a ignorar esse tanto."
                : prova.Pronto ? "Tudo certo com este controle."
                               : "";
        if (falaAntes != f)
            falaTeste.Text = falaAntes = f;
    }

    static IEnumerable<string> TestarTestador()
    {
        Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var p = new ProvaControle();
        var t = new DateTime(2026, 1, 1);
        Func<double, double, int, Controle.Cru> c = (x, y, b) =>
            new Controle.Cru { Tem = true, Sony = true, Lx = x, Ly = y, Rx = x, Ry = y, Bot = b };
        for (int i = 0; i < 20; i++)
            p.Passo(c(0.2, 0, 0), t = t.AddMilliseconds(60));
        bool puxa = p.Mediu && Math.Abs(p.Puxa - 0.2) < 0.001 && ProvaControle.FolgaPara(p.Puxa) == 0.25 &&
                    ProvaControle.FolgaPara(0.01) == 0.10 && ProvaControle.FolgaPara(0.9) == 0.32;
        for (int k = 0; k < 8; k++)
            p.Passo(c(Math.Cos(k * Math.PI / 4), Math.Sin(k * Math.PI / 4), 1 << k),
                    t = t.AddMilliseconds(60));
        yield return ok("testador: mede o centro, a volta inteira e os botoes",
                        puxa && p.Esq.Voltas == 8 && p.Quantos == 8 && !p.Pronto);
        p = new ProvaControle();
        p.Passo(c(0, 0, 2), t);
        p.Passo(c(0, 0, 2), t.AddSeconds(3));
        bool preso = p.Saindo == 0;
        p.Passo(c(0, 0, 0), t.AddSeconds(4));
        p.Passo(c(0, 0, 2), t.AddSeconds(5));
        p.Passo(c(0, 0, 2), t.AddSeconds(5.3));
        bool toque = p.Saindo > 0 && p.Saindo < 1;
        p.Passo(c(0, 0, 2), t.AddSeconds(6.2));
        yield return ok("testador: so sai segurando voltar", preso && toque && p.Saindo >= 1);
    }
}
