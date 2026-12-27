// Widget de musica da sobreposicao: capa, tempo e botoes, para trocar de musica sem sair do jogo.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

// Spotify fechado: abre recolhido e comeca a tocar de onde a pessoa parou, sem tirar o jogo da frente.
static class SpotifyAtras {
  [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  static volatile bool indo; static DateTime ate; public static bool Indo { get { return indo && DateTime.Now < ate; } }
  // Devolve ao jogo a tela, se o Spotify aparecer por cima.
  public static void Tocar(string exe, string args, IntPtr jogo) {
    if (Indo || exe == null) return; indo = true; ate = DateTime.Now.AddSeconds(25);
    ThreadPool.QueueUserWorkItem(_ => { try {
      if (Janelas.De("Spotify").Count == 0) Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = true, WindowStyle = ProcessWindowStyle.Minimized });
      DateTime mandou = DateTime.MinValue, viu = DateTime.MinValue;
      while (Indo) {
        var l = Janelas.De("Spotify"); var fr = Janelas.GetForegroundWindow(); foreach (var h in l) if (!Janelas.IsIconic(h)) { bool naFrente = h == fr; Janelas.Esconder(h); if (naFrente && Janelas.IsWindow(jogo)) Janelas.SetForegroundWindow(jogo); }
        if (l.Count > 0 && viu == DateTime.MinValue) viu = DateTime.Now; var m = Tocador.Agora; if (m != null && m.App == "Spotify" && m.Toca) { if ((DateTime.Now - viu).TotalSeconds > 4) break; }
        else if (l.Count > 0 && (DateTime.Now - viu).TotalSeconds > 1.2 && (DateTime.Now - mandou).TotalSeconds > 2.5) { mandou = DateTime.Now; PostMessage(l[0], 0x319, l[0], new IntPtr(46 << 16)); Tocador.Mandar("tocar"); } // "tocar", nunca "tocar ou pausar": repetir nao faz mal
        Thread.Sleep(60);
      } } catch (Exception) { } indo = false; Tocador.Vez++; });
  }
}

partial class Inicio {
  partial class MenuJogo {
    class Botao0 { public string Nome, Des, Faz; public bool Aceso, Grande; public Border B; public FrameworkElement I; }
    public readonly Canvas Toca = new Canvas { Width = LTC, Height = ATC }; const double LTC = 560, ATC = 320; Faixa fToca; int tocaCanto = -1, tocaSel = -1; bool tocaPs = true, tocaNada, tocaIndo; ScaleTransform tocaAnda; TextBlock tocaPos; StackPanel tocaPe; List<Botao0> tocaBot = new List<Botao0>();
    string tocaVisto; Musica DaVez { get { var m = Tocador.Agora; if (m != null && m.Toca) tocaVisto = m.App; return Musica.Vale(m, Musica.Spotify() != null, tocaVisto); } }
    bool TemToca { get { return DaVez != null || Musica.Spotify() != null; } }
    List<Botao0> BotoesToca(Musica m) {
      var l = new List<Botao0>(); if (m == null) l.Add(new Botao0 { Nome = "Tocar", Des = "Jogar", Faz = "ligar", Grande = true });
      else {
        if (m.PodeAleatorio) l.Add(new Botao0 { Nome = m.Aleatorio ? "Aleatório: ligado" : "Aleatório: desligado", Des = "Aleatorio", Faz = "aleatorio", Aceso = m.Aleatorio });
        l.Add(new Botao0 { Nome = "Anterior", Des = "Anterior", Faz = "anterior" }); l.Add(new Botao0 { Nome = m.Toca ? "Pausar" : "Tocar", Des = m.Toca ? "Pausa" : "Jogar", Faz = "pausar", Grande = true }); l.Add(new Botao0 { Nome = "Próxima", Des = "Proxima", Faz = "proxima" });
        if (m.PodeRepetir) l.Add(new Botao0 { Nome = m.Repete == 2 ? "Repetir: esta música" : m.Repete == 1 ? "Repetir: a lista" : "Repetir: desligado", Des = "Repetir", Faz = "repetir", Aceso = m.Repete > 0 });
      }
      if (Musica.Spotify() != null) l.Add(new Botao0 { Nome = "Abrir o Spotify", Des = "Spotify", Faz = "abrir" }); return l;
    }
    void MontarToca() {
      var m = DaVez; tocaCanto = Tocador.Vez; tocaPs = ps; tocaNada = m == null; tocaIndo = SpotifyAtras.Indo; Toca.Children.Clear(); tocaAnda = null; tocaPos = null; double topo = m == null ? 84 : 128, alt = topo + 192; Toca.Height = alt; var tom = TomDa(m); var c1 = Escuro(Mescla(tom, Calor.AMBAR, 0.35), 0.34);
      Toca.Children.Add(new Border { Width = LTC, Height = alt, CornerRadius = new CornerRadius(30), Background = new LinearGradientBrush(Color.FromArgb(247, c1.R, c1.G, c1.B), Color.FromArgb(247, 25, 16, 14), 35) });
      var capa = new Border { Width = topo, Height = topo, CornerRadius = new CornerRadius(16), Background = m != null && m.Capa != null ? (Brush)new ImageBrush(m.Capa) { Stretch = Stretch.UniformToFill } : new LinearGradientBrush(Escuro(tom, 1), Escuro(tom, 0.6), 60) }; if (m == null || m.Capa == null) { var d = Desenho(m == null || m.App == "Spotify" ? "Spotify" : "Som", topo * 0.44); Inicio.Pintar(d, Calor.Creme); d.HorizontalAlignment = HorizontalAlignment.Center; d.VerticalAlignment = VerticalAlignment.Center; capa.Child = d; } Por(capa, 24, 24); Toca.Children.Add(capa);
      double x = 24 + topo + 22, w = LTC - x - 26; var t = Texto(m == null ? "Spotify" : m.Titulo, 25, FontWeights.SemiBold, Calor.CREME); t.TextTrimming = TextTrimming.CharacterEllipsis; t.MaxWidth = m == null ? w : w - 44; Por(t, x, m == null ? 32 : 24); Toca.Children.Add(t);
      var a = Texto(m == null ? (tocaIndo ? "Abrindo o Spotify" : "Nada tocando agora") : m.Artista != "" ? m.Artista : m.App, 19, FontWeights.Normal, Calor.CREME); a.Opacity = 0.74; a.TextTrimming = TextTrimming.CharacterEllipsis; a.MaxWidth = w; Por(a, x, m == null ? 68 : 60); Toca.Children.Add(a);
      if (m != null) {
        var pulo = Barrinhas(t, 22); Por(pulo, LTC - 26 - 28, 30); Toca.Children.Add(pulo); Pular(pulo, m.Toca);
        if (m.Fim > 0) { tocaAnda = new ScaleTransform(m.Parte(DateTime.Now), 1); foreach (bool cheia in new[] { false, true }) { var r = new Rectangle { Width = w, Height = 5, RadiusX = 2.5, RadiusY = 2.5, Fill = Branco(cheia ? 0.95 : 0.24) }; if (cheia) r.RenderTransform = tocaAnda; Por(r, x, 112); Toca.Children.Add(r); } tocaPos = Texto(Relogio(m.Parte(DateTime.Now) * m.Fim), 17, FontWeights.Normal, Calor.CREME); tocaPos.Opacity = 0.7; Por(tocaPos, x, 124); Toca.Children.Add(tocaPos); var gf = new Grid { Width = w }; var f = Texto(Relogio(m.Fim), 17, FontWeights.Normal, Calor.CREME); f.Opacity = 0.7; f.HorizontalAlignment = HorizontalAlignment.Right; gf.Children.Add(f); Por(gf, x, 124); Toca.Children.Add(gf); }
      }
      var antes = tocaSel >= 0 && tocaSel < tocaBot.Count ? tocaBot[tocaSel].Faz : null; tocaBot = BotoesToca(m); if (tocaSel >= 0) { int n = tocaBot.FindIndex(b => b.Faz == antes); if (n < 0) n = tocaBot.FindIndex(b => b.Grande); tocaSel = Math.Max(0, n); }
      double lw = tocaBot.Sum(b => b.Grande ? 76.0 : 58) + 20 * (tocaBot.Count - 1), cx = (LTC - lw) / 2, meio = topo + 24 + 24 + 38;
      for (int i = 0; i < tocaBot.Count; i++) {
        var b = tocaBot[i]; int q = i; double tam = b.Grande ? 76 : 58; b.I = Desenho(b.Des, b.Grande ? 34 : 27); b.I.HorizontalAlignment = HorizontalAlignment.Center; b.I.VerticalAlignment = VerticalAlignment.Center; var gi = new Grid(); gi.Children.Add(b.I); if (b.Aceso) gi.Children.Add(new Ellipse { Width = 6, Height = 6, Fill = new SolidColorBrush(Calor.AMBAR), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 5) }); if (b.Faz == "repetir" && m.Repete == 2) { var um = Texto("1", 14, FontWeights.Bold, Calor.AMBAR); um.HorizontalAlignment = HorizontalAlignment.Right; um.Margin = new Thickness(0, 6, 9, 0); gi.Children.Add(um); }
        b.B = new Border { Width = tam, Height = tam, CornerRadius = new CornerRadius(tam / 2), Child = gi, RenderTransformOrigin = new Point(0.5, 0.5) }; b.B.MouseLeftButtonUp += (o, e) => { e.Handled = true; if (!ctl.EmUso()) FazToca(q); }; Por(b.B, cx, meio - tam / 2); Toca.Children.Add(b.B); cx += tam + 20;
      }
      var fio = new Rectangle { Width = LTC - 48, Height = 1, Fill = Branco(0.1) }; Por(fio, 24, alt - 58); Toca.Children.Add(fio); tocaPe = Lado(); Por(tocaPe, 24, alt - 46); Toca.Children.Add(tocaPe); PintarToca();
    }
    void PintarToca() {
      for (int i = 0; i < tocaBot.Count; i++) { var b = tocaBot[i]; bool s = i == tocaSel, claro = s || tocaSel < 0 && b.Grande; b.B.Background = claro ? ACESO : Branco(b.Aceso ? 0.2 : 0.1); Inicio.Pintar(b.I, claro ? Brushes.Black : Calor.Creme); b.B.RenderTransform = new ScaleTransform(s ? 1.1 : 1, s ? 1.1 : 1); b.B.Effect = s ? new System.Windows.Media.Effects.DropShadowEffect { Color = Calor.AMBAR, BlurRadius = 24, ShadowDepth = 0, Opacity = 0.45 } : null; }
      tocaPe.Children.Clear(); if (tocaSel >= 0) { Atalho0(tocaPe, tocaBot[tocaSel].Nome, () => FazToca(tocaSel), Tecla.Ok); Atalho0(tocaPe, "Voltar", () => LargarToca(), Tecla.Voltar); return; }
      var m = DaVez; Atalho0(tocaPe, m != null && m.Toca ? "Pausar" : "Tocar", () => FazToca(tocaBot.FindIndex(b => b.Grande)), Tecla.Quadrado); if (m != null) Atalho0(tocaPe, "Trocar", () => Tocador.Mandar("proxima"), Tecla.L1, Tecla.R1); if (Musica.Spotify() != null) Atalho0(tocaPe, "Spotify", () => Programa("spotify"), Tecla.Triangulo);
    }
    void FazToca(int i) { if (i < 0 || i >= tocaBot.Count) return; Toque.Tocar("escolher"); var f = tocaBot[i].Faz; if (f == "abrir") { tocaSel = -1; Programa("spotify"); } else if (f == "ligar") { if (!teste) SpotifyAtras.Tocar(Musica.Spotify(), EscalaSpotify(Musica.Spotify()), jogo); MontarToca(); } else Tocador.Mandar(f); }
    void EntrarToca() { Toque.Tocar("mover"); tocaSel = Math.Max(0, tocaBot.FindIndex(b => b.Grande)); Apagar(true); PintarToca(); }
    void LargarToca() { if (tocaSel < 0) return; tocaSel = -1; Apagar(false); PintarToca(); }
    // Enquanto a escolha esta na musica, a barra e a lista ficam mais apagadas: so um lugar aceso por vez.
    void Apagar(bool v) { Baixo.Opacity = Meio.Opacity = v ? 0.5 : 1; }
    void Atalho0(StackPanel g, string s, Action f, params Tecla[] ts) { var p = Lado(); p.Background = Brushes.Transparent; p.Margin = new Thickness(0, 0, 26, 0); foreach (var t in ts) { var b = Desenhar(t, ps); b.LayoutTransform = new ScaleTransform(0.72, 0.72); p.Children.Add(b); } var x = Texto(s, 18, FontWeights.Normal, Color.FromRgb(243, 229, 211)); x.VerticalAlignment = VerticalAlignment.Center; p.Children.Add(x); p.MouseLeftButtonUp += (o, e) => { e.Handled = true; if (!ctl.EmUso()) f(); }; g.Children.Add(p); }
    // Direcional: para cima entra no widget, esquerda e direita andam nos botoes, para baixo volta para a barra.
    bool NoToca(Tecla t) {
      if (tocaSel < 0) { bool entra = TemToca && !TocaTapada() && (sub == null ? t == Tecla.Dir && Vizinho(t) < 0 : t == Tecla.Dir && !sub.StartsWith("pers_") && lin < linhas.Count && linhas[lin].Lado == null); if (entra) EntrarToca(); return entra; }
      if (t == Tecla.Esq || t == Tecla.Dir) { int n = Math.Max(0, Math.Min(tocaBot.Count - 1, tocaSel + (t == Tecla.Dir ? 1 : -1))); if (n == tocaSel) { if (t == Tecla.Esq) LargarToca(); return true; } Toque.Tocar("mover"); tocaSel = n; PintarToca(); return true; }
      if (t == Tecla.Ok) { FazToca(tocaSel); return true; } if (t == Tecla.Baixo || t == Tecla.Voltar) { NomeSom(); LargarToca(); return true; } if (t == Tecla.PS) { LargarToca(); return false; } return t == Tecla.Cima;
    }
    // Os botoes que o menu nao usa ficam com a musica, em qualquer lista, menos ao mudar a ordem da barra.
    bool NaMusica(Tecla t) {
      if (sub != null && sub.StartsWith("pers_") || !TemToca) return false; bool tem = DaVez != null; string o = t == Tecla.Quadrado ? "pausar" : t == Tecla.R1 ? "proxima" : t == Tecla.L1 ? "anterior" : null;
      if (o != null && tem) { Toque.Tocar("mover"); Tocador.Mandar(o); return true; } if (o == "pausar") { FazToca(tocaBot.FindIndex(b => b.Faz == "ligar")); return true; } if (t == Tecla.Triangulo && Musica.Spotify() != null) { Toque.Tocar("escolher"); Programa("spotify"); return true; } return o != null || t == Tecla.Triangulo;
    }
    // Em tela mais quadrada a lista e a musica nao cabem lado a lado: a musica sai e volta depois.
    bool TocaTapada() { return Tapa(sub != null, GetSystemMetrics(0), GetSystemMetrics(1)); } static bool Tapa(bool lista, double w, double a) { return (lista ? XL + LM : XC + LC) + 12 > w * 1080 / a - XC - LTC; }
    void LugarToca(int w, int a) { if (fToca == null) return; if (!TemToca || TocaTapada()) { if (tocaSel >= 0) LargarToca(); fToca.Hide(); return; } double k = a / 1080.0; fToca.Em((int)(w - (XC + LTC) * k), (int)((FIM_Y - Toca.Height) * k), (int)(LTC * k), (int)(Toca.Height * k)); }
    void PassoToca() { if (tocaCanto != Tocador.Vez || tocaPs != ps || tocaNada != (DaVez == null) || tocaIndo != SpotifyAtras.Indo) { MontarToca(); LugarToca(GetSystemMetrics(0), GetSystemMetrics(1)); return; } var m = DaVez; if (m == null || tocaAnda == null || tique % 6 != 0) return; double p = m.Parte(DateTime.Now); tocaAnda.ScaleX = p; var s = Relogio(p * m.Fim); if (tocaPos.Text != s) tocaPos.Text = s; }
  }
}
