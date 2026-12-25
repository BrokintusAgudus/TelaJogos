// Turbo: enquanto um jogo esta aberto, os programas de fundo cedem a vez no processador e a tela nao apaga.
// Nao fecha nada, nao mexe em anti-trapaca e devolve tudo ao normal quando o jogo fecha.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;

class Turbo {
  [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint f);
  // So programas conhecidos que costumam pesar. Fora daqui de proposito: conversa por voz (Discord), som (JBL) e gravacao.
  static readonly HashSet<string> fundo = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "msedge", "chrome", "firefox", "opera", "brave", "EpicGamesLauncher", "EpicWebHelper",
    "Battle.net", "RiotClientUx", "RiotClientUxRender", "OneDrive", "Teams", "ms-teams", "Spotify", "claude", "node", "python", "SearchIndexer", "XboxPcApp", "stremio", "stremio-shell-ng", "qbittorrent", "WhatsApp", "Code" };
  // Jogos com anti-trapaca forte: o processo deles nunca e tocado.
  static readonly HashSet<string> intocaveis = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Overwatch", "LeagueOfLegends", "Deadlock", "Helldivers2" };
  readonly Dictionary<int, DateTime> mexidos = new Dictionary<int, DateTime>(); readonly Action<string> log; bool ativo; int passo;
  public int Quantos { get { return mexidos.Count; } }
  public bool Ativo { get { return ativo; } }
  public Turbo(Action<string> l) { log = l; }
  public static bool EhFundo(string nome) { return fundo.Contains(nome); }
  public static bool PodeTocar(string jogo) { return !intocaveis.Contains(jogo); }

  // Chamado a cada segundo, na linha principal (o aviso de tela acesa vale por linha de execucao).
  public void Passo(bool jogando, IEnumerable<Jogo> abertos, Dictionary<uint, string> foto) {
    if (jogando) {
      if (!ativo) { ativo = true; passo = 0; SetThreadExecutionState(0x80000000 | 1 | 2); }
      if (passo++ % 15 == 0) { Baixar(foto); Subir(abertos, foto); if (passo == 1) log("Turbo ligado: " + mexidos.Count + " programas de fundo cederam a vez"); }
    } else if (ativo) Parar();
  }
  public void Parar() {
    if (!ativo) return; ativo = false; SetThreadExecutionState(0x80000000); int n = 0;
    foreach (var m in mexidos) Com(m.Key, p => { if (p.StartTime == m.Value && p.PriorityClass == ProcessPriorityClass.BelowNormal) { p.PriorityClass = ProcessPriorityClass.Normal; n++; } });
    mexidos.Clear(); log("Turbo desligado: " + n + " programas voltaram ao normal");
  }
  void Baixar(Dictionary<uint, string> foto) {
    foreach (var f in foto.Where(x => fundo.Contains(x.Value))) { int pid = (int)f.Key; if (mexidos.ContainsKey(pid)) continue;
      Com(pid, p => { if (p.PriorityClass != ProcessPriorityClass.Normal) return; var i = p.StartTime; p.PriorityClass = ProcessPriorityClass.BelowNormal; mexidos[pid] = i; }); }
  }
  static void Subir(IEnumerable<Jogo> abertos, Dictionary<uint, string> foto) {
    foreach (var g in abertos.Where(x => x.Procs.Length > 0 && PodeTocar(x.Nome))) foreach (var f in foto)
      if (Programa.Aberto(g, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { f.Value })) Com((int)f.Key, p => { if (p.PriorityClass == ProcessPriorityClass.Normal) p.PriorityClass = ProcessPriorityClass.AboveNormal; });
  }
  static void Com(int pid, Action<Process> f) { // o programa pode ter fechado ou ser protegido: nesse caso, deixa quieto
    try { using (var p = Process.GetProcessById(pid)) f(p); } catch (ArgumentException) { } catch (InvalidOperationException) { } catch (Win32Exception) { } catch (NotSupportedException) { }
  }

  // Confere com um programa de mentira (ping), sem mexer nos programas do dono.
  public static string[] Testar() {
    var o = new List<string>(); Action<string, bool> ok = (t, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + t);
    fundo.Clear(); fundo.Add("ping"); var ini = new ProcessStartInfo("ping.exe", "-n 30 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true };
    using (var a = Process.Start(ini)) using (var b = Process.Start(ini)) {
      try {
        b.PriorityClass = ProcessPriorityClass.Idle; var foto = new Dictionary<uint, string> { { (uint)a.Id, "ping" }, { (uint)b.Id, "ping" }, { 4000000, "ping" } }; var t = new Turbo(x => { });
        Func<Process, ProcessPriorityClass> pr = p => { p.Refresh(); return p.PriorityClass; };
        t.Passo(false, new Jogo[0], foto); ok("turbo: sem jogo nao mexe", pr(a) == ProcessPriorityClass.Normal);
        t.Passo(true, new Jogo[0], foto); ok("turbo: com jogo, o fundo cede a vez", pr(a) == ProcessPriorityClass.BelowNormal && t.Quantos == 1);
        ok("turbo: quem ja era baixo fica como estava", pr(b) == ProcessPriorityClass.Idle);
        t.Passo(false, new Jogo[0], foto); ok("turbo: fechou o jogo, tudo volta", pr(a) == ProcessPriorityClass.Normal && pr(b) == ProcessPriorityClass.Idle && !t.Ativo);
        ok("turbo: anti-trapaca nunca e tocado", !PodeTocar("Overwatch") && !PodeTocar("LeagueOfLegends") && !PodeTocar("Deadlock") && !PodeTocar("Helldivers2") && PodeTocar("Cyberpunk2077"));
      } finally { a.Kill(); b.Kill(); }
    }
    return o.ToArray();
  }
}
