using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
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

class Janela : Form {
  public static readonly Color Fundo = Color.FromArgb(24, 26, 32), Linha = Color.FromArgb(36, 39, 48), Verde = Color.FromArgb(38, 140, 90), Cinza = Color.FromArgb(62, 66, 80), Claro = Color.FromArgb(178, 184, 198);
  readonly Motor motor; readonly string dir;
  readonly Label tela, aviso, placa, queda; readonly Caixa caixa; DateTime avisoErro; readonly Button bTV, bLG, bPS, bAuto, bSaude;
  readonly Auto auto; readonly Dictionary<Jogo, Partida> partidas = new Dictionary<Jogo, Partida>(); HashSet<string> ligadas = new HashSet<string>(); int leitura; volatile bool discoRuim; readonly string arqAuto, arqTelas; bool ligado = true; Jogo daVez; readonly Dictionary<Jogo, Button> casas = new Dictionary<Jogo, Button>();
  readonly Dictionary<Jogo, Label> sit = new Dictionary<Jogo, Label>();
  readonly NotifyIcon icone = new NotifyIcon(); readonly ToolStripMenuItem pausa = new ToolStripMenuItem("Pausar") { CheckOnClick = true };
  readonly System.Windows.Forms.Timer tm = new System.Windows.Forms.Timer { Interval = 1000 };
  readonly Dictionary<string, Jogo> outros = new Dictionary<string, Jogo>(); readonly Dictionary<string, string> telasOutros = new Dictionary<string, string>(); string chave;
  readonly Turbo turbo; readonly Controle ctl = new Controle { Espera = 10 }; readonly System.Windows.Forms.Timer tc = new System.Windows.Forms.Timer { Interval = 350 }; int combo, semJogo; Jogo doConsole; bool consoleViu; string consoleTela; Process console; DateTime consolePediu; readonly string arqTurbo, arqDireto; bool turboLigado = true;
  readonly Som som; readonly string arqSom; bool somLigado = true;
  string atual, cand; HashSet<string> procs = new HashSet<string>(); HashSet<Jogo> abertosAntes; bool trocando, sair, avisouPlaca; int n;

  public static Button Botao(string t, Rectangle r, Color c) {
    var b = new Button { Text = t, Bounds = r, FlatStyle = FlatStyle.Flat, BackColor = c, ForeColor = Color.White, Cursor = Cursors.Hand }; b.FlatAppearance.BorderSize = 0; return b;
  }

  public Janela(Motor m, string d) {
    motor = m; dir = d; turbo = new Turbo(m.Log); caixa = new Caixa(d, m.Log); Text = "TelaJogos"; BackColor = Fundo; ForeColor = Color.White; Font = new Font("Segoe UI", 10);
    auto = new Auto(x => Troca.Ir(x, false) != null, x => Troca.Conectadas().Contains(x), m.Log); arqAuto = Path.Combine(d, "auto.txt"); arqTelas = Path.Combine(d, "telas.txt");
    som = new Som(Audio.Ativas, Audio.Padrao, Audio.Usar, Troca.Monitor, m.Log); arqSom = Path.Combine(d, "som.txt"); arqTurbo = Path.Combine(d, "turbo.txt"); arqDireto = Path.Combine(d, "direto.txt");
    try { if (File.Exists(arqTurbo)) turboLigado = File.ReadAllText(arqTurbo).Trim() != "nao"; if (File.Exists(arqSom)) somLigado = File.ReadAllText(arqSom).Trim() != "nao"; if (File.Exists(arqAuto)) ligado = File.ReadAllText(arqAuto).Trim() != "nao";
      if (File.Exists(arqTelas)) foreach (var p in File.ReadAllLines(arqTelas).Select(x => x.Split('\t')).Where(x => x.Length == 2 && (x[1] == Tela.TV || x[1] == Tela.LG))) { var g = m.Jogos.FirstOrDefault(x => x.Nome == p[0]); if (g != null) g.Casa = p[1]; else telasOutros[p[0]] = p[1]; } } catch (IOException) { }
    FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.None;
    ClientSize = new Size(680, 282 + (m.Jogos.Count + 1) * 54 + 68);
    tela = new Label { Bounds = new Rectangle(18, 14, 640, 36), Font = new Font("Segoe UI Semibold", 17), Text = "Verificando a tela..." };
    aviso = new Label { Bounds = new Rectangle(20, 52, 640, 24), ForeColor = Claro, Text = "" };
    bLG = Botao("Usar monitor LG", new Rectangle(20, 86, 200, 38), Cinza); bLG.Click += (s, e) => Trocar(Tela.LG);
    bTV = Botao("Usar TV Philips", new Rectangle(232, 86, 200, 38), Cinza); bTV.Click += (s, e) => Trocar(Tela.TV);
    var bGB = Botao("Abrir Game Bar", new Rectangle(444, 86, 216, 38), Cinza); bGB.Click += (s, e) => GameBar();
    bPS = Botao("", new Rectangle(20, 132, 412, 34), Linha); bPS.Click += (s, e) => TrocarPS();
    bSaude = Botao("Saúde do PC", new Rectangle(444, 132, 216, 34), Cinza); bSaude.Click += (s, e) => { using (var f = new JanelaSaude(dir)) f.ShowDialog(this); };
    bAuto = Botao("", new Rectangle(20, 174, 412, 34), Linha); bAuto.Click += (s, e) => TrocarAuto();
    var dica = new Label { Bounds = new Rectangle(20, 216, 640, 22), ForeColor = Claro, Font = new Font("Segoe UI", 8.75f), TextAlign = ContentAlignment.MiddleCenter, Text = "Ctrl+Shift:   F9 troca a tela   |   F10 esta janela   |   F11 modo console (no controle: segure Create + Options)" };
    var bCon = Botao("Modo console", new Rectangle(444, 174, 216, 34), Verde); bCon.Click += (s, e) => AbrirConsole();
    Controls.AddRange(new Control[] { tela, aviso, bLG, bTV, bGB, bPS, bSaude, bAuto, bCon, dica });
    int y = 248;
    foreach (var j in m.Jogos) {
      var g = j; var p = new Panel { Bounds = new Rectangle(20, y, 640, 48), BackColor = Linha }; y += 54;
      p.Controls.Add(new Label { Text = g.Titulo, Bounds = new Rectangle(12, 5, 310, 21), Font = new Font("Segoe UI Semibold", 10.5f) });
      var l = new Label { Bounds = new Rectangle(12, 26, 310, 18), Font = new Font("Segoe UI", 8.75f), ForeColor = Claro }; p.Controls.Add(l); sit[g] = l;
      var cs = Botao("", new Rectangle(326, 9, 90, 30), Cinza); cs.Click += (s, e) => TrocarCasa(g); p.Controls.Add(cs); casas[g] = cs;
      var r = Botao("Restaurar", new Rectangle(424, 9, 96, 30), Cinza); r.Click += (s, e) => Restaurar(g); p.Controls.Add(r);
      if (g.Abrir != null) { var b = Botao("Jogar", new Rectangle(530, 9, 98, 30), Verde); b.Click += (s, e) => Jogar(g); p.Controls.Add(b); }
      Controls.Add(p);
    }
    var po = new Panel { Bounds = new Rectangle(20, y, 640, 48), BackColor = Linha }; y += 54;
    po.Controls.Add(new Label { Text = "Outros jogos da Steam", Bounds = new Rectangle(12, 5, 400, 21), Font = new Font("Segoe UI Semibold", 10.5f) });
    po.Controls.Add(new Label { Text = "Também trocam de tela sozinhos. Os gráficos deles não são mexidos.", Bounds = new Rectangle(12, 26, 406, 18), Font = new Font("Segoe UI", 8.75f), ForeColor = Claro });
    var bo = Botao("Escolher telas", new Rectangle(424, 9, 204, 30), Cinza); bo.Click += (s, e) => MenuOutros(bo); po.Controls.Add(bo); Controls.Add(po);
    placa = new Label { Bounds = new Rectangle(20, y + 8, 640, 24), ForeColor = Claro, Text = Placa.Texto }; Controls.Add(placa);
    queda = new Label { Bounds = new Rectangle(20, y + 34, 640, 24), ForeColor = Claro, AutoEllipsis = true }; Controls.Add(queda);
    Icon = Desenho(); FormClosing += (s, e) => { if (!sair && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); } };
  }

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
    var ms = new ToolStripMenuItem("Som acompanha a tela") { Checked = somLigado };
    ms.Click += (s, e) => { somLigado = ms.Checked = !somLigado; try { File.WriteAllText(arqSom, somLigado ? "sim" : "nao"); } catch (Exception x) { motor.Log("ERRO: " + x.Message); } motor.Log("Som acompanha a tela: " + (somLigado ? "ligado" : "desligado")); };
    menu.Items.Add(ms);
    var mt = new ToolStripMenuItem("Turbo durante o jogo") { Checked = turboLigado };
    mt.Click += (s, e) => { turboLigado = mt.Checked = !turboLigado; Guardar(arqTurbo, turboLigado); }; menu.Items.Add(mt);
    bool direto = File.Exists(arqDireto) && File.ReadAllText(arqDireto).Trim() == "sim"; var md = new ToolStripMenuItem("Ligar o PC direto no modo console") { Checked = direto };
    md.Click += (s, e) => { direto = md.Checked = !direto; Guardar(arqDireto, direto); }; menu.Items.Add(md);
    if (direto && comWindows && (DateTime.Now - Caixa.Boot()).TotalMinutes < 5) { var td = new System.Windows.Forms.Timer { Interval = 6000 }; td.Tick += (s, e) => { td.Dispose(); AbrirConsole(); }; td.Start(); } // so quando o PC acabou de ligar
    menu.Items.Add("Ver registro", null, (s, e) => Process.Start("notepad.exe", "\"" + Path.Combine(dir, "registro.txt") + "\""));
    menu.Items.Add("Sair", null, (s, e) => { sair = true; icone.Visible = false; Application.Exit(); });
    icone.Icon = Icon; icone.Text = "TelaJogos"; icone.ContextMenuStrip = menu; icone.Visible = true;
    icone.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) Mostrar(); };
    pausa.CheckedChanged += (s, e) => Mostra();
    ThreadPool.RegisterWaitForSingleObject(mostrar, (o, t) => { try { BeginInvoke((Action)Mostrar); } catch (InvalidOperationException) { } }, null, -1, false);
    tm.Tick += (s, e) => { try { Passo(); } catch (Exception x) { motor.Log("ERRO: " + x.Message); } };
    tm.Start(); motor.Log("App iniciado (versao 11)");
    var q = caixa.Conferir(Caixa.Boot());
    if (q != null) Avisar("O PC desligou sem encerrar", q, ToolTipIcon.Warning);
    Anotar(); VerDiscos(true);
    SystemEvents.SessionEnding += (s, e) => { tm.Stop(); caixa.Fim(); };
    Application.ApplicationExit += (s, e) => { tm.Stop(); turbo.Parar(); caixa.Fim(); };
  }
  // Na TV o Windows usa letras maiores e a janela pode nao caber: ai aparece a barra de rolagem.
  void Caber() {
    int cheia = 282 + (motor.Jogos.Count + 1) * 54 + 68, borda = Height - ClientSize.Height, max = Screen.FromControl(this).WorkingArea.Height - borda;
    bool corta = cheia > max; AutoScroll = corta; ClientSize = new Size(corta ? 680 + SystemInformation.VerticalScrollBarWidth : 680, corta ? max : cheia);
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
    if (leitura != Placa.Leitura) { leitura = Placa.Leitura; foreach (var p in partidas.Values) p.Ler(Placa.Temp, Placa.Uso, Placa.Mem, Placa.MemTotal, Placa.Larg); }
    foreach (var g in partidas.Keys.Where(k => !ab.Contains(k)).ToArray()) {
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
        // so abre os arquivos quando algo mudou, ou a cada 30 s
        var agora = string.Join("|", motor.Jogos.Select(g => Alvo(g) + ab.Contains(g)).ToArray());
        var r = agora != chave || n % 30 == 0 ? motor.Rodada(Alvo, g => ab.Contains(g)) : new List<string>(); chave = agora;
        if (r.Count > 0) Avisar("Gráficos ajustados", string.Join(", ", r.ToArray()), ToolTipIcon.Info);
      }
      abertosAntes = ab;
    }
    if (Visible ? n % 3 == 0 : abertosAntes.Count > 0 && n % 20 == 0) Placa.Atualizar();
    if (Placa.Ruim && !avisouPlaca) {
      avisouPlaca = true; motor.Log("AVISO placa: " + Placa.Texto);
      Avisar("A conexão da placa de vídeo caiu", "Ela está abaixo de x8 e o FPS vai cair. Pode ser mau contato de novo.", ToolTipIcon.Warning);
    } else if (!Placa.Ruim) avisouPlaca = false;
    if (Visible && (nova || n % 3 == 0)) Mostra();
  }

  static void Txt(Control c, string s) { if (c.Text != s) c.Text = s; }
  public void Mostra() {
    if (atual != null) Txt(tela, "Usando: " + Tela.NomeDe(atual));
    Txt(aviso, pausa.Checked ? "Pausado: não estou ajustando nada." : "Clique em TV ou LG para escolher a tela de cada jogo. Os ajustes ficam guardados por tela.");
    bLG.BackColor = atual == Tela.LG ? Verde : Cinza; bTV.BackColor = atual == Tela.TV ? Verde : Cinza;
    Txt(bAuto, "Ao abrir um jogo: " + (ligado ? "ir para a tela dele" : "não trocar de tela") + "   (clique para mudar)");
    bSaude.BackColor = discoRuim ? Color.FromArgb(170, 95, 20) : Cinza; Txt(bSaude, discoRuim ? "Saúde do PC: ver aviso" : "Saúde do PC");
    foreach (var k in sit) {
      var alvo = Alvo(k.Key); var cb = casas[k.Key]; Txt(cb, k.Key.Casa == Tela.TV ? "TV" : "LG 100 Hz"); cb.ForeColor = ligado ? Color.White : Color.Gray;
      string res = motor.Resolucao(k.Key), s;
      if (res == null) s = "Configuração não encontrada";
      else if (Aberto(k.Key)) s = "Aberto   |   " + res + (motor.Pendente(k.Key, alvo) ? "   |   ajusto quando você fechar" : "");
      else s = motor.Pendente(k.Key, alvo) ? "Ainda não ajustado   |   " + res : "Pronto para " + Tela.NomeDe(alvo) + "   |   " + res;
      Txt(k.Value, s);
    }
    Txt(bPS, "Botão PS abre: " + (PSnaGameBar() ? "Game Bar" : "só a Steam") + "   (clique para trocar)");
    var q = caixa.Ultima(); Txt(queda, q == null ? "Nenhum congelamento registrado pelo app até agora." : "Último desligamento inesperado: " + q);
    Txt(placa, Placa.Texto + (turbo.Ativo ? "   |   turbo ligado" : "")); placa.ForeColor = Placa.Ruim ? Color.Orange : Claro;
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
