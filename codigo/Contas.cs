// Jogos que a pessoa ja tem nas lojas e ainda nao instalou. Le so as listas que a Steam e a Epic deixam neste
// PC: nao pede senha, nao usa a internet e quem baixa e a propria loja.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

class Titulo
{
    public string Nome, Id, Loja, Instalar, Capa, Fundo; /* enderecos das artes, quando a loja guarda no PC */
    public int Min;
}

static class Contas
{
    // --- formato binario da Steam ---
    class Leitor
    {
        public byte[] B;
        public int P;
        public string[] Tab;
        public uint U()
        {
            var v = BitConverter.ToUInt32(B, P);
            P += 4;
            return v;
        }
        public string S()
        {
            int i = Array.IndexOf(B, (byte)0, P);
            if (i < 0)
                throw new InvalidDataException();
            var s = Encoding.UTF8.GetString(B, P, i - P);
            P = i + 1;
            return s;
        }
        public Dictionary<string, object> Bloco(int fundo)
        {
            if (fundo > 60)
                throw new InvalidDataException();
            var r = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            while (true)
            {
                byte t = B[P++];
                if (t == 8)
                    return r;
                string k;
                if (Tab == null)
                    k = S();
                else
                {
                    uint i = U();
                    if (i >= Tab.Length)
                        throw new InvalidDataException();
                    k = Tab[i];
                }
                if (t == 0)
                    r[k] = Bloco(fundo + 1);
                else if (t == 1)
                    r[k] = S();
                else if (t == 2 || t == 3 || t == 4 || t == 6)
                    r[k] = U();
                else if (t == 7 || t == 10)
                {
                    r[k] = BitConverter.ToUInt64(B, P);
                    P += 8;
                }
                else
                    throw new InvalidDataException();
            }
        }
        public string[] Tabela(int n)
        {
            if (n < 0 || n > B.Length)
                throw new InvalidDataException();
            var r = new string[n];
            for (int i = 0; i < n; i++)
                r[i] = S();
            return r;
        }
    }
    static bool Estragado(Exception e)
    {
        return e is InvalidDataException || e is IndexOutOfRangeException || e is ArgumentException ||
               e is OverflowException;
    }
    public static Dictionary<string, object> Binario(byte[] b)
    {
        try
        {
            return new Leitor { B = b }.Bloco(0);
        }
        catch (Exception e)
        {
            if (!Estragado(e))
                throw;
            return null;
        }
    }
    public static Dictionary<string, object> Sub(Dictionary<string, object> d, string k)
    {
        object o;
        return d != null && d.TryGetValue(k, out o) ? o as Dictionary<string, object> : null;
    }
    static void Guardar(uint id, Dictionary<string, object> o, Dictionary<uint, string> r)
    {
        var c = Sub(Sub(o, "appinfo") ?? o, "common");
        object t, n, e;
        if (c == null || !c.TryGetValue("type", out t) || !c.TryGetValue("name", out n))
            return;
        if ("game".Equals(t as string, StringComparison.OrdinalIgnoreCase) &&
            !(c.TryGetValue("releasestate", out e) &&
              !"released".Equals(e as string, StringComparison.OrdinalIgnoreCase)))
            r[id] = Regex.Replace(n as string ?? "", "[®™]", "").Trim();
        object cs;
        if (r.ContainsKey(id))
        {
            lock (suporte) suporte[id] =
                c.TryGetValue("controller_support", out cs) ? (cs as string ?? "").ToLowerInvariant() : "";
            var gs = Sub(c, "genres");
            if (gs != null)
            {
                var gl = new List<string>();
                foreach (var gv in gs.Values)
                {
                    string gn;
                    if (NOMES_GENERO.TryGetValue(Convert.ToString(gv), out gn) && !gl.Contains(gn))
                        gl.Add(gn);
                }
                if (gl.Count > 0)
                    lock (generos) generos[id] = gl;
            }
        }
    }
    static readonly Dictionary<string, string> NOMES_GENERO = new Dictionary<string, string> {
        { "1", "Ação" },       { "2", "Estratégia" }, { "3", "RPG" },      { "4", "Casual" },
        { "9", "Corrida" },    { "18", "Esportes" },  { "23", "Indie" },   { "25", "Aventura" },
        { "28", "Simulação" }, { "29", "MMO" }
    };
    static readonly Dictionary<uint, List<string>> generos = new Dictionary<uint, List<string>>();
    public static List<string> Generos(string id)
    {
        uint n;
        NumeroDe("x");
        List<string> g;
        lock (generos) return uint.TryParse(id, out n) && generos.TryGetValue(n, out g) ? g : new List<string>();
    }
    // Le as colecoes criadas pela pessoa na propria Steam (arquivo local, sem senha).
    public static List<KeyValuePair<string, List<uint>>> ColecoesSteam(string raiz)
    {
        var r = new List<KeyValuePair<string, List<uint>>>();
        if (string.IsNullOrEmpty(raiz))
            return r;
        try
        {
            var ud = Path.Combine(raiz, "userdata");
            if (!Directory.Exists(ud))
                return r;
            var arqs = Directory.GetDirectories(ud)
                           .Select(d => Path.Combine(d, @"config\cloudstorage\cloud-storage-namespace-1.json"))
                           .Where(File.Exists)
                           .OrderByDescending(f => new FileInfo(f).Length)
                           .ToList();
            if (arqs.Count == 0)
                return r;
            var js = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 8000000 };
            var root = js.DeserializeObject(File.ReadAllText(arqs[0], Encoding.UTF8)) as object[];
            if (root == null)
                return r;
            foreach (var par in root.OfType<object[]>())
            {
                if (par.Length < 2)
                    continue;
                var k = par[0] as string ?? "";
                if (!k.StartsWith("user-collections.", StringComparison.OrdinalIgnoreCase) ||
                    k == "user-collections.favorite" || k == "user-collections.hidden")
                    continue;
                var meta = par[1] as Dictionary<string, object>;
                if (meta == null)
                    continue;
                object del, val;
                if (meta.TryGetValue("is_deleted", out del) && del is bool && (bool)del)
                    continue;
                if (!meta.TryGetValue("value", out val) || !(val is string))
                    continue;
                var obj = js.DeserializeObject((string)val) as Dictionary<string, object>;
                if (obj == null)
                    continue;
                object nm, add;
                if (!obj.TryGetValue("name", out nm) || !(nm is string) || !obj.TryGetValue("added", out add))
                    continue;
                var ids = new List<uint>();
                var arr = add as object[];
                if (arr != null)
                    foreach (var x in arr)
                    {
                        uint u;
                        if (uint.TryParse(Convert.ToString(x), out u) && u > 0)
                            ids.Add(u);
                    }
                if (ids.Count > 0)
                    r.Add(new KeyValuePair<string, List<uint>>((string)nm, ids));
            }
        }
        catch (Exception)
        {
        }
        return r.OrderByDescending(x => x.Value.Count).ToList();
    }
    static readonly Dictionary<uint, string> suporte = new Dictionary<uint, string>();
    // O que a loja diz do jogo: "full", "partial", "" (nada) ou null (jogo que a Steam deste PC nao conhece).
    public static string Suporte(string id)
    {
        uint n;
        NumeroDe("x");
        string s;
        lock (suporte) return uint.TryParse(id, out n) && suporte.TryGetValue(n, out s) ? s : null;
    }
    // Nomes dos jogos: pasta nova (256 arquivos) ou arquivo unico das versoes anteriores.
    public static void Nomes(byte[] b, Dictionary<uint, string> r)
    {
        if (b.Length < 44)
            return;
        int v = b[0];
        var l = new Leitor { B = b };
        if (v >= 0x2A)
        {
            int n = BitConverter.ToInt32(b, 16), so = BitConverter.ToInt32(b, 20),
                ns = BitConverter.ToInt32(b, 24), sl = BitConverter.ToInt32(b, 28),
                dl = BitConverter.ToInt32(b, 32);
            if (44L + so + sl + dl != b.Length || so < 0 || sl < 0)
                return;
            l.P = 44 + so;
            l.Tab = l.Tabela(ns);
            int ini = 44 + so + sl;
            for (int i = 0; i < n && 44 + 80 * (i + 1) <= 44 + so; i++)
            {
                uint id = BitConverter.ToUInt32(b, 44 + 80 * i);
                long p = ini + (long)BitConverter.ToUInt32(b, 48 + 80 * i) + 20;
                if (p >= b.Length)
                    continue;
                l.P = (int)p;
                try
                {
                    Guardar(id, l.Bloco(0), r);
                }
                catch (Exception e)
                {
                    if (!Estragado(e))
                        throw;
                }
            }
            return;
        }
        int cab = v >= 0x28 ? 60 : 40, q = 8;
        if (v >= 0x29)
        {
            l.P = (int)BitConverter.ToInt64(b, 8);
            l.Tab = l.Tabela((int)l.U());
            q = 16;
        }
        while (q + 8 <= b.Length)
        {
            uint id = BitConverter.ToUInt32(b, q);
            if (id == 0)
                break;
            long tam = BitConverter.ToUInt32(b, q + 4);
            l.P = q + 8 + cab;
            try
            {
                Guardar(id, l.Bloco(0), r);
            }
            catch (Exception e)
            {
                if (!Estragado(e))
                    throw;
            }
            if (q + 8 + tam > b.Length)
                break;
            q += 8 + (int)tam;
        }
    }
    // Numeros dos jogos cobertos pelas licencas ativas.
    public static HashSet<uint> Licencas(byte[] b)
    {
        var r = new HashSet<uint>();
        var l = new Leitor { B = b, P = 8 };
        int cab = 24 + (b[0] >= 0x28 ? 8 : 0);
        while (l.P + 4 <= b.Length)
        {
            uint id = l.U();
            if (id == 0xffffffff)
                break;
            l.P += cab;
            var o = l.Bloco(0);
            o = Sub(o, id.ToString()) ?? o;
            object st;
            if (id == 0 || o.TryGetValue("status", out st) && !0u.Equals(st))
                continue;
            var a = Sub(o, "appids");
            if (a != null)
                foreach (var x in a.Values.OfType<uint>())
                    r.Add(x);
        }
        return r;
    }
    public static byte[] Bytes(string f)
    {
        using (var s =
                   new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        {
            var b = new byte[s.Length];
            int n = 0, k;
            while (n < b.Length && (k = s.Read(b, n, b.Length - n)) > 0)
                n += k;
            return b;
        }
    } // a Steam pode estar com ele aberto
    static void LerNomes(string raiz, Dictionary<uint, string> nomes)
    {
        var pasta = Path.Combine(raiz, @"appcache\appinfo");
        var um = pasta + ".vdf";
        foreach (var f in Directory.Exists(pasta) ? Directory.GetFiles(pasta, "*.vdf")
                 : File.Exists(um)                ? new[] { um }
                                                  : new string[0])
            try
            {
                Nomes(Bytes(f), nomes);
            }
            catch (Exception e)
            {
                if (!Estragado(e) && !(e is IOException))
                    throw;
            }
    }
    static Dictionary<string, string> numeros;
    static Dictionary<uint, string> nomesDe;
    // Nome do jogo pelo numero, do que a Steam deste PC conhece. Vazio se nao houver.
    public static string NomeDe(uint id)
    {
        if (nomesDe == null)
        {
            var n = new Dictionary<uint, string>();
            try
            {
                LerNomes(Programa.PastaSteam(), n);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            nomesDe = n;
        }
        string r;
        return nomesDe.TryGetValue(id, out r) ? r : "";
    }
    // Numero do jogo na Steam pelo nome, para achar a arte. Vazio se nao houver.
    public static string NumeroDe(string titulo)
    {
        if (numeros == null)
        {
            var d = new Dictionary<string, string>();
            try
            {
                var n = new Dictionary<uint, string>();
                LerNomes(Programa.PastaSteam(), n);
                foreach (var x in n.OrderBy(x => x.Key))
                    d[Lojas.Simples(x.Value)] = x.Key.ToString();
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            numeros = d;
        }
        string r;
        var s = Lojas.Simples(titulo);
        return s != "" && numeros.TryGetValue(s, out r) ? r : "";
    }
    public static List<Titulo> Steam(string raiz)
    {
        var r = new List<Titulo>();
        try
        {
            var pk = Path.Combine(raiz, @"appcache\packageinfo.vdf");
            if (!File.Exists(pk))
                return r;
            var lic = Licencas(Bytes(pk));
            var nomes = new Dictionary<uint, string>();
            LerNomes(raiz, nomes);
            var horas = Ficha.Horas(raiz);
            foreach (var x in nomes.Where(x => x.Value != "" && lic.Contains(x.Key)))
            {
                int m;
                horas.TryGetValue(x.Key.ToString(), out m);
                r.Add(new Titulo { Nome = x.Value, Id = x.Key.ToString(), Loja = "Steam",
                                   Instalar = "steam://install/" + x.Key, Min = m });
            }
        }
        catch (Exception e)
        {
            if (!Estragado(e) && !(e is IOException) && !(e is UnauthorizedAccessException))
                throw;
        }
        return r;
    }
    // --- Epic: lista de itens da conta, em base64 ---
    public static List<Titulo> Epic(string arq)
    {
        var r = new List<Titulo>();
        try
        {
            if (!File.Exists(arq))
                return r;
            var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            var l = js.DeserializeObject(Encoding.UTF8.GetString(
                Convert.FromBase64String(Encoding.ASCII.GetString(Bytes(arq)).Trim()))) as object[];
            if (l == null)
                return r;
            foreach (var d in l.OfType<Dictionary<string, object>>())
            {
                object n, c, rel, dono;
                if (!d.TryGetValue("title", out n) || !d.TryGetValue("categories", out c) ||
                    !d.TryGetValue("releaseInfo", out rel) ||
                    d.TryGetValue("mainGameItem", out dono) && dono is Dictionary<string, object> &&
                        ((Dictionary<string, object>)dono).Count > 0)
                    continue;
                var cats = ((c as object[]) ?? new object[0])
                               .OfType<Dictionary<string, object>>()
                               .Select(x => x.ContainsKey("path") ? x["path"] as string : null)
                               .ToList();
                if (!cats.Contains("games") || cats.Contains("addons"))
                    continue;
                var app = ((rel as object[]) ?? new object[0])
                              .OfType<Dictionary<string, object>>()
                              .Select(x => x.ContainsKey("appId") ? x["appId"] as string : null)
                              .FirstOrDefault(x => x != null && Regex.IsMatch(x, @"^[\w.-]+$"));
                if (app != null)
                    r.Add(new Titulo { Nome = n as string ?? app, Id = app, Loja = "Epic",
                                       Instalar = "com.epicgames.launcher://apps/" + app + "?action=install",
                                       Capa = Imagem(d, "DieselGameBoxTall"),
                                       Fundo = Imagem(d, "DieselGameBox") });
            }
        }
        catch (FormatException)
        {
        }
        catch (ArgumentException)
        {
        }
        catch (InvalidOperationException)
        {
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return r;
    }
    static string Imagem(Dictionary<string, object> d, string tipo)
    {
        object l;
        if (!d.TryGetValue("keyImages", out l) || !(l is object[]))
            return null;
        foreach (var i in ((object[])l).OfType<Dictionary<string, object>>())
        {
            object t, u;
            if (i.TryGetValue("type", out t) && t as string == tipo && i.TryGetValue("url", out u))
                return u as string;
        }
        return null;
    }
    public static string ArqEpic()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                            @"Epic\EpicGamesLauncher\Data\Catalog\catcache.bin");
    }
    // Tudo que da para baixar agora, do mais jogado para o menos.
    public static List<Titulo> ParaBaixar()
    {
        var tem = new HashSet<string>();
        foreach (var ap in Programa.Bibliotecas())
            try
            {
                foreach (var f in Directory.GetFiles(ap, "appmanifest_*.acf"))
                {
                    var id = Regex.Match(f, @"_(\d+)\.acf").Groups[1].Value;
                    if (Andamento(id) >= 100)
                        tem.Add(id);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        var nomes = new HashSet<string>(Lojas.Listar().Select(x => Lojas.Simples(x.Nome)));
        if (File.Exists(Programa.Overwatch()))
            nomes.Add("overwatch");
        var epic = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                                @"Epic\EpicGamesLauncher\Data\Catalog\catcache.bin");
        return Steam(Programa.PastaSteam())
            .Where(x => !tem.Contains(x.Id))
            .Concat(Epic(epic))
            .Concat(Galaxy.Conta(Galaxy.Arq()))
            .Where(x => !nomes.Contains(Lojas.Simples(x.Nome)))
            .OrderByDescending(x => x.Min)
            .ThenBy(x => x.Nome, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
    // -1 = nao pedido; 0 a 99 = baixando; 100 = instalado.
    public static int Andamento(string id)
    {
        foreach (var ap in Programa.Bibliotecas())
            try
            {
                var f = Path.Combine(ap, "appmanifest_" + id + ".acf");
                if (File.Exists(f))
                    return Porcento(Encoding.UTF8.GetString(Bytes(f)));
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        return -1;
    }
    public static int Porcento(string t)
    {
        Func<string, long> v = k =>
        {
            long x;
            return long.TryParse(Regex.Match(t, "\"" + k + "\"\\s+\"(\\d+)\"").Groups[1].Value, out x) ? x
                                                                                                       : 0;
        };
        if ((v("StateFlags") & 4) != 0)
            return 100;
        long tot = v("BytesToDownload");
        return tot <= 0 ? 0 : (int)Math.Min(99, v("BytesDownloaded") * 100 / tot);
    }
    // Fallback direto nos arquivos appmanifest_*.acf caso o content_log.txt da Steam atrase ou mude formato.
    internal static bool AtualizacaoAtiva(long flags)
    {
        // Iniciada (1024) pode permanecer no disco durante uma pausa.
        return (flags & 256) != 0 && (flags & (512 | 2048)) == 0;
    }
    public static Download BaixandoAgora()
    {
        foreach (var ap in Programa.Bibliotecas())
            try
            {
                foreach (var f in Directory.GetFiles(ap, "appmanifest_*.acf"))
                {
                    var txt = Encoding.UTF8.GetString(Bytes(f));
                    Func<string, long> v = k =>
                    {
                        long n;
                        var m = Regex.Match(txt, "\"" + k + "\"\\s+\"(\\d+)\"");
                        return m.Success && long.TryParse(m.Groups[1].Value, out n) ? n : 0;
                    };
                    long flags = v("StateFlags");
                    long tot = v("BytesToDownload"), feito = v("BytesDownloaded");
                    long stTot = v("BytesToStage"), stFeito = v("BytesStaged");
                    bool rodando = AtualizacaoAtiva(flags);
                    bool baixando = rodando && tot > 0 && feito < tot;
                    bool instalando = rodando && !baixando && stTot > 0 && stFeito < stTot;
                    if (!baixando && !instalando)
                        continue;
                    var id = Regex.Match(f, @"_(\d+)\.acf").Groups[1].Value;
                    var nm = Regex.Match(txt, "\"name\"\\s+\"([^\"]+)\"");
                    int pct = baixando ? (int)Math.Min(99, feito * 100 / tot)
                                       : (int)Math.Min(99, stFeito * 100 / stTot);
                    return new Download { Id = id, Nome = nm.Success ? nm.Groups[1].Value : "Steam " + id,
                                          Feito = pct, Instalando = instalando };
                }
            }
            catch (Exception)
            {
            }
        return null;
    }

    public static string[] Testar(string pasta)
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
        Func<string, byte[]> z = s => Encoding.UTF8.GetBytes(s + "\0");
        Func<uint, byte[]> u = x => BitConverter.GetBytes(x);
        Func<byte[][], byte[]> j = x => x.SelectMany(y => y).ToArray();
        var fim = new byte[] { 8 };
        // arquivo unico das versoes antigas: um jogo, um extra que nao e jogo
        Func<uint, string, string, byte[]> app = (id, nome, tipo) =>
        {
            var d = j(new[] { new byte[60], new byte[] { 0 }, z("appinfo"), new byte[] { 0 }, z("common"),
                              new byte[] { 1 }, z("name"), z(nome), new byte[] { 1 }, z("type"), z(tipo), fim,
                              fim, fim });
            return j(new[] { u(id), u((uint)d.Length), d });
        };
        var r = new Dictionary<uint, string>();
        Nomes(j(new[] { u(0x07564428), u(1), app(10, "Jogo™ Um", "Game"), app(11, "Extra", "DLC"), u(0) }),
              r);
        ok("contas: lista antiga da Steam", r.Count == 1 && r[10] == "Jogo Um");
        Func<uint, uint, uint, byte[]> pac = (id, a, st) =>
            j(new[] { u(id), new byte[32], new byte[] { 0 }, z(id.ToString()), new byte[] { 2 }, z("status"),
                      u(st), new byte[] { 0 }, z("appids"), new byte[] { 2 }, z("0"), u(a), fim, fim, fim });
        var lic = Licencas(j(new[] { u(0x06565528), u(1), pac(5, 10, 0), pac(6, 99, 2), u(0xffffffff) }));
        ok("contas: so licenca ativa conta", lic.Count == 1 && lic.Contains(10));
        r.Clear();
        Nomes(new byte[80], r);
        Nomes(j(new[] { u(0x0756442A), new byte[90] }), r);
        ok("contas: arquivo estragado nao derruba", r.Count == 0);
        ok("contas: andamento",
           Porcento("\"StateFlags\" \"1026\" \"BytesToDownload\" \"200\" \"BytesDownloaded\" \"84\"") == 42 &&
               Porcento("\"StateFlags\" \"4\"") == 100 && Porcento("\"StateFlags\" \"1026\"") == 0);
        var f = Path.Combine(pasta, "catcache.bin");
        File.WriteAllText(
            f, Convert.ToBase64String(Encoding.UTF8.GetBytes(
                   "[{\"title\":\"Jogo " +
                   "Epic\",\"keyImages\":[{\"type\":\"Thumbnail\",\"url\":\"https://cdn1.epicgames.com/" +
                   "t.jpg\"},{\"type\":\"DieselGameBoxTall\",\"url\":\"https://cdn1.epicgames.com/" +
                   "alta.jpg\"}],\"categories\":[{\"path\":\"games\"}],\"releaseInfo\":[{\"appId\":\"Abc\"}" +
                   "]},{\"title\":\"DLC\",\"mainGameItem\":{\"id\":\"x\"},\"categories\":[{\"path\":" +
                   "\"addons\"}],\"releaseInfo\":[{\"appId\":\"D\"}]}]")));
        var e = Epic(f);
        File.WriteAllText(f, "lixo!");
        ok("contas: lista da Epic", e.Count == 1 && e[0].Nome == "Jogo Epic" &&
                                        e[0].Instalar.Contains("/Abc?") &&
                                        e[0].Capa == "https://cdn1.epicgames.com/alta.jpg" &&
                                        e[0].Fundo == null && Epic(f).Count == 0);
        var w = System.Diagnostics.Stopwatch.StartNew();
        var l = ParaBaixar();
        ok("contas: jogo que ja esta no PC por outra loja nao aparece",
           !File.Exists(Programa.Overwatch()) || !l.Any(x => Lojas.Igual(x.Nome, "Overwatch")));
        o.Add("para baixar neste PC: " + l.Count + " em " + w.ElapsedMilliseconds + " ms");
        return o.ToArray();
    }
}

// O que ja foi tentado em cada jogo e nao aguentou, para nao subir de novo.
class Busca
{
    readonly string arq;
    public Busca(string dir)
    {
        arq = Path.Combine(dir, "busca.txt");
    }
    string[] Ler()
    {
        try
        {
            return File.Exists(arq) ? File.ReadAllLines(arq, Encoding.UTF8) : new string[0];
        }
        catch (IOException)
        {
            return new string[0];
        }
    }
    public bool Barrado(string jogo, string item)
    {
        return Ler().Contains(jogo + "\t" + item);
    }
    public void Barrar(string jogo, string item)
    {
        if (!Barrado(jogo, item))
            File.AppendAllText(arq, jogo + "\t" + item + "\r\n", Encoding.UTF8);
    }
    public void Esquecer(string jogo)
    {
        var l = Ler();
        if (l.Any(x => x.StartsWith(jogo + "|") || x.StartsWith(jogo + "\t")))
            File.WriteAllLines(
                arq, l.Where(x => !x.StartsWith(jogo + "|") && !x.StartsWith(jogo + "\t")).ToArray(),
                Encoding.UTF8);
    }
}
