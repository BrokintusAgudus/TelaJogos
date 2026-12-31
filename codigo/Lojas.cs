// Reconhece as telas do PC e os jogos de fora da Steam (Epic, GOG, Xbox e os que a pessoa adicionar).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

// O que o proprio monitor informa sobre ele (EDID). Funciona mesmo com a tela desligada no Windows.
class Edid
{
    public string Id, Marca, Modelo;
    public int LargCm, AltCm, W, H, Hz;
    public double Polegadas
    {
        get {
            return Math.Sqrt(LargCm * LargCm + AltCm * AltCm) / 2.54;
        }
    }
    public bool EhTV
    {
        get {
            return Polegadas >= 38;
        }
    }
    static readonly Dictionary<string, string> marcas =
        new Dictionary<string, string> { { "GSM", "LG" },        { "SAM", "Samsung" },  { "SEC", "Samsung" },
                                         { "DEL", "Dell" },      { "AUS", "Asus" },     { "ACR", "Acer" },
                                         { "AOC", "AOC" },       { "PHL", "Philips" },  { "BNQ", "BenQ" },
                                         { "SNY", "Sony" },      { "HPN", "HP" },       { "HWP", "HP" },
                                         { "LEN", "Lenovo" },    { "MSI", "MSI" },      { "GBT", "Gigabyte" },
                                         { "XMI", "Xiaomi" },    { "TCL", "TCL" },      { "HEC", "Hisense" },
                                         { "VSC", "ViewSonic" }, { "PNR", "Positivo" }, { "PHC", "Philco" } };
    public static Edid Ler(byte[] b)
    {
        if (b == null || b.Length < 128 || b[0] != 0 || b[1] != 255)
            return null;
        int f = b[8] << 8 | b[9];
        var cod = "" + (char)(64 + (f >> 10 & 31)) + (char)(64 + (f >> 5 & 31)) + (char)(64 + (f & 31));
        string marca;
        marcas.TryGetValue(cod, out marca);
        var e = new Edid { Id = cod + (b[11] << 8 | b[10]).ToString("X4"), Marca = marca, LargCm = b[21],
                           AltCm = b[22] };
        for (int i = 54; i <= 108; i += 18)
            if ((b[i] | b[i + 1]) != 0)
            {
                int w, h, hz;
                Tempo(b, i, out w, out h, out hz);
                e.W = w;
                e.H = h;
                e.Hz = hz;
                break;
            } // o primeiro e o modo preferido
        for (int k = 128; k + 127 < b.Length; k += 128)
            if (b[k] == 2 && b[k + 2] >= 4)
                for (int i = k + b[k + 2]; i + 18 <= k + 127 && (b[i] | b[i + 1]) != 0; i += 18)
                {
                    int w, h, hz;
                    Tempo(b, i, out w, out h, out hz);
                    if (w == e.W && h == e.H && hz > e.Hz && hz <= 600)
                        e.Hz = hz;
                }
        for (int i = 54; i <= 108; i += 18)
            if (b[i] == 0 && b[i + 1] == 0 && b[i + 3] == 0xFC)
                e.Modelo = Regex.Replace(Encoding.ASCII.GetString(b, i + 5, 13).Split('\n')[0], "[^ -~]", "")
                               .Trim(); // nome que a propria tela informa
        // TVs 4K anunciam 60 e 120 Hz por codigo, fora dos modos detalhados
        for (int k = 128; k + 127 < b.Length; k += 128)
            if (b[k] == 2)
                for (int i = k + 4, fim = Math.Min(k + b[k + 2], k + 127); i < fim; i += (b[i] & 31) + 1)
                {
                    int tipo = b[i] >> 5, n = b[i] & 31,
                        ini = tipo == 2                              ? 1
                              : tipo == 7 && n > 1 && b[i + 1] == 14 ? 2
                                                                     : 99;
                    for (int j = ini; j <= n && i + j < fim; j++)
                    {
                        int c = b[i + j];
                        if (tipo == 2 && c > 128 && c <= 192)
                            c &= 127;
                        int hz = e.H == 2160 && e.W == 3840   ? (c == 97 || c == 107    ? 60
                                                                 : c == 118 || c == 119 ? 120
                                                                                        : 0)
                                 : e.H == 1080 && e.W == 1920 ? (c == 16   ? 60
                                                                 : c == 63 ? 120
                                                                           : 0)
                                                              : 0;
                        if (hz > e.Hz)
                            e.Hz = hz;
                    }
                }
        return e;
    }
    static void Tempo(byte[] b, int i, out int w, out int h, out int hz)
    {
        int c = b[i] | b[i + 1] << 8;
        w = b[i + 2] | (b[i + 4] & 0xF0) << 4;
        h = b[i + 5] | (b[i + 7] & 0xF0) << 4;
        long t = (long)(w + (b[i + 3] | (b[i + 4] & 15) << 8)) * (h + (b[i + 6] | (b[i + 7] & 15) << 8));
        hz = t == 0 ? 0 : (int)Math.Round(c * 10000.0 / t);
    }
    public static Edid DoWindows(string id)
    {
        try
        {
            using (var k = Registry.LocalMachine.OpenSubKey(
                       @"SYSTEM\CurrentControlSet\Enum\DISPLAY\" +
                       id)) if (k !=
                                null) foreach (var s in k
                                                   .GetSubKeyNames()) using (var p =
                                                                                 k.OpenSubKey(
                                                                                     s +
                                                                                     @"\Device Parameters"))
            {
                var e = p == null ? null : Ler(p.GetValue("EDID") as byte[]);
                if (e != null)
                {
                    e.Id = id;
                    return e;
                }
            }
        }
        catch (System.Security.SecurityException)
        {
        }
        return null;
    }
}

static class Telas
{
    // Tela grande = a maior; tela rapida = entre as outras, a de mais Hz.
    // So e "tela rapida" se realmente for mais rapida em Hz, ou for monitor acompanhando uma TV, ou tiver
    // resolucao igual/maior. Dois monitores onde o secundario e menor e mais lento (ex.: 1080p 180Hz +
    // 1440x900 75Hz) nao devem jogar os jogos pro monitor menor sem a pessoa pedir.
    public static void Escolher(List<Edid> l, out Edid grande, out Edid rapida)
    {
        var g = grande =
            l.OrderByDescending(x => x.LargCm * x.AltCm).ThenByDescending(x => x.W).FirstOrDefault();
        var outra = l.Where(x => x != g)
                     .OrderByDescending(x => x.Hz)
                     .ThenByDescending(x => x.W)
                     .FirstOrDefault();
        bool fazSentido = outra != null &&
                          (outra.Hz > g.Hz || (g.EhTV && !outra.EhTV) ||
                           outra.W * outra.H >= g.W * g.H);
        rapida = fazSentido ? outra : g;
    }
    public static string Nome(Edid e)
    {
        var tipo = e.EhTV ? "TV" : "Monitor";
        var n = e.Marca ??
                Regex.Replace(e.Modelo ?? "", "^(TV|Monitor)[ -]*", "", RegexOptions.IgnoreCase).Trim();
        return n == "" ? tipo : tipo + " " + n;
    }
    static string Arq(string dir)
    {
        return Path.Combine(dir, "telas_do_pc.txt");
    }
    public static void Esquecer(string dir)
    {
        File.Delete(Arq(dir));
    }
    // A pessoa pode corrigir o nome: algumas telas se apresentam com um codigo.
    public static string Limpo(string n)
    {
        n = Regex.Replace(n ?? "", @"\s+", " ").Trim();
        return n.Length > 20 ? n.Substring(0, 20).Trim() : n;
    }
    public static void Renomear(string dir, string grande, string rapida)
    {
        var n = new[] { Limpo(grande), Limpo(rapida) };
        var d = new[] { Tela.Grande, Tela.Rapida };
        var l = d.Select((x, i) => new[] { x.Id, n[i] == "" ? x.Nome : n[i], "-", x.W.ToString(),
                                           x.H.ToString(), x.Hz.ToString() })
                    .ToArray();
        File.WriteAllLines(Arq(dir), l.Select(x => string.Join("\t", x)).ToArray(), Encoding.UTF8);
        Tela.Usar(l[0], l[1]);
    }
    // Guarda a escolha num arquivo simples: codigo, nome, curto, largura, altura, Hz. A primeira linha e a
    // tela grande.
    public static void Reconhecer(string dir, Action<string> log)
    {
        try
        {
            var lig = Troca.Conectadas();
            if (File.Exists(Arq(dir)))
            {
                var l = File.ReadAllLines(Arq(dir), Encoding.UTF8)
                            .Select(x => x.Split('\t'))
                            .Where(x => x.Length == 6)
                            .ToArray();
                if (l.Length == 2 && (lig.Count == 0 || l.Any(x => lig.Contains(x[0]))) &&
                    (l[0][0] != l[1][0] || lig.Count < 2))
                {
                    int w0, h0, hz0, w1, h1, hz1;
                    bool secPior = l[0][0] != l[1][0] &&
                                   !l[0][1].StartsWith("TV", StringComparison.OrdinalIgnoreCase) &&
                                   int.TryParse(l[0][3], out w0) && int.TryParse(l[0][4], out h0) &&
                                   int.TryParse(l[0][5], out hz0) && int.TryParse(l[1][3], out w1) &&
                                   int.TryParse(l[1][4], out h1) && int.TryParse(l[1][5], out hz1) &&
                                   hz1 <= hz0 && w1 * h1 < w0 * h0;
                    if (!secPior)
                    {
                        Tela.Usar(l[0], l[1]);
                        return;
                    }
                }
            }
            var e = lig.Select(Edid.DoWindows).Where(x => x != null && x.W > 0).ToList();
            if (e.Count == 0)
                return;
            Edid g, r;
            Escolher(e, out g, out r);
            string ng = Nome(g), nr = Nome(r);
            if (g != r && ng == nr)
            {
                ng += " 1";
                nr += " 2";
            }
            Func<Edid, string, string[]> linha = (x, n) =>
                new[] { x.Id, n, "-", x.W.ToString(), x.H.ToString(), x.Hz.ToString() };
            var a = linha(g, ng);
            var b = linha(r, nr);
            File.WriteAllLines(Arq(dir), new[] { string.Join("\t", a), string.Join("\t", b) }, Encoding.UTF8);
            Tela.Usar(a, b);
            log("Telas reconhecidas: " + ng + (g == r ? "" : " e " + nr));
        }
        catch (Exception x)
        {
            log("AVISO: nao reconheci as telas: " + x.Message);
        }
    }
}

class JogoLoja
{
    public string Nome, Titulo, Pasta, Abrir, Loja, Args;
}

static class Lojas
{
    public static readonly HashSet<string> Conhecidos =
        new HashSet<string>(); // jogos que o app ja tem na lista propria
    public static string Simples(string s)
    {
        return Regex.Replace((s ?? "").ToLowerInvariant(), "[^a-z0-9]", "");
    }
    public static bool Igual(string a, string b)
    {
        return Simples(a) != "" && Simples(a) == Simples(b);
    }
    public static bool EhConhecido(string s)
    {
        return Conhecidos.Contains(Simples(s));
    }
    public static string Manual; // arquivo com os jogos que a pessoa adicionou: nome, programa
    static List<JogoLoja> lista = new List<JogoLoja>();
    static DateTime quando, viuManual;
    static DateTime DoManual()
    {
        try
        {
            return Manual != null && File.Exists(Manual) ? File.GetLastWriteTimeUtc(Manual)
                                                         : DateTime.MinValue;
        }
        catch (IOException)
        {
            return viuManual;
        }
    }
    static readonly object trava = new object();
    public static void Esquecer()
    {
        lock (trava) quando = DateTime.MinValue;
    }
    public static List<JogoLoja> Listar()
    {
        lock (trava)
        {
            var dm = DoManual();
            if ((DateTime.Now - quando).TotalMinutes < 5 && dm == viuManual)
                return lista;
            quando = DateTime.Now;
            viuManual = dm; /* o console tambem adiciona jogos */
            var r = new List<JogoLoja>();
            var epPasta = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                @"Epic\EpicGamesLauncher\Data\Manifests");
            Epic(epPasta, r);
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Epic Games\EpicGamesLauncher"))
                {
                    var ad = k == null ? null : k.GetValue("AppDataPath") as string;
                    if (!string.IsNullOrEmpty(ad))
                    {
                        var mp = Path.Combine(ad, "Manifests");
                        if (!string.Equals(mp, epPasta, StringComparison.OrdinalIgnoreCase))
                            Epic(mp, r);
                    }
                }
            }
            catch (System.Security.SecurityException)
            {
            }
            EpicInstalados(
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                             @"Epic\UnrealEngineLauncher\LauncherInstalled.dat"),
                r);
            Gog(r);
            Xbox(r);
            Ubisoft(r);
            Ea(r);
            Rockstar(r);
            Blizzard(r);
            RiotGames(r);
            Manuais(r);
            return lista = r.Where(x => !string.IsNullOrEmpty(x.Nome) && !string.IsNullOrEmpty(x.Pasta) &&
                                        !EhConhecido(x.Nome))
                               .GroupBy(x => x.Nome)
                               .Select(x => x.First())
                               .ToList();
        }
    }
    public static void Reler()
    {
        lock (trava) quando = DateTime.MinValue;
    }
    public static void Epic(string pasta, List<JogoLoja> r)
    {
        try
        {
            if (!Directory.Exists(pasta))
                return;
            foreach (var f in Directory.GetFiles(pasta, "*.item"))
            {
                var t = File.ReadAllText(f);
                Func<string, string> v = k =>
                {
                    var m = Regex.Match(t, "\"" + k + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
                    return m.Success ? Regex.Unescape(m.Groups[1].Value) : "";
                };
                var ap = v("AppName");
                if (ap == "" || ap.StartsWith("UE_") ||
                    Regex.IsMatch(t, "\"bIsIncompleteInstall\"\\s*:\\s*true", RegexOptions.IgnoreCase))
                    continue;
                var loc = v("InstallLocation").Replace('/', '\\');
                if (loc == "")
                    continue;
                var dn = Limpo(v("DisplayName"));
                if (dn == "")
                    dn = Limpo(Path.GetFileName(loc.TrimEnd('\\')));
                r.Add(new JogoLoja { Nome = dn,
                                     Pasta = loc,
                                     Abrir =
                                         "com.epicgames.launcher://apps/" + ap + "?action=launch&silent=true",
                                     Loja = "Epic" });
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (ArgumentException)
        {
        }
    }
    // Fallback oficial da Epic: LauncherInstalled.dat lista todos os jogos instalados mesmo quando Manifests esta em outro disco.
    public static void EpicInstalados(string arq, List<JogoLoja> r)
    {
        try
        {
            if (!File.Exists(arq))
                return;
            var t = File.ReadAllText(arq);
            foreach (Match m in Regex.Matches(t, @"\{[^{}]*""InstallLocation""[^{}]*\}"))
            {
                var b = m.Value;
                Func<string, string> v = k =>
                {
                    var mm = Regex.Match(b, "\"" + k + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
                    return mm.Success ? Regex.Unescape(mm.Groups[1].Value) : "";
                };
                var ap = v("AppName");
                var loc = v("InstallLocation").Replace('/', '\\').TrimEnd('\\');
                if (ap == "" || ap.StartsWith("UE_") || loc == "" || !Directory.Exists(loc))
                    continue;
                if (r.Any(x => x.Loja == "Epic" && string.Equals(x.Pasta.TrimEnd('\\'), loc, StringComparison.OrdinalIgnoreCase)))
                    continue;
                var dn = Limpo(Path.GetFileName(loc));
                if (dn == "")
                    continue;
                r.Add(new JogoLoja { Nome = dn,
                                     Pasta = loc,
                                     Abrir = "com.epicgames.launcher://apps/" + ap + "?action=launch&silent=true",
                                     Loja = "Epic" });
            }
        }
        catch (Exception)
        {
        }
    }
    static void Gog(List<JogoLoja> r)
    {
        try
        {
            using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\GOG.com\Games")) if (
                k != null) foreach (var s in k.GetSubKeyNames()) using (var g = k.OpenSubKey(s))
            {
                var exe = g.GetValue("exe") as string;
                if (exe != null && File.Exists(exe))
                    r.Add(new JogoLoja { Nome = Limpo(g.GetValue("gameName") as string),
                                         Pasta = g.GetValue("path") as string, Abrir = exe, Loja = "GOG" });
            }
        }
        catch (System.Security.SecurityException)
        {
        }
    }
    // Jogos do Xbox Game Pass: abrir pelo shell:AppsFolder ativa o Gaming Services e evita erro de codigo ao
    // iniciar.
    public static string AbrirXbox(string pasta)
    {
        try
        {
            var man = Path.Combine(pasta, @"Content\appxmanifest.xml");
            if (!File.Exists(man))
                return null;
            var t = File.ReadAllText(man);
            var id = Regex.Match(t, "<Identity[^>]*\\sName=\"([^\"]+)\"").Groups[1].Value;
            var ap = Regex.Match(t, "<Application[^>]*\\sId=\"([^\"]+)\"").Groups[1].Value;
            if (id == "" || ap == "")
                return null;
            using (var k = Registry.CurrentUser.OpenSubKey(
                       @"Software\Classes\Local " +
                       @"Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages"))
            {
                if (k == null)
                    return null;
                var pkg = k.GetSubKeyNames().FirstOrDefault(
                    n => n.StartsWith(id + "_", StringComparison.OrdinalIgnoreCase));
                if (pkg == null)
                    return null;
                int u = pkg.LastIndexOf('_');
                if (u <= 0)
                    return null;
                return @"shell:AppsFolder\" + id + "_" + pkg.Substring(u + 1) + "!" + ap;
            }
        }
        catch (Exception)
        {
            return null;
        }
    }
    static void Xbox(List<JogoLoja> r)
    {
        foreach (var d in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady))
            try
            {
                var p = Path.Combine(d.Name, "XboxGames");
                if (Directory.Exists(p))
                    foreach (var j in Directory.GetDirectories(p))
                    {
                        var exe = Path.Combine(j, @"Content\gamelaunchhelper.exe");
                        if (File.Exists(exe))
                            r.Add(new JogoLoja { Nome = Limpo(Path.GetFileName(j)), Pasta = j,
                                                 Abrir = AbrirXbox(j) ?? exe, Loja = "Xbox" });
                    }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
    }
    // Cada loja anota no Windows, ou numa pasta comum, onde o jogo esta. Nada de senha nem de conta.
    static void Cada(string chave, Action<string, RegistryKey> f)
    {
        foreach (var raiz in new[] { @"SOFTWARE\WOW6432Node\", @"SOFTWARE\" })
            try
            {
                using (
                    var k = Registry.LocalMachine.OpenSubKey(
                        raiz +
                        chave)) if (k !=
                                    null) foreach (var s in k.GetSubKeyNames()) using (var g =
                                                                                           k.OpenSubKey(
                                                                                               s)) if (g !=
                                                                                                       null)
                    f(s, g);
            }
            catch (System.Security.SecurityException)
            {
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
    }
    static void Somar(List<JogoLoja> r, JogoLoja j)
    {
        if (r.All(x => !Igual(x.Nome, j.Nome)))
            r.Add(j);
    }
    static void Ubisoft(List<JogoLoja> r)
    {
        Cada(@"Ubisoft\Launcher\Installs",
             (s, g) =>
             {
                 var p = (g.GetValue("InstallDir") as string ?? "").Replace('/', '\\').TrimEnd('\\');
                 if (p != "" && Directory.Exists(p))
                     Somar(r, new JogoLoja { Nome = Limpo(Path.GetFileName(p)), Pasta = p,
                                             Abrir = "uplay://launch/" + s + "/0", Loja = "Ubisoft" });
             });
    }
    static void Ea(List<JogoLoja> r)
    {
        foreach (var c in new[] { "EA Games", "Origin Games" })
            Cada(c, (s, g) =>
                    {
                        var p = (g.GetValue("Install Dir") as string ?? "").TrimEnd('\\');
                        var exe = p == "" ? null : ExeDaEa(p);
                        if (exe != null)
                            Somar(r, new JogoLoja { Nome = Limpo(g.GetValue("DisplayName") as string ?? s),
                                                    Pasta = p, Abrir = exe, Loja = "EA" });
                    });
    }
    public static string ExeDaEa(string pasta)
    {
        try
        {
            var f = Path.Combine(pasta, @"__Installer\installerdata.xml");
            if (!File.Exists(f))
                return null;
            foreach (Match m in Regex.Matches(File.ReadAllText(f),
                                              @"<filePath>\[[^\]]*\]([^<]+\.exe)</filePath>",
                                              RegexOptions.IgnoreCase))
            {
                var e = Path.Combine(pasta, m.Groups[1].Value.TrimStart('\\', '/'));
                if (File.Exists(e))
                    return e;
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (ArgumentException)
        {
        }
        return null;
    }
    static void Rockstar(List<JogoLoja> r)
    {
        Cada("Rockstar Games",
             (s, g) =>
             {
                 if (Regex.IsMatch(s, "launcher|social", RegexOptions.IgnoreCase))
                     return;
                 var p = (g.GetValue("InstallFolder") as string ?? "").TrimEnd('\\');
                 if (p == "" || !Directory.Exists(p))
                     return;
                 var exe = Directory.GetFiles(p, "Play*.exe")
                               .Concat(Directory.GetFiles(p, "*.exe")
                                           .Where(x => !Regex.IsMatch(Path.GetFileName(x),
                                                                      "unins|redist|setup|crash",
                                                                      RegexOptions.IgnoreCase))
                                           .OrderByDescending(x => new FileInfo(x).Length))
                               .FirstOrDefault();
                 if (exe != null)
                     Somar(r, new JogoLoja { Nome = Limpo(s), Pasta = p, Abrir = exe, Loja = "Rockstar" });
             });
    }
    // Battle.net: o programa da loja abre pelo codigo do jogo.
    static readonly Dictionary<string, string> codigos = new Dictionary<string, string>(
        StringComparer.OrdinalIgnoreCase) { { "Diablo IV", "Fen" },
                                            { "Diablo III", "D3" },
                                            { "Diablo II Resurrected", "OSI" },
                                            { "World of Warcraft", "WoW" },
                                            { "Hearthstone", "WTCG" },
                                            { "StarCraft II", "S2" },
                                            { "StarCraft", "S1" },
                                            { "Heroes of the Storm", "Hero" },
                                            { "Call of Duty", "AUKS" },
                                            { "Warcraft III Reforged", "W3" } };
    static void Blizzard(List<JogoLoja> r)
    {
        string loja = null;
        var l = new List<JogoLoja>();
        Cada(@"Microsoft\Windows\CurrentVersion\Uninstall",
             (s, g) =>
             {
                 var u = g.GetValue("UninstallString") as string ?? "";
                 if (u.IndexOf("Blizzard Uninstaller", StringComparison.OrdinalIgnoreCase) < 0)
                     return;
                 var p = (g.GetValue("InstallLocation") as string ?? "").TrimEnd('\\');
                 var n = Limpo(g.GetValue("DisplayName") as string);
                 if (p == "" || !Directory.Exists(p))
                     return;
                 if (n == "Battle.net")
                 {
                     loja = Path.Combine(p, "Battle.net.exe");
                     return;
                 }
                 var c = codigos.FirstOrDefault(x => Igual(x.Key, n)).Value;
                 if (c != null)
                     l.Add(new JogoLoja { Nome = n, Pasta = p, Args = "--exec=\"launch " + c + "\"",
                                          Loja = "Battle.net" });
             });
        if (loja != null && File.Exists(loja))
            foreach (var j in l)
            {
                j.Abrir = loja;
                Somar(r, j);
            }
    }
    // Riot: um arquivo por jogo diz a pasta; o programa da Riot abre pelo nome dele.
    static void RiotGames(List<JogoLoja> r)
    {
        var c = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        try
        {
            var ins = Path.Combine(c, @"Riot Games\RiotClientInstalls.json");
            if (!File.Exists(ins))
                return;
            var m = Regex.Match(File.ReadAllText(ins), "\"rc_(?:default|live)\"\\s*:\\s*\"([^\"]+)\"");
            var exe = m.Groups[1].Value.Replace(@"\\", @"\").Replace('/', '\\');
            if (!File.Exists(exe))
                return;
            foreach (var j in new[] { new[] { "valorant", "VALORANT" },
                                      new[] { "bacon", "Legends of Runeterra" }, new[] { "lion", "2XKO" } })
            {
                var y = Path.Combine(c, @"Riot Games\Metadata\" + j[0] + @".live\" + j[0] +
                                            ".live.product_settings.yaml");
                if (!File.Exists(y))
                    continue;
                var p = Regex.Match(File.ReadAllText(y), "product_install_full_path:\\s*\"([^\"]+)\"")
                            .Groups[1]
                            .Value.Replace('/', '\\');
                if (p != "" && Directory.Exists(p))
                    Somar(r, new JogoLoja { Nome = j[1], Pasta = p, Abrir = exe,
                                            Args = "--launch-product=" + j[0] + " --launch-patchline=live",
                                            Loja = "Riot" });
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    static void Manuais(List<JogoLoja> r)
    {
        try
        {
            if (Manual != null && File.Exists(Manual))
                foreach (var p in File.ReadAllLines(Manual, Encoding.UTF8)
                             .Select(x => x.Split('\t'))
                             .Where(x => x.Length == 2 && File.Exists(x[1])))
                    r.Add(new JogoLoja { Nome = p[0], Pasta = Path.GetDirectoryName(p[1]), Abrir = p[1],
                                         Loja = "Adicionado" });
        }
        catch (IOException)
        {
        }
    }
    public static void Adicionar(string exe)
    {
        var i = System.Diagnostics.FileVersionInfo.GetVersionInfo(exe);
        var n = Limpo(string.IsNullOrWhiteSpace(i.ProductName) ||
                              Regex.IsMatch(i.ProductName, "unreal|unity|bootstrap", RegexOptions.IgnoreCase)
                          ? Path.GetFileNameWithoutExtension(exe)
                          : i.ProductName);
        File.AppendAllText(Manual, n + "\t" + exe + "\r\n", Encoding.UTF8);
        Reler();
    }
    public static void Somar(string nome, string exe)
    {
        if (!File.Exists(Manual) || !File.ReadAllLines(Manual, Encoding.UTF8).Contains(nome + "\t" + exe))
            File.AppendAllText(Manual, nome + "\t" + exe + "\r\n", Encoding.UTF8);
        Reler();
    }
    static string Limpo(string s)
    {
        return Regex.Replace(s ?? "", "[®™\t\r\n]", "").Trim();
    }
    // Jogo ao qual este programa pertence, pela pasta onde ele esta.
    public static string De(string caminho, List<JogoLoja> l)
    {
        if (caminho == null || Regex.IsMatch(Path.GetFileName(caminho),
                                             @"crash|report|redist|setup|unins|anticheat|launcher|helper|battleye|beservice|bedaisy|_be\.exe$",
                                             RegexOptions.IgnoreCase))
            return null;
        foreach (var j in l)
            if (caminho.StartsWith(j.Pasta.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))
                return j.Nome;
        return null;
    }

    public static string[] Testar(string pasta)
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
        var e = new byte[256];
        e[1] = 255;
        e[8] = 0x1E;
        e[9] = 0x6D;
        e[10] = 0x8D;
        e[11] = 0x5C;
        e[21] = 53;
        e[22] = 30; // GSM5C8D, 1920x1080, 60 e 100 Hz
        Action<int, int> modo = (i, hz) =>
        {
            int c = 2200 * 1125 * hz / 10000;
            e[i] = (byte)c;
            e[i + 1] = (byte)(c >> 8);
            e[i + 2] = 0x80;
            e[i + 3] = 0x18;
            e[i + 4] = 0x71;
            e[i + 5] = 0x38;
            e[i + 6] = 0x2D;
            e[i + 7] = 0x40;
        };
        modo(54, 60);
        e[128] = 2;
        e[130] = 4;
        modo(132, 100);
        var m = Edid.Ler(e);
        ok("tela: marca, codigo, tamanho e Hz", m != null && m.Id == "GSM5C8D" && m.Marca == "LG" &&
                                                    m.W == 1920 && m.H == 1080 && m.Hz == 100 && !m.EhTV &&
                                                    Edid.Ler(new byte[9]) == null);
        var q4 = new byte[256];
        q4[1] = 255;
        q4[8] = 0x1E;
        q4[9] = 0x6D;
        int ck = 29700;
        q4[54] = (byte)ck;
        q4[55] = (byte)(ck >> 8);
        q4[56] = 0;
        q4[57] = 0x30;
        q4[58] = 0xF2;
        q4[59] = 0x70;
        q4[60] = 0x5A;
        q4[61] = 0x80;
        q4[128] = 2;
        q4[130] = 7;
        q4[132] = 0x42;
        q4[133] = 95;
        q4[134] = 97;
        var e4 = Edid.Ler(q4);
        ok("tela: TV 4K de 60 Hz anunciada por codigo", e4.W == 3840 && e4.H == 2160 && e4.Hz == 60);
        var perfil4k = new Tela.Dados { W = e4.W, H = e4.H, Hz = e4.Hz };
        ok("tela: novo perfil mantém a saída 4K e a frequência da TV",
           Tela.Valor(perfil4k, "W") == "3840" && Tela.Valor(perfil4k, "H") == "2160" &&
           Tela.Valor(perfil4k, "Hz") == "60" && Tela.Valor(null, "W") == null);
        var tv = new Edid { Id = "SAM1234", Marca = "Samsung", LargCm = 121, AltCm = 68,
                            W = 3840,       H = 2160,          Hz = 60 };
        var velho = new Edid { Id = "DEL1", LargCm = 60, AltCm = 34, W = 1920, H = 1080, Hz = 60 };
        Edid g, r;
        Telas.Escolher(new List<Edid> { m, tv, velho }, out g, out r);
        ok("telas: TV e monitor rapido",
           g == tv && r == m && Telas.Nome(g) == "TV Samsung" && Telas.Nome(r) == "Monitor LG");
        Telas.Escolher(new List<Edid> { m }, out g, out r);
        ok("telas: PC com uma tela so", g == m && r == m);
        var m180 = new Edid { Id = "M1", Modelo = "Main", W = 1920, H = 1080, Hz = 180, LargCm = 53, AltCm = 30 };
        var m900 = new Edid { Id = "M2", Modelo = "Sec", W = 1440, H = 900, Hz = 75, LargCm = 41, AltCm = 26 };
        Telas.Escolher(new List<Edid> { m180, m900 }, out g, out r);
        ok("telas: monitor secundario menor e mais lento nao vira tela rapida", g == m180 && r == m180);
        var pe = Path.Combine(pasta, "epic");
        Directory.CreateDirectory(pe);
        File.WriteAllText(
            Path.Combine(pe, "a.item"),
            "{\"DisplayName\": \"Jogo\\u2122 X\", \"InstallLocation\": \"C:\\\\Jogos\\\\JogoX\", " +
            "\"AppName\": \"abc\", \"LaunchExecutable\": \"x.exe\", \"bIsIncompleteInstall\": false}");
        File.WriteAllText(Path.Combine(pe, "b.item"),
                          "{\"DisplayName\": \"Unreal\", \"InstallLocation\": \"C:\\\\UE\", \"AppName\": " +
                          "\"UE_5\", \"LaunchExecutable\": \"u.exe\"}");
        {
            var ea = Path.Combine(pasta, "ea");
            Directory.CreateDirectory(Path.Combine(ea, "__Installer"));
            File.WriteAllText(Path.Combine(ea, "jogo.exe"), "");
            File.WriteAllText(
                Path.Combine(ea, @"__Installer\installerdata.xml"),
                "<filePath>[HKEY_LOCAL_MACHINE\\X\\Install " +
                "Dir]falta.exe</filePath><filePath>[HKEY_LOCAL_MACHINE\\X\\Install Dir]jogo.exe</filePath>");
            ok("jogo da EA: acha o programa certo",
               ExeDaEa(ea) == Path.Combine(ea, "jogo.exe") && ExeDaEa(pasta) == null);
        }
        var l = new List<JogoLoja>();
        Epic(pe, l);
        ok("jogo da Epic e lido", l.Count == 1 && l[0].Nome == "Jogo X" && l[0].Pasta == @"C:\Jogos\JogoX" &&
                                      l[0].Abrir.Contains("apps/abc?"));
        ok("jogo de outra loja e percebido aberto",
           De(@"c:\jogos\JogoX\bin\x.exe", l) == "Jogo X" && De(@"C:\Jogos\JogoX2\x.exe", l) == null &&
               De(@"C:\Jogos\JogoX\CrashReport.exe", l) == null && De(null, l) == null);
        ok("telas: sem marca conhecida, usa o nome que a tela informa",
           Telas.Nome(new Edid { Modelo = "TVPHILCOROKU", LargCm = 110, AltCm = 62 }) == "TV PHILCOROKU" &&
               Telas.Nome(new Edid { Modelo = "X27", LargCm = 60, AltCm = 34 }) == "Monitor X27" &&
               Telas.Nome(new Edid { LargCm = 60, AltCm = 34 }) == "Monitor");
        ok("telas: nome digitado",
           Telas.Limpo("  Minha\ttela  da sala que nao acaba mais ") == "Minha tela da sala q" &&
               Telas.Limpo(null) == "");
        foreach (var id in Troca.Conectadas())
        {
            var x = Edid.DoWindows(id);
            o.Add(x == null ? "tela " + id + ": sem informacao"
                            : string.Format("tela {0}: {1}, {2:0}\", {3}x{4} a {5} Hz", id, Telas.Nome(x),
                                            x.Polegadas, x.W, x.H, x.Hz));
        }
        o.Add("jogos de outras lojas: " + Listar().Count);
        return o.ToArray();
    }
}
