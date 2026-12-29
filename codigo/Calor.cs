// As cores do app: cafe, creme e ambar. Escuro quente, como uma sala com o abajur aceso.
using System;
using System.Collections.Generic;
using System.Windows.Media;

static class Calor
{
    public static readonly Color CREME = Color.FromRgb(255, 243, 226), AMBAR = Color.FromRgb(255, 184, 107),
                                 CAFE = Color.FromRgb(19, 12, 10);
    public static readonly SolidColorBrush Creme = Fixo(CREME), Ambar = Fixo(AMBAR);
    // O escolhido: aceso, do creme ao ambar. FOCO e o mesmo tom numa cor so, para o que muda de cor aos
    // poucos.
    public static readonly Color FOCO = Color.FromRgb(255, 219, 174);
    public static readonly Brush Aceso = Luz();
    static Brush Luz()
    {
        var g = new LinearGradientBrush(Color.FromRgb(255, 236, 208), Color.FromRgb(255, 201, 138), 20);
        g.Freeze();
        return g;
    }
    static SolidColorBrush Fixo(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }
    // Cinza vira o tom quente de mesma claridade; 255 e o creme.
    public static Color De(byte a, byte v)
    {
        return v == 255 ? Color.FromArgb(a, CREME.R, CREME.G, CREME.B)
               : v == 0 ? Color.FromArgb(a, 0, 0, 0)
                        : Color.FromArgb(a, v, (byte)(v * 0.93), (byte)(v * 0.85));
    }
    // Um lampejo ambar em volta do que esta escolhido.
    public static System.Windows.Media.Effects.DropShadowEffect Brilho(double raio, double forca)
    {
        var e = new System.Windows.Media.Effects.DropShadowEffect {
            Color = AMBAR, BlurRadius = raio, ShadowDepth = 0, Opacity = forca,
            RenderingBias = System.Windows.Media.Effects.RenderingBias.Performance
        };
        e.Freeze();
        return e;
    }
    static double Lin(byte v)
    {
        double x = v / 255.0;
        return x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4);
    }
    public static double Contraste(Color a, Color b)
    {
        double x = 0.2126 * Lin(a.R) + 0.7152 * Lin(a.G) + 0.0722 * Lin(a.B) + 0.05,
               y = 0.2126 * Lin(b.R) + 0.7152 * Lin(b.G) + 0.0722 * Lin(b.B) + 0.05;
        return Math.Max(x, y) / Math.Min(x, y);
    }
    public static IEnumerable<string> Testar()
    {
        yield return (Contraste(CREME, CAFE) > 12 && Contraste(AMBAR, CAFE) > 8 && De(9, 255).G == 243 &&
                              De(200, 100).R > De(200, 100).B
                          ? "PASSOU  "
                          : "FALHOU  ") +
            "cores: creme e ambar se leem bem no escuro";
    }
}
