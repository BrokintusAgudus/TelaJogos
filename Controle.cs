// Le o controle direto do Windows (DualSense, DualShock e Xbox), sem instalar nada.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

enum Tecla { Nada, Cima, Baixo, Esq, Dir, Ok, Voltar, Quadrado, Triangulo, L1, R1, Criar, Opcoes }

class Controle {
  [StructLayout(LayoutKind.Sequential)] struct INFO { public int tam, flags, x, y, z, r, u, v, botoes, num, pov, r1, r2; }
  [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct CAPS { public ushort mid, pid;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string nome; public uint xmin, xmax, ymin, ymax, zmin, zmax, nb, pmin, pmax, rmin, rmax, umin, umax, vmin, vmax, caps, maxE, nE, maxB;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string chave; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string vxd; }
  [DllImport("winmm.dll")] static extern int joyGetPosEx(int id, ref INFO i);
  [DllImport("winmm.dll", CharSet = CharSet.Unicode)] static extern int joyGetDevCapsW(IntPtr id, ref CAPS c, int t);

  int id = -1; DateTime procurar; Tecla presa; DateTime repetir; int antes; bool primeira = true;
  public int Espera = 3; public bool Sony = true; public bool Ligado { get { return id >= 0; } }
  public string Nome { get { return id < 0 ? "Nenhum controle" : Sony ? "Controle PlayStation" : "Controle"; } }

  bool Ler(out INFO i) {
    i = new INFO { tam = 52, flags = 255 };
    if (id >= 0) { if (joyGetPosEx(id, ref i) == 0) return true; id = -1; primeira = true; }
    if (DateTime.Now < procurar) return false; procurar = DateTime.Now.AddSeconds(Espera);
    for (int k = 0; k < 16; k++) {
      i = new INFO { tam = 52, flags = 255 }; if (joyGetPosEx(k, ref i) != 0) continue;
      var c = new CAPS(); if (joyGetDevCapsW(new IntPtr(k), ref c, Marshal.SizeOf(typeof(CAPS))) != 0) continue;
      id = k; Sony = c.mid == 0x054C; return true;
    }
    return false;
  }
  // Botoes que acabaram de ser apertados. Direcao segurada repete.
  public List<Tecla> Novas() { INFO i; return Ler(out i) ? Interpretar(i.botoes, i.pov, i.x, i.y, DateTime.Now) : new List<Tecla>(); }
  // Verdade se o controle esta sendo usado agora. A Steam repete o controle como teclado e mouse no Windows; isso evita contar duas vezes.
  DateTime usado;
  public bool EmUso() { INFO i; if (Ler(out i) && Mexido(i.botoes, i.pov, i.x, i.y)) usado = DateTime.Now; return (DateTime.Now - usado).TotalMilliseconds < 300; }
  static bool Mexido(int b, int pov, int x, int y) { return b != 0 || pov >= 0 && pov < 36000 || Math.Max(Math.Abs(x - 32768), Math.Abs(y - 32768)) > 12000; }
  // Create + Options juntos (View + Menu no Xbox).
  public bool Combo() { INFO i; if (!Ler(out i)) return false; int m = Sony ? 0x300 : 0xC0; return (i.botoes & m) == m; }

  // Controle como mouse: alavancas de -1 a 1, com folga no meio, e botoes segurados.
  public struct Agora { public bool Tem, Mexeu, Ok, Voltar, L2, R2; public double Lx, Ly, Rx, Ry; }
  public bool SoSetas; // a alavanca esquerda move o ponteiro, entao so as setas contam como direcao
  public Agora Olhar() { INFO i; return Ler(out i) ? Traduzir(Sony, i.botoes, i.pov, i.x, i.y, i.z, i.r, i.u) : new Agora(); }
  public static Agora Traduzir(bool sony, int b, int pov, int x, int y, int z, int r, int u) {
    var a = new Agora { Tem = true, Ok = (b & (sony ? 2 : 1)) != 0, Voltar = (b & (sony ? 4 : 2)) != 0, L2 = sony ? (b & 64) != 0 : z > 45000, R2 = sony ? (b & 128) != 0 : z < 20000 }; Alavanca(x, y, out a.Lx, out a.Ly); Alavanca(sony ? z : u, r, out a.Rx, out a.Ry); a.Mexeu = b != 0 || pov >= 0 && pov < 36000 || a.Lx != 0 || a.Ly != 0 || a.Rx != 0 || a.Ry != 0; return a;
  }
  static void Alavanca(int x, int y, out double ox, out double oy) { double a = (x - 32768) / 32768.0, b = (y - 32768) / 32768.0, f = Math.Sqrt(a * a + b * b); if (f < 0.14) { ox = oy = 0; return; } double g = Math.Min(1, (f - 0.14) / 0.82) / f; ox = a * g; oy = b * g; }

  public List<Tecla> Interpretar(int b, int pov, int x, int y, DateTime t) {
    var r = new List<Tecla>(); var dir = Tecla.Nada;
    if (pov >= 0 && pov < 36000) dir = pov >= 31500 || pov < 4500 ? Tecla.Cima : pov < 13500 ? Tecla.Dir : pov < 22500 ? Tecla.Baixo : Tecla.Esq;
    else if (!SoSetas) { int dx = x - 32768, dy = y - 32768; if (Math.Max(Math.Abs(dx), Math.Abs(dy)) > 19000) dir = Math.Abs(dx) > Math.Abs(dy) ? (dx > 0 ? Tecla.Dir : Tecla.Esq) : (dy > 0 ? Tecla.Baixo : Tecla.Cima); }
    var ordem = Sony ? new[] { Tecla.Quadrado, Tecla.Ok, Tecla.Voltar, Tecla.Triangulo, Tecla.L1, Tecla.R1, Tecla.Nada, Tecla.Nada, Tecla.Criar, Tecla.Opcoes }
                     : new[] { Tecla.Ok, Tecla.Voltar, Tecla.Quadrado, Tecla.Triangulo, Tecla.L1, Tecla.R1, Tecla.Criar, Tecla.Opcoes };
    if (primeira) { primeira = false; antes = b; presa = dir; repetir = t.AddMilliseconds(420); return r; } // botao que ja estava apertado ao abrir nao conta
    for (int k = 0; k < ordem.Length; k++) if (ordem[k] != Tecla.Nada && (b & ~antes & (1 << k)) != 0) r.Add(ordem[k]);
    antes = b;
    if (dir != presa) { presa = dir; repetir = t.AddMilliseconds(420); if (dir != Tecla.Nada) r.Add(dir); }
    else if (dir != Tecla.Nada && t >= repetir) { repetir = t.AddMilliseconds(130); r.Add(dir); }
    return r;
  }

  public static string[] Testar() {
    var o = new List<string>(); Action<string, bool> ok = (n, v) => o.Add((v ? "PASSOU  " : "FALHOU  ") + n); var t = new DateTime(2026, 1, 1); const int M = 32768, P = 65535;
    var c = new Controle(); Func<int, int, int, int, int, string> f = (b, pov, x, y, ms) => string.Join(",", c.Interpretar(b, pov, x, y, t.AddMilliseconds(ms)));
    ok("controle: botao ja apertado ao abrir nao conta", f(2, P, M, M, 0) == "" && f(0, P, M, M, 50) == "");
    ok("controle: X, bolinha, triangulo e quadrado", f(2, P, M, M, 100) == "Ok" && f(2, P, M, M, 150) == "" && f(4, P, M, M, 200) == "Voltar" && f(8, P, M, M, 250) == "Triangulo" && f(1, P, M, M, 300) == "Quadrado" && f(0, P, M, M, 350) == "");
    ok("controle: setas", f(0, 9000, M, M, 400) == "Dir" && f(0, 27000, M, M, 450) == "Esq" && f(0, 0, M, M, 500) == "Cima" && f(0, 18000, M, M, 550) == "Baixo" && f(0, P, M, M, 600) == "");
    ok("controle: analogico, com folga no meio", f(0, P, 65000, M, 700) == "Dir" && f(0, P, 40000, M, 750) == "" && f(0, P, M, 500, 800) == "Cima" && f(0, P, M, M, 850) == "");
    ok("controle: segurar a direcao repete sem disparar", f(0, 9000, M, M, 1000) == "Dir" && f(0, 9000, M, M, 1200) == "" && f(0, 9000, M, M, 1430) == "Dir" && f(0, 9000, M, M, 1480) == "" && f(0, 9000, M, M, 1570) == "Dir");
    ok("controle: sabe quando esta em uso", Mexido(2, P, M, M) && Mexido(0, 0, M, M) && Mexido(0, P, 65000, M) && !Mexido(0, P, M + 900, M - 900));
    var e1 = Traduzir(true, 2 | 128, P, 65535, M, M, 0, M); var e2 = Traduzir(false, 1, P, M + 2000, M, 60000, M, 65535); ok("controle: vira mouse no PlayStation e no Xbox", e1.Ok && e1.R2 && !e1.L2 && e1.Lx > 0.99 && e1.Ry < -0.99 && e1.Rx == 0 && e2.Ok && e2.L2 && !e2.R2 && e2.Lx == 0 && e2.Rx > 0.99 && !Traduzir(true, 0, P, M, M, M, M, M).Mexeu);
    c = new Controle { SoSetas = true }; f(0, P, M, M, 0); ok("controle: com ponteiro, so as setas contam", f(0, P, 65000, M, 50) == "" && f(0, 9000, M, M, 100) == "Dir");
    var z = new Controle(); z.Novas(); o.Add("controle agora: " + z.Nome + (z.Ligado ? "" : " (desligado ou dormindo)")); return o.ToArray();
  }
}
