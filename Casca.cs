// O TelaJogos no lugar da area de trabalho: ao entrar no Windows, ele abre primeiro e cobre a tela; o Explorer sobe escondido atras, porque a Xbox, os avisos e o som precisam dele.
// Seguranca: a cada ligada o Windows volta ao normal sozinho ANTES de tudo, e so e trocado de novo depois que o console abriu bem. Se algo falhar, a proxima ligada e a comum.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

static class Casca {
  const string CHAVE = @"Software\Microsoft\Windows NT\CurrentVersion\Winlogon"; [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowW(string c, string t);
  // Copia no disco do Windows: se o disco do app nao aparecer, ela abre a area de trabalho normal.
  static string Pasta { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "TelaJogos"); } }
  static string Copia { get { return Path.Combine(Pasta, "Partida.exe"); } }
  public static string Comando(string copia, string app) { return "\"" + copia + "\" --partida \"" + app + "\""; }
  public static bool Barra() { return FindWindowW("Shell_TrayWnd", null) != IntPtr.Zero; }
  public static bool Armada(string raiz = "") { using (var k = Registry.CurrentUser.OpenSubKey(raiz + CHAVE)) return k != null && ((k.GetValue("Shell") as string) ?? "").Contains("--partida"); }
  public static void Armar(string app, string raiz = "") {
    if (raiz == "") { Directory.CreateDirectory(Pasta); if (!File.Exists(Copia) || File.GetLastWriteTimeUtc(Copia) != File.GetLastWriteTimeUtc(app)) File.Copy(app, Copia, true); }
    using (var k = Registry.CurrentUser.CreateSubKey(raiz + CHAVE)) { var s = k.GetValue("Shell") as string; if (s != null && !s.Contains("--partida")) throw new InvalidOperationException("outro programa ja cuida da area de trabalho"); k.SetValue("Shell", Comando(Copia, app)); }
  }
  public static void Desarmar(string raiz = "") { if (!Armada(raiz)) return; using (var k = Registry.CurrentUser.CreateSubKey(raiz + CHAVE)) k.DeleteValue("Shell", false); }
  // Roda no lugar do Explorer, por um instante.
  public static int Partida(string app) {
    try { Desarmar(); } catch (Exception) { }
    try { if (File.Exists(app)) using (Process.Start(new ProcessStartInfo(app, "--minimizado --primeiro") { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(app) })) { } } catch (Exception) { }
    System.Threading.Thread.Sleep(250); for (int i = 0; i < 3 && !Barra(); i++) { try { using (Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe")) { UseShellExecute = false })) { } } catch (Exception) { } for (int j = 0; j < 80 && !Barra(); j++) System.Threading.Thread.Sleep(250); }
    return 0;
  }
  public static IEnumerable<string> Testar() {
    const string raiz = @"Software\TelaJogosTesteCasca\"; var o = new List<string>(); Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
    try {
      ok("casca: comeca desligada", !Armada(raiz)); Armar(@"D:\a b\T.exe", raiz); string s; using (var k = Registry.CurrentUser.OpenSubKey(raiz + CHAVE)) s = (string)k.GetValue("Shell"); ok("casca: abre a copia do disco do Windows com o app certo", Armada(raiz) && s.EndsWith("--partida \"D:\\a b\\T.exe\"") && s.Contains("Partida.exe")); Desarmar(raiz); ok("casca: desligar devolve o Windows", !Armada(raiz));
      using (var k = Registry.CurrentUser.CreateSubKey(raiz + CHAVE)) k.SetValue("Shell", "outra.exe"); bool negou = false; try { Armar(@"D:\T.exe", raiz); } catch (InvalidOperationException) { negou = true; } Desarmar(raiz); using (var k = Registry.CurrentUser.OpenSubKey(raiz + CHAVE)) ok("casca: respeita outro programa", negou && (string)k.GetValue("Shell") == "outra.exe");
    } finally { Registry.CurrentUser.DeleteSubKeyTree(@"Software\TelaJogosTesteCasca", false); } return o;
  }
}
