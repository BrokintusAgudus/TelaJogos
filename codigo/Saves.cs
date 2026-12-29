// Jogos salvos: acha onde cada jogo guarda o progresso, copia ao fim da partida e devolve uma copia quando a
// pessoa pede. So le os arquivos do jogo. Ao devolver, guarda antes o que estava la. Nada sai do PC.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

static class Saves
{
    public const int QUANTAS = 5;
    public static long Maior = 300L << 20;
    const long TOTAL = 1024L << 20;
    static readonly object trava = new object();
    public static string Casa = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                                             "TelaJogos_saves"),
                         Perfil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                         Docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), SteamTeste;
    static string Steam
    {
        get {
            return SteamTeste ?? Programa.PastaSteam();
        }
    }
    static string Arq(string dir)
    {
        return Path.Combine(Mapa.Teste ?? dir, "copiar_saves.txt");
    }
    public static bool Ligado(string dir)
    {
        try
        {
            return !File.Exists(Arq(dir)) || File.ReadAllText(Arq(dir)).Trim() != "nao";
        }
        catch (IOException)
        {
            return false;
        }
    }
    public static void PorLigado(string dir, bool v)
    {
        try
        {
            File.WriteAllText(Arq(dir), v ? "sim" : "nao");
        }
        catch (IOException)
        {
        }
    }

    static string Igual(string s)
    {
        return new string((s ?? "").ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
    }
    // Jogo que ninguem conhece: ao fim da partida, ve qual pasta de jogo salvo mudou enquanto ele estava
    // aberto, e lembra.
    static readonly Regex tipo = new Regex(@"\.(sav|save|savegame|sl2|sl3|ess|fos|gvas)$",
                                           RegexOptions.IgnoreCase),
                          nomeSave = new Regex(@"^(saves?|save[ _-]?(games?|data|files?|slots?)|saved[ " +
                                               @"_-]?games?|cloud[ _-]?saves?|user[ _-]?saves?)$",
                                               RegexOptions.IgnoreCase),
                          outros = new Regex(
                              @"^(Microsoft.*|Packages|Temp|Google|Mozilla|BraveSoftware|Opera.*|Discord.*|" +
                              @"Spotify|NVIDIA.*|AMD|Intel|Steam|Claude.*|Anthropic.*|TelaJogos.*|obs-" +
                              @"studio|npm.*|pip|Python.*|Programs|CrashDumps|Adobe|Vortex|JetBrains|Code|" +
                              @"Docker.*|WhatsApp.*|Telegram.*|Battle\.net|EpicGamesLauncher)$",
                              RegexOptions.IgnoreCase);
    static string ArqPasta(string titulo)
    {
        return Path.Combine(Onde(titulo), "pasta.txt");
    }
    public static List<string> Lembradas(string titulo)
    {
        try
        {
            return File.Exists(ArqPasta(titulo)) ? File.ReadAllLines(ArqPasta(titulo))
                                                       .Where(x => x.Length > 3 && Path.IsPathRooted(x))
                                                       .ToList()
                                                 : new List<string>();
        }
        catch (IOException)
        {
            return new List<string>();
        }
    }
    static List<string> Bases(string pasta)
    {
        var l = new List<string> { Path.Combine(Perfil, "Saved Games"), Docs,
                                   Path.Combine(Perfil, @"AppData\Local"),
                                   Path.Combine(Perfil, @"AppData\LocalLow"),
                                   Path.Combine(Perfil, @"AppData\Roaming") };
        if (!string.IsNullOrEmpty(pasta))
            l.Add(pasta);
        if (SteamTeste == null)
        {
            l.Add(Environment.GetFolderPath(Environment.SpecialFolder.CommonDocuments));
            l.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                               @"Ubisoft\Ubisoft Game Launcher\savegames"));
        }
        return l;
    }
    static void Procurar(DirectoryInfo d, string raiz, int fundo, DateTime de, Stopwatch t,
                         Dictionary<string, bool> r)
    {
        try
        {
            if (!d.Exists || fundo > 7 || t.ElapsedMilliseconds > 40000 ||
                fundo > 0 && (d.Attributes & FileAttributes.ReparsePoint) != 0)
                return;
            if (fundo > 0)
                foreach (var f in d.GetFiles())
                {
                    bool x = tipo.IsMatch(f.Name);
                    if (f.Length == 0 || f.LastWriteTime < de || !x && raiz == null || fora.IsMatch(f.Name))
                        continue;
                    var p = raiz ?? d.FullName;
                    r[p] = x || r.ContainsKey(p) && r[p];
                }
            foreach (var s in d.GetDirectories())
                if (!fora.IsMatch(s.Name + "\\") && !(fundo == 0 && outros.IsMatch(s.Name)))
                    Procurar(s, raiz ?? (nomeSave.IsMatch(s.Name) ? s.FullName : null), fundo + 1, de, t, r);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    // So aprende se nada do que ja conhece mudou nesta partida. Devolve as pastas novas.
    public static List<string> Aprender(string titulo, string pasta, List<string> ja, DateTime de)
    {
        if (ja.Any(p => Arquivos(p).Any(f => f.LastWriteTime >= de)))
            return new List<string>();
        var r = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        var t = Stopwatch.StartNew();
        foreach (var b in Bases(pasta))
            Procurar(new DirectoryInfo(b), null, 0, de, t, r);
        var l = (r.Any(x => x.Value) ? r.Where(x => x.Value) : r)
                    .Select(x => x.Key)
                    .Where(x => !ja.Contains(x, StringComparer.OrdinalIgnoreCase))
                    .ToList();
        if (l.Count == 0 || l.Count > 3)
            return new List<string>(); // muitas ao mesmo tempo: nao da para saber qual e a dele
        Directory.CreateDirectory(Onde(titulo));
        File.WriteAllLines(ArqPasta(titulo),
                           Lembradas(titulo).Union(l, StringComparer.OrdinalIgnoreCase).ToArray(),
                           Encoding.UTF8);
        return l;
    }
    static string[] Dentro(string p)
    {
        try
        {
            return Directory.Exists(p) ? Directory.GetDirectories(p) : new string[0];
        }
        catch (IOException)
        {
            return new string[0];
        }
        catch (UnauthorizedAccessException)
        {
            return new string[0];
        }
    }
    static readonly Regex fora =
        new Regex(@"\.(log|dmp|tmp|lock)$|(^|\\)[^\\]*(cache|crash|shader|telemetry|webview|screenshots?)[^" +
                  @"\\]*\\|(^|\\)(logs?|unity|analytics)\\|steam_autocloud",
                  RegexOptions.IgnoreCase);
    static List<FileInfo> Arquivos(string p)
    {
        var r = new List<FileInfo>();
        Andar(new DirectoryInfo(p), p.TrimEnd('\\').Length + 1, 0, r);
        return r;
    }
    static void Andar(DirectoryInfo d, int n, int fundo, List<FileInfo> r)
    {
        try
        {
            if (!d.Exists || fundo > 8 || r.Count > 6000 ||
                fundo > 0 && (d.Attributes & FileAttributes.ReparsePoint) != 0)
                return;
            r.AddRange(d.GetFiles().Where(f => !fora.IsMatch(f.FullName.Substring(n))));
            foreach (var s in d.GetDirectories())
                if (!fora.IsMatch(s.FullName.Substring(n) + "\\"))
                    Andar(s, n, fundo + 1, r);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    // Onde o jogo guarda: nuvem da Steam neste PC, padrao da Unity, padrao da Unreal e pastas com o nome
    // dele.
    public static List<string> Pastas(string titulo, string id, string pasta)
    {
        var l = new List<string>();
        if (!string.IsNullOrEmpty(id))
            foreach (var c in Dentro(Path.Combine(Steam, "userdata")))
                l.Add(Path.Combine(c, id, "remote"));
        var u = Unity.Dono(pasta);
        if (u != null)
            l.Add(Path.Combine(Perfil, @"AppData\LocalLow", u[0], u[1]));
        if (pasta != null)
            foreach (var d in Dentro(pasta))
                if (Directory.Exists(Path.Combine(d, @"Binaries\Win64")))
                    l.Add(Path.Combine(Perfil, @"AppData\Local", Path.GetFileName(d), @"Saved\SaveGames"));
        l.AddRange(Lembradas(titulo));
        var q = Igual(titulo);
        if (q == "nomanssky")
            l.Add(Path.Combine(Perfil, @"AppData\Roaming\HelloGames\NMS"));
        if (q == "projectzomboid")
            l.Add(Path.Combine(Perfil, @"Zomboid\Saves"));
        if (q == "dontstarvetogether")
            l.Add(Path.Combine(Docs, @"Klei\DoNotStarveTogether"));
        if (q.Length >= 4)
            foreach (var b in new[] { Path.Combine(Perfil, "Saved Games"), Path.Combine(Docs, "My Games"),
                                      Docs, Path.Combine(Perfil, @"AppData\Roaming"),
                                      Path.Combine(Perfil, @"AppData\Local"),
                                      Path.Combine(Perfil, @"AppData\LocalLow") })
            {
                bool doc = b == Docs;
                foreach (var x in Dentro(b))
                {
                    if (Path.GetFileName(x) == "Vortex")
                        continue;
                    if (Igual(Path.GetFileName(x)) == q)
                        l.Add(x);
                    else if (!doc)
                        l.AddRange(Dentro(x).Where(y => Igual(Path.GetFileName(y)) == q));
                }
            }
        l = l.Distinct(StringComparer.OrdinalIgnoreCase).Where(x => Arquivos(x).Count > 0).ToList();
        return l
            .Where(x => !l.Any(y => y != x && x.StartsWith(y + "\\", StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }
    // Online de competicao: o progresso fica no servidor.
    public static bool NoServidor(string titulo)
    {
        return Mapa.Protegido(titulo, null);
    }
    public static string PastaDo(Jogo g)
    {
        var id = Ficha.Numero(g) ?? "";
        if (id != "")
        {
            var j = Programa.Instalados().FirstOrDefault(x => (x.Abrir ?? "").EndsWith("/" + id));
            return j == null ? null : j.Pasta;
        }
        return File.Exists(g.Abrir ?? "") ? Path.GetDirectoryName(g.Abrir) : null;
    }
    public static List<string> Pastas(Jogo g)
    {
        if (NoServidor(g.Titulo))
            return new List<string>();
        var id = Ficha.Numero(g) ?? "";
        string p = PastaDo(g);
        return Pastas(g.Titulo, Regex.IsMatch(id, @"^\d+$") ? id : "", p);
    }

    static string Onde(string titulo)
    {
        return Path.Combine(Casa, Regex.Replace(titulo, @"[^\w \-]", "").Trim());
    }
    public static List<FileInfo> Copias(string titulo)
    {
        try
        {
            var d = new DirectoryInfo(Onde(titulo));
            return !d.Exists ? new List<FileInfo>()
                             : d.GetFiles("*.zip")
                                   .Where(x => Regex.IsMatch(x.Name, @"^\d{8}_\d{6}\.zip$"))
                                   .OrderByDescending(x => x.Name)
                                   .ToList();
        }
        catch (IOException)
        {
            return new List<FileInfo>();
        }
    }
    public static DateTime Quando(FileInfo f)
    {
        return DateTime.ParseExact(f.Name.Substring(0, 15), "yyyyMMdd_HHmmss",
                                   System.Globalization.CultureInfo.InvariantCulture);
    }
    public static string Dia(DateTime d, DateTime hoje)
    {
        int n = (hoje.Date - d.Date).Days;
        return n == 0   ? Idioma.T("Hoje") + ", " + d.ToString("HH:mm")
               : n == 1 ? Idioma.T("Ontem") + ", " + d.ToString("HH:mm")
                        : d.ToString("dd/MM/yyyy, HH:mm");
    }
    // Ajuda: o que aprenderia agora, sem guardar.
    public static string[] Olheiro(DateTime de)
    {
        var r = new Dictionary<string, bool>();
        var t = Stopwatch.StartNew();
        foreach (var b in Bases(null))
            Procurar(new DirectoryInfo(b), null, 0, de, t, r);
        return r.Select(x => (x.Value ? "certo " : "talvez ") + x.Key.Replace(Perfil, "~"))
            .Concat(new[] { t.ElapsedMilliseconds + " ms" })
            .ToArray();
    }
    static string Marca(List<string> ps)
    {
        var s = new StringBuilder();
        foreach (var p in ps)
            foreach (var f in Arquivos(p).OrderBy(x => x.FullName))
                s.Append(f.FullName)
                    .Append('|')
                    .Append(f.Length)
                    .Append('|')
                    .Append(f.LastWriteTimeUtc.Ticks)
                    .Append('\n');
        using (var h = System.Security.Cryptography.SHA256.Create()) return Convert.ToBase64String(
            h.ComputeHash(Encoding.UTF8.GetBytes(s.ToString())));
    }

    // Jogo com muitos arquivos salvos: ficam os mais novos ate o limite, sem partir a pasta de um jogo salvo
    // ao meio.
    static void MaisNovos(List<List<FileInfo>> fs)
    {
        if (fs.Sum(l => l.Sum(f => f.Length)) <= Maior)
            return;
        long soma = 0;
        var fica = new HashSet<string>();
        foreach (var g in fs.SelectMany(l => l)
                     .GroupBy(f => f.DirectoryName)
                     .OrderByDescending(g => g.Max(f => f.LastWriteTimeUtc)))
        {
            long t = g.Sum(f => f.Length);
            if (soma + t > Maior)
            {
                if (soma > 0)
                    break;
                var so = g.OrderByDescending(f => f.LastWriteTimeUtc)
                             .TakeWhile(f => (soma += f.Length) <= Maior)
                             .Select(f => f.FullName)
                             .ToList();
                fica.UnionWith(so);
                break;
            }
            soma += t;
            fica.UnionWith(g.Select(f => f.FullName));
        }
        for (int i = 0; i < fs.Count; i++)
            fs[i] = fs[i].Where(f => fica.Contains(f.FullName)).ToList();
    }
    // "copiou", "igual" (nada mudou desde a ultima), "nada" (nao achei onde guarda), "grande" ou "cheio"
    // (disco).
    public static string Copiar(string titulo, List<string> ps, bool mesmoIgual = false, string poupar = null)
    {
        lock (trava)
        {
            if (ps.Count == 0)
                return "nada";
            var onde = Onde(titulo);
            var ult = Path.Combine(onde, "ultimo.txt");
            var marca = Marca(ps);
            if (!mesmoIgual && File.Exists(ult) && File.ReadAllText(ult) == marca && Copias(titulo).Count > 0)
                return "igual";
            var fs = ps.Select(Arquivos).ToList();
            MaisNovos(fs);
            long t = fs.Sum(l => l.Sum(f => f.Length));
            if (fs.All(l => l.Count == 0))
                return "grande";
            Directory.CreateDirectory(onde);
            if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(onde))).AvailableFreeSpace < t + (5L << 30))
                return "cheio";
            var agora = DateTime.Now;
            string z;
            var nova = Copias(titulo).FirstOrDefault();
            DateTime un;
            if (nova != null &&
                DateTime.TryParseExact(nova.Name.Substring(0, 15), "yyyyMMdd_HHmmss",
                                       System.Globalization.CultureInfo.InvariantCulture,
                                       System.Globalization.DateTimeStyles.None, out un) &&
                un >= agora.AddSeconds(-1) && un < agora.AddMinutes(1))
                agora = un.AddSeconds(
                    1); /* a copia nova tem sempre o nome mais novo: e pelo nome que as velhas saem */
            while (File.Exists(z = Path.Combine(onde, agora.ToString("yyyyMMdd_HHmmss") + ".zip")))
                agora = agora.AddSeconds(1);
            var tmp = z + ".tmp";
            try
            {
                using (var s = File.Create(tmp)) using (var a = new ZipArchive(s, ZipArchiveMode.Create))
                {
                    using (var w = new StreamWriter(a.CreateEntry("pastas.txt").Open(),
                                                    Encoding.UTF8)) for (int i = 0; i < ps.Count; i++)
                        w.WriteLine(i + "\t" + ps[i]);
                    for (int i = 0; i < ps.Count; i++)
                        foreach (var f in fs[i])
                        {
                            var e = a.CreateEntry(
                                i + "/" +
                                    f.FullName.Substring(ps[i].TrimEnd('\\').Length + 1).Replace('\\', '/'),
                                CompressionLevel.Fastest);
                            if (f.LastWriteTime.Year >= 1980)
                                e.LastWriteTime = f.LastWriteTime;
                            using (var de = new FileStream(f.FullName, FileMode.Open, FileAccess.Read,
                                                           FileShare.ReadWrite)) using (var para = e.Open())
                                de.CopyTo(para);
                        }
                }
                File.Move(tmp, z);
            }
            finally
            {
                if (File.Exists(tmp))
                    File.Delete(tmp);
            }
            File.WriteAllText(ult, marca);
            long soma = 0;
            int n = 0;
            foreach (var c in Copias(titulo))
            {
                soma += c.Length;
                n++;
                if ((n > QUANTAS || n > 2 && soma > TOTAL) && c.FullName != poupar)
                    try
                    {
                        c.Delete();
                    }
                    catch (IOException)
                    {
                    }
                    catch (UnauthorizedAccessException)
                    {
                    }
            } // em uso: sai na proxima
            return "copiou";
        }
    }
    static bool Pode(string p)
    {
        p = Path.GetFullPath(p).TrimEnd('\\');
        return new[] { Path.Combine(Perfil, "Saved Games"), Path.Combine(Perfil, "Zomboid"), Docs,
                       Path.Combine(Perfil, "AppData"), Path.Combine(Steam, "userdata") }
            .Any(b => p.StartsWith(b + "\\", StringComparison.OrdinalIgnoreCase));
    }
    // Devolve uma copia. O que esta no jogo agora vira outra copia antes, para poder voltar atras. Devolve
    // quantos arquivos pos.
    public static int Restaurar(string titulo, string zip, List<string> agora)
    {
        lock (trava)
        {
            var pre = agora.Count == 0 ? "nada" : Copiar(titulo, agora, true, zip);
            if (pre == "grande" || pre == "cheio")
                throw new IOException(Idioma.T("sem espaço para guardar o que está no jogo agora"));
            using (var a = ZipFile.OpenRead(zip))
            {
                var pastas = new Dictionary<string, string>();
                using (var r = new StreamReader(a.GetEntry("pastas.txt").Open(), Encoding.UTF8))
                {
                    string l;
                    while ((l = r.ReadLine()) != null)
                    {
                        var p = l.Split('\t');
                        if (p.Length == 2 && (Pode(p[1]) || Lembradas(titulo).Contains(
                                                                p[1], StringComparer.OrdinalIgnoreCase)))
                            pastas[p[0]] = Path.GetFullPath(p[1]).TrimEnd('\\');
                    }
                }
                int n = 0;
                foreach (var e in a.Entries)
                {
                    int b = e.FullName.IndexOf('/');
                    string raiz;
                    if (b < 0 || !pastas.TryGetValue(e.FullName.Substring(0, b), out raiz) || e.Name == "")
                        continue;
                    var para =
                        Path.GetFullPath(Path.Combine(raiz, e.FullName.Substring(b + 1).Replace('/', '\\')));
                    if (!para.StartsWith(raiz + "\\", StringComparison.OrdinalIgnoreCase))
                        continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(para));
                    var tmp = para + ".telajogos";
                    try
                    {
                        e.ExtractToFile(tmp, true);
                        if (File.Exists(para))
                            File.Replace(tmp, para, null);
                        else
                            File.Move(tmp, para);
                    }
                    finally
                    {
                        if (File.Exists(tmp))
                            File.Delete(tmp);
                    }
                    n++;
                }
                if (n == 0)
                    throw new IOException(Idioma.T("a cópia está vazia"));
                return n;
            }
        }
    }

    public static string[] Olhar(List<Jogo> l)
    {
        var r = new List<string>();
        foreach (var j in Programa.Instalados())
            if (!l.Any(g => g.Abrir != null && g.Abrir == j.Abrir))
                l.Add(new Jogo(j.Nome, "").Info(j.Nome, "", j.Abrir));
        foreach (var g in l)
        {
            var t = Stopwatch.StartNew();
            var ps = Pastas(g);
            r.Add(g.Titulo + " | " +
                  (ps.Count == 0
                       ? "nao achei"
                       : string.Join(" + ",
                                     ps.Select(p =>
                                               {
                                                   var fs = Arquivos(p);
                                                   return p.Replace(Perfil, "~").Replace(Steam, "Steam") +
                                                          " (" + fs.Count + " arquivos, " +
                                                          (fs.Sum(f => f.Length) >> 10) + " KB)";
                                               })
                                         .ToArray())) +
                  " | " + t.ElapsedMilliseconds + " ms");
        }
        return r.ToArray();
    }
    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var r = new List<string>();
        long m0 = Maior;
        string c0 = Casa, p0 = Perfil, d0 = Docs;
        var d = Path.Combine(pasta, "saves");
        Casa = Path.Combine(d, "copias");
        Perfil = Path.Combine(d, "eu");
        Docs = Path.Combine(d, "eu", "Documentos");
        SteamTeste = Path.Combine(d, "steam");
        try
        {
            Action<string, string> por = (f, t) =>
            {
                f = Path.Combine(d, f);
                Directory.CreateDirectory(Path.GetDirectoryName(f));
                File.WriteAllText(f, t);
            };
            por(@"steam\userdata\9\55\remote\a.sav", "um");
            por(@"eu\AppData\Local\Estudio\Meu Jogo\slot1.dat", "dois");
            por(@"eu\AppData\Local\Estudio\Meu Jogo\ShaderCache\x.bin", "lixo");
            por(@"eu\AppData\Local\Estudio\Meu Jogo\jogo.log", "lixo");
            por(@"eu\AppData\Local\Outro\config.ini", "nao");
            por(@"jogo\Proj\Binaries\Win64\x.txt", "");
            por(@"eu\AppData\Local\Proj\Saved\SaveGames\s.sav", "tres");
            var ps = Pastas("Meu Jogo™", "55", Path.Combine(d, "jogo"));
            r.Add(ok("saves: acha Steam, Unreal e pasta com o nome",
                     ps.Count == 3 && !ps.Any(x => x.Contains("Outro"))));
            r.Add(ok("saves: jogo sem nada guardado",
                     Copiar("Vazio", Pastas("Nada Disso", "", null)) == "nada"));
            r.Add(ok("saves: copia, e nao repete se nada mudou", Copiar("Meu Jogo", ps) == "copiou" &&
                                                                     Copiar("Meu Jogo", ps) == "igual" &&
                                                                     Copias("Meu Jogo").Count == 1));
            var z = Copias("Meu Jogo")[0];
            using (var a = ZipFile.OpenRead(z.FullName))
                r.Add(ok("saves: registro e cache ficam de fora", a.Entries.Count == 4));
            por(@"steam\userdata\9\55\remote\a.sav", "estragou");
            por(@"steam\userdata\9\55\remote\novo.sav", "novo");
            int q = Restaurar("Meu Jogo", z.FullName, ps);
            r.Add(ok("saves: devolve o que era e guarda o de agora",
                     q == 3 &&
                         File.ReadAllText(Path.Combine(d, @"steam\userdata\9\55\remote\a.sav")) == "um" &&
                         File.Exists(Path.Combine(d, @"steam\userdata\9\55\remote\novo.sav")) &&
                         Copias("Meu Jogo").Count == 2));
            Restaurar("Meu Jogo", Copias("Meu Jogo")[0].FullName, ps);
            r.Add(ok("saves: da para voltar atras",
                     File.ReadAllText(Path.Combine(d, @"steam\userdata\9\55\remote\a.sav")) == "estragou"));
            for (int i = 0; i < 7; i++)
            {
                por(@"steam\userdata\9\55\remote\a.sav", "v" + i);
                File.SetLastWriteTime(Path.Combine(d, @"steam\userdata\9\55\remote\a.sav"),
                                      DateTime.Now.AddMinutes(i + 1));
                Copiar("Meu Jogo", ps);
            }
            for (int i = 0; i < 20 && Copias("Meu Jogo").Count > QUANTAS; i++)
                System.Threading.Thread.Sleep(100);
            string dentro;
            using (var a = ZipFile.OpenRead(Copias("Meu Jogo")[0].FullName)) using (
                var le = new StreamReader(a.Entries.First(x => x.Name == "a.sav").Open())) dentro =
                le.ReadToEnd();
            r.Add(ok("saves: ficam as 5 mais novas", Copias("Meu Jogo").Count == QUANTAS));
            r.Add(ok("saves: a ultima copia nunca e a que sai", dentro == "v6"));
            var mau = Path.Combine(d, "mau.zip");
            using (var a = ZipFile.Open(mau, ZipArchiveMode.Create))
            {
                using (var w = new StreamWriter(a.CreateEntry("pastas.txt").Open()))
                    w.WriteLine("0\t" + ps[0] + "\r\n1\t" + Path.Combine(d, "fora"));
                using (var w = new StreamWriter(a.CreateEntry("0/../../../fugiu.txt").Open())) w.Write("x");
                using (var w = new StreamWriter(a.CreateEntry("1/fugiu.txt").Open())) w.Write("x");
            }
            bool barrou = false;
            try
            {
                Restaurar("Meu Jogo", mau, ps);
            }
            catch (IOException)
            {
                barrou = true;
            }
            r.Add(ok("saves: copia mexida nao escreve fora do lugar",
                     barrou && Directory.GetFiles(d, "fugiu.txt", SearchOption.AllDirectories).Length == 0));
            for (int i = 0; i < 4; i++)
            {
                por(@"steam\userdata\9\77\remote\s" + i + @"\a.sav", new string('x', 400));
                por(@"steam\userdata\9\77\remote\s" + i + @"\b.sav", new string('y', 400));
                foreach (var f in new[] { "a.sav", "b.sav" })
                    File.SetLastWriteTime(Path.Combine(d, @"steam\userdata\9\77\remote\s" + i, f),
                                          DateTime.Now.AddHours(i - 9));
            }
            Maior = 1700;
            Copiar("Grande", Pastas("Grande", "77", null));
            Maior = m0;
            using (var a = ZipFile.OpenRead(Copias("Grande")[0].FullName))
                r.Add(ok("saves: jogo enorme guarda os mais novos inteiros",
                         a.Entries.Count == 5 && a.Entries.Any(e => e.FullName == "0/s3/a.sav") &&
                             a.Entries.Any(e => e.FullName == "0/s2/b.sav") &&
                             !a.Entries.Any(e => e.FullName.Contains("s1/"))));
            var de = DateTime.Now.AddMinutes(-5);
            Action<string> velho = f => File.SetLastWriteTime(Path.Combine(d, f), DateTime.Now.AddDays(-2));
            por(@"eu\AppData\Local\Editora\Titulo Estranho\save\diario.json", "x");
            por(@"eu\AppData\Roaming\Loja\77\Auto1.save", "abc");
            por(@"eu\AppData\Roaming\Antigo\velho.sav", "v");
            velho(@"eu\AppData\Roaming\Antigo\velho.sav");
            por(@"eu\AppData\Local\Discord\saves\a.sav", "nao");
            velho(@"eu\AppData\Local\Proj\Saved\SaveGames\s.sav");
            por(@"inst\bin\savedata\p1\dados.bin", "z");
            var ap = Aprender("Desconhecido", null, new List<string>(), de);
            r.Add(ok("saves: aprende a pasta que mudou na partida",
                     ap.Count == 1 && ap[0].EndsWith(@"Loja\77") &&
                         Pastas("Desconhecido", "", null).Count == 1));
            Copiar("Desconhecido", Pastas("Desconhecido", "", null));
            Directory.Delete(Path.Combine(d, @"eu\AppData\Roaming\Loja"), true);
            r.Add(ok("saves: devolve mesmo com a pasta apagada",
                     Restaurar("Desconhecido", Copias("Desconhecido")[0].FullName,
                               Pastas("Desconhecido", "", null)) == 1 &&
                         File.Exists(Path.Combine(d, @"eu\AppData\Roaming\Loja\77\Auto1.save"))));
            Directory.Delete(Path.Combine(d, @"eu\AppData\Roaming\Loja"), true);
            Directory.Delete(Path.Combine(d, @"eu\AppData\Local\Editora"), true);
            ap = Aprender("Na Pasta", Path.Combine(d, "inst"), new List<string>(), de);
            r.Add(ok("saves: acha quando guarda na pasta do proprio jogo",
                     ap.Count == 1 && ap[0].EndsWith(@"bin\savedata")));
            Copiar("Na Pasta", Pastas("Na Pasta", "", null));
            File.WriteAllText(Path.Combine(d, @"inst\bin\savedata\p1\dados.bin"), "mudou");
            r.Add(
                ok("saves: devolve na pasta do proprio jogo",
                   Restaurar("Na Pasta", Copias("Na Pasta")[0].FullName, Pastas("Na Pasta", "", null)) == 1 &&
                       File.ReadAllText(Path.Combine(d, @"inst\bin\savedata\p1\dados.bin")) == "z"));
            r.Add(
                ok("saves: nao aprende se o conhecido mudou, nem sem mudanca",
                   Aprender("A", Path.Combine(d, "inst"),
                            new List<string> { Path.Combine(d, @"inst\bin\savedata") }, de)
                               .Count == 0 &&
                       Aprender("B", Path.Combine(d, "inst"), new List<string>(), DateTime.Now.AddMinutes(5))
                               .Count == 0));
            for (int i = 0; i < 4; i++)
                por(@"eu\AppData\Roaming\J" + i + @"\a.sav", "x");
            r.Add(ok("saves: na duvida nao aprende", Aprender("C", null, new List<string>(), de).Count == 0));
            using (var preso = new FileStream(Path.Combine(d, @"steam\userdata\9\55\remote\a.sav"),
                                              FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                bool erro = false;
                int antes = Copias("Meu Jogo").Count;
                try
                {
                    Copiar("Meu Jogo", ps, true);
                }
                catch (IOException)
                {
                    erro = true;
                }
                r.Add(ok("saves: arquivo preso nao vira copia pela metade",
                         erro && Copias("Meu Jogo").Count == antes &&
                             Directory.GetFiles(Casa, "*.tmp", SearchOption.AllDirectories).Length == 0));
            }
        }
        finally
        {
            Maior = m0;
            Casa = c0;
            Perfil = p0;
            Docs = d0;
            SteamTeste = null;
        }
        return r;
    }
}
