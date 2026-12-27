// Cancelar a abertura: a pessoa clicou sem querer. O console volta na hora, e o jogo que ainda aparecer por causa daquele clique e fechado.
// O que ja estava aberto antes do clique nunca e tocado.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

static class Cancelar {
  public const int ESPERA = 90, PACIENCIA = 8; // segundos: ate quando o jogo ainda pode nascer; quanto tempo ele tem para fechar sozinho
  static bool Dele(KeyValuePair<uint, string> p, Jogo g) { return g.Procs.Length > 0 ? Cena.EhDoJogo(p.Value, g.Procs) : Vigia.DeQuem(Vigia.Caminho(p.Key)) == g.Nome; }
  public static List<uint> Alvos(Dictionary<uint, string> agora, HashSet<uint> antes, Jogo g) { return agora.Where(p => !antes.Contains(p.Key) && Dele(p, g)).Select(p => p.Key).ToList(); }
  public static bool JaEstava(Dictionary<uint, string> foto, Jogo g) { return g.Procs.Length > 0 ? foto.Any(p => Dele(p, g)) : Vigia.Outros(foto).Contains(g.Nome); }

  // Quanto cada jogo costuma levar para abrir, medido neste PC.
  static string Arq(string dir) { return Path.Combine(dir, "aberturas.txt"); }
  public static int Costuma(string dir, string jogo) { try { int s; if (File.Exists(Arq(dir))) foreach (var l in File.ReadAllLines(Arq(dir)).Select(x => x.Split('\t'))) if (l.Length == 2 && l[0] == jogo && int.TryParse(l[1], out s)) return s; } catch (IOException) { } return 0; }
  public static int Media(int antes, int agora) { return antes <= 0 ? agora : (antes * 2 + agora) / 3; }
  public static void Guardar(string dir, string jogo, double seg) {
    if (seg < 3 || seg > 300) return; try { var l = (File.Exists(Arq(dir)) ? File.ReadAllLines(Arq(dir)) : new string[0]).Where(x => !x.StartsWith(jogo + "\t")).ToList(); l.Add(jogo + "\t" + Media(Costuma(dir, jogo), (int)Math.Round(seg))); File.WriteAllLines(Arq(dir), l.ToArray()); } catch (IOException) { } catch (UnauthorizedAccessException) { }
  }
}

partial class Janela {
  Jogo cancelado; bool jaAberto; HashSet<uint> antesDoClique = new HashSet<uint>(); DateTime cancelAte, cancelVisto; Dictionary<uint, DateTime> cancelDesde = new Dictionary<uint, DateTime>();
  void AntesDeAbrir(Jogo g) { cancelado = null; var f = Vigia.Foto(); antesDoClique = new HashSet<uint>(f.Keys); jaAberto = Cancelar.JaEstava(f, g); }
  void CancelarAbertura(string nome) {
    var g = doConsole; doConsole = null; if (g == null || g.Nome != nome) return; pressa = modoAte = DateTime.MinValue; if (jaAberto) { motor.Log("Abertura cancelada: " + g.Titulo + " ja estava aberto, ficou como estava"); return; }
    cancelado = g; cancelAte = DateTime.Now.AddSeconds(Cancelar.ESPERA); cancelVisto = DateTime.MinValue; cancelDesde.Clear(); motor.Log("Abertura cancelada: " + g.Titulo);
  }
  // Uma vez por segundo. Enquanto fecha, o resto do app nem fica sabendo do jogo.
  void PassoCancelar(Dictionary<uint, string> foto, HashSet<Jogo> ab) {
    if (cancelado == null) return; var agora = DateTime.Now; var l = Cancelar.Alvos(foto, antesDoClique, cancelado);
    if (l.Count == 0) { if (cancelVisto != DateTime.MinValue && (agora - cancelVisto).TotalSeconds < 4) ConsoleNaFrente(); if (agora > cancelAte) cancelado = null; return; }
    ab.Remove(cancelado); cancelVisto = agora; var js = Janelas.Todas();
    foreach (var pid in l) {
      DateTime d; bool novo = !cancelDesde.TryGetValue(pid, out d); if (novo) cancelDesde[pid] = d = agora;
      foreach (var h in js) { uint p; GetWindowThreadProcessId(h, out p); if (p == pid && Visivel(h)) Janelas.Fechar(h); }
      if ((agora - d).TotalSeconds < Cancelar.PACIENCIA) continue;
      try { using (var p = Process.GetProcessById((int)pid)) p.Kill(); motor.Log("Jogo cancelado fechado: " + cancelado.Titulo); } catch (ArgumentException) { } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { motor.Log("AVISO: o Windows nao deixou fechar " + cancelado.Titulo); cancelado = null; return; }
    }
    ConsoleNaFrente();
  }
  void ConsoleNaFrente() {
    if (!NoConsole() || Janelas.Dono(Janelas.GetForegroundWindow()).StartsWith("TelaJogos", StringComparison.OrdinalIgnoreCase)) return; IntPtr h; try { console.Refresh(); h = console.MainWindowHandle; } catch (InvalidOperationException) { return; } if (h == IntPtr.Zero) return;
    if (!Mapa.Protegido(cancelado.Titulo, null) && !Mapa.Protegido(cancelado.Nome, null)) { keybd_event(0xE8, 0, 0, UIntPtr.Zero); keybd_event(0xE8, 0, 2, UIntPtr.Zero); } PorNaFrente(h);
  }
}

partial class Inicio {
  System.Windows.Controls.Grid palcoCancela; DateTime cliquei; int costuma;
  // O botao fica no meio da tela de abertura, logo abaixo da linha.
  void BotaoCancelar() {
    var p = Lado(); Dica(p, Tecla.Voltar, "Cancelar", true); var b = new System.Windows.Controls.Border { Background = B(34, 255), CornerRadius = new System.Windows.CornerRadius(30), Padding = new System.Windows.Thickness(24, 12, 28, 12), HorizontalAlignment = System.Windows.HorizontalAlignment.Center, Child = p };
    b.MouseLeftButtonUp += (s, e) => { e.Handled = true; Usar(Tecla.Voltar); }; palcoCancela = new System.Windows.Controls.Grid { Width = 1920 }; palcoCancela.Children.Add(b); Por(palcoCancela, 0, 772); lanc.Children.Add(palcoCancela);
  }
  void CancelarJogo() {
    if (abrindo == null) return; Pedido.Mandar(dir, "cancelar", abrindo.G.Nome); if (lancador != IntPtr.Zero) { var l = lancador; LargarLancador(); if (!Janelas.Dono(l).StartsWith("steam", StringComparison.OrdinalIgnoreCase)) Janelas.Fechar(l); Frente(); } Fechar();
  }
  string Esperando() { return costuma >= 5 ? string.Format(Idioma.T("Costuma abrir em {0} s"), costuma) : "Esperando o jogo abrir"; }
}
