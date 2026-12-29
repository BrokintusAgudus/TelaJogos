﻿﻿ // Pecas do visual: cartoes, capas, destaque, botoes, menu e medidores.
    using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

interface ComArte
{
    Bitmap Arte { get; }
} // quem tem uma imagem atras dos botoes
static class Forma
{
    public static GraphicsPath Redondo(RectangleF r, float c)
    {
        var p = new GraphicsPath();
        c *= 2;
        p.AddArc(r.X, r.Y, c, c, 180, 90);
        p.AddArc(r.Right - c, r.Y, c, c, 270, 90);
        p.AddArc(r.Right - c, r.Bottom - c, c, c, 0, 90);
        p.AddArc(r.X, r.Bottom - c, c, c, 90, 90);
        p.CloseFigure();
        return p;
    }
    public static Color Claro(Color c, int n)
    {
        return Color.FromArgb(Math.Min(255, c.R + n), Math.Min(255, c.G + n), Math.Min(255, c.B + n));
    }
    public static void Fundo(Control c, Graphics g)
    {
        var a = c.Parent as ComArte;
        if (a != null && a.Arte != null)
            g.DrawImage(a.Arte, new Rectangle(-c.Left, -c.Top, a.Arte.Width, a.Arte.Height));
        else
            using (var b = new SolidBrush(c.Parent == null ? Janela.Fundo : c.Parent.BackColor))
                g.FillRectangle(b, c.ClientRectangle);
        g.SmoothingMode = SmoothingMode.AntiAlias;
    }
    // Preenche o retangulo inteiro sem esticar a imagem.
    public static void Cobrir(Graphics d, Image i, Rectangle r)
    {
        double z = Math.Max((double)r.Width / i.Width, (double)r.Height / i.Height);
        float w = (float)(i.Width * z), h = (float)(i.Height * z);
        d.InterpolationMode = InterpolationMode.HighQualityBicubic;
        d.PixelOffsetMode = PixelOffsetMode.HighQuality;
        var velho = d.Clip;
        d.SetClip(r, CombineMode.Intersect);
        d.DrawImage(i, r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h);
        d.Clip = velho;
    }
    // Igual, mas escolhendo que parte da imagem fica a vista (0 a 1).
    public static void Cobrir(Graphics d, Image i, Rectangle r, float px, float py)
    {
        double z = Math.Max((double)r.Width / i.Width, (double)r.Height / i.Height);
        float w = (float)(i.Width * z), h = (float)(i.Height * z);
        d.InterpolationMode = InterpolationMode.HighQualityBicubic;
        d.PixelOffsetMode = PixelOffsetMode.HighQuality;
        d.DrawImage(i, r.X + (r.Width - w) * px, r.Y + (r.Height - h) * py, w, h);
    }
    public static Panel Fio(int x, int y, int w)
    {
        return new Panel { Bounds = new Rectangle(x, y, w, 1), BackColor = Janela.Fio };
    }
    public static Label Secao(string s, int x, int y)
    {
        return Texto(Idioma.T(s).ToUpper(new CultureInfo("pt-BR")), new Rectangle(x, y, 600, 20),
                     new Font("Segoe UI Semibold", 9), Color.FromArgb(151, 136, 121));
    }
    public static void Sombra(Graphics d, Rectangle r, Color de, Color ate, float ang)
    {
        var m = r;
        m.Inflate(1, 1);
        using (var b = new LinearGradientBrush(m, de, ate, ang)) d.FillRectangle(b, r);
    }
    // Recorta com cantos redondos e lisos sobre a cor do fundo.
    public static void Colar(Graphics d, Bitmap b, Point onde, float canto)
    {
        d.SmoothingMode = SmoothingMode.AntiAlias;
        using (var t = new TextureBrush(b)) using (
            var p = Redondo(new RectangleF(onde.X, onde.Y, b.Width - 1, b.Height - 1), canto))
        {
            t.TranslateTransform(onde.X, onde.Y);
            d.FillPath(t, p);
        }
    }
    public static Color CorDe(string s)
    {
        int h = 0;
        foreach (var c in s)
            h = (h * 31 + c) & 0xFFFF;
        return new[] { Color.FromArgb(44, 84, 150), Color.FromArgb(30, 104, 100),
                       Color.FromArgb(104, 60, 140), Color.FromArgb(140, 72, 44),
                       Color.FromArgb(60, 74, 104) }[h % 5];
    }
    static double Lin(int v)
    {
        double x = v / 255.0;
        return x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4);
    }
    public static double ContrasteComBranco(Color c)
    {
        return 1.05 / (0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B) + 0.05);
    }
    static Color DeHsl(double h, double s, double l)
    {
        double c = (1 - Math.Abs(2 * l - 1)) * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = l - c / 2;
        int k = (int)(h / 60) % 6;
        double r = k == 0 || k == 5   ? c
                   : k == 1 || k == 4 ? x
                                      : 0,
               g = k == 1 || k == 2   ? c
                   : k == 0 || k == 3 ? x
                                      : 0,
               b = k == 3 || k == 4   ? c
                   : k == 2 || k == 5 ? x
                                      : 0;
        return Color.FromArgb((int)((r + m) * 255), (int)((g + m) * 255), (int)((b + m) * 255));
    }
    // A cor mais viva da imagem, escurecida ate a letra branca ficar facil de ler.
    public static Color CorDaArte(Image i)
    {
        var peso = new double[24];
        double total = 0;
        using (var p = new Bitmap(64, 24))
        {
            using (var d = Graphics.FromImage(p)) Cobrir(d, i, new Rectangle(0, 0, 64, 24));
            for (int y = 0; y < 24; y++)
                for (int x = 0; x < 64; x++)
                {
                    var c = p.GetPixel(x, y);
                    int mx = Math.Max(c.R, Math.Max(c.G, c.B)), mn = Math.Min(c.R, Math.Min(c.G, c.B));
                    double viva = (mx - mn) / 255.0;
                    if (viva < 0.16)
                        continue;
                    peso[(int)(c.GetHue() / 15) % 24] += viva * viva;
                    total += viva * viva;
                }
        }
        if (total < 8)
            return Janela.Base;
        int m = 0;
        for (int k = 1; k < 24; k++)
            if (peso[k] > peso[m])
                m = k;
        double luz = 0.5;
        Color r;
        do
        {
            r = DeHsl(m * 15 + 7.5, 0.68, luz);
            luz -= 0.01;
        } while (ContrasteComBranco(r) < 4.6 && luz > 0.1);
        return r;
    }
    public static Color Brilho(Color c)
    {
        double l = 0.58;
        Color r;
        do
        {
            r = DeHsl(c.GetHue(), 0.75, l);
            l += 0.01;
        } while (ContrasteComBranco(r) > 3.6 && l < 0.8);
        return r;
    } // para tracos sobre o preto
    // Logo escuro sumiria no fundo escuro: nesse caso sai todo branco.
    public static bool Escuro(Image i)
    {
        double soma = 0, n = 0;
        using (var p = new Bitmap(48, 24))
        {
            using (var d = Graphics.FromImage(p))
            {
                d.InterpolationMode = InterpolationMode.HighQualityBicubic;
                d.DrawImage(i, 0, 0, 48, 24);
            }
            for (int y = 0; y < 24; y++)
                for (int x = 0; x < 48; x++)
                {
                    var c = p.GetPixel(x, y);
                    soma += (0.3 * c.R + 0.59 * c.G + 0.11 * c.B) * c.A;
                    n += c.A;
                }
        }
        return n > 0 && soma / n < 95;
    }
    public static void Logo(Graphics d, Image i, Rectangle r)
    {
        using (var a = new ImageAttributes())
        {
            if (Escuro(i))
                a.SetColorMatrix(
                    new ColorMatrix(new[] { new float[] { 0, 0, 0, 0, 0 }, new float[] { 0, 0, 0, 0, 0 },
                                            new float[] { 0, 0, 0, 0, 0 }, new float[] { 0, 0, 0, 1, 0 },
                                            new float[] { 1, 1, 1, 0, 1 } }));
            d.DrawImage(i, r, 0, 0, i.Width, i.Height, GraphicsUnit.Pixel, a);
        }
    }
    public static bool TestarCor()
    {
        foreach (var c in new[] { Color.Yellow, Color.Red, Color.Blue, Color.Lime, Color.Magenta, Color.Gray,
                                  Color.Orange })
            using (var b = new Bitmap(64, 24))
            {
                using (var g = Graphics.FromImage(b)) g.Clear(c);
                var a = CorDaArte(b);
                if (ContrasteComBranco(a) < 4.5 || c == Color.Gray && a != Janela.Base ||
                    21 / ContrasteComBranco(Brilho(a)) < 4.5)
                    return false;
            }
        return true;
    }
    public static Label Texto(string t, Rectangle r, Font f, Color c)
    {
        return new Label { Text = t,
                           Bounds = r,
                           Font = f,
                           ForeColor = c,
                           BackColor = Color.Transparent,
                           AutoEllipsis = true,
                           UseMnemonic = false };
    }
}
// Icones em traco, na grade de 24. R = caixa, L = linha, C = circulo, A = arco, P = forma cheia.
static class Traco
{
    static readonly Dictionary<string, string> D = new Dictionary<string, string> {
        { "jogos", "R3.5 3.5 7 7 1.5;R13.5 3.5 7 7 1.5;R3.5 13.5 7 7 1.5;R13.5 13.5 7 7 1.5" },
        { "pc", "R5.5 5.5 13 13 2.2;R9.5 9.5 5 5 0.8;L9 2.8 9 5.5;L15 2.8 15 5.5;L9 18.5 9 21.2;L15 18.5 " +
                "15 21.2;L2.8 9 5.5 9;L2.8 15 5.5 15;L18.5 9 21.2 9;L18.5 15 21.2 15" },
        { "baixar", "L12 4.5 12 15.5;L7.8 11.3 12 15.5 16.2 11.3;L4.5 18.5 19.5 18.5" },
        { "ajustes", "L4.5 7 7 7;L11 7 19.5 7;C9 7 2;L4.5 12 13.5 12;L17.5 12 19.5 12;C15.5 12 2;L4.5 17 " +
                     "8.5 17;L12.5 17 19.5 17;C10.5 17 2" },
        { "console", "R3 5 18 12 2;L8.5 20 15.5 20" },
        { "buscar", "C11 11 6.8;L16.2 16.2 20 20" },
        { "jogar", "P7.5 5.5 18.5 12 7.5 18.5" },
        { "rapida", "R3.5 5 17 11.5 1.8;L9 19.5 15 19.5" },
        { "grande", "R2.5 4.5 19 13 2;L7.5 20 16.5 20" },
        { "desfazer", "L6.5 9.5 14.5 9.5;A10 9.5 9 9 270 180;L14.5 18.5 9.5 18.5;L9.5 6.5 6.5 9.5 9.5 12.5" },
        { "certo", "L5.5 12.5 10 17 18.5 7.5" },
        { "espaco", "R3.5 6 17 12 2;L7 14.5 12 14.5;L16.5 14.5 17 14.5" },
        { "fps", "A4 5.5 16 16 160 220;L12 13.5 15.5 9.5" },
        { "verificar", "L3.5 12 8 12 10.5 6 14 18 16 12 20.5 12" },
        { "torrent",
          "L6 3.5 14 3.5 18.5 8 18.5 20.5 5.5 20.5 5.5 3.5 6 3.5;L12 10 12 16;L9.6 13.8 12 16.2 14.4 13.8" },
        { "mais", "L12 5 12 19;L5 12 19 12" },
        { "sair", "A5.5 6 13 13 -50 280;L12 3.5 12 11.5" }
    };
    public static void Desenhar(Graphics g, string nome, float x, float y, float tam, Color cor)
    {
        var velho = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TranslateTransform(x, y);
        g.ScaleTransform(tam / 24f, tam / 24f);
        using (var p = new Pen(cor, 1.75f) {
            StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round
        }) using (var b = new SolidBrush(cor)) foreach (var s in D[nome].Split(';'))
        {
            var n = Array.ConvertAll(s.Substring(1).Split(' '),
                                     v => float.Parse(v, CultureInfo.InvariantCulture));
            if (s[0] == 'R')
                using (var q = Forma.Redondo(new RectangleF(n[0], n[1], n[2], n[3]), n[4])) g.DrawPath(p, q);
            else if (s[0] == 'C')
                g.DrawEllipse(p, n[0] - n[2], n[1] - n[2], n[2] * 2, n[2] * 2);
            else if (s[0] == 'A')
                g.DrawArc(p, n[0], n[1], n[2], n[3], n[4], n[5]);
            else
            {
                var l = new PointF[n.Length / 2];
                for (int i = 0; i < l.Length; i++)
                    l[i] = new PointF(n[i * 2], n[i * 2 + 1]);
                if (s[0] == 'P')
                    g.FillPolygon(b, l);
                else
                    g.DrawLines(p, l);
            }
        }
        g.Restore(velho);
    }
    // A marca: quatro barras de alturas diferentes (creme com a mais alta em ambar, igual ao icone).
    public static void Marca(Graphics g, float x, float y, float tam)
    {
        var velho = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(x, y);
        g.ScaleTransform(tam / 120f, tam / 120f);
        var rs = new[] { new RectangleF(6, 62, 18, 52), new RectangleF(35, 34, 18, 80),
                         new RectangleF(64, 10, 18, 104), new RectangleF(93, 46, 18, 68) };
        using (var creme = new SolidBrush(Color.FromArgb(255, 243, 226))) using (
            var ambar = new SolidBrush(Color.FromArgb(
                255, 178, 84))) for (int i = 0; i < rs.Length; i++) using (var p = Forma.Redondo(rs[i], 3))
            g.FillPath(i == 2 ? ambar : creme, p);
        g.Restore(velho);
    }
}
class Marca : Control
{
    public Marca()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer,
                 true);
        SetStyle(ControlStyles.Selectable, false);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Forma.Fundo(this, e.Graphics);
        Traco.Marca(e.Graphics, 0, 0, Width);
    }
}
// Botao: branco com letra escura quando e a acao principal; Leve = sem caixa ate passar o mouse; Sel = lado
// escolhido de um seletor.
class Bot : Button
{
    bool em, ap, leve, sel;
    string icone;
    public string Icone
    {
        set {
            icone = value;
            Invalidate();
        }
    }
    public bool Leve
    {
        set {
            leve = value;
            Invalidate();
        }
    }
    public bool Sel
    {
        set {
            if (sel != value)
            {
                sel = value;
                Invalidate();
            }
        }
    }
    public Bot()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer,
                 true);
    }
    protected override void OnMouseEnter(EventArgs e)
    {
        em = true;
        base.OnMouseEnter(e);
        Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e)
    {
        em = ap = false;
        base.OnMouseLeave(e);
        Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        ap = true;
        base.OnMouseDown(e);
        Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        ap = false;
        base.OnMouseUp(e);
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Forma.Fundo(this, g);
        bool branco = !leve && BackColor.R > 180, luz = em && Enabled;
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        var fundo = leve     ? Color.FromArgb(sel   ? 44
                                              : luz ? 26
                                                    : 0,
                                              255, 255, 255)
                    : branco ? (ap    ? Color.FromArgb(219, 205, 187)
                                : luz ? Color.FromArgb(241, 227, 209)
                                      : BackColor)
                    : ap     ? Forma.Claro(BackColor, 6)
                    : luz    ? Forma.Claro(BackColor, 16)
                             : BackColor;
        using (var p = Forma.Redondo(r, Math.Min(8, Height / 4f))) using (var b = new SolidBrush(fundo))
        {
            g.FillPath(b, p);
            if (!leve && !branco)
                using (var c = new Pen(luz ? Color.FromArgb(98, 83, 68) : Color.FromArgb(74, 54, 48)))
                    g.DrawPath(c, p);
            if (Focused && ShowFocusCues)
                using (var c = new Pen(branco ? Janela.Fundo : Color.FromArgb(255, 243, 226), 1.5f)) using (
                    var q = Forma.Redondo(new RectangleF(3, 3, Width - 7, Height - 7), 5)) g.DrawPath(c, q);
        }
        var cor = branco     ? Janela.Fundo
                  : !Enabled ? Color.FromArgb(133, 118, 103)
                  : leve     ? (sel || luz ? Color.FromArgb(255, 243, 226) : Color.FromArgb(189, 175, 157))
                             : ForeColor;
        var f = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix;
        if (icone == null)
        {
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, cor, f | TextFormatFlags.HorizontalCenter);
            return;
        }
        int w = Math.Min(Width - 44,
                         TextRenderer.MeasureText(g, Text, Font, Size, TextFormatFlags.NoPadding).Width),
            x = (Width - w - 24) / 2;
        Traco.Desenhar(g, icone, x, (Height - 16) / 2f, 16, cor);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(x + 24, 0, w + 4, Height), cor,
                              f | TextFormatFlags.Left | TextFormatFlags.NoPadding);
    }
}
class Cartao : Panel
{
    public Color Ponto, SeloCor;
    public string Glifo, Letra, Sinal;
    public Image Selo; // selo = quadrado com icone, a esquerda
    public Cartao()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw,
                 true);
    }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        Forma.Fundo(this, g);
        using (var p = Forma.Redondo(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 8)) using (
            var b = new SolidBrush(BackColor))
        {
            g.FillPath(b, p);
            if (Parent == null || BackColor != Parent.BackColor)
                using (var c = new Pen(Janela.Fio)) g.DrawPath(c, p);
        }
        if (!Ponto.IsEmpty)
            using (var b = new SolidBrush(Ponto)) g.FillEllipse(b, 3, 17, 8, 8);
        if (Sinal != null)
            Traco.Desenhar(g, Sinal, 0, 8, 17, Janela.Claro);
        if (Glifo == null && Letra == null && Selo == null)
            return;
        var r = new Rectangle(14, Math.Min(14, (Height - 40) / 2), 40, 40);
        using (var p = Forma.Redondo(r, 9)) using (
            var b = new SolidBrush(SeloCor.IsEmpty ? Janela.Cinza : SeloCor)) g.FillPath(b, p);
        if (Selo != null)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(Selo, r.X + 7, r.Y + 7, 26, 26);
        }
        else if (Glifo != null)
            Traco.Desenhar(g, Glifo, r.X + 10, r.Y + 10, 20, Color.FromArgb(255, 243, 226));
        else
            using (var f = new Font("Segoe UI Semibold", 13))
                TextRenderer.DrawText(g, Letra, f, r, Color.FromArgb(255, 243, 226),
                                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                          TextFormatFlags.NoPadding);
    }
    protected override void Dispose(bool d)
    {
        if (d && Selo != null)
        {
            Selo.Dispose();
            Selo = null;
        }
        base.Dispose(d);
    }
}
// Fundo pronto numa imagem so; os botoes e textos ficam por cima.
abstract class Quadro : Panel, ComArte
{
    protected Bitmap arte;
    protected bool em;
    public virtual Bitmap Arte
    {
        get {
            return arte;
        }
    }
    protected Quadro()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer,
                 true);
        BackColor = Janela.Fundo;
    }
    protected virtual Rectangle Moldura
    {
        get {
            return ClientRectangle;
        }
    }
    void Passou()
    {
        bool a = IsHandleCreated && ClientRectangle.Contains(PointToClient(Cursor.Position));
        if (a != em)
        {
            em = a;
            Invalidate();
        }
    }
    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        Passou();
    }
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        Passou();
    }
    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        e.Control.MouseEnter += (s, a) => Passou();
        e.Control.MouseLeave += (s, a) => Passou();
    }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.DrawImage(arte, new Rectangle(0, 0, arte.Width, arte.Height));
        if (!em)
            return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var m = Moldura;
        using (var p = Forma.Redondo(new RectangleF(m.X + 1, m.Y + 1, m.Width - 3, m.Height - 3), 10)) using (
            var c = new Pen(Janela.Acento, 2)) e.Graphics.DrawPath(c, p);
    }
    protected override void Dispose(bool d)
    {
        if (d && arte != null)
        {
            arte.Dispose();
            arte = null;
        }
        base.Dispose(d);
    }
}
// Capa em pe. Clique, Enter ou espaco escolhe; dois cliques abrem. M = folga para o contorno afastado.
class CartaoJogo : Quadro
{
    public const int M = 6, LC = 160, LARG = LC + 2 * M, CAPA = 240, ALT = 292, ALTB = 336;
    public readonly Label Estado;
    public event Action Escolheu, Abriu;
    bool marcado;
    public bool Marcado
    {
        set {
            if (marcado != value)
            {
                marcado = value;
                Invalidate();
            }
        }
    }
    // A capa so nasce quando vai aparecer: com centenas de jogos, abrir o app nao le todas de uma vez.
    readonly Jogo jogo;
    public bool TemArte
    {
        get {
            return arte != null;
        }
    }
    public static Action Pintou;
    public override Bitmap Arte
    {
        get {
            Fazer();
            return arte;
        }
    }
    public void Fazer()
    {
        if (arte != null || IsDisposed)
            return;
        var g = jogo;
        arte = new Bitmap(LARG, Height, PixelFormat.Format32bppPArgb);
        using (var c = new Bitmap(LC, CAPA, PixelFormat.Format32bppPArgb))
        {
            using (var d = Graphics.FromImage(c)) Capa(d, g);
            using (var d = Graphics.FromImage(arte))
            {
                d.Clear(Janela.Fundo);
                Forma.Colar(d, c, new Point(M, M), 6);
                using (var p = Forma.Redondo(new RectangleF(M + 0.5f, M + 0.5f, LC - 2, CAPA - 2), 6)) using (
                    var l = new Pen(Color.FromArgb(26, 255, 243, 226))) d.DrawPath(l, p);
            }
        }
    }
    public CartaoJogo(Jogo g, bool baixa = false)
    {
        jogo = g;
        Size = new Size(LARG, baixa ? ALTB : ALT);
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
        AccessibleName = g.Titulo;
        AccessibleRole = AccessibleRole.ListItem;
        Controls.Add(Forma.Texto(g.Titulo, new Rectangle(M - 3, M + CAPA + 8, LC + 6, 20),
                                 new Font("Segoe UI Semibold", 9.75f), Color.FromArgb(233, 219, 201)));
        Estado = Forma.Texto("", new Rectangle(M - 3, M + CAPA + 27, LC + 6, 18), new Font("Segoe UI", 9),
                             Color.FromArgb(161, 147, 129));
        Controls.Add(Estado);
        foreach (var c in new Control[] { this, Controls[0], Estado })
        {
            c.Click += (s, e) =>
            {
                if (Escolheu != null)
                {
                    Escolheu();
                    Focus();
                }
            };
            c.DoubleClick += (s, e) =>
            {
                if (Abriu != null)
                    Abriu();
            };
        }
        ParentChanged += (s, e) =>
        {
            if (Escolheu != null)
                Cursor = Cursors.Hand;
            else
                TabStop = false;
        };
    }
    public void Clicar()
    {
        OnClick(EventArgs.Empty);
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if ((e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) && Escolheu != null)
        {
            e.Handled = true;
            Escolheu();
        }
    }
    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }
    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (arte == null)
        {
            Fazer();
            if (Pintou != null)
                Pintou();
        }
        var g = e.Graphics;
        g.DrawImage(arte, new Rectangle(0, 0, arte.Width, arte.Height));
        if (!marcado && !em && !Focused)
            return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var p = Forma.Redondo(new RectangleF(1, 1, LARG - 3, CAPA + 2 * M - 3), 10)) using (
            var c = new Pen(marcado ? Color.FromArgb(255, 243, 226)
                                    : Color.FromArgb(Focused ? 170 : 70, 255, 255, 255),
                            2)) g.DrawPath(c, p);
    }
    static void Capa(Graphics d, Jogo g)
    {
        var r = new Rectangle(0, 0, LC, CAPA);
        bool feito = false;
        try
        {
            var f = Ficha.CapaDe(g);
            if (f != null)
                using (var i = Image.FromFile(f))
                {
                    Forma.Cobrir(d, i, r);
                    feito = true;
                }
            if (!feito && (f = Ficha.CapaLarga(g)) != null)
                using (var i = Image.FromFile(f))
                { // so tem arte deitada: ela inteira, sobre ela mesma desfocada
                    using (var p = new Bitmap(9, 14))
                    {
                        using (var q = Graphics.FromImage(p)) Forma.Cobrir(q, i, new Rectangle(0, 0, 9, 14));
                        Forma.Cobrir(d, p, new Rectangle(-12, -12, LC + 24, CAPA + 24));
                    }
                    using (var b = new SolidBrush(Color.FromArgb(90, 21, 13, 11))) d.FillRectangle(b, r);
                    int h = Math.Min(130, LC * i.Height / i.Width);
                    Forma.Cobrir(d, i, new Rectangle(0, 92 - h / 2, LC, h));
                    feito = true;
                }
        }
        catch (Exception)
        {
        } // arte estragada: segue para a cor
        if (!feito)
        {
            Forma.Sombra(d, r, Color.FromArgb(57, 41, 36), Color.FromArgb(31, 21, 18), 65f);
            var m = new Rectangle(0, 58, LC, 72);
            try
            {
                var exe = g.Onde != null ? g.Onde() : g.Abrir;
                if (File.Exists(exe))
                    using (var i = Icon.ExtractAssociatedIcon(exe)) using (var b = i.ToBitmap())
                    {
                        d.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        d.DrawImage(b, (LC - 64) / 2, m.Y + 4, 64, 64);
                        feito = true;
                    }
            }
            catch (Exception)
            {
            }
            if (!feito)
                using (var f = new FontFamily("Segoe UI")) using (var l = new GraphicsPath()) using (
                    var s = new StringFormat { Alignment = StringAlignment.Center,
                                               LineAlignment = StringAlignment.Center })
                {
                    d.SmoothingMode = SmoothingMode.AntiAlias;
                    l.AddString(g.Titulo.Substring(0, 1), f, (int)FontStyle.Bold, 54, m, s);
                    d.FillPath(Brushes.White,
                               l); /* DrawString aqui deixava as letras da janela toda serrilhadas */
                }
        }
    }
}
// Destaque: a arte do jogo escolhido num quadro de cantos redondos, com o logo e os botoes dele.
class Palco : Quadro
{
    public const int LARG = 872, ALT = 300;
    readonly Label nome, extra;
    public readonly Label Estado;
    public Palco()
    {
        arte = new Bitmap(LARG, ALT, PixelFormat.Format32bppPArgb);
        Size = arte.Size;
        Visible = false;
        nome = Forma.Texto("", new Rectangle(28, 106, 700, 60), new Font("Segoe UI Semibold", 26),
                           Color.FromArgb(255, 243, 226));
        Estado = Forma.Texto("", new Rectangle(30, 176, 700, 22), new Font("Segoe UI Semibold", 10.5f),
                             Color.FromArgb(255, 243, 226));
        extra = Forma.Texto("", new Rectangle(30, 198, 700, 20), new Font("Segoe UI", 9.75f),
                            Color.FromArgb(225, 211, 193));
        Controls.AddRange(new Control[] { nome, Estado, extra });
    }
    // Leva a arte para a cor do fundo, da esquerda para a direita e de cima para baixo. Ponto a ponto, numa
    // passada so.
    static void Escurecer(Bitmap b)
    {
        var t = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadWrite,
                           PixelFormat.Format24bppRgb);
        var m = new byte[t.Stride * b.Height];
        System.Runtime.InteropServices.Marshal.Copy(t.Scan0, m, 0, m.Length);
        var fundo = new[] { (int)Janela.Fundo.B, Janela.Fundo.G, Janela.Fundo.R };
        for (int y = 0; y < b.Height; y++)
        {
            double v = y < 80 ? 1 : 1 - 0.84 * (y - 80) / (b.Height - 80);
            for (int x = 0; x < b.Width; x++)
            {
                double h = x < 384 ? 0.1 + 0.34 * x / 384 : 0.44 + 0.52 * (x - 384) / (b.Width - 384),
                       k = v * h;
                int i = y * t.Stride + x * 3;
                for (int c = 0; c < 3; c++)
                    m[i + c] = (byte)(m[i + c] * k + fundo[c] * (1 - k) + 0.5);
            }
        }
        System.Runtime.InteropServices.Marshal.Copy(m, 0, t.Scan0, m.Length);
        b.UnlockBits(t);
    }
    public void Vazio()
    {
        Visible = false;
    }
    public void Mostrar(Ficha f, Jogo g)
    {
        var b = new Bitmap(LARG, ALT, PixelFormat.Format24bppRgb);
        var r = new Rectangle(0, 0, LARG, ALT);
        bool logo = false, feito = false;
        using (var d = Graphics.FromImage(b))
        {
            d.Clear(Janela.Fundo);
            try
            {
                if (f != null && f.Fundo != null)
                    using (var i = Image.FromFile(f.Fundo))
                    {
                        Forma.Cobrir(d, i, r, 0.68f, 0.24f);
                        feito = true;
                    }
                else
                {
                    var c = Ficha.CapaLarga(g);
                    if (c != null)
                        using (var i = Image.FromFile(c)) using (var p = new Bitmap(22, 9))
                        {
                            using (var q = Graphics.FromImage(p))
                                Forma.Cobrir(q, i, new Rectangle(0, 0, 22, 9));
                            Forma.Cobrir(d, p, new Rectangle(-30, -30, LARG + 60, ALT + 60));
                            feito = true;
                        }
                } // so tem arte pequena: vira um fundo desfocado
            }
            catch (Exception)
            {
            }
            if (!feito)
                Forma.Sombra(d, r, Color.FromArgb(36, 25, 22), Color.FromArgb(65, 47, 42), 20f);
        }
        Escurecer(b);
        using (var d = Graphics.FromImage(b))
        {
            if (f != null && f.Logo != null)
                try
                {
                    using (var i = Image.FromFile(f.Logo))
                    {
                        double z = Math.Min(360.0 / i.Width, 92.0 / i.Height);
                        float h = (float)(i.Height * z);
                        d.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        Forma.Logo(d, i, new Rectangle(32, (int)(164 - h), (int)(i.Width * z), (int)h));
                        logo = true;
                    }
                }
                catch (Exception)
                {
                }
        }
        var final = new Bitmap(LARG, ALT, PixelFormat.Format32bppPArgb);
        using (var d = Graphics.FromImage(final))
        {
            d.Clear(Janela.Fundo);
            Forma.Colar(d, b, Point.Empty, 12);
            using (var p = Forma.Redondo(new RectangleF(0.5f, 0.5f, LARG - 2, ALT - 2), 12)) using (
                var l = new Pen(Color.FromArgb(24, 255, 243, 226))) d.DrawPath(l, p);
        }
        b.Dispose();
        var v = arte;
        arte = final;
        if (v != null)
            v.Dispose();
        nome.Text = g.Titulo;
        nome.Visible = !logo;
        extra.Text = f == null ? "" : f.Ultima.Replace("   •   ", "  ·  ");
        extra.Visible = extra.Text != "";
        Visible = true;
        Invalidate(true);
    }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.DrawImage(arte, new Rectangle(0, 0, arte.Width, arte.Height));
    }
}
// Aba de texto com um traco embaixo.
class Aba : Button
{
    bool sel, em;
    public bool Sel
    {
        set {
            sel = value;
            Invalidate();
        }
    }
    public Aba(string t)
    {
        Text = t;
        sel = t == "Seus jogos";
        Font = new Font("Segoe UI Semibold", 12);
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer,
                 true);
    }
    protected override void OnMouseEnter(EventArgs e)
    {
        em = true;
        base.OnMouseEnter(e);
        Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e)
    {
        em = false;
        base.OnMouseLeave(e);
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Forma.Fundo(this, e.Graphics);
        var t = TextRenderer.MeasureText(e.Graphics, Text, Font, Size, TextFormatFlags.NoPadding);
        TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 0, Width, Height - 6),
                              sel || em ? Color.FromArgb(255, 243, 226) : Color.FromArgb(153, 138, 123),
                              TextFormatFlags.VerticalCenter | TextFormatFlags.Left |
                                  TextFormatFlags.NoPadding);
        if (sel)
            using (var b = new SolidBrush(Janela.Realce))
                e.Graphics.FillRectangle(b, 1, Height - 4, t.Width - 2, 2);
        if (Focused && ShowFocusCues)
            e.Graphics.DrawRectangle(Pens.White, 0, 0, Width - 1, Height - 1);
    }
}
// Item do menu lateral: icone, nome e, se houver, quantos pontos pedem atencao.
class Nav : Button
{
    readonly string icone;
    string conta = "";
    bool sel, em;
    public bool Sel
    {
        set {
            sel = value;
            Invalidate();
        }
    }
    public string Conta
    {
        set {
            if (conta != value)
            {
                conta = value;
                AccessibleName = Text + (value == "" ? "" : ", " + value + " para olhar");
                Invalidate();
            }
        }
    }
    public Nav(string i, string t)
    {
        icone = i;
        Text = t;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer,
                 true);
        Cursor = Cursors.Hand;
        Size = new Size(204, 42);
    }
    protected override void OnMouseEnter(EventArgs e)
    {
        em = true;
        base.OnMouseEnter(e);
        Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e)
    {
        em = false;
        base.OnMouseLeave(e);
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Forma.Fundo(this, g);
        var c = sel || em ? Color.FromArgb(255, 243, 226) : Janela.Claro;
        var fl = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
        using (var p = Forma.Redondo(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 8))
        {
            if (sel || em)
                using (var b = new SolidBrush(Color.FromArgb(sel ? 28 : 19, 255, 255, 255))) g.FillPath(b, p);
            if (Focused && ShowFocusCues)
                g.DrawPath(Pens.White, p);
        }
        if (sel)
            using (var p = Forma.Redondo(new RectangleF(0, 10, 3, 22), 1.4f)) g.FillPath(Brushes.White, p);
        Traco.Desenhar(g, icone, 12, 11, 20, c);
        using (var f = new Font(sel ? "Segoe UI Semibold" : "Segoe UI", 10.5f))
            TextRenderer.DrawText(g, Text, f, new Rectangle(44, 0, 120, Height), c, fl);
        if (conta != "")
            using (var f = new Font("Segoe UI Semibold", 9)) TextRenderer.DrawText(
                g, conta, f, new Rectangle(160, 0, 32, Height),
                sel ? Color.FromArgb(255, 243, 226) : Janela.Claro, fl | TextFormatFlags.Right);
    }
}
class Chavinha : CheckBox
{
    public string Sub;
    public Chavinha()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer,
                 true);
        AutoSize = false;
        AutoCheck = false;
        Cursor = Cursors.Hand;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Forma.Fundo(this, e.Graphics);
        int m = Sub == null ? Height : Height / 2 + 1;
        TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 0, Width - 50, m), ForeColor,
                              (Sub == null ? TextFormatFlags.VerticalCenter : TextFormatFlags.Bottom) |
                                  TextFormatFlags.Left);
        if (Sub != null)
            using (var f = new Font("Segoe UI", 9.75f))
                TextRenderer.DrawText(e.Graphics, Sub, f, new Rectangle(0, m, Width - 50, Height - m),
                                      Janela.Claro, TextFormatFlags.Top | TextFormatFlags.Left);
        var r = new RectangleF(Width - 45, (Height - 24) / 2f, 42, 24);
        using (var p = Forma.Redondo(r, 11.9f)) using (
            var b = new SolidBrush(Checked ? Color.FromArgb(255, 243, 226) : Color.FromArgb(72, 52, 46)))
            e.Graphics.FillPath(b, p);
        if (Focused && ShowFocusCues)
        {
            r.Inflate(2.5f, 2.5f);
            using (var p = Forma.Redondo(r, 14)) e.Graphics.DrawPath(Pens.White, p);
            r.Inflate(-2.5f, -2.5f);
        }
        using (var b = new SolidBrush(Checked ? Janela.Fundo : Color.FromArgb(255, 243, 226)))
            e.Graphics.FillEllipse(b, Checked ? r.Right - 21 : r.X + 3, r.Y + 3, 18, 18);
    }
}
// Barra fina com nome e valor.
class Medidor : Control
{
    double parte;
    string valor = "";
    public Medidor(string t)
    {
        Text = t;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer,
                 true);
        SetStyle(ControlStyles.Selectable, false);
    }
    public void Por(string v, double p)
    {
        p = Math.Max(0, Math.Min(1, p));
        if (v == valor && Math.Abs(p - parte) < 0.005)
            return;
        valor = v;
        parte = p;
        AccessibleName = Text + " " + v;
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        Forma.Fundo(this, e.Graphics);
        TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 0, Width, 20), Janela.Claro,
                              TextFormatFlags.Left | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(e.Graphics, valor, Font, new Rectangle(0, 0, Width, 20),
                              Color.FromArgb(255, 243, 226),
                              TextFormatFlags.Right | TextFormatFlags.NoPadding);
        using (var p = Forma.Redondo(new RectangleF(0, 23, Width - 1, 5), 2.4f)) using (
            var b = new SolidBrush(Janela.Cinza)) e.Graphics.FillPath(b, p);
        float w = (float)((Width - 1) * parte);
        if (w >= 5)
            using (var p = Forma.Redondo(new RectangleF(0, 23, w, 5), 2.4f)) using (
                var b = new SolidBrush(parte > 0.92 ? Color.FromArgb(255, 178, 84) : Janela.Realce))
                e.Graphics.FillPath(b, p);
    }
}
// Menu escuro nas cores do app (bandeja do Windows, Energia, Downloads e Idioma), sem o branco padrao do
// Windows.
class MenuEscuro : ContextMenuStrip
{
    static readonly Color FUNDO = Color.FromArgb(30, 19, 16), BORDA = Color.FromArgb(72, 50, 42),
                          FOCO = Color.FromArgb(54, 36, 30), CREME = Color.FromArgb(255, 243, 226),
                          APAGADO = Color.FromArgb(138, 121, 107), AMBAR = Color.FromArgb(255, 178, 84);
    class Cores : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground
        {
            get {
                return FUNDO;
            }
        }
        public override Color MenuBorder
        {
            get {
                return BORDA;
            }
        }
        public override Color MenuItemBorder
        {
            get {
                return Color.Transparent;
            }
        }
        public override Color MenuItemSelected
        {
            get {
                return FOCO;
            }
        }
        public override Color ImageMarginGradientBegin
        {
            get {
                return FUNDO;
            }
        }
        public override Color ImageMarginGradientMiddle
        {
            get {
                return FUNDO;
            }
        }
        public override Color ImageMarginGradientEnd
        {
            get {
                return FUNDO;
            }
        }
        public override Color SeparatorDark
        {
            get {
                return Color.FromArgb(58, 41, 35);
            }
        }
        public override Color SeparatorLight
        {
            get {
                return Color.Transparent;
            }
        }
    }
    class Pinta : ToolStripProfessionalRenderer
    {
        public Pinta() : base(new Cores())
        {
            RoundedEdges = false;
        }
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled)
                return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(5, 2, e.Item.Width - 10, e.Item.Height - 4);
            using (var p = Forma.Redondo(r, 6)) using (var b = new SolidBrush(FOCO))
                e.Graphics.FillPath(b, p);
        }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? CREME : APAGADO;
            base.OnRenderItemText(e);
        }
        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = e.Item.Enabled ? CREME : APAGADO;
            base.OnRenderArrow(e);
        }
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var r = e.ImageRectangle;
            using (var pen = new Pen(AMBAR, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round,
                                                  LineJoin = LineJoin.Round })
                e.Graphics.DrawLines(pen, new[] { new PointF(r.X + 4, r.Y + r.Height * 0.52f),
                                                  new PointF(r.X + r.Width * 0.44f, r.Y + r.Height * 0.74f),
                                                  new PointF(r.X + r.Width - 3, r.Y + r.Height * 0.28f) });
        }
        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using (var p = new Pen(Color.FromArgb(60, 42, 36)))
                e.Graphics.DrawLine(p, 12, e.Item.Height / 2, e.Item.Width - 12, e.Item.Height / 2);
        }
    }
    static readonly Pinta R = new Pinta();
    public MenuEscuro()
    {
        Renderer = R;
        BackColor = FUNDO;
        ForeColor = CREME;
        Font = new Font("Segoe UI", 9.5f);
        Padding = new Padding(0, 4, 0, 4);
        ShowImageMargin = true;
    }
    protected override void OnItemAdded(ToolStripItemEventArgs e)
    {
        base.OnItemAdded(e);
        var m = e.Item as ToolStripMenuItem;
        if (m != null)
        {
            m.ForeColor = CREME;
            m.Padding = new Padding(2, 3, 8, 3);
            var d = m.DropDown as ToolStripDropDownMenu;
            if (d != null)
            {
                d.Renderer = R;
                d.BackColor = FUNDO;
                d.ForeColor = CREME;
                d.Font = Font;
                d.Padding = Padding;
            }
        }
    }
}
