// Standby que continua baixando: a tela apaga, o PC segue ligado e quieto e, quando os downloads acabam, ele suspende sozinho.
// Suspenso de verdade o PC desliga a internet, e nenhum programa consegue baixar; por isso ele so dorme no fim.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

// Decide quando acabou. Serve para qualquer loja ou torrent, porque olha a internet; a Steam tambem diz o que falta.
class Vigilia {
  public const int MINIMO = 120 * 1024, QUIETO = 4, PARADO = 15; // bytes por segundo, minutos sem baixar, minutos se a Steam diz que falta mas nada anda
  DateTime movimento, antes; long bytes = -1; public long Total; public bool Baixou;
  public Vigilia(DateTime t) { movimento = antes = t; }
  public bool Acabou(long recebidos, bool falta, DateTime t) {
    double seg = (t - antes).TotalSeconds; if (bytes >= 0 && recebidos >= bytes && seg > 0) { long d = recebidos - bytes; if (d / seg >= MINIMO) { movimento = t; Total += d; Baixou = true; } } bytes = recebidos; antes = t; return (t - movimento).TotalMinutes >= (falta ? PARADO : QUIETO);
  }
}

class Standby {
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct MOTIVO { public int versao, flags; [MarshalAs(UnmanagedType.LPWStr)] public string texto; }
  [StructLayout(LayoutKind.Sequential)] struct ULTIMA { public int tam; public uint quando; }
  [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr PowerCreateRequest(ref MOTIVO m);
  [DllImport("kernel32.dll")] static extern bool PowerSetRequest(IntPtr h, int tipo);
  [DllImport("kernel32.dll")] static extern bool PowerClearRequest(IntPtr h, int tipo);
  [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
  [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref ULTIMA u);
  [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] static extern void mouse_event(uint f, int x, int y, uint d, UIntPtr e);

  readonly Action<string> log; readonly Action dormir; IntPtr pedido, janela; Vigilia v; DateTime comecou, medir; uint toque; bool apagou; public bool Ativo { get { return v != null; } }
  public Standby(Action<string> l, Action d) { log = l; dormir = d; }
  static uint Toque() { var u = new ULTIMA { tam = 8 }; return GetLastInputInfo(ref u) ? u.quando : 0; }
  // Vale a placa de rede que mais recebeu, para nao contar duas vezes a mesma coisa.
  public static long Recebidos() { long m = 0; try { foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) if (n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback) m = Math.Max(m, n.GetIPv4Statistics().BytesReceived); } catch (NetworkInformationException) { } return m; }
  public static bool Falta(string acf) { Func<string, long> n = k => { long x; return long.TryParse(Regex.Match(acf, "\"" + k + "\"\\s+\"(\\d+)\"").Groups[1].Value, out x) ? x : 0; }; return n("BytesToDownload") > 0 && n("BytesDownloaded") < n("BytesToDownload") || n("BytesToStage") > 0 && n("BytesStaged") < n("BytesToStage"); }
  static bool FaltaNaSteam() { foreach (var ap in Programa.Bibliotecas()) try { foreach (var f in Directory.GetFiles(ap, "appmanifest_*.acf")) if (Falta(File.ReadAllText(f))) return true; } catch (IOException) { } catch (UnauthorizedAccessException) { } return false; }

  public void Comecar(IntPtr h) {
    if (Ativo) return; janela = h; var m = new MOTIVO { flags = 1, texto = "TelaJogos: baixando jogos" }; pedido = PowerCreateRequest(ref m); if (pedido != IntPtr.Zero && pedido != new IntPtr(-1)) { PowerSetRequest(pedido, 1); }
    comecou = medir = DateTime.Now; v = new Vigilia(comecou); apagou = false; bool falta = FaltaNaSteam(); if (falta && Process.GetProcessesByName("steam").Length == 0) try { Process.Start(Path.Combine(Programa.PastaSteam(), "steam.exe"), "-silent"); } catch (Exception x) { log("Standby: a Steam nao abriu: " + x.Message); } // sem ela aberta, nada continua
    log("Standby: a tela apaga, os downloads continuam" + (falta ? " (a Steam tem jogo para terminar)" : ""));
  }
  public void Parar(string porque) {
    if (!Ativo) return; long mb = v.Total >> 20; v = null; if (pedido != IntPtr.Zero && pedido != new IntPtr(-1)) { PowerClearRequest(pedido, 1); CloseHandle(pedido); } pedido = IntPtr.Zero; log("Standby: " + porque + ", " + mb + " MB baixados");
  }
  // Chamado a cada meio segundo. usou = a pessoa mexeu no controle.
  public void Passo(bool usou, bool jogo) {
    if (!Ativo) return; var t = DateTime.Now; double seg = (t - comecou).TotalSeconds;
    if (jogo) { Parar("um jogo abriu"); return; } if (seg < 3) { toque = Toque(); return; } // tempo de soltar o botao
    if (!apagou) { apagou = true; PostMessage(janela, 0x112, new IntPtr(0xF170), new IntPtr(2)); toque = Toque(); return; }
    if (seg > 5 && (usou || Toque() != toque)) { mouse_event(1, 1, 0, 0, UIntPtr.Zero); mouse_event(1, -1, 0, 0, UIntPtr.Zero); Parar("a pessoa voltou"); return; } if (seg <= 5) toque = Toque();
    if (t < medir) return; medir = t.AddSeconds(10); if (!v.Acabou(Recebidos(), FaltaNaSteam(), t)) return; Parar(v.Baixou ? "downloads terminados, suspendendo" : "nada para baixar, suspendendo"); dormir();
  }
  public static IEnumerable<string> Testar() {
    Func<string, bool, string> ok = (n, x) => (x ? "PASSOU  " : "FALHOU  ") + n; var t = new DateTime(2026, 1, 1); long b = 1000; var v = new Vigilia(t); bool cedo = false; int m = 0; for (; m < 60; m++) { b += 60L * 5 * 1024 * 1024; cedo |= v.Acabou(b, true, t.AddMinutes(m)); }
    int fim = 0; for (int k = 1; k < 30 && fim == 0; k++) if (v.Acabou(b += 60 * 2000, false, t.AddMinutes(59 + k))) fim = k; yield return ok("standby: espera baixar tudo e dorme " + Vigilia.QUIETO + " min depois", !cedo && fim == Vigilia.QUIETO && v.Baixou);
    v = new Vigilia(t); fim = 0; for (int k = 0; k < 30 && fim == 0; k++) if (v.Acabou(5, true, t.AddMinutes(k))) fim = k; yield return ok("standby: download travado nao deixa o PC ligado a noite toda", fim == Vigilia.PARADO && !v.Baixou);
    yield return ok("standby: sabe o que falta na Steam", Falta("\"BytesToDownload\" \"200\" \"BytesDownloaded\" \"84\"") && Falta("\"BytesToDownload\" \"200\" \"BytesDownloaded\" \"200\" \"BytesToStage\" \"9\" \"BytesStaged\" \"3\"") && !Falta("\"StateFlags\" \"4\" \"BytesToDownload\" \"200\" \"BytesDownloaded\" \"200\"") && !Falta("\"StateFlags\" \"4\"")); yield return ok("standby: le a internet do PC", Recebidos() > 0); yield return "falta baixar na Steam agora: " + FaltaNaSteam();
  }
}
