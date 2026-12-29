// Procurar jogos neste PC: varre os discos atras de jogos fora das lojas e mostra o que cada loja oficial
// sabe da conta da pessoa. So olha nomes de arquivos. Nao pede senha, nao le senha e so entra na lista o que
// a pessoa escolher.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

class Achado
{
    public string Nome, Exe, Pasta;
    public bool Entra = true;
}

static class Galaxy
{
    // Lista de jogos da conta no GOG Galaxy: um banco SQLite. O leitor ja vem com o Windows 10 e 11.
    const string W = "winsqlite3.dll";
    const CallingConvention C = CallingConvention.StdCall;
    [DllImport(W, CallingConvention = C)]
    static extern int sqlite3_open_v2(byte[] arq, out IntPtr db, int f, IntPtr z);
    [DllImport(W, CallingConvention = C)]
    static extern int sqlite3_close(IntPtr db);
    [DllImport(W, CallingConvention = C)]
    static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int n, out IntPtr st, IntPtr resto);
    [DllImport(W, CallingConvention = C)]
    static extern int sqlite3_step(IntPtr st);
    [DllImport(W, CallingConvention = C)]
    static extern IntPtr sqlite3_column_text(IntPtr st, int i);
    [DllImport(W, CallingConvention = C)]
    static extern int sqlite3_column_bytes(IntPtr st, int i);
    [DllImport(W, CallingConvention = C)]
    static extern int sqlite3_finalize(IntPtr st);
    public static string Arq()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                            @"GOG.com\Galaxy\storage\galaxy-2.0.db");
    }
    // null = o banco nao aceitou a pergunta.
    public static List<string[]> Pergunta(string arq, string sql, int colunas)
    {
        IntPtr db = IntPtr.Zero, st = IntPtr.Zero;
        try
        {
            if (sqlite3_open_v2(Encoding.UTF8.GetBytes(arq + "\0"), out db, 6, IntPtr.Zero) != 0 ||
                sqlite3_prepare_v2(db, Encoding.UTF8.GetBytes(sql + "\0"), -1, out st, IntPtr.Zero) != 0)
                return null;
            var r = new List<string[]>();
            int k;
            while ((k = sqlite3_step(st)) == 100)
            {
                var l = new string[colunas];
                for (int i = 0; i < colunas; i++)
                {
                    var p = sqlite3_column_text(st, i);
                    var b = new byte[p == IntPtr.Zero ? 0 : sqlite3_column_bytes(st, i)];
                    if (b.Length > 0)
                        Marshal.Copy(p, b, 0, b.Length);
                    l[i] = Encoding.UTF8.GetString(b);
                }
                r.Add(l);
            }
            return k == 101 ? r : null;
        }
        finally
        {
            if (st != IntPtr.Zero)
                sqlite3_finalize(st);
            if (db != IntPtr.Zero)
                sqlite3_close(db);
        }
    }
    const string BASE = "SELECT DISTINCT g.releaseKey, g.value FROM GamePieces g JOIN GamePieceTypes t ON " +
                        "t.id = g.gamePieceTypeId JOIN ProductPurchaseDates p ON p.gameReleaseKey = " +
                        "g.releaseKey WHERE t.type = 'title' AND g.releaseKey LIKE 'gog\\_%' ESCAPE '\\'";
    static readonly object trava = new object();
    static string viu;
    static List<Titulo> guardada = new List<Titulo>();
    // O GOG Galaxy pode estar aberto: le uma copia e apaga a copia.
    public static List<Titulo> Conta(string arq)
    {
        lock (trava)
        {
            string copia = null;
            try
            {
                if (!File.Exists(arq))
                    return new List<Titulo>();
                var wal = arq + "-wal";
                var marca = arq + File.GetLastWriteTimeUtc(arq).Ticks +
                            (File.Exists(wal) ? File.GetLastWriteTimeUtc(wal).Ticks + "" : "");
                if (marca == viu)
                    return guardada;
                copia =
                    Path.Combine(Path.GetTempPath(), "telajogos_gog_" + Guid.NewGuid().ToString("N") + ".db");
                foreach (var f in new[] { "", "-wal" })
                    if (File.Exists(arq + f))
                        using (var a = new FileStream(
                                   arq + f, FileMode.Open, FileAccess.Read,
                                   FileShare.ReadWrite |
                                       FileShare.Delete)) using (var b = File.Create(copia + f)) a.CopyTo(b);
                var l = Pergunta(copia,
                                 BASE + (" AND g.releaseKey NOT IN (SELECT releaseKey FROM " +
                                         "ReleaseProperties WHERE isDlc = 1 OR isVisibleInLibrary = 0)"),
                                 2) ??
                        Pergunta(copia, BASE, 2) ?? new List<string[]>();
                var js = new System.Web.Script.Serialization.JavaScriptSerializer();
                var r = new List<Titulo>();
                foreach (var x in l)
                {
                    string n = null;
                    try
                    {
                        var d = js.DeserializeObject(x[1]) as Dictionary<string, object>;
                        object o;
                        if (d != null && d.TryGetValue("title", out o))
                            n = o as string;
                    }
                    catch (ArgumentException)
                    {
                    }
                    var id = x[0].Substring(4);
                    if (string.IsNullOrWhiteSpace(n) || !Regex.IsMatch(id, @"^\d+$") ||
                        r.Any(y => y.Id == id))
                        continue;
                    r.Add(new Titulo { Nome = n.Trim(), Id = id, Loja = "GOG",
                                       Instalar = "goggalaxy://openGameView/" + id });
                }
                foreach (var x in Pergunta(copia, BASE.Replace("'title'", "'originalImages'"), 2) ??
                         new List<string[]>())
                {
                    var t = r.FirstOrDefault(y => "gog_" + y.Id == x[0]);
                    if (t == null)
                        continue;
                    try
                    {
                        var d = js.DeserializeObject(x[1]) as Dictionary<string, object>;
                        object o;
                        if (d == null)
                            continue;
                        if (d.TryGetValue("verticalCover", out o))
                            t.Capa = o as string;
                        if (d.TryGetValue("background", out o))
                            t.Fundo = o as string;
                    }
                    catch (ArgumentException)
                    {
                    }
                }
                viu = marca;
                return guardada = r;
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
            finally
            {
                if (copia != null)
                    foreach (var f in new[] { "", "-wal", "-shm" })
                        try
                        {
                            File.Delete(copia + f);
                        }
                        catch (IOException)
                        {
                        }
                        catch (UnauthorizedAccessException)
                        {
                        }
            }
            return new List<Titulo>();
        }
    }
}

// Conquistas que o GOG Galaxy guardou, da GOG e das outras contas que a pessoa ligou nele (Epic, Ubisoft,
// Xbox...). O formato do banco nao tem documentacao: olha quais colunas existem e, se nao reconhecer, nao
// mostra nada.
static class ConquistasGalaxy
{
    static readonly string[][] LOJAS = {
        new[] { "gog", "GOG" },           new[] { "epic", "Epic" },     new[] { "uplay", "Ubisoft" },
        new[] { "origin", "EA" },         new[] { "xboxone", "Xbox" },  new[] { "battlenet", "Battle.net" },
        new[] { "rockstar", "Rockstar" }, new[] { "amazon", "Amazon" }, new[] { "psn", "PlayStation" }
    };
    static string LojaDe(string chave)
    {
        var l = LOJAS.FirstOrDefault(x => chave.StartsWith(x[0] + "_", StringComparison.OrdinalIgnoreCase));
        return l == null ? null : l[1];
    } // a Steam fica de fora: a conta dela ja e lida direto
    static string Coluna(List<string> l, string ex)
    {
        return l.FirstOrDefault(x => Regex.IsMatch(x, ex, RegexOptions.IgnoreCase));
    }
    public static DateTime Data(string s)
    {
        DateTime d;
        long n;
        if (string.IsNullOrEmpty(s) || s.StartsWith("0001"))
            return DateTime.MinValue;
        if (long.TryParse(s, out n))
            return n < 100000000 ? DateTime.MinValue
                                 : new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                                       .AddSeconds(n > 100000000000 ? n / 1000 : n)
                                       .ToLocalTime();
        return DateTime.TryParse(s, System.Globalization.CultureInfo.InvariantCulture,
                                 System.Globalization.DateTimeStyles.AssumeUniversal, out d)
                   ? d
                   : DateTime.MinValue;
    }
    static readonly object trava = new object();
    static string viu;
    static List<Caminho> guardada = new List<Caminho>();
    public static List<Caminho> Ler(string arq)
    {
        lock (trava)
        {
            string copia = null;
            try
            {
                if (!File.Exists(arq))
                    return new List<Caminho>();
                var wal = arq + "-wal";
                var marca = arq + File.GetLastWriteTimeUtc(arq).Ticks +
                            (File.Exists(wal) ? File.GetLastWriteTimeUtc(wal).Ticks + "" : "");
                if (marca == viu)
                    return guardada;
                copia =
                    Path.Combine(Path.GetTempPath(), "telajogos_gog_" + Guid.NewGuid().ToString("N") + ".db");
                foreach (var f in new[] { "", "-wal" })
                    if (File.Exists(arq + f))
                        using (var a = new FileStream(
                                   arq + f, FileMode.Open, FileAccess.Read,
                                   FileShare.ReadWrite |
                                       FileShare.Delete)) using (var b = File.Create(copia + f)) a.CopyTo(b);
                var js = new System.Web.Script.Serialization.JavaScriptSerializer();
                var r = new Dictionary<string, Caminho>();
                Func<string, Caminho> de = k =>
                {
                    Caminho c;
                    if (!r.TryGetValue(k, out c))
                        r[k] = c = new Caminho { Id = k, Loja = LojaDe(k) };
                    return c;
                };
                var cols =
                    (Galaxy.Pergunta(copia, "PRAGMA table_info(UserAchievements)", 2) ?? new List<string[]>())
                        .Select(x => x[1])
                        .Where(x => Regex.IsMatch(x, @"^\w+$"))
                        .ToList();
                string kc = Coluna(cols, "releaseKey$"), un = Coluna(cols, "^(is)?unlocked$"),
                       no = Coluna(cols, "^(name|title|displayName|achievementName)$"),
                       de2 = Coluna(cols, "^desc(ription)?$"),
                       qd = Coluna(cols, "^(unlock|date|time).*(time|date|at|unlocked|on)$"),
                       id2 = Coluna(cols, "^(achievement(Id|Key)|apiKey|key)$");
                if (kc != null && un != null)
                    foreach (var x in Galaxy.Pergunta(
                                 copia,
                                 "SELECT " +
                                     string.Join(", ", new[] { kc, un, no, de2, qd, id2 }
                                                           .Select(c => c == null ? "''" : "\"" + c + "\"")
                                                           .ToArray()) +
                                     " FROM UserAchievements",
                                 6) ??
                             new List<string[]>())
                    {
                        if (LojaDe(x[0]) == null)
                            continue;
                        var c = de(x[0]);
                        bool f = x[1] == "1" || x[1].Equals("true", StringComparison.OrdinalIgnoreCase);
                        c.Total++;
                        if (f)
                            c.Feitas++;
                        if (x[2] != "")
                            c.L.Add(new Feito { Chave = x[5] == "" ? x[2] : x[5], Nome = x[2], Des = x[3],
                                                Id = x[0], Feita = f,
                                                Quando = f ? Data(x[4]) : DateTime.MinValue });
                    }
                const string P = "SELECT DISTINCT g.releaseKey, g.value FROM GamePieces g JOIN " +
                                 "GamePieceTypes t ON t.id = g.gamePieceTypeId WHERE t.type = ";
                Func<string, string, object> campo = (s, n) =>
                {
                    try
                    {
                        var d = js.DeserializeObject(s) as Dictionary<string, object>;
                        object o;
                        return d != null && d.TryGetValue(n, out o) ? o : null;
                    }
                    catch (ArgumentException)
                    {
                        return null;
                    }
                };
                foreach (var x in Galaxy.Pergunta(copia, P + "'myAchievementsCount'", 2) ??
                         new List<string[]>())
                {
                    if (LojaDe(x[0]) == null || r.ContainsKey(x[0]))
                        continue;
                    int t, f;
                    if (int.TryParse(campo(x[1], "all") + "", out t) &&
                        int.TryParse(campo(x[1], "unlocked") + "", out f) && t > 1)
                    {
                        var c = de(x[0]);
                        c.Total = t;
                        c.Feitas = Math.Max(0, Math.Min(t, f));
                    }
                }
                foreach (var tp in new[] { "'title'", "'originalTitle'" })
                    foreach (var x in Galaxy.Pergunta(copia, P + tp, 2) ?? new List<string[]>())
                    {
                        Caminho c;
                        if (r.TryGetValue(x[0], out c) && c.Nome == null)
                        {
                            var n = campo(x[1], "title") as string;
                            if (!string.IsNullOrWhiteSpace(n))
                                c.Nome = n.Trim();
                        }
                    }
                viu = marca;
                return guardada = r.Values.Where(x => x.Nome != null && x.Total > 1).ToList();
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
            finally
            {
                if (copia != null)
                    foreach (var f in new[] { "", "-wal", "-shm" })
                        try
                        {
                            File.Delete(copia + f);
                        }
                        catch (IOException)
                        {
                        }
                        catch (UnauthorizedAccessException)
                        {
                        }
            }
            return new List<Caminho>();
        }
    }
}

static class Varrer
{
    static readonly Regex fora = new Regex(
        @"^(windows.*|programdata|perflogs|recovery|system volume information|appdata|application " +
        @"data|windowsapps|xboxgames|node_modules|site-packages|python.*|\..*|\$.*|temp|tmp|cache|drivers?|" +
        @"msocache|common files|microsoft.*|nvidia.*|amd|intel|adobe.*|epic games " +
        @"launcher|launcher|ue_\d.*|redist.*|_commonredist|__installer|backup.*)$",
        RegexOptions.IgnoreCase);
    static readonly Regex naoJogo =
        new Regex(@"crash|report|redist|setup|unins|install|helper|launcher|server|editor|config|settings|" +
                  @"benchmark|dxweb|vc_|vcredist|update|patch|anticheat|easyanti|battleye|dotnet|prereq|" +
                  @"process$|webengine|7z|ffmpeg|tool",
                  RegexOptions.IgnoreCase);
    static readonly string[] marcas = {
        "steam_api64.dll", "steam_api.dll", "galaxy64.dll", "galaxy.dll",  "eossdk-win64-shipping.dll",
        "unityplayer.dll", "data.win",      "bink2w64.dll", "binkw32.dll", "binkw64.dll",
        "fmodex.dll",      "fmodex64.dll",  "rgss301.dll",  "rgss3a.dll",  "game.rgss3a",
        "physx3_x64.dll"
    };
    static long Tam(string f)
    {
        try
        {
            return new FileInfo(f).Length;
        }
        catch (IOException)
        {
            return 0;
        }
        catch (UnauthorizedAccessException)
        {
            return 0;
        }
    }
    // Programa principal da pasta, se ela for de um jogo. null = nao parece jogo.
    public static string JogoDa(string pasta, string[] arqs, string[] pastas)
    {
        var exes = arqs.Where(f => f.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) &&
                                   !naoJogo.IsMatch(Path.GetFileNameWithoutExtension(f)))
                       .OrderByDescending(Tam)
                       .ToList();
        if (exes.Count == 0)
            return null;
        var nomes = new HashSet<string>(arqs.Select(Path.GetFileName), StringComparer.OrdinalIgnoreCase);
        var subs = new HashSet<string>(pastas.Select(Path.GetFileName), StringComparer.OrdinalIgnoreCase);
        var u = exes.FirstOrDefault(e => subs.Contains(Path.GetFileNameWithoutExtension(e) + "_Data"));
        if (u != null)
            return u; // Unity
        if (subs.Contains("Engine"))
        {
            foreach (var s in pastas)
            {
                var b = Path.Combine(s, @"Binaries\Win64");
                if (!s.EndsWith("\\Engine", StringComparison.OrdinalIgnoreCase) && Directory.Exists(b) &&
                    Directory.GetFiles(b, "*.exe").Length > 0)
                    return exes.FirstOrDefault(e => string.Equals(Path.GetFileNameWithoutExtension(e),
                                                                  Path.GetFileName(s),
                                                                  StringComparison.OrdinalIgnoreCase)) ??
                           exes[0];
            }
            return null;
        } // Unreal
        var g = exes.FirstOrDefault(e => nomes.Contains(Path.GetFileNameWithoutExtension(e) + ".pck"));
        if (g != null)
            return g; // Godot
        if (subs.Contains("renpy") ||
            arqs.Any(
                f => Regex.IsMatch(Path.GetFileName(f), @"^goggame-\d+\.info$", RegexOptions.IgnoreCase)) ||
            marcas.Any(nomes.Contains))
            return exes[0];
        return null;
    }
    public static string NomeDo(string exe, string pasta)
    {
        string p = null;
        try
        {
            p = FileVersionInfo.GetVersionInfo(exe).ProductName;
        }
        catch (IOException)
        {
        }
        p = Regex.Replace(p ?? "", "[®™\t\r\n]", "").Trim();
        if (p.Length > 2 && p.Length < 60 &&
            !Regex.IsMatch(p, @"unreal|unity|bootstrap|godot|nw\.js|electron|^game$|gamemaker|created with",
                           RegexOptions.IgnoreCase))
            return p;
        var d = Path.GetFileName(pasta.TrimEnd('\\'));
        if (Regex.IsMatch(d, @"^(bin|binaries|win64|win32|x64|x86|game|release|build|live)$",
                          RegexOptions.IgnoreCase))
            d = Path.GetFileName(Path.GetDirectoryName(pasta.TrimEnd('\\')) ?? "");
        d = Regex.Replace(d ?? "", @"[_\t\r\n]+", " ").Trim();
        return d == "" ? Path.GetFileNameWithoutExtension(exe) : d;
    }
    public static bool Dentro(string p, IEnumerable<string> pastas)
    {
        p = p.TrimEnd('\\') + "\\";
        return pastas.Any(x => p.StartsWith(x.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase));
    }
    // Desce ate "fundo" pastas. Em jogo achado nao desce mais. "para" vira true quando a pessoa cancela.
    public static List<Achado> Olhar(IEnumerable<string> raizes, HashSet<string> tem, int fundo,
                                     Func<bool> para, Action<string, int> diz)
    {
        var r = new List<Achado>();
        var vistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var fila = new Queue<KeyValuePair<string, int>>(
            raizes.Where(Directory.Exists).Select(x => new KeyValuePair<string, int>(x, 0)));
        while (fila.Count > 0 && !para())
        {
            var x = fila.Dequeue();
            var d = x.Key;
            if (!vistas.Add(d.TrimEnd('\\')) || Dentro(d, tem))
                continue;
            string[] arqs, subs;
            try
            {
                arqs = Directory.GetFiles(d);
                subs = Directory.GetDirectories(d);
            }
            catch (IOException)
            {
                continue;
            }
            catch (UnauthorizedAccessException)
            {
                continue;
            }
            catch (ArgumentException)
            {
                continue;
            }
            string exe = null;
            if (x.Value > 0 && !Regex.IsMatch(Path.GetFileName(d), "launcher|redist|^plugins$",
                                              RegexOptions.IgnoreCase)) /* o programa da loja usa as mesmas
                                                                           pecas, mas pode ter jogos dentro */
                try
                {
                    exe = JogoDa(d, arqs, subs);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            if (exe != null)
            {
                var n = NomeDo(exe, d);
                if (!Lojas.EhConhecido(n) && r.All(y => !Lojas.Igual(y.Nome, n)))
                    r.Add(new Achado { Nome = n, Exe = exe, Pasta = d });
                diz(d, r.Count);
                continue;
            }
            if (x.Value >= fundo)
                continue;
            if (x.Value < 3)
                diz(d, r.Count);
            foreach (var s in subs)
            {
                if (fora.IsMatch(Path.GetFileName(s)))
                    continue;
                try
                {
                    if ((File.GetAttributes(s) & FileAttributes.ReparsePoint) != 0)
                        continue;
                }
                catch (IOException)
                {
                    continue;
                }
                catch (UnauthorizedAccessException)
                {
                    continue;
                }
                if (x.Value == 0 && Path.GetFileName(s).Equals("Users", StringComparison.OrdinalIgnoreCase))
                    continue;
                fila.Enqueue(new KeyValuePair<string, int>(s, x.Value + 1));
            }
        }
        return r.OrderBy(x => x.Nome, StringComparer.CurrentCultureIgnoreCase).ToList();
    }
    // Discos deste PC e as pastas da pessoa onde jogos costumam ficar.
    static List<string> Raizes()
    {
        var l = new List<string>();
        foreach (var d in DriveInfo.GetDrives())
            try
            {
                if (d.IsReady && d.DriveType == DriveType.Fixed)
                    l.Add(d.RootDirectory.FullName);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        var eu = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        foreach (var s in new[] { "Desktop", "Downloads", "Games", "Jogos", "Documents" })
            l.Add(Path.Combine(eu, s));
        l.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                           "Programs"));
        return l;
    }
    // Tudo que ja esta na lista, por qualquer loja.
    static HashSet<string> JaTem()
    {
        var h = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var ap in Programa.Bibliotecas())
            h.Add(ap);
        foreach (var j in Programa.Instalados())
            if (!string.IsNullOrEmpty(j.Pasta))
                h.Add(j.Pasta);
        foreach (var g in Programa.Lista())
        {
            var p = NivelConsole.PastaDo(g);
            if (!string.IsNullOrEmpty(p) && p.Length > 4)
                h.Add(p);
        }
        h.Add(AppDomain.CurrentDomain.BaseDirectory);
        return h;
    }
    public static List<Achado> NoPC(Func<bool> para, Action<string, int> diz)
    {
        Lojas.Reler();
        return Olhar(Raizes(), JaTem(), 5, para, diz);
    }
    public static int Guardar(List<Achado> l)
    {
        int n = 0;
        foreach (var a in l.Where(x => x.Entra && File.Exists(x.Exe)))
        {
            Lojas.Somar(a.Nome, a.Exe);
            n++;
        }
        return n;
    }

    // ---- Lojas com conta: o app oficial ja guarda no PC a lista de jogos de quem entrou nele.
    public class Conta
    {
        public string Loja, Abrir;
        public bool Tem;
        public int NoPC, Fora;
        public string Frase()
        {
            return !Tem               ? "App não instalado"
                   : Fora + NoPC == 0 ? "Abra o app oficial e entre na sua conta"
                                      : string.Format(Idioma.T("{0} neste PC, {1} para baixar"), NoPC, Fora);
        }
    }
    public static List<Conta> Contar()
    {
        var pc = Programa.Instalados();
        var baixar = Contas.ParaBaixar();
        int daSteam = 0;
        foreach (var ap in Programa.Bibliotecas())
            try
            {
                daSteam += Directory.GetFiles(ap, "appmanifest_*.acf").Count(f => !f.EndsWith("_228980.acf"));
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        return new[] { "Steam", "Epic Games", "GOG" }
            .Select(n =>
                    {
                        var l = Loja.Todas.First(x => x.Nome == n);
                        var s = n == "Epic Games" ? "Epic" : n;
                        return new Conta { Loja = n, Abrir = l.Biblioteca, Tem = l.Tem,
                                           NoPC = s == "Steam" ? daSteam : pc.Count(x => x.Loja == s),
                                           Fora = baixar.Count(x => x.Loja == s) };
                    })
            .ToList();
    }

    public static string[] Testar(string pasta)
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + "varrer: " + n);
        var d = Path.Combine(pasta, "varrer_teste");
        if (Directory.Exists(d))
            Directory.Delete(d, true);
        Action<string, int> f = (n, t) =>
        {
            var p = Path.Combine(d, n);
            Directory.CreateDirectory(Path.GetDirectoryName(p));
            File.WriteAllBytes(p, new byte[t]);
        };
        f(@"Jogos\Meu Unity\Aventura.exe", 9);
        f(@"Jogos\Meu Unity\UnityCrashHandler64.exe", 99);
        f(@"Jogos\Meu Unity\Aventura_Data\x", 1);
        f(@"Jogos\Meu Unreal\Corrida.exe", 9);
        f(@"Jogos\Meu Unreal\Engine\x", 1);
        f(@"Jogos\Meu Unreal\Corrida\Binaries\Win64\Corrida-Win64-Shipping.exe", 99);
        f(@"Jogos\Meu Godot\Pixel.exe", 9);
        f(@"Jogos\Meu Godot\Pixel.pck", 9);
        f(@"Fundo\a\b\Do GOG\Nave.exe", 9);
        f(@"Fundo\a\b\Do GOG\goggame-1.info", 1);
        f(@"Programas\Editor de foto\foto.exe", 9);
        f(@"Programas\Instalador\setup.exe", 9);
        f(@"Programas\Instalador\steam_api64.dll", 9);
        f(@"Windows\Falso\j.exe", 9);
        f(@"Windows\Falso\steam_api64.dll", 9);
        f(@"Loja\Ja Tenho\j.exe", 9);
        f(@"Loja\Ja Tenho\steam_api64.dll", 9);
        f(@"Loja Launcher\loja.exe", 9);
        f(@"Loja Launcher\steam_api64.dll", 9);
        f(@"Kit\UE_5.4\Engine\x", 1);
        f(@"Kit\UE_5.4\k.exe", 9);
        var l = Olhar(new[] { d }, new HashSet<string> { Path.Combine(d, @"Loja\Ja Tenho") }, 5, () => false,
                      (a, b) =>
                      {});
        ok("acha Unity, Unreal, Godot e GOG",
           string.Join(",", l.Select(x => x.Nome).ToArray()) == "Do GOG,Meu Godot,Meu Unity,Meu Unreal");
        ok("escolhe o programa certo de cada um",
           l.Count == 4 && l[2].Exe.EndsWith("Aventura.exe") && l[3].Exe.EndsWith(@"Meu Unreal\Corrida.exe"));
        ok("programa comum, instalador e jogo que ja esta na lista ficam de fora",
           !l.Any(x => Regex.IsMatch(x.Exe, "foto|setup|Falso|Ja Tenho|UE_")));
        int v = 0;
        ok("cancelar para na hora", Olhar(
                                        new[] { d }, new HashSet<string>(), 5, () => ++v > 2,
                                        (a, b) =>
                                        {}).Count == 0);
        var man = Lojas.Manual;
        Lojas.Manual = Path.Combine(d, "adicionados.txt");
        l[0].Entra = false;
        ok("so entra o que a pessoa escolheu",
           Guardar(l) == 3 && File.ReadAllLines(Lojas.Manual).Length == 3 && Guardar(l) == 3 &&
               File.ReadAllLines(Lojas.Manual).Length == 3);
        Lojas.Manual = man;
        Lojas.Reler();
        // Banco falso com as mesmas tabelas do GOG Galaxy.
        var g = Path.Combine(d, "galaxy.db");
        bool fez = true;
        foreach (var s in new[] {
                     "CREATE TABLE GamePieceTypes(id INTEGER, type TEXT)",
                     "CREATE TABLE GamePieces(releaseKey TEXT, gamePieceTypeId INTEGER, value TEXT)",
                     "CREATE TABLE ProductPurchaseDates(gameReleaseKey TEXT)",
                     "INSERT INTO GamePieceTypes VALUES(1,'title'),(2,'meta'),(3,'originalImages')",
                     "INSERT INTO GamePieces VALUES('gog_10',1,'{\"title\":\"Aventura é " +
                     "boa\"}'),('gog_10',2,'{}'),('gog_10',3,'{\"verticalCover\":\"https://images.gog.com/" +
                     "a_glx_vertical_cover.webp?namespace=gamesdb\"}'),('gog_11',1,'{\"title\":\"Extra\"}')" +
                     ",('steam_5',1,'{\"title\":\"De outra loja\"}'),('gog_12',1,'{\"title\":\"Nao " +
                     "comprado\"}'),('gog_13',1,'{\"title\":null}')",
                     "INSERT INTO ProductPurchaseDates VALUES('gog_10'),('gog_11'),('steam_5'),('gog_13')"
                 })
            fez &= Pergunta0(g, s);
        var c0 = Galaxy.Conta(g);
        ok("GOG: le os jogos da conta mesmo sem a tabela de extras",
           fez && c0.Count == 2 &&
               c0.Any(x => x.Nome == "Aventura é boa" && x.Id == "10" && x.Instalar.EndsWith("/10") &&
                           Artista.DaLoja(x.Capa) ==
                               "https://images.gog.com/a_glx_vertical_cover.jpg?namespace=gamesdb"));
        Thread.Sleep(20);
        Pergunta0(
            g, "CREATE TABLE ReleaseProperties(releaseKey TEXT, isDlc INTEGER, isVisibleInLibrary INTEGER)");
        Pergunta0(g, "INSERT INTO ReleaseProperties VALUES('gog_10',0,1),('gog_11',1,1)");
        File.SetLastWriteTimeUtc(g, DateTime.UtcNow.AddSeconds(2));
        var c1 = Galaxy.Conta(g);
        ok("GOG: extra nao vira jogo", c1.Count == 1 && c1[0].Id == "10");
        foreach (var s in new[] { "INSERT INTO GamePieceTypes VALUES(4,'myAchievementsCount')",
                                  "INSERT INTO GamePieces VALUES('epic_abc',1,'{\"title\":\"Jogo da " +
                                  "Epic\"}'),('epic_abc',4,'{\"all\":30,\"unlocked\":12}'),('steam_5',4,'{" +
                                  "\"all\":9,\"unlocked\":9}')" })
            Pergunta0(g, s);
        File.SetLastWriteTimeUtc(g, DateTime.UtcNow.AddSeconds(3));
        var q1 = ConquistasGalaxy.Ler(g);
        ok("GOG Galaxy: numeros das outras contas, sem repetir a Steam",
           q1.Count == 1 && q1[0].Loja == "Epic" && q1[0].Nome == "Jogo da Epic" && q1[0].Feitas == 12 &&
               q1[0].Faltam == 18 && !q1[0].Inteiro);
        foreach (var s in new[] { "CREATE TABLE UserAchievements(gameReleaseKey TEXT, achievementKey TEXT, " +
                                  "name TEXT, description TEXT, isUnlocked INTEGER, unlockTime TEXT)",
                                  "INSERT INTO UserAchievements VALUES('gog_10','a','Primeira','Faça " +
                                  "algo',1,'2026-05-02 10:00:00'),('gog_10','b','Segunda','',0,NULL)" })
            Pergunta0(g, s);
        File.SetLastWriteTimeUtc(g, DateTime.UtcNow.AddSeconds(3.5));
        var q2 = ConquistasGalaxy.Ler(g).FirstOrDefault(x => x.Id == "gog_10");
        ok("GOG Galaxy: lista de conquistas com data",
           q2 != null && q2.Nome == "Aventura é boa" && q2.Loja == "GOG" && q2.Total == 2 &&
               q2.AsFeitas().Single().Quando.Year == 2026 && q2.AsQueFaltam().Single().Nome == "Segunda" &&
               ConquistasGalaxy.Data("0001-01-01 00:00:00") == DateTime.MinValue);
        File.WriteAllText(g, new string('x', 5000));
        File.SetLastWriteTimeUtc(g, DateTime.UtcNow.AddSeconds(4));
        ok("GOG: banco estragado nao derruba",
           Galaxy.Conta(g).Count == 0 && Galaxy.Conta(g + "nao").Count == 0);
        ok("GOG: nao deixa copia para tras",
           Directory.GetFiles(Path.GetTempPath(), "telajogos_gog_*").Length == 0);
        ok("frases das lojas", new Conta().Frase() == "App não instalado" &&
                                   new Conta { Tem = true }.Frase().StartsWith("Abra o app") &&
                                   new Conta { Tem = true, Fora = 3 }.Frase().Contains("3"));
        foreach (var c in Contar())
            o.Add("conta: " + c.Loja + ": " + c.Frase());
        Directory.Delete(d, true);
        return o.ToArray();
    }
    static bool Pergunta0(string g, string s)
    {
        return Galaxy.Pergunta(g, s, 0) != null;
    }
}

class JanelaVarrer : System.Windows.Forms.Form
{
    readonly System.Windows.Forms.CheckedListBox lista;
    readonly System.Windows.Forms.Label fala;
    readonly System.Windows.Forms.Button vai, pega;
    List<Achado> l = new List<Achado>();
    volatile bool para;
    bool rodando;
    readonly Action entrou;
    readonly Action<string> log;
    readonly System.Windows.Forms.Label[] contas = new System.Windows.Forms.Label[3];
    public JanelaVarrer(Action<string> lg, Action e)
    {
        log = lg;
        entrou = e;
        Text = Idioma.T("Procurar jogos neste PC");
        BackColor = Janela.Fundo;
        ForeColor = System.Drawing.Color.White;
        Font = new System.Drawing.Font("Segoe UI", 10);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
        FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowIcon = false;
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        ClientSize = new System.Drawing.Size(760, 640);
        var peq = new System.Drawing.Font("Segoe UI", 9.75f);
        Controls.Add(
            new System.Windows.Forms.Label { Text = "Procurar jogos neste PC",
                                             Bounds = new System.Drawing.Rectangle(22, 16, 700, 38),
                                             Font = new System.Drawing.Font("Segoe UI Semibold", 18) });
        Controls.Add(new System.Windows.Forms.Label {
            Text = "Para os jogos da sua conta, deixe o app oficial da loja aberto e com a sua conta " +
                   "dentro. O TelaJogos lê a lista que o app guarda no PC e nunca pede senha.",
            Bounds = new System.Drawing.Rectangle(24, 58, 712, 42), ForeColor = Janela.Claro, Font = peq
        });
        int i = 0;
        foreach (var n in new[] { "Steam", "Epic Games", "GOG" })
        {
            var lj = Loja.Todas.First(x => x.Nome == n);
            var c = new Cartao { Bounds = new System.Drawing.Rectangle(24 + i * 240, 110, 232, 64),
                                 BackColor = Janela.Linha };
            c.Controls.Add(Forma.Texto(n, new System.Drawing.Rectangle(16, 9, 130, 24),
                                       new System.Drawing.Font("Segoe UI Semibold", 10.5f),
                                       System.Drawing.Color.White));
            contas[i] = Forma.Texto("", new System.Drawing.Rectangle(16, 34, 206, 22),
                                    new System.Drawing.Font("Segoe UI", 8.5f), Janela.Claro);
            c.Controls.Add(contas[i]);
            var b = Janela.Botao(lj.Tem ? "Abrir" : "Instalar", new System.Drawing.Rectangle(150, 6, 74, 26),
                                 Janela.Cinza);
            b.Font = new System.Drawing.Font("Segoe UI", 8.75f);
            b.Click += (s, a) =>
            {
                try
                {
                    Process.Start(
                        new ProcessStartInfo(lj.Tem ? lj.Biblioteca : lj.Site) { UseShellExecute = true });
                }
                catch (Exception x)
                {
                    log("ERRO ao abrir: " + x.Message);
                }
            };
            c.Controls.Add(b);
            Controls.Add(c);
            i++;
        }
        fala = Forma.Texto("A varredura olha só os nomes dos arquivos. Você escolhe o que entra.",
                           new System.Drawing.Rectangle(23, 190, 712, 22), peq, Janela.Claro);
        Controls.Add(fala);
        lista = new System.Windows.Forms.CheckedListBox { Bounds =
                                                              new System.Drawing.Rectangle(24, 220, 712, 350),
                                                          BackColor = Janela.Linha,
                                                          ForeColor = System.Drawing.Color.White,
                                                          BorderStyle = System.Windows.Forms.BorderStyle.None,
                                                          CheckOnClick = true,
                                                          Font = new System.Drawing.Font("Segoe UI", 10.5f),
                                                          IntegralHeight = false,
                                                          AccessibleName = "Jogos achados" };
        lista.ItemCheck += (s, a) =>
        {
            l[a.Index].Entra = a.NewValue == System.Windows.Forms.CheckState.Checked;
            Conta();
        };
        Controls.Add(lista);
        vai = Janela.Botao("Procurar", new System.Drawing.Rectangle(24, 586, 170, 38), Janela.Cinza);
        vai.Click += (s, a) =>
        {
            if (rodando)
                para = true;
            else
                Comecar();
        };
        Controls.Add(vai);
        pega = Janela.Botao("Adicionar", new System.Drawing.Rectangle(566, 586, 170, 38), Janela.Acento);
        pega.Enabled = false;
        pega.Click += (s, a) =>
        {
            try
            {
                int n = Varrer.Guardar(l);
                log("Varredura: " + n + " jogos adicionados");
                entrou();
                Close();
            }
            catch (Exception x)
            {
                fala.Text = Idioma.T("Não deu certo") + ": " + x.Message;
            }
        };
        Controls.Add(pega);
    }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Janela.BarraEscura(Handle);
        Janela.RolagemEscura(lista);
    }
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        VerContas();
    }
    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        if (IsHandleCreated && Visible)
            VerContas();
    } // voltou da loja: conta de novo
    protected override void OnFormClosing(System.Windows.Forms.FormClosingEventArgs e)
    {
        para = true;
        base.OnFormClosing(e);
    }
    void Na(Action a)
    {
        try
        {
            BeginInvoke(a);
        }
        catch (InvalidOperationException)
        {
        }
    }
    bool contando;
    void VerContas()
    {
        if (contando)
            return;
        contando = true;
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                var c = Varrer.Contar();
                Na(() =>
                   {
                       contando = false;
                       for (int i = 0; i < 3; i++)
                           contas[i].Text = Idioma.T(c[i].Frase());
                   });
            });
    }
    void Conta()
    {
        int n = l.Count(x => x.Entra);
        pega.Enabled = n > 0 && !rodando;
        pega.Text = n == 0
                        ? Idioma.T("Adicionar")
                        : string.Format(Idioma.T(n == 1 ? "Adicionar {0} jogo" : "Adicionar {0} jogos"), n);
    }
    public void Mostrar(List<Achado> r)
    {
        l = r;
        lista.Items.Clear();
        foreach (var a in l)
            lista.Items.Add(a.Nome + "   " + a.Pasta, true);
        fala.Text = Idioma.T(l.Count == 0 ? "Não achei jogos fora das lojas. Os das lojas já entram sozinhos."
                                          : "Desmarque o que não for jogo.");
        Conta();
    }
    void Comecar()
    {
        rodando = true;
        para = false;
        l = new List<Achado>();
        lista.Items.Clear();
        Conta();
        vai.Text = Idioma.T("Parar");
        var quando = DateTime.MinValue;
        Action<string, int> diz = (d, n) =>
        {
            if ((DateTime.Now - quando).TotalMilliseconds < 150)
                return;
            quando = DateTime.Now;
            Na(() =>
               {
                   if (rodando)
                       fala.Text = d;
               });
        };
        new Thread(() =>
                   {
                       List<Achado> r;
                       try
                       {
                           r = Varrer.NoPC(() => para, diz);
                       }
                       catch (Exception x)
                       {
                           log("ERRO na varredura: " + x.Message);
                           r = new List<Achado>();
                       }
                       Na(() =>
                          {
                              rodando = false;
                              vai.Text = Idioma.T("Procurar de novo");
                              Mostrar(r);
                              log("Varredura: achou " + r.Count);
                          });
                   }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }
            .Start();
    }
}

partial class Inicio
{
    List<Achado> achados;
    List<Varrer.Conta> contasLoja;
    volatile bool paraVarrer;
    bool varrendo;
    int pagVar;
    const int PVAR = 6;
    System.Windows.Controls.TextBlock ondeVar;
    void VerVarrer()
    {
        Painel("varrer", "Procurar jogos neste PC",
               "Para os jogos da sua conta, deixe o app oficial da loja aberto e com a sua conta dentro. O " +
               "TelaJogos lê a lista que o app guarda no PC e nunca pede senha.");
        Por("Varrer os discos", ComecarVarrer, "Grade",
            "Acha jogos fora das lojas. Você escolhe o que entra");
        if (contasLoja != null)
            foreach (var x in contasLoja)
            {
                var c = x;
                Por(c.Loja, () => AbrirLojaDaConta(c), "Loja",
                    c.Tem ? "Abre o app oficial" : "Instale o app oficial no Windows", null, c.Frase());
            }
        PeDoPainel();
        Marcar();
        if (contasLoja == null)
            ThreadPool.QueueUserWorkItem(
                _ =>
                {
                    var l = Varrer.Contar();
                    Dispatcher.BeginInvoke((Action)(() =>
                                                    {
                                                        contasLoja = l;
                                                        if (modo == "varrer")
                                                        {
                                                            int q = opcao;
                                                            VerVarrer();
                                                            opcao = q;
                                                            Marcar();
                                                        }
                                                    }));
                });
    }
    void AbrirLojaDaConta(Varrer.Conta c)
    {
        contasLoja = null;
        livros = null;
        leuLivros = DateTime.MinValue;
        try
        {
            Process.Start(c.Tem ? c.Abrir : Loja.Todas.First(x => x.Nome == c.Loja).Site);
        }
        catch (Exception x)
        {
            Falhou(x.Message);
            return;
        }
        Close();
    }
    void ComecarVarrer()
    {
        Painel("varrendo", "Procurando jogos", "Pode levar um minuto. O app olha só os nomes dos arquivos.");
        ondeVar = Texto(" ", 18, System.Windows.FontWeights.Normal, CLARO);
        ondeVar.TextTrimming = System.Windows.TextTrimming.CharacterEllipsis;
        ondeVar.Margin = new System.Windows.Thickness(0, 0, 0, 24);
        painel.Children.Add(ondeVar);
        Por("Parar",
            () =>
            { paraVarrer = true; },
            "Fechar");
        PeDoPainel();
        Marcar();
        if (varrendo)
            return;
        varrendo = true;
        paraVarrer = false;
        var quando = DateTime.MinValue;
        Action<string, int> diz = (d, n) =>
        {
            if ((DateTime.Now - quando).TotalMilliseconds < 200)
                return;
            quando = DateTime.Now;
            Dispatcher.BeginInvoke((Action)(() =>
                                            {
                                                if (modo == "varrendo")
                                                    ondeVar.Text = d;
                                            }));
        };
        new Thread(() =>
                   {
                       List<Achado> l;
                       try
                       {
                           l = Varrer.NoPC(() => paraVarrer, diz);
                       }
                       catch (Exception)
                       {
                           l = new List<Achado>();
                       }
                       Dispatcher.BeginInvoke((Action)(() =>
                                                       {
                                                           varrendo = false;
                                                           achados = l;
                                                           pagVar = 0;
                                                           if (modo != "varrendo")
                                                               return;
                                                           Toque.Tocar("pronto");
                                                           VerAchados();
                                                       }));
                   }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }
            .Start();
    }
    void VerAchados(int qual = 0)
    {
        int n = achados.Count(a => a.Entra), pags = Math.Max(1, (achados.Count + PVAR - 1) / PVAR);
        pagVar = Math.Max(0, Math.Min(pagVar, pags - 1));
        Painel("varreu", achados.Count == 0 ? "Nenhum jogo novo" : "Jogos achados",
               achados.Count == 0 ? "Não achei jogos fora das lojas. Os das lojas já entram sozinhos."
                                  : "Tire o que não for jogo e confirme.");
        if (achados.Count > 0)
            Por(string.Format(Idioma.T(n == 1 ? "Adicionar {0} jogo" : "Adicionar {0} jogos"), n),
                PegarAchados, "Certo");
        int k = 1;
        foreach (var x in achados.Skip(pagVar * PVAR).Take(PVAR))
        {
            var a = x;
            int eu = k++;
            Por(a.Nome,
                () =>
                {
                    a.Entra = !a.Entra;
                    VerAchados(eu);
                },
                a.Entra ? "Certo" : "Escondido", a.Pasta, null, a.Entra ? "Entra" : "Fica de fora");
        }
        if (pags > 1)
            Por("Mais jogos",
                () =>
                {
                    pagVar = (pagVar + 1) % pags;
                    VerAchados(PVAR + 1);
                },
                "Mais", null, null, pagVar + 1 + " / " + pags);
        if (achados.Count == 0)
            Por("Voltar", () => VerVarrer(), "Desfazer");
        opcao = Math.Min(qual, opcoes.Count - 1);
        PeDoPainel();
        Marcar();
    }
    void PegarAchados()
    {
        int n;
        try
        {
            n = Varrer.Guardar(achados);
        }
        catch (Exception e)
        {
            Falhou(e.Message);
            return;
        }
        if (n == 0)
            return;
        Ficha nova = null;
        foreach (var a in achados.Where(x => x.Entra))
        {
            var exe = a.Exe;
            if (todas.Any(z => z.G.Abrir == exe))
                continue;
            var f = new Ficha { G = new Jogo(a.Nome, "") { Titulo = a.Nome, Abrir = exe }, Id = "",
                                Icone = exe, Info = "", Ultima = "" };
            todas.Add(f);
            nova = nova ?? f;
        }
        achados = null;
        if (todas.Count > 0)
        {
            bool vazio = fichas.Count == 0;
            if (vazio)
                andar = 1;
            Rearrumar(vazio ? todas[0] : fichas[sel]);
            if (vazio)
                Andares();
        }
        Toque.Tocar("pronto");
        Painel("varreu", "Pronto",
               n == 1 ? "O jogo entrou na tela inicial e na biblioteca."
                      : "Os jogos entraram na tela inicial e na biblioteca.");
        Por("Voltar", Fechar, "Desfazer");
        PeDoPainel();
        Marcar();
    }
    bool NoVarrer(Tecla t)
    {
        if (t != Tecla.Voltar || modo != "varrendo" && modo != "varreu")
            return false;
        Toque.Tocar("voltar");
        paraVarrer = true;
        if (achados == null && modo == "varreu")
            Fechar();
        else
            VerVarrer();
        return true;
    }
}
