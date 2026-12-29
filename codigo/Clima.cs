// Clima: o fundo da Biblioteca e das Capturas toma as cores do que esta escolhido. A imagem e encolhida e
// borrada uma vez, fora da linha da tela; a placa so a estica.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class Inicio
{
    Canvas clima;
    Image climaA, climaB;
    string climaDe;
    int climaVez;
    readonly Dictionary<string, BitmapSource> climas = new Dictionary<string, BitmapSource>();
    // O mesmo fundo passa de uma montagem para a outra: virar a pagina nao pisca.
    void PorClima()
    {
        if (clima == null)
        {
            clima = new Canvas { Width = 1920, Height = 1080, IsHitTestVisible = false };
            climaA = NovoClima();
            climaB = NovoClima();
            clima.Children.Add(climaA);
            clima.Children.Add(climaB);
            var v =
                Sombra(new Point(0, 0), new Point(0, 1), new[] { 0, 0.5, 1 }, new byte[] { 70, 110, 215 });
            v.Width = 2160;
            v.Height = 1320;
            Por(v, -120, -120);
            clima.Children.Add(v);
        }
        var p = clima.Parent as Panel;
        if (p != null)
            p.Children.Remove(clima);
        telaApps.Children.Add(clima);
    }
    static Image NovoClima()
    {
        var i = new Image { Width = 2160, Height = 1320, Stretch = Stretch.Fill, Opacity = 0 };
        RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality);
        Por(i, -120, -120);
        return i;
    }
    void Clima(string arq)
    {
        if (clima == null || arq == climaDe)
            return;
        climaDe = arq;
        int vez = ++climaVez;
        if (arq == null)
        {
            Anima(climaA, OpacityProperty, 0, 600);
            return;
        }
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                Thread.Sleep(Calmo ? 0 : 90);
                if (vez != climaVez)
                    return;
                BitmapSource b;
                lock (climas) climas.TryGetValue(arq, out b);
                if (b == null)
                {
                    b = Borrado(arq);
                    if (b == null)
                        return;
                    lock (climas)
                    {
                        if (climas.Count > 80)
                            climas.Clear();
                        climas[arq] = b;
                    }
                }
                Dispatcher.BeginInvoke((Action)(() =>
                                                {
                                                    if (vez != climaVez)
                                                        return;
                                                    var x = climaA;
                                                    climaA = climaB;
                                                    climaB = x;
                                                    climaA.BeginAnimation(OpacityProperty, null);
                                                    climaA.Opacity = 0;
                                                    climaA.Source = b;
                                                    clima.Children.Remove(climaA);
                                                    clima.Children.Insert(1, climaA);
                                                    Anima(climaA, OpacityProperty, 0.62, 620);
                                                    Anima(climaB, OpacityProperty, 0, 900);
                                                }));
            });
    }
    // 48 pontos de largura e tres passadas de media: vira so luz e cor.
    static BitmapSource Borrado(string arq)
    {
        try
        {
            var o = Abre(arq, 96);
            if (o == null)
                return null;
            const int W = 48, H = 30;
            var t = new FormatConvertedBitmap(
                new TransformedBitmap(
                    o, new ScaleTransform((double)W / o.PixelWidth, (double)H / o.PixelHeight)),
                PixelFormats.Bgr32, null, 0);
            int w = t.PixelWidth, h = t.PixelHeight;
            var p = new byte[w * h * 4];
            t.CopyPixels(p, w * 4, 0);
            for (int n = 0; n < 3; n++)
            {
                p = Media(p, w, h, 1, 0, 4);
                p = Media(p, w, h, 0, 1, 3);
            }
            var b = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, p, w * 4);
            b.Freeze();
            return b;
        }
        catch (Exception)
        {
            return null;
        }
    }
    internal static byte[] Media(byte[] p, int w, int h, int dx, int dy, int r)
    {
        var s = new byte[p.Length];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                for (int c = 0; c < 3; c++)
                {
                    int soma = 0;
                    for (int k = -r; k <= r; k++)
                    {
                        int a = Math.Max(0, Math.Min(w - 1, x + k * dx)),
                            b = Math.Max(0, Math.Min(h - 1, y + k * dy));
                        soma += p[(b * w + a) * 4 + c];
                    }
                    s[(y * w + x) * 4 + c] = (byte)(soma / (2 * r + 1));
                }
        return s;
    }
    // Jogo sem capa: um tom calmo que e sempre o mesmo para aquele nome.
    static Brush FundoSemCapa(string nome)
    {
        int n = 0;
        foreach (char c in nome)
            n = (n * 31 + c) & 0xffff;
        var t = new[] { Color.FromRgb(38, 52, 84), Color.FromRgb(74, 48, 38), Color.FromRgb(30, 68, 66),
                        Color.FromRgb(64, 42, 72), Color.FromRgb(58, 60, 40) }[n % 5];
        return new LinearGradientBrush(t, Color.FromRgb((byte)(t.R / 2), (byte)(t.G / 2), (byte)(t.B / 2)),
                                       70);
    }
}
