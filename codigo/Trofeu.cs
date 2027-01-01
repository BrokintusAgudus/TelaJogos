// Conquistas em sincronia com a conta da Steam. O desenho do aviso fica em Aviso.cs.
// Quando: a Steam atualiza o total da conta neste PC 1 a 2 segundos depois da conquista. Qual: um processo
// curto pergunta a ela, so lendo.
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

class Feito
{
    public string Chave, Nome = "", Des = "", Icone = "", Jogo = "", Id = "", Grupo = "", Cabeca;
    public int Bit, Tipo = -1;
    public bool Feita, Oculta, Aos; /* Tipo e Cabeca: avisos do proprio app. Aos: ganha aos poucos, e a Steam
                                       tambem avisa no meio do caminho */
    public int Tem, Total;
    public double Quantos = -1;
    public DateTime Quando;
    public bool Rara
    {
        get {
            return Quantos > 0 && Quantos < 10;
        }
    }
    public bool Tudo
    {
        get {
            return Total > 0 && Tem >= Total;
        }
    }
}

static class Trofeus
{
    public class FilaDeAvisos
    {
        readonly Queue<Action> fila = new Queue<Action>();
        DateTime proximo;
        public bool Pendente { get { return fila.Count != 0; } }
        public void Guardar(Action aviso) { fila.Enqueue(aviso); }
        public void Retomar(DateTime agora, Func<bool> pode)
        {
            if (!Pendente || agora < proximo || !pode()) return;
            proximo = agora.AddSeconds(5);
            fila.Dequeue()();
        }
    }
    public static bool Ligado(string dir)
    {
        try
        {
            var a = IOPath.Combine(dir, "conquistas.txt");
            return !File.Exists(a) || File.ReadAllText(a).Trim() != "nao";
        }
        catch (IOException)
        {
            return true;
        }
    }
    static string Texto(Dictionary<string, object> d, string k)
    {
        object o;
        if (d == null || !d.TryGetValue(k, out o))
            return "";
        var s = o as string;
        if (s != null)
            return s;
        var v = o as Dictionary<string, object>;
        if (v == null)
            return "";
        foreach (var l in Linguas())
            if (v.TryGetValue(l, out o) && !string.IsNullOrWhiteSpace(o as string))
                return ((string)o).Trim();
        return "";
    }
    static string[] Linguas()
    {
        switch (Idioma.Qual)
        {
        case "pt":
            return new[] { "brazilian", "portuguese", "english" };
        case "es":
            return new[] { "latam", "spanish", "english" };
        case "fr":
            return new[] { "french", "english" };
        case "de":
            return new[] { "german", "english" };
        default:
            return new[] { "english" };
        }
    }
    // Todas as do jogo, pelo nome que a Steam usa por dentro.
    public static Dictionary<string, Feito> Todas(byte[] b)
    {
        var r = new Dictionary<string, Feito>();
        var o = Contas.Binario(b);
        if (o == null)
            return r;
        var raiz = Contas.Sub(o, "stats") != null
                       ? o
                       : o.Values.OfType<Dictionary<string, object>>().FirstOrDefault(
                             x => Contas.Sub(x, "stats") != null);
        if (raiz == null)
            return r;
        var jogo = Texto(raiz, "gamename");
        foreach (var g in Contas.Sub(raiz, "stats"))
        {
            var bits = Contas.Sub(g.Value as Dictionary<string, object>, "bits");
            if (bits != null)
                foreach (var x in bits)
                {
                    var d = Contas.Sub(x.Value as Dictionary<string, object>, "display");
                    if (d != null)
                    {
                        var ch = Texto(x.Value as Dictionary<string, object>, "name");
                        int bt;
                        int.TryParse(x.Key, out bt);
                        object oc;
                        d.TryGetValue("hidden", out oc);
                        r[ch] = new Feito { Grupo = g.Key,
                                            Bit = bt & 31,
                                            Oculta = oc != null && oc.ToString() == "1",
                                            Chave = ch,
                                            Nome = Texto(d, "name"),
                                            Des = Texto(d, "desc"),
                                            Icone = Texto(d, "icon"),
                                            Jogo = jogo,
                                            Aos = Contas.Sub(x.Value as Dictionary<string, object>,
                                                             "progress") != null ||
                                                  Contas.Sub(d, "progress") != null };
                    }
                }
        }
        return r;
    }

    // Total de feitas de um jogo, do resumo da conta. -1 = ainda nao esta la.
    public static int[] Conta(string pasta, string id)
    {
        try
        {
            using (var f = new FileStream(
                       IOPath.Combine(pasta, "achievement_progress.json"), FileMode.Open, FileAccess.Read,
                       FileShare.ReadWrite | FileShare.Delete)) using (var s = new StreamReader(f))
            {
                string texto = s.ReadToEnd();
                var m = Regex.Match(texto, "\"appid\":" + id + ",\"unlocked\":(\\d+),\"total\":(\\d+)");
                int feitas, total;
                if (m.Success && int.TryParse(m.Groups[1].Value, out feitas) &&
                    int.TryParse(m.Groups[2].Value, out total) && feitas <= total)
                    return new[] { feitas, total };
                // Alguns clientes mudam a ordem e os espaços entre os campos.
                var item = Regex.Match(texto, "\"appid\"\\s*:\\s*" + id + @"(?=\s*[,}])");
                if (item.Success)
                {
                    int inicio = texto.LastIndexOf('{', item.Index), fim = texto.IndexOf('}', item.Index);
                    if (inicio < 0 || fim < 0) return null;
                    var bloco = texto.Substring(inicio, fim - inicio);
                    if (int.TryParse(Regex.Match(bloco, "\"unlocked\"\\s*:\\s*(\\d+)").Groups[1].Value, out feitas) &&
                        int.TryParse(Regex.Match(bloco, "\"total\"\\s*:\\s*(\\d+)").Groups[1].Value, out total) &&
                        feitas <= total) return new[] { feitas, total };
                    return null;
                }
                return new[] { -1, 0 };
            }
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    // Dois caminhos. O rapido: a Steam anota o aviso dela na hora, com a imagem da conquista. O de reserva: o
    // total da conta, que chega logo depois.
    public class Olheiro
    {
        readonly string steam, id, jogo;
        string pasta;
        readonly DateTime inicio = DateTime.Now.AddSeconds(-1);
        DateTime proximaConta, dataConta;
        bool lerConta;
        string ArquivoConta()
        {
            var u = Regex.Match(pasta ?? "", @"[\\/]userdata[\\/](\d+)[\\/]", RegexOptions.IgnoreCase);
            return !u.Success ? null : IOPath.Combine(steam,
                @"appcache\stats\UserGameStats_" + u.Groups[1].Value + "_" + id + ".bin");
        }
        readonly Func<int, List<Feito>> qual;
        readonly EspiaSteam espia;
        int tinha = -2, total, jaDitas, semNome;
        DateTime avisoSemNome;
        // A Steam pode completar o nome depois de já termos mostrado o aumento no total.
        bool JaContada(Feito f)
        {
            if (semNome == 0 || f.Quando > avisoSemNome) return false;
            semNome--;
            ditas.Add(f.Chave);
            return true;
        }
        public DateTime Viu;
        public bool Rapido;
        Dictionary<string, Feito> nomes;
        DateTime data, desde;
        readonly HashSet<string> ditas = new HashSet<string>(); // qual: pergunta a Steam; null nos jogos com
                                                                // protecao, em que nem isso e feito
        public string Pasta
        {
            get {
                return pasta;
            }
        }
        public EspiaSteam Espia
        {
            get {
                return espia;
            }
        }
        public Olheiro(string s, string p, string i, string j, Func<int, List<Feito>> q)
        {
            steam = s;
            pasta = p;
            id = i;
            jogo = j;
            qual = q;
            espia = new EspiaSteam(s, i);
        }
        DateTime tentarNomes;
        public bool Piscou()
        {
            return DateTime.UtcNow >= tentarNomes && espia.Mudou();
        }
        // Olhada barata, sem acordar outra linha: so vale o trabalho completo quando o arquivo mudou. Se a
        // leitura nao deu certo (arquivo no meio da escrita, jogo ainda sem conquistas), tenta de novo a cada
        // 2 segundos.
        DateTime tentada = DateTime.MaxValue, tentouEm;
        public bool Mudou(DateTime agora)
        {
            if (id == "") return false;
            if (agora >= proximaConta)
            {
                proximaConta = agora.AddSeconds(2);
                if (pasta == null || ArquivoConta() != null)
                {
                    lerConta = true;
                    return true;
                }
            }
            if (pasta == null) return false;
            DateTime d;
            try
            {
                d = File.GetLastWriteTimeUtc(IOPath.Combine(pasta, "achievement_progress.json"));
            }
            catch (Exception)
            {
                return false;
            }
            if (tinha != -2 && d == data)
                return false;
            if (d == tentada && desde == DateTime.MinValue && (agora - tentouEm).TotalSeconds < 2)
                return false;
            tentada = d;
            tentouEm = agora;
            return true;
        }
        void LerNomes()
        {
            if (nomes != null)
                return;
            var sq = IOPath.Combine(steam, @"appcache\stats\UserGameStatsSchema_" + id + ".bin");
            try
            {
                if (File.Exists(sq))
                {
                    var l = Todas(Contas.Bytes(sq));
                    if (l.Count > 0) nomes = l;
                }
            }
            catch (IOException)
            {
            }
        } // lido uma vez, com o jogo abrindo
        // As feitas, do arquivo da conta neste PC. null = nao deu, e ai se pergunta a Steam.
        List<Feito> NoPC()
        {
            var t = nomes;
            var m = t == null ? null : EspiaSteam.Feitas(steam, pasta, id);
            if (m == null)
                return null;
            var l = new List<Feito>();
            foreach (var x in t.Values)
            {
                DateTime q;
                if (m.TryGetValue(x.Grupo + ":" + x.Bit, out q))
                    l.Add(new Feito { Chave = x.Chave, Quando = q, Nome = x.Nome, Des = x.Des });
            }
            return l;
        }
        void Completar(Feito f, int n, List<Conquista> ls)
        {
            Feito e;
            if (nomes != null && nomes.TryGetValue(f.Chave, out e))
            {
                f.Icone = e.Icone;
                if (e.Nome != "")
                    f.Nome = e.Nome;
                if (e.Des != "")
                    f.Des = e.Des;
            }
            f.Id = id;
            f.Jogo = jogo;
            f.Tem = Math.Max(1, n);
            f.Total = total;
            var q = ls.FirstOrDefault(z => z.Nome == f.Nome);
            if (q != null && q.Quantos > 0)
                f.Quantos = q.Quantos;
        }
        // O caminho rapido. Na duvida (ja feita, imagem repetida, conquista aos poucos) cala, e o outro
        // caminho decide.
        public List<Feito> NaHora(DateTime agora)
        {
            var r = new List<Feito>();
            if (nomes == null) LerNomes();
            if (nomes == null)
            {
                tentarNomes = DateTime.UtcNow.AddSeconds(2);
                return r;
            }
            var im = espia.Ler(agora);
            if (im.Count == 0)
                return r;
            Viu = DateTime.Now;
            var m = EspiaSteam.Feitas(steam, pasta, id);
            var ls = Conquista.Lista(pasta, id);
            foreach (var i in im)
            {
                var c = nomes.Values.Where(x => x.Icone == i).ToList();
                if (c.Count != 1 || c[0].Aos || ditas.Contains(c[0].Chave))
                    continue;
                DateTime q;
                if (m != null && m.TryGetValue(c[0].Grupo + ":" + c[0].Bit, out q) &&
                    Math.Abs((agora - q).TotalMinutes) > 3)
                    continue;
                var f = new Feito { Chave = c[0].Chave, Quando = agora };
                ditas.Add(f.Chave);
                jaDitas++;
                Completar(f, Math.Max(0, tinha) + jaDitas, ls);
                r.Add(f);
            }
            return r;
        }
        public List<Feito> Passo()
        {
            var r = new List<Feito>();
            if (id == "") return r;
            if (pasta == null)
            {
                pasta = Conquista.Pasta(steam);
                if (pasta == null)
                {
                    // Já observamos a ausência do resumo. A próxima leitura é uma mudança.
                    tinha = -1;
                    return r;
                }
            }
            // Os horários podem chegar antes do resumo da biblioteca.
            if (lerConta)
            {
                lerConta = false;
                LerNomes();
                var arq = ArquivoConta();
                var marca = arq == null ? dataConta : File.GetLastWriteTimeUtc(arq);
                if (marca != dataConta && nomes != null)
                {
                    var locais = NoPC();
                    if (locais != null && locais.Count != 0)
                    {
                        dataConta = marca;
                        var recentes = locais.Where(x => x.Quando >= inicio && x.Quando <= DateTime.Now.AddSeconds(2)
                            && !ditas.Contains(x.Chave)).OrderBy(x => x.Quando).ToList();
                        recentes.RemoveAll(JaContada);
                        if (recentes.Count > 0)
                        {
                            var lista = Conquista.Lista(pasta, id);
                            int numero = locais.Count - recentes.Count;
                            foreach (var x in recentes)
                            {
                                ditas.Add(x.Chave);
                                Completar(x, ++numero, lista);
                            }
                            Viu = DateTime.Now;
                            jaDitas += recentes.Count;
                            return recentes;
                        }
                    }
                }
            }
            var a = IOPath.Combine(pasta, "achievement_progress.json");
            var d = File.GetLastWriteTimeUtc(a);
            if (tinha != -2 && d == data)
                return r;
            LerNomes();
            var viu = DateTime.Now;
            var c = Conta(pasta, id);
            if (c == null)
            {
                if (tinha == -2 && !File.Exists(a))
                {
                    tinha = -1;
                    data = d;
                }
                return r;
            }
            if (c[0] < 0)
            {
                data = d;
                if (tinha == -2)
                    tinha = -1;
                return r;
            }
            total = c[1];
            int antes = tinha;
            if (antes == -2 || c[0] <= antes || c[0] == 0)
            {
                if (antes == -2 && c[0] > 0) jaDitas = Math.Max(0, jaDitas - c[0]);
                data = d;
                tinha = c[0];
                return r;
            }
            int novas = antes < 0 ? 1 : c[0] - antes;
            if (jaDitas >= novas)
            {
                jaDitas -= novas;
                data = d;
                tinha = c[0];
                desde = DateTime.MinValue;
                return r;
            } // todas ja apareceram pelo caminho rapido
            var l = NoPC();
            if (l != null && l.Count < c[0])
            {
                if (desde == DateTime.MinValue)
                    desde = DateTime.Now;
                if ((DateTime.Now - desde).TotalMilliseconds < 700)
                    return r;
                l = null;
            }
            desde = DateTime.MinValue;
            if (l == null && qual != null)
                l = qual(c[0]); // o arquivo da conta chega uns instantes depois do total
            Viu = viu;
            data = d;
            tinha = c[0];
            novas -= jaDitas;
            jaDitas = 0;
            bool sabe = l != null && l.Count >= c[0];
            if (l != null)
                r = l.Where(x => (DateTime.Now - x.Quando).TotalMinutes < 15 && !ditas.Contains(x.Chave))
                        .OrderByDescending(x => x.Quando)
                        .Take(Math.Min(novas, 6))
                        .OrderBy(x => x.Quando)
                        .ToList();
            if (r.Count == 0)
            {
                if ((antes < 0 && c[0] != 1) || sabe)
                    return r;
                semNome = novas;
                avisoSemNome = DateTime.Now;
                r.Add(new Feito { Chave = "?",
                                  Nome = novas == 1 ? "Nova conquista" : novas + " novas conquistas" });
            } // chegou de outro PC: nada. Sem saber qual: avisa assim mesmo
            var ls = Conquista.Lista(pasta, id);
            int n = c[0] - r.Count;
            foreach (var f in r)
            {
                if (f.Chave != "?")
                    ditas.Add(f.Chave);
                Completar(f, ++n, ls);
            }
            return r;
        }
    }
    static string Arq(string dir, string id)
    {
        return IOPath.Combine(IOPath.Combine(dir, "conquistas"), "feitas_" + id + ".tsv");
    }
    // --conquistas <jogo> <quantas>: processo curto que le da Steam as conquistas feitas. So com o jogo
    // aberto, para a conta nunca mostrar um jogo que nao esta aberto.
    public static int Guardar(string dir, string id, string quantas)
    {
        uint ap;
        int n;
        if (!uint.TryParse(id, out ap) || ap == 0 || !int.TryParse(quantas, out n))
            return 1;
        var l = new List<Feito>();
        int r = Amigos.Feitas(ap, n, l);
        if (r != 0)
            return r;
        Directory.CreateDirectory(IOPath.Combine(dir, "conquistas"));
        Motor.Gravar(Arq(dir, id),
                     Encoding.UTF8.GetBytes(string.Join(
                         "\n", l.Select(x => string.Join("\t", new[] { x.Chave, x.Quando.Ticks.ToString(),
                                                                       Um(x.Nome), Um(x.Des) }))
                                   .ToArray())));
        return 0;
    }
    static string Um(string s)
    {
        return Regex.Replace(s ?? "", @"\s+", " ").Trim();
    }
    public static List<Feito> Perguntar(string dir, string id, int n)
    {
        if (!Amigos.SteamAberta || !Amigos.Rodar("--conquistas " + id + " " + n, 7000))
            return null;
        try
        {
            return File.ReadAllLines(Arq(dir, id), Encoding.UTF8)
                .Select(x => x.Split('\t'))
                .Where(p => p.Length == 4)
                .Select(p => new Feito { Chave = p[0], Quando = new DateTime(long.Parse(p[1])), Nome = p[2],
                                         Des = p[3] })
                .ToList();
        }
        catch (IOException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
    }
    // A ultima conquista de verdade da conta, para o exemplo.
    public static Feito Ultima(string steam)
    {
        var p = Conquista.Pasta(steam);
        if (p == null)
            return null;
        Conquista m = null;
        string id = "";
        try
        {
            foreach (var a in Directory.GetFiles(p, "*.json"))
            {
                var i = IOPath.GetFileNameWithoutExtension(a);
                if (!Regex.IsMatch(i, @"^\d+$"))
                    continue;
                var c = Conquista.Lista(p, i)
                            .Where(x => x.Feita)
                            .OrderByDescending(x => x.Quando)
                            .FirstOrDefault();
                if (c != null && (m == null || c.Quando > m.Quando))
                {
                    m = c;
                    id = i;
                }
            }
        }
        catch (IOException)
        {
        }
        if (m == null)
            return null;
        var n = Conta(p, id) ?? new[] { 0, 0 };
        return new Feito { Chave = "ultima",
                           Id = id,
                           Nome = m.Nome,
                           Des = m.Des,
                           Icone = m.Icone,
                           Quantos = m.Quantos,
                           Jogo = Contas.NomeDe(uint.Parse(id)),
                           Tem = Math.Max(0, n[0]),
                           Total = n[1],
                           Quando = m.Quando };
    }
    // Com o jogo recem aberto, as imagens das conquistas que faltam ja ficam no PC: na hora do aviso, nada
    // para baixar.
    public static void Adiantar(string dir, string steam, string id)
    {
        try
        {
            var s = IOPath.Combine(steam, @"appcache\stats\UserGameStatsSchema_" + id + ".bin");
            if (!File.Exists(s))
                return;
            var falta = Todas(Contas.Bytes(s))
                            .Values.Select(x => x.Icone)
                            .Where(x => !string.IsNullOrEmpty(x) &&
                                        !File.Exists(IOPath.Combine(IOPath.Combine(dir, "conquistas"), x)))
                            .Distinct()
                            .Take(300)
                            .ToList();
            int erros = 0;
            foreach (var i in falta)
            {
                if (Imagem(dir, id, i) == null && ++erros > 4)
                    return;
                Thread.Sleep(120);
            }
        }
        catch (Exception)
        {
        }
    }
    // Imagem da conquista, no endereco publico da Steam. So vao o numero do jogo e o da imagem.
    public static BitmapSource Imagem(string dir, string id, string icone, bool soDaqui = false)
    { // soDaqui: na hora do aviso nao se espera a internet
        if (!Regex.IsMatch(id ?? "", @"^\d{1,10}$") ||
            !Regex.IsMatch(icone ?? "", @"^[0-9a-f]{40}\.(jpg|png)$"))
            return null;
        try
        {
            var p = IOPath.Combine(dir, "conquistas");
            var a = IOPath.Combine(p, icone);
            if (!File.Exists(a))
            {
                if (soDaqui)
                    return null;
                Directory.CreateDirectory(p);
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                var q = (HttpWebRequest)WebRequest.Create(
                    "https://cdn.cloudflare.steamstatic.com/steamcommunity/public/images/apps/" + id + "/" +
                    icone);
                q.Timeout = q.ReadWriteTimeout = 4000;
                q.AllowAutoRedirect = false;
                var m = new MemoryStream();
                using (var r = q.GetResponse()) using (var s = r.GetResponseStream())
                {
                    var b = new byte[32768];
                    int n;
                    while ((n = s.Read(b, 0, b.Length)) > 0)
                    {
                        m.Write(b, 0, n);
                        if (m.Length > 2000000)
                            return null;
                    }
                }
                File.WriteAllBytes(a, m.ToArray());
            }
            var i = new BitmapImage();
            i.BeginInit();
            i.CacheOption = BitmapCacheOption.OnLoad;
            i.DecodePixelWidth = 160;
            i.UriSource = new Uri(a);
            i.EndInit();
            i.Freeze();
            return i;
        }
        catch (Exception)
        {
            return null;
        } // sem internet: aparece o trofeu
    }

    public static byte[] Kv(Action<BinaryWriter> f)
    {
        var m = new MemoryStream();
        f(new BinaryWriter(m));
        return m.ToArray();
    }
    public static void No(BinaryWriter w, byte t, string s)
    {
        w.Write(t);
        w.Write(Encoding.UTF8.GetBytes(s));
        w.Write((byte)0);
    }
    public static void Fim(BinaryWriter w, int n)
    {
        while (n-- > 0)
            w.Write((byte)8);
    }
    static IEnumerable<string> TestarNaHora(string pasta)
    {
        Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var fila = new FilaDeAvisos();
        var agora = DateTime.UtcNow;
        string vistos = "";
        fila.Guardar(() => vistos += "A");
        fila.Guardar(() => vistos += "B");
        fila.Retomar(agora, () => false);
        bool ficou = vistos == "";
        fila.Retomar(agora, () => true);
        fila.Retomar(agora.AddSeconds(1), () => true);
        bool primeiro = vistos == "A";
        fila.Retomar(agora.AddSeconds(5), () => true);
        fila.Retomar(agora.AddSeconds(10), () => true);
        yield return ok("tela exclusiva guarda os avisos até o menu e exibe cada um uma vez",
                        ficou && primeiro && vistos == "AB" && !fila.Pendente);
        var st = IOPath.Combine(pasta, "steam_hora");
        var p = IOPath.Combine(st, @"appcache\stats");
        var cx = IOPath.Combine(st, @"userdata\5\config\librarycache");
        foreach (var z in new[] { p, cx, IOPath.Combine(st, "logs") })
            Directory.CreateDirectory(z);
        Func<int, string> img = i => new string((char)('a' + i), 40) + ".jpg";
        Action<BinaryWriter, string, string> tx = (w, k, v) =>
        {
            No(w, 1, k);
            w.Write(Encoding.UTF8.GetBytes(v + "\0"));
        };
        Action<BinaryWriter, string, int> nu = (w, k, v) =>
        {
            No(w, 2, k);
            w.Write(v);
        };
        File.WriteAllBytes(IOPath.Combine(p, "UserGameStatsSchema_77.bin"),
                           Kv(w =>
                              {
                                  No(w, 0, "77");
                                  tx(w, "gamename", "Jogo");
                                  No(w, 0, "stats");
                                  No(w, 0, "1");
                                  No(w, 0, "bits");
                                  for (int i = 0; i < 4; i++)
                                  {
                                      No(w, 0, i.ToString());
                                      tx(w, "name", "ACH" + i);
                                      if (i == 3)
                                      {
                                          No(w, 0, "progress");
                                          nu(w, "max_val", 9);
                                          Fim(w, 1);
                                      }
                                      No(w, 0, "display");
                                      No(w, 0, "name");
                                      tx(w, "english", "Win " + i);
                                      Fim(w, 1);
                                      tx(w, "icon", img(i));
                                      Fim(w, 2);
                                  }
                                  Fim(w, 5);
                              }));
        Action<int[]> conta = l => File.WriteAllBytes(
            IOPath.Combine(p, "UserGameStats_5_77.bin"),
            Kv(w =>
               {
                   No(w, 0, "cache");
                   nu(w, "crc", 1);
                   No(w, 0, "1");
                   nu(w, "data", 1);
                   No(w, 0, "AchievementTimes");
                   foreach (var i in l)
                       nu(w, i.ToString(),
                          (int)(DateTime.UtcNow.AddHours(i == 0 ? -90 : 0) - new DateTime(1970, 1, 1))
                              .TotalSeconds);
                   Fim(w, 4);
               }));
        var arq = IOPath.Combine(cx, "achievement_progress.json");
        int seg = 0;
        Action<int> soma = n =>
        {
            File.WriteAllText(arq, "[[77,{\"appid\":77,\"unlocked\":" + n + ",\"total\":4}]]");
            File.SetLastWriteTimeUtc(arq, DateTime.UtcNow.AddSeconds(seg += 2));
        };
        var lg = IOPath.Combine(st, @"logs\webhelper.txt");
        File.WriteAllText(lg, "x\r\n");
        Action<int> avisa = i =>
        {
            var h = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] ";
            File.AppendAllText(
                lg, h + "CreatingPopup name:notificationtoasts_uid77-1_uid2 (0, 0) 566.00x140.00: url\r\n" +
                        h + "request:https://x/clientassets/achievements/77/" + img(i) + "\r\n");
        };
        conta(new[] { 0 });
        soma(1);
        int perguntas = 0;
        var o = new Olheiro(st, cx, "77", "Jogo",
                            n =>
                            {
                                perguntas++;
                                return null;
                            });
        o.Passo();
        avisa(1);
        var r = o.Piscou() ? o.NaHora(DateTime.Now) : new List<Feito>();
        bool nome =
            r.Count == 1 && r[0].Nome == "Win 1" && r[0].Tem == 2 && r[0].Total == 4 && r[0].Icone == img(1);
        conta(new[] { 0, 1 });
        soma(2);
        yield return ok("conquista na hora: avisa com a Steam, e o total que chega depois nao repete",
                        nome && o.Passo().Count == 0 && perguntas == 0);
        avisa(0);
        bool velha = o.NaHora(DateTime.Now).Count == 0;
        avisa(3);
        bool aos = o.NaHora(DateTime.Now).Count == 0;
        avisa(1);
        yield return ok("conquista na hora: ja feita, repetida ou no meio do caminho nao avisa",
                        velha && aos && o.NaHora(DateTime.Now).Count == 0);
        soma(3);
        bool calou = o.Passo().Count == 0 && o.Mudou(DateTime.Now);
        conta(new[] { 0, 1, 3 });
        r = o.Passo();
        yield return ok("conquista na hora: sem o aviso da Steam, o total resolve sem perguntar",
                        calou && r.Count == 1 && r[0].Nome == "Win 3" && r[0].Tem == 3 && perguntas == 0);
        o.Espia.Largar();
        File.Delete(arq);
        File.Delete(lg);
        conta(new[] { 0 });
        var novo = new Olheiro(st, null, "77", "Metal Gear (simulado)", null);
        bool espera = novo.Mudou(DateTime.Now) && novo.Passo().Count == 0;
        soma(1);
        var depois = DateTime.Now.AddSeconds(3);
        bool obteve = novo.Mudou(depois) && novo.Passo().Count == 0 && novo.Pasta == cx;
        conta(new[] { 0, 2 });
        File.SetLastWriteTimeUtc(IOPath.Combine(p, "UserGameStats_5_77.bin"), DateTime.UtcNow.AddSeconds(5));
        r = novo.Mudou(depois.AddSeconds(3)) ? novo.Passo() : new List<Feito>();
        soma(2);
        yield return ok("Steam criada durante a partida, horário antes do resumo e sem duplicação",
                        espera && obteve && r.Count == 1 && r[0].Nome == "Win 2" && novo.Passo().Count == 0);
        avisa(1);
        yield return ok("Steam cria o log depois do jogo e o primeiro aviso aparece",
                        novo.Piscou() && novo.NaHora(DateTime.Now).Count == 1);
        novo.Espia.Largar();
        File.Delete(arq);
        var estreia = new Olheiro(st, null, "99", "Novo", null);
        estreia.Passo();
        File.WriteAllText(arq, "[[99,{\"appid\":99,\"unlocked\":1,\"total\":9}]]");
        File.SetLastWriteTimeUtc(arq, DateTime.UtcNow.AddSeconds(30));
        yield return ok("primeira conquista do jogo sem catálogo avisa só uma vez",
                        estreia.Passo().Count == 1 && estreia.Passo().Count == 0);
        estreia.Espia.Largar();
        File.WriteAllText(arq, "[[99,{\"total\": 9, \"appid\": 99, \"unlocked\": 2}]]");
        yield return ok("Steam com campos reordenados não confunde o jogo",
                        Conta(cx, "99").SequenceEqual(new[] { 2, 9 }) && Conta(cx, "9")[0] == -1);
    }
    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var st = IOPath.Combine(pasta, "steam_trofeu");
        var p = IOPath.Combine(st, @"appcache\stats");
        Directory.CreateDirectory(p);
        File.WriteAllBytes(IOPath.Combine(p, "UserGameStatsSchema_77.bin"),
                           Kv(w =>
                              {
                                  No(w, 0, "77");
                                  No(w, 1, "gamename");
                                  w.Write(Encoding.UTF8.GetBytes("Jogo\0"));
                                  No(w, 0, "stats");
                                  No(w, 0, "1");
                                  No(w, 0, "bits");
                                  foreach (var i in new[] { "0", "1", "2" })
                                  {
                                      No(w, 0, i);
                                      No(w, 1, "name");
                                      w.Write(Encoding.UTF8.GetBytes("ACH" + i + "\0"));
                                      No(w, 0, "display");
                                      No(w, 0, "name");
                                      No(w, 1, "english");
                                      w.Write(Encoding.UTF8.GetBytes("Win " + i + "\0"));
                                      No(w, 1, "brazilian");
                                      w.Write(Encoding.UTF8.GetBytes("Vitória " + i + "\0"));
                                      Fim(w, 1);
                                      Fim(w, 2);
                                  }
                                  Fim(w, 5);
                              }));
        var arq = IOPath.Combine(st, "achievement_progress.json");
        int seg = 0;
        Action<int> conta = n =>
        {
            File.WriteAllText(arq, "[[77,{\"appid\":77,\"unlocked\":" + n +
                                       ",\"total\":3}],[7,{\"appid\":7,\"unlocked\":9,\"total\":9}]]");
            File.SetLastWriteTimeUtc(arq, DateTime.UtcNow.AddSeconds(seg += 2));
        };
        var l = new List<Feito>();
        int perguntas = 0;
        Func<int, List<Feito>> qual = n =>
        {
            perguntas++;
            return l.Select(x => new Feito { Chave = x.Chave, Quando = x.Quando, Nome = x.Nome }).ToList();
        };
        conta(1);
        l.Add(new Feito { Chave = "ACH0", Quando = DateTime.Now.AddDays(-9) });
        var o = new Olheiro(st, st, "77", "Jogo", qual);
        yield return ok("conquista na tela: as antigas nao avisam",
                        o.Passo().Count == 0 && o.Passo().Count == 0 && perguntas == 0);
        bool calmo = !o.Mudou(DateTime.Now);
        conta(2);
        l.Add(new Feito { Chave = "ACH1", Quando = DateTime.Now });
        var ha = DateTime.Now;
        bool viuMudar = o.Mudou(ha), espera = !o.Mudou(ha.AddSeconds(1)) && o.Mudou(ha.AddSeconds(2.1));
        var r = o.Passo();
        yield return ok("conquista na tela: so trabalha quando o arquivo muda",
                        calmo && viuMudar && espera && !o.Mudou(ha.AddSeconds(60)));
        yield return ok("conquista na tela: a nova avisa uma vez, com nome, jogo e total",
                        r.Count == 1 && r[0].Nome == (Idioma.Qual == "pt" ? "Vitória 1" : "Win 1") &&
                            r[0].Jogo == "Jogo" && r[0].Tem == 2 && r[0].Total == 3 && !r[0].Tudo &&
                            o.Passo().Count == 0);
        conta(3);
        l.Add(new Feito { Chave = "ACH2", Quando = DateTime.Now.AddDays(-2) });
        yield return ok("conquista na tela: a que veio de outro PC nao avisa", o.Passo().Count == 0);
        var o2 = new Olheiro(st, st, "77", "Jogo", null);
        conta(2);
        o2.Passo();
        conta(3);
        r = o2.Passo();
        yield return ok("conquista na tela: jogo com protecao avisa sem perguntar qual",
                        r.Count == 1 && r[0].Nome == "Nova conquista" && r[0].Tudo);
        var o3 = new Olheiro(st, st, "88", "Jogo", qual);
        o3.Passo();
        File.WriteAllText(arq, "lixo");
        File.SetLastWriteTimeUtc(arq, DateTime.UtcNow.AddSeconds(seg += 2));
        yield return ok("conquista na tela: arquivo estragado nao quebra",
                        o3.Passo().Count == 0 && o.Passo().Count == 0 &&
                            Imagem(pasta, "77", "../x.jpg") == null && Guardar(pasta, "x", "1") == 1);
        int ruins = 0, lidos = 0;
        var de = IOPath.Combine(Programa.PastaSteam(), @"appcache\stats");
        if (Directory.Exists(de))
            foreach (var a in Directory.GetFiles(de, "UserGameStatsSchema_*.bin").Take(60))
            {
                try
                {
                    foreach (var x in Todas(Contas.Bytes(a)).Values)
                    {
                        lidos++;
                        if (x.Nome == "")
                            ruins++;
                    }
                }
                catch (IOException)
                {
                }
            }
        foreach (var x in Platina.Testar(pasta, st))
            yield return x;
        foreach (var x in LugarAviso.Testar(pasta))
            yield return x;
        foreach (var x in EspiaSteam.Testar(pasta))
            yield return x;
        foreach (var x in Proprio.Testar(pasta))
            yield return x;
        foreach (var x in TestarNaHora(pasta))
            yield return x;
        yield return ok("conquista na tela: le as dos jogos deste PC (" + lidos + ", sem nome " + ruins + ")",
                        ruins * 20 <= lidos);
    }
}

partial class Inicio
{
    partial class MenuJogo
    {
        Trofeus.Olheiro olheiro;
        bool olhando;
        // Fora da linha da tela: ler o arquivo e buscar a imagem nunca segura o jogo.
        void PassoTrofeu()
        {
            if (id == "" || olhando || olheiro != null && !olheiro.Mudou(DateTime.Now))
                return;
            olhando = true;
            ThreadPool.QueueUserWorkItem(
                _ =>
                {
                    try
                    {
                        if (olheiro == null)
                        {
                            var st = SteamPasta();
                            bool prot = Mapa.Protegido(nome, null) || procs.Any(x => Mapa.Protegido(x, null));
                            olheiro = new Trofeus.Olheiro(st, Conquista.Pasta(st), id, titulo,
                                                          prot ? (Func<int, List<Feito>>)null
                                                               : n => Trofeus.Perguntar(dir, id, n));
                            var fi = new Thread(() =>
                                                {
                                                    Inicio.AvisoConquista.Preparar(id);
                                                    Trofeus.Adiantar(dir, st, id);
                                                }) { IsBackground = true, Priority = ThreadPriority.Lowest };
                            fi.Start();
                        }
                        foreach (var f in olheiro.Passo())
                            PorFeito(f, false);
                    }
                    catch (Exception)
                    {
                    }
                    finally
                    {
                        olhando = false;
                    }
                });
        }
        // A Steam acabou de por o aviso dela: o nosso sai junto.
        void PiscoTrofeu()
        {
            if (olheiro == null || olhando || !olheiro.Piscou())
                return;
            olhando = true;
            ThreadPool.QueueUserWorkItem(
                _ =>
                {
                    try
                    {
                        foreach (var f in olheiro.NaHora(DateTime.Now))
                            PorFeito(f, true);
                    }
                    catch (Exception)
                    {
                    }
                    finally
                    {
                        olhando = false;
                    }
                });
        }
        void PorFeito(Feito f, bool rapido)
        {
            if (!Trofeus.Ligado(dir))
                return;
            var viu = olheiro.Viu;
            var im = Trofeus.Imagem(dir, id, f.Icone, true);
            var lu = LugarAviso.Ler(dir);
            double w = olheiro.Espia.Larg, h = olheiro.Espia.Alto;
            DateTime nota;
            try
            {
                nota = File.GetLastWriteTime(
                    rapido ? IOPath.Combine(SteamPasta(), @"logs\webhelper.txt")
                           : IOPath.Combine(olheiro.Pasta, "achievement_progress.json"));
            }
            catch (Exception)
            {
                nota = viu;
            }
            rel.Dispatcher.BeginInvoke(
                (Action)(() => PorTrofeu(f, im, lu, w, h,
                                         () =>
                                         {
                                             var fim = DateTime.Now;
                                             ThreadPool.QueueUserWorkItem(
                                                 _ =>
                                                 {
                                                     try
                                                     {
                                                         File.AppendAllText(
                                                             IOPath.Combine(IOPath.Combine(dir, "conquistas"),
                                                                            "tempos.txt"),
                                                             string.Format(
                                                                 "{0:dd/MM HH:mm:ss} jogo {1}: {2}, a " +
                                                                 "Steam anotou {3:HH:mm:ss.fff}, percebi " +
                                                                 "em {4:0} ms, na tela em {5:0} ms\r\n",
                                                                 fim, id, rapido ? "na hora" : "pelo total",
                                                                 nota, (viu - nota).TotalMilliseconds,
                                                                 (fim - nota).TotalMilliseconds));
                                                     }
                                                     catch (Exception)
                                                     {
                                                     }
                                                 });
                                         })));
        }
        readonly Trofeus.FilaDeAvisos trofeusPendentes = new Trofeus.FilaDeAvisos();
        bool PodeMostrarTrofeu()
        {
            if (aberto) return fundo != null && fundo.IsVisible;
            var frente = Janelas.GetForegroundWindow();
            return frente != IntPtr.Zero && !Janelas.IsIconic(frente) &&
                   (frente == jogoVisto || DoJogo(frente)) && !TelaExclusiva();
        }
        void RetomarTrofeu()
        {
            if (trofeusPendentes.Pendente)
                trofeusPendentes.Retomar(DateTime.UtcNow, PodeMostrarTrofeu);
        }
        void PorTrofeu(Feito f, BitmapSource im, string lugar, double w, double h, Action surgiu)
        {
            if (!trofeusPendentes.Pendente && PodeMostrarTrofeu())
            {
                MostrarTrofeu(f, im, lugar, w, h, surgiu, true);
                return;
            }
            // Não abrir janela sobre tela exclusiva nem sobre outro aplicativo.
            trofeusPendentes.Guardar(() => MostrarTrofeu(f, im, lugar, 0, 0, surgiu, false));
            Toque.Tocar(f.Tudo && f.Total > 1 ? "platina" : AvisoConquista.SomDe(f));
        }
        void MostrarTrofeu(Feito f, BitmapSource im, string lugar, double w, double h, Action surgiu, bool som)
        {
            bool pl = f.Tudo && f.Total > 1;
            double y = aberto ? 150 : fRecado != null ? 122 : 26;
            new AvisoConquista(f, im, y, som, lugar) { SteamL = w, SteamA = h, Surgiu = surgiu }.Mostrar();
            if (pl)
                new AvisoConquista(AvisoConquista.DaPlatina(f), null, y, som, lugar) { SteamL = w,
                                                                                        SteamA = h }
                    .Mostrar();
        }
    }
}
