// Conquistas em sincronia com a conta da Steam. O desenho do aviso fica em Aviso.cs.
// Quando: a Steam atualiza o total da conta neste PC 1 a 2 segundos depois da conquista. Qual: um processo curto pergunta a ela, so lendo.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using IOPath = System.IO.Path;

class Feito { public string Chave, Nome = "", Des = "", Icone = "", Jogo = "", Id = "", Grupo = "", Cabeca; public int Bit, Tipo = -1; public bool Feita, Oculta; /* Tipo e Cabeca: avisos do proprio app */ public int Tem, Total; public double Quantos = -1; public DateTime Quando; public bool Rara { get { return Quantos > 0 && Quantos < 10; } } public bool Tudo { get { return Total > 0 && Tem >= Total; } } }

static class Trofeus {
  public static bool Ligado(string dir) { try { var a = IOPath.Combine(dir, "conquistas.txt"); return !File.Exists(a) || File.ReadAllText(a).Trim() != "nao"; } catch (IOException) { return true; } }
  static string Texto(Dictionary<string, object> d, string k) {
    object o; if (d == null || !d.TryGetValue(k, out o)) return ""; var s = o as string; if (s != null) return s; var v = o as Dictionary<string, object>; if (v == null) return "";
    foreach (var l in Linguas()) if (v.TryGetValue(l, out o) && !string.IsNullOrWhiteSpace(o as string)) return ((string)o).Trim(); return "";
  }
  static string[] Linguas() { switch (Idioma.Qual) { case "pt": return new[] { "brazilian", "portuguese", "english" }; case "es": return new[] { "latam", "spanish", "english" }; case "fr": return new[] { "french", "english" }; case "de": return new[] { "german", "english" }; default: return new[] { "english" }; } }
  // Todas as do jogo, pelo nome que a Steam usa por dentro.
  public static Dictionary<string, Feito> Todas(byte[] b) {
    var r = new Dictionary<string, Feito>(); var o = Contas.Binario(b); if (o == null) return r; var raiz = Contas.Sub(o, "stats") != null ? o : o.Values.OfType<Dictionary<string, object>>().FirstOrDefault(x => Contas.Sub(x, "stats") != null); if (raiz == null) return r; var jogo = Texto(raiz, "gamename");
    foreach (var g in Contas.Sub(raiz, "stats")) { var bits = Contas.Sub(g.Value as Dictionary<string, object>, "bits"); if (bits != null) foreach (var x in bits) { var d = Contas.Sub(x.Value as Dictionary<string, object>, "display"); if (d != null) { var ch = Texto(x.Value as Dictionary<string, object>, "name"); int bt; int.TryParse(x.Key, out bt); object oc; d.TryGetValue("hidden", out oc); r[ch] = new Feito { Grupo = g.Key, Bit = bt & 31, Oculta = oc != null && oc.ToString() == "1", Chave = ch, Nome = Texto(d, "name"), Des = Texto(d, "desc"), Icone = Texto(d, "icon"), Jogo = jogo }; } } }
    return r;
  }

  // Total de feitas de um jogo, do resumo da conta. -1 = ainda nao esta la.
  public static int[] Conta(string pasta, string id) { try { using (var f = new FileStream(IOPath.Combine(pasta, "achievement_progress.json"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var s = new StreamReader(f)) { var m = Regex.Match(s.ReadToEnd(), "\"appid\":" + id + ",\"unlocked\":(\\d+),\"total\":(\\d+)"); return m.Success ? new[] { int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value) } : new[] { -1, 0 }; } } catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; } }

  // Olha o total 4 vezes por segundo. So a data do arquivo e lida, ate ela mudar.
  public class Olheiro {
    readonly string steam, pasta, id, jogo; readonly Func<int, List<Feito>> qual; int tinha = -2; public DateTime Viu; Dictionary<string, Feito> nomes; DateTime data; readonly HashSet<string> ditas = new HashSet<string>(); // qual: pergunta a Steam; null nos jogos com protecao, em que nem isso e feito
    public string Pasta { get { return pasta; } }
    public Olheiro(string s, string p, string i, string j, Func<int, List<Feito>> q) { steam = s; pasta = p; id = i; jogo = j; qual = q; }
    // Olhada barata, sem acordar outra linha: so vale o trabalho completo quando o arquivo mudou. Se a leitura nao deu certo (arquivo no meio da escrita, jogo ainda sem conquistas), tenta de novo a cada 2 segundos.
    DateTime tentada = DateTime.MaxValue, tentouEm; public bool Mudou(DateTime agora) { if (id == "" || pasta == null) return false; DateTime d; try { d = File.GetLastWriteTimeUtc(IOPath.Combine(pasta, "achievement_progress.json")); } catch (Exception) { return false; } if (tinha != -2 && d == data) return false; if (d == tentada && (agora - tentouEm).TotalSeconds < 2) return false; tentada = d; tentouEm = agora; return true; }
    public List<Feito> Passo() {
      var r = new List<Feito>(); if (id == "" || pasta == null) return r; var a = IOPath.Combine(pasta, "achievement_progress.json"); var d = File.GetLastWriteTimeUtc(a); if (tinha != -2 && d == data) return r;
      if (nomes == null) { var sq = IOPath.Combine(steam, @"appcache\stats\UserGameStatsSchema_" + id + ".bin"); try { if (File.Exists(sq)) nomes = Todas(Contas.Bytes(sq)); } catch (IOException) { } } // lido uma vez, com o jogo abrindo
      Viu = DateTime.Now; var c = Conta(pasta, id); if (c == null) return r; data = d; int antes = tinha; if (c[0] < 0) { if (tinha == -2) tinha = -1; return r; } tinha = c[0]; if (antes == -2 || c[0] <= antes) return r;
      int novas = antes < 0 ? 1 : c[0] - antes; var l = qual == null ? null : qual(c[0]); bool sabe = l != null && l.Count >= c[0]; if (l != null) r = l.Where(x => (DateTime.Now - x.Quando).TotalMinutes < 15 && !ditas.Contains(x.Chave)).OrderByDescending(x => x.Quando).Take(Math.Min(novas, 6)).OrderBy(x => x.Quando).ToList();
      if (r.Count == 0) { if (antes < 0 || sabe) return r; r.Add(new Feito { Chave = "?", Nome = novas == 1 ? "Nova conquista" : novas + " novas conquistas" }); } // chegou de outro PC: nada. Sem saber qual: avisa assim mesmo
      var t = nomes ?? new Dictionary<string, Feito>(); var ls = Conquista.Lista(pasta, id); int n = c[0] - r.Count;
      foreach (var f in r) { if (f.Chave != "?") ditas.Add(f.Chave); Feito e; if (t.TryGetValue(f.Chave, out e)) { f.Icone = e.Icone; if (e.Nome != "") f.Nome = e.Nome; if (e.Des != "") f.Des = e.Des; } f.Id = id; f.Jogo = jogo; f.Tem = Math.Max(1, ++n); f.Total = c[1]; var q = ls.FirstOrDefault(z => z.Nome == f.Nome); if (q != null && q.Quantos > 0) f.Quantos = q.Quantos; } return r;
    }
  }
  static string Arq(string dir, string id) { return IOPath.Combine(IOPath.Combine(dir, "conquistas"), "feitas_" + id + ".tsv"); }
  // --conquistas <jogo> <quantas>: processo curto que le da Steam as conquistas feitas. So com o jogo aberto, para a conta nunca mostrar um jogo que nao esta aberto.
  public static int Guardar(string dir, string id, string quantas) { uint ap; int n; if (!uint.TryParse(id, out ap) || ap == 0 || !int.TryParse(quantas, out n)) return 1; var l = new List<Feito>(); int r = Amigos.Feitas(ap, n, l); if (r != 0) return r; Directory.CreateDirectory(IOPath.Combine(dir, "conquistas")); Motor.Gravar(Arq(dir, id), Encoding.UTF8.GetBytes(string.Join("\n", l.Select(x => string.Join("\t", new[] { x.Chave, x.Quando.Ticks.ToString(), Um(x.Nome), Um(x.Des) })).ToArray()))); return 0; }
  static string Um(string s) { return Regex.Replace(s ?? "", @"\s+", " ").Trim(); }
  public static List<Feito> Perguntar(string dir, string id, int n) { if (!Amigos.SteamAberta || !Amigos.Rodar("--conquistas " + id + " " + n, 7000)) return null; try { return File.ReadAllLines(Arq(dir, id), Encoding.UTF8).Select(x => x.Split('\t')).Where(p => p.Length == 4).Select(p => new Feito { Chave = p[0], Quando = new DateTime(long.Parse(p[1])), Nome = p[2], Des = p[3] }).ToList(); } catch (IOException) { return null; } catch (FormatException) { return null; } }
  // A ultima conquista de verdade da conta, para o exemplo.
  public static Feito Ultima(string steam) {
    var p = Conquista.Pasta(steam); if (p == null) return null; Conquista m = null; string id = ""; try { foreach (var a in Directory.GetFiles(p, "*.json")) { var i = IOPath.GetFileNameWithoutExtension(a); if (!Regex.IsMatch(i, @"^\d+$")) continue; var c = Conquista.Lista(p, i).Where(x => x.Feita).OrderByDescending(x => x.Quando).FirstOrDefault(); if (c != null && (m == null || c.Quando > m.Quando)) { m = c; id = i; } } } catch (IOException) { } if (m == null) return null;
    var n = Conta(p, id) ?? new[] { 0, 0 }; return new Feito { Chave = "ultima", Id = id, Nome = m.Nome, Des = m.Des, Icone = m.Icone, Quantos = m.Quantos, Jogo = Contas.NomeDe(uint.Parse(id)), Tem = Math.Max(0, n[0]), Total = n[1], Quando = m.Quando };
  }
  // Com o jogo recem aberto, as imagens das conquistas que faltam ja ficam no PC: na hora do aviso, nada para baixar.
  public static void Adiantar(string dir, string steam, string id) {
    try { var s = IOPath.Combine(steam, @"appcache\stats\UserGameStatsSchema_" + id + ".bin"); if (!File.Exists(s)) return; var falta = Todas(Contas.Bytes(s)).Values.Select(x => x.Icone).Where(x => !string.IsNullOrEmpty(x) && !File.Exists(IOPath.Combine(IOPath.Combine(dir, "conquistas"), x))).Distinct().Take(300).ToList(); int erros = 0; foreach (var i in falta) { if (Imagem(dir, id, i) == null && ++erros > 4) return; Thread.Sleep(120); } } catch (Exception) { }
  }
  // Imagem da conquista, no endereco publico da Steam. So vao o numero do jogo e o da imagem.
  public static BitmapSource Imagem(string dir, string id, string icone) {
    if (!Regex.IsMatch(id ?? "", @"^\d{1,10}$") || !Regex.IsMatch(icone ?? "", @"^[0-9a-f]{40}\.(jpg|png)$")) return null;
    try {
      var p = IOPath.Combine(dir, "conquistas"); var a = IOPath.Combine(p, icone); if (!File.Exists(a)) { Directory.CreateDirectory(p); ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; var q = (HttpWebRequest)WebRequest.Create("https://cdn.cloudflare.steamstatic.com/steamcommunity/public/images/apps/" + id + "/" + icone); q.Timeout = q.ReadWriteTimeout = 4000; q.AllowAutoRedirect = false; var m = new MemoryStream(); using (var r = q.GetResponse()) using (var s = r.GetResponseStream()) { var b = new byte[32768]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > 2000000) return null; } } File.WriteAllBytes(a, m.ToArray()); }
      var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.DecodePixelWidth = 160; i.UriSource = new Uri(a); i.EndInit(); i.Freeze(); return i;
    } catch (Exception) { return null; } // sem internet: aparece o trofeu
  }

  public static byte[] Kv(Action<BinaryWriter> f) { var m = new MemoryStream(); f(new BinaryWriter(m)); return m.ToArray(); }
  public static void No(BinaryWriter w, byte t, string s) { w.Write(t); w.Write(Encoding.UTF8.GetBytes(s)); w.Write((byte)0); }
  public static void Fim(BinaryWriter w, int n) { while (n-- > 0) w.Write((byte)8); }
  public static IEnumerable<string> Testar(string pasta) {
    Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n; var st = IOPath.Combine(pasta, "steam_trofeu"); var p = IOPath.Combine(st, @"appcache\stats"); Directory.CreateDirectory(p);
    File.WriteAllBytes(IOPath.Combine(p, "UserGameStatsSchema_77.bin"), Kv(w => { No(w, 0, "77"); No(w, 1, "gamename"); w.Write(Encoding.UTF8.GetBytes("Jogo\0")); No(w, 0, "stats"); No(w, 0, "1"); No(w, 0, "bits"); foreach (var i in new[] { "0", "1", "2" }) { No(w, 0, i); No(w, 1, "name"); w.Write(Encoding.UTF8.GetBytes("ACH" + i + "\0")); No(w, 0, "display"); No(w, 0, "name"); No(w, 1, "english"); w.Write(Encoding.UTF8.GetBytes("Win " + i + "\0")); No(w, 1, "brazilian"); w.Write(Encoding.UTF8.GetBytes("Vitória " + i + "\0")); Fim(w, 1); Fim(w, 2); } Fim(w, 5); }));
    var arq = IOPath.Combine(st, "achievement_progress.json"); int seg = 0; Action<int> conta = n => { File.WriteAllText(arq, "[[77,{\"appid\":77,\"unlocked\":" + n + ",\"total\":3}],[7,{\"appid\":7,\"unlocked\":9,\"total\":9}]]"); File.SetLastWriteTimeUtc(arq, DateTime.UtcNow.AddSeconds(seg += 2)); }; var l = new List<Feito>(); int perguntas = 0; Func<int, List<Feito>> qual = n => { perguntas++; return l.Select(x => new Feito { Chave = x.Chave, Quando = x.Quando, Nome = x.Nome }).ToList(); };
    conta(1); l.Add(new Feito { Chave = "ACH0", Quando = DateTime.Now.AddDays(-9) }); var o = new Olheiro(st, st, "77", "Jogo", qual); yield return ok("conquista na tela: as antigas nao avisam", o.Passo().Count == 0 && o.Passo().Count == 0 && perguntas == 0);
    bool calmo = !o.Mudou(DateTime.Now); conta(2); l.Add(new Feito { Chave = "ACH1", Quando = DateTime.Now }); var ha = DateTime.Now; bool viuMudar = o.Mudou(ha), espera = !o.Mudou(ha.AddSeconds(1)) && o.Mudou(ha.AddSeconds(2.1)); var r = o.Passo(); yield return ok("conquista na tela: so trabalha quando o arquivo muda", calmo && viuMudar && espera && !o.Mudou(ha.AddSeconds(60))); yield return ok("conquista na tela: a nova avisa uma vez, com nome, jogo e total", r.Count == 1 && r[0].Nome == (Idioma.Qual == "pt" ? "Vitória 1" : "Win 1") && r[0].Jogo == "Jogo" && r[0].Tem == 2 && r[0].Total == 3 && !r[0].Tudo && o.Passo().Count == 0);
    conta(3); l.Add(new Feito { Chave = "ACH2", Quando = DateTime.Now.AddDays(-2) }); yield return ok("conquista na tela: a que veio de outro PC nao avisa", o.Passo().Count == 0); var o2 = new Olheiro(st, st, "77", "Jogo", null); conta(2); o2.Passo(); conta(3); r = o2.Passo(); yield return ok("conquista na tela: jogo com protecao avisa sem perguntar qual", r.Count == 1 && r[0].Nome == "Nova conquista" && r[0].Tudo);
    var o3 = new Olheiro(st, st, "88", "Jogo", qual); o3.Passo(); File.WriteAllText(arq, "lixo"); File.SetLastWriteTimeUtc(arq, DateTime.UtcNow.AddSeconds(seg += 2)); yield return ok("conquista na tela: arquivo estragado nao quebra", o3.Passo().Count == 0 && o.Passo().Count == 0 && Imagem(pasta, "77", "../x.jpg") == null && Guardar(pasta, "x", "1") == 1);
    int ruins = 0, lidos = 0; var de = IOPath.Combine(Programa.PastaSteam(), @"appcache\stats"); if (Directory.Exists(de)) foreach (var a in Directory.GetFiles(de, "UserGameStatsSchema_*.bin").Take(60)) { try { foreach (var x in Todas(Contas.Bytes(a)).Values) { lidos++; if (x.Nome == "") ruins++; } } catch (IOException) { } } foreach (var x in Platina.Testar(pasta, st)) yield return x; foreach (var x in LugarAviso.Testar(pasta)) yield return x; yield return ok("conquista na tela: le as dos jogos deste PC (" + lidos + ", sem nome " + ruins + ")", ruins * 20 <= lidos);
  }
}

partial class Inicio {
  partial class MenuJogo {
    Trofeus.Olheiro olheiro; bool olhando;
    // Fora da linha da tela: ler o arquivo e buscar a imagem nunca segura o jogo.
    void PassoTrofeu() {
      if (id == "" || olhando || olheiro != null && !olheiro.Mudou(DateTime.Now)) return; olhando = true; ThreadPool.QueueUserWorkItem(_ => { try {
        if (olheiro == null) { var st = SteamPasta(); bool prot = Mapa.Protegido(nome, null) || procs.Any(x => Mapa.Protegido(x, null)); olheiro = new Trofeus.Olheiro(st, Conquista.Pasta(st), id, titulo, prot ? (Func<int, List<Feito>>)null : n => Trofeus.Perguntar(dir, id, n)); var fi = new Thread(() => Trofeus.Adiantar(dir, st, id)) { IsBackground = true, Priority = ThreadPriority.Lowest }; fi.Start(); }
        foreach (var f0 in olheiro.Passo()) { var f = f0; if (!Trofeus.Ligado(dir)) continue; var t1 = DateTime.Now; var im = Trofeus.Imagem(dir, id, f.Icone); try { File.AppendAllText(IOPath.Combine(IOPath.Combine(dir, "conquistas"), "tempos.txt"), string.Format("{0:dd/MM HH:mm:ss} jogo {1}: arquivo da Steam {2:HH:mm:ss.fff}, percebi em {3:0} ms, nome em {4:0} ms, imagem em {5:0} ms\r\n", DateTime.Now, id, File.GetLastWriteTime(IOPath.Combine(olheiro.Pasta, "achievement_progress.json")), (olheiro.Viu - File.GetLastWriteTime(IOPath.Combine(olheiro.Pasta, "achievement_progress.json"))).TotalMilliseconds, (t1 - olheiro.Viu).TotalMilliseconds, (DateTime.Now - t1).TotalMilliseconds)); } catch (Exception) { } var ar = Inicio.AvisoConquista.ArteDe(id); var lu = LugarAviso.Ler(dir); rel.Dispatcher.BeginInvoke((Action)(() => PorTrofeu(f, im, lu, ar))); }
      } catch (Exception) { } finally { olhando = false; } });
    }
    void PorTrofeu(Feito f, BitmapSource im, string lugar, BitmapSource arte) { bool pl = f.Tudo && f.Total > 1; if (!aberto && TelaExclusiva()) { Toque.Tocar(pl ? "platina" : AvisoConquista.SomDe(f)); return; } double y = aberto ? 150 : fRecado != null ? 122 : 26; new AvisoConquista(f, im, y, true, lugar, arte).Mostrar(); if (pl) new AvisoConquista(AvisoConquista.DaPlatina(f), null, y, true, lugar, arte).Mostrar(); } // tela cheia exclusiva: so o som, para nao minimizar o jogo
  }
}
