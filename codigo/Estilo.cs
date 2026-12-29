// Estilos da pagina inicial: fileira, gaveta (a arte ocupa a tela e os jogos sobem quando a pessoa pede) e
// biblioteca.
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using IOPath = System.IO.Path;

partial class Inicio
{
    static readonly string[] ESTILOS = { "fileira", "gaveta", "biblioteca" };
    const double BAIXA = 296;
    string estilo = "fileira";
    bool querBib;
    Border bandeja;
    readonly TranslateTransform desceDoca = new TranslateTransform(), descePe = new TranslateTransform(),
                                desceToca = new TranslateTransform(), desceBandeja = new TranslateTransform();
    // De 0 (fechada) a 1 (aberta). Uma mola so move tudo junto, sem salto.
    readonly Mola mGaveta = new Mola { X = 1, Alvo = 1, Escala = 1, Forca = 11 };
    static string ArqEstilo(string dir)
    {
        return IOPath.Combine(Mapa.Teste ?? dir, "estilo_inicio.txt");
    }
    public static string LerEstilo(string dir)
    {
        try
        {
            var s = File.Exists(ArqEstilo(dir)) ? File.ReadAllText(ArqEstilo(dir)).Trim() : "";
            return Array.IndexOf(ESTILOS, s) < 0 ? "fileira" : s;
        }
        catch (IOException)
        {
            return "fileira";
        }
    }
    static string NomeEstilo(string s)
    {
        return s == "gaveta" ? "Gaveta" : s == "biblioteca" ? "Biblioteca" : "Fileira";
    }
    static string NotaEstilo(string s)
    {
        return s == "gaveta"       ? "A arte ocupa a tela e os jogos sobem com o direcional"
               : s == "biblioteca" ? "Abre direto em todos os seus jogos"
                                   : "Os jogos ficam sempre na tela";
    }
    void MontarGaveta()
    {
        estilo = LerEstilo(dir);
        var g = new Grid();
        g.Children.Add(new Rectangle { Width = 64, Height = 5, RadiusX = 2.5, RadiusY = 2.5,
                                       Fill = Branco(0.42), VerticalAlignment = VerticalAlignment.Top,
                                       HorizontalAlignment = HorizontalAlignment.Center,
                                       Margin = new Thickness(0, 14, 0, 0) });
        bandeja = new Border { Width = 1924,
                               Height = 620,
                               CornerRadius = new CornerRadius(38, 38, 0, 0),
                               Background = new SolidColorBrush(Color.FromArgb(178, 28, 18, 16)),
                               BorderBrush = Branco(0.16),
                               BorderThickness = new Thickness(1),
                               Child = g,
                               RenderTransform = desceBandeja,
                               IsHitTestVisible = false,
                               Visibility = Visibility.Collapsed };
        Por(bandeja, -2, 594);
        frente.Children.Add(bandeja);
        mGaveta.Por = v =>
        {
            double f = 1 - v;
            rolagem.Y = desceBandeja.Y = DESCE * f;
            entra.Y = desceToca.Y = BAIXA * f - sobeBloco * v;
            desceDoca.Y = 190 * f;
            descePe.Y = -50 * f;
            telaAtalhos.Opacity = Math.Max(0, Math.Min(1, 1 - 1.6 * f));
        };
        if (estilo == "gaveta")
        {
            andar = 0;
        }
        querBib = estilo == "biblioteca";
        Puxar(true);
    }
    void Puxar(bool ja = false)
    {
        if (bandeja == null)
            return;
        bool g = estilo == "gaveta" && fichas.Count > 0;
        bandeja.Visibility = g ? Visibility.Visible : Visibility.Collapsed;
        Levar(mGaveta, g && (andar == 0 || andar == 3) ? 0 : 1, ja);
    }
    // ---- Jogo sem arte e sem icone bom: a inicial do nome, enorme, na cor dele.
    readonly TextBlock inicial = new TextBlock { FontFamily = Letra,
                                                 FontSize = 760,
                                                 FontWeight = FontWeights.Bold,
                                                 Foreground = Calor.Creme,
                                                 Opacity = 0,
                                                 IsHitTestVisible = false,
                                                 Width = 900,
                                                 TextAlignment = TextAlignment.Center };
    void SemArte(Ficha f, bool sem, bool ja)
    {
        int ms = ja ? 0 : 500;
        bool letra = sem && !f.Nitida;
        if (letra)
            inicial.Text = Inicial(f.G.Titulo);
        Anima(inicial, UIElement.OpacityProperty, letra ? 0.1 : 0, ms);
    }
    static string Inicial(string s)
    {
        foreach (var c in s ?? "")
            if (char.IsLetterOrDigit(c))
                return char.ToUpper(c).ToString();
        return "";
    }
    // Pasta do Windows nao aceita dois-pontos: "Jogo- Parte Dois" volta a ser "Jogo: Parte Dois".
    public static string NomeBonito(string s)
    {
        return s == null ? null
                         : System.Text.RegularExpressions.Regex.Replace(s, @"(?<=\w)[-_] (?=\w)", ": ");
    }
    void PorEstilo(string s)
    {
        try
        {
            File.WriteAllText(ArqEstilo(dir), s);
        }
        catch (IOException)
        {
            return;
        }
        catch (UnauthorizedAccessException)
        {
            return;
        }
        estilo = s;
        andar = s == "gaveta" ? 0 : 1;
        iAcao = 0;
        Andares();
    }
}
