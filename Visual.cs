// Pecas do visual: cartoes, capas, destaque, botoes, menu e medidores.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

interface ComArte { Bitmap Arte { get; } } // quem tem uma imagem atras dos botoes
static class Forma {
  public static GraphicsPath Redondo(RectangleF r, float c) { var p = new GraphicsPath(); c *= 2; p.AddArc(r.X, r.Y, c, c, 180, 90); p.AddArc(r.Right - c, r.Y, c, c, 270, 90); p.AddArc(r.Right - c, r.Bottom - c, c, c, 0, 90); p.AddArc(r.X, r.Bottom - c, c, c, 90, 90); p.CloseFigure(); return p; }
  public static Color Claro(Color c, int n) { return Color.FromArgb(Math.Min(255, c.R + n), Math.Min(255, c.G + n), Math.Min(255, c.B + n)); }
  public static void Fundo(Control c, Graphics g) {
    var a = c.Parent as ComArte; if (a != null && a.Arte != null) g.DrawImage(a.Arte, new Rectangle(-c.Left, -c.Top, a.Arte.Width, a.Arte.Height)); else using (var b = new SolidBrush(c.Parent == null ? Janela.Fundo : c.Parent.BackColor)) g.FillRectangle(b, c.ClientRectangle);
    g.SmoothingMode = SmoothingMode.AntiAlias;
  }
  // Preenche o retangulo inteiro sem esticar a imagem.
  public static void Cobrir(Graphics d, Image i, Rectangle r) {
    double z = Math.Max((double)r.Width / i.Width, (double)r.Height / i.Height); float w = (float)(i.Width * z), h = (float)(i.Height * z); d.InterpolationMode = InterpolationMode.HighQualityBicubic; d.PixelOffsetMode = PixelOffsetMode.HighQuality;
    var velho = d.Clip; d.SetClip(r, CombineMode.Intersect); d.DrawImage(i, r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h); d.Clip = velho;
  }
  public static void Sombra(Graphics d, Rectangle r, Color de, Color ate, float ang) { var m = r; m.Inflate(1, 1); using (var b = new LinearGradientBrush(m, de, ate, ang)) d.FillRectangle(b, r); }
  // Recorta com cantos redondos e lisos sobre a cor do fundo.
  public static void Colar(Graphics d, Bitmap b, Point onde, float canto) { d.SmoothingMode = SmoothingMode.AntiAlias; using (var t = new TextureBrush(b)) using (var p = Redondo(new RectangleF(onde.X, onde.Y, b.Width - 1, b.Height - 1), canto)) { t.TranslateTransform(onde.X, onde.Y); d.FillPath(t, p); } }
  public static Color CorDe(string s) { int h = 0; foreach (var c in s) h = (h * 31 + c) & 0xFFFF; return new[] { Color.FromArgb(44, 84, 150), Color.FromArgb(30, 104, 100), Color.FromArgb(104, 60, 140), Color.FromArgb(140, 72, 44), Color.FromArgb(60, 74, 104) }[h % 5]; }
  public static Label Texto(string t, Rectangle r, Font f, Color c) { return new Label { Text = t, Bounds = r, Font = f, ForeColor = c, BackColor = Color.Transparent, AutoEllipsis = true, UseMnemonic = false }; }
}
class Bot : Button {
  bool em, ap; public Bot() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
  protected override void OnMouseEnter(EventArgs e) { em = true; base.OnMouseEnter(e); Invalidate(); }
  protected override void OnMouseLeave(EventArgs e) { em = ap = false; base.OnMouseLeave(e); Invalidate(); }
  protected override void OnMouseDown(MouseEventArgs e) { ap = true; base.OnMouseDown(e); Invalidate(); }
  protected override void OnMouseUp(MouseEventArgs e) { ap = false; base.OnMouseUp(e); Invalidate(); }
  protected override void OnPaint(PaintEventArgs e) {
    Forma.Fundo(this, e.Graphics); var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
    using (var p = Forma.Redondo(r, 8)) using (var b = new SolidBrush(ap ? Forma.Claro(BackColor, 8) : em ? Forma.Claro(BackColor, 20) : BackColor)) { e.Graphics.FillPath(b, p); if (Focused && ShowFocusCues) using (var c = new Pen(Color.White, 1.5f)) e.Graphics.DrawPath(c, p); }
    TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
  }
}
class Cartao : Panel {
  public Color Ponto, SeloCor; public string Glifo, Letra; public Image Selo; // selo = quadrado com icone, a esquerda
  public Cartao() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); }
  protected override void OnPaintBackground(PaintEventArgs e) {
    var g = e.Graphics; Forma.Fundo(this, g); using (var p = Forma.Redondo(new RectangleF(0, 0, Width - 1, Height - 1), 10)) using (var b = new SolidBrush(BackColor)) g.FillPath(b, p);
    if (!Ponto.IsEmpty) using (var b = new SolidBrush(Ponto)) g.FillEllipse(b, 17, Height / 2 - 5, 10, 10);
    if (Glifo == null && Letra == null && Selo == null) return; var r = new Rectangle(14, Math.Min(14, (Height - 40) / 2), 40, 40);
    using (var p = Forma.Redondo(r, 9)) using (var b = new SolidBrush(SeloCor.IsEmpty ? Janela.Cinza : SeloCor)) g.FillPath(b, p);
    if (Selo != null) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(Selo, r.X + 7, r.Y + 7, 26, 26); }
    else using (var f = Glifo != null ? new Font("Segoe MDL2 Assets", 13) : new Font("Segoe UI Semibold", 14)) TextRenderer.DrawText(g, Glifo ?? Letra, f, r, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
  }
  protected override void Dispose(bool d) { if (d && Selo != null) { Selo.Dispose(); Selo = null; } base.Dispose(d); }
}
// Fundo pronto numa imagem so; os botoes e textos ficam por cima.
abstract class Quadro : Panel, ComArte {
  protected Bitmap arte; protected bool em; public Bitmap Arte { get { return arte; } }
  protected Quadro() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); BackColor = Janela.Fundo; }
  protected virtual Rectangle Moldura { get { return ClientRectangle; } }
  void Passou() { bool a = IsHandleCreated && ClientRectangle.Contains(PointToClient(Cursor.Position)); if (a != em) { em = a; Invalidate(); } }
  protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Passou(); } protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Passou(); }
  protected override void OnControlAdded(ControlEventArgs e) { base.OnControlAdded(e); e.Control.MouseEnter += (s, a) => Passou(); e.Control.MouseLeave += (s, a) => Passou(); }
  protected override void OnPaintBackground(PaintEventArgs e) {
    e.Graphics.DrawImage(arte, new Rectangle(0, 0, arte.Width, arte.Height)); if (!em) return; e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; var m = Moldura;
    using (var p = Forma.Redondo(new RectangleF(m.X + 1, m.Y + 1, m.Width - 3, m.Height - 3), 10)) using (var c = new Pen(Janela.Azul, 2)) e.Graphics.DrawPath(c, p);
  }
  protected override void Dispose(bool d) { if (d && arte != null) { arte.Dispose(); arte = null; } base.Dispose(d); }
}
// Capa em pe, como numa estante; nome e situacao embaixo.
class CartaoJogo : Quadro {
  public const int LARG = 162, CAPA = 243, ALT = 294; protected override Rectangle Moldura { get { return new Rectangle(0, 0, LARG, CAPA); } }
  public readonly Label Estado;
  public CartaoJogo(Jogo g) {
    Size = new Size(LARG, ALT); arte = new Bitmap(LARG, ALT, PixelFormat.Format32bppPArgb);
    using (var c = new Bitmap(LARG, CAPA, PixelFormat.Format32bppPArgb)) { using (var d = Graphics.FromImage(c)) Capa(d, g); using (var d = Graphics.FromImage(arte)) { d.Clear(Janela.Fundo); Forma.Colar(d, c, Point.Empty, 10); } }
    Controls.Add(Forma.Texto(g.Titulo, new Rectangle(0, 249, LARG, 22), new Font("Segoe UI Semibold", 10), Color.White)); Estado = Forma.Texto("", new Rectangle(0, 270, LARG, 20), new Font("Segoe UI", 8.75f), Janela.Claro); Controls.Add(Estado);
  }
  static void Capa(Graphics d, Jogo g) {
    var r = new Rectangle(0, 0, LARG, CAPA); bool feito = false;
    try { var f = Ficha.CapaDe(g); if (f != null) using (var i = Image.FromFile(f)) { Forma.Cobrir(d, i, r); feito = true; }
      if (!feito && (f = Ficha.CapaLarga(g)) != null) using (var i = Image.FromFile(f)) { // so tem arte deitada: ela inteira, sobre ela mesma desfocada
        using (var p = new Bitmap(9, 14)) { using (var q = Graphics.FromImage(p)) Forma.Cobrir(q, i, new Rectangle(0, 0, 9, 14)); Forma.Cobrir(d, p, new Rectangle(-12, -12, LARG + 24, CAPA + 24)); } using (var b = new SolidBrush(Color.FromArgb(90, 8, 10, 16))) d.FillRectangle(b, r);
        int h = Math.Min(130, LARG * i.Height / i.Width); Forma.Cobrir(d, i, new Rectangle(0, 92 - h / 2, LARG, h)); feito = true; }
    } catch (Exception) { } // arte estragada: segue para a cor
    if (!feito) { Forma.Sombra(d, r, Forma.Claro(Forma.CorDe(g.Titulo), 14), Color.FromArgb(18, 22, 34), 65f); var m = new Rectangle(0, 58, LARG, 72);
      try { var exe = g.Onde != null ? g.Onde() : g.Abrir; if (File.Exists(exe)) using (var i = Icon.ExtractAssociatedIcon(exe)) using (var b = i.ToBitmap()) { d.InterpolationMode = InterpolationMode.HighQualityBicubic; d.DrawImage(b, (LARG - 64) / 2, m.Y + 4, 64, 64); feito = true; } } catch (Exception) { }
      if (!feito) using (var f = new FontFamily("Segoe UI")) using (var l = new GraphicsPath()) using (var s = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) { d.SmoothingMode = SmoothingMode.AntiAlias; l.AddString(g.Titulo.Substring(0, 1), f, (int)FontStyle.Bold, 54, m, s); d.FillPath(Brushes.White, l); /* DrawString aqui deixava as letras da janela toda serrilhadas */ } }
    Forma.Sombra(d, new Rectangle(0, CAPA - 80, LARG, 80), Color.FromArgb(0, 8, 10, 16), Color.FromArgb(215, 8, 10, 16), 90f);
  }
}
// O ultimo jogo jogado, grande, no topo da pagina.
class Destaque : Quadro {
  public const int LARG = 866, ALT = 236; public readonly Label Estado;
  public Destaque(Ficha f, string titulo) {
    Size = new Size(LARG, ALT); arte = new Bitmap(LARG, ALT, PixelFormat.Format32bppPArgb); bool logo = false;
    using (var c = new Bitmap(LARG, ALT, PixelFormat.Format32bppPArgb)) {
      using (var d = Graphics.FromImage(c)) { var r = new Rectangle(0, 0, LARG, ALT); using (var i = Image.FromFile(f.Fundo)) Forma.Cobrir(d, i, r); Forma.Sombra(d, new Rectangle(0, 0, 620, ALT), Color.FromArgb(240, 10, 13, 21), Color.FromArgb(0, 10, 13, 21), 0f); Forma.Sombra(d, new Rectangle(0, ALT - 110, LARG, 110), Color.FromArgb(0, 10, 13, 21), Color.FromArgb(150, 10, 13, 21), 90f);
        if (f.Logo != null) try { using (var i = Image.FromFile(f.Logo)) { double z = Math.Min(270.0 / i.Width, 92.0 / i.Height); d.InterpolationMode = InterpolationMode.HighQualityBicubic; d.DrawImage(i, 28f, 26f, (float)(i.Width * z), (float)(i.Height * z)); logo = true; } } catch (Exception) { } }
      using (var d = Graphics.FromImage(arte)) { d.Clear(Janela.Fundo); Forma.Colar(d, c, Point.Empty, 12); } }
    if (!logo) Controls.Add(Forma.Texto(titulo, new Rectangle(24, 48, 480, 48), new Font("Segoe UI Semibold", 24), Color.White));
    Estado = Forma.Texto("", new Rectangle(26, 132, 460, 22), new Font("Segoe UI", 10), Color.FromArgb(222, 227, 238)); Controls.Add(Estado);
  }
}
// Item do menu lateral, com icone do Windows.
class Nav : Button {
  readonly string icone; bool sel, alerta, em; public bool Sel { set { sel = value; Invalidate(); } } public bool Alerta { set { if (alerta != value) { alerta = value; Invalidate(); } } }
  public Nav(string i, string t) { icone = i; Text = t; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); Cursor = Cursors.Hand; Size = new Size(172, 44); }
  protected override void OnMouseEnter(EventArgs e) { em = true; base.OnMouseEnter(e); Invalidate(); } protected override void OnMouseLeave(EventArgs e) { em = false; base.OnMouseLeave(e); Invalidate(); }
  protected override void OnPaint(PaintEventArgs e) {
    Forma.Fundo(this, e.Graphics); if (sel || em) using (var p = Forma.Redondo(new RectangleF(0, 0, Width - 1, Height - 1), 8)) using (var b = new SolidBrush(sel ? Color.FromArgb(31, 38, 57) : Janela.Linha)) { e.Graphics.FillPath(b, p); if (Focused && ShowFocusCues) e.Graphics.DrawPath(Pens.White, p); } var c = sel ? Color.White : Janela.Claro;
    using (var f = new Font("Segoe MDL2 Assets", 13)) TextRenderer.DrawText(e.Graphics, icone, f, new Rectangle(8, 0, 36, Height), sel ? Color.FromArgb(110, 162, 255) : c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(48, 0, Width - 60, Height), c, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    if (alerta) using (var b = new SolidBrush(Color.FromArgb(255, 178, 84))) e.Graphics.FillEllipse(b, Width - 20, Height / 2 - 4, 8, 8);
  }
}
class Chavinha : CheckBox {
  public string Sub; public Chavinha() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); AutoSize = false; AutoCheck = false; Cursor = Cursors.Hand; }
  protected override void OnPaint(PaintEventArgs e) {
    Forma.Fundo(this, e.Graphics); int m = Sub == null ? Height : Height / 2 + 3; TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 0, Width - 50, m), ForeColor, (Sub == null ? TextFormatFlags.VerticalCenter : TextFormatFlags.Bottom) | TextFormatFlags.Left); if (Sub != null) using (var f = new Font("Segoe UI", 9)) TextRenderer.DrawText(e.Graphics, Sub, f, new Rectangle(0, m, Width - 50, Height - m), Janela.Claro, TextFormatFlags.Top | TextFormatFlags.Left);
    var r = new RectangleF(Width - 41, (Height - 22) / 2f, 40, 22); using (var p = Forma.Redondo(r, 10.9f)) using (var b = new SolidBrush(Checked ? Janela.Azul : Janela.Cinza)) { e.Graphics.FillPath(b, p); if (Focused && ShowFocusCues) e.Graphics.DrawPath(Pens.White, p); }
    e.Graphics.FillEllipse(Brushes.White, Checked ? r.Right - 19 : r.X + 3, r.Y + 3, 16, 16);
  }
}
// Barra fina com nome e valor.
class Medidor : Control {
  double parte; string valor = ""; public Medidor(string t) { Text = t; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); SetStyle(ControlStyles.Selectable, false); }
  public void Por(string v, double p) { p = Math.Max(0, Math.Min(1, p)); if (v == valor && Math.Abs(p - parte) < 0.005) return; valor = v; parte = p; AccessibleName = Text + " " + v; Invalidate(); }
  protected override void OnPaint(PaintEventArgs e) {
    Forma.Fundo(this, e.Graphics); TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 0, Width, 20), Janela.Claro, TextFormatFlags.Left | TextFormatFlags.NoPadding); TextRenderer.DrawText(e.Graphics, valor, Font, new Rectangle(0, 0, Width, 20), Color.White, TextFormatFlags.Right | TextFormatFlags.NoPadding);
    using (var p = Forma.Redondo(new RectangleF(0, 23, Width - 1, 5), 2.4f)) using (var b = new SolidBrush(Janela.Cinza)) e.Graphics.FillPath(b, p); float w = (float)((Width - 1) * parte); if (w >= 5) using (var p = Forma.Redondo(new RectangleF(0, 23, w, 5), 2.4f)) using (var b = new SolidBrush(parte > 0.92 ? Color.FromArgb(255, 178, 84) : Janela.Azul)) e.Graphics.FillPath(b, p);
  }
}
