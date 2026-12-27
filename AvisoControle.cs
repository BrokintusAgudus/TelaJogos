// Aviso de controle: entrou, saiu ou esta com pouca bateria. Um cartao pequeno no canto, com som, em qualquer lugar: tela inicial, aplicativos, jogo e area de trabalho.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Diz quando um controle entrou ou saiu de verdade. Nao fala do que ja estava ligado quando o app abriu, nem de um tropeco curto do sinal.
class Presenca {
  public class Visto { public string Chave; public bool Sony; }
  class Ficha { public bool Sony, Dito; public DateTime Desde, Ultima; }
  const double FIRME = 0.3, SUMIU = 2.5, CALADO = 3; readonly Dictionary<string, Ficha> tem = new Dictionary<string, Ficha>(); DateTime comeco;
  // +1 = entrou, -1 = saiu, 0 = nada.
  public int Passo(IEnumerable<Visto> agora, DateTime t, out bool sony) {
    sony = false; if (comeco == DateTime.MinValue) comeco = t; bool quieto = (t - comeco).TotalSeconds < CALADO; int r = 0;
    foreach (var v in agora) { Ficha f; if (!tem.TryGetValue(v.Chave, out f)) tem[v.Chave] = f = new Ficha { Sony = v.Sony, Desde = t }; f.Ultima = t; }
    foreach (var k in tem.Keys.ToList()) {
      var f = tem[k]; if ((t - f.Ultima).TotalSeconds >= SUMIU) { tem.Remove(k); if (f.Dito) { r = -1; sony = f.Sony; } continue; } if (f.Dito) continue; if (quieto) { f.Dito = true; continue; }
      if (f.Ultima != t || (t - f.Desde).TotalSeconds < FIRME) continue; if (!f.Sony && tem.Values.Any(x => x.Sony)) continue; // a Steam copia o PlayStation como um Xbox de mentira: esse fica calado
      f.Dito = true; r = 1; sony = f.Sony;
    }
    return r;
  }
  public static IEnumerable<string> Testar() {
    Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n; var t = new DateTime(2026, 1, 1); bool s; var ps = new[] { new Visto { Chave = "a", Sony = true } }; var xb = new Visto { Chave = "x0" }; var nada = new Visto[0]; Func<double, DateTime> q = x => t.AddSeconds(x);
    var p = new Presenca(); bool antes = p.Passo(ps, q(0), out s) == 0 && p.Passo(ps, q(4), out s) == 0 && p.Passo(ps, q(5), out s) == 0; yield return ok("aviso de controle: o que ja estava ligado nao avisa", antes);
    bool curto = p.Passo(nada, q(6), out s) == 0 && p.Passo(ps, q(7), out s) == 0 && p.Passo(ps, q(8), out s) == 0; yield return ok("aviso de controle: tropeco curto do sinal nao avisa", curto);
    bool saiu = p.Passo(nada, q(9), out s) == 0 && p.Passo(nada, q(10.6), out s) == -1 && s && p.Passo(nada, q(11), out s) == 0; bool volta = p.Passo(ps, q(20), out s) == 0 && p.Passo(ps, q(20.4), out s) == 1 && s && p.Passo(ps, q(21), out s) == 0; yield return ok("aviso de controle: avisa uma vez quando sai e quando volta", saiu && volta);
    bool copia = p.Passo(ps.Concat(new[] { xb }), q(22), out s) == 0 && p.Passo(ps.Concat(new[] { xb }), q(23), out s) == 0 && p.Passo(ps, q(26), out s) == 0; yield return ok("aviso de controle: a copia feita pela Steam fica calada", copia);
    p = new Presenca(); p.Passo(nada, q(0), out s); p.Passo(new[] { xb }, q(5), out s); yield return ok("aviso de controle: controle de Xbox", p.Passo(new[] { xb }, q(5.4), out s) == 1 && !s);
  }
}

class AvisoControle : Form {
  public enum Que { Entrou, Saiu, Fraca }
  [StructLayout(LayoutKind.Sequential)] struct PT { public int x, y; }
  [StructLayout(LayoutKind.Sequential, Pack = 1)] struct MISTURA { public byte op, flags, alfa, formato; }
  [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr tela, ref PT onde, ref PT tam, IntPtr dc, ref PT de, int cor, ref MISTURA m, int f);
  [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
  [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
  [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);
  [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
  [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
  [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
  [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
  [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int e);
  public const int W = 480, H = 168; const int MX = 34, MY = 34, CH = 100, LADO = 40; public const double DURA = 3.9; // o desenho tem folga em volta para a sombra
  static readonly Color CREME = Color.FromArgb(255, 243, 226), AMBAR = Color.FromArgb(255, 184, 107), AREIA = Color.FromArgb(203, 180, 156), BRASA = Color.FromArgb(240, 112, 78);
  static AvisoControle atual; readonly Que que; readonly bool sony, esquerda; readonly Carga carga; readonly float k; readonly Stopwatch rel = Stopwatch.StartNew(); readonly Timer bate = new Timer { Interval = 15 }; readonly int x0, y0, larg; Bitmap foto; double luzFeita = -1;
  protected override bool ShowWithoutActivation { get { return true; } }
  protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80000 | 0x8000000 | 0x80 | 0x8 | 0x20; return c; } }
  AvisoControle(Que q, bool ps, Carga c, bool esq) {
    que = q; sony = ps; carga = c; esquerda = esq; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; var a = Screen.PrimaryScreen.Bounds; k = a.Height / 1080f; larg = Largura(q, ps, c); int margem = (int)(LADO * k); x0 = esq ? a.X + margem - (int)(MX * k) : a.Right - margem - (int)((larg - MX) * k); y0 = a.Y + margem - (int)(MY * k); Bounds = new Rectangle(x0, y0, (int)(larg * k), (int)(H * k));
    bate.Tick += (o, e) => Quadro(); Shown += (o, e) => { SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13); Quadro(); bate.Start(); }; FormClosed += (o, e) => { bate.Dispose(); if (foto != null) foto.Dispose(); if (atual == this) atual = null; };
  }
  public static string Titulo(Que q) { return q == Que.Entrou ? "Controle conectado" : q == Que.Saiu ? "Controle desconectado" : "Bateria do controle fraca"; }
  static string Tipo(bool ps) { return ps ? "PlayStation" : "Xbox"; }
  static double Macio(double p) { p = Math.Max(0, Math.Min(1, p)); return p * p * p * (p * (p * 6 - 15) + 10); }
  static double Freia(double p) { p = Math.Max(0, Math.Min(1, p)); return 1 - Math.Pow(1 - p, 4); }
  static Font Letra(float t, bool forte) { return new Font(forte ? "Segoe UI Semibold" : "Segoe UI", t, FontStyle.Regular, GraphicsUnit.Pixel); }
  static int Largura(Que q, bool ps, Carga c) { using (var b = new Bitmap(4, 4)) using (var g = Graphics.FromImage(b)) using (var f = Letra(25, true)) return MX * 2 + 104 + (int)Math.Ceiling(Math.Max(150, g.MeasureString(Idioma.T(Titulo(q)), f).Width)) + 26; }
  void Quadro() {
    double t = rel.Elapsed.TotalSeconds; if (t >= DURA) { Close(); return; } double entra = Freia(t / 0.5), sai = Macio((t - DURA + 0.45) / 0.45), luz = que == Que.Saiu ? 1 - Macio((t - 0.35) / 0.7) : Macio((t - 0.25) / 0.55); luz = Math.Round(luz * 24) / 24;
    if (luz != luzFeita) { luzFeita = luz; if (foto != null) foto.Dispose(); foto = Desenhar(que, sony, carga, k, larg, luz); } Por(foto, x0 + (int)((esquerda ? -1 : 1) * 56 * k * (1 - entra + sai * 0.6)), y0, (byte)(255 * Math.Min(1, t / 0.22) * (1 - sai)));
  }
  void Por(Bitmap b, int x, int y, byte alfa) {
    var tela = GetDC(IntPtr.Zero); var dc = CreateCompatibleDC(tela); IntPtr hb = b.GetHbitmap(Color.FromArgb(0)), velho = SelectObject(dc, hb);
    try { var o = new PT { x = x, y = y }; var s = new PT { x = b.Width, y = b.Height }; var z = new PT(); var m = new MISTURA { alfa = alfa, formato = 1 }; UpdateLayeredWindow(Handle, tela, ref o, ref s, dc, ref z, 0, ref m, 2); } finally { SelectObject(dc, velho); DeleteObject(hb); DeleteDC(dc); ReleaseDC(IntPtr.Zero, tela); }
  }
  static GraphicsPath Canto(RectangleF r, float d) { var p = new GraphicsPath(); p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }
  static Color Entre(Color a, Color b, double q) { return Color.FromArgb((int)(a.A + (b.A - a.A) * q), (int)(a.R + (b.R - a.R) * q), (int)(a.G + (b.G - a.G) * q), (int)(a.B + (b.B - a.B) * q)); }
  static GraphicsPath Corpo() {
    var p = new GraphicsPath(); p.AddBezier(19, 9, 24, 7, 40, 7, 45, 9); p.AddBezier(45, 9, 53, 10, 56, 17, 58, 26); p.AddBezier(58, 26, 60, 35, 62, 45, 57, 47); p.AddBezier(57, 47, 51, 49, 48, 38, 43, 35); p.AddLine(43, 35, 21, 35); p.AddBezier(21, 35, 16, 38, 13, 49, 7, 47); p.AddBezier(7, 47, 2, 45, 4, 35, 6, 26); p.AddBezier(6, 26, 8, 17, 11, 10, 19, 9); p.CloseFigure(); return p;
  }
  public static Bitmap Desenhar(Que q, bool ps, Carga c, float k, int larg, double luz) {
    var b = new Bitmap((int)(larg * k), (int)(H * k), PixelFormat.Format32bppPArgb); var cor = q == Que.Fraca ? BRASA : AMBAR;
    using (var g = Graphics.FromImage(b)) {
      g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; g.ScaleTransform(k, k); var r = new RectangleF(MX, MY, larg - MX * 2, CH);
      for (int i = 14; i > 0; i--) using (var p = Canto(new RectangleF(r.X - i * 2, r.Y - i * 2 + 8, r.Width + i * 4, r.Height + i * 4 - 6), 56 + i * 4)) using (var f = new SolidBrush(Color.FromArgb(7, 12, 6, 3))) g.FillPath(f, p);
      using (var p = Canto(r, 56)) {
        using (var f = new LinearGradientBrush(r, Color.FromArgb(250, 58, 40, 31), Color.FromArgb(250, 33, 22, 19), 70f)) g.FillPath(f, p); var antes = g.Clip; g.SetClip(p, CombineMode.Intersect);
        using (var e = new GraphicsPath()) { e.AddEllipse(r.X - 70, r.Y - 60, 260, 220); using (var f = new PathGradientBrush(e) { CenterColor = Color.FromArgb((int)(120 * luz), cor), SurroundColors = new[] { Color.FromArgb(0, cor) } }) g.FillPath(f, e); } g.Clip = antes;
        using (var f = new LinearGradientBrush(r, Color.FromArgb(60, 255, 226, 190), Color.FromArgb(14, 255, 226, 190), 80f)) using (var l = new Pen(f, 1.2f)) g.DrawPath(l, p);
      }
      var gs = g.Save(); g.TranslateTransform(r.X + 23, r.Y + 21); using (var p = Corpo()) {
        using (var f = new SolidBrush(Entre(Color.FromArgb(92, 70, 58), CREME, luz))) g.FillPath(f, p); var tinta = Entre(Color.FromArgb(58, 42, 34), Color.FromArgb(74, 44, 26), luz); using (var f = new SolidBrush(tinta)) { g.FillRectangle(f, 17.4f, 15, 3.2f, 10); g.FillRectangle(f, 14, 18.4f, 10, 3.2f); foreach (var o in new[] { new PointF(45, 15.4f), new PointF(45, 24.6f), new PointF(40.4f, 20), new PointF(49.6f, 20) }) g.FillEllipse(f, o.X - 1.9f, o.Y - 1.9f, 3.8f, 3.8f); g.FillEllipse(f, 22.6f, 25.4f, 6.4f, 6.4f); g.FillEllipse(f, 35, 25.4f, 6.4f, 6.4f); }
        using (var l = new Pen(Entre(Color.FromArgb(70, 52, 43), cor, luz), 2.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) if (ps) { g.DrawLine(l, 27, 12.4f, 27, 17.6f); g.DrawLine(l, 37, 12.4f, 37, 17.6f); } else g.DrawEllipse(l, 29.4f, 11.8f, 5.2f, 5.2f);
      } g.Restore(gs);
      float x = r.X + 104; using (var f = Letra(25, true)) using (var t = new SolidBrush(CREME)) g.DrawString(Idioma.T(Titulo(q)), f, t, x - 4, r.Y + 17);
      using (var f = Letra(20, false)) using (var t = new SolidBrush(AREIA)) {
        var s = Tipo(ps); g.DrawString(s, f, t, x - 3, r.Y + 51); if (c != null && c.Nivel >= 0 && q != Que.Saiu) { float px = x + g.MeasureString(s, f).Width + 10, py = r.Y + 58; using (var l = new Pen(Color.FromArgb(170, AREIA), 1.7f)) using (var p = Canto(new RectangleF(px, py, 31, 16), 8)) g.DrawPath(l, p); using (var z = new SolidBrush(AREIA)) g.FillRectangle(z, px + 33, py + 5, 2.4f, 6); using (var z = new SolidBrush(c.Baixa ? BRASA : cor)) using (var p = Canto(new RectangleF(px + 3, py + 3, Math.Max(5, 25 * c.Nivel / 100f), 10), 4)) g.FillPath(z, p); g.DrawString(c.Nivel + "%", f, t, px + 40, r.Y + 51); }
      }
    } return b;
  }
  public static bool Exclusiva() { int e; return SHQueryUserNotificationState(out e) == 0 && e == 3; }
  // O jogo dono da tela sairia da frente com qualquer janela por cima: ali so toca o som.
  public static void Mostrar(Que q, bool ps, Carga c, bool esquerda) { Toque.Tocar(q == Que.Entrou ? "controle" : q == Que.Saiu ? "controlesai" : "controlefraco"); if (Exclusiva()) return; if (atual != null) atual.Close(); atual = new AvisoControle(q, ps, c, esquerda); atual.Show(); }
  public static void Fotos(string pasta) { foreach (Que q in Enum.GetValues(typeof(Que))) { var c = new Carga { Nivel = q == Que.Fraca ? 15 : 75 }; bool ps = q != Que.Saiu; int l = Largura(q, ps, c); using (var b = Desenhar(q, ps, c, 2, l, q == Que.Saiu ? 0.1 : 1)) b.Save(System.IO.Path.Combine(pasta, "c_" + q.ToString().ToLower() + ".png"), ImageFormat.Png); } }
}
