// Aplicativos dentro do modo console: navegador, Discord e sites, sem passar pela area de trabalho.
// A janela de verdade do programa fica encaixada embaixo de uma barra nossa, entao os logins da pessoa valem e a chamada do Discord nao cai.
// O controle vira mouse e teclado so enquanto um aplicativo esta na tela.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using IOPath = System.IO.Path;

// Mouse e teclado simulados, com uma marca nossa. A Steam tambem transforma o controle em mouse: enquanto o controle esta em uso, o que ela manda e barrado.
static class Rato {
  [StructLayout(LayoutKind.Sequential)] struct MOUSE { public int dx, dy, dados; public uint flags, time; public IntPtr extra; }
  [StructLayout(LayoutKind.Sequential)] struct TECLADO { public ushort vk, scan; public uint flags, time; public IntPtr extra; }
  [StructLayout(LayoutKind.Explicit, Size = 40)] struct ENTRADA { [FieldOffset(0)] public int tipo; [FieldOffset(8)] public MOUSE m; [FieldOffset(8)] public TECLADO k; }
  [StructLayout(LayoutKind.Sequential)] struct GM { public int x, y; public uint dados, flags, time; public IntPtr extra; }
  [StructLayout(LayoutKind.Sequential)] struct GK { public uint vk, scan, flags, time; public IntPtr extra; }
  [StructLayout(LayoutKind.Sequential)] public struct PT { public int x, y; }
  [StructLayout(LayoutKind.Sequential)] struct CUR { public int tam, flags; public IntPtr h; public PT p; }
  delegate IntPtr Gancho(int c, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] static extern uint SendInput(uint n, ENTRADA[] e, int t);
  [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, Gancho f, IntPtr m, uint t);
  [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
  [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int c, IntPtr w, IntPtr l);
  [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);
  [DllImport("user32.dll")] public static extern bool GetCursorPos(out PT p);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CUR c);
  [DllImport("user32.dll")] static extern IntPtr LoadCursor(IntPtr i, int n);
  static readonly IntPtr MARCA = new IntPtr(0x7E1A); static readonly Gancho gm = Mouse, gk = Teclas; static IntPtr hm, hk; public static Func<bool> EmUso;

  static void Mandar(params ENTRADA[] e) { SendInput((uint)e.Length, e, Marshal.SizeOf(typeof(ENTRADA))); }
  static ENTRADA M(uint f, int d) { var e = new ENTRADA(); e.m.flags = f; e.m.dados = d; e.m.extra = MARCA; return e; }
  static ENTRADA K(int vk, int scan, uint f) { var e = new ENTRADA { tipo = 1 }; e.k.vk = (ushort)vk; e.k.scan = (ushort)scan; e.k.flags = f; e.k.extra = MARCA; return e; }
  public static void Botao(bool desce, bool direito = false) { Mandar(M(direito ? (desce ? 8u : 16u) : (desce ? 2u : 4u), 0)); }
  public static void Roda(int v) { Mandar(M(0x800, v)); }
  static uint Longa(int vk) { return vk >= 0x21 && vk <= 0x2E || vk >= 0xA6 && vk <= 0xB7 ? 1u : 0u; } // setas e teclas de som pedem o sinal de tecla estendida
  public static void Tecla(int vk, params int[] junto) { Mandar(junto.Select(x => K(x, 0, 0)).Concat(new[] { K(vk, 0, Longa(vk)), K(vk, 0, Longa(vk) | 2) }).Concat(junto.Reverse().Select(x => K(x, 0, 2))).ToArray()); }
  public static void Texto(string s) { foreach (var c in s) Mandar(K(0, c, 4), K(0, c, 6)); }
  // O ponteiro virou o risco de texto: a pessoa clicou em um campo de escrever.
  public static bool EmTexto() { var c = new CUR { tam = Marshal.SizeOf(typeof(CUR)) }; return GetCursorInfo(ref c) && c.h != IntPtr.Zero && c.h == LoadCursor(IntPtr.Zero, 32513); }

  public static bool Barrar(bool simulada, IntPtr extra, bool uso) { return simulada && extra != MARCA && uso; }
  public static bool Nossa(IntPtr e) { return e == MARCA; }
  static IntPtr Mouse(int c, IntPtr w, IntPtr l) { if (c == 0) { var m = (GM)Marshal.PtrToStructure(l, typeof(GM)); if (Barrar((m.flags & 1) != 0, m.extra, EmUso())) return new IntPtr(1); } return CallNextHookEx(hm, c, w, l); }
  static IntPtr Teclas(int c, IntPtr w, IntPtr l) { if (c == 0) { var k = (GK)Marshal.PtrToStructure(l, typeof(GK)); if ((k.flags & 0x80) == 0 && Barrar((k.flags & 0x10) != 0, k.extra, EmUso())) return new IntPtr(1); } return CallNextHookEx(hk, c, w, l); } // soltar tecla sempre passa, para nenhuma ficar presa
  public static void Filtro(bool sim) {
    if (sim && hm == IntPtr.Zero) { var m = GetModuleHandle(null); hm = SetWindowsHookEx(14, gm, m, 0); hk = SetWindowsHookEx(13, gk, m, 0); }
    else if (!sim && hm != IntPtr.Zero) { UnhookWindowsHookEx(hm); UnhookWindowsHookEx(hk); hm = hk = IntPtr.Zero; }
  }
}

// Janelas de outros programas: achar, encaixar na tela e devolver como estavam.
static class Janelas {
  [StructLayout(LayoutKind.Sequential)] public struct RET { public int l, t, r, b; }
  [StructLayout(LayoutKind.Sequential)] public struct LUGAR { public int tam, flags, mostra; public Rato.PT min, max; public RET normal; }
  delegate bool Cada(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumWindows(Cada f, IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr h, Cada f, IntPtr l);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RET r);
  [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
  [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
  [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int l, int a, uint f);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
  [DllImport("user32.dll")] static extern bool GetWindowPlacement(IntPtr h, ref LUGAR l);
  [DllImport("user32.dll")] static extern bool SetWindowPlacement(IntPtr h, ref LUGAR l);
  [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);

  static string Classe(IntPtr h) { var s = new StringBuilder(80); GetClassNameW(h, s, 80); return s.ToString(); }
  public static string Titulo(IntPtr h) { var s = new StringBuilder(300); GetWindowTextW(h, s, 300); return s.ToString(); }
  public static string Dono(IntPtr h) { uint p; GetWindowThreadProcessId(h, out p); try { using (var x = Process.GetProcessById((int)p)) return x.ProcessName; } catch (Exception) { return ""; } }
  public static bool Boa(IntPtr h) { if (!IsWindowVisible(h) || Classe(h) != "Chrome_WidgetWin_1" || (GetWindowLong(h, -20) & 0x80) != 0 || Titulo(h) == "") return false; RET r; GetWindowRect(h, out r); return IsIconic(h) || r.r - r.l >= 420 && r.b - r.t >= 320; }
  public static List<IntPtr> De(string exe) { var l = new List<IntPtr>(); EnumWindows((h, x) => { if (Boa(h) && string.Equals(Dono(h), exe, StringComparison.OrdinalIgnoreCase)) l.Add(h); return true; }, IntPtr.Zero); return l; }
  public static LUGAR Guardar(IntPtr h) { var l = new LUGAR { tam = Marshal.SizeOf(typeof(LUGAR)) }; GetWindowPlacement(h, ref l); return l; }
  public static void Devolver(IntPtr h, LUGAR l) { if (!IsWindow(h)) return; SetWindowPos(h, new IntPtr(-2), 0, 0, 0, 0, 0x13); if (l.mostra == 2) l.mostra = 7; else if (l.mostra == 1) l.mostra = 4; SetWindowPlacement(h, ref l); }
  public static void Fechar(IntPtr h) { if (IsWindow(h)) PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); }
  // Filme em tela cheia: o programa tira a propria moldura e ocupa a tela toda.
  public static bool Cheia(IntPtr h, int w, int a) { RET r; GetWindowRect(h, out r); return (GetWindowLong(h, -16) & 0xC00000) == 0 && r.l == 0 && r.t == 0 && r.r == w && r.b == a; }
  // Deixa so o conteudo aparecendo, da barra ate o fim da tela: a moldura do programa fica escondida atras da barra.
  public static void Encaixar(IntPtr h, int w, int a, int barra) {
    if (IsIconic(h) || IsZoomed(h)) ShowWindow(h, 9); RET f, c; GetWindowRect(h, out f); c = f; int maior = 0; EnumChildWindows(h, (x, l) => { if (Classe(x) == "Chrome_RenderWidgetHostHWND" && IsWindowVisible(x)) { RET q; GetWindowRect(x, out q); int t = (q.r - q.l) * (q.b - q.t); if (t > maior) { maior = t; c = q; } } return true; }, IntPtr.Zero);
    int e = Folga(c.l - f.l), t0 = Folga(c.t - f.t, 160), d = Folga(f.r - c.r), b = Folga(f.b - c.b); int X = -e, Y = barra - t0, L = w + e + d, A = a - barra + t0 + b; if (f.l != X || f.t != Y || f.r - f.l != L || f.b - f.t != A) SetWindowPos(h, new IntPtr(-1), X, Y, L, A, 0x10 | 0x40); else SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x13);
  }
  static int Folga(int v, int max = 24) { return v < 0 || v > max ? 0 : v; }
}

// Faixa sempre por cima que nunca rouba o foco do programa: serve para a barra e para o teclado.
class Faixa : Window {
  public Faixa(UIElement dentro) { WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true; Focusable = false; Background = Brushes.Black; WindowStartupLocation = WindowStartupLocation.Manual; Left = Top = -4000; Width = Height = 10; Content = new Viewbox { Stretch = Stretch.Fill, Child = dentro }; SourceInitialized += (s, e) => { var h = Alca; Janelas.SetWindowLong(h, -20, Janelas.GetWindowLong(h, -20) | 0x08000000 | 0x80); }; }
  public IntPtr Alca { get { return new WindowInteropHelper(this).Handle; } }
  public void Em(int x, int y, int l, int a) { if (!IsVisible) Show(); Janelas.SetWindowPos(Alca, new IntPtr(-1), x, y, l, a, 0x10 | 0x40); }
}

// Teclado na tela. Com Campo, escreve em uma linha dele (endereco); sem Campo, digita direto no programa.
class Teclado {
  public const int ALT = 452; static readonly string[] letras = { "1234567890", "qwertyuiop", "asdfghjklç", "zxcvbnm,.?", "áàâãéêíóôõ" }, sinais = { "1234567890", "@#$%&*()-_", "+=/\\|<>[]{", "}!?;:'\"`~^", "úü°ºª§€£¢•" };
  public readonly Canvas Tela = new Canvas { Width = 1920, Height = ALT, Background = new SolidColorBrush(Color.FromRgb(11, 11, 13)) }; readonly List<List<Tecl>> linhas = new List<List<Tecl>>(); int l = 1, c; bool maius, sinal; TextBlock campo; public string Campo; public Action<string> Digita; public Action Apaga, Entra;
  class Tecl { public Border B; public TextBlock T; public Action F; public double Meio; }
  public Teclado() { Montar(); }
  public string Aqui { get { return linhas[l][c].T.Text; } }
  public void Abrir(string valor) { Campo = valor; l = 1; c = 0; maius = sinal = false; Montar(); }
  void Montar() {
    Tela.Children.Clear(); linhas.Clear(); double topo = 22; const double L = 118, A = 56, V = 10; double x0 = (1920 - 10 * L - 9 * V) / 2; campo = null;
    if (Campo != null) { campo = Inicio.Texto(30, FontWeights.Normal); campo.Width = 10 * L + 9 * V; campo.TextTrimming = TextTrimming.CharacterEllipsis; Canvas.SetLeft(campo, x0); Canvas.SetTop(campo, 10); Tela.Children.Add(campo); topo = 60; }
    double a2 = Campo != null ? 50 : A; var q = sinal ? sinais : letras; for (int i = 0; i < 5; i++) { var li = new List<Tecl>(); for (int k = 0; k < 10; k++) { var s = q[i][k].ToString(); if (maius && !sinal) s = s.ToUpper(); li.Add(Nova(s, x0 + k * (L + V), topo + i * (a2 + V), L, a2, () => Escrever(s))); } linhas.Add(li); }
    double y = topo + 5 * (a2 + V), x = x0; var ul = new List<Tecl>(); Action<string, double, Action> por = (s, w, f) => { ul.Add(Nova(s, x, y, w, a2, f)); x += w + V; }; por(maius ? "ABC" : "abc", L, Maiuscula); por(sinal ? "letras" : "#+=", L, Sinais); por("@", L, () => Escrever("@")); por("espaço", 4 * L + 3 * V, () => Escrever(" ")); por(".com", L, () => Escrever(".com")); por("apagar", L, Apagar); por(Campo != null ? "abrir" : "enter", L, Entrar); linhas.Add(ul); Mostrar();
  }
  Tecl Nova(string s, double x, double y, double w, double h, Action f) {
    var t = Inicio.Texto(s.Length > 1 ? 22 : 27, FontWeights.SemiBold); t.Text = s; t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; var b = new Border { Width = w, Height = h, CornerRadius = new CornerRadius(7), Child = t }; Canvas.SetLeft(b, x); Canvas.SetTop(b, y); Tela.Children.Add(b); var r = new Tecl { B = b, T = t, F = f, Meio = x + w / 2 }; b.MouseLeftButtonUp += (o, e) => { e.Handled = true; f(); }; return r;
  }
  void Mostrar() { for (int i = 0; i < linhas.Count; i++) for (int k = 0; k < linhas[i].Count; k++) { bool s = i == l && k == c; var t = linhas[i][k]; t.B.Background = new SolidColorBrush(s ? Colors.White : Color.FromRgb(28, 28, 32)); t.T.Foreground = new SolidColorBrush(s ? Color.FromRgb(9, 9, 11) : Color.FromRgb(232, 232, 236)); } if (campo != null) { bool v = Campo == ""; campo.Text = v ? "Pesquise ou digite um endereço" : Campo + "|"; campo.Foreground = new SolidColorBrush(v ? Color.FromRgb(150, 151, 160) : Colors.White); } }
  public void Escrever(string s) { if (Campo != null) Campo += s; else Digita(s); if (maius) { maius = false; Montar(); } else Mostrar(); }
  public void Apagar() { if (Campo == null) Apaga(); else if (Campo.Length > 0) { Campo = Campo.Substring(0, Campo.Length - 1); Mostrar(); } }
  void Entrar() { Entra(); } void Maiuscula() { maius = !maius; Montar(); } void Sinais() { sinal = !sinal; Montar(); }
  public void Usar(Tecla t) {
    if (t == Tecla.Ok) linhas[l][c].F(); else if (t == Tecla.Quadrado) Apagar(); else if (t == Tecla.Triangulo) Escrever(" "); else if (t == Tecla.Opcoes) Entrar(); else if (t == Tecla.L1) Maiuscula(); else if (t == Tecla.R1) Sinais();
    else if (t == Tecla.Esq || t == Tecla.Dir) { int n = linhas[l].Count; c = (c + (t == Tecla.Dir ? 1 : n - 1)) % n; Mostrar(); }
    else if (t == Tecla.Cima || t == Tecla.Baixo) { double m = linhas[l][c].Meio; l = (l + (t == Tecla.Baixo ? 1 : linhas.Count - 1)) % linhas.Count; c = Enumerable.Range(0, linhas[l].Count).OrderBy(i => Math.Abs(linhas[l][i].Meio - m)).First(); Mostrar(); } // cai na tecla logo abaixo, mesmo com larguras diferentes
  }
}

static class Web {
  // O que a pessoa digitou vira endereco ou pesquisa. So http e https passam.
  public static string Endereco(string s) {
    s = (s ?? "").Trim(); if (s == "") return null; Uri u; if (Regex.IsMatch(s, "^https?://", RegexOptions.IgnoreCase)) return Uri.TryCreate(s, UriKind.Absolute, out u) && u.Host != "" ? u.AbsoluteUri : null;
    if (Regex.IsMatch(s, @"^[^\s/:@?#]+\.[a-z]{2,}(:\d+)?([/?#]\S*)?$", RegexOptions.IgnoreCase) && Uri.TryCreate("https://" + s, UriKind.Absolute, out u)) return u.AbsoluteUri;
    return "https://www.google.com/search?q=" + Uri.EscapeDataString(s);
  }
  public static bool Pesquisa(string u) { return u.StartsWith("https://www.google.com/search?"); }
  static string Exe(string nome) { foreach (var r in new[] { Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine }) using (var k = r.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\" + nome + ".exe")) { var p = k == null ? null : (k.GetValue("") as string ?? "").Trim('"'); if (!string.IsNullOrEmpty(p) && File.Exists(p)) return p; } return null; }
  // O navegador padrao, quando ele sabe abrir uma pagina sem abas; senao, o Edge, que vem no Windows.
  public static string Navegador() {
    string id = ""; try { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice")) if (k != null) id = k.GetValue("ProgId") as string ?? ""; } catch (System.Security.SecurityException) { }
    return (id.StartsWith("Chrome") ? Exe("chrome") : id.StartsWith("Brave") ? Exe("brave") : null) ?? Exe("msedge") ?? Exe("chrome") ?? Exe("brave");
  }
  public static string Discord() { var p = IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Discord\Update.exe"); return File.Exists(p) ? p : null; }
  static string Arq(string dir) { return IOPath.Combine(dir, "enderecos.txt"); }
  public static List<string> Recentes(string dir) { try { return File.Exists(Arq(dir)) ? File.ReadAllLines(Arq(dir)).Where(x => Endereco(x) != null).Take(5).ToList() : new List<string>(); } catch (IOException) { return new List<string>(); } }
  // Guarda so enderecos digitados, nunca pesquisas, e sem o que vem depois do nome do site.
  public static void Lembrar(string dir, string u) { if (Pesquisa(u)) return; try { var h = new Uri(u).Host; var l = Recentes(dir).Where(x => x != h).ToList(); l.Insert(0, h); File.WriteAllLines(Arq(dir), l.Take(5).ToArray()); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
}

partial class Inicio {
  // ---- Tela de aplicativos
  class Bloco { public string Nome, Url; public Action F; public ImageSource Ico; public Border B; public TextBlock T, Sub; }
  readonly Canvas telaApps = new Canvas { Width = 1920, Height = 1080, Opacity = 0, Visibility = Visibility.Collapsed }; readonly List<List<Bloco>> blocos = new List<List<Bloco>>(); int bl, bc; readonly List<Ficha> programasTV;
  static readonly string[][] sites = { new[] { "YouTube", "https://www.youtube.com" }, new[] { "Netflix", "https://www.netflix.com" }, new[] { "Twitch", "https://www.twitch.tv" }, new[] { "Prime Video", "https://www.primevideo.com" }, new[] { "Spotify", "https://open.spotify.com" } };

  void VerApps() { Som(520, 60); MontarApps(); modo = "apps"; opcoes.Clear(); telaApps.Visibility = Visibility.Visible; Anima(telaApps, OpacityProperty, 1, 260); Anima(frente, OpacityProperty, 0, 220); }
  void SairApps() { modo = ""; Anima(telaApps, OpacityProperty, 0, 200); telaApps.Visibility = Visibility.Collapsed; Anima(frente, OpacityProperty, 1, 260); }
  void MontarApps() {
    telaApps.Children.Clear(); blocos.Clear(); telaApps.Children.Add(new Rectangle { Width = 1920, Height = 1080, Fill = new SolidColorBrush(Color.FromArgb(214, 6, 6, 8)) }); double y = 176; var p = new List<Bloco>(); var disc = Web.Discord(); if (disc != null) p.Add(new Bloco { Nome = "Discord", Ico = IconeDe(Achar1(IOPath.GetDirectoryName(disc))), F = AbrirDiscord }); var nav = Web.Navegador(); if (nav != null) p.Add(new Bloco { Nome = "Navegador", Ico = IconeDe(nav), F = AbrirNavegador });
    foreach (var f in programasTV) { var x = f; p.Add(new Bloco { Nome = f.G.Titulo == "Steam em tela cheia" ? "Steam" : f.G.Titulo, Ico = Icone(f), F = () => Jogar(x) }); } Fileira(p, ref y, 210, null); if (nav != null) { Fileira(sites.Select(s => new Bloco { Nome = s[0], F = () => AbrirSite(s[1]) }).ToList(), ref y, 132, "Assistir e ouvir"); Fileira(Web.Recentes(dir).Select(s => new Bloco { Nome = Regex.Replace(s, @"^www\.", ""), F = () => AbrirSite(Web.Endereco(s)) }).ToList(), ref y, 100, "Endereços recentes"); }
    bl = Math.Min(bl, Math.Max(0, blocos.Count - 1)); if (blocos.Count > 0) bc = Math.Min(bc, blocos[bl].Count - 1); var g = new Grid { Width = 1920 - 2 * X0 }; var d = Lado(); d.HorizontalAlignment = HorizontalAlignment.Right; Dica(d, Tecla.Ok, "Abrir"); if (nav != null) Dica(d, Tecla.Triangulo, "Pesquisar na internet"); Dica(d, Tecla.Voltar, "Jogos", true); g.Children.Add(d); Por(g, X0, 996); telaApps.Children.Add(g); MarcarApps();
  }
  static string Achar1(string pasta) { try { return Directory.GetDirectories(pasta, "app-*").OrderByDescending(Directory.GetLastWriteTime).Select(x => IOPath.Combine(x, "Discord.exe")).FirstOrDefault(File.Exists); } catch (IOException) { return null; } }
  static ImageSource IconeDe(string exe) { return exe == null ? null : Icone(new Ficha { Icone = exe }); }
  void Fileira(List<Bloco> l, ref double y, double alt, string tit) {
    if (l.Count == 0) return; if (tit != null) { var t = Texto(tit, 22, FontWeights.Normal, CLARO); Por(t, X0, y); telaApps.Children.Add(t); y += 44; } const double W = 331, V = 18; int linha = blocos.Count; blocos.Add(l.Take(5).ToList());
    for (int i = 0; i < blocos[linha].Count; i++) { var b = blocos[linha][i]; int k = i; b.T = Texto(alt < 120 ? 23 : 28, FontWeights.SemiBold); b.T.Text = b.Nome; b.T.TextTrimming = TextTrimming.CharacterEllipsis; b.T.HorizontalAlignment = HorizontalAlignment.Center; var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 16, 0) }; if (b.Ico != null) s.Children.Add(new Image { Source = b.Ico, Width = 84, Height = 84, Margin = new Thickness(0, 0, 0, 16) }); s.Children.Add(b.T);
      b.B = new Border { Width = W, Height = alt, CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2), Child = s }; Por(b.B, X0 + i * (W + V), y); telaApps.Children.Add(b.B); b.B.MouseLeftButtonUp += (o, e) => { e.Handled = true; bl = linha; bc = k; MarcarApps(); b.F(); }; } y += alt + 40;
  }
  void MarcarApps() { for (int i = 0; i < blocos.Count; i++) for (int k = 0; k < blocos[i].Count; k++) { bool s = i == bl && k == bc; var b = blocos[i][k]; b.B.Background = new SolidColorBrush(s ? Color.FromRgb(44, 44, 50) : Color.FromArgb(200, 24, 24, 28)); b.B.BorderBrush = s ? Brushes.White : Brushes.Transparent; b.T.Foreground = new SolidColorBrush(s ? Colors.White : Color.FromRgb(200, 201, 208)); } }
  void NosApps(Tecla t) {
    if (t == Tecla.Voltar || t == Tecla.R1) { Som(330, 45); SairApps(); return; } if (t == Tecla.Triangulo) { if (Web.Navegador() != null) Pesquisar(); return; } if (blocos.Count == 0) return;
    if (t == Tecla.Ok) { Som(660, 70); blocos[bl][bc].F(); return; } int l0 = bl, c0 = bc; if (t == Tecla.Esq) bc = Math.Max(0, bc - 1); else if (t == Tecla.Dir) bc = Math.Min(blocos[bl].Count - 1, bc + 1); else if (t == Tecla.Cima) bl = Math.Max(0, bl - 1); else if (t == Tecla.Baixo) bl = Math.Min(blocos.Count - 1, bl + 1); bc = Math.Min(bc, blocos[bl].Count - 1); if (l0 != bl || c0 != bc) { Som(440, 28); MarcarApps(); }
  }

  // ---- Programa encaixado na tela
  class Presa { public IntPtr H; public Janelas.LUGAR Antes; public bool Nossa; }
  Faixa barra, faixaTec; Teclado tec; bool tecAberto; Canvas barraTela; TextBlock barraNome, barraHora; StackPanel barraDicas; readonly List<Presa> presas = new List<Presa>(); IntPtr web, discord, daFrente; bool noDiscord, dentro, cheia, clicando, direito, soltar, voltando, fechou; string exeApp; HashSet<IntPtr> antesApp; DateTime limite, olhar, voltou; Func<IntPtr> achar; double fx, fy, roda; readonly Stopwatch passo = new Stopwatch(); int W0, H0;
  int AltBarra { get { return H0 * 64 / 1080; } }

  void AbrirNavegador() { if (web != IntPtr.Zero && Janelas.IsWindow(web)) { noDiscord = false; exeApp = Janelas.Dono(web); Entrar(web); } else Pesquisar(); }
  void Pesquisar() { AbrirTeclado(""); }
  void AbrirSite(string u) {
    var exe = Web.Navegador(); if (exe == null || u == null) return; exeApp = IOPath.GetFileNameWithoutExtension(exe); var ja = new HashSet<IntPtr>(Janelas.De(exeApp)); antesApp = ja; noDiscord = false;
    Abrindo("Abrindo o navegador", exe, "--app=\"" + u.Replace("\"", "%22") + "\"", () => Janelas.De(exeApp).FirstOrDefault(h => !ja.Contains(h)), 30);
  }
  void AbrirDiscord() {
    exeApp = "Discord"; noDiscord = true; Func<IntPtr> f = () => Janelas.De("Discord").FirstOrDefault(h => !Janelas.Titulo(h).Contains("Updater")); var h0 = f(); antesApp = new HashSet<IntPtr>(Janelas.De("Discord")); if (h0 != IntPtr.Zero) { Entrar(h0); return; }
    Abrindo("Abrindo o Discord", Web.Discord(), "--processStart Discord.exe", f, 60);
  }
  void Abrindo(string s, string exe, string args, Func<IntPtr> f, int seg) {
    Pedido.Mandar(dir, "app", "1"); try { Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false }); } catch (Exception x) { Falhou(x.Message); return; }
    achar = f; limite = DateTime.Now.AddSeconds(seg); if (!dentro) { Painel("abrindoapp", s, null); telaApps.Visibility = Visibility.Collapsed; PeDoPainel(); }
  }
  void Falhou(string s) { achar = null; Pedido.Mandar(dir, "app", "0"); if (dentro) SairDoApp(); Painel("aviso", "Não consegui abrir", s); PeDoPainel(); }
  void Procurar() { var h = achar(); if (h != IntPtr.Zero) { achar = null; var velha = web; Entrar(h); if (!noDiscord && velha != IntPtr.Zero && velha != h) { presas.RemoveAll(x => x.H == velha); Janelas.Fechar(velha); } } else if (DateTime.Now > limite) Falhou("O programa demorou demais para abrir. Tente de novo."); }

  void Entrar(IntPtr h) {
    Pedido.Mandar(dir, "app", "1"); veu.Visibility = Visibility.Collapsed; telaApps.Visibility = Visibility.Collapsed; modo = "app"; W0 = GetSystemMetrics(0); H0 = GetSystemMetrics(1); FecharTeclado(); if (noDiscord) discord = h; else web = h;
    if (!dentro) { dentro = true; soltar = true; clicando = direito = voltando = false; ctl.SoSetas = true; Topmost = false; Rato.EmUso = ctl.EmUso; Rato.Filtro(true); Cursor = System.Windows.Input.Cursors.Arrow; fx = W0 / 2; fy = H0 / 2; Rato.SetCursorPos((int)fx, (int)fy); passo.Restart(); CompositionTarget.Rendering += Andar; }
    if (barra == null) { MontarBarra(); barra = new Faixa(barraTela); } Prender(h); DicasDaBarra(); barra.Em(0, 0, W0, AltBarra); Janelas.SetForegroundWindow(h);
  }
  void Prender(IntPtr h) { if (presas.All(x => x.H != h)) presas.Add(new Presa { H = h, Antes = Janelas.Guardar(h), Nossa = !noDiscord && !antesApp.Contains(h) }); daFrente = h; cheia = false; Janelas.Encaixar(h, W0, H0, AltBarra); }
  // Volta para a tela de aplicativos. O programa continua aberto atras, com o som tocando.
  void SairDoApp() {
    if (!dentro) return; dentro = false; CompositionTarget.Rendering -= Andar; Rato.Filtro(false); if (clicando) Rato.Botao(false); if (direito) Rato.Botao(false, true); clicando = direito = false; ctl.SoSetas = false; FecharTeclado(); if (barra != null) barra.Hide(); foreach (var p in presas) if (Janelas.IsWindow(p.H)) Janelas.SetWindowPos(p.H, new IntPtr(-2), 0, 0, 0, 0, 0x13);
    Pedido.Mandar(dir, "app", "0"); Cursor = System.Windows.Input.Cursors.None; mouseVisto = false; Topmost = true; Frente(); mexeu = DateTime.Now; VerApps();
  }
  // Ao fechar o modo console, cada janela volta para onde estava. Com um jogo abrindo, a pagina que o app abriu fecha para a memoria ser do jogo; o Discord segue aberto.
  void SoltarApps(bool jogo) {
    if (fechou) return; fechou = true; CompositionTarget.Rendering -= Andar; Rato.Filtro(false); if (barra != null) barra.Close(); if (faixaTec != null) faixaTec.Close();
    foreach (var p in presas) if (Janelas.IsWindow(p.H)) { if (p.Nossa && jogo) Janelas.Fechar(p.H); else { Janelas.Devolver(p.H, p.Antes); } } if (presas.Count > 0) Pedido.Mandar(dir, "app", "0");
  }

  void MontarBarra() {
    barraTela = new Canvas { Width = 1920, Height = 64, Background = new SolidColorBrush(Color.FromRgb(11, 11, 13)) }; var m = Abertura.Marca(26); Por(m, 32, 18); barraTela.Children.Add(m); barraNome = Texto(21, FontWeights.SemiBold); barraNome.Width = 640; barraNome.TextTrimming = TextTrimming.CharacterEllipsis; Por(barraNome, 78, 17); barraTela.Children.Add(barraNome);
    var g = new Grid { Width = 1160, Height = 64 }; barraDicas = Lado(); barraDicas.HorizontalAlignment = HorizontalAlignment.Right; barraDicas.VerticalAlignment = VerticalAlignment.Center; barraDicas.Margin = new Thickness(0, 0, 98, 0); g.Children.Add(barraDicas); barraHora = Texto(21, FontWeights.SemiBold); barraHora.HorizontalAlignment = HorizontalAlignment.Right; barraHora.Margin = new Thickness(0, 17, 0, 0); g.Children.Add(barraHora); Por(g, 728, 0); barraTela.Children.Add(g); barraHora.Text = DateTime.Now.ToString("HH:mm");
  }
  void DicasDaBarra() {
    barraDicas.Children.Clear(); Action<Tecla, string> d = (t, s) => { Dica(barraDicas, t, s); ((FrameworkElement)barraDicas.Children[barraDicas.Children.Count - 1]).Margin = new Thickness(0, 0, 20, 0); };
    if (tecAberto) { d(Tecla.Ok, "Digitar"); d(Tecla.Quadrado, "Apagar"); d(Tecla.Triangulo, "Espaço"); d(Tecla.Opcoes, "Enter"); d(Tecla.Voltar, "Fechar teclado"); }
    else if (noDiscord) { d(Tecla.Ok, "Clicar"); d(Tecla.Quadrado, "Teclado"); d(Tecla.Triangulo, "Ir para"); d(Tecla.Opcoes, "Microfone"); d(Tecla.Criar, "Sair"); }
    else { d(Tecla.Ok, "Clicar"); d(Tecla.Voltar, "Voltar"); d(Tecla.Quadrado, "Teclado"); d(Tecla.Triangulo, "Pesquisar"); d(Tecla.Opcoes, "Pausar"); d(Tecla.Criar, "Sair"); }
  }

  void AbrirTeclado(string campo) {
    if (W0 == 0 || !dentro) { W0 = GetSystemMetrics(0); H0 = GetSystemMetrics(1); }
    if (tec == null) { tec = new Teclado(); tec.Digita = Rato.Texto; tec.Apaga = () => Rato.Tecla(8); tec.Entra = () => { if (tec.Campo == null) { Rato.Tecla(13); return; } var u = Web.Endereco(tec.Campo); if (u == null) return; FecharTeclado(); Web.Lembrar(dir, u); AbrirSite(u); }; faixaTec = new Faixa(tec.Tela); }
    tec.Abrir(campo); tecAberto = true; ctl.SoSetas = false; int a = H0 * Teclado.ALT / 1080; faixaTec.Em(0, H0 - a, W0, a); if (barraDicas != null) DicasDaBarra();
  }
  void FecharTeclado() { if (!tecAberto) return; tecAberto = false; ctl.SoSetas = dentro; faixaTec.Hide(); if (barraDicas != null) DicasDaBarra(); }
  void NoTeclado(Tecla t) { if (t == Tecla.Voltar) { FecharTeclado(); return; } if (t == Tecla.Criar) { if (dentro) SairDoApp(); else FecharTeclado(); return; } Som(440, 20); tec.Usar(t); }
  // Teclado de verdade na linha de endereco.
  bool TeclaReal(System.Windows.Input.Key k) { if (!tecAberto || tec.Campo == null || dentro) return false; if (k == System.Windows.Input.Key.Enter) tec.Usar(Tecla.Opcoes); else if (k == System.Windows.Input.Key.Escape) FecharTeclado(); else if (k == System.Windows.Input.Key.Back) tec.Apagar(); else if (k == System.Windows.Input.Key.Space) tec.Escrever(" "); else return false; return true; }

  // Um passo por quadro da tela: ponteiro, rolagem e botoes.
  void Andar(object s, EventArgs e) {
    double dt = Math.Min(0.05, passo.Elapsed.TotalSeconds); if (dt < 0.002) return; passo.Restart(); var agora = DateTime.Now;
    if (agora >= olhar) { olhar = agora.AddMilliseconds(250); if (!Vigiar()) return; }
    var x = ctl.Olhar(); var novas = ctl.Novas(); if (!x.Tem) return; if (x.Mexeu) { mexeu = agora; SetThreadExecutionState(1 | 2); } var fr = Janelas.GetForegroundWindow();
    if (fr != daFrente && fr != Alca0 && !string.Equals(Janelas.Dono(fr), exeApp, StringComparison.OrdinalIgnoreCase)) { if (novas.Contains(Tecla.Criar)) SairDoApp(); return; } // outro programa na frente, como a sobreposicao da Steam: o controle e dele
    double rx = x.Rx, ry = x.Ry; roda -= ry * Math.Abs(ry) * 2600 * dt; if (Math.Abs(roda) >= 30) { int r = (int)roda; roda -= r; Rato.Roda(r); }
    if (tecAberto) { foreach (var t in novas) { NoTeclado(t); if (!dentro) return; } soltar = true; return; }
    double f = Math.Sqrt(x.Lx * x.Lx + x.Ly * x.Ly); if (f > 0) { Rato.PT p; Rato.GetCursorPos(out p); if (Math.Abs(p.x - (int)fx) > 2 || Math.Abs(p.y - (int)fy) > 2) { fx = p.x; fy = p.y; } double v = (120 + 1500 * f * f) * H0 / 1080.0 * (x.L2 ? 0.3 : 1) * dt; fx = Math.Max(0, Math.Min(W0 - 1, fx + x.Lx * v)); fy = Math.Max(0, Math.Min(H0 - 1, fy + x.Ly * v)); Rato.SetCursorPos((int)fx, (int)fy); }
    if (soltar) { if (!x.Ok && !x.Voltar) soltar = false; }
    else {
      if (x.Ok != clicando) { clicando = x.Ok; bool texto = !x.Ok && Rato.EmTexto(); Rato.Botao(x.Ok); if (texto) { AbrirTeclado(null); return; } }
      if (x.R2 != direito) { direito = x.R2; Rato.Botao(x.R2, true); }
      if (x.Voltar && !voltando) { voltando = true; voltou = agora; } else if (voltando && x.Voltar && (agora - voltou).TotalMilliseconds > 700) { voltando = false; soltar = true; FecharPagina(); return; } else if (!x.Voltar && voltando) { voltando = false; if (noDiscord || cheia) Rato.Tecla(0x1B); else Rato.Tecla(0x25, 0x12); }
    }
    foreach (var t in novas) { Atalho(t); if (!dentro || tecAberto) return; }
  }
  void Atalho(Tecla t) {
    if (t == Tecla.Criar) SairDoApp(); else if (t == Tecla.Quadrado) AbrirTeclado(null); else if (t == Tecla.Cima) Rato.Tecla(0x26); else if (t == Tecla.Baixo) Rato.Tecla(0x28); else if (t == Tecla.Esq) Rato.Tecla(0x25); else if (t == Tecla.Dir) Rato.Tecla(0x27);
    else if (noDiscord) { if (t == Tecla.Triangulo) { Rato.Tecla(0x4B, 0x11); AbrirTeclado(null); } else if (t == Tecla.Opcoes) Rato.Tecla(0x4D, 0x11, 0x10); else if (t == Tecla.L1) Rato.Tecla(0x26, 0x12); else if (t == Tecla.R1) Rato.Tecla(0x28, 0x12); }
    else if (t == Tecla.Triangulo) AbrirTeclado(""); else if (t == Tecla.Opcoes) Rato.Tecla(0xB3); else if (t == Tecla.L1) Rato.Tecla(0xBD, 0x11); else if (t == Tecla.R1) Rato.Tecla(0xBB, 0x11);
  }
  // Segurar voltar: fecha a pagina que o app abriu. Janela que ja era da pessoa so volta para o lugar.
  void FecharPagina() { var p = presas.FirstOrDefault(x => x.H == daFrente); if (p == null || noDiscord) { SairDoApp(); return; } presas.Remove(p); if (p.Nossa) Janelas.Fechar(p.H); else Janelas.Devolver(p.H, p.Antes); if (web == p.H) web = IntPtr.Zero; Anterior(); }
  void Anterior() { var a = noDiscord ? null : presas.LastOrDefault(x => x.H != discord && Janelas.IsWindow(x.H)); if (a == null) { SairDoApp(); return; } web = a.H; Prender(a.H); Janelas.SetForegroundWindow(a.H); }
  IntPtr Alca0 { get { return new WindowInteropHelper(this).Handle; } }
  // Quatro vezes por segundo: a janela ainda existe? entrou em tela cheia? abriu outra?
  bool Vigiar() {
    if (achar != null) { Procurar(); return dentro; } if (!Janelas.IsWindow(daFrente)) { presas.RemoveAll(x => x.H == daFrente); if (web == daFrente) web = IntPtr.Zero; Anterior(); return dentro; }
    int w = GetSystemMetrics(0), a = GetSystemMetrics(1); if (w != W0 || a != H0) { W0 = w; H0 = a; if (tecAberto) { int t = H0 * Teclado.ALT / 1080; faixaTec.Em(0, H0 - t, W0, t); } }
    var fr = Janelas.GetForegroundWindow(); if (fr != daFrente && Janelas.Boa(fr) && string.Equals(Janelas.Dono(fr), exeApp, StringComparison.OrdinalIgnoreCase)) { Prender(fr); if (!noDiscord) web = fr; } // link que abriu em outra janela
    cheia = Janelas.Cheia(daFrente, W0, H0); if (cheia) barra.Hide(); else { Janelas.Encaixar(daFrente, W0, H0, AltBarra); barra.Em(0, 0, W0, AltBarra); if (tecAberto) faixaTec.Topmost = true; }
    var n = Janelas.Titulo(daFrente); barraNome.Text = noDiscord ? "Discord" : n; barraHora.Text = DateTime.Now.ToString("HH:mm"); return true;
  }
  public static string[] TestarApps() {
    var o = new List<string>(); Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
    ok("navegador: endereco, site e pesquisa", Web.Endereco("youtube.com") == "https://youtube.com/" && Web.Endereco("http://a.com/x") == "http://a.com/x" && Web.Endereco("gta 6 data") == "https://www.google.com/search?q=gta%206%20data" && Web.Endereco("  ") == null);
    ok("navegador: so internet, nunca arquivo ou comando", Web.Pesquisa(Web.Endereco("file:///c:/x")) && Web.Pesquisa(Web.Endereco("javascript:alert(1)")) && !Web.Endereco("a.com/\" --x").Contains("\""));
    var pt = IOPath.Combine(IOPath.GetTempPath(), "telajogos_apps_" + Guid.NewGuid().ToString("N").Substring(0, 8)); Directory.CreateDirectory(pt); Web.Lembrar(pt, Web.Endereco("youtube.com/abc?x=1")); Web.Lembrar(pt, Web.Endereco("uma pesquisa")); for (int i = 0; i < 6; i++) Web.Lembrar(pt, "https://s" + i + ".com/"); Web.Lembrar(pt, "https://s4.com/"); var rec = Web.Recentes(pt); ok("navegador: lembra 5 sites, sem repetir e sem pesquisas", rec.Count == 5 && rec[0] == "s4.com" && rec[1] == "s5.com" && !rec.Any(x => x.Contains("google"))); Directory.Delete(pt, true);
    var t = new Teclado(); string saiu = ""; t.Digita = s => saiu += s; t.Apaga = () => saiu += "<"; t.Entra = () => saiu += "!"; t.Abrir(null); foreach (var k in new[] { Tecla.Ok, Tecla.L1, Tecla.Dir, Tecla.Ok, Tecla.Ok, Tecla.Triangulo, Tecla.Quadrado, Tecla.Opcoes }) t.Usar(k); ok("teclado: escreve, maiuscula vale para uma letra, apaga e confirma", saiu == "qWw <!");
    t.Abrir(""); t.Usar(Tecla.Ok); t.Usar(Tecla.Triangulo); t.Usar(Tecla.Quadrado); t.Usar(Tecla.Baixo); t.Usar(Tecla.Esq); t.Usar(Tecla.Ok); ok("teclado: linha de endereco", t.Campo == "qç" && saiu == "qWw <!"); t.Abrir(null); for (int i = 0; i < 4; i++) t.Usar(Tecla.Baixo); ok("teclado: desce ate a ultima linha e da a volta", t.Aqui == "abc" && new Func<bool>(() => { t.Usar(Tecla.Baixo); return t.Aqui == "1"; })());
    ok("mouse: barra a Steam so com o controle em uso", Rato.Barrar(true, IntPtr.Zero, true) && !Rato.Barrar(true, IntPtr.Zero, false) && !Rato.Barrar(false, IntPtr.Zero, true) && !Rato.Barrar(true, new IntPtr(0x7E1A), true)); return o.ToArray();
  }
}
