// Nivel console: junta os ajustes certos para as pecas da pessoa com o multi frame gen, controlado por aqui.
// O gerador e o MFG-Unlocker, de dashdogy (MIT, github.com/dashdogy/MFG-Unlocker): o app busca na pagina dele, confere, coloca no jogo e manda no lugar do menu dele.
// So em jogo offline, so quando a pessoa liga, e tudo o que entra no jogo fica anotado para sair igual.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

static class NivelConsole {
  public const int AUTO = 1; public const string PASTA = "MFG-Unlocker", XESS = "RTXMFG-XeSS", STREAM = "RTXMFG-Streamline";
  // ---- As pecas, cada uma da pagina oficial de quem fez, com a assinatura esperada.
  class Peca { public string Nome, Link, Soma, Zip, SomaZip; public long Tam; }
  const string MOD = "https://github.com/dashdogy/MFG-Unlocker/releases/download/v1.8.2/MFGUnlocker-v1.8.2.zip", SMOD = "b8cd74e4aed75478e0a93e81e66c26fcb3e4ee22ea4533e3d95df4b2f16c1a35", XE = "https://raw.githubusercontent.com/intel/xess/v3.0.2/bin/";
  static readonly Peca[] pecas = {
    new Peca { Nome = "MFGUnlocker.dll", Zip = MOD, SomaZip = SMOD, Tam = 7198261, Soma = "b61d7f8441a369b2b2c795b73ed4a17d2ca379ed26ab48f45bd31c50a442089a" },
    new Peca { Nome = "sl.interposer.dll", Zip = MOD, SomaZip = SMOD, Tam = 7198261, Soma = "8c87c9499461da561edd529aa9bf7831d67d7b94ebb1c1a5ed54ef4934e1ea4c" },
    new Peca { Nome = "nvngx_dlssg.dll", Link = "https://raw.githubusercontent.com/NVIDIA/DLSS/v310.9.16/lib/Windows_x86_64/rel/nvngx_dlssg.dll", Tam = 7506544, Soma = "8d59d49b36410dd6b62fef2503a5871d347415bd85d943fa0848563a95dd50c7" },
    new Peca { Nome = "libxess_fg.dll", Link = XE + "libxess_fg.dll", Tam = 22957432, Soma = "ec5e0c65e075570c6ede72618bb666d0be0c2e10b2ea9762c0fe8cb8e375ab27" },
    new Peca { Nome = "libxell.dll", Link = XE + "libxell.dll", Tam = 415368, Soma = "d2030dcd694fda8f2ec7e044b13e6db8f0b56d4ba9113a5efad334e3f3ded8c7" } };
  public static Func<string, string, string> Buscar = Trazer; // os testes trocam por arquivos falsos
  public static string Hash(string f) { using (var s = File.OpenRead(f)) return Hash(s); }
  static string Hash(Stream s) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(s)).Replace("-", "").ToLowerInvariant(); }
  static void Descer(string link, string para, long tam) {
    using (var r = Atualiza.Pedir(link).GetResponse()) { if (r.ResponseUri.Scheme != "https") throw new InvalidDataException(); using (var e = r.GetResponseStream()) using (var s = File.Create(para)) { var b = new byte[65536]; long t = 0; int q; while ((q = e.Read(b, 0, b.Length)) > 0) { t += q; if (t > tam) throw new InvalidDataException(); s.Write(b, 0, q); } } }
  }
  // Devolve o arquivo pronto e conferido. Baixa uma vez so.
  static string Trazer(string dir, string nome) {
    var p = pecas.First(x => x.Nome == nome); var casa = Path.Combine(dir, "nivel"); Directory.CreateDirectory(casa); var f = Path.Combine(casa, nome); if (File.Exists(f) && Hash(f) == p.Soma) return f; var tmp = f + ".tmp"; var zip = Path.Combine(casa, "mod.zip.tmp");
    try {
      if (p.Zip == null) Descer(p.Link, tmp, p.Tam);
      else { Descer(p.Zip, zip, p.Tam); if (Hash(zip) != p.SomaZip) throw new InvalidDataException(); using (var z = ZipFile.OpenRead(zip)) using (var e = z.Entries.First(x => x.Name == nome).Open()) using (var s = File.Create(tmp)) e.CopyTo(s); }
      if (Hash(tmp) != p.Soma) throw new InvalidDataException(); File.Delete(f); File.Move(tmp, f); return f;
    } finally { try { File.Delete(tmp); File.Delete(zip); } catch (IOException) { } }
  }

  // ---- A placa da pessoa.
  public static string Familia(string placa, double video) { if (video > 0 && video < 3) return ""; var p = placa ?? ""; return Regex.IsMatch(p, @"RTX *A?\d", RegexOptions.IgnoreCase) ? "rtx" : Regex.IsMatch(p, @"\bRX *\d|Radeon", RegexOptions.IgnoreCase) ? "amd" : Regex.IsMatch(p, @"\bArc\b", RegexOptions.IgnoreCase) ? "intel" : Regex.IsMatch(p, @"GTX *1[06]", RegexOptions.IgnoreCase) ? "gtx" : ""; }
  // 32.0.16.2147 e o 621.47 que a NVIDIA mostra.
  public static double Driver(string v) { var d = (v ?? "").Replace(".", ""); int n; return d.Length >= 5 && int.TryParse(d.Substring(d.Length - 5), out n) ? n / 100.0 : 0; }
  static double DriverNvidia() { try { using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}")) if (k != null) foreach (var s in k.GetSubKeyNames().Where(x => Regex.IsMatch(x, @"^\d{4}$"))) try { using (var p = k.OpenSubKey(s)) if ((p.GetValue("DriverDesc") as string ?? "").IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0) return Driver(p.GetValue("DriverVersion") as string); } catch (System.Security.SecurityException) { } } catch (System.Security.SecurityException) { } return 0; }

  // ---- O jogo da pessoa: qual programa, que gerador ele ja tem e por onde da para entrar.
  public class Caso { public string Tipo = "", Exe, Pasta, Dll, Gerador; public bool Serve { get { return Tipo == "dlss" || Tipo == "xe" || Tipo == "entrada" || Tipo == "outro"; } } }
  static readonly Regex fora = new Regex(@"launch|bootstrap|crash|report|redist|setup|install|unins|helper|config|settings|editor|server|benchmark|dotnet|directx|vc_|cef|webview|touchup|cleanup|updater|patch|repair|cleaner|analyzer|dump", RegexOptions.IgnoreCase);
  static readonly string[] portas = { "version.dll", "winmm.dll", "dinput8.dll", "winhttp.dll", "dxgi.dll", "d3d12.dll", "d3d11.dll", "xinput9_1_0.dll", "xinput1_3.dll", "xinput1_4.dll", "dsound.dll", "wininet.dll" }, dono = { "version.dll", "winmm.dll", "dinput8.dll", "winhttp.dll", "dxgi.dll", "d3d12.dll", "d3d11.dll", "OptiScaler.ini", "RTXMFG.dll" };
  // Nomes que ja se sabe que funcionam em cada jogo, da lista publica do mod.
  static readonly KeyValuePair<string, string>[] sabidas = { P(@"Cyberpunk", "xinput9_1_0.dll"), P(@"Witcher 3|Dying Light|Dragon's Dogma 2|Onimusha|Enshrouded|Dark Ages|Planet Zoo 2|Vampire Survivors|^Subnautica$|^The Forest", "winmm.dll"), P(@"Crimson Desert", "d3d12.dll"), P(@"Last of Us Part II|Indiana Jones|Sekiro|Farming Simulator 25|XCOM 2", "dinput8.dll"), P(@"Fallout 4|Jedi: Fallen Order", "winhttp.dll"), P(@"Mirror's Edge Catalyst", "dxgi.dll") };
  static KeyValuePair<string, string> P(string a, string b) { return new KeyValuePair<string, string>(a, b); }
  static void Juntar(DirectoryInfo d, int fundo, Action<FileInfo> f) { try { foreach (var x in d.GetFiles()) f(x); if (fundo < 7) foreach (var s in d.GetDirectories()) if ((s.Attributes & FileAttributes.ReparsePoint) == 0 && s.Name != PASTA && s.Name != XESS && s.Name != STREAM) Juntar(s, fundo + 1, f); } catch (UnauthorizedAccessException) { } catch (IOException) { } }
  // O que um programa de 64 bits pede ao Windows quando abre. null = 32 bits ou nao entendi.
  public static HashSet<string> Pede(string arq) {
    try { using (var f = File.OpenRead(arq)) using (var r = new BinaryReader(f)) {
      if (r.ReadUInt16() != 0x5A4D) return null; f.Position = 0x3C; long pe = r.ReadUInt32(); f.Position = pe; if (r.ReadUInt32() != 0x4550 || r.ReadUInt16() != 0x8664) return null; int n = r.ReadUInt16(); f.Position = pe + 20; int so = r.ReadUInt16(); f.Position = pe + 24 + 120; uint rva = r.ReadUInt32();
      var sec = new List<uint[]>(); f.Position = pe + 24 + so; for (int i = 0; i < n && i < 96; i++) { r.ReadBytes(8); uint vs = r.ReadUInt32(), va = r.ReadUInt32(), rs = r.ReadUInt32(), rp = r.ReadUInt32(); r.ReadBytes(16); sec.Add(new[] { va, Math.Max(vs, rs), rp }); }
      Func<uint, long> onde = v => { var s = sec.FirstOrDefault(x => v >= x[0] && v < (long)x[0] + x[1]); return s == null ? -1 : (long)v - s[0] + s[2]; }; var l = new HashSet<string>(StringComparer.OrdinalIgnoreCase); long p = onde(rva);
      for (int i = 0; p > 0 && i < 400; i++, p += 20) { f.Position = p + 12; uint nome = r.ReadUInt32(); if (nome == 0) break; long q = onde(nome); if (q < 0) break; f.Position = q; var sb = new StringBuilder(); int c; while (sb.Length < 80 && (c = f.ReadByte()) > 0) sb.Append((char)c); l.Add(sb.ToString()); } return l;
    } } catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; }
  }
  public static string PastaDo(Jogo g) { var id = Regex.Match(g.Abrir ?? "", @"rungameid/(\d+)$").Groups[1].Value; if (id != "") return Programa.PastaPorId(id); var o = Programa.Instalados().FirstOrDefault(x => x.Nome == g.Nome || g.Abrir != null && x.Abrir == g.Abrir); return o != null ? o.Pasta : File.Exists(g.Abrir ?? "") ? Path.GetDirectoryName(g.Abrir) : null; }
  public static Caso Olhar(Jogo g, string pasta) {
    var m = Maquina.Atual; var fam = Familia(m.Placa, m.VideoGB); var c = Olhar(g, pasta, fam, fam == "rtx" ? DriverNvidia() : 0); if (!c.Serve) return c; var id = Ficha.Numero(g) ?? ""; if (id == "") return c;
    bool? on; try { on = NaLoja(Atualiza.Texto("https://store.steampowered.com/api/appdetails?appids=" + id + "&filters=categories&l=english")); } catch (WebException) { on = null; } catch (IOException) { on = null; } if (on != false) c.Tipo = on == true ? "online" : "loja"; return c;
  }
  // A ficha da loja: sem modo de um jogador, MMO, competitivo pela internet ou protegido pela Steam, o app nao poe a mao. null = nao deu para saber.
  public static bool? NaLoja(string json) { if (!Regex.IsMatch(json ?? "", "\"success\":\\s*true")) return null; var l = Regex.Matches(json, "\"id\":\\s*(\\d+)").Cast<Match>().Select(x => x.Groups[1].Value).ToList(); if (l.Count == 0) return null; return !l.Contains("2") || l.Contains("8") || l.Contains("20") || l.Contains("36"); }
  public static Caso Olhar(Jogo g, string pasta, string fam, double driver) {
    var c = new Caso(); if (Mapa.Protegido(g.Titulo, null) || Mapa.Protegido(g.Nome, pasta) || pasta != null && Mapa.Protegido(Path.GetFileName(pasta.TrimEnd('\\')), null)) { c.Tipo = "online"; return c; } if (pasta == null || !Directory.Exists(pasta)) { c.Tipo = "sempasta"; return c; }
    if (pasta.IndexOf(@"\WindowsApps", StringComparison.OrdinalIgnoreCase) >= 0) { c.Tipo = "sempasta"; return c; } bool guarda = false; var exes = new List<FileInfo>(); var ger = new List<string>(); bool dlssg = false;
    Juntar(new DirectoryInfo(pasta), 0, f => { var n = f.Name.ToLowerInvariant(); if (n.EndsWith(".exe") && !fora.IsMatch(n)) exes.Add(f); else if (n == "nvngx_dlssg.dll") { ger.Add(f.FullName); dlssg = true; } else if (n == "sl.dlss_g.dll") dlssg = true; else if (n.EndsWith(".sys") && f.Length > 20000) guarda = true; }); if (guarda) { c.Tipo = "online"; return c; } // programa que roda junto do Windows, na pasta do jogo: e protecao
    var procs = (g.Procs ?? new string[0]).Select(x => x.TrimEnd('*')).ToArray(); var e = exes.OrderByDescending(f => procs.Any(p => string.Equals(p, Path.GetFileNameWithoutExtension(f.Name), StringComparison.OrdinalIgnoreCase)) ? 3 : f.Name.EndsWith("-Win64-Shipping.exe", StringComparison.OrdinalIgnoreCase) ? 2 : File.Exists(Path.Combine(f.DirectoryName, "UnityPlayer.dll")) ? 1 : 0).ThenByDescending(f => f.Length).FirstOrDefault();
    if (e == null) { c.Tipo = "sempasta"; return c; } c.Exe = e.FullName; c.Pasta = e.DirectoryName; if (File.Exists(Path.Combine(c.Pasta, "dlss-enabler.ini")) && fam == "rtx") { c.Tipo = "outro"; return c; }
    var pede = Pede(c.Exe); if (pede == null) { c.Tipo = "velho"; return c; } var u = Path.Combine(c.Pasta, "UnityPlayer.dll"); if (File.Exists(u)) { var mais = Pede(u); if (mais != null) pede.UnionWith(mais); }
    if (pede.Contains("d3d9.dll") && !pede.Contains("d3d11.dll") && !pede.Contains("d3d12.dll") && !pede.Contains("dxgi.dll") && !dlssg) { c.Tipo = "velho"; return c; } if (fam == "") { c.Tipo = "placa"; return c; }
    if (dono.Any(x => File.Exists(Path.Combine(c.Pasta, x))) || Directory.Exists(Path.Combine(c.Pasta, "OptiScaler"))) { c.Tipo = "ocupado"; return c; }
    var sab = sabidas.FirstOrDefault(x => Regex.IsMatch(g.Titulo ?? "", x.Key, RegexOptions.IgnoreCase)).Value; c.Dll = sab ?? portas.FirstOrDefault(x => pede.Contains(x) && !File.Exists(Path.Combine(c.Pasta, x))); if (c.Dll == null) { c.Tipo = "velho"; return c; }
    c.Tipo = fam != "rtx" ? "xe" : dlssg ? "dlss" : driver >= 621.24 ? "entrada" : "driver"; if (c.Tipo == "dlss") c.Gerador = ger.FirstOrDefault(Antigo); return c;
  }
  // Antes da 310.7 a NVIDIA so cria um quadro por vez nas RTX 20, 30 e 40.
  public static bool Antigo(string arq) { try { var v = System.Diagnostics.FileVersionInfo.GetVersionInfo(arq); return v.FileMajorPart > 0 && (v.FileMajorPart < 310 || v.FileMajorPart == 310 && v.FileMinorPart < 7); } catch (IOException) { return false; } }

  // ---- Colocar e tirar. O diario e escrito antes de cada arquivo: se a luz cair no meio, da para desfazer.
  static string Limpo(string jogo) { return Regex.Replace(jogo, @"[^\w\-. ]", "_"); }
  static string Diario(string dir, string jogo) { return Path.Combine(Mapa.Teste ?? dir, "nivel", Limpo(jogo) + ".txt"); }
  static List<string[]> Linhas(string dir, string jogo) { try { var f = Diario(dir, jogo); return File.Exists(f) ? File.ReadAllLines(f, Encoding.UTF8).Select(x => x.Split('\t')).Where(x => x.Length == 4).ToList() : new List<string[]>(); } catch (IOException) { return new List<string[]>(); } }
  static void Anotar(string dir, string jogo, params string[] l) { var f = Diario(dir, jogo); Directory.CreateDirectory(Path.GetDirectoryName(f)); File.AppendAllText(f, string.Join("\t", l) + "\r\n", Encoding.UTF8); }
  public static bool Ligado(string dir, string jogo) { return Linhas(dir, jogo).Any(x => x[0] == "caso"); }
  static string[] CasoDe(string dir, string jogo) { return Linhas(dir, jogo).LastOrDefault(x => x[0] == "caso"); } // caso, tipo, pasta, fator
  // Algo sumiu da pasta do jogo: atualizacao da loja ou antivirus.
  public static bool Falta(string dir, string jogo) { return Linhas(dir, jogo).Any(x => x[0] == "novo" && !File.Exists(x[1])); }
  public static string TipoDe(string dir, string jogo) { var l = CasoDe(dir, jogo); return l == null ? "" : l[1]; }
  public static int Fator(string dir, string jogo) { var l = CasoDe(dir, jogo); int f; return l != null && int.TryParse(l[3], out f) ? f : 0; }
  static void Botar(string dir, string jogo, string de, string para) { if (File.Exists(para)) throw new IOException("ja existe " + Path.GetFileName(para)); var s = Hash(de); Anotar(dir, jogo, "novo", para, s, ""); File.Copy(de, para); if (!File.Exists(para) || Hash(para) != s) throw new InvalidDataException(); }
  static void Criar(string dir, string jogo, string p) { if (Directory.Exists(p)) return; Anotar(dir, jogo, "pasta", p, "", ""); Directory.CreateDirectory(p); }
  public static string Ajuste(string tipo, int m) { return "{\"followGame\":false,\"mode\":\"fixed\",\"multiplier\":" + m + (tipo == "xe" ? ",\"xemfgStandalone\":1,\"xemfgFrames\":" + Math.Max(2, m) : "") + "}"; }
  public const string MENU = "[Overlay]\r\nFirstLaunchMenuShown=1\r\nToggleKey=135\r\n"; // F24: tecla que nao existe no teclado, entao o menu do mod nunca aparece. Quem manda e o app.
  static string Json(string pasta) { return Path.Combine(pasta, PASTA, "RTXMFG-Universal.json"); }

  public static void Por(string dir, Jogo g, Caso c, int fator, Action<string> diz) {
    if (!c.Serve) throw new InvalidOperationException(); if (Linhas(dir, g.Nome).Count > 0) Tirar(dir, g.Nome); int m = fator == AUTO ? 2 : fator;
    if (c.Tipo == "outro") { Anotar(dir, g.Nome, "outro", c.Pasta, Ini(c.Pasta, null) ?? "0", ""); Ini(c.Pasta, m.ToString()); Anotar(dir, g.Nome, "caso", c.Tipo, c.Pasta, fator.ToString()); return; }
    diz("Baixando"); var mod = Buscar(dir, "MFGUnlocker.dll"); string xf = null, xl = null, sl = null, dg = null; if (c.Tipo == "xe") { xf = Buscar(dir, "libxess_fg.dll"); xl = Buscar(dir, "libxell.dll"); } if (c.Tipo == "entrada") sl = Buscar(dir, "sl.interposer.dll"); if (c.Gerador != null) dg = Buscar(dir, "nvngx_dlssg.dll");
    diz("Colocando no jogo"); try {
      Criar(dir, g.Nome, Path.Combine(c.Pasta, PASTA)); File.WriteAllText(Json(c.Pasta), Ajuste(c.Tipo, m)); File.WriteAllText(Path.Combine(c.Pasta, PASTA, "RTX40MFG-UI.ini"), MENU);
      if (xf != null) { var p = Path.Combine(c.Pasta, XESS); Criar(dir, g.Nome, p); Botar(dir, g.Nome, xf, Path.Combine(p, "libxess_fg.dll")); Botar(dir, g.Nome, xl, Path.Combine(p, "libxell.dll")); }
      if (sl != null) { var p = Path.Combine(c.Pasta, STREAM); Criar(dir, g.Nome, p); Botar(dir, g.Nome, sl, Path.Combine(p, "sl.interposer.dll")); }
      if (dg != null) { var b = Path.Combine(Path.GetDirectoryName(Diario(dir, g.Nome)), Limpo(g.Nome) + "-nvngx_dlssg.original"); File.Copy(c.Gerador, b, true); if (Hash(b) != Hash(c.Gerador)) throw new InvalidDataException(); Anotar(dir, g.Nome, "troca", c.Gerador, b, Hash(dg)); File.Copy(dg, c.Gerador, true); }
      var alvo = Path.Combine(c.Pasta, c.Dll); Botar(dir, g.Nome, mod, alvo); Thread.Sleep(Mapa.Teste != null ? 0 : 1500); if (!File.Exists(alvo)) throw new InvalidDataException(); Anotar(dir, g.Nome, "caso", c.Tipo, c.Pasta, fator.ToString());
    } catch (Exception) { Tirar(dir, g.Nome); throw; }
  }
  // So apaga o que e igual ao que o app colocou. Se a loja ja trocou o arquivo, ele fica.
  public static void Tirar(string dir, string jogo) {
    var l = Linhas(dir, jogo); bool certo = true; l.Reverse(); foreach (var x in l) try {
      if (x[0] == "novo") { if (File.Exists(x[1]) && Hash(x[1]) == x[2]) File.Delete(x[1]); }
      else if (x[0] == "troca") { if (File.Exists(x[2]) && File.Exists(x[1]) && Hash(x[1]) == x[3]) File.Copy(x[2], x[1], true); File.Delete(x[2]); }
      else if (x[0] == "outro") Ini(x[1], x[2]);
      else if (x[0] == "pasta" && Directory.Exists(x[1])) { if (Path.GetFileName(x[1]) == PASTA) foreach (var f in Directory.GetFiles(x[1]).Where(f => Regex.IsMatch(Path.GetFileName(f), @"^RTX(40)?MFG-.*\.(json|ini|log|txt|dmp)$", RegexOptions.IgnoreCase))) File.Delete(f); if (Directory.GetFileSystemEntries(x[1]).Length == 0) Directory.Delete(x[1]); }
    } catch (IOException) { certo = false; } catch (UnauthorizedAccessException) { certo = false; }
    if (certo) File.Delete(Diario(dir, jogo)); else throw new IOException("um arquivo do jogo esta em uso");
  }
  // DLSS Enabler que a pessoa ja usa: so o multiplicador dele. Com v nulo, le.
  static string Ini(string pasta, string v) {
    var f = Path.Combine(pasta, "dlss-enabler.ini"); if (!File.Exists(f)) return null; var e = Encoding.GetEncoding(28591); var t = File.ReadAllText(f, e); var rx = new Regex(@"^(MFGOverrideMode=)([^\r\n]*)", RegexOptions.Multiline); var m = rx.Match(t); if (v == null) return m.Success ? m.Groups[2].Value : null; if (m.Success && m.Groups[2].Value != v) File.WriteAllText(f, rx.Replace(t, x => x.Groups[1].Value + v, 1), e); return v;
  }
  // Trocar 2x, 3x, 4x. Com o MFG-Unlocker vale na hora, ate com o jogo aberto.
  public static bool Escolher(string dir, string jogo, int fator) {
    var l = CasoDe(dir, jogo); if (l == null) return false; int m = fator == AUTO ? 2 : fator; if (l[1] == "outro") Ini(l[2], m.ToString()); else Mandar(l[2], l[1], m); var f = Diario(dir, jogo); var t = File.ReadAllLines(f, Encoding.UTF8).Where(x => !x.StartsWith("caso\t")).ToList(); t.Add(string.Join("\t", "caso", l[1], l[2], fator.ToString())); File.WriteAllLines(f, t.ToArray(), Encoding.UTF8); return true;
  }
  static void Mandar(string pasta, string tipo, int m) { if (Directory.Exists(Path.Combine(pasta, PASTA))) File.WriteAllText(Json(pasta), Ajuste(tipo, m)); }

  // ---- Durante o jogo: quantos quadros o jogo calcula e quantos aparecem.
  public class Leitura { public double Reais, Tela; public int Vezes; public bool Cria; }
  public static Leitura LerTexto(string s) { var o = new JavaScriptSerializer { MaxJsonLength = 4000000 }.DeserializeObject(s) as Dictionary<string, object>; if (o == null) return null; Func<string, double> n = k => { object v; double d; return o.TryGetValue(k, out v) && v != null && double.TryParse(Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out d) ? d : 0; }; var r = new Leitura { Reais = n("realFpsMilli") / 1000, Tela = n("dlssFpsMilli") / 1000 }; if (r.Reais < 1) { r.Reais = n("xemfgBaseFpsMilli") / 1000; r.Tela = n("xemfgOutputFpsMilli") / 1000; } r.Cria = r.Reais >= 1 && r.Tela > r.Reais * 1.4; r.Vezes = r.Reais >= 1 ? (int)Math.Round(r.Tela / r.Reais) : 0; return r; }
  public static Leitura Agora(string dir, string jogo) {
    var l = CasoDe(dir, jogo); if (l == null || l[1] == "outro") return null; var f = Path.Combine(l[2], PASTA, "RTXMFG-Universal.status.json"); try { if (!File.Exists(f) || (DateTime.UtcNow - File.GetLastWriteTimeUtc(f)).TotalSeconds > 90) return null; using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var r = new StreamReader(s)) return LerTexto(r.ReadToEnd()); } catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; } catch (ArgumentException) { return null; } catch (InvalidOperationException) { return null; }
  }
  // O menor multiplicador que enche a tela da pessoa. Quadro calculado responde melhor que quadro criado, entao nunca cria mais do que a tela mostra.
  public static int Quanto(double reais, int hz, int agora) { if (reais < 5) return agora; for (int m = 2; m <= 4; m++) if (reais * m >= hz * (m < agora ? 1.1 : 0.92)) return m; return 4; }
  static readonly List<double> vistos = new List<double>(); // quadros reais da partida; so conta com 2 minutos de medida
  public static double Meio(string jogo) { if (jogo != qual || vistos.Count < 6) return 0; var l = vistos.OrderBy(x => x).ToList(); return l[l.Count / 2]; }
  static DateTime passou; static string qual = ""; static int posto;
  public static string Passo(string dir, string jogo, int hz) {
    if (jogo == qual && (DateTime.UtcNow - passou).TotalSeconds < 20) return null; if (jogo != qual) { qual = jogo; posto = 0; vistos.Clear(); } passou = DateTime.UtcNow; if (Fator(dir, jogo) != AUTO) return null; var l = CasoDe(dir, jogo); var a = Agora(dir, jogo); if (a != null && a.Cria) vistos.Add(a.Reais); if (a == null || !a.Cria || posto != 0 && a.Vezes != posto) return null;
    int q = Quanto(a.Reais, hz, a.Vezes); if (q == a.Vezes) { posto = 0; return null; } posto = q; try { Mandar(l[2], l[1], q); } catch (IOException) { return null; } return Math.Round(a.Reais) + " reais, tela de " + hz + " Hz: " + a.Vezes + "x para " + q + "x";
  }

  // ---- A opcao de criar quadros dentro do proprio jogo. So nos que ja conferi; nos outros a pessoa liga uma vez.
  static Dictionary<string, string> Dentro(Jogo g) { return Dentro(g, 0, 0, 0); }
  // Numa tela 4K, placa media: 4K com o DLSS leve e quadros criados. No RE Requiem com uma RTX 4060 deu 44 quadros reais e 88 na tela (27/12/2026).
  static Dictionary<string, string> Dentro(Jogo g, int w, int h, int forca) { switch (g.Nome) { case "ResidentEvilRequiem": var re = new Dictionary<string, string> { { "FrameGeneration", "DLSS 2x" } }; if (h > 1440 && forca >= 3) { re["Resolution"] = w + "x" + h; re["UpscalingQuality_DLSS"] = forca >= 5 ? "MaxQuality" : forca == 4 ? "Balanced" : "MaxPerformance"; } return re; case "Cyberpunk2077": return new Dictionary<string, string> { { "FrameGeneration", "DLSS" }, { "FrameGeneration.idx", "1" }, { "DLSSFrameGen", "true" }, { "MaximumFPS_OnOff", "false" } }; } return null; }
  public static bool LigaSozinho(Jogo g, string tipo) { return tipo == "entrada" || tipo == "xe" || Dentro(g) != null; }
  // Tudo de uma vez: ajustes para as pecas, quadros criados e a opcao do jogo. Devolve o que fez.
  // O console e o app ao lado do relogio sao programas separados: um espera o outro para nao mexerem no mesmo jogo juntos.
  static void NaVez(Action f) { using (var m = new Mutex(false, "TelaJogosNivel")) { bool peguei; try { peguei = m.WaitOne(120000); } catch (AbandonedMutexException) { peguei = true; } if (!peguei) throw new IOException("outro ajuste em andamento"); try { f(); } finally { m.ReleaseMutex(); } } }
  public static string Fazer(string dir, Jogo g, JogoUnreal u, string tela, Caso c, int fator, Action<string> diz) { string r = ""; NaVez(() => r = Fazer0(dir, g, u, tela, c, fator, diz)); return r; }
  static string Fazer0(string dir, Jogo g, JogoUnreal u, string tela, Caso c, int fator, Action<string> diz) {
    diz("Ajustando os gráficos"); var fez = Otimo.Aplicar(dir, g, u, tela, "imagem"); if (!c.Serve) return fez; try { Por(dir, g, c, fator, diz); } catch (Exception) { Otimo.Voltar(dir, g, u, tela); throw; }
    var tl = Tela.De(tela) ?? Tela.Grande; var d = Dentro(g, tl.W, tl.H, Maquina.Atual.Forca); if (c.Tipo != "xe" && d != null && !string.IsNullOrEmpty(g.Arquivo) && File.Exists(g.Arquivo)) { var m = new Motor(dir, new List<Jogo> { g }); var v = m.Valores(g); m.PorValores(g, d.Where(x => v.ContainsKey(x.Key)).ToDictionary(x => x.Key, x => x.Value)); m.Log(g.Nome + ": nivel console ligado, " + c.Tipo); } return fez;
  }
  public static void Desfazer(string dir, Jogo g, JogoUnreal u, string tela) { NaVez(() => { Tirar(dir, g.Nome); Otimo.Voltar(dir, g, u, tela); }); }
  // Por que nao da, em palavras.
  public static string Porque(Caso c) {
    switch (c.Tipo) { case "online": return "Este jogo é online ou tem proteção contra trapaça. O app não coloca nada nele, só usa os ajustes que o próprio jogo oferece."; case "loja": return "Não consegui conferir na loja se este jogo é online. Confira a internet e tente de novo."; case "ocupado": return "Este jogo já tem outro mod na pasta. Para não estragar, o app só cuida dos gráficos."; case "velho": return "Este jogo é antigo ou diferente demais para criar quadros. O app cuida dos gráficos."; case "placa": return "Esta placa de vídeo não cria quadros. O app cuida dos gráficos."; case "driver": return "Atualize o driver da NVIDIA para criar quadros neste jogo. O app já cuida dos gráficos."; } return "Não achei a pasta deste jogo. O app cuida só dos gráficos.";
  }
  public static string Erro(Exception e) { var w = e as WebException; if (w != null) return Atualiza.Porque(w.Response != null); if (e is InvalidDataException) return "O arquivo chegou diferente ou o antivírus tirou. Deixei o jogo como estava."; if (e is UnauthorizedAccessException) return "O Windows não deixou gravar na pasta do jogo. Ficou como estava."; return Idioma.T("Não deu certo") + ": " + e.Message; }

  public static IEnumerable<string> Testar(string pasta) {
    Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n; var antes = Mapa.Teste; var busca = Buscar; var d = Path.Combine(pasta, "nivel_teste"); if (Directory.Exists(d)) Directory.Delete(d, true); Directory.CreateDirectory(d); Mapa.Teste = d; var o = new List<string>();
    try {
      o.Add(r("nivel: conhece as placas", Familia("GeForce RTX 4060", 8) == "rtx" && Familia("GeForce RTX 3060 Ti", 8) == "rtx" && Familia("GeForce RTX 2060", 6) == "rtx" && Familia("GeForce RTX 5090", 32) == "rtx" && Familia("Radeon RX 7600", 8) == "amd" && Familia("Radeon Graphics", 0.5) == "" && Familia("Arc A750 Graphics", 8) == "intel" && Familia("GeForce GTX 1660", 6) == "gtx" && Familia("GeForce GTX 970", 4) == ""));
      o.Add(r("nivel: le a versao do driver", Driver("32.0.16.2147") == 621.47 && Driver("x") == 0));
      o.Add(r("nivel: cria so o que a tela mostra", Quanto(50, 100, 2) == 2 && Quanto(35, 100, 2) == 3 && Quanto(25, 100, 2) == 4 && Quanto(12, 144, 2) == 4 && Quanto(50, 100, 4) == 3 && Quanto(56, 100, 4) == 2 && Quanto(60, 60, 2) == 2 && Quanto(0, 60, 3) == 3));
      var a = LerTexto("{\"realFpsMilli\":50500,\"dlssFpsMilli\":202000}"); var x0 = LerTexto("{\"realFpsMilli\":0,\"xemfgBaseFpsMilli\":76000,\"xemfgOutputFpsMilli\":152000}"); var z0 = LerTexto("{\"realFpsMilli\":0}"); o.Add(r("nivel: le quadros reais e da tela", a.Cria && a.Vezes == 4 && x0.Cria && x0.Vezes == 2 && !z0.Cria));
      { var re = new Jogo("ResidentEvilRequiem", ""); var q4 = Dentro(re, 3840, 2160, 3); var q1 = Dentro(re, 1920, 1080, 3); o.Add(r("nivel: tela 4K usa 4K, tela menor fica nela", q4["Resolution"] == "3840x2160" && q4["UpscalingQuality_DLSS"] == "MaxPerformance" && !q1.ContainsKey("Resolution") && LigaSozinho(re, "dlss") && !LigaSozinho(new Jogo("x", ""), "dlss"))); }
      // Um jogo falso: uma copia de um programa de 64 bits do Windows.
      var p = Path.Combine(d, "Jogo Falso"); var bin = Path.Combine(p, "bin"); Directory.CreateDirectory(bin); var real = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), Environment.Is64BitProcess ? @"System32\mspaint.exe" : @"Sysnative\mspaint.exe"); if (!File.Exists(real)) real = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"); var exe = Path.Combine(bin, "Falso.exe"); File.Copy(real, exe); File.SetAttributes(exe, FileAttributes.Normal); using (var fx = File.Open(exe, FileMode.Open)) { var bx = new byte[4]; fx.Position = 0x3C; fx.Read(bx, 0, 4); fx.Position = BitConverter.ToInt32(bx, 0) + 4; fx.WriteByte(0x64); fx.WriteByte(0x86); } /* no Windows ARM o programa copiado e de ARM: o jogo de verdade seria de 64 bits comum */ var g = new Jogo("JogoFalso", "") { Titulo = "The Forest", Abrir = "x" };
      Func<string> retrato = () => string.Join("|", Directory.GetFileSystemEntries(p, "*", SearchOption.AllDirectories).OrderBy(q => q, StringComparer.Ordinal).Select(q => q + (File.Exists(q) ? Hash(q) : "")).ToArray()); var r0 = retrato(); var c = Olhar(g, p, "rtx", 621.47); o.Add(r("nivel: acha o programa do jogo e a porta de entrada", Pede(exe) != null && Pede(exe).Count > 3 && c.Tipo == "entrada" && c.Exe == exe && c.Dll == "winmm.dll"));
      o.Add(r("nivel: cada placa tem o seu caminho", Olhar(g, p, "amd", 0).Tipo == "xe" && Olhar(g, p, "gtx", 0).Tipo == "xe" && Olhar(g, p, "", 0).Tipo == "placa" && Olhar(g, p, "rtx", 600).Tipo == "driver"));
      Buscar = (dd, n) => { var f = Path.Combine(d, "peca_" + n); File.WriteAllText(f, "peca " + n); return f; }; File.WriteAllText(Path.Combine(bin, "nvngx_dlssg.dll"), "antigo"); var r1 = retrato(); var c1 = Olhar(g, p, "rtx", 621.47); c1.Gerador = Path.Combine(bin, "nvngx_dlssg.dll"); Por(d, g, c1, AUTO, s => { });
      bool pos = c1.Tipo == "dlss" && File.Exists(Path.Combine(bin, "winmm.dll")) && File.ReadAllText(c1.Gerador) == "peca nvngx_dlssg.dll" && File.ReadAllText(Json(bin)).Contains("\"multiplier\":2") && Ligado(d, g.Nome) && Fator(d, g.Nome) == AUTO; Escolher(d, g.Nome, 4); pos = pos && File.ReadAllText(Json(bin)).Contains("\"multiplier\":4") && Fator(d, g.Nome) == 4; File.WriteAllText(Path.Combine(bin, PASTA, "RTXMFG-Falso.log"), "x"); Tirar(d, g.Nome); o.Add(r("nivel: coloca, troca e tira deixando a pasta identica", pos && retrato() == r1 && !Ligado(d, g.Nome)));
      Por(d, g, c1, 2, s => { }); File.WriteAllText(c1.Gerador, "a loja atualizou"); File.WriteAllText(Path.Combine(bin, "winmm.dll"), "da pessoa"); Tirar(d, g.Nome); o.Add(r("nivel: nao apaga o que a loja ou a pessoa trocou", File.ReadAllText(c1.Gerador) == "a loja atualizou" && File.ReadAllText(Path.Combine(bin, "winmm.dll")) == "da pessoa")); o.Add(r("nivel: jogo com outro mod fica quieto", Olhar(g, p, "rtx", 621.47).Tipo == "ocupado")); File.Delete(Path.Combine(bin, "winmm.dll")); File.Delete(c1.Gerador);
      var cx = Olhar(g, p, "amd", 0); Por(d, g, cx, 3, s => { }); bool xe = File.ReadAllText(Json(bin)).Contains("\"xemfgStandalone\":1,\"xemfgFrames\":3") && File.Exists(Path.Combine(bin, XESS, "libxell.dll")); Tirar(d, g.Nome); o.Add(r("nivel: caminho das placas AMD, Intel e GTX", xe && retrato() == r0));
      Buscar = (dd, n) => { if (n != "MFGUnlocker.dll") throw new InvalidDataException(); var f = Path.Combine(d, "peca_" + n); File.WriteAllText(f, "peca"); return f; }; bool caiu = false; try { Por(d, g, cx, 2, s => { }); } catch (InvalidDataException) { caiu = true; } o.Add(r("nivel: arquivo ruim nao deixa rastro", caiu && retrato() == r0 && !Ligado(d, g.Nome)));
      File.WriteAllText(Path.Combine(bin, "dlss-enabler.ini"), "[Performance]\r\nMFGOverrideMode=0\r\nX=1\r\n"); var ce = Olhar(g, p, "rtx", 621.47); Por(d, g, ce, 3, s => { }); bool en = ce.Tipo == "outro" && File.ReadAllText(Path.Combine(bin, "dlss-enabler.ini")) == "[Performance]\r\nMFGOverrideMode=3\r\nX=1\r\n"; Tirar(d, g.Nome); o.Add(r("nivel: usa o DLSS Enabler que a pessoa ja tem e devolve", en && File.ReadAllText(Path.Combine(bin, "dlss-enabler.ini")).Contains("Mode=0\r\n"))); File.Delete(Path.Combine(bin, "dlss-enabler.ini"));
      o.Add(r("nivel: a ficha da loja diz se e online", NaLoja("{\"1\":{\"success\":true,\"data\":{\"categories\":[{\"id\":2,\"d\":\"x\"},{\"id\":38}]}}}") == false && NaLoja("{\"1\":{\"success\":true,\"data\":{\"categories\":[{\"id\":1},{\"id\":20}]}}}") == true && NaLoja("{\"1\":{\"success\":true,\"data\":{\"categories\":[{\"id\":2},{\"id\":36}]}}}") == true && NaLoja("{\"1\":{\"success\":false}}") == null)); File.WriteAllBytes(Path.Combine(p, "Guarda.sys"), new byte[30000]); o.Add(r("nivel: guarda do sistema na pasta conta como protecao", Olhar(g, p, "rtx", 621.47).Tipo == "online")); File.Delete(Path.Combine(p, "Guarda.sys"));
      Directory.CreateDirectory(Path.Combine(p, "EasyAntiCheat")); o.Add(r("nivel: nunca em jogo online ou protegido", Olhar(g, p, "rtx", 621.47).Tipo == "online" && Olhar(new Jogo("Overwatch", "") { Titulo = "Overwatch" }, bin, "rtx", 621.47).Tipo == "online" && !new Caso { Tipo = "online" }.Serve)); bool barrou = false; try { Por(d, g, new Caso { Tipo = "online", Pasta = bin }, 2, s => { }); } catch (InvalidOperationException) { barrou = true; } o.Add(r("nivel: nem por engano coloca em jogo online", barrou));
    } catch (Exception e) { o.Add(r("nivel: sem erro (" + e.Message + ")", false)); } finally { Mapa.Teste = antes; Buscar = busca; } return o;
  }
}
