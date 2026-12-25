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
  public Image Capa; public string Letra; public Cartao() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); }
  protected override void OnPaintBackground(PaintEventArgs e) {
    Forma.Fundo(this, e.Graphics); using (var p = Forma.Redondo(new RectangleF(0, 0, Width - 1, Height - 1), 10)) using (var b = new SolidBrush(BackColor)) e.Graphics.FillPath(b, p);
    var r = new Rectangle(8, 6, 32, Height - 12);
    if (Capa == null && Letra != null) { using (var p = Forma.Redondo(r, 4)) using (var b = new SolidBrush(Janela.Cinza)) e.Graphics.FillPath(b, p); using (var f = new Font("Segoe UI Semibold", 14f)) TextRenderer.DrawText(e.Graphics, Letra, f, r, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding); }
    if (Capa == null) return; e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
    if (Capa.Width == Capa.Height) e.Graphics.DrawImage(Capa, new Rectangle(8, (Height - 32) / 2, 32, 32)); else using (var p = Forma.Redondo(r, 4)) { e.Graphics.SetClip(p); e.Graphics.DrawImage(Capa, r); e.Graphics.ResetClip(); }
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
  readonly Label tela, aviso, placa, queda, grau, ultimaPartida; readonly Caixa caixa; DateTime avisoErro; readonly Button bTV, bLG, bPS, bSaude; readonly List<Opcao> opcoes = new List<Opcao>(); bool direto, grafLigado = true; readonly string arqGraf; readonly Dictionary<Jogo, DateTime> aliviar = new Dictionary<Jogo, DateTime>();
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
    opcoes.Add(new Opcao { Texto = "Baixar gráficos se pesar demais", Valor = () => grafLigado, Muda = () => { grafLigado = !grafLigado; Guardar(arqGraf, grafLigado); } });
    opcoes.Add(new Opcao { Texto = "Ligar o PC no modo console", Valor = () => direto, Muda = () => { direto = !direto; Guardar(arqDireto, direto); } });
    ClientSize = new Size(LARGURA, Cheia());
    tela = new Label { Bounds = new Rectangle(22, 18, 580, 38), Font = new Font("Segoe UI Semibold", 19), Text = "Verificando a tela..." };
    aviso = new Label { Bounds = new Rectangle(24, 58, 580, 22), ForeColor = Claro, Text = "" };
    bLG = Botao("Monitor LG", new Rectangle(DIR, 28, 146, 42), Cinza); bLG.Click += (s, e) => Trocar(Tela.LG);
    bTV = Botao("TV Philips", new Rectangle(DIR + 154, 28, 146, 42), Cinza); bTV.Click += (s, e) => Trocar(Tela.TV);
    Controls.AddRange(new Control[] { tela, aviso, bLG, bTV });
    var dica = new ToolTip(); int y = TOPO; var meio = new Font("Segoe UI Semibold", 11f); var peq = new Font("Segoe UI", 9f);
    foreach (var j in m.Jogos) {
      var g = j; var p = new Cartao { Bounds = new Rectangle(24, y, 596, PASSO - 8), BackColor = Linha, Capa = Miniatura(g), Letra = g.Titulo.Substring(0, 1) }; y += PASSO;
      p.Controls.Add(new Label { Text = g.Titulo, Bounds = new Rectangle(50, 7, 300, 22), Font = meio });
      var l = new Label { Bounds = new Rectangle(50, 29, 300, 18), Font = peq, ForeColor = Claro, AutoEllipsis = true }; p.Controls.Add(l); sit[g] = l;
      var re = Botao("Restaurar", new Rectangle(354, 11, 78, 32), Linha); re.Font = peq; re.ForeColor = Claro; re.Click += (s, e) => Restaurar(g); p.Controls.Add(re); dica.SetToolTip(re, "Volta os gráficos para como estavam quando o app foi instalado");
      var cs = Botao("", new Rectangle(436, 11, 66, 32), Cinza); cs.Click += (s, e) => TrocarCasa(g); p.Controls.Add(cs); casas[g] = cs; dica.SetToolTip(cs, "Tela em que este jogo abre. Clique para mudar.");
      if (g.Abrir != null) { var b = Botao("Jogar", new Rectangle(510, 11, 76, 32), Azul); b.Click += (s, e) => Jogar(g); p.Controls.Add(b); }
      Controls.Add(p);
    }
    var po = new Cartao { Bounds = new Rectangle(24, y, 596, PASSO - 8), BackColor = Linha }; y += PASSO;
    po.Controls.Add(new Label { Text = "Outros jogos da Steam", Bounds = new Rectangle(14, 7, 400, 22), Font = meio });
    po.Controls.Add(new Label { Text = "Trocam de tela sozinhos, sem mexer nos gráficos.", Bounds = new Rectangle(14, 29, 400, 18), Font = peq, ForeColor = Claro });
    var bo = Botao("Escolher telas", new Rectangle(436, 11, 150, 32), Cinza); bo.Click += (s, e) => MenuOutros(bo); po.Controls.Add(bo); Controls.Add(po);
    // coluna da direita
    var bCon = Botao("Abrir modo console", new Rectangle(DIR, TOPO, 300, 58), Azul); bCon.Font = new Font("Segoe UI Semibold", 13f); bCon.Click += (s, e) => AbrirConsole(); Controls.Add(bCon);
    Controls.Add(new Label { Text = "No controle: segure Create + Options", Bounds = new Rectangle(DIR, TOPO + 62, 300, 20), Font = peq, ForeColor = Claro, TextAlign = ContentAlignment.MiddleCenter });
    var pa = new Cartao { Bounds = new Rectangle(DIR, TOPO + 92, 300, 14 + opcoes.Count * 36 + 46), BackColor = Linha }; int ya = 8;
    foreach (var o in opcoes) { var x = o; x.C = new Chavinha { Text = x.Texto, Bounds = new Rectangle(16, ya, 270, 34), Font = new Font("Segoe UI", 9.5f), ForeColor = Color.White }; x.C.Click += (s, e) => { x.Muda(); Mostra(); }; pa.Controls.Add(x.C); ya += 36; }
    bPS = Botao("", new Rectangle(12, ya + 4, 276, 34), Cinza); bPS.Font = new Font("Segoe UI", 9.5f); bPS.Click += (s, e) => TrocarPS(); pa.Controls.Add(bPS); Controls.Add(pa); int yb = pa.Bottom + 10;
    bSaude = Botao("Saúde do PC", new Rectangle(DIR, yb, 146, 38), Cinza); bSaude.Click += (s, e) => { using (var f = new JanelaSaude(dir)) f.ShowDialog(this); }; Controls.Add(bSaude);
    var bGB = Botao("Game Bar", new Rectangle(DIR + 154, yb, 146, 38), Cinza); bGB.Click += (s, e) => GameBar(); Controls.Add(bGB);
    var pp = new Cartao { Bounds = new Rectangle(DIR, yb + 48, 300, y - 8 - yb - 48), BackColor = Linha };
    pp.Controls.Add(new Label { Text = "Placa de vídeo", Bounds = new Rectangle(14, 8, 270, 20), Font = new Font("Segoe UI Semibold", 9.5f) });
    grau = new Label { Bounds = new Rectangle(9, 28, 110, 44), Font = new Font("Segoe UI Semibold", 21f), Text = "-" }; pp.Controls.Add(grau);
    placa = new Label { Bounds = new Rectangle(122, 30, 170, 40), ForeColor = Claro, Font = peq, Text = "Lendo...", TextAlign = ContentAlignment.MiddleLeft }; pp.Controls.Add(placa);
    pp.Controls.Add(new Label { Text = "Última partida", Bounds = new Rectangle(14, 82, 270, 20), Font = new Font("Segoe UI Semibold", 9.5f) });
    ultimaPartida = new Label { Bounds = new Rectangle(14, 102, 276, 52), ForeColor = Claro, Font = peq, AutoEllipsis = true }; pp.Controls.Add(ultimaPartida); Controls.Add(pp);
    queda = new Label { Bounds = new Rectangle(24, y + 4, 400, 20), ForeColor = Claro, Font = peq, AutoEllipsis = true }; Controls.Add(queda);
    Controls.Add(new Label { Text = "Ctrl+Shift:  F9 troca a tela  ·  F10 esta janela  ·  F11 modo console", Bounds = new Rectangle(430, y + 4, 526, 20), ForeColor = Claro, Font = peq, TextAlign = ContentAlignment.TopRight });
    Icon = Desenho(); FormClosing += (s, e) => { if (!sair && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); } };
  }

  const int LARGURA = 980, DIR = 656, TOPO = 100, PASSO = 62;
  int Cheia() { return TOPO + (motor.Jogos.Count + 1) * PASSO + 38; }
  static Image Miniatura(Jogo g) {
    try { var f = Ficha.CapaDe(g); if (f != null) using (var i = Image.FromFile(f)) return new Bitmap(i, 96, 144); // copia: nao prende o arquivo da Steam
      var exe = g.Onde != null ? g.Onde() : g.Abrir; if (File.Exists(exe)) using (var i = Icon.ExtractAssociatedIcon(exe)) return i.ToBitmap(); } catch (Exception) { } // sem arte: fica so o nome
    return null;
  }
  [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);
  public static void BarraEscura(IntPtr h) { int um = 1; DwmSetWindowAttribute(h, 20, ref um, 4); }
  protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); BarraEscura(Handle); }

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
    var ini = new ToolStripMenuItem("Abrir junto com o Windows");
    using (var k = Registry.CurrentUser.OpenSubKey(RUN)) ini.Checked = k != null && k.GetValue("TelaJogos") != null;
    ini.Click += (s, e) => { using (var k = Registry.CurrentUser.OpenSubKey(RUN, true)) { if (ini.Checked) k.DeleteValue("TelaJogos", false); else k.SetValue("TelaJogos", "\"" + Application.ExecutablePath + "\" --minimizado"); } ini.Checked = !ini.Checked; };
    menu.Items.Add(ini);
    foreach (var o in opcoes) { var x = o; var mi = new ToolStripMenuItem(x.Texto); mi.Click += (s, e) => { x.Muda(); Mostra(); }; menu.Opening += (s, e) => mi.Checked = x.Valor(); menu.Items.Add(mi); }
    if (direto && comWindows && (DateTime.Now - Caixa.Boot()).TotalMinutes < 5) { var td = new System.Windows.Forms.Timer { Interval = 6000 }; td.Tick += (s, e) => { td.Dispose(); AbrirConsole(); }; td.Start(); } // so quando o PC acabou de ligar
    menu.Items.Add("Ver registro", null, (s, e) => Process.Start("notepad.exe", "\"" + Path.Combine(dir, "registro.txt") + "\""));
    menu.Items.Add("Sair", null, (s, e) => { sair = true; icone.Visible = false; Application.Exit(); });
    icone.Icon = Icon; icone.Text = "TelaJogos"; icone.ContextMenuStrip = menu; icone.Visible = true;
    icone.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) Mostrar(); };
    pausa.CheckedChanged += (s, e) => Mostra();
    ThreadPool.RegisterWaitForSingleObject(mostrar, (o, t) => { try { BeginInvoke((Action)Mostrar); } catch (InvalidOperationException) { } }, null, -1, false);
    tm.Tick += (s, e) => { try { Passo(); } catch (Exception x) { motor.Log("ERRO: " + x.Message); } };
    tm.Start(); motor.Log("App iniciado (versao 12)");
    var q = caixa.Conferir(Caixa.Boot());
    if (q != null) Avisar("O PC desligou sem encerrar", q, ToolTipIcon.Warning);
    Anotar(); VerDiscos(true);
    SystemEvents.SessionEnding += (s, e) => { tm.Stop(); caixa.Fim(); };
    Application.ApplicationExit += (s, e) => { tm.Stop(); turbo.Parar(); caixa.Fim(); };
  }
  // Na TV o Windows usa letras maiores e a janela pode nao caber: ai aparece a barra de rolagem.
  void Caber() {
    int cheia = Cheia(), borda = Height - ClientSize.Height, max = Screen.FromControl(this).WorkingArea.Height - borda;
    bool corta = cheia > max; AutoScroll = corta; ClientSize = new Size(corta ? LARGURA + SystemInformation.VerticalScrollBarWidth : LARGURA, corta ? max : cheia);
    if (corta) Top = Screen.FromControl(this).WorkingArea.Top;
  }
  void Guardar(string arq, bool sim) { try { File.WriteAllText(arq, sim ? "sim" : "nao"); } catch (Exception x) { motor.Log("ERRO: " + x.Message); } }
  void Mostrar() { Show(); WindowState = FormWindowState.Normal; Caber(); Activate(); Placa.Atualizar(); Mostra(); }
  void Avisar(string t, string x, ToolTipIcon i) { icone.ShowBalloonTip(5000, t, x, i); }
  bool Aberto(Jogo g) { return Programa.Aberto(g, procs); }

  // Tela para a qual o jogo deve estar pronto: a escolhida para ele, se ela estiver conectada.
  string Alvo(Jogo g) { return ligado && ligadas.Contains(g.Casa) ? g.Casa : atual; }
  string CasaOutro(string pasta) { string c; return telasOutros.TryGetValue(pasta, out c) ? c : Tela.TV; }
  Jogo Outro(string pasta) { Jogo g; if (!outros.TryGetValue(pasta, out g)) outros[pasta] = g = new Jogo(pasta, "") { Titulo = pasta, Casa = CasaOutro(pasta) }; return g; }
  void MenuOutros(Control b) {
    var m = new ContextMenuStrip(); var l = Programa.OutrosInstalados(); if (l.Count == 0) m.Items.Add("Nenhum outro jogo da Steam encontrado").Enabled = false;
    foreach (var x in l) { var p = x; m.Items.Add(p.Replace("&", "&&") + "   -   " + (CasaOutro(p) == Tela.TV ? "TV" : "LG 100 Hz"), null, (s, e) => { var g = Outro(p); TrocarCasa(g); BeginInvoke((Action)(() => MenuOutros(b))); }); }
    m.Closed += (s, e) => BeginInvoke((Action)m.Dispose); m.Show(b, new Point(0, b.Height));
  }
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
    if (leitura != Placa.Leitura) { leitura = Placa.Leitura; foreach (var p in partidas.Values) p.Ler(Placa.Temp, Placa.Uso, Placa.Mem, Placa.MemTotal, Placa.Larg);
      quente = ab.Count > 0 && (Placa.Termico || Placa.Temp >= 87) ? quente + 1 : 0;
      if (quente == 3 && (DateTime.Now - avisoQuente).TotalMinutes > 30) { avisoQuente = DateTime.Now; motor.Log("AVISO placa quente: " + Placa.Texto); Avisar("A placa de vídeo está quente", Placa.Temp + " °C. Ela diminui a velocidade para se proteger e o FPS cai. Confira as ventoinhas e a poeira.", ToolTipIcon.Warning); } }
    foreach (var g in partidas.Keys.Where(k => !ab.Contains(k)).ToArray()) {
      if (grafLigado && partidas[g].NoLimite && g.Degraus.Count > 0) aliviar[g] = DateTime.Now.AddSeconds(20); // espera o jogo terminar de gravar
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
      Avisar(disco > 0 ? "O Windows registrou erro em um disco" : "O driver de vídeo registrou um erro", disco > 0 ? "Veja em Saúde do PC qual é. Confira se seus arquivos importantes têm cópia." : "Se o jogo travou agora, foi provavelmente por isso.", ToolTipIcon.Warning);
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
          try { var q = motor.Aliviar(g, Alvo(g)); if (q != null) Avisar("Gráficos mais leves em " + g.Titulo, "A placa ficou no limite. Baixei um pouco: " + q + ". Vale para a próxima vez.", ToolTipIcon.Info); } catch (Exception x) { motor.Log("ERRO ao aliviar " + g.Nome + ": " + x.Message); } }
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
    if (atual != null) Txt(tela, "Usando " + (atual == Tela.TV ? "a TV Philips" : atual == Tela.LG ? "o monitor LG" : Tela.NomeDe(atual)));
    Txt(aviso, pausa.Checked ? "Pausado: não estou ajustando nada." : "Cada jogo abre na tela dele, com os gráficos dela.");
    bLG.BackColor = atual == Tela.LG ? Verde : Cinza; bTV.BackColor = atual == Tela.TV ? Verde : Cinza;
    foreach (var o in opcoes) if (o.C != null) o.C.Checked = o.Valor();
    bLG.ForeColor = atual == Tela.LG ? Color.White : Claro; bTV.ForeColor = atual == Tela.TV ? Color.White : Claro; bSaude.BackColor = discoRuim ? Color.FromArgb(170, 95, 20) : Cinza; Txt(bSaude, discoRuim ? "Saúde do PC: ver aviso" : "Saúde do PC");
    foreach (var k in sit) {
      var alvo = Alvo(k.Key); var cb = casas[k.Key]; Txt(cb, k.Key.Casa == Tela.TV ? "TV" : "LG"); cb.ForeColor = ligado ? Color.White : Color.Gray;
      string res = motor.Resolucao(k.Key), s;
      if (res == null) s = "Configuração não encontrada";
      else if (Aberto(k.Key)) s = "Aberto  ·  " + res + (motor.Pendente(k.Key, alvo) ? "  ·  ajusto quando você fechar" : "");
      else s = motor.Pendente(k.Key, alvo) ? "Ainda não ajustado  ·  " + res : "Pronto para " + Tela.NomeDe(alvo) + "  ·  " + res;
      Txt(k.Value, s);
    }
    Txt(bPS, "Botão PS abre: " + (PSnaGameBar() ? "Game Bar" : "só a Steam"));
    var q = caixa.Ultima(); Txt(queda, q == null ? "Nenhum congelamento registrado pelo app até agora." : "Último desligamento inesperado: " + q);
    bool leu = Placa.Leitura > 0; Txt(grau, leu ? Placa.Temp + " °C" : "-"); grau.ForeColor = Placa.Temp >= 85 ? Color.Orange : Color.White;
    Txt(placa, leu ? string.Format("uso {0}%  ·  conexão x{1}{2}\r\nmemória {3:0.0} de {4:0.0} GB", Placa.Uso, Placa.Larg, turbo.Ativo ? "  ·  turbo" : "", Placa.Mem / 1024.0, Placa.MemTotal / 1024.0) : Placa.Texto.Replace("Placa de vídeo: ", ""));
    try { var fp = Path.Combine(dir, "partidas.txt"); Txt(ultimaPartida, File.Exists(fp) ? File.ReadAllLines(fp, System.Text.Encoding.UTF8).LastOrDefault(x => x.Length > 0) ?? "" : "Nenhuma ainda."); } catch (IOException) { } placa.ForeColor = Placa.Ruim ? Color.Orange : Claro;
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
      var g = motor.Jogos.FirstOrDefault(x => x.Nome == p[1]) ?? (Programa.OutrosInstalados().Contains(p[1]) ? Outro(p[1]) : null); if (g == null) { motor.Log("Pedido desconhecido: " + p[1]); return; }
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
    try { Process.Start(new ProcessStartInfo(g.Onde != null ? g.Onde() : g.Abrir, g.Args ?? "") { UseShellExecute = true }); motor.Log("Abrindo " + g.Nome); }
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
