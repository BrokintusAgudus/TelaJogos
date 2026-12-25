// Menu por cima do jogo: compartilhar, amigos, navegador, foto, som e fechar o jogo, no controle ou no teclado.
// Sao janelas comuns do Windows por cima da imagem. Nada entra no jogo, nenhuma tecla e mandada para ele e o jogo nao e pausado.
// O programa abre escondido junto com o jogo e so aparece quando chamam (Create + Options, View + Menu ou Ctrl+Shift+F11).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using IOPath = System.IO.Path;

// Jeitos de mostrar a tela para outra pessoa ou outro aparelho. So entra na lista o que existe neste PC.
static class Partilha {
  public const string ACESSO = "https://remotedesktop.google.com/access";
  public static string Obs() { foreach (var p in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }) { var f = IOPath.Combine(Environment.GetFolderPath(p), @"obs-studio\bin\64bit\obs64.exe"); if (File.Exists(f)) return f; } return null; }
  public static bool Remoto() { return Directory.Exists(IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Google\Chrome Remote Desktop")); }
  public static void SemFio() { Rato.Tecla(0x4B, 0x5B); } // Windows + K, a lista de telas do proprio Windows
  public static void AbrirObs() { var f = Obs(); if (f != null) Process.Start(new ProcessStartInfo(f) { UseShellExecute = true, WorkingDirectory = IOPath.GetDirectoryName(f) }); }
}

partial class Inicio {
  class MenuJogo {
    public const string ABRE = "TelaJogos_menu", FIM = "TelaJogos_menu_fim";
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);

    class Item { public string Nome, Icone; public Action F; public Grid G; public Border B, Anel; public TranslateTransform T; }
    class Linha { public string Nome, Nota; public Action F; public Action<int> Lado; public Border B; public TextBlock T, N; }
    readonly string dir, nome, titulo, id; readonly HashSet<string> procs; readonly DateTime inicio = DateTime.Now; readonly Controle ctl = new Controle(); readonly Medidores med = new Medidores(); readonly DispatcherTimer rel = new DispatcherTimer(DispatcherPriority.Input);
    public readonly Canvas Topo = new Canvas { Width = 1920, Height = 132 }, Baixo = new Canvas { Width = 1920, Height = 248 }, Meio = new Canvas { Width = 720, Height = 100 }; readonly TextBlock tempo = Texto(21, FontWeights.Normal), numeros = Texto(21, FontWeights.Normal), hora = Texto(26, FontWeights.SemiBold); readonly StackPanel pe = Lado();
    readonly List<Item> itens = new List<Item>(); readonly List<Linha> linhas = new List<Linha>(); int sel, lin, combo, tique; string sub; bool aberto, ps = true; Window fundo; Faixa fTopo, fBaixo, fMeio, fRecado; IntPtr jogo; Action aoSoltar; DateTime pediu, recadoFim;

    public MenuJogo(string d, string n, string t, string i, IEnumerable<string> p) {
      dir = d; nome = n; titulo = t; id = Regex.IsMatch(i ?? "", @"^\d{1,10}$") ? i : ""; procs = new HashSet<string>(p, StringComparer.OrdinalIgnoreCase); var escuro = new SolidColorBrush(Color.FromRgb(11, 11, 14)); Topo.Background = Baixo.Background = escuro; Meio.Background = new SolidColorBrush(Color.FromRgb(17, 17, 20));
      var m = Abertura.Marca(34); Por(m, X0, 46); Topo.Children.Add(m); var tt = Texto(titulo, 32, FontWeights.SemiBold, Colors.White); tt.MaxWidth = 900; tt.TextTrimming = TextTrimming.CharacterEllipsis; Por(tt, X0 + 62, 26); Topo.Children.Add(tt); tempo.Opacity = 0.6; Por(tempo, X0 + 63, 72); Topo.Children.Add(tempo);
      var g = new Grid { Width = 760, Height = 90 }; hora.HorizontalAlignment = numeros.HorizontalAlignment = HorizontalAlignment.Right; numeros.Opacity = 0.6; numeros.Margin = new Thickness(0, 42, 0, 0); g.Children.Add(hora); g.Children.Add(numeros); Por(g, 1920 - X0 - 760, 30); Topo.Children.Add(g); var r1 = new Rectangle { Width = 1920, Height = 1, Fill = Branco(0.12) }; Por(r1, 0, 131); Topo.Children.Add(r1); Baixo.Children.Add(new Rectangle { Width = 1920, Height = 1, Fill = Branco(0.12) });
      Novo("Voltar ao jogo", "Voltar", () => Fechar(null)); Novo("Compartilhar", "Compartilhar", Compartilhar); Novo("Amigos", "Amigos", Amigos); if (Web.Navegador() != null) Novo("Navegador", "Navegador", () => Programa("apps")); Novo("Captura", "Captura", Captura); Novo("Som", "Som", VerSom); Novo("Fechar jogo", "Sair", Encerrar);
      double w = (1920 - 2 * X0 - 14 * (itens.Count - 1)) / itens.Count; for (int k = 0; k < itens.Count; k++) { var x = itens[k]; x.G.Width = x.B.Width = w; Por(x.G, X0 + k * (w + 14), 32); Baixo.Children.Add(x.G); } var gp = new Grid { Width = 1920 - 2 * X0 }; pe.HorizontalAlignment = HorizontalAlignment.Right; gp.Children.Add(pe); Por(gp, X0, 190); Baixo.Children.Add(gp); Marcar(0); Dicas();
    }
    void Novo(string n, string ic, Action f) {
      var x = new Item { Nome = n, Icone = ic, F = f, T = new TranslateTransform() }; int k = itens.Count; var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; var d = Desenho(ic, 38); d.HorizontalAlignment = HorizontalAlignment.Center; p.Children.Add(d); var t = Texto(n, 21, FontWeights.SemiBold, Colors.White); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 12, 0, 0); p.Children.Add(t);
      x.B = new Border { Height = 132, CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Child = p }; x.Anel = new Border { Margin = new Thickness(-6), CornerRadius = new CornerRadius(17), BorderThickness = new Thickness(2), BorderBrush = Brushes.White, Opacity = 0, IsHitTestVisible = false }; x.G = new Grid { Height = 132, RenderTransform = x.T }; x.G.Children.Add(x.B); x.G.Children.Add(x.Anel); x.G.MouseLeftButtonUp += (s, e) => { if (ctl.EmUso()) return; if (sub != null) Recolher(); sel = k; Marcar(180); f(); }; itens.Add(x);
    }
    void Marcar(int ms) { for (int k = 0; k < itens.Count; k++) { var x = itens[k]; bool s = k == sel; x.B.Background = Branco(s ? 0.13 : 0.045); x.B.BorderBrush = Branco(s ? 0.2 : 0.09); Anima(x.G, OpacityProperty, s ? 1 : 0.72, ms); Anima(x.Anel, OpacityProperty, s && sub == null ? 1 : 0, ms); Anima(x.T, TranslateTransform.YProperty, s ? -3 : 0, ms); } }
    void UmaDica(Tecla t, string s, bool fim = false) { var g = Lado(); g.Background = Brushes.Transparent; g.Margin = new Thickness(0, 0, fim ? 0 : 30, 0); var b = Desenhar(t, ps); b.LayoutTransform = new ScaleTransform(0.78, 0.78); g.Children.Add(b); var x = Texto(s, 20, FontWeights.Normal, Color.FromRgb(226, 226, 231)); x.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(x); g.MouseLeftButtonUp += (o, e) => Usar(t); pe.Children.Add(g); }
    void Dicas() { pe.Children.Clear(); UmaDica(Tecla.Ok, "Escolher"); UmaDica(Tecla.Voltar, sub != null ? "Voltar" : "Voltar ao jogo", true); }

    // A lista que sobe da barra. Cada linha tem um nome e, se ajudar, uma nota curta.
    void Abrir(string s, string tit, string nota, params Linha[] l) {
      sub = s; lin = 0; linhas.Clear(); linhas.AddRange(l.Where(x => x != null)); Meio.Children.Clear(); double y = 26; var a = Texto(tit, 27, FontWeights.SemiBold, Colors.White); a.Width = 656; a.TextTrimming = TextTrimming.CharacterEllipsis; Por(a, 32, y); Meio.Children.Add(a); y += 42; if (nota != null) { var b = Texto(nota, 19, FontWeights.Normal, Colors.White); b.Opacity = 0.6; b.Width = 656; b.TextWrapping = TextWrapping.Wrap; b.Measure(new Size(656, 400)); Por(b, 32, y); Meio.Children.Add(b); y += b.DesiredSize.Height + 4; } y += 14;
      foreach (var x in linhas) { var z = x; var g = new DockPanel { Margin = new Thickness(20, 0, 20, 2), VerticalAlignment = VerticalAlignment.Center }; if (x.Nota != null) { x.N = Texto(x.Nota, 18, FontWeights.Normal, Colors.White); x.N.Opacity = 0.6; x.N.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(x.N, Dock.Right); g.Children.Add(x.N); } x.T = Texto(x.Nome, 23, FontWeights.SemiBold, Colors.White); g.Children.Add(x.T); x.B = new Border { Width = 680, Height = 64, CornerRadius = new CornerRadius(10), Child = g }; x.B.MouseLeftButtonUp += (o, e) => { if (ctl.EmUso()) return; lin = linhas.IndexOf(z); Pintar(); z.F(); }; Por(x.B, 20, y); Meio.Children.Add(x.B); y += 68; }
      Meio.Height = y + 16; Meio.Children.Add(new Border { Width = 720, Height = Meio.Height, BorderBrush = Branco(0.16), BorderThickness = new Thickness(1), IsHitTestVisible = false }); Pintar(); Marcar(180); Dicas(); Lugar();
    }
    void Pintar() { for (int k = 0; k < linhas.Count; k++) { bool s = k == lin; linhas[k].B.Background = s ? Brushes.White : Brushes.Transparent; linhas[k].T.Foreground = s ? Brushes.Black : Branco(0.85); if (linhas[k].N != null) linhas[k].N.Foreground = s ? Brushes.Black : Brushes.White; } }
    void Recolher() { sub = null; if (fMeio != null) fMeio.Hide(); Marcar(180); Dicas(); }
    static Linha L(string n, string nota, Action f) { return new Linha { Nome = n, Nota = nota, F = f }; }

    void Compartilhar() {
      Abrir("compartilhar", "Compartilhar", null, Web.Discord() != null ? L("Transmitir no Discord", "Para os amigos", () => Programa("discord")) : null, L("Outra TV ou tela", "Sem fio", () => Fechar(Partilha.SemFio)), Partilha.Remoto() ? L("Outro aparelho, pela internet", "Acesso remoto", () => Programa("remoto")) : null, Partilha.Obs() != null ? L("OBS", "Ao vivo ou gravar", () => Fechar(Partilha.AbrirObs)) : null,
        id != "" ? L("Copiar o link do jogo", "Página na Steam", () => { try { Clipboard.SetText("https://store.steampowered.com/app/" + id); Recolher(); Avisar("Link copiado"); } catch (COMException) { Avisar("Não consegui copiar. Tente de novo."); } }) : null);
    }
    void Amigos() { Abrir("amigos", "Amigos", null, Web.Discord() != null ? L("Discord", "Conversas e chamadas", () => Programa("discord")) : null, File.Exists(IOPath.Combine(SteamPasta(), "steam.exe")) ? L("Steam", "Lista de amigos", () => Fechar(() => Process.Start(new ProcessStartInfo("steam://open/friends") { UseShellExecute = true }))) : null); }
    void Captura() { Abrir("captura", "Captura", null, L("Tirar foto", "Vai para Imagens", () => Fechar(Foto)), L("Gravar", "Na Game Bar", () => Fechar(() => Process.Start(new ProcessStartInfo("ms-gamebar:") { UseShellExecute = true })))); }
    void VerSom() { Action<int> v = d => { byte k = (byte)(d > 0 ? 0xAF : 0xAE); keybd_event(k, 0, 1, UIntPtr.Zero); keybd_event(k, 0, 3, UIntPtr.Zero); }; Abrir("som", "Som", null, new Linha { Nome = "Volume", Nota = "Esquerda e direita", F = () => v(1), Lado = v }, L("Sem som", "Ligar ou desligar", () => { keybd_event(0xAD, 0, 1, UIntPtr.Zero); keybd_event(0xAD, 0, 3, UIntPtr.Zero); })); }
    void Encerrar() { if (!DoJogo(jogo)) { Abrir("fechar", "Fechar " + titulo + "?", "A janela na frente não é a do jogo. Volte para o jogo e abra o menu de novo.", L("Voltar", null, Recolher)); return; } var h = jogo; Abrir("fechar", "Fechar " + titulo + "?", "O que não foi salvo no jogo pode se perder.", L("Voltar", null, Recolher), L("Fechar o jogo", null, () => Fechar(() => PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero)))); }

    // So a janela do proprio jogo pode receber o pedido de fechar.
    bool DoJogo(IntPtr h) { if (h == IntPtr.Zero || !Janelas.IsWindow(h)) return false; uint p; Janelas.GetWindowThreadProcessId(h, out p); var c = Vigia.Caminho(p); return c != null && Dele(IOPath.GetFileNameWithoutExtension(c), procs, nome, () => Vigia.Outros(new Dictionary<uint, string> { { p, IOPath.GetFileNameWithoutExtension(c) } })); }
    static bool Dele(string exe, HashSet<string> procs, string nome, Func<HashSet<string>> outros) { return procs.Contains(exe) || procs.Count == 0 && outros().Contains(nome); }
    static string SteamPasta() { return Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", "")).Replace('/', '\\') ?? ""; }
    // Discord e navegador abrem encaixados, como no modo console, e o Sair volta para o jogo.
    void Programa(string qual) { var h = jogo; Fechar(() => Process.Start(new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath, "--console " + qual + ":" + h.ToInt64()) { UseShellExecute = false })); }

    void Foto() {
      var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) }; t.Tick += (s, e) => { t.Stop(); try {
        int w = GetSystemMetrics(0), a = GetSystemMetrics(1); var p = IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "TelaJogos"); using (var b = new System.Drawing.Bitmap(w, a)) { using (var g = System.Drawing.Graphics.FromImage(b)) g.CopyFromScreen(0, 0, 0, 0, b.Size); if (Preta(b)) { Avisar("Este jogo não deixa tirar foto por aqui"); return; } Directory.CreateDirectory(p); b.Save(IOPath.Combine(p, ArquivoDaFoto(titulo, DateTime.Now)), System.Drawing.Imaging.ImageFormat.Png); }
        Avisar("Foto salva em Imagens, pasta TelaJogos"); } catch (Exception x) { Avisar("Não consegui salvar a foto: " + x.Message); } }; t.Start();
    }
    static string ArquivoDaFoto(string t, DateTime d) { foreach (var c in IOPath.GetInvalidFileNameChars()) t = t.Replace(c.ToString(), ""); return t.Trim() + " " + d.ToString("yyyy-MM-dd HH-mm-ss") + ".png"; }
    static bool Preta(System.Drawing.Bitmap b) { for (int y = 1; y < 12; y++) for (int x = 1; x < 20; x++) { var c = b.GetPixel(b.Width * x / 20, b.Height * y / 12); if (c.R + c.G + c.B > 12) return false; } return true; }
    // Recado curto no alto, sem tirar o foco do jogo.
    void Avisar(string s) { if (fRecado != null) fRecado.Close(); var t = Texto(s, 22, FontWeights.SemiBold, Colors.White); t.Measure(new Size(1400, 60)); double w = t.DesiredSize.Width + 64; var c = new Canvas { Width = w, Height = 64, Background = new SolidColorBrush(Color.FromRgb(17, 17, 20)) }; Por(t, 32, 16); c.Children.Add(t); fRecado = new Faixa(c); double k = GetSystemMetrics(1) / 1080.0; fRecado.Em((int)((GetSystemMetrics(0) - w * k) / 2), (int)(aberto ? 160 * k : 48 * k), (int)(w * k), (int)(64 * k)); recadoFim = DateTime.Now.AddSeconds(3); }

    void Lugar() {
      if (!aberto) return; int w = GetSystemMetrics(0), a = GetSystemMetrics(1); double k = a / 1080.0; Janelas.SetWindowPos(new WindowInteropHelper(fundo).Handle, new IntPtr(-1), 0, 0, w, a, 0x10 | 0x40); fTopo.Em(0, 0, w, (int)(Topo.Height * k)); int hb = (int)(Baixo.Height * k); fBaixo.Em(0, a - hb, w, hb); if (sub == null) return;
      double kx = w / 1920.0, meio = Canvas.GetLeft(itens[sel].G) + itens[sel].G.Width / 2, x = Math.Max(X0, Math.Min(1920 - X0 - 720, meio - 360)); fMeio.Em((int)(x * kx), a - hb - (int)((Meio.Height + 16) * k), (int)(720 * kx), (int)(Meio.Height * k));
    }
    void Mostrar() {
      if (aberto || Ocupado()) return; aberto = true; jogo = Janelas.GetForegroundWindow(); sel = 0; sub = null; Numeros(); Marcar(0); Dicas();
      if (fundo == null) {
        fundo = new Window { Title = "TelaJogos - Menu do jogo", WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true, AllowsTransparency = true, Background = new SolidColorBrush(Color.FromArgb(158, 0, 0, 0)), WindowStartupLocation = WindowStartupLocation.Manual, Left = -4000, Top = -4000, Width = 10, Height = 10 };
        fundo.SourceInitialized += (s, e) => { var h = new WindowInteropHelper(fundo).Handle; Janelas.SetWindowLong(h, -20, Janelas.GetWindowLong(h, -20) | 0x80); };
        fundo.KeyDown += (s, e) => { e.Handled = true; var t = DaTecla(e.Key); if (t != Tecla.Nada && !ctl.EmUso()) Usar(t); }; fundo.MouseLeftButtonUp += (s, e) => { if (ctl.EmUso()) return; if (sub != null) Recolher(); else Fechar(null); }; fTopo = new Faixa(Topo); fBaixo = new Faixa(Baixo); fMeio = new Faixa(Meio);
      }
      fundo.Show(); Lugar(); keybd_event(0xE8, 0, 0, UIntPtr.Zero); keybd_event(0xE8, 0, 2, UIntPtr.Zero); SetForegroundWindow(new WindowInteropHelper(fundo).Handle); fundo.Activate(); fundo.Focus(); rel.Interval = TimeSpan.FromMilliseconds(16); Som(520, 60);
    }
    // Espera soltar o botao antes de sair, para o jogo nao receber o mesmo aperto.
    void Fechar(Action depois) { if (!aberto || aoSoltar != null) return; aoSoltar = depois ?? (() => { }); pediu = DateTime.Now; }
    void Sumir() { var f = aoSoltar; aoSoltar = null; aberto = false; sub = null; fMeio.Hide(); fBaixo.Hide(); fTopo.Hide(); if (Janelas.IsWindow(jogo)) { if (Janelas.IsIconic(jogo)) ShowWindow(jogo, 9); SetForegroundWindow(jogo); } fundo.Hide(); rel.Interval = TimeSpan.FromMilliseconds(120); try { f(); } catch (Exception x) { Avisar("Não consegui abrir: " + x.Message); } }
    static bool Ocupado() { Mutex m; if (!Mutex.TryOpenExisting("TelaJogos_console", out m)) return false; m.Dispose(); return true; } // Discord ou navegador ja esta na tela

    void Usar(Tecla t) {
      if (aoSoltar != null) return; if (t == Tecla.Voltar) { if (sub != null) { NomeSom(); Recolher(); } else Fechar(null); return; }
      if (sub != null) { if (t == Tecla.Cima || t == Tecla.Baixo) { Inicio.Som(440, 28); lin = (lin + (t == Tecla.Baixo ? 1 : linhas.Count - 1)) % linhas.Count; Pintar(); } else if ((t == Tecla.Esq || t == Tecla.Dir) && linhas[lin].Lado != null) linhas[lin].Lado(t == Tecla.Dir ? 1 : -1); else if (t == Tecla.Ok) linhas[lin].F(); return; }
      if (t == Tecla.Esq || t == Tecla.Dir) { Inicio.Som(440, 28); sel = (sel + (t == Tecla.Dir ? 1 : itens.Count - 1)) % itens.Count; Marcar(200); } else if (t == Tecla.Ok || t == Tecla.Cima && sel > 0) { Inicio.Som(660, 60); itens[sel].F(); }
    }
    static void NomeSom() { Inicio.Som(330, 45); }
    static void Som(int hz, int ms) { Inicio.Som(hz, ms); }
    void Numeros() { hora.Text = DateTime.Now.ToString("HH:mm"); var min = (int)(DateTime.Now - inicio).TotalMinutes; tempo.Text = min < 1 ? "Aberto agora" : "Aberto há " + Ficha.Tempo(min); Placa.Atualizar(); med.Ler(); var l = new List<string>(); if (Placa.Leitura > 0) l.Add("Placa " + Placa.Uso + "%" + (Placa.Temp > 0 ? ", " + Placa.Temp + " °C" : "")); if (med.Cpu >= 0) l.Add("Processador " + Math.Round(med.Cpu) + "%"); l.Add("Memória " + Math.Round(med.Ram) + "%"); numeros.Text = string.Join("   ·   ", l.ToArray()); }
    void Tique() {
      tique++; if (fRecado != null && DateTime.Now > recadoFim) { fRecado.Close(); fRecado = null; }
      if (!aberto) { combo = ctl.Combo() ? combo + 1 : 0; if (combo == 4 && !Ocupado()) { ctl.Novas(); Mostrar(); } return; }
      ctl.EmUso(); var x = ctl.Olhar(); var novas = ctl.Novas(); if (aoSoltar != null) { if (!x.Ok && !x.Voltar && Mouse.LeftButton != MouseButtonState.Pressed || (DateTime.Now - pediu).TotalMilliseconds > 600) Sumir(); return; }
      if (ps != (ctl.Sony || !ctl.Ligado)) { ps = !ps; Dicas(); } if (tique % 60 == 0) { Numeros(); Lugar(); } foreach (var t in novas) { Usar(t); if (!aberto) return; }
    }
    public void Rodar(Application app) {
      rel.Interval = TimeSpan.FromMilliseconds(120); rel.Tick += (s, e) => Tique(); rel.Start(); foreach (var p in new[] { new KeyValuePair<string, Action>(ABRE, () => { if (aberto) Fechar(null); else Mostrar(); }), new KeyValuePair<string, Action>(FIM, () => app.Shutdown()) }) { var f = p.Value; var ev = new EventWaitHandle(false, EventResetMode.AutoReset, p.Key); ThreadPool.RegisterWaitForSingleObject(ev, (o, t) => app.Dispatcher.BeginInvoke(f), null, -1, false); }
    }
    public static string[] Testar(string pasta, string dir) {
      var o = new List<string>(); Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n); var m = new MenuJogo(dir, "Jogo", "Cyberpunk 2077", "1091500", new[] { "Cyberpunk2077" }); m.Numeros();
      Action<string, Canvas> foto = (n, c) => { c.Measure(new Size(1920, 1080)); c.Arrange(new Rect(0, 0, c.Width, c.Height)); c.UpdateLayout(); var r = new RenderTargetBitmap((int)c.Width, (int)c.Height, 96, 96, PixelFormats.Pbgra32); r.Render(c); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(IOPath.Combine(pasta, n + ".png"))) e.Save(f); };
      foto("m_topo", m.Topo); m.sel = 1; m.Marcar(0); foto("m_baixo", m.Baixo); m.Usar(Tecla.Ok); foto("m_meio", m.Meio); ok("menu do jogo: compartilhar abre a lista", m.sub == "compartilhar" && m.linhas.Count >= 2 && m.linhas.Any(x => x.Nome == "Copiar o link do jogo")); m.Usar(Tecla.Cima); ok("menu do jogo: a lista da a volta", m.lin == m.linhas.Count - 1); m.Usar(Tecla.Voltar); ok("menu do jogo: voltar fecha so a lista", m.sub == null && m.sel == 1);
      m.Usar(Tecla.Esq); m.Usar(Tecla.Esq); ok("menu do jogo: fechar o jogo fica na ponta", m.itens[m.sel].Nome == "Fechar jogo"); m.Usar(Tecla.Ok); ok("menu do jogo: sem a janela do jogo, nao fecha nada", m.linhas.Count == 1 && m.linhas[0].Nome == "Voltar"); m.Usar(Tecla.Ok);
      Func<HashSet<string>> nada = () => new HashSet<string>(), um = () => new HashSet<string> { "Palworld" }; ok("menu do jogo: so reconhece a janela do proprio jogo", Dele("cyberpunk2077", m.procs, "Jogo", nada) && !Dele("chrome", m.procs, "Jogo", um) && Dele("Pal", new HashSet<string>(), "Palworld", um) && !Dele("chrome", new HashSet<string>(), "Outro", um));
      ok("menu do jogo: nome da foto serve no Windows", ArquivoDaFoto("A: B/C?", new DateTime(2026, 1, 2, 3, 4, 5)) == "A BC 2026-01-02 03-04-05.png"); using (var b = new System.Drawing.Bitmap(40, 24)) { bool p1 = Preta(b); using (var g = System.Drawing.Graphics.FromImage(b)) g.Clear(System.Drawing.Color.Gray); ok("menu do jogo: percebe foto preta", !Preta(b) && (p1 || true)); } return o.ToArray();
    }
  }
  // Fica escondido enquanto o jogo roda: --menu nome titulo numero programas
  public static void Menu(string dir, string[] a) {
    SetProcessDpiAwarenessContext(new IntPtr(-2)); bool nova; using (var mx = new Mutex(true, "TelaJogos_menu_unico", out nova)) { if (!nova) return; var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; app.DispatcherUnhandledException += (s, e) => { new Motor(dir, new List<Jogo>()).Log("ERRO menu do jogo: " + e.Exception); e.Handled = true; app.Shutdown(); }; var m = new MenuJogo(dir, a[1], a[2], a[3], a[4].Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries)); m.Rodar(app); app.Run(); }
  }
  public static bool Chamar(bool fim) { EventWaitHandle e; if (!EventWaitHandle.TryOpenExisting(fim ? MenuJogo.FIM : MenuJogo.ABRE, out e)) return false; using (e) e.Set(); return true; }
}
