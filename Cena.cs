// Enquanto o jogo abre, so existe o palco: a arte do jogo cobre tudo e o launcher, se houver, fica sozinho no meio, com o controle virando mouse.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

static class Cena {
  public static string Arq(string dir) { return Path.Combine(dir, "palco.txt"); }
  public static bool EhDoJogo(string dono, IEnumerable<string> procs) { return dono != null && dono != "" && procs.Any(p => p.EndsWith("*") ? dono.StartsWith(p.TrimEnd('*'), StringComparison.OrdinalIgnoreCase) : string.Equals(dono, p, StringComparison.OrdinalIgnoreCase)); }
  public static bool Cobre(int w, int h, int telaW, int telaH) { return (double)w * h >= 0.6 * telaW * telaH; }
  // A janela grande da Steam nao faz falta para abrir um jogo. Recolhida antes, os avisos dela nascem separados; se ela voltar sozinha, e porque precisa de uma resposta.
  public static bool Sobra(string dono, string titulo) { return string.Equals(dono, "steamwebhelper", StringComparison.OrdinalIgnoreCase) && titulo == "Steam"; }
  public static IEnumerable<string> Testar() {
    Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
    yield return r("palco: separa o jogo do launcher", EhDoJogo("re9", new[] { "re9" }) && EhDoJogo("bg3_dx11", new[] { "bg3*" }) && !EhDoJogo("REDlauncher", new[] { "Cyberpunk2077" }) && !EhDoJogo("", new[] { "a" }));
    yield return r("palco: so sai com o jogo cobrindo a tela", Cobre(2560, 1440, 2560, 1440) && !Cobre(1100, 700, 2560, 1440));
    yield return r("palco: esconde a janela da Steam e mostra os avisos", Sobra("steamwebhelper", "Steam") && !Sobra("steamwebhelper", "Atualizando") && !Sobra("EADesktop", "Steam"));
  }
}

partial class Inicio {
  HashSet<IntPtr> antesLanc = new HashSet<IntPtr>(); IntPtr lancador; bool lancMouse; DateTime cobriu, nasceu; int lancW, lancH; Grid palcoLogo; Canvas palcoTrilho; StackPanel palcoPe;
  static double Desloca(FrameworkElement e) { return ((e.RenderTransform as TransformGroup).Children[1] as TranslateTransform).Y; }
  static void Movel(FrameworkElement e, double ox, double oy) { var g = new TransformGroup(); g.Children.Add(new ScaleTransform(1, 1, ox, oy)); g.Children.Add(new TranslateTransform()); e.RenderTransform = g; }
  void Desliza(FrameworkElement e, double y, double escala) {
    var g = (TransformGroup)e.RenderTransform; Func<double, DoubleAnimation> a = v => new DoubleAnimation(v, TimeSpan.FromMilliseconds(Calmo ? 1 : 520)) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
    g.Children[0].BeginAnimation(ScaleTransform.ScaleXProperty, a(escala)); g.Children[0].BeginAnimation(ScaleTransform.ScaleYProperty, a(escala)); g.Children[1].BeginAnimation(TranslateTransform.YProperty, a(y));
  }
  // Com launcher: a logo sobe e a linha desce, abrindo espaco para ele no meio.
  void Arrumar(bool com) { if (palcoLogo == null) return; if (palcoCancela != null) palcoCancela.Visibility = com ? Visibility.Collapsed : Visibility.Visible; Desliza(palcoLogo, com ? -466 : 0, com ? 0.45 : 1); Desliza(palcoTrilho, com ? 338 : 0, 1); Desliza(recado, com ? 334 : 0, 1); palcoPe.Children.Clear(); if (com && lancMouse) { Dica(palcoPe, Tecla.Ok, "Clicar"); Dica(palcoPe, Tecla.Criar, "Cancelar", true); } else if (com) Dica(palcoPe, Tecla.Voltar, "Cancelar", true); }
  int recolhi; void RecolherSteam() { foreach (var x in Janelas.Soltas()) if (Cena.Sobra(Janelas.Dono(x), Janelas.Titulo(x))) { Janelas.Esconder(x); recolhi++; } }
  void ComecarPalco(Ficha f) { antesLanc = new HashSet<IntPtr>(Janelas.Soltas()); lancador = IntPtr.Zero; cobriu = nasceu = DateTime.MinValue; try { File.WriteAllText(Cena.Arq(dir), f.Fundo ?? ""); } catch (IOException) { } }

  // Duas vezes por segundo, enquanto o jogo abre. Devolve true quando o jogo ja ocupou a tela e o console pode sair.
  bool OlharPalco(bool aberto) {
    int w = GetSystemMetrics(0), a = GetSystemMetrics(1); var agora = DateTime.Now; var js = Janelas.Soltas().Where(x => x != Alca0 && !Janelas.Dono(x).StartsWith("TelaJogos", StringComparison.OrdinalIgnoreCase)).ToList(); var procs = abrindo.G.Procs; IntPtr jogo = IntPtr.Zero; bool cobre = false;
    foreach (var x in js) { int l, h; Janelas.Medida(x, out l, out h); bool c = Cena.Cobre(l, h, w, a); if (procs.Length > 0 ? Cena.EhDoJogo(Janelas.Dono(x), procs) && l >= 640 && h >= 360 : aberto && c && !antesLanc.Contains(x)) { jogo = x; cobre = c; if (c) break; } }
    if (jogo != IntPtr.Zero) {
      LargarLancador(); if (nasceu == DateTime.MinValue) nasceu = agora; if (Janelas.GetForegroundWindow() == Alca0) Janelas.SetForegroundWindow(jogo); if (!cobre) cobriu = DateTime.MinValue; else if (cobriu == DateTime.MinValue) cobriu = agora;
      return cobriu != DateTime.MinValue && (agora - cobriu).TotalMilliseconds > 1200 || (agora - nasceu).TotalSeconds > 8;
    }
    nasceu = cobriu = DateTime.MinValue; if (aberto) { LargarLancador(); return false; }
    if (recolhi == 0) { int r0 = recolhi; RecolherSteam(); if (recolhi != r0) return false; }
    var fr = Janelas.GetForegroundWindow(); var lan = js.FirstOrDefault(x => x == fr); if (lan == IntPtr.Zero) lan = js.FirstOrDefault(x => !antesLanc.Contains(x));
    if (lan == IntPtr.Zero) { LargarLancador(); if (fr != Alca0 && !js.Contains(fr)) Frente(); return false; } // ninguem na tela: o botao Voltar precisa funcionar
    int lw, lh; Janelas.Medida(lan, out lw, out lh); if (lan != lancador || lw != lancW || lh != lancH) { bool novo = lan != lancador; lancador = lan; lancW = lw; lancH = lh; Janelas.NoMeio(lan, w, a); if (novo) PegarLancador(); } return false;
  }
  void PegarLancador() {
    Janelas.SetForegroundWindow(lancador); bool mouse = ctl.Ligado && !Mapa.Protegido(abrindo.G.Titulo, null) && !Mapa.Protegido(abrindo.G.Nome, PastaDe(abrindo));
    if (mouse && !lancMouse) { lancMouse = true; soltar = true; clicando = false; ctl.SoSetas = true; Rato.EmUso = ctl.EmUso; Rato.Filtro(true); W0 = GetSystemMetrics(0); H0 = GetSystemMetrics(1); fx = W0 / 2; fy = H0 / 2; Rato.SetCursorPos((int)fx, (int)fy); passoR = TimeSpan.Zero; vx = vy = vr = 0; Cursor = System.Windows.Input.Cursors.Arrow; CompositionTarget.Rendering += NoLancador; } Arrumar(true);
  }
  void LargarLancador() { bool tinha = lancador != IntPtr.Zero; lancador = IntPtr.Zero; if (lancMouse) { lancMouse = false; CompositionTarget.Rendering -= NoLancador; Rato.Filtro(false); if (clicando) Rato.Botao(false); clicando = false; ctl.SoSetas = false; Cursor = System.Windows.Input.Cursors.None; } if (tinha && palcoLogo != null) Arrumar(false); }
  // O controle vale como mouse so no launcher. Assim que o jogo aparece, para.
  void NoLancador(object s, EventArgs e) {
    var rt = ((RenderingEventArgs)e).RenderingTime; if (rt == passoR) return; double dt = passoR == TimeSpan.Zero ? 1 / 60.0 : Math.Min(0.05, (rt - passoR).TotalSeconds); passoR = rt;
    var x = ctl.Olhar(); var novas = ctl.Novas(); if (!x.Tem || !lancMouse) return; if (x.Mexeu) { mexeu = DateTime.Now; SetThreadExecutionState(1 | 2); }
    if (novas.Contains(Tecla.Criar)) { var l = lancador; LargarLancador(); Janelas.Fechar(l); Frente(); NoPainel(Tecla.Voltar); return; }
    var fr = Janelas.GetForegroundWindow(); if (fr != lancador && fr != Alca0 && Janelas.Dono(fr) != Janelas.Dono(lancador)) return;
    double ry = x.Ry; vr = Embalo(vr, ry * Math.Abs(ry) * 2600, dt, ry == 0 ? 7 : 14); roda -= vr * dt; if (Math.Abs(roda) >= 8) { int r = (int)roda; roda -= r; Rato.Roda(r); }
    double f = Math.Sqrt(x.Lx * x.Lx + x.Ly * x.Ly), v = (120 + 1500 * f * f) * H0 / 1080.0; vx = Embalo(vx, x.Lx * v, dt, 26); vy = Embalo(vy, x.Ly * v, dt, 26);
    if (vx != 0 || vy != 0) { Rato.PT p; Rato.GetCursorPos(out p); if (Math.Abs(p.x - (int)fx) > 2 || Math.Abs(p.y - (int)fy) > 2) { fx = p.x; fy = p.y; } fx = Math.Max(0, Math.Min(W0 - 1, fx + vx * dt)); fy = Math.Max(0, Math.Min(H0 - 1, fy + vy * dt)); Rato.SetCursorPos((int)fx, (int)fy); }
    if (soltar) { if (!x.Ok) soltar = false; } else if (x.Ok != clicando) { clicando = x.Ok; Rato.Botao(clicando); }
  }
}
