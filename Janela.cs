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
    var ok = Janela.Botao("Manter esta tela", new Rectangle(20, 92, 190, 40), Janela.Acento); ok.DialogResult = DialogResult.OK;
    var no = Janela.Botao("Voltar", new Rectangle(230, 92, 190, 40), Janela.Cinza); no.DialogResult = DialogResult.Cancel;
    Controls.AddRange(new Control[] { l, ok, no }); AcceptButton = ok; CancelButton = no;
    Action m = () => l.Text = "Agora na: " + tela + "\nSe você não confirmar, volto em " + s + " segundos.\nSe estiver certo, aperte Enter."; m();
    var t = new System.Windows.Forms.Timer { Interval = 1000 }; t.Tick += (a, b) => { if (--s <= 0) { t.Stop(); DialogResult = DialogResult.Cancel; } else m(); };
    Shown += (a, b) => { t.Start(); Activate(); }; FormClosed += (a, b) => t.Dispose();
  }
}

class NomesTelas : Form {
  readonly TextBox g, r; public string Grande { get { return g.Text; } } public string Rapida { get { return r == null ? g.Text : r.Text; } }
  public NomesTelas() {
    bool uma = Tela.Uma; Text = "Nomes das telas"; BackColor = Janela.Fundo; ForeColor = Color.White; Font = new Font("Segoe UI", 10.5f); AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = ShowIcon = false; StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(420, uma ? 156 : 236);
    g = Campo(Tela.Grande, 20); if (!uma) r = Campo(Tela.Rapida, 100); int y = ClientSize.Height - 58; var ok = Janela.Botao("Salvar", new Rectangle(20, y, 185, 40), Janela.Acento); ok.DialogResult = DialogResult.OK; var no = Janela.Botao("Cancelar", new Rectangle(215, y, 185, 40), Janela.Cinza); no.DialogResult = DialogResult.Cancel; Controls.Add(ok); Controls.Add(no); AcceptButton = ok; CancelButton = no;
  }
  TextBox Campo(Tela.Dados d, int y) {
    Controls.Add(new Label { Text = d.W + " x " + d.H + ", " + d.Hz + " Hz", Bounds = new Rectangle(18, y, 380, 22), ForeColor = Janela.Claro, Font = new Font("Segoe UI", 9.5f) }); var c = new Cartao { Bounds = new Rectangle(20, y + 24, 380, 38), BackColor = Janela.Linha }; var t = new TextBox { Text = d.Nome, MaxLength = 20, Bounds = new Rectangle(12, 9, 356, 22), BorderStyle = BorderStyle.None, BackColor = Janela.Linha, ForeColor = Color.White, AccessibleName = "Nome da tela" }; c.Controls.Add(t); Controls.Add(c); return t;
  }
  protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Janela.BarraEscura(Handle); }
}
class Janela : Form {
  // Preto neutro. A cor do app sai da arte do jogo escolhido; Base vale quando a arte nao tem cor.
  public static readonly Color Base = Color.FromArgb(0, 124, 118); public static Color Acento = Base, Realce = Color.FromArgb(38, 196, 184);
  public static readonly Color Fundo = Color.FromArgb(16, 16, 16), Linha = Color.FromArgb(34, 34, 34), Cinza = Color.FromArgb(58, 58, 58), Claro = Color.FromArgb(178, 178, 178);
  readonly Motor motor; readonly string dir;
  readonly Label aviso, placa, queda, grau; readonly Caixa caixa; DateTime avisoErro; readonly Button bTV, bLG, bPS; readonly Nav[] navs; readonly Panel[] pags; readonly PaginaPC pc; readonly PaginaBaixar baixar; readonly Panel grade; Escuta escuta; int tentouFps; class Espera { public Registro R; public int Rumo, Meta; public string Tela; } readonly Dictionary<Jogo, Espera> pedido = new Dictionary<Jogo, Espera>(); readonly Dictionary<string, int> ultimoFps = new Dictionary<string, int>(); readonly ToolTip dicaTela = new ToolTip(); readonly Medidor mUso, mMem; string lista0; bool convidou; int aba, mostrar = 30; List<Titulo> conta; bool lendoConta; readonly Aba abaPC, abaBaixar; readonly TextBox procurar; readonly Dictionary<Titulo, Label> baixando = new Dictionary<Titulo, Label>(); readonly HashSet<string> pedidos = new HashSet<string>(); readonly System.Windows.Forms.Timer tp = new System.Windows.Forms.Timer { Interval = 300 }; readonly Dictionary<Jogo, JogoUnreal> unreal = new Dictionary<Jogo, JogoUnreal>(); readonly List<Opcao> opcoes = new List<Opcao>(); bool direto, grafLigado = true; readonly string arqGraf; readonly Dictionary<Jogo, DateTime> aliviar = new Dictionary<Jogo, DateTime>();
  class Opcao { public string Texto, Sub; public Func<bool> Valor; public Action Muda; public Chavinha C; }
  readonly Auto auto; readonly Dictionary<Jogo, Partida> partidas = new Dictionary<Jogo, Partida>(); HashSet<string> ligadas = new HashSet<string>(); int leitura; volatile bool discoRuim; readonly string arqAuto, arqTelas; bool ligado = true; Jogo daVez; readonly Dictionary<Jogo, CartaoJogo> cartoes = new Dictionary<Jogo, CartaoJogo>(); readonly Dictionary<string, Ficha> fichas = new Dictionary<string, Ficha>(); Jogo escolhido; readonly Palco palco; readonly Button bJogar, bCasa, bRest;
  readonly NotifyIcon icone = new NotifyIcon(); readonly ToolStripMenuItem pausa = new ToolStripMenuItem("Pausar") { CheckOnClick = true };
  readonly System.Windows.Forms.Timer tm = new System.Windows.Forms.Timer { Interval = 1000 };
  readonly Dictionary<string, Jogo> outros = new Dictionary<string, Jogo>(); readonly Dictionary<string, string> telasOutros = new Dictionary<string, string>(); string chave;
  readonly Folga folga; readonly Turbo turbo; readonly Controle ctl = new Controle { Espera = 5 }; Process menuJogo; DateTime menuTentou; bool menuLigado = true; readonly System.Windows.Forms.Timer tc = new System.Windows.Forms.Timer { Interval = 350 }; int combo, semJogo; Jogo doConsole; bool consoleViu; string consoleTela; Process console; DateTime consolePediu; readonly string arqTurbo, arqDireto; int quente; DateTime avisoQuente; bool turboLigado = true;
  readonly Som som; readonly string arqSom; bool somLigado = true;
  string atual, cand; HashSet<string> procs = new HashSet<string>(); HashSet<Jogo> abertosAntes; bool trocando, sair, avisouPlaca; int n;

  public static Button Botao(string t, Rectangle r, Color c) {
    return new Bot { Text = t, Bounds = r, BackColor = c, ForeColor = Color.White, Cursor = Cursors.Hand };
  }

  public Janela(Motor m, string d) {
    motor = m; dir = d; turbo = new Turbo(m.Log, Path.Combine(d, "turbo_aberto.txt")); folga = new Folga(Path.Combine(d, "fechados.txt"), () => Espaco.Fechar(Espaco.Marcados(d), 8000, m.Log), l => Espaco.Reabrir(l, m.Log), a => ThreadPool.QueueUserWorkItem(_ => { try { a(); } catch (Exception x) { m.Log("ERRO no espaco para o jogo: " + x.Message); } })); caixa = new Caixa(d, m.Log); Text = "TelaJogos"; BackColor = Fundo; ForeColor = Color.White; Font = new Font("Segoe UI", 10);
    auto = new Auto(x => Troca.Ir(x, false) != null, x => Troca.Conectadas().Contains(x), m.Log); arqAuto = Path.Combine(d, "auto.txt"); arqTelas = Path.Combine(d, "telas.txt");
    som = new Som(Audio.Ativas, Audio.Padrao, Audio.Usar, Troca.Monitor, m.Log); arqSom = Path.Combine(d, "som.txt"); arqTurbo = Path.Combine(d, "turbo.txt"); arqDireto = Path.Combine(d, "direto.txt"); arqGraf = Path.Combine(d, "graficos.txt");
    try { var am = Path.Combine(d, "menu.txt"); if (File.Exists(am)) menuLigado = File.ReadAllText(am).Trim() != "nao"; if (File.Exists(arqGraf)) grafLigado = File.ReadAllText(arqGraf).Trim() != "nao"; direto = File.Exists(arqDireto) && File.ReadAllText(arqDireto).Trim() == "sim"; if (File.Exists(arqTurbo)) turboLigado = File.ReadAllText(arqTurbo).Trim() != "nao"; if (File.Exists(arqSom)) somLigado = File.ReadAllText(arqSom).Trim() != "nao"; if (File.Exists(arqAuto)) ligado = File.ReadAllText(arqAuto).Trim() != "nao";
      if (File.Exists(arqTelas)) foreach (var p in File.ReadAllLines(arqTelas).Select(x => x.Split('\t')).Where(x => x.Length == 2 && (x[1] == Tela.TV || x[1] == Tela.LG))) { var g = m.Jogos.FirstOrDefault(x => x.Nome == p[0]); if (g != null) g.Casa = p[1]; else telasOutros[p[0]] = p[1]; } } catch (IOException) { }
    FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; AutoScaleMode = AutoScaleMode.None;
    opcoes.Add(new Opcao { Texto = "Ir para a tela do jogo ao abrir", Sub = "Cada jogo abre na tela que você escolheu para ele, e tudo volta ao fechar.", Valor = () => ligado, Muda = TrocarAuto });
    opcoes.Add(new Opcao { Texto = "Som acompanha a tela", Sub = "O som sai na mesma tela do jogo.", Valor = () => somLigado, Muda = () => { somLigado = !somLigado; Guardar(arqSom, somLigado); motor.Log("Som acompanha a tela: " + (somLigado ? "ligado" : "desligado")); } });
    opcoes.Add(new Opcao { Texto = "Turbo durante o jogo e o modo console", Sub = "Programas de fundo cedem a vez. Os pesados, como exportar vídeo, ficam com 1/4 do processador.", Valor = () => turboLigado, Muda = () => { turboLigado = !turboLigado; Guardar(arqTurbo, turboLigado); } });
    opcoes.Add(new Opcao { Texto = "Procurar os melhores gráficos de cada jogo", Sub = "Depois da partida, sobe ou baixa um ajuste conforme o FPS e a folga da placa.", Valor = () => grafLigado, Muda = () => { grafLigado = !grafLigado; Guardar(arqGraf, grafLigado); } });
    opcoes.Add(new Opcao { Texto = "Menu por cima do jogo", Sub = "No jogo, segure Create + Options (View + Menu no Xbox) ou aperte Ctrl+Shift+F11.", Valor = () => menuLigado, Muda = () => { menuLigado = !menuLigado; Guardar(Path.Combine(dir, "menu.txt"), menuLigado); } });
    opcoes.Add(new Opcao { Texto = "Ligar o PC no modo console", Sub = "Abre direto na tela cheia, feita para o controle.", Valor = () => direto, Muda = () => { direto = !direto; Guardar(arqDireto, direto); } });
    opcoes.Add(new Opcao { Texto = "Abrir junto com o Windows", Sub = "Fica ao lado do relógio, sem atrapalhar.", Valor = ComWindows, Muda = () => { using (var k = Registry.CurrentUser.CreateSubKey(RUN)) if (ComWindows()) k.DeleteValue("TelaJogos", false); else k.SetValue("TelaJogos", "\"" + Application.ExecutablePath + "\" --minimizado"); } });
    ClientSize = new Size(LARGURA, ALTURA); var peq = new Font("Segoe UI", 9f); var semi = new Font("Segoe UI Semibold", 22);
    // faixa de icones
    var lado = new Panel { Bounds = new Rectangle(0, 0, FAIXA, ALTURA), BackColor = Lateral }; Controls.Add(lado); var dica = new ToolTip();
    navs = new[] { new Nav("\uE7FC", "Jogos"), new Nav("\uE977", "Meu PC"), new Nav("\uE896", "Baixar"), new Nav("\uE713", "Ajustes") }; for (int i = 0; i < 4; i++) { int q = i; navs[i].Location = new Point(0, 18 + i * 70); navs[i].Click += (s, e) => Pagina(q); lado.Controls.Add(navs[i]); }
    var bCon = new Nav("\uE740", "Console") { Location = new Point(0, 18 + 4 * 70) }; bCon.Click += (s, e) => AbrirConsole(); lado.Controls.Add(bCon); dica.SetToolTip(bCon, "Tela cheia para o controle. No controle: segure Create + Options, ou View + Menu no Xbox");
    var mini = new Font("Segoe UI", 8f); grau = new Label { Bounds = new Rectangle(0, 622, FAIXA, 30), Font = new Font("Segoe UI Semibold", 14), Text = "-", TextAlign = ContentAlignment.MiddleCenter }; mUso = new Medidor("Placa") { Bounds = new Rectangle(10, 656, FAIXA - 20, 32), Font = mini }; mMem = new Medidor("Mem.") { Bounds = new Rectangle(10, 694, FAIXA - 20, 32), Font = mini }; placa = new Label { Bounds = new Rectangle(0, 732, FAIXA, 20), ForeColor = Claro, Font = mini, TextAlign = ContentAlignment.MiddleCenter }; lado.Controls.AddRange(new Control[] { grau, mUso, mMem, placa }); dica.SetToolTip(grau, "Temperatura da placa de vídeo"); dica.SetToolTip(mUso, "Uso da placa de vídeo"); dica.SetToolTip(mMem, "Memória da placa de vídeo em uso");
    // jogos: a arte do jogo escolhido ocupa o topo, as capas ficam embaixo
    var pj = new Panel { BackColor = Fundo }; palco = new Palco(); pj.Controls.Add(palco);
    abaPC = new Aba("Seus jogos") { Bounds = new Rectangle(32, 20, 116, 44) }; abaPC.Click += (s, e) => IrAba(0); abaBaixar = new Aba("Para baixar") { Bounds = new Rectangle(164, 20, 178, 44) }; abaBaixar.Click += (s, e) => IrAba(1); palco.Controls.Add(abaPC); palco.Controls.Add(abaBaixar);
    var sg = new Cartao { Bounds = new Rectangle(500, 22, 296, 40), BackColor = Linha, Visible = !Tela.Uma }; bLG = Botao(Tela.Rapida.Nome, new Rectangle(3, 3, 144, 34), Linha); bLG.Click += (s, e) => Trocar(Tela.LG); bTV = Botao(Tela.Grande.Nome, new Rectangle(149, 3, 144, 34), Linha); bTV.Click += (s, e) => Trocar(Tela.TV); sg.Controls.Add(bLG); sg.Controls.Add(bTV); palco.Controls.Add(sg); dica.SetToolTip(bLG, "Usar esta tela agora"); dica.SetToolTip(bTV, "Usar esta tela agora");
    var cx = new Cartao { Bounds = new Rectangle(810, 22, 250, 40), BackColor = Linha }; var lupa = new Label { Text = "\uE721", Bounds = new Rectangle(8, 1, 30, 36), Font = new Font("Segoe MDL2 Assets", 11), ForeColor = Claro, TextAlign = ContentAlignment.MiddleCenter }; procurar = new TextBox { Bounds = new Rectangle(42, 10, 198, 22), BorderStyle = BorderStyle.None, BackColor = Linha, ForeColor = Color.White, Font = new Font("Segoe UI", 10.5f), AccessibleName = "Procurar jogo" }; procurar.HandleCreated += (s, e) => SendMessage(procurar.Handle, 0x1501, (IntPtr)1, "Procurar jogo"); procurar.TextChanged += (s, e) => { tp.Stop(); tp.Start(); }; tp.Tick += (s, e) => { tp.Stop(); mostrar = 30; Jogos(); Mostra(); }; cx.Controls.Add(lupa); cx.Controls.Add(procurar); palco.Controls.Add(cx);
    bJogar = Botao("Jogar", new Rectangle(32, 312, 176, 48), Acento); bJogar.Font = new Font("Segoe UI Semibold", 13); bJogar.Click += (s, e) => { if (escolhido != null) Jogar(escolhido); };
    bCasa = Botao("", new Rectangle(220, 312, 200, 48), Cinza); bCasa.Click += (s, e) => { if (escolhido != null) TrocarCasa(escolhido); }; bRest = Botao("\uE7A7", new Rectangle(432, 312, 48, 48), Cinza); bRest.Font = new Font("Segoe MDL2 Assets", 13); bRest.AccessibleName = "Restaurar gráficos"; bRest.Click += (s, e) => { if (escolhido != null) Restaurar(escolhido); }; dica.SetToolTip(bRest, "Restaurar os gráficos de antes do app"); palco.Controls.AddRange(new Control[] { bJogar, bCasa, bRest });
    aviso = Forma.Texto("", new Rectangle(560, 386, 500, 22), new Font("Segoe UI", 9.25f), Claro); aviso.TextAlign = ContentAlignment.MiddleRight; palco.Controls.Add(aviso);
    grade = new Panel { AutoScroll = true, BackColor = Fundo }; pj.Controls.Add(grade); Jogos();
    pc = new PaginaPC(d, m.Log); baixar = new PaginaBaixar(m.Log, () => { Jogos(); Pagina(0); Mostra(); });
    // ajustes
    var pa = new Panel { BackColor = Fundo }; pa.Controls.Add(new Label { Text = "Ajustes", Bounds = new Rectangle(30, 22, 540, 44), Font = semi }); pa.Controls.Add(new Label { Text = "Valem para todos os jogos.", Bounds = new Rectangle(32, 68, 540, 22), ForeColor = Claro });
    var ca = new Cartao { Bounds = new Rectangle(32, 110, 1028, opcoes.Count * 58 + 16), BackColor = Linha }; int ya = 8; foreach (var o in opcoes) { var x = o; x.C = new Chavinha { Text = x.Texto, Sub = x.Sub, Bounds = new Rectangle(20, ya, 988, 54), Font = new Font("Segoe UI", 10.5f), ForeColor = Color.White }; x.C.Click += (s, e) => { x.Muda(); Mostra(); }; ca.Controls.Add(x.C); ya += 58; } pa.Controls.Add(ca);
    int yb = ca.Bottom + 14; bPS = Botao("", new Rectangle(32, yb, 248, 42), Cinza); bPS.Click += (s, e) => TrocarPS(); var bGB = Botao("Abrir Game Bar", new Rectangle(292, yb, 248, 42), Cinza); bGB.Click += (s, e) => GameBar(); var bRe = Botao("Reconhecer telas de novo", new Rectangle(812, yb, 248, 42), Cinza); bRe.Click += (s, e) => Reconhecer(); var bNo = Botao("Mudar nomes das telas", new Rectangle(552, yb, 248, 42), Cinza); bNo.Click += (s, e) => Nomes(); pa.Controls.AddRange(new Control[] { bPS, bGB, bNo, bRe });
    var ct = new Cartao { Bounds = new Rectangle(32, yb + 56, 1028, 104), BackColor = Linha }; ct.Controls.Add(new Label { Text = "Atalhos", Bounds = new Rectangle(20, 12, 300, 22), Font = new Font("Segoe UI Semibold", 10.5f) }); ct.Controls.Add(new Label { Text = "Ctrl+Shift+F9 troca a tela  ·  Ctrl+Shift+F10 abre esta janela  ·  Ctrl+Shift+F11 abre o modo console ou, no jogo, o menu", Bounds = new Rectangle(20, 38, 830, 22), ForeColor = Claro, Font = new Font("Segoe UI", 9.5f) }); queda = new Label { Bounds = new Rectangle(20, 68, 830, 22), ForeColor = Claro, Font = new Font("Segoe UI", 9.5f), AutoEllipsis = true }; ct.Controls.Add(queda); pa.Controls.Add(ct);
    pags = new[] { pj, pc, baixar, pa }; foreach (var p in pags) { p.Bounds = new Rectangle(FAIXA, 0, Palco.LARG, ALTURA); p.Visible = false; Controls.Add(p); } Pagina(0);
    foreach (var x in Historico.Ler(d)) ultimoFps[x.Nome + "|" + x.Tela] = x.Fps; Icon = Desenho(); FormClosing += (s, e) => { if (!sair && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); } };
  }

  const int FAIXA = 88, LARGURA = FAIXA + Palco.LARG, ALTURA = 760; public static readonly Color Lateral = Color.FromArgb(10, 10, 10);
  public void Pagina(int i) { for (int k = 0; k < pags.Length; k++) { pags[k].Visible = k == i; navs[k].Sel = k == i; } if (i == 2) baixar.Atualizar(); if (i == 1 && !pc.Lido && Visible && Location.X > -4000) pc.Ler(); }
  public void ExemploPC() { pc.Encher(Verifica.Ver(dir)); }
  static bool ComWindows() { using (var k = Registry.CurrentUser.OpenSubKey(RUN)) return k != null && k.GetValue("TelaJogos") != null; }
  void Nomes() {
    using (var f = new NomesTelas()) { if (f.ShowDialog(this) != DialogResult.OK) return; try { Telas.Renomear(dir, f.Grande, f.Rapida); } catch (IOException x) { motor.Log("ERRO ao mudar nomes: " + x.Message); return; } }
    bLG.Text = Tela.Rapida.Nome; bTV.Text = Tela.Grande.Nome; motor.Log("Nomes das telas: " + Tela.Grande.Nome + " e " + Tela.Rapida.Nome); Mostra();
  }
  void Reconhecer() { Telas.Esquecer(dir); Telas.Reconhecer(dir, motor.Log); MessageBox.Show(this, "Tela grande: " + Tela.Grande.Nome + "\nTela rápida: " + Tela.Rapida.Nome + "\n\nVou fechar e abrir o app para usar.", "TelaJogos"); sair = true; icone.Visible = false; Process.Start("cmd.exe", "/c timeout /t 2 /nobreak >nul & start \"\" \"" + Application.ExecutablePath + "\""); Application.Exit(); }
  // As capas, das jogadas ha pouco para as antigas. Clicar escolhe, dois cliques abrem.
  void Jogos() {
    bool meus = aba == 0; grade.SuspendLayout(); grade.AutoScrollPosition = Point.Empty; foreach (Control c in grade.Controls.Cast<Control>().ToArray()) c.Dispose(); grade.Controls.Clear(); cartoes.Clear(); baixando.Clear(); var ins = Programa.Instalados(); lista0 = string.Join("|", ins.Select(x => x.Nome).ToArray()); var busca = procurar.Text.Trim(); Func<string, bool> bate = t => busca == "" || System.Globalization.CultureInfo.InvariantCulture.CompareInfo.IndexOf(t, busca, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0;
    if (!meus) palco.Vazio(); foreach (var c in new Control[] { bJogar, bCasa, bRest, aviso }) c.Visible = false; int topo = meus ? Palco.ALT : Palco.BAIXO; grade.Bounds = new Rectangle(32, topo, 1056, ALTURA - topo);
    if (!meus) { ParaBaixar(bate); grade.ResumeLayout(); return; }
    var ordem = new List<string>(); try { fichas.Clear(); foreach (var f in Ficha.Todas(motor, dir).Where(x => x.App == null)) { fichas[f.G.Nome] = f; if (f.Jogado > 0) ordem.Add(f.G.Nome); } } catch (Exception x) { motor.Log("AVISO: sem dados das partidas: " + x.Message); }
    var todos = motor.Jogos.Where(x => File.Exists(x.Arquivo)).Concat(ins.Select(x => Outro(x.Nome))).OrderBy(x => { int k = ordem.IndexOf(x.Nome); return k < 0 ? 9999 : k; }).ToList(); int i = 0;
    foreach (var x in todos.Where(x => bate(x.Titulo))) { var g = x; var p = new CartaoJogo(g) { Location = Lugar(i++) }; p.Escolheu += () => Escolher(g); p.Abriu += () => { Escolher(g); if (g.Abrir != null) Jogar(g); }; cartoes[g] = p; grade.Controls.Add(p); }
    if (i == 0) Aviso(busca != "" ? "Nenhum jogo com esse nome." : "Nenhum jogo encontrado. Baixe um em Para baixar ou adicione o seu na página Baixar.");
    grade.ResumeLayout(); if (todos.Count == 0) { escolhido = null; palco.Vazio(); return; } Escolher(escolhido != null && todos.Contains(escolhido) ? escolhido : todos[0]);
  }
  static Point Lugar(int i) { return new Point(i % 6 * 174, i / 6 * (CartaoJogo.ALT + 14)); }
  // Leva o jogo para o topo: arte, situacao e os botoes dele.
  void Escolher(Jogo g) {
    bool mudou = escolhido != g || !bJogar.Visible; escolhido = g; foreach (var c in cartoes) c.Value.Marcado = c.Key == g; if (!mudou) return;
    Ficha f; fichas.TryGetValue(g.Nome, out f); palco.Mostrar(f, g); Tingir(palco.Cor); bJogar.Text = g.Abrir == null ? "Abra pela loja" : "Jogar"; bJogar.Enabled = g.Abrir != null; bJogar.BackColor = g.Abrir == null ? Cinza : Acento;
    bJogar.Visible = aviso.Visible = true; bCasa.Visible = !Tela.Uma; bRest.Visible = g.Arquivo != ""; bRest.Left = Tela.Uma ? bCasa.Left : bCasa.Right + 12; Mostra();
  }
  // Troca a cor do app inteiro pela do jogo.
  void Tingir(Color c) { if (c == Acento) return; var antes = Acento; Acento = c; Realce = Forma.Brilho(c); Pintar(this, antes); }
  static void Pintar(Control p, Color antes) { foreach (Control c in p.Controls) { if (c.BackColor == antes && c is Bot) c.BackColor = Acento; c.Invalidate(); Pintar(c, antes); } }
  void IrAba(int i) { aba = i; mostrar = 30; abaPC.Sel = i == 0; abaBaixar.Sel = i == 1; if (i == 1) LerConta(false); Jogos(); Mostra(); }
  public bool ExemploSemArte() { IrAba(0); var c = cartoes.FirstOrDefault(x => !fichas.ContainsKey(x.Key.Nome) || fichas[x.Key.Nome].Fundo == null); if (c.Value == null) return true; c.Value.Clicar(); return escolhido == c.Key && cartoes.Count(x => x.Value.Focused || x.Key == escolhido) >= 1; }
  public void ExemploCor(int i) { IrAba(0); if (i < cartoes.Count) cartoes.ElementAt(i).Value.Clicar(); }
  public void ExemploBaixar() { conta = Contas.ParaBaixar(); IrAba(1); }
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
      var x = t; var g = new Jogo("", "") { Titulo = x.Nome, Abrir = x.Loja == "Steam" ? "steam://rungameid/" + x.Id : null }; var p = new CartaoJogo(g) { Location = Lugar(i++) }; baixando[x] = p.Estado;
      var b = Botao("Baixar", new Rectangle(8, CartaoJogo.CAPA - 40, CartaoJogo.LARG - 16, 32), Cinza); b.Font = new Font("Segoe UI Semibold", 9.25f); b.Click += (o, e) => { Abrir(x.Instalar); pedidos.Add(x.Id); motor.Log("Pedido de download na " + x.Loja + ": " + x.Nome); Mostra(); }; p.Controls.Add(b); grade.Controls.Add(p);
    }
    if (l.Count > mostrar) { var m = Botao("Mostrar mais (" + (l.Count - mostrar) + ")", new Rectangle(0, Lugar(i + 5).Y, 1028, 44), Cinza); m.Click += (o, e) => { int y = -grade.AutoScrollPosition.Y; mostrar += 30; Jogos(); Mostra(); grade.AutoScrollPosition = new Point(0, y); }; grade.Controls.Add(m); }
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

  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, string l);
  static Icon Desenho() {
    var bmp = new Bitmap(32, 32); using (var az = new SolidBrush(Color.FromArgb(38, 196, 184))) using (var g = Graphics.FromImage(bmp)) {
      g.FillRectangle(az, 2, 5, 28, 18); g.FillRectangle(Brushes.Black, 5, 8, 22, 12);
      g.FillRectangle(az, 13, 23, 6, 4); g.FillRectangle(az, 9, 27, 14, 2); }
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
    else if (m.Msg == 0x312 && m.WParam.ToInt32() == 3) { if (abertosAntes != null && abertosAntes.Count > 0) Inicio.Chamar(false); else AbrirConsole(); }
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
    tm.Start(); motor.Log("App iniciado (versao 22)"); turbo.Retomar(); folga.Retomar(Caixa.Boot(), DateTime.Now);
    var q = caixa.Conferir(Caixa.Boot());
    if (q != null) Avisar("O PC desligou sem encerrar", q, ToolTipIcon.Warning);
    Anotar(); VerDiscos(true);
    SystemEvents.SessionEnding += (s, e) => { tm.Stop(); caixa.Fim(); };
    Application.ApplicationExit += (s, e) => { tm.Stop(); if (escuta != null) { escuta.Dispose(); escuta = null; } turbo.Parar(); caixa.Fim(); };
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
    Medir(ab);
    if (n % 15 == 0) foreach (var g in ab) if (g.Arquivo == "" && !unreal.ContainsKey(g)) { var u = Unreal.Aberto(Vigia.NomesDosOutros()); if (u != null) unreal[g] = u; }
    if (leitura != Placa.Leitura) { leitura = Placa.Leitura; foreach (var p in partidas.Values) p.Ler(Placa.Temp, Placa.Uso, Placa.Mem, Placa.MemTotal, Placa.Larg);
      quente = ab.Count > 0 && (Placa.Termico || Placa.Temp >= 87) ? quente + 1 : 0;
      if (quente == 3 && (DateTime.Now - avisoQuente).TotalMinutes > 30) { avisoQuente = DateTime.Now; motor.Log("AVISO placa quente: " + Placa.Texto); Avisar("A placa de vídeo está quente", Placa.Temp + " °C. Ela diminui a velocidade para se proteger e o FPS cai. Confira as ventoinhas e a poeira.", ToolTipIcon.Warning); } }
    if (Placa.MemTotal > 0 && Placa.Mem >= Placa.MemTotal * 0.85) foreach (var p in partidas.Values.Where(x => x.Vilao == null).ToArray()) AcharVilao(p);
    foreach (var g in partidas.Keys.Where(k => !ab.Contains(k)).ToArray()) {
      var onde = naTela.ContainsKey(g) ? naTela[g] : atual; var td = onde == null ? null : Tela.De(onde); int meta = td == null ? 0 : td.Hz, rumo = partidas[g].Rumo(meta); 
      var md = partidas[g].Medido(DateTime.Now, g.Nome, onde ?? ""); naTela.Remove(g);
      if (md != null) { motor.Log("FPS de " + g.Nome + ": " + md.Fps + ", piores " + md.Piores + ", travadas/min " + md.Travadas.ToString("0.0") + " | quadros: jogo " + partidas[g].Q.Jogo.Quadros + ", Windows " + partidas[g].Q.Sistema.Quadros); try { Historico.Guardar(dir, md); ultimoFps[md.Nome + "|" + md.Tela] = md.Fps; } catch (IOException x) { motor.Log("ERRO ao guardar o FPS: " + x.Message); } }
      if (rumo > 0 && motor.CriaQuadros(g)) rumo = 0; // parte do FPS e quadro gerado: nao sobe
      if (grafLigado && (rumo != 0 || md != null) && (g.Degraus.Count > 0 || unreal.ContainsKey(g))) { pedido[g] = new Espera { R = md, Rumo = rumo, Meta = meta, Tela = onde }; aliviar[g] = DateTime.Now.AddSeconds(20); } // espera o jogo terminar de gravar
      var r = partidas[g].Fim(DateTime.Now, meta); partidas.Remove(g); if (r == null) continue;
      try { File.AppendAllText(Path.Combine(dir, "partidas.txt"), DateTime.Now.ToString("dd/MM HH:mm") + "  " + r + "\r\n", System.Text.Encoding.UTF8); } catch (IOException) { }
      Avisar("Resumo da partida", r, ToolTipIcon.Info);
    }
  }

  // Escuta os quadros so com jogo aberto, e so conta os do jogo que esta na frente.
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
  readonly Dictionary<Jogo, string> naTela = new Dictionary<Jogo, string>();
  void Medir(HashSet<Jogo> ab) {
    try {
      if (ab.Count == 0) { if (escuta != null) { escuta.Dispose(); escuta = null; } tentouFps = 0; return; }
      if (escuta == null) { if (tentouFps == 1 || Permissao.Estado(dir) == "" || !Permissao.Vale) return; tentouFps = 1; var e = new Escuta(); int c = e.Ligar(); if (c != 0) { motor.Log("AVISO: nao consegui medir o FPS, codigo " + c); return; } escuta = e; }
      uint pid; GetWindowThreadProcessId(GetForegroundWindow(), out pid); string exe; Jogo g = null;
      if (Vigia.Foto().TryGetValue(pid, out exe)) { var so = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { exe }; g = ab.FirstOrDefault(x => x.Arquivo != "" && Programa.Aberto(x, so)) ?? (Vigia.NomesDosOutros().Contains(exe) ? ab.FirstOrDefault(x => x.Arquivo == "") : null); }
      if (g == null) { escuta.Seguir(0, null); return; } if (atual != null) naTela[g] = atual; escuta.Seguir(pid, partidas[g].Q);
    } catch (Exception x) { motor.Log("ERRO ao medir o FPS: " + x.Message); tentouFps = 1; if (escuta != null) { escuta.Dispose(); escuta = null; } }
  }

  // A memoria da placa quase encheu: anota, uma vez por partida, quem mais ocupava alem do jogo.
  void AcharVilao(Partida p) {
    p.Vilao = ""; var meus = Vigia.NomesDosOutros(); ThreadPool.QueueUserWorkItem(_ => { try { p.Vilao = Espaco.Vilao(Espaco.Ver(), x => meus.Contains(x) || motor.Jogos.Any(j => Programa.Aberto(j, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { x })), 300) ?? ""; } catch (Exception e) { motor.Log("AVISO: nao vi quem ocupa a placa: " + e.Message); } });
  }

  // Ao abrir um jogo: algum outro programa esta ocupando muito o processador?
  void VerPesado(Jogo g) {
    var meus = Vigia.NomesDosOutros();
    ThreadPool.QueueUserWorkItem(_ => { try {
      var p = Vigia.MaisPesado(5000, x => meus.Contains(x) || motor.Jogos.Any(j => Programa.Aberto(j, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { x })));
      if (p.Value < 25) return; motor.Log(p.Key + " usando " + p.Value + "% do processador com " + g.Titulo + " aberto");
      BeginInvoke((Action)(() => Avisar("Tem programa pesado aberto", p.Key + " está usando " + p.Value + "% do processador. " + (turboLigado && Turbo.Canto(Environment.ProcessorCount) != 0 ? "Se der, o turbo deixa ele num canto para " + g.Titulo + " rodar liso. Ele volta ao normal depois." : "O FPS de " + g.Titulo + " pode cair até ele terminar."), ToolTipIcon.Warning)));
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
    try { var avs = som.Passo(t, somLigado && !pausa.Checked); if (avs != null) Avisar("Som n" + Tela.Frase(Tela.TV), avs, ToolTipIcon.Warning); } catch (Exception x) { motor.Log("ERRO som: " + x.Message); }
    if (nova || n % 10 == 0) ligadas = Troca.Conectadas();
    {
      var foto = Vigia.Foto(); procs = new HashSet<string>(foto.Values, StringComparer.OrdinalIgnoreCase); var ab = new HashSet<Jogo>(motor.Jogos.Where(Aberto)); foreach (var p in Vigia.Outros(foto)) if (p != "JogoTeste") ab.Add(Outro(p));
      if (abertosAntes != null) foreach (var g in ab) if (!abertosAntes.Contains(g)) { VerPesado(g); break; }
      if (daVez == null || !ab.Contains(daVez)) daVez = ab.FirstOrDefault() ?? daVez;
      auto.Destino = ligado && daVez != null ? daVez.Casa : null;
      var av = auto.Passo(t, ab.Count > 0, pausa.Checked); if (av != null) Avisar("Troca de tela", av, ToolTipIcon.Warning);
      MenuDoJogo(ab); Partidas(ab); bool noConsole = doConsole != null || NoConsole(); if (!NoConsole() || ab.Count > 0) usandoApp = false; turbo.Passo((ab.Count > 0 || noConsole && !usandoApp) && turboLigado && !pausa.Checked, ab, foto); VoltarAoConsole(ab, t); if ((!pausa.Checked || ab.Count == 0) && !usandoApp) folga.Passo(ab.Count > 0, noConsole, DateTime.Now);
      if (!pausa.Checked) {
        foreach (var g in ab) if (abertosAntes != null && !abertosAntes.Contains(g) && motor.Pendente(g, Alvo(g))) {
          motor.Log(g.Nome + " abriu antes do ajuste");
          Avisar(g.Titulo + " abriu antes do ajuste", "Feche e abra de novo para usar os gráficos certos.", ToolTipIcon.Warning);
        }
        foreach (var g in aliviar.Where(x => x.Value < DateTime.Now && !ab.Contains(x.Key)).Select(x => x.Key).ToArray()) { aliviar.Remove(g);
          Espera pd; if (!pedido.TryGetValue(g, out pd)) continue; pedido.Remove(g);
          try { JogoUnreal u; unreal.TryGetValue(g, out u); if (u == null && pd.Tela != Alvo(g)) { motor.Log(g.Nome + ": rodou em outra tela, nao ajustei"); continue; }
            var q = Ajustador.Passo(motor, dir, g, u, Alvo(g), pd.R, pd.Rumo, pd.Meta); if (q != null) Avisar(q[0], q[1], ToolTipIcon.Info); } catch (Exception x) { motor.Log("ERRO ao aliviar " + g.Nome + ": " + x.Message); } }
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
  static string Linhas(string res) { int h; return int.TryParse(res.Split('x').Last(), out h) ? h == 2160 ? "4K" : h + "p" : res; }
  public void Mostra() {
    if (pags == null) return; // a janela ainda esta sendo montada
    if (atual != null) Txt(aviso, pausa.Checked ? "Pausado: não estou ajustando nada." : "Usando " + Tela.Frase(atual) + "." + (Tela.Uma ? "" : " Cada jogo abre na tela dele."));
    bLG.BackColor = atual == Tela.LG ? Cinza : Linha; bTV.BackColor = atual == Tela.TV ? Cinza : Linha;
    foreach (var o in opcoes) if (o.C != null) o.C.Checked = o.Valor();
    bLG.ForeColor = atual == Tela.LG ? Color.White : Claro; bTV.ForeColor = atual == Tela.TV ? Color.White : Claro; navs[1].Alerta = discoRuim;
    if (aba == 1) Andamento();
    foreach (var k in cartoes) Txt(k.Value.Estado, Situacao(k.Key, false));
    if (escolhido != null && aba == 0) { Txt(palco.Estado, Situacao(escolhido, true)); Txt(bCasa, "Abre n" + Tela.Frase(escolhido.Casa)); bCasa.ForeColor = ligado ? Color.White : Claro; if (bCasa.AccessibleName != bCasa.Text) { bCasa.AccessibleName = bCasa.Text; dicaTela.SetToolTip(bCasa, "Clique para mudar a tela deste jogo"); } }
    Txt(bPS, "Botão PS abre: " + (PSnaGameBar() ? "Game Bar" : "só a Steam"));
    var q = caixa.Ultima(); Txt(queda, q == null ? "Nenhum congelamento registrado pelo app até agora." : "Último desligamento inesperado: " + q);
    bool leu = Placa.Leitura > 0; Txt(grau, leu ? Placa.Temp > 0 ? Placa.Temp + " °C" : Placa.Uso + "%" : "-"); grau.ForeColor = Placa.Temp >= 85 ? Color.Orange : Color.White;
    mUso.Por(leu ? Placa.Uso + "%" : "-", Placa.Uso / 100.0); mMem.Por(leu ? string.Format("{0:0.0} GB", Placa.Mem / 1024.0) : "-", Placa.MemTotal > 0 ? (double)Placa.Mem / Placa.MemTotal : 0); Txt(placa, turbo.Ativo ? "Turbo ligado" : ""); placa.ForeColor = Placa.Ruim ? Color.Orange : Claro;
  }
  string Situacao(Jogo g, bool longa) {
    var alvo = Alvo(g); int fps; string medido = ultimoFps.TryGetValue(g.Nome + "|" + alvo, out fps) ? fps + " FPS" : null, na = longa ? "" : Tela.NomeDe(alvo) + "  ·  ";
    if (g.Arquivo == "") return abertosAntes != null && abertosAntes.Contains(g) ? "Aberto agora" : medido != null ? (longa ? medido + " na última partida" : medido) : longa ? "Pronto para jogar" : Tela.Uma ? "Pronto" : Tela.NomeDe(g.Casa);
    string res = motor.Resolucao(g); if (res == null) return "Sem configuração"; bool falta = motor.Pendente(g, alvo); if (Aberto(g)) return falta ? "Aberto, ajusto ao fechar" : "Aberto  ·  " + Linhas(res);
    return falta ? na + (longa ? "Ajusto os gráficos antes de abrir" : "a ajustar") : longa ? "Gráficos prontos em " + Linhas(res) + (medido != null ? "  ·  " + medido + " na última partida" : "") : na + (medido ?? Linhas(res));
  }
  public void Exemplo(string t) { atual = t; Mostra(); }

  // Modo console: a tela de inicio e outro programa; aqui chegam os pedidos dela.
  bool NoConsole() { try { return console != null && !console.HasExited; } catch (InvalidOperationException) { return false; } }
  void AbrirConsole(bool volta = false) {
    if (NoConsole() || abertosAntes != null && abertosAntes.Count > 0) return; Hide(); Preparo.Comecar(dir);
    try { console = Process.Start(new ProcessStartInfo(Application.ExecutablePath, volta ? "--console volta" : "--console") { UseShellExecute = false }); motor.Log("Modo console aberto"); } catch (Exception x) { motor.Log("ERRO modo console: " + x.Message); return; }
    PrepararPC();
  }
  // Deixa o PC pronto para qualquer jogo assim que o modo console abre. Tudo aqui tem volta, e cada etapa anota o que aconteceu de verdade.
  void PrepararPC() {
    if (pausa.Checked) { Preparo.Por(dir, Preparo.FIM, "O app está pausado", false); return; }
    try {
      if (turboLigado) { turbo.Passo(true, abertosAntes ?? new HashSet<Jogo>(), Vigia.Foto()); Preparo.Por(dir, "fundo", Preparo.Vez(turbo.Quantos)); } else Preparo.Por(dir, "fundo", "Turbo desligado por você", false);
      if (atual != null && !trocando) motor.Rodada(Alvo, Aberto); var com = motor.Jogos.Where(g => File.Exists(g.Arquivo)).ToList(); int falta = com.Count(g => motor.Pendente(g, Alvo(g))); Preparo.Por(dir, "graficos", Preparo.Graficos(com.Count - falta, falta), falta == 0); folga.Preparar(DateTime.Now);
    } catch (Exception x) { motor.Log("ERRO no preparo: " + x.Message); }
    ThreadPool.QueueUserWorkItem(_ => { try {
      for (int i = 0; i < 40 && folga.Ocupada; i++) Thread.Sleep(250); int l0 = Placa.Leitura; Placa.Atualizar(); for (int i = 0; i < 20 && Placa.Leitura == l0; i++) Thread.Sleep(100); bool leu = Placa.Leitura > 0;
      Preparo.Por(dir, "espaco", leu && Placa.MemTotal > 0 ? Espaco.Tam(Placa.MemTotal - Placa.Mem) + " livres de " + Espaco.Tam(Placa.MemTotal) : "Não consegui ler", leu); Preparo.Por(dir, "placa", !leu ? "Não consegui ler" : Placa.Ruim ? "Conexão fraca, veja Meu PC" : Placa.Temp > 0 ? Placa.Temp + " °C" + (Placa.Temp < 60 ? ", fria" : "") : "Respondendo", leu && !Placa.Ruim);
      var r = Preparo.Corrigir(dir, Verifica.Ver(dir), () => doConsole != null || pausa.Checked, motor.Log); Preparo.Por(dir, "windows", Preparo.Windows(r), r[1] == 0); motor.Log("PC preparado: " + string.Join("; ", Preparo.Ler(dir).Select(x => x.Value.Key).ToArray()));
    } catch (Exception x) { motor.Log("ERRO no preparo: " + x.Message); } Preparo.Por(dir, Preparo.FIM, "PC pronto"); });
  }
  // O menu fica pronto e escondido enquanto o jogo estiver aberto.
  void MenuDoJogo(HashSet<Jogo> ab) {
    bool vivo = false; try { vivo = menuJogo != null && !menuJogo.HasExited; } catch (InvalidOperationException) { } bool quer = ab.Count > 0 && menuLigado && daVez != null && daVez.Nome != "JogoTeste";
    if (!quer) { if (vivo) { Inicio.Chamar(true); menuJogo = null; } menuTentou = DateTime.MinValue; return; } if (vivo || (DateTime.Now - menuTentou).TotalSeconds < 30) return; menuTentou = DateTime.Now; Func<string, string> q = s => "\"" + (s ?? "").Replace("\"", "") + "\"";
    try { menuJogo = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--menu " + q(daVez.Nome) + " " + q(daVez.Titulo) + " " + q(Ficha.Numero(daVez)) + " " + q(string.Join("|", daVez.Procs))) { UseShellExecute = false }); } catch (Exception x) { motor.Log("ERRO menu do jogo: " + x.Message); }
  }
  bool usandoApp;
  void Atender() {
    var p = Pedido.Pegar(dir); if (p == null) return;
    if (p[0] == "alternar") Alternar(); else if (p[0] == "app") usandoApp = p.Length > 1 && p[1] == "1"; // navegador ou Discord na tela: nada deles pode ficar lento ou fechar
    else if (p[0] == "desistir") doConsole = null;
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
    if (consoleViu && ++semJogo >= (t == consoleTela ? 5 : 20)) { doConsole = null; abertosAntes = ab; AbrirConsole(true); }
  }

  void Jogar(Jogo g) {
    var t = Tela.Atual(); procs = Programa.Processos();
    if (t != null && !pausa.Checked) { atual = cand = t; ligadas = Troca.Conectadas(); var alvo = Alvo(g); daVez = g; auto.Destino = ligado ? g.Casa : null;
      folga.Mais(DateTime.Now); motor.Rodada(Alvo, Aberto); // primeiro os graficos, depois a tela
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
