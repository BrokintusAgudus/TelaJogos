using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

class Confirma : Form {
  int s = 30; // a TV demora para mostrar a imagem
  public Confirma(string tela) {
    Text = "TelaJogos"; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; TopMost = true;
    StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(440, 150); BackColor = Janela.Fundo; ForeColor = Color.White; Font = new Font("Segoe UI", 11);
    var l = new Label { Bounds = new Rectangle(20, 12, 400, 72) };
    var ok = Janela.Botao("Manter esta tela", new Rectangle(20, 92, 190, 40), Janela.Verde); ok.DialogResult = DialogResult.OK;
    var no = Janela.Botao("Voltar", new Rectangle(230, 92, 190, 40), Janela.Cinza); no.DialogResult = DialogResult.Cancel;
    Controls.AddRange(new Control[] { l, ok, no }); AcceptButton = ok; CancelButton = no;
    Action m = () => l.Text = "Agora na: " + tela + "\nSe você não confirmar, volto em " + s + " segundos.\nSe estiver certo, aperte Enter."; m();
    var t = new System.Windows.Forms.Timer { Interval = 1000 }; t.Tick += (a, b) => { if (--s <= 0) { t.Stop(); DialogResult = DialogResult.Cancel; } else m(); };
    Shown += (a, b) => { t.Start(); Activate(); }; FormClosed += (a, b) => t.Dispose();
  }
}

// Pecas do visual: cantos redondos, cartoes e chaves de ligar.
static class Forma {
  public static GraphicsPath Redondo(RectangleF r, float c) { var p = new GraphicsPath(); c *= 2; p.AddArc(r.X, r.Y, c, c, 180, 90); p.AddArc(r.Right - c, r.Y, c, c, 270, 90); p.AddArc(r.Right - c, r.Bottom - c, c, c, 0, 90); p.AddArc(r.X, r.Bottom - c, c, c, 90, 90); p.CloseFigure(); return p; }
  public static Color Claro(Color c, int n) { return Color.FromArgb(Math.Min(255, c.R + n), Math.Min(255, c.G + n), Math.Min(255, c.B + n)); }
  public static void Fundo(Control c, Graphics g) { using (var b = new SolidBrush(c.Parent == null ? Janela.Fundo : c.Parent.BackColor)) g.FillRectangle(b, c.ClientRectangle); g.SmoothingMode = SmoothingMode.AntiAlias; }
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
  public Color Ponto, Faixa; public Cartao() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); }
  protected override void OnPaintBackground(PaintEventArgs e) {
    Forma.Fundo(this, e.Graphics); using (var p = Forma.Redondo(new RectangleF(0, 0, Width - 1, Height - 1), 10)) { using (var b = new SolidBrush(BackColor)) e.Graphics.FillPath(b, p); if (!Faixa.IsEmpty) { e.Graphics.SetClip(p); using (var b = new SolidBrush(Faixa)) e.Graphics.FillRectangle(b, 0, 0, Width, 4); e.Graphics.ResetClip(); } }
    if (!Ponto.IsEmpty) using (var b = new SolidBrush(Ponto)) e.Graphics.FillEllipse(b, 17, Height / 2 - 5, 10, 10);
  }
}
// Cartao de um jogo: arte em cima, nome e botoes embaixo.
class CartaoJogo : Cartao {
  public const int LARG = 206, ARTE = 98; Image arte; readonly bool icone; readonly Color cor;
  public CartaoJogo(Jogo g) { BackColor = Janela.Linha; Size = new Size(LARG, 208); int h = 0; foreach (var c in g.Titulo) h = (h * 31 + c) & 0xFFFF; cor = new[] { Color.FromArgb(44, 84, 150), Color.FromArgb(30, 104, 100), Color.FromArgb(104, 60, 140), Color.FromArgb(140, 72, 44), Color.FromArgb(60, 74, 104) }[h % 5]; arte = Achar(g, out icone); }
  static Image Achar(Jogo g, out bool ico) {
    ico = false; try { var f = Ficha.CapaLarga(g); if (f != null) using (var i = Image.FromFile(f)) { var b = new Bitmap(LARG, ARTE); double z = Math.Max((double)LARG / i.Width, (double)ARTE / i.Height); float w = (float)(i.Width * z), h = (float)(i.Height * z); using (var d = Graphics.FromImage(b)) { d.InterpolationMode = InterpolationMode.HighQualityBicubic; d.PixelOffsetMode = PixelOffsetMode.HighQuality; d.DrawImage(i, (LARG - w) / 2, (ARTE - h) / 2, w, h); } return b; }
      var exe = g.Onde != null ? g.Onde() : g.Abrir; if (File.Exists(exe)) using (var i = Icon.ExtractAssociatedIcon(exe)) { ico = true; return i.ToBitmap(); } } catch (Exception) { } return null; // sem arte: fica a cor com a letra
  }
  protected override void OnPaintBackground(PaintEventArgs e) {
    base.OnPaintBackground(e); var g = e.Graphics; using (var p = Forma.Redondo(new RectangleF(0, 0, Width - 1, Height - 1), 10)) { g.SetClip(p); var r = new Rectangle(0, 0, Width, ARTE);
      if (arte != null && !icone) g.DrawImage(arte, r); else { using (var b = new LinearGradientBrush(r, cor, Janela.Linha, 60f)) g.FillRectangle(b, r); if (arte != null) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(arte, (Width - 44) / 2, (ARTE - 44) / 2, 44, 44); } else using (var f = new Font("Segoe UI Semibold", 26)) TextRenderer.DrawText(g, Tag as string ?? "", f, r, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); } g.ResetClip(); }
  }
  protected override void Dispose(bool d) { if (d && arte != null) { arte.Dispose(); arte = null; } base.Dispose(d); }
}
// Item do menu lateral, com icone do Windows.
class Nav : Button {
  readonly string icone; bool sel, alerta, em; public bool Sel { set { sel = value; Invalidate(); } } public bool Alerta { set { if (alerta != value) { alerta = value; Invalidate(); } } }
  public Nav(string i, string t) { icone = i; Text = t; SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); Cursor = Cursors.Hand; Size = new Size(172, 44); }
  protected override void OnMouseEnter(EventArgs e) { em = true; base.OnMouseEnter(e); Invalidate(); } protected override void OnMouseLeave(EventArgs e) { em = false; base.OnMouseLeave(e); Invalidate(); }
  protected override void OnPaint(PaintEventArgs e) {
    Forma.Fundo(this, e.Graphics); if (sel || em) using (var p = Forma.Redondo(new RectangleF(0, 0, Width - 1, Height - 1), 8)) using (var b = new SolidBrush(sel ? Janela.Cinza : Janela.Linha)) { e.Graphics.FillPath(b, p); if (Focused && ShowFocusCues) e.Graphics.DrawPath(Pens.White, p); } var c = sel ? Color.White : Janela.Claro;
    using (var f = new Font("Segoe MDL2 Assets", 13)) TextRenderer.DrawText(e.Graphics, icone, f, new Rectangle(8, 0, 36, Height), c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(48, 0, Width - 60, Height), c, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    if (alerta) using (var b = new SolidBrush(Color.FromArgb(255, 178, 84))) e.Graphics.FillEllipse(b, Width - 20, Height / 2 - 4, 8, 8);
  }
}
class Chavinha : CheckBox {
  public Chavinha() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); AutoSize = false; AutoCheck = false; Cursor = Cursors.Hand; }
  protected override void OnPaint(PaintEventArgs e) {
    Forma.Fundo(this, e.Graphics); TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 0, Width - 50, Height), ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.WordBreak);
    var r = new RectangleF(Width - 41, (Height - 22) / 2f, 40, 22); using (var p = Forma.Redondo(r, 10.9f)) using (var b = new SolidBrush(Checked ? Janela.Azul : Janela.Cinza)) { e.Graphics.FillPath(b, p); if (Focused && ShowFocusCues) e.Graphics.DrawPath(Pens.White, p); }
    e.Graphics.FillEllipse(Brushes.White, Checked ? r.Right - 19 : r.X + 3, r.Y + 3, 16, 16);
  }
}

class Janela : Form {
  public static readonly Color Fundo = Color.FromArgb(12, 15, 24), Linha = Color.FromArgb(24, 29, 43), Azul = Color.FromArgb(48, 112, 232), Verde = Azul, Cinza = Color.FromArgb(47, 54, 75), Claro = Color.FromArgb(170, 179, 200);
  readonly Motor motor; readonly string dir;
  readonly Label tela, aviso, placa, queda, grau; readonly Caixa caixa; DateTime avisoErro; readonly Button bTV, bLG, bPS; readonly Nav[] navs; readonly Panel[] pags; readonly PaginaPC pc; readonly PaginaBaixar baixar; readonly Panel grade; string lista0; bool convidou; readonly HashSet<Jogo> folga = new HashSet<Jogo>(); int aba, mostrar = 24; List<Titulo> conta; bool lendoConta; readonly Button abaPC, abaBaixar; readonly TextBox procurar; readonly Dictionary<Titulo, Label> baixando = new Dictionary<Titulo, Label>(); readonly HashSet<string> pedidos = new HashSet<string>(); readonly System.Windows.Forms.Timer tp = new System.Windows.Forms.Timer { Interval = 300 }; readonly Dictionary<Jogo, JogoUnreal> unreal = new Dictionary<Jogo, JogoUnreal>(); readonly List<Opcao> opcoes = new List<Opcao>(); bool direto, grafLigado = true; readonly string arqGraf; readonly Dictionary<Jogo, DateTime> aliviar = new Dictionary<Jogo, DateTime>();
  class Opcao { public string Texto; public Func<bool> Valor; public Action Muda; public Chavinha C; }
  readonly Auto auto; readonly Dictionary<Jogo, Partida> partidas = new Dictionary<Jogo, Partida>(); HashSet<string> ligadas = new HashSet<string>(); int leitura; volatile bool discoRuim; readonly string arqAuto, arqTelas; bool ligado = true; Jogo daVez; readonly Dictionary<Jogo, Button> casas = new Dictionary<Jogo, Button>();
  readonly Dictionary<Jogo, Label> sit = new Dictionary<Jogo, Label>();
  readonly NotifyIcon icone = new NotifyIcon(); readonly ToolStripMenuItem pausa = new ToolStripMenuItem("Pausar") { CheckOnClick = true };
  readonly System.Windows.Forms.Timer tm = new System.Windows.Forms.Timer { Interval = 1000 };
  readonly Dictionary<string, Jogo> outros = new Dictionary<string, Jogo>(); readonly Dictionary<string, string> telasOutros = new Dictionary<string, string>(); string chave;
  readonly Turbo turbo; readonly Controle ctl = new Controle { Espera = 10 }; readonly System.Windows.Forms.Timer tc = new System.Windows.Forms.Timer { Interval = 350 }; int combo, semJogo; Jogo doConsole; bool consoleViu; string consoleTela; Process console; DateTime consolePediu; readonly string arqTurbo, arqDireto; int quente; DateTime avisoQuente; bool turboLigado = true;
  readonly Som som; readonly string arqSom; bool somLigado = true;
  string atual, cand; HashSet<string> procs = new HashSet<string>(); HashSet<Jogo> abertosAntes; bool trocando, sair, avisouPlaca; int n;

  public static Button Botao(string t, Rectangle r, Color c) {
    return new Bot { Text = t, Bounds = r, BackColor = c, ForeColor = Color.White, Cursor = Cursors.Hand };
  }

  public Janela(Motor m, string d) {
    motor = m; dir = d; turbo = new Turbo(m.Log); caixa = new Caixa(d, m.Log); Text = "TelaJogos"; BackColor = Fundo; ForeColor = Color.White; Font = new Font("Segoe UI", 10);
    auto = new Auto(x => Troca.Ir(x, false) != null, x => Troca.Conectadas().Contains(x), m.Log); arqAuto = Path.Combine(d, "auto.txt"); arqTelas = Path.Combine(d, "telas.txt");
    som = new Som(Audio.Ativas, Audio.Padrao, Audio.Usar, Troca.Monitor, m.Log); arqSom = Path.Combine(d, "som.txt"); arqTurbo = Path.Combine(d, "turbo.txt"); arqDireto = Path.Combine(d, "direto.txt"); arqGraf = Path.Combine(d, "graficos.txt");
    try { if (File.Exists(arqGraf)) grafLigado = File.ReadAllText(arqGraf).Trim() != "nao"; direto = File.Exists(arqDireto) && File.ReadAllText(arqDireto).Trim() == "sim"; if (File.Exists(arqTurbo)) turboLigado = File.ReadAllText(arqTurbo).Trim() != "nao"; if (File.Exists(arqSom)) somLigado = File.ReadAllText(arqSom).Trim() != "nao"; if (File.Exists(arqAuto)) ligado = File.ReadAllText(arqAuto).Trim() != "nao";
      if (File.Exists(arqTelas)) foreach (var p in File.ReadAllLines(arqTelas).Select(x => x.Split('\t')).Where(x => x.Length == 2 && (x[1] == Tela.TV || x[1] == Tela.LG))) { var g = m.Jogos.FirstOrDefault(x => x.Nome == p[0]); if (g != null) g.Casa = p[1]; else telasOutros[p[0]] = p[1]; } } catch (IOException) { }
    FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.None;
    opcoes.Add(new Opcao { Texto = "Ir para a tela do jogo ao abrir", Valor = () => ligado, Muda = TrocarAuto });
    opcoes.Add(new Opcao { Texto = "Som acompanha a tela", Valor = () => somLigado, Muda = () => { somLigado = !somLigado; Guardar(arqSom, somLigado); motor.Log("Som acompanha a tela: " + (somLigado ? "ligado" : "desligado")); } });
    opcoes.Add(new Opcao { Texto = "Turbo durante o jogo", Valor = () => turboLigado, Muda = () => { turboLigado = !turboLigado; Guardar(arqTurbo, turboLigado); } });
    opcoes.Add(new Opcao { Texto = "Procurar os melhores gráficos de cada jogo", Valor = () => grafLigado, Muda = () => { grafLigado = !grafLigado; Guardar(arqGraf, grafLigado); } });
    opcoes.Add(new Opcao { Texto = "Ligar o PC no modo console", Valor = () => direto, Muda = () => { direto = !direto; Guardar(arqDireto, direto); } });
    opcoes.Add(new Opcao { Texto = "Abrir junto com o Windows", Valor = ComWindows, Muda = () => { using (var k = Registry.CurrentUser.CreateSubKey(RUN)) if (ComWindows()) k.DeleteValue("TelaJogos", false); else k.SetValue("TelaJogos", "\"" + Application.ExecutablePath + "\" --minimizado"); } });
    ClientSize = new Size(LARGURA, ALTURA); var peq = new Font("Segoe UI", 9f); var semi = new Font("Segoe UI Semibold", 20);
    // menu lateral
    var lado = new Panel { Bounds = new Rectangle(0, 0, 196, ALTURA), BackColor = Lateral }; Controls.Add(lado); lado.Controls.Add(new Label { Text = "TelaJogos", Bounds = new Rectangle(18, 24, 170, 34), Font = new Font("Segoe UI Semibold", 15) });
    navs = new[] { new Nav("\uE7FC", "Jogos"), new Nav("\uE977", "Meu PC"), new Nav("\uE896", "Baixar"), new Nav("\uE713", "Ajustes") }; for (int i = 0; i < 4; i++) { int q = i; navs[i].Location = new Point(12, 84 + i * 50); navs[i].Click += (s, e) => Pagina(q); lado.Controls.Add(navs[i]); }
    grau = new Label { Bounds = new Rectangle(15, 520, 170, 44), Font = new Font("Segoe UI Semibold", 21), Text = "-" }; placa = new Label { Bounds = new Rectangle(20, 566, 168, 56), ForeColor = Claro, Font = peq, Text = "Lendo a placa..." }; lado.Controls.Add(grau); lado.Controls.Add(placa);
    var bCon = Botao("Modo console", new Rectangle(14, 640, 168, 50), Azul); bCon.Font = new Font("Segoe UI Semibold", 11.5f); bCon.Click += (s, e) => AbrirConsole(); lado.Controls.Add(bCon); var dica = new ToolTip(); dica.SetToolTip(bCon, "No controle: segure Create + Options");
    // jogos
    var pj = new Panel { BackColor = Fundo }; tela = new Label { Bounds = new Rectangle(26, 22, 540, 42), Font = semi, Text = "Jogos" }; aviso = new Label { Bounds = new Rectangle(28, 64, 540, 22), ForeColor = Claro };
    bLG = Botao(Tela.Rapida.Nome, new Rectangle(584, 34, 150, 42), Cinza); bLG.Click += (s, e) => Trocar(Tela.LG); bTV = Botao(Tela.Grande.Nome, new Rectangle(746, 34, 150, 42), Cinza); bTV.Click += (s, e) => Trocar(Tela.TV); bLG.Visible = bTV.Visible = !Tela.Uma;
    abaPC = Botao("No PC", new Rectangle(28, 100, 110, 38), Cinza); abaPC.Click += (s, e) => Aba(0); abaBaixar = Botao("Para baixar", new Rectangle(146, 100, 180, 38), Fundo); abaBaixar.Click += (s, e) => Aba(1);
    var cx = new Cartao { Bounds = new Rectangle(584, 100, 312, 38), BackColor = Linha }; var lupa = new Label { Text = "\uE721", Bounds = new Rectangle(8, 0, 30, 38), Font = new Font("Segoe MDL2 Assets", 11), ForeColor = Claro, TextAlign = ContentAlignment.MiddleCenter }; procurar = new TextBox { Bounds = new Rectangle(42, 9, 258, 22), BorderStyle = BorderStyle.None, BackColor = Linha, ForeColor = Color.White, Font = new Font("Segoe UI", 10.5f), AccessibleName = "Procurar jogo" }; procurar.TextChanged += (s, e) => { tp.Stop(); tp.Start(); }; tp.Tick += (s, e) => { tp.Stop(); mostrar = 24; Jogos(); Mostra(); }; cx.Controls.Add(lupa); cx.Controls.Add(procurar);
    grade = new Panel { Bounds = new Rectangle(28, 152, 890, 558), AutoScroll = true }; pj.Controls.AddRange(new Control[] { tela, aviso, bLG, bTV, abaPC, abaBaixar, cx, grade }); Jogos();
    pc = new PaginaPC(d, m.Log); baixar = new PaginaBaixar(m.Log, () => { Jogos(); Pagina(0); Mostra(); });
    // ajustes
    var pa = new Panel { BackColor = Fundo }; pa.Controls.Add(new Label { Text = "Ajustes", Bounds = new Rectangle(26, 22, 540, 42), Font = semi }); pa.Controls.Add(new Label { Text = "Valem para todos os jogos.", Bounds = new Rectangle(28, 64, 540, 22), ForeColor = Claro });
    var ca = new Cartao { Bounds = new Rectangle(28, 104, 868, opcoes.Count * 48 + 16), BackColor = Linha }; int ya = 8; foreach (var o in opcoes) { var x = o; x.C = new Chavinha { Text = x.Texto, Bounds = new Rectangle(20, ya, 828, 46), Font = new Font("Segoe UI", 10.5f), ForeColor = Color.White }; x.C.Click += (s, e) => { x.Muda(); Mostra(); }; ca.Controls.Add(x.C); ya += 48; } pa.Controls.Add(ca);
    int yb = ca.Bottom + 14; bPS = Botao("", new Rectangle(28, yb, 280, 42), Cinza); bPS.Click += (s, e) => TrocarPS(); var bGB = Botao("Abrir Game Bar", new Rectangle(322, yb, 280, 42), Cinza); bGB.Click += (s, e) => GameBar(); var bRe = Botao("Reconhecer telas de novo", new Rectangle(616, yb, 280, 42), Cinza); bRe.Click += (s, e) => Reconhecer(); pa.Controls.AddRange(new Control[] { bPS, bGB, bRe });
    var ct = new Cartao { Bounds = new Rectangle(28, yb + 56, 868, 104), BackColor = Linha }; ct.Controls.Add(new Label { Text = "Atalhos", Bounds = new Rectangle(20, 12, 300, 22), Font = new Font("Segoe UI Semibold", 10.5f) }); ct.Controls.Add(new Label { Text = "Ctrl+Shift+F9 troca a tela  ·  Ctrl+Shift+F10 abre esta janela  ·  Ctrl+Shift+F11 abre o modo console", Bounds = new Rectangle(20, 38, 830, 22), ForeColor = Claro, Font = new Font("Segoe UI", 9.5f) }); queda = new Label { Bounds = new Rectangle(20, 68, 830, 22), ForeColor = Claro, Font = new Font("Segoe UI", 9.5f), AutoEllipsis = true }; ct.Controls.Add(queda); pa.Controls.Add(ct);
    pags = new[] { pj, pc, baixar, pa }; foreach (var p in pags) { p.Bounds = new Rectangle(196, 0, 924, ALTURA); p.Visible = false; Controls.Add(p); } Pagina(0);
    Icon = Desenho(); FormClosing += (s, e) => { if (!sair && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); } };
  }

  const int LARGURA = 1120, ALTURA = 720; public static readonly Color Lateral = Color.FromArgb(17, 21, 33);
  public void Pagina(int i) { for (int k = 0; k < pags.Length; k++) { pags[k].Visible = k == i; navs[k].Sel = k == i; } if (i == 2) baixar.Atualizar(); if (i == 1 && !pc.Lido && Visible && Location.X > -4000) pc.Ler(); }
  public void ExemploPC() { pc.Encher(Verifica.Ver(dir)); }
  static bool ComWindows() { using (var k = Registry.CurrentUser.OpenSubKey(RUN)) return k != null && k.GetValue("TelaJogos") != null; }
  void Reconhecer() { Telas.Esquecer(dir); Telas.Reconhecer(dir, motor.Log); MessageBox.Show(this, "Tela grande: " + Tela.Grande.Nome + "\nTela rápida: " + Tela.Rapida.Nome + "\n\nVou fechar e abrir o app para usar.", "TelaJogos"); sair = true; icone.Visible = false; Process.Start("cmd.exe", "/c timeout /t 2 /nobreak >nul & start \"\" \"" + Application.ExecutablePath + "\""); Application.Exit(); }
  // Monta a grade: primeiro os jogos com ajuste proprio, depois os outros instalados.
  void Jogos() {
    grade.SuspendLayout(); grade.AutoScrollPosition = Point.Empty; foreach (Control c in grade.Controls.Cast<Control>().ToArray()) c.Dispose(); grade.Controls.Clear(); casas.Clear(); sit.Clear(); int i = 0; var dica = new ToolTip(); baixando.Clear(); var ins = Programa.Instalados(); lista0 = string.Join("|", ins.Select(x => x.Nome).ToArray()); var busca = procurar.Text.Trim(); Func<string, bool> bate = t => busca == "" || System.Globalization.CultureInfo.InvariantCulture.CompareInfo.IndexOf(t, busca, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0;
    if (aba == 1) { ParaBaixar(bate); grade.ResumeLayout(); return; }
    foreach (var j in motor.Jogos.Where(x => File.Exists(x.Arquivo)).Concat(ins.Select(x => Outro(x.Nome))).Where(x => bate(x.Titulo))) {
      var g = j; var p = new CartaoJogo(g) { Location = new Point(i % 4 * 220, i / 4 * 222), Tag = g.Titulo.Substring(0, 1) }; i++;
      p.Controls.Add(new Label { Text = g.Titulo, Bounds = new Rectangle(12, 106, 184, 22), Font = new Font("Segoe UI Semibold", 10.5f), AutoEllipsis = true, UseMnemonic = false }); var l = new Label { Bounds = new Rectangle(12, 128, 184, 20), Font = new Font("Segoe UI", 8.75f), ForeColor = Claro, AutoEllipsis = true }; p.Controls.Add(l); sit[g] = l;
      var b = Botao("Jogar", new Rectangle(12, 162, 84, 34), g.Abrir == null ? Cinza : Azul); b.Enabled = g.Abrir != null; if (g.Abrir == null) { b.Text = "Pela loja"; b.ForeColor = Claro; } b.Click += (s, e) => Jogar(g); p.Controls.Add(b);
      var cs = Botao("", new Rectangle(102, 162, 56, 34), Cinza); cs.Font = new Font("Segoe UI", 9f); cs.Visible = !Tela.Uma; cs.Click += (s, e) => TrocarCasa(g); p.Controls.Add(cs); casas[g] = cs; dica.SetToolTip(cs, "Tela em que este jogo abre. Clique para mudar.");
      if (g.Arquivo != "") { var re = Botao("↺", new Rectangle(164, 162, 30, 34), Cinza); re.AccessibleName = "Restaurar gráficos"; re.Click += (s, e) => Restaurar(g); p.Controls.Add(re); dica.SetToolTip(re, "Restaurar os gráficos de antes do app"); }
      grade.Controls.Add(p);
    }
    grade.ResumeLayout();
  }
  void Aba(int i) { aba = i; mostrar = 24; abaPC.BackColor = i == 0 ? Cinza : Fundo; abaBaixar.BackColor = i == 1 ? Cinza : Fundo; if (i == 1) LerConta(false); Jogos(); Mostra(); }
  public void ExemploBaixar() { conta = Contas.ParaBaixar(); Aba(1); }
  void Aviso(string t) { grade.Controls.Add(new Label { Text = t, Bounds = new Rectangle(4, 20, 850, 60), ForeColor = Claro, Font = new Font("Segoe UI", 11) }); }
  void LerConta(bool denovo) {
    if (lendoConta || conta != null && !denovo) return; lendoConta = true;
    ThreadPool.QueueUserWorkItem(_ => { List<Titulo> l; try { l = Contas.ParaBaixar(); } catch (Exception x) { motor.Log("ERRO ao ler a conta: " + x.Message); l = new List<Titulo>(); } try { BeginInvoke((Action)(() => { conta = l; lendoConta = false; if (aba == 1) { Jogos(); Mostra(); } })); } catch (InvalidOperationException) { } });
  }
  // Jogos que a pessoa tem na loja e nao estao no PC. A loja abre a janela dela e faz o download.
  void ParaBaixar(Func<string, bool> bate) {
    if (conta == null) { Aviso("Lendo os jogos da sua conta..."); return; } abaBaixar.Text = "Para baixar (" + conta.Count + ")";
    if (conta.Count == 0) { Aviso("Não encontrei jogos para baixar. Entre na sua conta na Steam ou na Epic, abra a biblioteca e volte aqui."); return; }
    var l = conta.Where(x => bate(x.Nome)).OrderBy(x => pedidos.Contains(x.Id) ? 0 : 1).ToList(); if (l.Count == 0) { Aviso("Nenhum jogo com esse nome."); return; } int i = 0;
    foreach (var t in l.Take(mostrar)) {
      var x = t; var g = new Jogo("", "") { Titulo = x.Nome, Abrir = x.Loja == "Steam" ? "steam://rungameid/" + x.Id : null }; var p = new CartaoJogo(g) { Location = new Point(i % 4 * 220, i / 4 * 222), Tag = x.Nome.Substring(0, 1) }; i++;
      p.Controls.Add(new Label { Text = x.Nome, Bounds = new Rectangle(12, 106, 184, 22), Font = new Font("Segoe UI Semibold", 10.5f), AutoEllipsis = true, UseMnemonic = false }); var s = new Label { Bounds = new Rectangle(12, 128, 184, 20), Font = new Font("Segoe UI", 8.75f), ForeColor = Claro, AutoEllipsis = true }; p.Controls.Add(s); baixando[x] = s;
      var b = Botao("Baixar", new Rectangle(12, 162, 182, 34), Azul); b.Click += (o, e) => { Abrir(x.Instalar); pedidos.Add(x.Id); motor.Log("Pedido de download na " + x.Loja + ": " + x.Nome); Mostra(); }; p.Controls.Add(b); grade.Controls.Add(p);
    }
    if (l.Count > mostrar) { var m = Botao("Mostrar mais (" + (l.Count - mostrar) + ")", new Rectangle(0, (i + 3) / 4 * 222, 866, 44), Cinza); m.Click += (o, e) => { int y = -grade.AutoScrollPosition.Y; mostrar += 24; Jogos(); Mostra(); grade.AutoScrollPosition = new Point(0, y); }; grade.Controls.Add(m); }
  }
  void Andamento() {
    bool pronto = false; foreach (var k in baixando) { int a = k.Key.Loja == "Steam" ? Contas.Andamento(k.Key.Id) : -1; if (a >= 100) pronto = true;
      Txt(k.Value, a >= 0 ? "Baixando: " + a + "%" : pedidos.Contains(k.Key.Id) ? "Confirme na " + k.Key.Loja : k.Key.Min > 0 ? k.Key.Loja + "  ·  " + Ficha.Tempo(k.Key.Min) + " jogados" : k.Key.Loja); k.Value.ForeColor = a >= 0 ? Color.White : Claro; }
    if (pronto) LerConta(true);
  }
  [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string a, string b);
  public static void RolagemEscura(Control c) { SetWindowTheme(c.Handle, "DarkMode_Explorer", null); }
  [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);
  public static void BarraEscura(IntPtr h) { int um = 1; DwmSetWindowAttribute(h, 20, ref um, 4); }
  protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); BarraEscura(Handle); RolagemEscura(grade); }

  static Icon Desenho() {
    var bmp = new Bitmap(32, 32); using (var g = Graphics.FromImage(bmp)) {
      g.FillRectangle(Brushes.MediumSeaGreen, 2, 5, 28, 18); g.FillRectangle(Brushes.Black, 5, 8, 22, 12);
      g.FillRectangle(Brushes.MediumSeaGreen, 13, 23, 6, 4); g.FillRectangle(Brushes.MediumSeaGreen, 9, 27, 14, 2); }
    return Icon.FromHandle(bmp.GetHicon());
  }

  // Botao PS: a Game Bar obedece a este valor do Windows; a Steam tem a opcao dela.
  const string GB = @"Software\Microsoft\GameBar", NEXUS = "UseNexusForGameBarEnabled";
  public static bool PSnaGameBar() { using (var k = Registry.CurrentUser.OpenSubKey(GB)) return k == null || !0.Equals(k.GetValue(NEXUS, 1)); }
  void TrocarPS() {
    bool paraGB = !PSnaGameBar();
    if (MessageBox.Show(this, paraGB
        ? "Fazer o botão PS abrir a Game Bar?\n\nPara a Steam não abrir junto, vou abrir as configurações dela: em Controle, desligue a opção do botão guia que traz a Steam para a frente."
        : "Fazer o botão PS abrir só a Steam?\n\nA Game Bar continua abrindo com Win + G. Se você desligou a opção do botão guia na Steam, ligue de novo.",
        "TelaJogos", MessageBoxButtons.OKCancel) != DialogResult.OK) return;
    using (var k = Registry.CurrentUser.CreateSubKey(GB)) k.SetValue(NEXUS, paraGB ? 1 : 0, RegistryValueKind.DWord);
    motor.Log("Botao PS: " + (paraGB ? "Game Bar" : "Steam"));
    if (paraGB) Abrir("steam://open/settings/controller");
    Mostra();
  }
  void Abrir(string u) { try { Process.Start(new ProcessStartInfo(u) { UseShellExecute = true }); } catch (Exception x) { motor.Log("ERRO ao abrir " + u + ": " + x.Message); } }
  void GameBar() { Hide(); Abrir("ms-gamebar:"); }

  // Atalho global: mostra ou esconde a janela por cima do jogo (jogos em janela sem borda).
  [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
  [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
  protected override void WndProc(ref Message m) {
    if (m.Msg == 0x312 && m.WParam.ToInt32() == 2) Alternar();
    else if (m.Msg == 0x312 && m.WParam.ToInt32() == 3) AbrirConsole();
    else if (m.Msg == 0x312) { if (Visible) Hide(); else { Mostrar(); TopMost = true; } }
    base.WndProc(ref m);
  }

  const string RUN = @"Software\Microsoft\Windows\CurrentVersion\Run";
  public void Ligar(EventWaitHandle mostrar, bool comWindows) {
    var h = Handle; // cria a janela sem mostrar
    if (!RegisterHotKey(h, 1, 0x4000 | 2 | 4, 0x79)) motor.Log("AVISO: atalho Ctrl+Shift+F10 ja usado por outro programa");
    if (!RegisterHotKey(h, 2, 0x4000 | 2 | 4, 0x78)) motor.Log("AVISO: atalho Ctrl+Shift+F9 ja usado por outro programa");
    Application.ApplicationExit += (s, e) => { UnregisterHotKey(h, 1); UnregisterHotKey(h, 2); UnregisterHotKey(h, 3); };
    if (!RegisterHotKey(h, 3, 0x4000 | 2 | 4, 0x7A)) motor.Log("AVISO: atalho Ctrl+Shift+F11 ja usado por outro programa");
    var ped = new EventWaitHandle(false, EventResetMode.AutoReset, Pedido.SINAL); Pedido.Pegar(dir); // joga fora pedido velho
    ThreadPool.RegisterWaitForSingleObject(ped, (o, t) => { try { BeginInvoke((Action)Atender); } catch (InvalidOperationException) { } }, null, -1, false);
    tc.Tick += (s, e) => { if (abertosAntes == null || abertosAntes.Count > 0 || NoConsole()) { combo = 0; return; } combo = ctl.Combo() ? combo + 1 : 0; if (combo == 3) AbrirConsole(); }; tc.Start();
    VisibleChanged += (s, e) => { if (!Visible) TopMost = false; };
    var menu = new ContextMenuStrip(); menu.Items.Add("Abrir TelaJogos", null, (s, e) => Mostrar()); menu.Items.Add("Modo console", null, (s, e) => AbrirConsole()); menu.Items.Add("Abrir Game Bar", null, (s, e) => GameBar()); menu.Items.Add(new ToolStripSeparator()); menu.Items.Add(pausa);
    foreach (var o in opcoes) { var x = o; var mi = new ToolStripMenuItem(x.Texto); mi.Click += (s, e) => { x.Muda(); Mostra(); }; menu.Opening += (s, e) => mi.Checked = x.Valor(); menu.Items.Add(mi); }
    if (direto && comWindows && (DateTime.Now - Caixa.Boot()).TotalMinutes < 5) { var td = new System.Windows.Forms.Timer { Interval = 6000 }; td.Tick += (s, e) => { td.Dispose(); AbrirConsole(); }; td.Start(); } // so quando o PC acabou de ligar
    menu.Items.Add("Ver registro", null, (s, e) => Process.Start("notepad.exe", "\"" + Path.Combine(dir, "registro.txt") + "\""));
    menu.Items.Add("Sair", null, (s, e) => { sair = true; icone.Visible = false; Application.Exit(); });
    icone.Icon = Icon; icone.Text = "TelaJogos"; icone.ContextMenuStrip = menu; icone.Visible = true;
    icone.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) Mostrar(); };
    pausa.CheckedChanged += (s, e) => Mostra();
    ThreadPool.RegisterWaitForSingleObject(mostrar, (o, t) => { try { BeginInvoke((Action)Mostrar); } catch (InvalidOperationException) { } }, null, -1, false);
    tm.Tick += (s, e) => { try { Passo(); } catch (Exception x) { motor.Log("ERRO: " + x.Message); } };
    tm.Start(); motor.Log("App iniciado (versao 14)");
    var q = caixa.Conferir(Caixa.Boot());
    if (q != null) Avisar("O PC desligou sem encerrar", q, ToolTipIcon.Warning);
    Anotar(); VerDiscos(true);
    SystemEvents.SessionEnding += (s, e) => { tm.Stop(); caixa.Fim(); };
    Application.ApplicationExit += (s, e) => { tm.Stop(); turbo.Parar(); caixa.Fim(); };
  }
  // Na TV o Windows usa letras maiores e a janela pode nao caber: ai aparece a barra de rolagem.
  void Caber() {
    int cheia = ALTURA, borda = Height - ClientSize.Height, max = Screen.FromControl(this).WorkingArea.Height - borda;
    bool corta = cheia > max; AutoScroll = corta; ClientSize = new Size(corta ? LARGURA + SystemInformation.VerticalScrollBarWidth : LARGURA, corta ? max : cheia);
    if (corta) Top = Screen.FromControl(this).WorkingArea.Top;
  }
  void Guardar(string arq, bool sim) { try { File.WriteAllText(arq, sim ? "sim" : "nao"); } catch (Exception x) { motor.Log("ERRO: " + x.Message); } }
  public void Mostrar() {
    if (lista0 != string.Join("|", Programa.Instalados().Select(x => x.Nome).ToArray())) Jogos();
    if (!convidou && !File.Exists(Path.Combine(dir, "verificado.txt"))) { convidou = true; bool sim; using (var b = new BoasVindas()) sim = b.ShowDialog() == DialogResult.OK; Aparecer(); if (sim) Pagina(1); return; } // antes de tudo, conhecer o PC
    if (conta != null) LerConta(true); Aparecer();
  }
  void Aparecer() { Show(); WindowState = FormWindowState.Normal; Caber(); Activate(); Placa.Atualizar(); Mostra(); }
  void Avisar(string t, string x, ToolTipIcon i) { icone.ShowBalloonTip(5000, t, x, i); }
  bool Aberto(Jogo g) { return Programa.Aberto(g, procs); }

  // Tela para a qual o jogo deve estar pronto: a escolhida para ele, se ela estiver conectada.
  string Alvo(Jogo g) { return ligado && ligadas.Contains(g.Casa) ? g.Casa : atual; }
  string CasaOutro(string pasta) { string c; return telasOutros.TryGetValue(pasta, out c) ? c : Tela.TV; }
  Jogo Outro(string pasta) { Jogo g; if (!outros.TryGetValue(pasta, out g)) outros[pasta] = g = new Jogo(pasta, "") { Titulo = pasta, Casa = CasaOutro(pasta) }; if (g.Abrir == null) { var i = Programa.Instalados().FirstOrDefault(x => x.Nome == pasta); if (i != null) { g.Titulo = i.Titulo; g.Abrir = i.Abrir; } } return g; }
  void TrocarCasa(Jogo g) {
    g.Casa = g.Casa == Tela.TV ? Tela.LG : Tela.TV; if (!motor.Jogos.Contains(g)) telasOutros[g.Nome] = g.Casa;
    try { File.WriteAllLines(arqTelas, motor.Jogos.Select(x => x.Nome + "\t" + x.Casa).Concat(telasOutros.Select(x => x.Key + "\t" + x.Value)).ToArray()); } catch (Exception x) { motor.Log("ERRO: " + x.Message); }
    motor.Log(g.Nome + " agora abre em: " + Tela.NomeDe(g.Casa)); Mostra();
  }
  void TrocarAuto() {
    ligado = !ligado;
    try { File.WriteAllText(arqAuto, ligado ? "sim" : "nao"); } catch (Exception x) { motor.Log("ERRO: " + x.Message); }
    motor.Log("Troca automatica de tela: " + (ligado ? "ligada" : "desligada")); Mostra();
  }
  // Ctrl+Shift+F9: vai para a outra tela na hora, sem perguntar (serve para sair de uma tela preta).
  void Alternar() {
    if (trocando) return; var d = Tela.Atual() == Tela.TV ? Tela.LG : Tela.TV; auto.Esquecer();
    motor.Log("Atalho: " + Tela.NomeDe(d) + (Troca.Ir(d, false) != null ? "" : " FALHOU")); cand = null;
  }
  void VerDiscos(bool avisar) {
    ThreadPool.QueueUserWorkItem(_ => { try {
      var c = Saude.Corrompidos(); discoRuim = c.Count > 0;
      var bons = Saude.Consertados(Path.Combine(dir, "discos.txt"), c);
      if (bons.Count > 0) { motor.Log("DISCO CONSERTADO: " + string.Join(", ", bons.ToArray())); BeginInvoke((Action)(() => Avisar("O disco " + string.Join(", ", bons.ToArray()) + " foi consertado", "O Windows verificou e não encontrou mais erros.", ToolTipIcon.Info))); }
      if (c.Count == 0 || !avisar) return;
      motor.Log("DISCO COM ERROS: " + string.Join(", ", c.ToArray()));
      BeginInvoke((Action)(() => Avisar("O disco " + string.Join(", ", c.ToArray()) + " tem erros", "Copie o que for importante e reinicie o PC para o Windows consertar.", ToolTipIcon.Warning)));
    } catch (Exception e) { motor.Log("AVISO: nao consegui ver os discos: " + e.Message); } });
  }
  void Partidas(HashSet<Jogo> ab) {
    foreach (var g in ab) if (!partidas.ContainsKey(g)) partidas[g] = new Partida(g.Titulo, DateTime.Now);
    if (n % 15 == 0) foreach (var g in ab) if (g.Arquivo == "" && !unreal.ContainsKey(g)) { var u = Unreal.Aberto(Vigia.NomesDosOutros()); if (u != null) unreal[g] = u; }
    if (leitura != Placa.Leitura) { leitura = Placa.Leitura; foreach (var p in partidas.Values) p.Ler(Placa.Temp, Placa.Uso, Placa.Mem, Placa.MemTotal, Placa.Larg);
      quente = ab.Count > 0 && (Placa.Termico || Placa.Temp >= 87) ? quente + 1 : 0;
      if (quente == 3 && (DateTime.Now - avisoQuente).TotalMinutes > 30) { avisoQuente = DateTime.Now; motor.Log("AVISO placa quente: " + Placa.Texto); Avisar("A placa de vídeo está quente", Placa.Temp + " °C. Ela diminui a velocidade para se proteger e o FPS cai. Confira as ventoinhas e a poeira.", ToolTipIcon.Warning); } }
    foreach (var g in partidas.Keys.Where(k => !ab.Contains(k)).ToArray()) {
      if (grafLigado && partidas[g].Folga) folga.Add(g); else folga.Remove(g);
      if (grafLigado && (partidas[g].NoLimite || folga.Contains(g)) && (g.Degraus.Count > 0 || unreal.ContainsKey(g))) aliviar[g] = DateTime.Now.AddSeconds(20); // espera o jogo terminar de gravar
      var r = partidas[g].Fim(DateTime.Now); partidas.Remove(g); if (r == null) continue;
      try { File.AppendAllText(Path.Combine(dir, "partidas.txt"), DateTime.Now.ToString("dd/MM HH:mm") + "  " + r + "\r\n", System.Text.Encoding.UTF8); } catch (IOException) { }
      Avisar("Resumo da partida", r, ToolTipIcon.Info);
    }
  }

  // Ao abrir um jogo: algum outro programa esta ocupando muito o processador?
  void VerPesado(Jogo g) {
    var meus = Vigia.NomesDosOutros();
    ThreadPool.QueueUserWorkItem(_ => { try {
      var p = Vigia.MaisPesado(5000, x => meus.Contains(x) || motor.Jogos.Any(j => Programa.Aberto(j, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { x })));
      if (p.Value < 25) return; motor.Log(p.Key + " usando " + p.Value + "% do processador com " + g.Titulo + " aberto");
      BeginInvoke((Action)(() => Avisar("Tem programa pesado aberto", p.Key + " está usando " + p.Value + "% do processador. O FPS de " + g.Titulo + " pode cair até ele terminar.", ToolTipIcon.Warning)));
    } catch (Exception e) { motor.Log("AVISO: nao medi o processador: " + e.Message); } });
  }

  void Anotar() {
    var ab = (abertosAntes ?? new HashSet<Jogo>()).Select(g => g.Titulo).ToArray();
    caixa.Bater(ab.Length == 0 ? "nenhum jogo da lista aberto" : string.Join(", ", ab) + " aberto. " + Placa.Texto);
  }
  void Erros(int disco, int video) { // vem de outra linha de execucao
    VerDiscos(false);
    motor.Log("ERROS DO WINDOWS: disco " + disco + ", video " + video);
    try { BeginInvoke((Action)(() => {
      if ((DateTime.Now - avisoErro).TotalMinutes < 60) return; avisoErro = DateTime.Now;
      Avisar(disco > 0 ? "O Windows registrou erro em um disco" : "O driver de vídeo registrou um erro", disco > 0 ? "Veja em Meu PC qual é. Confira se seus arquivos importantes têm cópia." : "Se o jogo travou agora, foi provavelmente por isso.", ToolTipIcon.Warning);
    })); } catch (InvalidOperationException) { }
  }

  void Passo() {
    n++;
    if (n % 30 == 0) Anotar();
    if (n % 300 == 0) caixa.Olhar(Erros);
    if (trocando) return;
    var t = Tela.Atual();
    if (t == null || t != cand) { cand = t; return; } // espera a tela estabilizar
    bool nova = t != atual;
    if (nova) { atual = t; motor.Log("Tela em uso: " + Tela.NomeDe(t)); icone.Text = "TelaJogos - " + Tela.NomeDe(t); }
    try { var avs = som.Passo(t, somLigado && !pausa.Checked); if (avs != null) Avisar("Som na TV", avs, ToolTipIcon.Warning); } catch (Exception x) { motor.Log("ERRO som: " + x.Message); }
    if (nova || n % 10 == 0) ligadas = Troca.Conectadas();
    {
      var foto = Vigia.Foto(); procs = new HashSet<string>(foto.Values, StringComparer.OrdinalIgnoreCase); var ab = new HashSet<Jogo>(motor.Jogos.Where(Aberto)); foreach (var p in Vigia.Outros(foto)) if (p != "JogoTeste") ab.Add(Outro(p));
      if (abertosAntes != null) foreach (var g in ab) if (!abertosAntes.Contains(g)) { VerPesado(g); break; }
      if (daVez == null || !ab.Contains(daVez)) daVez = ab.FirstOrDefault() ?? daVez;
      auto.Destino = ligado && daVez != null ? daVez.Casa : null;
      var av = auto.Passo(t, ab.Count > 0, pausa.Checked); if (av != null) Avisar("Troca de tela", av, ToolTipIcon.Warning);
      Partidas(ab); turbo.Passo(ab.Count > 0 && turboLigado && !pausa.Checked, ab, foto); VoltarAoConsole(ab, t);
      if (!pausa.Checked) {
        foreach (var g in ab) if (abertosAntes != null && !abertosAntes.Contains(g) && motor.Pendente(g, Alvo(g))) {
          motor.Log(g.Nome + " abriu antes do ajuste");
          Avisar(g.Titulo + " abriu antes do ajuste", "Feche e abra de novo para usar os gráficos certos.", ToolTipIcon.Warning);
        }
        foreach (var g in aliviar.Where(x => x.Value < DateTime.Now && !ab.Contains(x.Key)).Select(x => x.Key).ToArray()) { aliviar.Remove(g);
          try { JogoUnreal u; var q = unreal.TryGetValue(g, out u) ? folga.Contains(g) ? Unreal.Subir(dir, u) : Unreal.Aliviar(dir, u) : folga.Contains(g) ? motor.Subir(g, Alvo(g)) : motor.Aliviar(g, Alvo(g)); if (u != null && q != null) motor.Log(g.Nome + (folga.Contains(g) ? ": subi " : ": baixei ") + q);
            if (q != null) Avisar(folga.Contains(g) ? "Gráficos melhores em " + g.Titulo : "Gráficos mais leves em " + g.Titulo, (folga.Contains(g) ? "A placa estava sobrando. Subi um pouco: " : "A placa ficou no limite. Baixei um pouco: ") + q + ". Vale para a próxima vez.", ToolTipIcon.Info); } catch (Exception x) { motor.Log("ERRO ao aliviar " + g.Nome + ": " + x.Message); } }
        // so abre os arquivos quando algo mudou, ou a cada 30 s
        var agora = string.Join("|", motor.Jogos.Select(g => Alvo(g) + ab.Contains(g)).ToArray());
        var r = agora != chave || n % 30 == 0 ? motor.Rodada(Alvo, g => ab.Contains(g)) : new List<string>(); chave = agora;
        if (r.Count > 0) Avisar("Gráficos ajustados", string.Join(", ", r.ToArray()), ToolTipIcon.Info);
      }
      abertosAntes = ab;
    }
    if (Visible ? n % 3 == 0 : abertosAntes.Count > 0 && n % 10 == 0) Placa.Atualizar();
    if (Placa.Ruim && !avisouPlaca) {
      avisouPlaca = true; motor.Log("AVISO placa: " + Placa.Texto);
      Avisar("A conexão da placa de vídeo caiu", "Ela está abaixo de x8 e o FPS vai cair. Pode ser mau contato de novo.", ToolTipIcon.Warning);
    } else if (!Placa.Ruim) avisouPlaca = false;
    if (Visible && (nova || n % 3 == 0)) Mostra();
  }

  static void Txt(Control c, string s) { if (c.Text != s) c.Text = s; }
  public void Mostra() {
    if (atual != null) Txt(aviso, pausa.Checked ? "Pausado: não estou ajustando nada." : "Usando " + Tela.Frase(atual) + "." + (Tela.Uma ? "" : " Cada jogo abre na tela dele."));
    bLG.BackColor = atual == Tela.LG ? Verde : Cinza; bTV.BackColor = atual == Tela.TV ? Verde : Cinza;
    foreach (var o in opcoes) if (o.C != null) o.C.Checked = o.Valor();
    bLG.ForeColor = atual == Tela.LG ? Color.White : Claro; bTV.ForeColor = atual == Tela.TV ? Color.White : Claro; navs[1].Alerta = discoRuim;
    if (aba == 1) Andamento();
    foreach (var k in sit) {
      var alvo = Alvo(k.Key); var cb = casas[k.Key]; Txt(cb, Tela.Curto(k.Key.Casa)); cb.ForeColor = ligado ? Color.White : Color.Gray;
      if (k.Key.Arquivo == "") { Txt(k.Value, abertosAntes != null && abertosAntes.Contains(k.Key) ? "Aberto" : "Turbo e tela certa"); continue; }
      string res = motor.Resolucao(k.Key), s;
      if (res == null) s = "Configuração não encontrada";
      else if (Aberto(k.Key)) s = "Aberto  ·  " + res + (motor.Pendente(k.Key, alvo) ? "  ·  ajusto ao fechar" : "");
      else s = motor.Pendente(k.Key, alvo) ? "A ajustar  ·  " + res : "Pronto para " + Tela.Curto(alvo) + "  ·  " + res;
      Txt(k.Value, s);
    }
    Txt(bPS, "Botão PS abre: " + (PSnaGameBar() ? "Game Bar" : "só a Steam"));
    var q = caixa.Ultima(); Txt(queda, q == null ? "Nenhum congelamento registrado pelo app até agora." : "Último desligamento inesperado: " + q);
    bool leu = Placa.Leitura > 0; Txt(grau, leu ? Placa.Temp > 0 ? Placa.Temp + " °C" : Placa.Uso + "%" : "-"); grau.ForeColor = Placa.Temp >= 85 ? Color.Orange : Color.White;
    Txt(placa, leu ? string.Format("Placa: {0}% de uso\r\nMemória: {1:0.0} de {2:0.0} GB{3}", Placa.Uso, Placa.Mem / 1024.0, Placa.MemTotal / 1024.0, turbo.Ativo ? "\r\nTurbo ligado" : "") : "Lendo a placa..."); placa.ForeColor = Placa.Ruim ? Color.Orange : Claro;
  }
  public void Exemplo(string t) { atual = t; Mostra(); }

  // Modo console: a tela de inicio e outro programa; aqui chegam os pedidos dela.
  bool NoConsole() { try { return console != null && !console.HasExited; } catch (InvalidOperationException) { return false; } }
  void AbrirConsole() {
    if (NoConsole() || abertosAntes != null && abertosAntes.Count > 0) return; Hide();
    try { console = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--console") { UseShellExecute = false }); motor.Log("Modo console aberto"); } catch (Exception x) { motor.Log("ERRO modo console: " + x.Message); }
  }
  void Atender() {
    var p = Pedido.Pegar(dir); if (p == null) return;
    if (p[0] == "alternar") Alternar(); else if (p[0] == "desistir") doConsole = null;
    else if (p.Length > 1) {
      var g = motor.Jogos.FirstOrDefault(x => x.Nome == p[1]) ?? (Programa.Instalados().Any(x => x.Nome == p[1]) ? Outro(p[1]) : null); if (g == null) { motor.Log("Pedido desconhecido: " + p[1]); return; }
      if (p[0] == "casa") TrocarCasa(g);
      else if (p[0] == "jogar") { int id; if (g.Abrir == null && p.Length > 2 && int.TryParse(p[2], out id)) g.Abrir = "steam://rungameid/" + id; doConsole = g; consolePediu = DateTime.Now; consoleViu = false; semJogo = 0; consoleTela = Tela.Atual(); Jogar(g); }
    }
  }
  // Fechou o jogo aberto pelo modo console: volta para a tela de inicio, depois que a imagem voltar para a tela certa.
  void VoltarAoConsole(HashSet<Jogo> ab, string t) {
    if (doConsole == null) return; if (ab.Count > 0) { if (ab.Contains(doConsole)) consoleViu = true; semJogo = 0; return; }
    if (!consoleViu && !NoConsole() && (DateTime.Now - consolePediu).TotalMinutes > 5) { doConsole = null; return; } // o jogo nunca abriu
    if (consoleViu && ++semJogo >= (t == consoleTela ? 5 : 20)) { doConsole = null; abertosAntes = ab; AbrirConsole(); }
  }

  void Jogar(Jogo g) {
    var t = Tela.Atual(); procs = Programa.Processos();
    if (t != null && !pausa.Checked) { atual = cand = t; ligadas = Troca.Conectadas(); var alvo = Alvo(g); daVez = g; auto.Destino = ligado ? g.Casa : null;
      motor.Rodada(Alvo, Aberto); // primeiro os graficos, depois a tela
      if (!Aberto(g)) { var av = auto.Preparar(t); if (av != null) Avisar("Troca de tela", av, ToolTipIcon.Warning); else if (alvo != t) { cand = null; Thread.Sleep(1500); } }
    }
    try { Process.Start(new ProcessStartInfo(g.Onde != null ? g.Onde() : g.Abrir, g.Args ?? "") { UseShellExecute = true, WorkingDirectory = File.Exists(g.Abrir) ? Path.GetDirectoryName(g.Abrir) : "" }); motor.Log("Abrindo " + g.Nome); }
    catch (Exception x) { motor.Log("ERRO ao abrir " + g.Nome + ": " + x.Message); MessageBox.Show(this, "Não consegui abrir " + g.Titulo + ".\n" + x.Message, "TelaJogos"); }
    Mostra();
  }

  void Restaurar(Jogo g) {
    procs = Programa.Processos();
    if (Aberto(g)) { MessageBox.Show(this, "Feche " + g.Titulo + " primeiro.", "TelaJogos"); return; }
    if (MessageBox.Show(this, "Voltar os gráficos de " + g.Titulo + " para como estavam quando instalei o app?\n\nOs ajustes guardados deste jogo, nas duas telas, serão substituídos.", "TelaJogos", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
    try { motor.Restaurar(g, Alvo(g)); } catch (Exception x) { motor.Log("ERRO " + g.Nome + ": " + x.Message); MessageBox.Show(this, x.Message, "TelaJogos"); }
    Mostra();
  }

  void Trocar(string dest) {
    if (dest == Tela.Atual() || trocando) return;
    procs = Programa.Processos();
    var ab = motor.Jogos.Where(Aberto).Select(g => g.Titulo).ToArray();
    if (ab.Length > 0 && MessageBox.Show(this, string.Join(", ", ab) + " está aberto. Trocar de tela mesmo assim?", "TelaJogos", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
    trocando = true; auto.Esquecer();
    try {
      var volta = Troca.Ir(dest, false);
      if (volta == null) { MessageBox.Show(this, "Não consegui trocar. Veja se " + Tela.NomeDe(dest) + " está ligada e conectada, ou use Win + P.", "TelaJogos"); return; }
      motor.Log("Troca pedida: " + Tela.NomeDe(dest));
      using (var c = new Confirma(Tela.NomeDe(dest))) if (c.ShowDialog() != DialogResult.OK) { bool ok = volta(); motor.Log("Troca desfeita: " + (ok ? "ok" : "FALHOU")); }
    } finally { trocando = false; cand = null; }
    CenterToScreen();
  }
}
