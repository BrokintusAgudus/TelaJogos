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
  static double Lin(int v) { double x = v / 255.0; return x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); }
  public static double ContrasteComBranco(Color c) { return 1.05 / (0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B) + 0.05); }
  static Color DeHsl(double h, double s, double l) { double c = (1 - Math.Abs(2 * l - 1)) * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = l - c / 2; int k = (int)(h / 60) % 6; double r = k == 0 || k == 5 ? c : k == 1 || k == 4 ? x : 0, g = k == 1 || k == 2 ? c : k == 0 || k == 3 ? x : 0, b = k == 3 || k == 4 ? c : k == 2 || k == 5 ? x : 0; return Color.FromArgb((int)((r + m) * 255), (int)((g + m) * 255), (int)((b + m) * 255)); }
  // A cor mais viva da imagem, escurecida ate a letra branca ficar facil de ler.
  public static Color CorDaArte(Image i) {
    var peso = new double[24]; double total = 0; using (var p = new Bitmap(64, 24)) { using (var d = Graphics.FromImage(p)) Cobrir(d, i, new Rectangle(0, 0, 64, 24)); for (int y = 0; y < 24; y++) for (int x = 0; x < 64; x++) { var c = p.GetPixel(x, y); int mx = Math.Max(c.R, Math.Max(c.G, c.B)), mn = Math.Min(c.R, Math.Min(c.G, c.B)); double viva = (mx - mn) / 255.0; if (viva < 0.16) continue; peso[(int)(c.GetHue() / 15) % 24] += viva * viva; total += viva * viva; } }
    if (total < 8) return Janela.Base; int m = 0; for (int k = 1; k < 24; k++) if (peso[k] > peso[m]) m = k; double luz = 0.5; Color r; do { r = DeHsl(m * 15 + 7.5, 0.68, luz); luz -= 0.01; } while (ContrasteComBranco(r) < 4.6 && luz > 0.1); return r;
  }
  public static Color Brilho(Color c) { double l = 0.58; Color r; do { r = DeHsl(c.GetHue(), 0.75, l); l += 0.01; } while (ContrasteComBranco(r) > 3.6 && l < 0.8); return r; } // para tracos sobre o preto
  // Logo escuro sumiria no fundo escuro: nesse caso sai todo branco.
  public static bool Escuro(Image i) { double soma = 0, n = 0; using (var p = new Bitmap(48, 24)) { using (var d = Graphics.FromImage(p)) { d.InterpolationMode = InterpolationMode.HighQualityBicubic; d.DrawImage(i, 0, 0, 48, 24); } for (int y = 0; y < 24; y++) for (int x = 0; x < 48; x++) { var c = p.GetPixel(x, y); soma += (0.3 * c.R + 0.59 * c.G + 0.11 * c.B) * c.A; n += c.A; } } return n > 0 && soma / n < 95; }
  public static void Logo(Graphics d, Image i, Rectangle r) { using (var a = new ImageAttributes()) { if (Escuro(i)) a.SetColorMatrix(new ColorMatrix(new[] { new float[] { 0, 0, 0, 0, 0 }, new float[] { 0, 0, 0, 0, 0 }, new float[] { 0, 0, 0, 0, 0 }, new float[] { 0, 0, 0, 1, 0 }, new float[] { 1, 1, 1, 0, 1 } })); d.DrawImage(i, r, 0, 0, i.Width, i.Height, GraphicsUnit.Pixel, a); } }
  public static bool TestarCor() { foreach (var c in new[] { Color.Yellow, Color.Red, Color.Blue, Color.Lime, Color.Magenta, Color.Gray, Color.Orange }) using (var b = new Bitmap(64, 24)) { using (var g = Graphics.FromImage(b)) g.Clear(c); var a = CorDaArte(b); if (ContrasteComBranco(a) < 4.5 || c == Color.Gray && a != Janela.Base || 21 / ContrasteComBranco(Brilho(a)) < 4.5) return false; } return true; }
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
    using (var p = Forma.Redondo(r, 4)) using (var b = new SolidBrush(ap ? Forma.Claro(BackColor, 8) : em ? Forma.Claro(BackColor, 18) : BackColor)) { e.Graphics.FillPath(b, p); if (Focused && ShowFocusCues) using (var c = new Pen(Color.White, 1.5f)) e.Graphics.DrawPath(c, p); }
    TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
  }
}
class Cartao : Panel {
  public Color Ponto, SeloCor; public string Glifo, Letra; public Image Selo; // selo = quadrado com icone, a esquerda
  public Cartao() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); }
  protected override void OnPaintBackground(PaintEventArgs e) {
    var g = e.Graphics; Forma.Fundo(this, g); using (var p = Forma.Redondo(new RectangleF(0, 0, Width - 1, Height - 1), 6)) using (var b = new SolidBrush(BackColor)) g.FillPath(b, p);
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
    using (var p = Forma.Redondo(new RectangleF(m.X + 1, m.Y + 1, m.Width - 3, m.Height - 3), 10)) using (var c = new Pen(Janela.Acento, 2)) e.Graphics.DrawPath(c, p);
  }
  protected override void Dispose(bool d) { if (d && arte != null) { arte.Dispose(); arte = null; } base.Dispose(d); }
}
// Capa em pe. Clique, Enter ou espaco escolhe; dois cliques abrem.
class CartaoJogo : Quadro {
  public const int LARG = 158, CAPA = 237, ALT = 288; public readonly Label Estado; public event Action Escolheu, Abriu; bool marcado; public bool Marcado { set { if (marcado != value) { marcado = value; Invalidate(); } } }
  public CartaoJogo(Jogo g) {
    Size = new Size(LARG, ALT); arte = new Bitmap(LARG, ALT, PixelFormat.Format32bppPArgb); SetStyle(ControlStyles.Selectable, true); TabStop = true; AccessibleName = g.Titulo; AccessibleRole = AccessibleRole.ListItem;
    using (var c = new Bitmap(LARG, CAPA, PixelFormat.Format32bppPArgb)) { using (var d = Graphics.FromImage(c)) Capa(d, g); using (var d = Graphics.FromImage(arte)) { d.Clear(Janela.Fundo); Forma.Colar(d, c, Point.Empty, 6); } }
    Controls.Add(Forma.Texto(g.Titulo, new Rectangle(0, 243, LARG, 22), new Font("Segoe UI Semibold", 10), Color.White)); Estado = Forma.Texto("", new Rectangle(0, 264, LARG, 20), new Font("Segoe UI", 8.75f), Janela.Claro); Controls.Add(Estado);
    foreach (var c in new Control[] { this, Controls[0], Estado }) { c.Click += (s, e) => { if (Escolheu != null) { Escolheu(); Focus(); } }; c.DoubleClick += (s, e) => { if (Abriu != null) Abriu(); }; }
    ParentChanged += (s, e) => { if (Escolheu != null) Cursor = Cursors.Hand; else TabStop = false; };
  }
  public void Clicar() { OnClick(EventArgs.Empty); }
  protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if ((e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) && Escolheu != null) { e.Handled = true; Escolheu(); } }
  protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); } protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
  protected override void OnPaintBackground(PaintEventArgs e) {
    var g = e.Graphics; g.DrawImage(arte, new Rectangle(0, 0, arte.Width, arte.Height)); if (!marcado && !em && !Focused) return; g.SmoothingMode = SmoothingMode.AntiAlias; bool f = marcado || Focused;
    using (var p = Forma.Redondo(new RectangleF(1.5f, 1.5f, LARG - 4, CAPA - 4), 5)) using (var c = new Pen(marcado ? Janela.Realce : f ? Color.White : Color.FromArgb(150, 255, 255, 255), f ? 3 : 2)) g.DrawPath(c, p);
  }
  static void Capa(Graphics d, Jogo g) {
    var r = new Rectangle(0, 0, LARG, CAPA); bool feito = false;
    try { var f = Ficha.CapaDe(g); if (f != null) using (var i = Image.FromFile(f)) { Forma.Cobrir(d, i, r); feito = true; }
      if (!feito && (f = Ficha.CapaLarga(g)) != null) using (var i = Image.FromFile(f)) { // so tem arte deitada: ela inteira, sobre ela mesma desfocada
        using (var p = new Bitmap(9, 14)) { using (var q = Graphics.FromImage(p)) Forma.Cobrir(q, i, new Rectangle(0, 0, 9, 14)); Forma.Cobrir(d, p, new Rectangle(-12, -12, LARG + 24, CAPA + 24)); } using (var b = new SolidBrush(Color.FromArgb(90, 10, 10, 10))) d.FillRectangle(b, r);
        int h = Math.Min(130, LARG * i.Height / i.Width); Forma.Cobrir(d, i, new Rectangle(0, 92 - h / 2, LARG, h)); feito = true; }
    } catch (Exception) { } // arte estragada: segue para a cor
    if (!feito) { Forma.Sombra(d, r, Forma.Claro(Forma.CorDe(g.Titulo), 14), Color.FromArgb(20, 20, 20), 65f); var m = new Rectangle(0, 58, LARG, 72);
      try { var exe = g.Onde != null ? g.Onde() : g.Abrir; if (File.Exists(exe)) using (var i = Icon.ExtractAssociatedIcon(exe)) using (var b = i.ToBitmap()) { d.InterpolationMode = InterpolationMode.HighQualityBicubic; d.DrawImage(b, (LARG - 64) / 2, m.Y + 4, 64, 64); feito = true; } } catch (Exception) { }
      if (!feito) using (var f = new FontFamily("Segoe UI")) using (var l = new GraphicsPath()) using (var s = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) { d.SmoothingMode = SmoothingMode.AntiAlias; l.AddString(g.Titulo.Substring(0, 1), f, (int)FontStyle.Bold, 54, m, s); d.FillPath(Brushes.White, l); /* DrawString aqui deixava as letras da janela toda serrilhadas */ } }
    Forma.Sombra(d, new Rectangle(0, CAPA - 80, LARG, 80), Color.FromArgb(0, 10, 10, 10), Color.FromArgb(215, 10, 10, 10), 90f);
  }
}
// Topo da pagina: a arte do jogo escolhido de ponta a ponta, sumindo no fundo.
class Palco : Quadro {
  public const int LARG = 1092, ALT = 416, BAIXO = 92; readonly Label nome, extra; public Color Cor = Janela.Base; public readonly Label Estado;
  public Palco() {
    Vazio(); nome = Forma.Texto("", new Rectangle(28, 176, 620, 56), new Font("Segoe UI Semibold", 28), Color.White); Estado = Forma.Texto("", new Rectangle(32, 246, 620, 26), new Font("Segoe UI Semibold", 11.5f), Color.White); extra = Forma.Texto("", new Rectangle(32, 272, 620, 24), new Font("Segoe UI", 10), Color.FromArgb(210, 210, 210));
    Controls.AddRange(new Control[] { nome, Estado, extra }); foreach (Control c in Controls) c.Visible = false;
  }
  void Por(Bitmap b) { var v = arte; arte = b; Size = b.Size; if (v != null) v.Dispose(); Invalidate(true); }
  public void Vazio() { var b = new Bitmap(LARG, BAIXO, PixelFormat.Format32bppPArgb); using (var d = Graphics.FromImage(b)) d.Clear(Janela.Fundo); Por(b); if (nome != null) nome.Visible = Estado.Visible = extra.Visible = false; }
  public void Mostrar(Ficha f, Jogo g) {
    var b = new Bitmap(LARG, ALT, PixelFormat.Format32bppPArgb); var r = new Rectangle(0, 0, LARG, ALT); bool logo = false, feito = false;
    Cor = Janela.Base; using (var d = Graphics.FromImage(b)) {
      d.Clear(Janela.Fundo); try {
        if (f != null && f.Fundo != null) using (var i = Image.FromFile(f.Fundo)) { Cor = Forma.CorDaArte(i); Forma.Cobrir(d, i, r); feito = true; }
        else { var c = Ficha.CapaLarga(g); if (c != null) using (var i = Image.FromFile(c)) using (var p = new Bitmap(22, 9)) { Cor = Forma.CorDaArte(i); using (var q = Graphics.FromImage(p)) Forma.Cobrir(q, i, new Rectangle(0, 0, 22, 9)); Forma.Cobrir(d, p, new Rectangle(-30, -30, LARG + 60, ALT + 60)); feito = true; } } // so tem arte pequena: vira um fundo desfocado
      } catch (Exception) { }
      if (!feito) { Forma.Sombra(d, r, Janela.Fundo, Forma.CorDe(g.Titulo), 0f); using (var i = new Bitmap(8, 8)) { using (var q = Graphics.FromImage(i)) q.Clear(Forma.CorDe(g.Titulo)); Cor = Forma.CorDaArte(i); } } int n = Janela.Fundo.R; Func<int, Color> pt = a => Color.FromArgb(a, n, n, n);
      Forma.Sombra(d, new Rectangle(0, 0, 760, ALT), pt(225), pt(0), 0f); Forma.Sombra(d, new Rectangle(0, 0, LARG, 110), pt(170), pt(0), 90f); Forma.Sombra(d, new Rectangle(0, ALT - 210, LARG, 210), pt(0), pt(255), 90f);
      if (f != null && f.Logo != null) try { using (var i = Image.FromFile(f.Logo)) { double z = Math.Min(340.0 / i.Width, 130.0 / i.Height); float h = (float)(i.Height * z); d.InterpolationMode = InterpolationMode.HighQualityBicubic; Forma.Logo(d, i, new Rectangle(32, (int)(230 - h), (int)(i.Width * z), (int)h)); logo = true; } } catch (Exception) { }
    }
    Por(b); nome.Text = g.Titulo; nome.Visible = !logo; Estado.Visible = true; extra.Text = f == null ? "" : f.Ultima.Replace("   •   ", "  ·  "); extra.Visible = extra.Text != "";
  }
  protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.DrawImage(arte, new Rectangle(0, 0, arte.Width, arte.Height)); }
}
// Aba de texto com um traco embaixo.
class Aba : Button {
  bool sel, em; public bool Sel { set { sel = value; Invalidate(); } }
  public Aba(string t) { Text = t; sel = t == "Seus jogos"; Font = new Font("Segoe UI Semibold", 12.5f); Cursor = Cursors.Hand; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
  protected override void OnMouseEnter(EventArgs e) { em = true; base.OnMouseEnter(e); Invalidate(); } protected override void OnMouseLeave(EventArgs e) { em = false; base.OnMouseLeave(e); Invalidate(); }
  protected override void OnPaint(PaintEventArgs e) {
    Forma.Fundo(this, e.Graphics); var t = TextRenderer.MeasureText(e.Graphics, Text, Font, Size, TextFormatFlags.NoPadding); TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 0, Width, Height - 6), sel || em ? Color.White : Color.FromArgb(200, 200, 200), TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
    if (sel) using (var b = new SolidBrush(Janela.Realce)) e.Graphics.FillRectangle(b, 1, Height - 5, t.Width - 2, 3); if (Focused && ShowFocusCues) e.Graphics.DrawRectangle(Pens.White, 0, 0, Width - 1, Height - 1);
  }
}
// Item da faixa lateral: icone em cima, nome embaixo.
class Nav : Button {
  readonly string icone; bool sel, alerta, em; public bool Sel { set { sel = value; Invalidate(); } } public bool Alerta { set { if (alerta != value) { alerta = value; Invalidate(); } } }
  public Nav(string i, string t) { icone = i; Text = t; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); Cursor = Cursors.Hand; Size = new Size(88, 62); Font = new Font("Segoe UI", 8.75f); }
  protected override void OnMouseEnter(EventArgs e) { em = true; base.OnMouseEnter(e); Invalidate(); } protected override void OnMouseLeave(EventArgs e) { em = false; base.OnMouseLeave(e); Invalidate(); }
  protected override void OnPaint(PaintEventArgs e) {
    Forma.Fundo(this, e.Graphics); var c = sel || em ? Color.White : Janela.Claro; if (sel) using (var b = new SolidBrush(Janela.Realce)) e.Graphics.FillRectangle(b, 0, 12, 4, Height - 24); if (Focused && ShowFocusCues) e.Graphics.DrawRectangle(Pens.White, 6, 1, Width - 13, Height - 3);
    using (var f = new Font("Segoe MDL2 Assets", 16)) TextRenderer.DrawText(e.Graphics, icone, f, new Rectangle(0, 6, Width, 30), c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding); TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 37, Width, 20), c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    if (alerta) using (var b = new SolidBrush(Color.FromArgb(255, 178, 84))) e.Graphics.FillEllipse(b, 56, 8, 8, 8);
  }
}
class Chavinha : CheckBox {
  public string Sub; public Chavinha() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); AutoSize = false; AutoCheck = false; Cursor = Cursors.Hand; }
  protected override void OnPaint(PaintEventArgs e) {
    Forma.Fundo(this, e.Graphics); int m = Sub == null ? Height : Height / 2 + 3; TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 0, Width - 50, m), ForeColor, (Sub == null ? TextFormatFlags.VerticalCenter : TextFormatFlags.Bottom) | TextFormatFlags.Left); if (Sub != null) using (var f = new Font("Segoe UI", 9)) TextRenderer.DrawText(e.Graphics, Sub, f, new Rectangle(0, m, Width - 50, Height - m), Janela.Claro, TextFormatFlags.Top | TextFormatFlags.Left);
    var r = new RectangleF(Width - 41, (Height - 22) / 2f, 40, 22); using (var p = Forma.Redondo(r, 10.9f)) using (var b = new SolidBrush(Checked ? Janela.Acento : Janela.Cinza)) { e.Graphics.FillPath(b, p); if (Focused && ShowFocusCues) e.Graphics.DrawPath(Pens.White, p); }
    e.Graphics.FillEllipse(Brushes.White, Checked ? r.Right - 19 : r.X + 3, r.Y + 3, 16, 16);
  }
}
// Barra fina com nome e valor.
class Medidor : Control {
  double parte; string valor = ""; public Medidor(string t) { Text = t; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); SetStyle(ControlStyles.Selectable, false); }
  public void Por(string v, double p) { p = Math.Max(0, Math.Min(1, p)); if (v == valor && Math.Abs(p - parte) < 0.005) return; valor = v; parte = p; AccessibleName = Text + " " + v; Invalidate(); }
  protected override void OnPaint(PaintEventArgs e) {
    Forma.Fundo(this, e.Graphics); TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 0, Width, 20), Janela.Claro, TextFormatFlags.Left | TextFormatFlags.NoPadding); TextRenderer.DrawText(e.Graphics, valor, Font, new Rectangle(0, 0, Width, 20), Color.White, TextFormatFlags.Right | TextFormatFlags.NoPadding);
    using (var p = Forma.Redondo(new RectangleF(0, 23, Width - 1, 5), 2.4f)) using (var b = new SolidBrush(Janela.Cinza)) e.Graphics.FillPath(b, p); float w = (float)((Width - 1) * parte); if (w >= 5) using (var p = Forma.Redondo(new RectangleF(0, 23, w, 5), 2.4f)) using (var b = new SolidBrush(parte > 0.92 ? Color.FromArgb(255, 178, 84) : Janela.Realce)) e.Graphics.FillPath(b, p);
  }
}
