// Amigos separados por aplicativo: "Todos" e uma aba para cada um. L1 e R1 trocam.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

class AbaAmigo
{
    public string Nome, Tipo, Alvo;
    public BitmapSource Figura;
    public const int MAX = 7; // Tipo: todos, steam, discord ou app
    public bool Le
    {
        get {
            return Tipo == "todos" || Tipo == "steam";
        }
    } // so a Steam deixa ler a lista de fora
    public string Desenho
    {
        get {
            return Tipo == "todos"     ? "Amigos"
                   : Tipo == "steam"   ? "Steam"
                   : Tipo == "discord" ? "Discord"
                                       : "Janela";
        }
    }
    public static List<AbaAmigo> Montar(bool discord, IEnumerable<Atalho> redes)
    {
        var l = new List<AbaAmigo> { new AbaAmigo { Nome = "Todos", Tipo = "todos" },
                                     new AbaAmigo { Nome = "Steam", Tipo = "steam" } };
        if (discord)
            l.Add(new AbaAmigo { Nome = "Discord", Tipo = "discord" });
        foreach (var x in redes ?? new Atalho[0])
            l.Add(
                new AbaAmigo { Nome = x.Nome, Tipo = "app", Alvo = x.Alvo, Figura = Atalho.Figura(x.Alvo) });
        return l.Take(MAX).ToList();
    }
    public static int Roda(int i, int p, int n)
    {
        return ((i + p) % n + n) % n;
    }
}

partial class Inicio
{
    int abaAm;
    List<AbaAmigo> abasAm = AbaAmigo.Montar(false, null);
    // A aba escolhida mostra o nome; as outras, so o desenho.
    static FrameworkElement FilaDeAbas(List<AbaAmigo> l, int qual, bool sony, double alt, Action<int> ir)
    {
        var p = Lado();
        Action<string, Thickness> tecla = (s, m) =>
        {
            var t = Texto(s, alt * 0.3, FontWeights.SemiBold, Calor.CREME);
            t.Margin = new Thickness(alt * 0.16, alt * 0.05, alt * 0.16, alt * 0.07);
            p.Children.Add(new Border { Child = t, CornerRadius = new CornerRadius(alt * 0.13),
                                        BorderBrush = Branco(0.5), BorderThickness = new Thickness(1.2),
                                        Margin = m, Opacity = 0.75,
                                        VerticalAlignment = VerticalAlignment.Center });
        };
        tecla(sony ? "L1" : "LB", new Thickness(0, 0, alt * 0.24, 0));
        for (int k = 0; k < l.Count; k++)
        {
            int i = k;
            bool s = k == qual;
            var x = l[k];
            var g = Lado();
            g.HorizontalAlignment = HorizontalAlignment.Center;
            g.VerticalAlignment = VerticalAlignment.Center;
            FrameworkElement d;
            if (x.Figura != null)
                d = new Image { Source = x.Figura, Width = alt * 0.5, Height = alt * 0.5 };
            else
            {
                d = Desenho(x.Desenho, alt * 0.5);
                Pintar(d, s ? new SolidColorBrush(CHAO) : Calor.Creme);
            }
            d.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(d);
            if (s)
            {
                var t = Texto(x.Nome, alt * 0.4, FontWeights.SemiBold, CHAO);
                t.Margin = new Thickness(alt * 0.2, 0, 0, alt * 0.05);
                t.VerticalAlignment = VerticalAlignment.Center;
                t.MaxWidth = alt * 3.2;
                t.TextTrimming = TextTrimming.CharacterEllipsis;
                g.Children.Add(t);
            }
            var b = new Border { Height = alt,
                                 MinWidth = alt,
                                 Padding = new Thickness(s ? alt * 0.34 : 0, 0, s ? alt * 0.38 : 0, 0),
                                 CornerRadius = new CornerRadius(alt / 2),
                                 Background = s ? Calor.Aceso : Branco(0.09),
                                 Margin = new Thickness(0, 0, alt * 0.16, 0),
                                 Child = g };
            b.MouseLeftButtonUp += (o, e) =>
            {
                e.Handled = true;
                if (ir != null)
                    ir(i);
            };
            p.Children.Add(b);
        }
        tecla(sony ? "R1" : "RB", new Thickness(alt * 0.08, 0, 0, 0));
        return p;
    }
    // Bolinha com o desenho do aplicativo, no canto da foto: na aba Todos diz de onde e o amigo.
    static void Selo(Grid g, double t)
    {
        var c =
            new Grid { Width = t * 0.42, Height = t * 0.42, HorizontalAlignment = HorizontalAlignment.Left,
                       VerticalAlignment = VerticalAlignment.Bottom,
                       Margin = new Thickness(-t * 0.08, 0, 0, -t * 0.06) };
        c.Children.Add(
            new System.Windows.Shapes.Ellipse { Fill = new SolidColorBrush(Color.FromRgb(37, 26, 23)) });
        var d = Desenho("Steam", t * 0.3);
        Pintar(d, Calor.Creme);
        d.HorizontalAlignment = HorizontalAlignment.Center;
        d.VerticalAlignment = VerticalAlignment.Center;
        c.Children.Add(d);
        g.Children.Add(c);
    }
    void TrocarAbaAm(int i)
    {
        int n = AbaAmigo.Roda(i, 0, abasAm.Count);
        if (n == abaAm)
            return;
        Toque.Tocar("mover");
        abaAm = n;
        VerAmigos(0, 0, true);
    }
    void AbrirAbaAm(AbaAmigo x)
    {
        Fechar();
        daCasa = true;
        if (x.Tipo == "discord")
            AbrirDiscord();
        else
            AbrirPrograma(x.Nome, x.Alvo, null);
    }
    partial class MenuJogo
    {
        int abaGente;
        List<AbaAmigo> abasGente = AbaAmigo.Montar(false, null);
        void TrocarAbaGente(int i)
        {
            int n = AbaAmigo.Roda(i, 0, abasGente.Count);
            if (n == abaGente)
                return;
            Toque.Tocar("mover");
            abaGente = n;
            PorGente(0);
        }
    }
}
