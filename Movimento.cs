// Movimento do modo console: entrada em cascata, foco, toque, zoom ao abrir o jogo e a vitrine de quando ninguem mexe.
// Se a pessoa desligou as animacoes no Windows, tudo aparece direto no lugar.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

partial class Inicio {
  static readonly bool Calmo = !SystemParameters.ClientAreaAnimation;
  // Sai de um valor e chega em outro depois de esperar a vez, sem piscar antes.
  static void Entra(IAnimatable e, DependencyProperty p, double de, double ate, int espera, int ms) {
    if (Calmo) { Anima(e, p, ate, 0); return; } var k = new DoubleAnimationUsingKeyFrames(); k.KeyFrames.Add(new DiscreteDoubleKeyFrame(de, TimeSpan.Zero)); if (espera > 0) k.KeyFrames.Add(new DiscreteDoubleKeyFrame(de, TimeSpan.FromMilliseconds(espera))); k.KeyFrames.Add(new EasingDoubleKeyFrame(ate, TimeSpan.FromMilliseconds(espera + ms), freia)); e.BeginAnimation(p, k);
  }
  class Jeito { public readonly ScaleTransform E = new ScaleTransform(1, 1); public readonly TranslateTransform T = new TranslateTransform(); public bool Foco; }
  static Jeito De(FrameworkElement b) { var j = b.Tag as Jeito; if (j != null) return j; j = new Jeito(); var g = new TransformGroup(); g.Children.Add(j.E); g.Children.Add(j.T); b.RenderTransformOrigin = new Point(0.5, 0.5); b.RenderTransform = g; b.Tag = j; return j; }
  static void Escala(ScaleTransform s, double v, int ms) { Anima(s, ScaleTransform.ScaleXProperty, v, ms); Anima(s, ScaleTransform.ScaleYProperty, v, ms); }
  static void Focar(FrameworkElement b, bool sim) { var j = De(b); if (j.Foco == sim) return; j.Foco = sim; Panel.SetZIndex(b, sim ? 1 : 0); Escala(j.E, sim ? 1.05 : 1, 220); }
  static void Tocar(FrameworkElement b) { if (Calmo) return; var j = De(b); double v = j.Foco ? 1.05 : 1; Entra(j.E, ScaleTransform.ScaleXProperty, v * 0.93, v, 0, 260); Entra(j.E, ScaleTransform.ScaleYProperty, v * 0.93, v, 0, 260); }

  // Capas e atalhos sobem um depois do outro quando a tela aparece.
  void Cascata() {
    if (Calmo) return; int ini = Math.Max(0, Math.Min(sel, capas.Count - 1) - 5); for (int i = ini; i < Math.Min(capas.Count, ini + 15); i++) { int v = (i - ini) * 38; Entra(capas[i].T, TranslateTransform.YProperty, 70, 0, v, 520); Entra(capas[i].G, OpacityProperty, 0, i == sel ? 1 : 0.75, v, 420); }
    for (int i = 0; i < atalhos.Count; i++) { var b = atalhos[i].B; Entra(De(b).T, TranslateTransform.YProperty, 46, 0, 260 + i * 42, 480); Entra(b, OpacityProperty, 0, 1, 260 + i * 42, 380); } Entra(moldura, OpacityProperty, 0, andar == 1 ? 1 : 0, 430, 300);
  }
  // Chegou no fim da fila: ela da um tranquinho e volta.
  double rolagemAlvo; void Limite(int lado) { if (Calmo) return; double v = rolagemAlvo; var k = new DoubleAnimationUsingKeyFrames(); k.KeyFrames.Add(new EasingDoubleKeyFrame(v - lado * 20, TimeSpan.FromMilliseconds(80), freia)); k.KeyFrames.Add(new EasingDoubleKeyFrame(v, TimeSpan.FromMilliseconds(380), freia)); rolagem.BeginAnimation(TranslateTransform.XProperty, k); Toque.Tocar("limite"); }
  // A moldura do jogo escolhido respira devagar.
  void Respirar() { var b = new SolidColorBrush(Colors.White); moldura.BorderBrush = b; if (!Calmo) b.BeginAnimation(Brush.OpacityProperty, new DoubleAnimation(1, 0.5, TimeSpan.FromMilliseconds(1500)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } }); }
  ScaleTransform zoomAgora; // o da arte que esta na tela
  void Mergulhar(bool sim) { if (zoomAgora != null && !Calmo) Escala(zoomAgora, sim ? 1.16 : 1.03, sim ? 2600 : 700); }
  int linhaNova = -1; void Linha(FrameworkElement b) { if (linhaNova < 0 || Calmo) return; int v = 40 + linhaNova++ * 34; Entra(De(b).T, TranslateTransform.YProperty, 18, 0, v, 340); Entra(b, OpacityProperty, 0, 1, v, 260); }
  // Aplicativos e capturas chegam pelo lado em que a aba esta.
  // Mais largo que a tela: ao deslizar, a tela de tras nao aparece na beirada.
  static System.Windows.Shapes.Rectangle FundoLargo() { var r = new System.Windows.Shapes.Rectangle { Width = 2160, Height = 1080, Fill = new SolidColorBrush(Color.FromRgb(11, 11, 14)) }; Canvas.SetLeft(r, -120); return r; }
  readonly TranslateTransform vem = new TranslateTransform(); void Chegar(int aba, int antes) { telaApps.RenderTransform = vem; Entra(vem, TranslateTransform.XProperty, aba >= antes ? 90 : -90, 0, 0, 420); }

  // ---- Vitrine: parado 5 minutos, passa devagar pela arte dos jogos. A logo muda de lugar e tudo fica escuro, para nao marcar a TV.
  Canvas vitrine; Image vitA, vitB; StackPanel vitTexto; Image vitLogo; TextBlock vitHora; bool vitUsaA; int vitVez, vitJogo; DateTime vitTroca, vitDesde; const int TROCA = 14;
  static readonly double[][] cantos = { new[] { 110.0, 760 }, new[] { 1290.0, 120 }, new[] { 120.0, 130 }, new[] { 1270.0, 780 } };
  void Dormir() {
    if (saindo != null) { raiz.Children.Remove(saindo); saindo = null; } dormindo = true; vitDesde = DateTime.Now; var com = fichas.Where(x => x.Fundo != null).ToList(); if (com.Count == 0 || Calmo) { Anima(descanso, OpacityProperty, 0.88, 1500); return; }
    vitrine = new Canvas { Width = 1920, Height = 1080, Background = Brushes.Black, ClipToBounds = true, Opacity = 0, IsHitTestVisible = false }; vitA = Arte(); vitB = Arte(); vitrine.Children.Add(vitA); vitrine.Children.Add(vitB); vitLogo = new Image { Width = 480, Height = 150, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left }; vitHora = Texto(44, FontWeights.SemiBold); vitHora.Margin = new Thickness(0, 18, 0, 0); vitTexto = new StackPanel { Opacity = 0, Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, BlurRadius = 24, ShadowDepth = 0, Opacity = 0.75 } }; vitTexto.Children.Add(vitLogo); vitTexto.Children.Add(vitHora); vitrine.Children.Add(vitTexto);
    raiz.Children.Insert(raiz.Children.IndexOf(descanso), vitrine); vitJogo = com.IndexOf(fichas[sel]); vitTroca = DateTime.MinValue; Anima(vitrine, OpacityProperty, 1, 1800); Vitrine();
  }
  void Vitrine() {
    if (vitrine == null) return; var agora = DateTime.Now; vitHora.Text = agora.ToString("HH:mm"); if ((agora - vitDesde).TotalMinutes > 30) { Anima(descanso, OpacityProperty, 0.94, 3000); Tirar(3200); return; } if ((agora - vitTroca).TotalSeconds < TROCA) return; vitTroca = agora;
    var com = fichas.Where(x => x.Fundo != null).ToList(); vitJogo = (vitJogo + 1) % com.Count; var f = com[vitJogo]; int vez = ++vitVez; var dona = vitrine; var a = Melhor(f);
    ThreadPool.QueueUserWorkItem(_ => { BitmapImage b = null; try { b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 1920; b.UriSource = new Uri(a); b.EndInit(); b.Freeze(); } catch (Exception) { b = null; } var l = Logo(f.Logo); Dispatcher.BeginInvoke((Action)(() => { if (dona == vitrine && vez == vitVez && b != null) Passar(b, l, vez); })); });
  }
  void Passar(BitmapSource b, BitmapSource l, int vez) {
    var nova = vitUsaA ? vitB : vitA; var velha = vitUsaA ? vitA : vitB; vitUsaA = !vitUsaA; nova.Source = b; Encaixar(nova); var z = new ScaleTransform(1.02, 1.02, nova.Width / 2, nova.Height / 2); var t = new TranslateTransform(); var g = new TransformGroup(); g.Children.Add(z); g.Children.Add(t); nova.RenderTransform = g; Panel.SetZIndex(nova, 1); Panel.SetZIndex(velha, 0); Panel.SetZIndex(vitTexto, 2);
    foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) z.BeginAnimation(p, new DoubleAnimation(1.03, 1.11, TimeSpan.FromSeconds(TROCA + 3))); t.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(vez % 2 == 0 ? 22 : -22, vez % 2 == 0 ? -22 : 22, TimeSpan.FromSeconds(TROCA + 3))); Anima(nova, OpacityProperty, 0.6, 2200); Anima(velha, OpacityProperty, 0, 2200);
    vitLogo.Source = l; vitLogo.Visibility = l == null ? Visibility.Collapsed : Visibility.Visible; var c = cantos[vez % cantos.Length]; Por(vitTexto, c[0], c[1]); Entra(vitTexto, OpacityProperty, 0, 0.85, 500, 1600);
  }
  // Se ela ja estava saindo devagar quando a pessoa mexeu, sai depressa: nunca duas telas misturadas.
  Canvas saindo; void Tirar(int ms) { var v = vitrine ?? saindo; if (v == null) return; vitrine = null; saindo = v; vitVez++; var some = new DoubleAnimation(0, TimeSpan.FromMilliseconds(ms)); some.Completed += (s, e) => { raiz.Children.Remove(v); if (saindo == v) saindo = null; }; v.BeginAnimation(OpacityProperty, some); }
}
