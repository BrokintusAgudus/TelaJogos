// Apoio ao projeto: a pagina do Ko-fi. Nunca aparece sozinha, nada no app depende disso e o pagamento
// acontece todo na pagina.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

static class Apoio
{
    public const string PAGINA = "https://ko-fi.com/bronkitusagudus";
    // O codigo que o celular le, pronto: uma linha de pontos por numero. Mudou a pagina, precisa fazer outro.
    const string PONTOS =
        "1FC93F7F/10440C41/175E535D/17531A5D/175EEF5D/1054F541/1FD5557F/18A300/17C86A7C/1D9E33F1/157900C0/" +
        "105563A/A4D098C/3A2E3F1/16D8F07C/1F8A82E2/16D3780C/192013D5/17623DA4/11967362/1B763BF7/1ED51F/" +
        "1FC3E75C/105FB110/175969F6/1753960F/175ABBFE/1048F16A/1FD47A44";
    public static bool[][] Codigo()
    {
        var l = PONTOS.Split('/').Select(x => int.Parse(x, NumberStyles.HexNumber)).ToArray();
        return l
            .Select(
                v => Enumerable.Range(0, l.Length).Select(i => (v >> (l.Length - 1 - i) & 1) == 1).ToArray())
            .ToArray();
    }
    public static void Abrir()
    {
        try
        {
            Process.Start(new ProcessStartInfo(PAGINA) { UseShellExecute = true });
        }
        catch (Exception)
        {
        }
    }
    // Escuro no claro e com margem de 4 pontos, como as cameras esperam.
    public static FrameworkElement Desenho(double lado)
    {
        var c = Codigo();
        int n = c.Length + 8;
        double p = Math.Floor(lado / n);
        var g = new GeometryGroup { FillRule = FillRule.Nonzero };
        for (int y = 0; y < c.Length; y++)
            for (int x = 0; x < c.Length; x++)
            {
                if (!c[y][x])
                    continue;
                int f = x;
                while (f < c.Length && c[y][f])
                    f++;
                g.Children.Add(new RectangleGeometry(new Rect((x + 4) * p, (y + 4) * p, (f - x) * p, p)));
                x = f;
            }
        g.Freeze();
        var d =
            new System.Windows.Shapes.Path { Data = g, Fill = new SolidColorBrush(Color.FromRgb(24, 15, 13)),
                                             Width = n *p, Height = n *p };
        RenderOptions.SetEdgeMode(d, EdgeMode.Aliased);
        return new Border { Width = n * p,
                            Height = n * p,
                            CornerRadius = new CornerRadius(16),
                            Background = new SolidColorBrush(Color.FromRgb(255, 250, 242)),
                            HorizontalAlignment = HorizontalAlignment.Left,
                            Child = d };
    }
    public static IEnumerable<string> Testar()
    {
        var c = Codigo();
        Func<int, int, bool> canto = (y, x) =>
            c[y][x] && c[y][x + 6] && c[y + 6][x] && !c[y + 1][x + 1] && c[y + 3][x + 3];
        int n = c.Length;
        yield return (n == 29 && c.All(l => l.Length == n) && canto(0, 0) && canto(0, n - 7) &&
                              canto(n - 7, 0) && PAGINA.StartsWith("https://ko-fi.com/")
                          ? "PASSOU  "
                          : "FALHOU  ") +
            "apoio: o codigo do celular esta inteiro e a pagina e a do Ko-fi";
    }
}

partial class Inicio
{
    void VerApoio()
    {
        Toque.Tocar("abrir");
        Painel("apoio", "Apoiar o projeto",
               "O TelaJogos é de graça e continua assim. Se ele ajudou você, dá para retribuir pelo Ko-fi. " +
               "Aponte a câmera do celular:");
        var q = Apoio.Desenho(330);
        q.Margin = new Thickness(0, 0, 0, 14);
        painel.Children.Add(q);
        var e = Texto(Apoio.PAGINA.Substring(8), 21, FontWeights.Normal, CLARO);
        e.Margin = new Thickness(2, 0, 0, 26);
        painel.Children.Add(e);
        Por("Abrir nesta tela",
            () =>
            {
                if (Mapa.Teste == null)
                    AbrirSite(Apoio.PAGINA);
            },
            "Navegador", "No navegador, com o controle");
        PeDoPainel();
        Marcar();
    }
}
