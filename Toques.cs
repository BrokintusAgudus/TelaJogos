// Sons do modo console, feitos por conta na hora: notas curtas do mesmo acorde da abertura.
// Modo noturno: tudo mais baixo, mais curto e sem brilho. Nunca mexe no volume do jogo.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Media;

static class Toque {
  // hz, inicio, duracao, volume
  static readonly Dictionary<string, double[][]> notas = new Dictionary<string, double[][]> {
    { "mover", new[] { new[] { 587.33, 0, 0.07, 0.1 } } }, { "digitar", new[] { new[] { 739.99, 0, 0.045, 0.08 } } }, { "limite", new[] { new[] { 110.0, 0, 0.13, 0.2 }, new[] { 146.83, 0, 0.09, 0.08 } } },
    { "abrir", new[] { new[] { 440.0, 0, 0.16, 0.1 }, new[] { 587.33, 0.055, 0.24, 0.12 } } }, { "voltar", new[] { new[] { 587.33, 0, 0.12, 0.09 }, new[] { 440.0, 0.055, 0.22, 0.11 } } }, { "aba", new[] { new[] { 293.66, 0, 0.2, 0.11 }, new[] { 659.25, 0.02, 0.16, 0.07 } } },
    { "escolher", new[] { new[] { 587.33, 0, 0.2, 0.1 }, new[] { 880.0, 0.03, 0.28, 0.09 } } }, { "trocar", new[] { new[] { 493.88, 0, 0.11, 0.1 } } }, { "erro", new[] { new[] { 233.08, 0, 0.2, 0.15 }, new[] { 174.61, 0.11, 0.32, 0.17 } } },
    { "sortear", new[] { 440.0, 587.33, 739.99, 587.33, 880 }.Select((f, i) => new[] { f, i * 0.05, i == 4 ? 0.4 : 0.09, 0.09 }).ToArray() },
    { "jogar", new[] { new[] { 73.42, 0, 1.5, 0.24 }, new[] { 146.83, 0, 1.4, 0.12 }, new[] { 293.66, 0.05, 1.2, 0.08 }, new[] { 440.0, 0.13, 1.2, 0.08 }, new[] { 587.33, 0.21, 1.2, 0.08 }, new[] { 739.99, 0.29, 1.2, 0.07 }, new[] { 880.0, 0.37, 1.1, 0.06 } } },
    { "conquista", new[] { new[] { 146.83, 0, 0.9, 0.12 }, new[] { 587.33, 0.02, 0.5, 0.09 }, new[] { 739.99, 0.12, 0.5, 0.09 }, new[] { 880.0, 0.22, 0.6, 0.1 }, new[] { 1174.66, 0.34, 1.7, 0.12 }, new[] { 1479.98, 0.37, 1.4, 0.045 } } },
    { "conquistarara", new[] { new[] { 110.0, 0, 1.6, 0.15 }, new[] { 220.0, 0, 1.3, 0.08 }, new[] { 587.33, 0.02, 0.5, 0.08 }, new[] { 739.99, 0.11, 0.5, 0.08 }, new[] { 880.0, 0.2, 0.6, 0.09 }, new[] { 1108.73, 0.29, 0.7, 0.09 }, new[] { 1174.66, 0.4, 2.2, 0.11 }, new[] { 1479.98, 0.43, 2.0, 0.07 }, new[] { 1760.0, 0.5, 1.8, 0.05 }, new[] { 2349.32, 0.72, 1.4, 0.03 } } },
    { "pronto", new[] { new[] { 587.33, 0, 0.7, 0.1 }, new[] { 739.99, 0.13, 0.7, 0.1 }, new[] { 880.0, 0.26, 1.1, 0.11 } } } };
  public static readonly string[] NOITES = { "auto", "sim", "nao" };
  static string dir; static bool ligado = true; static string noite = "auto"; static readonly Dictionary<string, SoundPlayer> prontos = new Dictionary<string, SoundPlayer>();
  static string Arq { get { return Path.Combine(dir, "sons.txt"); } }
  public static bool Ligado { get { return ligado; } } public static string Modo { get { return noite; } }
  public static void Ler(string d) { dir = d; ligado = true; noite = "auto"; try { if (!File.Exists(Arq)) return; var p = File.ReadAllText(Arq).Trim().Split('\t'); ligado = p[0] != "nao"; if (p.Length > 1 && NOITES.Contains(p[1])) noite = p[1]; } catch (IOException) { } catch (UnauthorizedAccessException) { } }
  public static void Escolher(bool l, string n) { ligado = l; noite = n; try { if (dir != null) File.WriteAllText(Arq, (l ? "sim" : "nao") + "\t" + n); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
  // Sozinho, vale das 22h as 7h.
  public static bool Noite(string modo, DateTime t) { return modo == "sim" || modo == "auto" && (t.Hour >= 22 || t.Hour < 7); }
  public static bool DeNoite { get { return Noite(noite, DateTime.Now); } }
  public static string Texto { get { return noite == "sim" ? "Modo noturno: ligado" : noite == "nao" ? "Modo noturno: desligado" : "Modo noturno: das 22h às 7h"; } }
  // Quanto a musica da abertura toca: 0 = nada.
  public static float Ganho { get { return !ligado ? 0 : DeNoite ? 0.25f : 1; } }

  public static float[] Onda(string nome, bool noite) {
    const int HZ = 44100; var n = notas[nome]; double corta = noite ? 0.7 : 1, fim = n.Max(x => x[1] + x[2] * corta) + 0.01; var v = new float[(int)(fim * HZ)];
    foreach (var x in n) { int a = (int)(x[1] * HZ), q = Math.Min(v.Length - a, (int)(x[2] * corta * HZ)); double w = 2 * Math.PI * x[0] / HZ, vol = x[3] * (noite ? 0.25 : 1), brilho = noite ? 0.05 : 0.22; for (int i = 0; i < q; i++) { double p = (double)i / q, e = Math.Min(1, i / (noite ? 500.0 : 180.0)) * Math.Exp(-4.2 * p) * Math.Min(1, (1 - p) * 8); v[a + i] += (float)(vol * e * (Math.Sin(w * i) + brilho * Math.Sin(2 * w * i) * (1 - p) + brilho * 0.5 * Math.Sin(4 * w * i) * Math.Exp(-14 * p))); } }
    return v;
  }
  static SoundPlayer Fazer(string nome, bool noite) {
    lock (prontos) { SoundPlayer p; var k = nome + noite; if (prontos.TryGetValue(k, out p)) return p; var v = Onda(nome, noite); var s = new MemoryStream(); var w = new BinaryWriter(s); w.Write("RIFF".ToCharArray()); w.Write(36 + v.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(44100); w.Write(88200); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(v.Length * 2);
      foreach (var x in v) w.Write((short)(Math.Max(-1, Math.Min(1, x)) * 32000)); s.Position = 0; prontos[k] = p = new SoundPlayer(s); p.Load(); return p; }
  }
  public static void Aquecer() { try { foreach (var n in notas.Keys) Fazer(n, DeNoite); } catch (Exception) { } }
  public static void Tocar(string nome) { if (!ligado) return; try { Fazer(nome, DeNoite).Play(); } catch (Exception) { } } // sem saida de som: segue mudo
  public static IEnumerable<string> Testar(string pasta) {
    Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n; Func<float[], double> pico = v => v.Max(x => Math.Abs(x)); yield return ok("sons: todos tocam sem estourar", notas.Keys.All(n => { var v = Onda(n, false); return pico(v) > 0.03 && pico(v) < 0.7 && Math.Abs(v[v.Length - 1]) < 0.002; }));
    yield return ok("sons: de noite ficam bem mais baixos", notas.Keys.All(n => pico(Onda(n, true)) < pico(Onda(n, false)) * 0.4)); var d = new DateTime(2026, 12, 25); yield return ok("sons: noturno sozinho das 22h as 7h", Noite("auto", d.AddHours(22)) && Noite("auto", d.AddHours(6.9)) && !Noite("auto", d.AddHours(7)) && !Noite("auto", d.AddHours(21.9)) && Noite("sim", d.AddHours(12)) && !Noite("nao", d.AddHours(23)));
    var antes = dir; var p = Path.Combine(pasta, "sons_teste"); Directory.CreateDirectory(p); Ler(p); bool novo = ligado && noite == "auto"; Escolher(false, "sim"); Ler(p); yield return ok("sons: guarda a escolha", novo && !ligado && noite == "sim" && Ganho == 0); if (antes != null) Ler(antes); else { dir = null; ligado = true; noite = "auto"; }
  }
}
