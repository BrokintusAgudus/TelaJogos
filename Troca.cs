// Troca da tela ativa (o mesmo que o Win+P faz) e leitura da placa de video.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

static class Troca {
  [StructLayout(LayoutKind.Sequential)] struct LUID { public uint lo; public int hi; }
  [StructLayout(LayoutKind.Sequential)] struct SRC { public LUID ad; public uint id, modo, st; }
  [StructLayout(LayoutKind.Sequential)] struct TGT { public LUID ad; public uint id, modo, tec, rot, esc, hzN, hzD, scan; public int disp; public uint st; }
  [StructLayout(LayoutKind.Sequential)] struct PATH { public SRC s; public TGT t; public uint flags; }
  [StructLayout(LayoutKind.Explicit, Size = 64)] struct MODE { [FieldOffset(0)] public uint tipo; [FieldOffset(4)] public uint id; [FieldOffset(8)] public LUID ad;
    [FieldOffset(16)] public ulong a; [FieldOffset(24)] public ulong b; [FieldOffset(32)] public ulong c; [FieldOffset(40)] public ulong d; [FieldOffset(48)] public ulong e; [FieldOffset(56)] public ulong f; }
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct NOME { public uint tipo, tam; public LUID ad; public uint id; public uint flags, tec; public ushort fab, prod; public uint inst;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string amigavel; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string caminho; }
  [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint f, out uint p, out uint m);
  [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint f, ref uint np, [In, Out] PATH[] p, ref uint nm, [In, Out] MODE[] m, IntPtr z);
  [DllImport("user32.dll")] static extern int SetDisplayConfig(uint np, [In] PATH[] p, uint nm, [In] MODE[] m, uint f);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int DisplayConfigGetDeviceInfo(ref NOME n);
  const uint VALIDAR = 0x40, APLICAR = 0x80, SALVA = 0x10, DADA = 0x20, AJUSTAR = 0x400;

  static bool Ler(uint f, out PATH[] p, out MODE[] m) {
    p = null; m = null;
    for (int t = 0; t < 3; t++) {
      uint a, b; if (GetDisplayConfigBufferSizes(f, out a, out b) != 0) return false;
      p = new PATH[a]; m = new MODE[b];
      int r = QueryDisplayConfig(f, ref a, p, ref b, m, IntPtr.Zero);
      if (r == 0) { Array.Resize(ref p, (int)a); Array.Resize(ref m, (int)b); return true; }
      if (r != 122) return false;
    }
    return false;
  }
  static string Id(PATH p) {
    var n = new NOME { tipo = 2, tam = (uint)Marshal.SizeOf(typeof(NOME)), ad = p.t.ad, id = p.t.id };
    return DisplayConfigGetDeviceInfo(ref n) == 0 ? n.caminho ?? "" : "";
  }
  // Nome que o monitor informa (o mesmo que o Windows da para a saida de som dele).
  public static string Monitor(string tela) {
    PATH[] p; MODE[] m; if (!Ler(2, out p, out m)) return null;
    foreach (var x in p) if (Id(x).Contains("#" + tela + "#")) { var n = new NOME { tipo = 2, tam = (uint)Marshal.SizeOf(typeof(NOME)), ad = x.t.ad, id = x.t.id }; return DisplayConfigGetDeviceInfo(ref n) == 0 ? n.amigavel : null; }
    return null;
  }
  public static HashSet<string> Conectadas() {
    var h = new HashSet<string>(); PATH[] p; MODE[] m;
    if (Ler(1, out p, out m)) foreach (var x in p.Where(x => x.t.disp != 0).GroupBy(x => x.t.id).Select(g => g.First())) {
      var s = Id(x).Split('#'); if (s.Length > 1) h.Add(s[1]);
    }
    return h;
  }

  // Devolve uma acao que desfaz a troca, ou null se nao deu. Com soValidar o Windows so confere, sem mudar nada.
  public static Func<bool> Ir(string tela, bool soValidar) {
    PATH[] antes, todos; MODE[] ma, mt;
    if (!Ler(2, out antes, out ma) || antes.Length == 0 || !Ler(1, out todos, out mt)) return null;
    var c = todos.Where(x => x.t.disp != 0 && Id(x).Contains("#" + tela + "#")).OrderBy(x => x.s.id == antes[0].s.id ? 0 : 1).ToArray();
    if (c.Length == 0) return null;
    var q = c[0]; q.flags = 1; q.s.modo = q.t.modo = 0xffffffff; var um = new[] { q };
    foreach (var f in new[] { SALVA, DADA | AJUSTAR }) {
      if (SetDisplayConfig(1, um, 0, null, f | VALIDAR) != 0) continue;
      if (soValidar || SetDisplayConfig(1, um, 0, null, f | APLICAR) == 0)
        return () => SetDisplayConfig((uint)antes.Length, antes, (uint)ma.Length, ma, DADA | AJUSTAR | (soValidar ? VALIDAR : APLICAR)) == 0;
    }
    return null;
  }
}

static class Placa {
  public static volatile string Texto = "Placa de vídeo: lendo...";
  public static volatile bool Ruim;
  public static volatile int Temp, Uso, Mem, MemTotal, Larg, Leitura; // Leitura sobe a cada leitura boa
  static int lendo, seguidas;
  // Le em segundo plano. Ruim = 3 leituras seguidas com a placa trabalhando em menos de x8.
  public static void Atualizar() {
    if (Interlocked.Exchange(ref lendo, 1) == 1) return;
    ThreadPool.QueueUserWorkItem(_ => {
      try {
        var i = new ProcessStartInfo("nvidia-smi.exe", "--query-gpu=temperature.gpu,utilization.gpu,pcie.link.width.current,memory.used,memory.total --format=csv,noheader,nounits") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
        using (var p = Process.Start(i)) {
          var v = p.StandardOutput.ReadToEnd().Trim().Split(',').Select(x => x.Trim()).ToArray(); p.WaitForExit(5000);
          Func<int, int> num = k => (int)Math.Round(double.Parse(v[k], System.Globalization.CultureInfo.InvariantCulture)); // a temperatura vem com casas decimais
          int uso = num(1), larg = num(2);
          Texto = string.Format("Placa: {0} °C   |   uso {1}%   |   memória {2:0.0} de {3:0.0} GB   |   conexão x{4}{5}", num(0), uso, num(3) / 1024.0, num(4) / 1024.0, larg, larg >= 8 ? " (ok)" : "");
          Temp = num(0); Uso = uso; Mem = num(3); MemTotal = num(4); Larg = larg; Leitura++;
          seguidas = uso >= 30 && larg < 8 ? seguidas + 1 : 0; Ruim = seguidas >= 3;
        }
      } catch (Exception) { Texto = "Placa de vídeo: não consegui ler"; }
      finally { Interlocked.Exchange(ref lendo, 0); }
    });
  }
}
