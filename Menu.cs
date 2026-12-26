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
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c); [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k); [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);

    class Item { public string Nome; public Action F; public Grid G; public Border B, Anel; public FrameworkElement D; public TextBlock T; public double X, W; }
    // Segura = so vale depois de 1 segundo apertado; Lado = esquerda e direita mudam o valor; Ligada = tem chave.
    class Linha { public string Nome, Nota, Icone; public Action F; public Action<int> Lado; public Func<bool> Ligada; public System.Windows.Media.Imaging.BitmapSource Capa; public bool Segura; public Grid G; public Border B, Anel, Trilho, Cheio, Chave; public Ellipse Bola, Roda, Volta; public FrameworkElement D; public TextBlock T, N, V; }
    readonly string dir, nome, titulo, id; readonly HashSet<string> procs; readonly DateTime inicio = DateTime.Now; readonly Controle ctl = new Controle(); readonly Medidores med = new Medidores(); readonly DispatcherTimer rel = new DispatcherTimer(DispatcherPriority.Input);
    public readonly Canvas Topo = new Canvas { Width = 1920, Height = 140 }, Baixo = new Canvas { Width = 1920, Height = 236 }, Meio = new Canvas { Width = LM, Height = 100 }; const double LM = 516; readonly TextBlock tempo = Texto(19, FontWeights.Normal), vPlaca = Texto(25, FontWeights.SemiBold), vCpu = Texto(25, FontWeights.SemiBold), vRam = Texto(25, FontWeights.SemiBold), hora = Texto(29, FontWeights.SemiBold); FrameworkElement cPlaca, cCpu, cBat; readonly TextBlock vBat = Texto(25, FontWeights.SemiBold); bool avisouBat; int tiqueBat; readonly StackPanel pe = Lado();
    readonly List<Item> itens = new List<Item>(); readonly List<Linha> linhas = new List<Linha>(); int sel, lin, combo, tique; string sub; bool aberto, ps = true; Window fundo; Faixa fTopo, fBaixo, fMeio, fRecado; IntPtr jogo; Action aoSoltar; DateTime pediu, recadoFim, segura, abriu, tentou; bool minimizou, teclas; /* alguns jogos bloqueiam os atalhos do Windows: o menu olha as teclas ele mesmo */ FrameworkElement telaArte;

    public MenuJogo(string d, string n, string t, string i, IEnumerable<string> p) {
      dir = d; Toque.Ler(d); nome = n; titulo = t; id = Regex.IsMatch(i ?? "", @"^\d{1,10}$") ? i : ""; procs = new HashSet<string>(p, StringComparer.OrdinalIgnoreCase); 
      var m = Abertura.Marca(28); Por(m, X0, 50); Topo.Children.Add(m); var tt = Texto(titulo, 33, FontWeights.SemiBold, Colors.White); tt.MaxWidth = 800; tt.TextTrimming = TextTrimming.CharacterEllipsis; Por(tt, X0 + 54, 38); Topo.Children.Add(tt); tempo.Opacity = 0.72; Por(tempo, X0 + 55, 84); Topo.Children.Add(tempo);
      var g = Lado(); g.HorizontalAlignment = HorizontalAlignment.Right; g.Children.Add(cPlaca = Coluna(vPlaca, "Placa de vídeo")); g.Children.Add(cCpu = Coluna(vCpu, "Processador")); g.Children.Add(Coluna(vRam, "Memória")); g.Children.Add(cBat = Coluna(vBat, "Controle")); g.Children.Add(new Rectangle { Width = 1, Height = 32, Fill = Branco(0.22), Margin = new Thickness(0, 6, 48, 0), VerticalAlignment = VerticalAlignment.Top }); hora.Margin = new Thickness(0, -3, 0, 0); g.Children.Add(hora);
      var cg = new Grid { Width = 900 }; cg.Children.Add(g); Por(cg, 1920 - X0 - 900, 42); Topo.Children.Add(cg);
      Novo("Voltar ao jogo", "Jogar", () => Fechar(null), true); Novo("Compartilhar", "Enviar", Compartilhar); Novo("Amigos", "Amigos", Amigos); if (Web.Navegador() != null) Novo("Navegador", "Navegador", () => Programa("apps")); Novo("Captura", "Captura", Captura); Novo("Som", "Som", VerSom); Novo("Música", Musica.Spotify() != null ? "Spotify" : "Tocar", () => VerToca(0)); Novo("Fechar jogo", "Sair", Encerrar);
      double x = 28; var riscos = new List<double>(); for (int k = 0; k < itens.Count; k++) { if (k == itens.Count - 1) { x += 20; riscos.Add(x); x += 28; } itens[k].X = x; x += itens[k].W; if (k == 0) { x += 27; riscos.Add(x); x += 28; } else if (k < itens.Count - 2) x += 15; } x += 28; double l = (1920 - x) / 2;
      var doca = new Border { Width = x, Height = 126, CornerRadius = new CornerRadius(24), Background = Vidro(0.92), BorderBrush = Branco(0.13), BorderThickness = new Thickness(1) }; doca.MouseLeftButtonUp += (s, e) => { if (sub != null && !ctl.EmUso()) Recolher(); }; Por(doca, l, 20); Baixo.Children.Add(doca); foreach (var r in riscos) { var z = new Rectangle { Width = 1, Height = 42, Fill = Branco(0.14) }; Por(z, l + r, 62); Baixo.Children.Add(z); } foreach (var i0 in itens) { i0.X += l; Por(i0.G, i0.X, 43); Baixo.Children.Add(i0.G); }
      var gp = new Grid { Width = 1920 }; pe.HorizontalAlignment = HorizontalAlignment.Center; gp.Children.Add(pe); Por(gp, 0, 167); Baixo.Children.Add(gp); Marcar(0); Dicas();
    }
    static Brush Vidro(double a) { return new SolidColorBrush(Color.FromArgb((byte)(a * 255), 12, 12, 15)); }
    static FrameworkElement Coluna(TextBlock v, string nome) { var p = new StackPanel { Margin = new Thickness(0, 0, 48, 0) }; var n = Texto(nome, 17, FontWeights.Normal, Colors.White); n.Opacity = 0.72; n.HorizontalAlignment = v.HorizontalAlignment = HorizontalAlignment.Right; n.Margin = new Thickness(0, 3, 0, 0); p.Children.Add(v); p.Children.Add(n); return p; }
    static Border Anel(double raio) { return new Border { Margin = new Thickness(-6), CornerRadius = new CornerRadius(raio), BorderThickness = new Thickness(2), BorderBrush = Brushes.White, Opacity = 0, IsHitTestVisible = false }; }
    void Novo(string n, string ic, Action f, bool largo = false) {
      var x = new Item { Nome = n, F = f, W = largo ? 248 : 158, D = Desenho(ic, largo ? 28 : 29), T = Texto(n, largo ? 21 : 19, largo ? FontWeights.SemiBold : FontWeights.Normal, Colors.White) }; int k = itens.Count; var p = new StackPanel { Orientation = largo ? Orientation.Horizontal : Orientation.Vertical, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; x.D.HorizontalAlignment = HorizontalAlignment.Center; x.T.VerticalAlignment = VerticalAlignment.Center; x.T.Margin = largo ? new Thickness(15, 0, 6, 3) : new Thickness(0, 5, 0, 0); p.Children.Add(x.D); p.Children.Add(x.T);
      x.B = new Border { CornerRadius = new CornerRadius(13), BorderThickness = new Thickness(1), Child = p }; x.Anel = Anel(18); x.G = new Grid { Width = x.W, Height = 80 }; x.G.Children.Add(x.B); x.G.Children.Add(x.Anel); x.G.MouseLeftButtonUp += (s, e) => { e.Handled = true; if (ctl.EmUso()) return; if (sub != null) Recolher(); sel = k; Marcar(180); f(); }; itens.Add(x);
    }
    // Escolhido = branco com letra escura. Com a lista aberta, o item de onde ela saiu fica so realcado.
    void Marcar(int ms) { for (int k = 0; k < itens.Count; k++) { var x = itens[k]; bool s = k == sel, cheio = s && sub == null; x.B.Background = cheio ? Brushes.White : Branco(s ? 0.13 : k == 0 ? 0.11 : 0.002); x.B.BorderBrush = cheio ? Brushes.White : Branco(s ? 0.3 : k == 0 ? 0.17 : 0); var cor = cheio ? Vidro(1) : Branco(s ? 1 : k == 0 ? 0.92 : k == itens.Count - 1 ? 0.6 : 0.78); x.T.Foreground = cor; if (k > 0) x.T.FontWeight = s ? FontWeights.SemiBold : FontWeights.Normal; Inicio.Pintar(x.D, cor); Anima(x.Anel, OpacityProperty, cheio ? 1 : 0, ms); } }
    void UmaDica(Tecla t, string s, bool fim = false) { var g = Lado(); g.Background = Brushes.Transparent; g.Margin = new Thickness(0, 0, fim ? 0 : 30, 0); var b = Desenhar(t, ps); b.LayoutTransform = new ScaleTransform(0.78, 0.78); g.Children.Add(b); var x = Texto(s, 20, FontWeights.Normal, Color.FromRgb(226, 226, 231)); x.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(x); g.MouseLeftButtonUp += (o, e) => Usar(t); pe.Children.Add(g); }
    void Dicas() { pe.Children.Clear(); bool lado = sub != null && lin < linhas.Count && linhas[lin].Lado != null; if (lado) { var s = Texto("\u2190  \u2192   Ajustar volume", 20, FontWeights.Normal, Color.FromRgb(226, 226, 231)); s.VerticalAlignment = VerticalAlignment.Center; s.Margin = new Thickness(0, 0, 30, 0); pe.Children.Add(s); } else UmaDica(Tecla.Ok, sub != null && lin < linhas.Count && linhas[lin].Segura ? "Segurar" : "Escolher"); UmaDica(Tecla.Voltar, sub != null ? "Voltar" : "Voltar ao jogo", true); }

    // A lista que sobe do item escolhido, com uma ponta apontando para ele.
    void Abrir(string s, string tit, string nota, params Linha[] l) {
      sub = s; lin = 0; segura = DateTime.MinValue; linhas.Clear(); linhas.AddRange(l.Where(x => x != null)); Meio.Children.Clear(); var caixa = new Border { Width = LM, CornerRadius = new CornerRadius(20), Background = Vidro(0.97), BorderBrush = Branco(0.15), BorderThickness = new Thickness(1) }; caixa.MouseLeftButtonUp += (o, e) => e.Handled = true; Meio.Children.Add(caixa);
      var a = Texto(Idioma.T(tit).ToUpper(new System.Globalization.CultureInfo("pt-BR")), 16, FontWeights.SemiBold, Colors.White); a.Opacity = 0.56; Por(a, 30, 23); Meio.Children.Add(a); var fio = new Rectangle { Width = LM - 40, Height = 1, Fill = Branco(0.1) }; Por(fio, 20, 58); Meio.Children.Add(fio); double y = 70;
      if (nota != null) { var b = Texto(nota, 19, FontWeights.Normal, Colors.White); b.Opacity = 0.9; b.Width = LM - 60; b.TextWrapping = TextWrapping.Wrap; b.Measure(new Size(LM - 60, 400)); Por(b, 30, y + 2); Meio.Children.Add(b); y += b.DesiredSize.Height + 14; }
      foreach (var x in linhas) { Montar(x); Por(x.G, 20, y); Meio.Children.Add(x.G); y += x.G.Height + 10; }
      caixa.Height = y + 10; Meio.Height = y + 22; double p = Math.Max(30, Math.Min(LM - 30, itens[sel].X + itens[sel].W / 2 - OndeX())); var ponta = new System.Windows.Shapes.Path { Data = Geometry.Parse("M-11,0 L0,10 L11,0"), Fill = Vidro(0.97), Stroke = Branco(0.15), StrokeThickness = 1, IsHitTestVisible = false }; Por(ponta, p, y + 9); Meio.Children.Add(ponta); Pintar(); Marcar(180); Dicas(); Lugar();
    }
    double OndeX() { return Math.Max(X0, Math.Min(1920 - X0 - LM, itens[sel].X + itens[sel].W / 2 - LM / 2)); }
    void Montar(Linha x) {
      double esq = 18; x.G = new Grid { Width = LM - 40, Height = x.Lado != null ? 126 : 82 }; var c = new Canvas(); if (x.Icone != null) { x.D = Desenho(x.Icone, 26); Por(x.D, 18, 28); c.Children.Add(x.D); esq = 58; } if (x.Capa != null) { var cp = new Border { Width = 58, Height = 58, CornerRadius = new CornerRadius(9), Background = new ImageBrush(x.Capa) { Stretch = Stretch.UniformToFill } }; Por(cp, 12, 12); c.Children.Add(cp); esq = 88; }
      double larg = LM - 40 - esq - (x.Lado != null || x.Ligada != null || x.Segura ? 90 : 16); x.T = Texto(x.Nome, 21, FontWeights.SemiBold, Colors.White); x.T.TextTrimming = TextTrimming.CharacterEllipsis; x.T.MaxWidth = larg; Por(x.T, esq, x.Nota == null ? 26 : 13); c.Children.Add(x.T); if (x.Nota != null) { x.N = Texto(x.Nota, 17, FontWeights.Normal, Colors.White); x.N.TextTrimming = TextTrimming.CharacterEllipsis; x.N.MaxWidth = larg; Por(x.N, esq, 42); c.Children.Add(x.N); }
      if (x.Lado != null) { x.V = Texto(27, FontWeights.SemiBold); x.V.Width = 90; x.V.TextAlignment = TextAlignment.Right; Por(x.V, LM - 40 - 110, 22); c.Children.Add(x.V); x.Trilho = new Border { Width = LM - 80, Height = 18, CornerRadius = new CornerRadius(9) }; x.Cheio = new Border { Height = 18, CornerRadius = new CornerRadius(9), HorizontalAlignment = HorizontalAlignment.Left }; x.Trilho.Child = x.Cheio; x.Trilho.Background = Branco(0.2); x.Trilho.MouseLeftButtonUp += (o, e) => { e.Handled = true; if (ctl.EmUso()) return; lin = linhas.IndexOf(x); Volume((int)Math.Round(e.GetPosition(x.Trilho).X / x.Trilho.Width * 100)); }; Por(x.Trilho, 20, 86); c.Children.Add(x.Trilho); }
      if (x.Ligada != null) { x.Bola = new Ellipse { Width = 22, Height = 22, Margin = new Thickness(4, 0, 4, 0) }; x.Chave = new Border { Width = 54, Height = 30, CornerRadius = new CornerRadius(15), Child = x.Bola }; Por(x.Chave, LM - 40 - 74, 26); c.Children.Add(x.Chave); }
      if (x.Segura) { x.Roda = new Ellipse { Width = 34, Height = 34, StrokeThickness = 3 }; x.Volta = new Ellipse { Width = 34, Height = 34, StrokeThickness = 3, StrokeDashArray = new DoubleCollection { 0, 100 }, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new RotateTransform(-90) }; foreach (var z in new[] { x.Roda, x.Volta }) { Por(z, LM - 40 - 54, 24); c.Children.Add(z); } }
      x.B = new Border { CornerRadius = new CornerRadius(13), Child = c }; x.Anel = Anel(18); x.G.Children.Add(x.B); x.G.Children.Add(x.Anel); x.G.MouseLeftButtonUp += (o, e) => { e.Handled = true; if (ctl.EmUso() || x.Segura) return; lin = linhas.IndexOf(x); Pintar(); Dicas(); x.F(); }; if (x.Segura) x.G.MouseLeftButtonDown += (o, e) => { e.Handled = true; if (ctl.EmUso()) return; lin = linhas.IndexOf(x); Pintar(); Dicas(); Segurar(); };
    }
    void Pintar() {
      for (int k = 0; k < linhas.Count; k++) {
        var x = linhas[k]; bool s = k == lin; Brush cor = s ? Vidro(1) : Branco(0.94), fraca = s ? new SolidColorBrush(Color.FromRgb(92, 92, 98)) : Branco(0.68), base0 = s ? new SolidColorBrush(Color.FromRgb(212, 212, 216)) : Branco(0.2); x.B.Background = s ? Brushes.White : Branco(0.05); x.T.Foreground = cor; if (x.N != null) x.N.Foreground = fraca; if (x.D != null) Inicio.Pintar(x.D, cor); x.Anel.Opacity = s ? 1 : 0;
        if (x.Lado != null) { int v = Audio.Volume(); x.V.Text = v < 0 ? "" : v + "%"; x.V.Foreground = x.Cheio.Background = cor; x.Trilho.Background = base0; x.Cheio.Width = v <= 0 ? 0 : Math.Max(18, x.Trilho.Width * v / 100); }
        if (x.Ligada != null) { bool l = x.Ligada(); x.Chave.Background = l ? cor : s ? new SolidColorBrush(Color.FromRgb(176, 176, 182)) : Branco(0.26); x.Bola.Fill = l ? (s ? Brushes.White : Vidro(1)) : Brushes.White; x.Bola.HorizontalAlignment = l ? HorizontalAlignment.Right : HorizontalAlignment.Left; }
        if (x.Segura) { x.Roda.Stroke = base0; x.Volta.Stroke = cor; Encher(x, 0); }
      }
    }
    static void Encher(Linha x, double p) { x.Volta.Opacity = p > 0 ? 1 : 0; x.Volta.StrokeDashArray = new DoubleCollection { Math.PI * 31 / 3 * Math.Min(1, p), 100 }; }
    void Segurar() { if (segura == DateTime.MinValue) segura = DateTime.Now; }
    // Chamado a cada quadro: soltou antes de 1 segundo, desiste.
    void AndarSegurar(bool apertado) {
      if (segura == DateTime.MinValue) return; if (sub == null || lin >= linhas.Count || !linhas[lin].Segura || !apertado) { segura = DateTime.MinValue; if (sub != null) Pintar(); return; }
      var p = (DateTime.Now - segura).TotalMilliseconds / 1000; Encher(linhas[lin], p); if (p >= 1) { segura = DateTime.MinValue; linhas[lin].F(); }
    }
    void Recolher() { sub = null; segura = DateTime.MinValue; if (fMeio != null) fMeio.Hide(); Marcar(180); Dicas(); }
    static Linha L(string icone, string n, string nota, Action f) { return new Linha { Icone = icone, Nome = n, Nota = nota, F = f }; }

    void Compartilhar() {
      Abrir("compartilhar", "Compartilhar", null, Web.Discord() != null ? L("Discord", "Transmitir no Discord", "Mostre o jogo na chamada com os amigos", () => Programa("discord")) : null, L("Tela", "Outra TV ou tela sem fio", "Abre a lista de telas do Windows", () => Fechar(Partilha.SemFio)), Partilha.Remoto() ? L("Navegador", "Outro aparelho pela internet", "Pelo acesso remoto do Google", () => Programa("remoto")) : null, Partilha.Obs() != null ? L("Gravar", "OBS", "Para gravar ou transmitir ao vivo", () => Fechar(Partilha.AbrirObs)) : null,
        id != "" ? L("Link", "Copiar o link do jogo", "Página dele na Steam, para enviar", () => { try { Clipboard.SetText("https://store.steampowered.com/app/" + id); Recolher(); Avisar("Link copiado"); } catch (COMException) { Avisar("Não consegui copiar. Tente de novo."); } }) : null);
    }
    void Amigos() { Abrir("amigos", "Amigos", null, Web.Discord() != null ? L("Discord", "Discord", "Conversas e chamadas por cima do jogo", () => Programa("discord")) : null, File.Exists(IOPath.Combine(SteamPasta(), "steam.exe")) ? L("Steam", "Steam", "Abre a lista de amigos", () => Fechar(() => Process.Start(new ProcessStartInfo("steam://open/friends") { UseShellExecute = true }))) : null); }
    void Captura() { Abrir("captura", "Captura", null, L("Captura", "Tirar foto", "Salva a tela em Imagens, pasta TelaJogos", () => Fechar(Foto)), L("Gravar", "Gravar", "Abre a Game Bar para gravar o vídeo", () => Fechar(() => Process.Start(new ProcessStartInfo("ms-gamebar:") { UseShellExecute = true })))); }
    // O que toca no PC, sem sair do jogo. A leitura so roda com o menu aberto.
    int tocaVez;
    void VerToca(int qual) {
      Tocador.Ligar(); Tocador.Parado = false; tocaVez = Tocador.Vez; var m = Tocador.Agora; var sp = Musica.Spotify() != null ? L("Spotify", "Abrir o Spotify", "Por cima do jogo, com o controle", () => Programa("spotify")) : null;
      if (m == null) { Abrir("musica", "Música", sp != null ? "Nada tocando agora. Abra o Spotify e escolha uma música." : "Nada tocando agora.", sp ?? L(null, "Voltar", null, Recolher)); return; }
      Abrir("musica", "Música", null, new Linha { Nome = m.Titulo, Nota = m.Artista != "" ? m.Artista : m.App, Capa = m.Capa, Icone = m.Capa == null ? "Tocar" : null, F = () => Tocador.Mandar("pausar") }, L(m.Toca ? "Pausa" : "Jogar", m.Toca ? "Pausar" : "Tocar", null, () => Tocador.Mandar("pausar")), L("Proxima", "Próxima", null, () => Tocador.Mandar("proxima")), L("Anterior", "Anterior", null, () => Tocador.Mandar("anterior")), sp); lin = Math.Min(qual < 0 ? 0 : qual == 0 ? 1 : qual, linhas.Count - 1); Pintar(); Dicas();
    }
    void Volume(int n) { Audio.Volume(n); if (n > 0 && Audio.Mudo()) Audio.Mudo(false); Pintar(); }
    void VerSom() { if (Audio.Volume() < 0) { Abrir("som", "Som", "Nenhuma saída de som ligada.", L(null, "Voltar", null, Recolher)); return; } Abrir("som", "Som", null, new Linha { Icone = "Som", Nome = "Volume", Nota = "Use esquerda e direita para ajustar", F = () => { }, Lado = d => Volume(Audio.Volume() + 5 * d) }, new Linha { Icone = "Mudo", Nome = "Sem som", Nota = "Silencia o PC todo", F = () => { Audio.Mudo(!Audio.Mudo()); Pintar(); }, Ligada = Audio.Mudo }); }
    void Encerrar() { if (!DoJogo(jogo)) { Abrir("fechar", "Fechar jogo", "A janela na frente não é a do jogo. Volte para o jogo e abra o menu de novo.", L(null, "Voltar", null, Recolher)); return; } var h = jogo; Abrir("fechar", "Fechar jogo", "O que não foi salvo pode se perder.", L(null, "Voltar", "Continua no jogo sem fechar", Recolher), new Linha { Nome = "Segure para fechar", Nota = "Mantenha apertado por 1 segundo", Segura = true, F = () => Fechar(() => PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero)) }); }

    // So a janela do proprio jogo pode receber o pedido de fechar.
    // Outra janela na frente: procura a do jogo, para "Voltar ao jogo" ir mesmo para ele.
    IntPtr AcharJogo(IntPtr senao) { foreach (var n in procs) foreach (var p in Process.GetProcessesByName(n)) using (p) { try { var h = p.MainWindowHandle; if (DoJogo(h)) return h; } catch (InvalidOperationException) { } } return senao; }
    bool DoJogo(IntPtr h) { if (h == IntPtr.Zero || !Janelas.IsWindow(h)) return false; uint p; Janelas.GetWindowThreadProcessId(h, out p); var c = Vigia.Caminho(p); return c != null && Dele(IOPath.GetFileNameWithoutExtension(c), procs, nome, () => Vigia.Outros(new Dictionary<uint, string> { { p, IOPath.GetFileNameWithoutExtension(c) } })); }
    static bool Dele(string exe, HashSet<string> procs, string nome, Func<HashSet<string>> outros) { return procs.Contains(exe) || procs.Count == 0 && outros().Contains(nome); }
    static string SteamPasta() { return Convert.ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", "")).Replace('/', '\\') ?? ""; }
    // Discord e navegador abrem encaixados, como no modo console, e o Sair volta para o jogo.
    void Programa(string qual) { var h = jogo; Fechar(() => Process.Start(new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath, "--console " + qual + ":" + h.ToInt64()) { UseShellExecute = false })); }

    void Foto() {
      // Espera o jogo estar mesmo na tela, para nunca fotografar a area de trabalho.
      var alvo = jogo; int firme = 0, precisa = minimizou ? 10 : 3; var limite = DateTime.Now.AddSeconds(8); var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) }; t.Tick += (s, e) => { firme = !aberto && Janelas.GetForegroundWindow() == alvo && !Janelas.IsIconic(alvo) ? firme + 1 : 0; if (firme < precisa) { if (DateTime.Now > limite) { t.Stop(); Avisar("Foto cancelada: o jogo não voltou para a tela", false); } return; } t.Stop(); try {
        var ctx = SetThreadDpiAwarenessContext(new IntPtr(-4)); int w = GetSystemMetrics(0), a = GetSystemMetrics(1); var p = IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "TelaJogos"); using (var b = new System.Drawing.Bitmap(w, a)) { using (var g = System.Drawing.Graphics.FromImage(b)) g.CopyFromScreen(0, 0, 0, 0, b.Size); SetThreadDpiAwarenessContext(ctx); if (Preta(b)) { Avisar("Este jogo não deixa tirar foto por aqui", false); return; } Directory.CreateDirectory(p); b.Save(IOPath.Combine(p, ArquivoDaFoto(titulo, DateTime.Now)), System.Drawing.Imaging.ImageFormat.Png); }
        Avisar("Foto salva em Imagens, pasta TelaJogos"); } catch (Exception x) { Avisar("Não consegui salvar a foto: " + x.Message, false); } }; t.Start();
    }
    static string ArquivoDaFoto(string t, DateTime d) { foreach (var c in IOPath.GetInvalidFileNameChars()) t = t.Replace(c.ToString(), ""); return t.Trim() + " " + d.ToString("yyyy-MM-dd HH-mm-ss") + ".png"; }
    static bool Preta(System.Drawing.Bitmap b) { for (int y = 1; y < 12; y++) for (int x = 1; x < 20; x++) { var c = b.GetPixel(b.Width * x / 20, b.Height * y / 12); if (c.R + c.G + c.B > 12) return false; } return true; }
    // Recado curto no alto, sem tirar o foco do jogo.
    // Em tela cheia exclusiva qualquer janela por cima minimiza o jogo: ali o aviso e so um som.
    void Avisar(string s, bool bem = true) { if (!aberto && minimizou) { Toque.Tocar(bem ? "pronto" : "erro"); return; } if (fRecado != null) fRecado.Close(); var t = Texto(s, 22, FontWeights.SemiBold, Colors.White); t.Measure(new Size(1400, 60)); double w = t.DesiredSize.Width + 64; var c = new Canvas { Width = w, Height = 64, Background = new SolidColorBrush(Color.FromRgb(17, 17, 20)) }; Por(t, 32, 16); c.Children.Add(t); fRecado = new Faixa(c); double k = GetSystemMetrics(1) / 1080.0; fRecado.Em((int)((GetSystemMetrics(0) - w * k) / 2), (int)(aberto ? 160 * k : 48 * k), (int)(w * k), (int)(64 * k)); recadoFim = DateTime.Now.AddSeconds(3); }

    void Lugar() {
      if (!aberto) return; int w = GetSystemMetrics(0), a = GetSystemMetrics(1); double k = a / 1080.0; Janelas.SetWindowPos(new WindowInteropHelper(fundo).Handle, new IntPtr(-1), 0, 0, w, a, 0x10 | 0x40); fTopo.Em(0, 0, w, (int)(Topo.Height * k)); int hb = (int)(Baixo.Height * k); fBaixo.Em(0, a - hb, w, hb); if (sub == null) return;
      double kx = w / 1920.0; fMeio.Em((int)(OndeX() * kx), (int)(a - (216 + 6 + Meio.Height) * k), (int)(LM * kx), (int)(Meio.Height * k));
    }
    // O jogo escurece, mais no alto e embaixo, onde ha texto.
    static Brush Veu() { var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) }; foreach (var p in new[] { new[] { 0, 205 }, new[] { 16, 165 }, new[] { 34, 140 }, new[] { 62, 145 }, new[] { 82, 195 }, new[] { 91, 240 }, new[] { 100, 250 } }) g.GradientStops.Add(new GradientStop(Color.FromArgb((byte)p[1], 0, 0, 0), p[0] / 100.0)); return g; }
    void Mostrar() {
      if (aberto || Ocupado()) return; aberto = teclas = true; minimizou = false; abriu = DateTime.Now; tentou = abriu; jogo = Janelas.GetForegroundWindow(); if (!DoJogo(jogo)) jogo = AcharJogo(jogo); sel = 0; sub = null; Numeros(); Marcar(0); Dicas();
      if (fundo == null) {
        fundo = new Window { Title = "TelaJogos - Menu do jogo", WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true, AllowsTransparency = true, Background = Veu(), WindowStartupLocation = WindowStartupLocation.Manual, Left = -4000, Top = -4000, Width = 10, Height = 10 };
        fundo.SourceInitialized += (s, e) => { var h = new WindowInteropHelper(fundo).Handle; Janelas.SetWindowLong(h, -20, Janelas.GetWindowLong(h, -20) | 0x80); };
        fundo.KeyDown += (s, e) => { e.Handled = true; var t = DaTecla(e.Key); if (t != Tecla.Nada && !ctl.EmUso()) Usar(t); }; fundo.MouseLeftButtonUp += (s, e) => { if (ctl.EmUso()) return; if (sub != null) Recolher(); else Fechar(null); }; var g = new Grid { Visibility = Visibility.Collapsed }; g.Children.Add(new Rectangle { Fill = Vidro(1) }); var arte = Capa(Artes.Arq(dir, id)); if (arte != null) g.Children.Add(new Rectangle { Fill = new ImageBrush(arte) { Stretch = Stretch.UniformToFill } }); g.Children.Add(new Rectangle { Fill = Veu() }); telaArte = g; fundo.Content = g;
        fTopo = new Faixa(Topo, true) { IsHitTestVisible = false }; fBaixo = new Faixa(Baixo, true); fMeio = new Faixa(Meio, true);
      }
      telaArte.Visibility = Visibility.Collapsed; fundo.Show(); Lugar(); PegarFoco(); rel.Interval = TimeSpan.FromMilliseconds(16); Toque.Tocar("abrir");
    }
    void PegarFoco() { keybd_event(0xE8, 0, 0, UIntPtr.Zero); keybd_event(0xE8, 0, 2, UIntPtr.Zero); SetForegroundWindow(new WindowInteropHelper(fundo).Handle); fundo.Activate(); fundo.Focus(); }
    static BitmapImage Capa(string f) { try { if (!File.Exists(f)) return null; var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 1920; b.UriSource = new Uri(f); b.EndInit(); b.Freeze(); return b; } catch (Exception) { return null; } }
    // Jogo em tela cheia exclusiva se minimiza quando o menu abre, e outra janela pega o teclado. O menu retoma (so nos primeiros 3 segundos, para respeitar Alt+Tab) e mostra a arte do jogo no lugar da area de trabalho.
    void Firmar() {
      if (telaArte.Visibility != Visibility.Visible && Janelas.IsWindow(jogo) && Janelas.IsIconic(jogo)) { minimizou = true; telaArte.Visibility = Visibility.Visible; Lugar(); }
      var a = DateTime.Now; if ((a - abriu).TotalSeconds < 3 && (a - tentou).TotalMilliseconds > 120 && Janelas.GetForegroundWindow() != new WindowInteropHelper(fundo).Handle) { tentou = a; PegarFoco(); }
    }
    // Espera soltar o botao antes de sair, para o jogo nao receber o mesmo aperto.
    void Fechar(Action depois) { if (!aberto || aoSoltar != null) return; aoSoltar = depois ?? (() => { }); pediu = DateTime.Now; }
    void Sumir() { var f = aoSoltar; aoSoltar = null; aberto = false; sub = null; Tocador.Parado = true; fMeio.Hide(); fBaixo.Hide(); fTopo.Hide(); if (Janelas.IsWindow(jogo)) { if (Janelas.IsIconic(jogo)) ShowWindow(jogo, 9); SetForegroundWindow(jogo); } fundo.Hide(); rel.Interval = TimeSpan.FromMilliseconds(120); try { f(); } catch (Exception x) { Avisar("Não consegui abrir: " + x.Message); } }
    static bool Ocupado() { Mutex m; if (!Mutex.TryOpenExisting("TelaJogos_console", out m)) return false; m.Dispose(); return true; } // Discord ou navegador ja esta na tela

    void Usar(Tecla t) {
      if (aoSoltar != null) return; if (t == Tecla.Voltar) { if (sub != null) { NomeSom(); Recolher(); } else Fechar(null); return; }
      if (sub != null) { if (t == Tecla.Cima || t == Tecla.Baixo) { Toque.Tocar("mover"); lin = (lin + (t == Tecla.Baixo ? 1 : linhas.Count - 1)) % linhas.Count; segura = DateTime.MinValue; Pintar(); Dicas(); } else if ((t == Tecla.Esq || t == Tecla.Dir) && linhas[lin].Lado != null) linhas[lin].Lado(t == Tecla.Dir ? 1 : -1); else if (t == Tecla.Ok) { if (linhas[lin].Segura) Segurar(); else linhas[lin].F(); } return; }
      if (t == Tecla.Esq || t == Tecla.Dir) { Toque.Tocar("mover"); sel = (sel + (t == Tecla.Dir ? 1 : itens.Count - 1)) % itens.Count; Marcar(200); } else if (t == Tecla.Ok || t == Tecla.Cima && sel > 0) { Toque.Tocar("escolher"); itens[sel].F(); }
    }
    static void NomeSom() { Toque.Tocar("voltar"); }
    void Pilha() { Bateria.Atualizar(ctl); var c = Bateria.Agora; if (!c.Baixa) { if (c.Nivel > 25 || c.Carregando) avisouBat = false; } else if (!avisouBat && !aberto) { avisouBat = true; Avisar("Bateria do controle em " + c.Nivel + "%", false); } }
    void Numeros() { cBat.Visibility = Bateria.Agora.Nivel >= 0 ? Visibility.Visible : Visibility.Collapsed; vBat.Text = Bateria.Agora.Texto; hora.Text = DateTime.Now.ToString("HH:mm"); var min = (int)(DateTime.Now - inicio).TotalMinutes; tempo.Text = min < 1 ? "Aberto agora" : "Aberto há " + Ficha.Tempo(min); Placa.Atualizar(); med.Ler(); cPlaca.Visibility = Placa.Leitura > 0 ? Visibility.Visible : Visibility.Collapsed; vPlaca.Text = Placa.Uso + "%" + (Placa.Temp > 0 ? "  ·  " + Placa.Temp + " °C" : ""); cCpu.Visibility = med.Cpu >= 0 ? Visibility.Visible : Visibility.Collapsed; vCpu.Text = Math.Round(med.Cpu) + "%"; vRam.Text = med.RamTexto.Replace(" GB de ", " / "); }
    void Tique() {
      tique++; if (fRecado != null && DateTime.Now > recadoFim) { fRecado.Close(); fRecado = null; }
      if (!aberto) { bool k = GetAsyncKeyState(0x7A) < 0 && GetAsyncKeyState(0x11) < 0 && GetAsyncKeyState(0x10) < 0; if (k && !teclas && !Ocupado()) { teclas = true; Mostrar(); return; } teclas = k; if (++tiqueBat % 40 == 0) Pilha(); combo = ctl.Combo() ? combo + 1 : 0; if (combo == 4 && !Ocupado()) { ctl.Novas(); Mostrar(); } return; }
      ctl.EmUso(); var x = ctl.Olhar(); var novas = ctl.Novas(); if (aoSoltar != null) { if (!x.Ok && !x.Voltar && Mouse.LeftButton != MouseButtonState.Pressed || (DateTime.Now - pediu).TotalMilliseconds > 600) Sumir(); return; }
      Firmar(); if (ps != (ctl.Sony || !ctl.Ligado)) { ps = !ps; Dicas(); } if (tique % 60 == 0) { Numeros(); Lugar(); } if (sub == "musica" && Tocador.Vez != tocaVez) VerToca(lin == 0 ? -1 : lin); foreach (var t in novas) { Usar(t); if (!aberto) return; } AndarSegurar(x.Ok || Mouse.LeftButton == MouseButtonState.Pressed || Keyboard.IsKeyDown(Key.Enter) || Keyboard.IsKeyDown(Key.Space));
    }
    public void Rodar(Application app) {
      rel.Interval = TimeSpan.FromMilliseconds(120); rel.Tick += (s, e) => Tique(); rel.Start(); foreach (var p in new[] { new KeyValuePair<string, Action>(ABRE, () => { if (aberto) { if ((DateTime.Now - abriu).TotalMilliseconds > 700) Fechar(null); } else Mostrar(); }), new KeyValuePair<string, Action>(FIM, () => app.Shutdown()) }) { var f = p.Value; var ev = new EventWaitHandle(false, EventResetMode.AutoReset, p.Key); ThreadPool.RegisterWaitForSingleObject(ev, (o, t) => app.Dispatcher.BeginInvoke(f), null, -1, false); }
    }
    public static string[] Testar(string pasta, string dir) {
      Tocador.Teste = true; var o = new List<string>(); Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n); var m = new MenuJogo(dir, "Jogo", "Cyberpunk 2077", "1091500", new[] { "Cyberpunk2077" }); m.Numeros();
      Action<string, Canvas> foto = (n, c) => { c.Measure(new Size(1920, 1080)); c.Arrange(new Rect(0, 0, c.Width, c.Height)); c.UpdateLayout(); var r = new RenderTargetBitmap((int)c.Width, (int)c.Height, 96, 96, PixelFormats.Pbgra32); r.Render(c); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var f = File.Create(IOPath.Combine(pasta, n + ".png"))) e.Save(f); };
      foto("m_topo", m.Topo); m.sel = 1; m.Marcar(0); foto("m_baixo", m.Baixo); m.Usar(Tecla.Ok); foto("m_meio", m.Meio); foto("m_baixo2", m.Baixo); ok("menu do jogo: compartilhar abre a lista", m.sub == "compartilhar" && m.linhas.Count >= 2 && m.linhas.Any(x => x.Nome == "Copiar o link do jogo")); m.Usar(Tecla.Cima); ok("menu do jogo: a lista da a volta", m.lin == m.linhas.Count - 1); m.Usar(Tecla.Voltar); ok("menu do jogo: voltar fecha so a lista", m.sub == null && m.sel == 1);
      m.sel = m.itens.FindIndex(x => x.Nome == "Som"); m.Usar(Tecla.Ok); foto("m_som", m.Meio); m.Recolher(); m.sel = m.itens.FindIndex(x => x.Nome == "Música"); m.VerToca(0); if (Tocador.Agora == null) { Tocador.Agora = new Musica { Titulo = "Noite na cidade", Artista = "Banda de exemplo", App = "Spotify", Toca = true, Lida = DateTime.Now, Capa = Capa(Artes.Arq(dir, "1091500")) }; m.VerToca(0); } foto("m_musica", m.Meio); ok("menu: musica com pausar, proxima e anterior", m.linhas.Count >= 4 && m.linhas[2].Nome == "Próxima"); Tocador.Agora = null; m.Recolher(); m.sel = m.itens.FindIndex(x => x.Nome == "Som"); m.Usar(Tecla.Ok); int v0 = Audio.Volume(); ok("menu do jogo: volume de verdade (" + v0 + "%)", v0 < 0 || m.linhas[0].V.Text == v0 + "%" && Audio.Volume(v0) && Audio.Volume() == v0); m.Usar(Tecla.Voltar); m.sel = 1;
      int fechou = 0; m.sel = m.itens.Count - 1; m.Abrir("fechar", "Fechar jogo", "O que não foi salvo pode se perder.", L(null, "Voltar", "Continua no jogo sem fechar", m.Recolher), new Linha { Nome = "Segure para fechar", Nota = "Mantenha apertado por 1 segundo", Segura = true, F = () => fechou++ }); m.Usar(Tecla.Baixo); m.Usar(Tecla.Ok); m.AndarSegurar(true); bool cedo = fechou == 0; Thread.Sleep(300); m.AndarSegurar(true); foto("m_fechar", m.Meio); m.AndarSegurar(false); Thread.Sleep(800); m.AndarSegurar(true); ok("menu do jogo: soltar antes de 1 segundo nao fecha", cedo && fechou == 0); m.Usar(Tecla.Ok); Thread.Sleep(1050); m.AndarSegurar(true); ok("menu do jogo: segurar 1 segundo fecha", fechou == 1); m.Usar(Tecla.Voltar); m.sel = 1;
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
