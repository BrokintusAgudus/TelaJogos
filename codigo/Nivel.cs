// Nivel console: junta os ajustes certos para as pecas da pessoa com o multi frame gen, controlado por aqui.
// O gerador e o MFG-Unlocker, de dashdogy (MIT, github.com/dashdogy/MFG-Unlocker): o app busca na pagina
// dele, confere, coloca no jogo e manda no lugar do menu dele. So em jogo offline, so quando a pessoa liga, e
// tudo o que entra no jogo fica anotado para sair igual.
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

static class NivelConsole
{
    public const int AUTO = 1;
    public const string PASTA = "MFG-Unlocker", MEU = "TelaJogos-Gerador", XESS = "RTXMFG-XeSS",
                        STREAM = "RTXMFG-Streamline";
    // ---- As pecas, cada uma da pagina oficial de quem fez, com a assinatura esperada.
    class Peca
    {
        public string Nome, Link, Soma, Zip, SomaZip;
        public long Tam;
    }
    const string
        MOD = "https://github.com/dashdogy/MFG-Unlocker/releases/download/v1.8.2/MFGUnlocker-v1.8.2.zip",
        SMOD = "b8cd74e4aed75478e0a93e81e66c26fcb3e4ee22ea4533e3d95df4b2f16c1a35",
        XE = "https://raw.githubusercontent.com/intel/xess/v3.0.2/bin/";
    static readonly Peca[] pecas = {
        new Peca { Nome = "MFGUnlocker.dll", Zip = MOD, SomaZip = SMOD, Tam = 7198261,
                   Soma = "b61d7f8441a369b2b2c795b73ed4a17d2ca379ed26ab48f45bd31c50a442089a" },
        new Peca { Nome = "sl.interposer.dll", Zip = MOD, SomaZip = SMOD, Tam = 7198261,
                   Soma = "8c87c9499461da561edd529aa9bf7831d67d7b94ebb1c1a5ed54ef4934e1ea4c" },
        new Peca { Nome = "nvngx_dlssg.dll",
                   Link = "https://raw.githubusercontent.com/NVIDIA/DLSS/v310.9.16/lib/Windows_x86_64/rel/" +
                          "nvngx_dlssg.dll",
                   Tam = 7506544, Soma = "8d59d49b36410dd6b62fef2503a5871d347415bd85d943fa0848563a95dd50c7" },
        new Peca { Nome = "libxess_fg.dll", Link = XE + "libxess_fg.dll", Tam = 22957432,
                   Soma = "ec5e0c65e075570c6ede72618bb666d0be0c2e10b2ea9762c0fe8cb8e375ab27" },
        new Peca { Nome = "libxell.dll", Link = XE + "libxell.dll", Tam = 415368,
                   Soma = "d2030dcd694fda8f2ec7e044b13e6db8f0b56d4ba9113a5efad334e3f3ded8c7" }
    };
    public static Func<string, string, string> Buscar = Trazer; // os testes trocam por arquivos falsos
    public static string Hash(string f)
    {
        using (var s = File.OpenRead(f)) return Hash(s);
    }
    static string Hash(Stream s)
    {
        using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(s))
            .Replace("-", "")
            .ToLowerInvariant();
    }
    static void Descer(string link, string para, long tam)
    {
        using (var r = Atualiza.Pedir(link).GetResponse())
        {
            if (r.ResponseUri.Scheme != "https")
                throw new InvalidDataException();
            using (var e = r.GetResponseStream()) using (var s = File.Create(para))
            {
                var b = new byte[65536];
                long t = 0;
                int q;
                while ((q = e.Read(b, 0, b.Length)) > 0)
                {
                    t += q;
                    if (t > tam)
                        throw new InvalidDataException();
                    s.Write(b, 0, q);
                }
            }
        }
    }
    // A mesma peca, ja conferida, num jogo que o app ajustou ou em outro jogo instalado. So vale se for
    // identica a oficial: uma versao diferente nunca e aproveitada.
    public static Func<IEnumerable<string>> Pastas = () => Programa.Instalados().Select(x => x.Pasta);
    static string NoPc(string dir, string nome, string soma, long tam)
    {
        Func<string, bool> igual = f =>
        {
            try
            {
                return File.Exists(f) && Hash(f) == soma;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        };
        var casa = Path.Combine(Mapa.Teste ?? dir, "nivel");
        if (Directory.Exists(casa))
            foreach (var t in Directory.GetFiles(casa, "*.txt"))
                foreach (var x in File.ReadAllLines(t, Encoding.UTF8).Select(q => q.Split('\t')))
                    if (x.Length == 4 &&
                        (x[0] == "novo" && x[2] == soma || x[0] == "troca" && x[3] == soma) && igual(x[1]))
                        return x[1];
        string achei = null;
        foreach (var p in Pastas().Where(x => !string.IsNullOrEmpty(x) && Directory.Exists(x)))
        {
            Juntar(new DirectoryInfo(p), 2,
                   f =>
                   {
                       if (achei == null && f.Name.Equals(nome, StringComparison.OrdinalIgnoreCase) &&
                           (tam == 0 || f.Length == tam) && igual(f.FullName))
                           achei = f.FullName;
                   });
            if (achei != null)
                break;
        }
        return achei;
    }
    static Action<string> aoBaixar = s => {};
    // Falta baixar alguma peca para este caso?
    public static bool Completo(string dir, Caso c)
    {
        var l = new List<string> { "MFGUnlocker.dll" };
        if (c.Tipo == "xe")
            l.AddRange(new[] { "libxess_fg.dll", "libxell.dll" });
        if (c.Tipo == "entrada")
            l.Add("sl.interposer.dll");
        if (c.Gerador != null)
            l.Add("nvngx_dlssg.dll");
        return c.Tipo == "meu" || c.Tipo == "video" || c.Tipo == "outro" ||
               l.All(x => File.Exists(Path.Combine(dir, "nivel", x)));
    }
    // Devolve o arquivo pronto e conferido: o guardado, o de outro jogo do PC ou, so em ultimo caso, o da
    // pagina oficial.
    static string Trazer(string dir, string nome)
    {
        var p = pecas.First(x => x.Nome == nome);
        var casa = Path.Combine(dir, "nivel");
        Directory.CreateDirectory(casa);
        var f = Path.Combine(casa, nome);
        if (File.Exists(f) && Hash(f) == p.Soma)
            return f;
        var tmp = f + ".tmp";
        var zip = Path.Combine(casa, "mod.zip.tmp");
        try
        {
            var ja = NoPc(dir, nome, p.Soma, p.Zip == null ? p.Tam : 0);
            if (ja == null)
                aoBaixar("Baixando da página oficial");
            if (ja != null)
                File.Copy(ja, tmp, true);
            else if (p.Zip == null)
                Descer(p.Link, tmp, p.Tam);
            else
            {
                Descer(p.Zip, zip, p.Tam);
                if (Hash(zip) != p.SomaZip)
                    throw new InvalidDataException();
                using (var z = ZipFile.OpenRead(zip)) using (
                    var e = z.Entries.First(x => x.Name == nome).Open()) using (var s = File.Create(tmp))
                    e.CopyTo(s);
            }
            if (Hash(tmp) != p.Soma)
                throw new InvalidDataException();
            File.Delete(f);
            File.Move(tmp, f);
            return f;
        }
        finally
        {
            try
            {
                File.Delete(tmp);
                File.Delete(zip);
            }
            catch (IOException)
            {
            }
        }
    }

    // ---- A placa da pessoa.
    public static string Familia(string placa, double video)
    {
        if (video > 0 && video < 3)
            return "";
        var p = placa ?? "";
        return Regex.IsMatch(p, @"RTX *A?\d", RegexOptions.IgnoreCase)         ? "rtx"
               : Regex.IsMatch(p, @"\bRX *\d|Radeon", RegexOptions.IgnoreCase) ? "amd"
               : Regex.IsMatch(p, @"\bArc\b", RegexOptions.IgnoreCase)         ? "intel"
               : Regex.IsMatch(p, @"GTX *1[06]", RegexOptions.IgnoreCase)      ? "gtx"
                                                                               : "";
    }
    // 32.0.16.2147 e o 621.47 que a NVIDIA mostra.
    public static double Driver(string v)
    {
        var d = (v ?? "").Replace(".", "");
        int n;
        return d.Length >= 5 && int.TryParse(d.Substring(d.Length - 5), out n) ? n / 100.0 : 0;
    }
    static double DriverNvidia()
    {
        try
        {
            using (var k =
                       Registry.LocalMachine.OpenSubKey(
                           @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-" +
                           @"08002be10318}")) if (k != null) foreach (var s in k.GetSubKeyNames()
                                                                          .Where(x => Regex.IsMatch(
                                                                                     x, @"^\d{4}$")))
            try
            {
                using (var p =
                           k.OpenSubKey(s)) if ((p.GetValue("DriverDesc") as string ?? "")
                                                    .IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >=
                                                0) return Driver(p.GetValue("DriverVersion") as string);
            }
            catch (System.Security.SecurityException)
            {
            }
        }
        catch (System.Security.SecurityException)
        {
        }
        return 0;
    }

    // ---- O jogo da pessoa: qual programa, que gerador ele ja tem e por onde da para entrar.
    public class Caso
    {
        public string Tipo = "", Exe, Pasta, Dll, Gerador, MinhaDll;
        public int Bits;
        public bool So9, Gl, Meu;
        public Caso ComMeu()
        {
            return new Caso { Tipo = "meu", Exe = Exe, Pasta = Pasta, Dll = MinhaDll, Bits = Bits };
        }
        public bool Serve
        {
            get {
                return Tipo == "video" || Tipo == "dlss" || Tipo == "xe" || Tipo == "entrada" ||
                       Tipo == "outro" || Tipo == "meu";
            }
        }
    }
    static readonly Regex fora =
        new Regex(@"launch|bootstrap|crash|report|redist|setup|install|unins|helper|config|settings|editor|" +
                  @"server|benchmark|dotnet|directx|vc_|cef|webview|touchup|cleanup|updater|patch|repair|" +
                  @"cleaner|analyzer|dump",
                  RegexOptions.IgnoreCase);
    static readonly string[] portas = { "version.dll",   "winmm.dll",     "dinput8.dll", "winhttp.dll",
                                        "dxgi.dll",      "d3d12.dll",     "d3d11.dll",   "xinput9_1_0.dll",
                                        "xinput1_3.dll", "xinput1_4.dll", "dsound.dll",  "wininet.dll" },
                             dono = { "version.dll", "winmm.dll", "dinput8.dll",    "winhttp.dll", "dxgi.dll",
                                      "d3d12.dll",   "d3d11.dll", "OptiScaler.ini", "RTXMFG.dll" };
    // Nomes que ja se sabe que funcionam em cada jogo, da lista publica do mod.
    static readonly KeyValuePair<string, string>[] sabidas = {
        P(@"Cyberpunk", "xinput9_1_0.dll"),
        P(@"Witcher 3|Dying Light|Dragon's Dogma 2|Onimusha|Enshrouded|Dark Ages|Planet Zoo 2|Vampire " +
          @"Survivors|^Subnautica$|^The Forest",
          "winmm.dll"),
        P(@"Crimson Desert", "d3d12.dll"),
        P(@"Last of Us Part II|Indiana Jones|Sekiro|Farming Simulator 25|XCOM 2", "dinput8.dll"),
        P(@"Fallout 4|Jedi: Fallen Order", "winhttp.dll"),
        P(@"Mirror's Edge Catalyst", "dxgi.dll")
    };
    static KeyValuePair<string, string> P(string a, string b)
    {
        return new KeyValuePair<string, string>(a, b);
    }
    static void Juntar(DirectoryInfo d, int fundo, Action<FileInfo> f)
    {
        try
        {
            foreach (var x in d.GetFiles())
                f(x);
            if (fundo < 7)
                foreach (var s in d.GetDirectories())
                    if ((s.Attributes & FileAttributes.ReparsePoint) == 0 && s.Name != PASTA &&
                        s.Name != XESS && s.Name != STREAM)
                        Juntar(s, fundo + 1, f);
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (IOException)
        {
        }
    }
    // O que um programa de 64 bits pede ao Windows quando abre. null = 32 bits ou nao entendi.
    public static HashSet<string> Pede(string arq)
    {
        int b;
        var l = Pede(arq, out b);
        return b == 64 ? l : null;
    }
    // Junta o que pedem as dlls do proprio jogo: em muito motor o programa e so uma casca e quem abre a placa
    // e a dll do lado.
    static void Somar(HashSet<string> pede, string pasta)
    {
        var vistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int volta = 0; volta < 2; volta++)
            foreach (var n in pede.Where(x => vistas.Add(x)).ToArray())
            {
                var f = Path.Combine(pasta, n);
                if (vistas.Count > 120 || !File.Exists(f))
                    continue;
                var m = Pede(f);
                if (m != null)
                    pede.UnionWith(m);
            }
    }
    public static HashSet<string> Importa(string arq, out int bits)
    {
        return Pede(arq, out bits);
    }
    // O que o app pos ou trocou neste jogo, pelas anotacoes dele.
    public static List<string> Feito(string dir, string jogo)
    {
        var o = new List<string>();
        foreach (var x in Linhas(dir, jogo))
            if (x[0] == "novo")
                o.Add(Idioma.T("Arquivo colocado") + ": " + x[1]);
            else if (x[0] == "troca")
                o.Add(Idioma.T("Arquivo trocado, com o original guardado") + ": " + x[1]);
            else if (x[0] == "nv")
                o.Add(Idioma.T("Perfil do jogo no driver da NVIDIA") + ": " + x[1]);
            else if (x[0] == "outro")
                o.Add(Idioma.T("Arquivo ajustado") + ": " + Path.Combine(x[1], "dlss-enabler.ini"));
        return o;
    }
    // bits = 64, 32 ou 0 quando o arquivo e fechado (jogo do Xbox).
    static HashSet<string> Pede(string arq, out int bits)
    {
        bits = 0;
        try
        {
            using (var f = File.OpenRead(arq)) using (var r = new BinaryReader(f))
            {
                if (r.ReadUInt16() != 0x5A4D)
                    return null;
                f.Position = 0x3C;
                long pe = r.ReadUInt32();
                f.Position = pe;
                if (r.ReadUInt32() != 0x4550)
                    return null;
                int maq = r.ReadUInt16();
                if (maq != 0x8664 && maq != 0x14C)
                    return null;
                int n = r.ReadUInt16();
                f.Position = pe + 20;
                int so = r.ReadUInt16();
                f.Position = pe + 24 + (maq == 0x8664 ? 120 : 104);
                uint rva = r.ReadUInt32();
                var sec = new List<uint[]>();
                f.Position = pe + 24 + so;
                for (int i = 0; i < n && i < 96; i++)
                {
                    r.ReadBytes(8);
                    uint vs = r.ReadUInt32(), va = r.ReadUInt32(), rs = r.ReadUInt32(), rp = r.ReadUInt32();
                    r.ReadBytes(16);
                    sec.Add(new[] { va, Math.Max(vs, rs), rp });
                }
                Func<uint, long> onde = v =>
                {
                    var s = sec.FirstOrDefault(x => v >= x[0] && v < (long)x[0] + x[1]);
                    return s == null ? -1 : (long)v - s[0] + s[2];
                };
                var l = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                long p = onde(rva);
                for (int i = 0; p > 0 && i < 400; i++, p += 20)
                {
                    f.Position = p + 12;
                    uint nome = r.ReadUInt32();
                    if (nome == 0)
                        break;
                    long q = onde(nome);
                    if (q < 0)
                        break;
                    f.Position = q;
                    var sb = new StringBuilder();
                    int c;
                    while (sb.Length < 80 && (c = f.ReadByte()) > 0)
                        sb.Append((char)c);
                    l.Add(sb.ToString());
                }
                bits = maq == 0x8664 ? 64 : 32;
                return l;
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
    public static string PastaDo(Jogo g)
    {
        var id = Regex.Match(g.Abrir ?? "", @"rungameid/(\d+)$").Groups[1].Value;
        if (id != "")
            return Programa.PastaPorId(id);
        var o = Programa.Instalados().FirstOrDefault(x => x.Nome == g.Nome ||
                                                          g.Abrir != null && x.Abrir == g.Abrir);
        return o != null ? o.Pasta : File.Exists(g.Abrir ?? "") ? Path.GetDirectoryName(g.Abrir) : null;
    }
    public static Caso Olhar(Jogo g, string pasta)
    {
        var m = Maquina.Atual;
        var fam = Familia(m.Placa, m.VideoGB);
        // Qualquer placa dedicada ou integrada com >= 2 GB pode usar XeSS-FG standalone ou TelaJogos-Gerador.
        if (fam == "" && (m.VideoGB == 0 || m.VideoGB >= 2) && !string.IsNullOrEmpty(m.Placa))
            fam = "univ";
        var c = Olhar(g, pasta, fam, fam == "rtx" ? DriverNvidia() : 0);
        // RTX com driver mais antigo: tenta XeSS-FG standalone antes de bloquear por driver.
        if (c.Tipo == "driver" && c.Dll != null)
            c.Tipo = "xe";
        PelaPlaca(c, m.Placa, NaPlaca.Tem);
        if (m.VideoGB > 0 && m.VideoGB < 1)
            c.Meu = false;
        // Fallback universal: se MFG-Unlocker/driver nao entrou, usa o gerador proprio DX10/11/12 (qualquer placa).
        if (!c.Serve && c.Meu)
            c = c.ComMeu();
        if (!c.Serve && !c.Meu)
            return c;
        var id = Ficha.Numero(g) ?? "";
        if (id == "")
            return c;
        bool? on;
        string js = null;
        try
        {
            on = NaLoja(js = Atualiza.Texto("https://store.steampowered.com/api/appdetails?appids=" + id +
                                            "&filters=categories&l=english"));
        }
        catch (WebException)
        {
            on = null;
        }
        catch (IOException)
        {
            on = null;
        }
        if (on != false)
        {
            c.Meu = false;
            c.Tipo = on == true ? "online" : "loja";
            if (on == true && SemProtecao(js))
                PelaPlaca(c, m.Placa, NaPlaca.Tem, true);
        }
        return c;
    }
    // Onde nada entra na pasta do jogo, a propria placa cria os quadros. Video integrado da AMD tambem serve:
    // quem responde e o driver.
    static void PelaPlaca(Caso c, string placa, Func<string, bool> tem, bool pvp = false)
    {
        if (string.IsNullOrEmpty(c.Exe) ||
            !pvp && c.Tipo != "velho" && c.Tipo != "ocupado" && c.Tipo != "placa" && c.Tipo != "driver")
            return;
        var fam = Regex.IsMatch(placa ?? "", @"Radeon|\bRX *\d", RegexOptions.IgnoreCase) ? "amd"
                                                                                          : Familia(placa, 0);
        if (NaPlaca.Aceita(fam, placa, fam == "rtx" ? DriverDe() : 0, c.Bits, c.So9, c.Gl) && tem(fam))
            c.Tipo = "video";
    }
    // Tem partida pela internet, mas tambem de um jogador e sem protecao: ali so a placa cria quadros, e
    // nenhum arquivo entra no jogo.
    public static bool SemProtecao(string json)
    {
        var l = Regex.Matches(json ?? "", "\"id\":\\s*(\\d+)")
                    .Cast<Match>()
                    .Select(x => x.Groups[1].Value)
                    .ToList();
        return l.Contains("2") && !l.Contains("8") && !l.Contains("20");
    }
    static Func<double> DriverDe = DriverNvidia;
    // A ficha da loja: sem modo de um jogador, MMO, competitivo pela internet ou protegido pela Steam, o app
    // nao poe a mao. null = nao deu para saber.
    public static bool? NaLoja(string json)
    {
        if (!Regex.IsMatch(json ?? "", "\"success\":\\s*true"))
            return null;
        var l =
            Regex.Matches(json, "\"id\":\\s*(\\d+)").Cast<Match>().Select(x => x.Groups[1].Value).ToList();
        if (l.Count == 0)
            return null;
        return !l.Contains("2") || l.Contains("8") || l.Contains("20") || l.Contains("36");
    }
    public static Caso Olhar(Jogo g, string pasta, string fam, double driver)
    {
        var c = new Caso();
        if (Mapa.Protegido(g.Titulo, null) || Mapa.Protegido(g.Nome, pasta) ||
            pasta != null && Mapa.Protegido(Path.GetFileName(pasta.TrimEnd('\\')), null))
        {
            c.Tipo = "online";
            return c;
        }
        if (pasta == null || !Directory.Exists(pasta))
        {
            c.Tipo = "sempasta";
            return c;
        }
        if (pasta.IndexOf(@"\WindowsApps", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            c.Tipo = "sempasta";
            return c;
        }
        bool guarda = false;
        var exes = new List<FileInfo>();
        var ger = new List<string>();
        bool dlssg = false;
        Juntar(new DirectoryInfo(pasta), 0,
               f =>
               {
                   var n = f.Name.ToLowerInvariant();
                   if (n.EndsWith(".exe") && !fora.IsMatch(n))
                       exes.Add(f);
                   else if (n == "nvngx_dlssg.dll")
                   {
                       ger.Add(f.FullName);
                       dlssg = true;
                   }
                   else if (n == "sl.dlss_g.dll")
                       dlssg = true;
                   else if (n.EndsWith(".sys") && f.Length > 20000)
                       guarda = true;
               });
        if (guarda)
        {
            c.Tipo = "online";
            return c;
        } // programa que roda junto do Windows, na pasta do jogo: e protecao
        var procs = (g.Procs ?? new string[0]).Select(x => x.TrimEnd('*')).ToArray();
        var e = exes.OrderByDescending(
                        f => procs.Any(p => string.Equals(p, Path.GetFileNameWithoutExtension(f.Name),
                                                          StringComparison.OrdinalIgnoreCase))
                                 ? 3
                             : f.Name.EndsWith("-Win64-Shipping.exe", StringComparison.OrdinalIgnoreCase) ? 2
                             : File.Exists(Path.Combine(f.DirectoryName, "UnityPlayer.dll"))              ? 1
                                                                                                          : 0)
                    .ThenByDescending(f => f.Length)
                    .FirstOrDefault();
        if (e == null)
        {
            c.Tipo = "sempasta";
            return c;
        }
        c.Exe = e.FullName;
        c.Pasta = e.DirectoryName;
        if (File.Exists(Path.Combine(c.Pasta, "dlss-enabler.ini")) && fam == "rtx")
        {
            c.Tipo = "outro";
            return c;
        }
        var pede = Pede(c.Exe, out c.Bits);
        if (pede == null)
        {
            c.Tipo = "velho";
            return c;
        }
        Somar(pede, c.Pasta);
        c.So9 =
            (pede.Contains("d3d9.dll") || pede.Contains("d3d8.dll") || pede.Contains("ddraw.dll")) &&
            !new[] { "d3d10.dll", "d3d11.dll", "d3d12.dll", "dxgi.dll", "opengl32.dll", "vulkan-1.dll" }.Any(
                pede.Contains);
        c.Gl = !pede.Contains("d3d11.dll") && !pede.Contains("d3d12.dll") && !pede.Contains("dxgi.dll") &&
               !pede.Contains("vulkan-1.dll") &&
               (pede.Contains("opengl32.dll") || Directory.Exists(Path.Combine(c.Pasta, "jre64")) ||
                Directory.Exists(Path.Combine(c.Pasta, "jre")));
        if (c.Bits != 64)
        {
            c.Tipo = "velho";
            return c;
        }
        var u = Path.Combine(c.Pasta, "UnityPlayer.dll");
        if (File.Exists(u))
        {
            var mais = Pede(u);
            if (mais != null)
                pede.UnionWith(mais);
        }
        PelaMinha(c, pede);
        if (pede.Contains("d3d9.dll") && !pede.Contains("d3d11.dll") && !pede.Contains("d3d12.dll") &&
            !pede.Contains("dxgi.dll") && !dlssg)
        {
            c.Tipo = "velho";
            return c;
        }
        if (fam == "")
        {
            c.Tipo = "placa";
            return c;
        }
        if (dono.Any(x => File.Exists(Path.Combine(c.Pasta, x))) ||
            Directory.Exists(Path.Combine(c.Pasta, "OptiScaler")))
        {
            c.Tipo = "ocupado";
            return c;
        }
        var sab =
            sabidas.FirstOrDefault(x => Regex.IsMatch(g.Titulo ?? "", x.Key, RegexOptions.IgnoreCase)).Value;
        c.Dll = sab ?? portas.FirstOrDefault(x => pede.Contains(x) && !File.Exists(Path.Combine(c.Pasta, x)));
        if (c.Dll == null)
        {
            c.Tipo = "velho";
            return c;
        }
        c.Tipo = fam != "rtx" ? "xe" : dlssg ? "dlss" : driver >= 621.24 ? "entrada" : "driver";
        if (c.Tipo == "dlss")
            c.Gerador = ger.FirstOrDefault(Antigo);
        return c;
    }
    // O gerador do TelaJogos: qualquer placa, DirectX 10, 11 e 12 de 64 bits (inclusive HDR). Atende por
    // estes quatro nomes e repassa tudo ao Windows. Nao entra onde ja ha outro mod.
    static readonly string[] minhas = { "version.dll", "winmm.dll", "winhttp.dll", "dinput8.dll" };
    static void PelaMinha(Caso c, HashSet<string> pede)
    {
        c.Meu = false;
        bool unity = File.Exists(Path.Combine(
                 c.Pasta, "UnityPlayer.dll")) /* pede OpenGL ao abrir, mas desenha com DirectX */,
             dx = unity || pede.Contains("d3d11.dll") || pede.Contains("d3d12.dll") ||
                  pede.Contains("dxgi.dll") || pede.Contains("d3d10.dll") || pede.Contains("d3d10_1.dll") ||
                  pede.Contains("d3dcompiler_47.dll") || pede.Contains("d3dcompiler_43.dll"),
             so9 = pede.Contains("d3d9.dll") && !dx;
        if (c.Bits != 64 || c.So9 || c.Gl && !unity || so9 || pede.Contains("vulkan-1.dll") && !dx)
            return;
        if (!string.Equals(Environment.GetFolderPath(Environment.SpecialFolder.System),
                           @"C:\Windows\System32", StringComparison.OrdinalIgnoreCase))
            return; // a peca repassa para esta pasta
        if (dono.Any(x => File.Exists(Path.Combine(c.Pasta, x))) ||
            Directory.Exists(Path.Combine(c.Pasta, "OptiScaler")) ||
            File.Exists(Path.Combine(c.Pasta, "dlss-enabler.ini")))
            return;
        c.MinhaDll = minhas.FirstOrDefault(pede.Contains);
        c.Meu = c.MinhaDll != null;
    }
    static string Embutido(string dir)
    {
        var casa = Path.Combine(dir, "nivel");
        Directory.CreateDirectory(casa);
        var f = Path.Combine(casa, "gerador.dll");
        byte[] b;
        using (var s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(
                   "gerador.dll")) using (var m = new MemoryStream())
        {
            s.CopyTo(m);
            b = m.ToArray();
        }
        if (!File.Exists(f) || !File.ReadAllBytes(f).SequenceEqual(b))
        {
            File.WriteAllBytes(f + ".tmp", b);
            File.Delete(f);
            File.Move(f + ".tmp", f);
        }
        return f;
    }
    static string Vezes(string pasta)
    {
        return Path.Combine(pasta, MEU, "gerador_vezes.txt");
    }
    // Antes da 310.7 a NVIDIA so cria um quadro por vez nas RTX 20, 30 e 40.
    public static bool Antigo(string arq)
    {
        try
        {
            var v = System.Diagnostics.FileVersionInfo.GetVersionInfo(arq);
            return v.FileMajorPart > 0 &&
                   (v.FileMajorPart < 310 || v.FileMajorPart == 310 && v.FileMinorPart < 7);
        }
        catch (IOException)
        {
            return false;
        }
    }

    // ---- Colocar e tirar. O diario e escrito antes de cada arquivo: se a luz cair no meio, da para
    // desfazer.
    static string Limpo(string jogo)
    {
        return Regex.Replace(jogo, @"[^\w\-. ]", "_");
    }
    static string Diario(string dir, string jogo)
    {
        return Path.Combine(Mapa.Teste ?? dir, "nivel", Limpo(jogo) + ".txt");
    }
    static List<string[]> Linhas(string dir, string jogo)
    {
        try
        {
            var f = Diario(dir, jogo);
            return File.Exists(f) ? File.ReadAllLines(f, Encoding.UTF8)
                                        .Select(x => x.Split('\t'))
                                        .Where(x => x.Length == 4)
                                        .ToList()
                                  : new List<string[]>();
        }
        catch (IOException)
        {
            return new List<string[]>();
        }
    }
    static void Anotar(string dir, string jogo, params string[] l)
    {
        var f = Diario(dir, jogo);
        Directory.CreateDirectory(Path.GetDirectoryName(f));
        File.AppendAllText(f, string.Join("\t", l) + "\r\n", Encoding.UTF8);
    }
    public static bool Ligado(string dir, string jogo)
    {
        return Linhas(dir, jogo).Any(x => x[0] == "caso");
    }
    static string[] CasoDe(string dir, string jogo)
    {
        return Linhas(dir, jogo).LastOrDefault(x => x[0] == "caso");
    } // caso, tipo, pasta, fator
    // Algo sumiu da pasta do jogo: atualizacao da loja ou antivirus.
    public static bool Falta(string dir, string jogo)
    {
        return Linhas(dir, jogo).Any(x => x[0] == "novo" && !File.Exists(x[1]));
    }
    public static string TipoDe(string dir, string jogo)
    {
        var l = CasoDe(dir, jogo);
        return l == null ? "" : l[1];
    }
    public static int Fator(string dir, string jogo)
    {
        var l = CasoDe(dir, jogo);
        int f;
        return l != null && int.TryParse(l[3], out f) ? f : 0;
    }
    public const string DLL_DLSS5 = "nvngx_dlssnr.dll";
    public static bool PodeDlss5(string tipo)
    {
        return tipo == "dlss" || tipo == "entrada";
    }
    public static string PastaNivel(string dir)
    {
        var p = Path.Combine(Mapa.Teste ?? dir, "nivel");
        Directory.CreateDirectory(p);
        return p;
    }
    public static string AcharDllDlss5(string dir, string pastaJogo)
    {
        if (!string.IsNullOrEmpty(pastaJogo))
        {
            var a = Path.Combine(pastaJogo, DLL_DLSS5);
            if (File.Exists(a))
                return a;
            var b = Path.Combine(pastaJogo, PASTA, DLL_DLSS5);
            if (File.Exists(b))
                return b;
        }
        var c = Path.Combine(Mapa.Teste ?? dir, "nivel", DLL_DLSS5);
        return File.Exists(c) ? c : null;
    }
    public static bool TemDllDlss5(string dir, string jogo)
    {
        var l = CasoDe(dir, jogo);
        return l != null && AcharDllDlss5(dir, l[2]) != null;
    }
    public static bool Dlss5(string dir, string jogo)
    {
        var l = Linhas(dir, jogo).LastOrDefault(x => x[0] == "dlss5");
        return l != null && l[1] == "1";
    }
    public static bool PorDlss5(string dir, string jogo, bool ligar)
    {
        var l = CasoDe(dir, jogo);
        if (l == null || !PodeDlss5(l[1]))
            return false;
        if (ligar)
        {
            var pasta = l[2];
            var naPasta = Path.Combine(pasta, DLL_DLSS5);
            var noMod = Path.Combine(pasta, PASTA, DLL_DLSS5);
            if (!File.Exists(naPasta) && !File.Exists(noMod))
            {
                var src = Path.Combine(Mapa.Teste ?? dir, "nivel", DLL_DLSS5);
                if (!File.Exists(src))
                    return false;
                Criar(dir, jogo, Path.Combine(pasta, PASTA));
                Botar(dir, jogo, src, noMod);
            }
        }
        var f = Diario(dir, jogo);
        var t = File.ReadAllLines(f, Encoding.UTF8).Where(x => !x.StartsWith("dlss5\t")).ToList();
        t.Add(string.Join("\t", "dlss5", ligar ? "1" : "0", "", ""));
        File.WriteAllLines(f, t.ToArray(), Encoding.UTF8);
        int fator;
        int m = int.TryParse(l[3], out fator) && fator != AUTO ? fator : 2;
        Mandar(l[2], l[1], m, ligar);
        return true;
    }
    static void Botar(string dir, string jogo, string de, string para)
    {
        if (File.Exists(para))
            throw new IOException("ja existe " + Path.GetFileName(para));
        var s = Hash(de);
        Anotar(dir, jogo, "novo", para, s, "");
        File.Copy(de, para);
        if (!File.Exists(para) || Hash(para) != s)
            throw new InvalidDataException();
    }
    static void Criar(string dir, string jogo, string p)
    {
        if (Directory.Exists(p))
            return;
        Anotar(dir, jogo, "pasta", p, "", "");
        Directory.CreateDirectory(p);
    }
    public static string Ajuste(string tipo, int m, bool dlss5 = false)
    {
        return "{\"followGame\":false,\"mode\":\"fixed\"" +
               (dlss5 && PodeDlss5(tipo) ? ",\"dlss5\":true,\"dlss5ResolutionScaleAuto\":true"
                                         : PodeDlss5(tipo) ? ",\"dlss5\":false" : "") +
               ",\"multiplier\":" + m +
               (tipo == "xe" ? ",\"xemfgStandalone\":1,\"xemfgFrames\":" + Math.Max(2, m) : "") + "}";
    }
    public const string MENU =
        "[Overlay]\r\nFirstLaunchMenuShown=1\r\nToggleKey=135\r\n"; // F24: tecla que nao existe no teclado,
                                                                    // entao o menu do mod nunca aparece. Quem
                                                                    // manda e o app.
    static string Json(string pasta)
    {
        return Path.Combine(pasta, PASTA, "RTXMFG-Universal.json");
    }

    static Func<string, string> NvLer = NaPlaca.Nv.Ler;
    static Action<string> NvPor = NaPlaca.Nv.Por;
    static Action<string, string> NvVoltar = NaPlaca.Nv.Voltar;
    public static void Por(string dir, Jogo g, Caso c, int fator, Action<string> diz)
    {
        if (!c.Serve)
            throw new InvalidOperationException();
        // Verificar antes de desfazer o perfil anterior ou instalar qualquer peça.
        if (c.Gerador != null)
            using (File.Open(c.Gerador, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
        if (Linhas(dir, g.Nome).Count > 0)
            Tirar(dir, g.Nome);
        int m = fator == AUTO ? 2 : fator;
        if (c.Tipo == "outro")
        {
            Anotar(dir, g.Nome, "outro", c.Pasta, Ini(c.Pasta, null) ?? "0", "");
            Ini(c.Pasta, m.ToString());
            Anotar(dir, g.Nome, "caso", c.Tipo, c.Pasta, fator.ToString());
            return;
        }
        if (c.Tipo == "video")
        {
            diz("Falando com a placa de vídeo");
            var e0 = Path.GetFileName(c.Exe);
            try
            {
                if (!Regex.IsMatch(Maquina.Atual.Placa ?? "", @"Radeon|\bRX *\d", RegexOptions.IgnoreCase))
                {
                    Anotar(dir, g.Nome, "nv", e0, NvLer(e0), "");
                    NvPor(e0);
                }
                Anotar(dir, g.Nome, "caso", c.Tipo, c.Pasta, "2");
            }
            catch (Exception)
            {
                Tirar(dir, g.Nome);
                throw;
            }
            return;
        }
        if (c.Tipo == "meu")
        {
            diz("Colocando no jogo");
            try
            {
                var peca = Embutido(dir);
                Criar(dir, g.Nome, Path.Combine(c.Pasta, MEU));
                File.WriteAllText(Vezes(c.Pasta), m.ToString());
                var al = Path.Combine(c.Pasta, c.Dll);
                Botar(dir, g.Nome, peca, al);
                Thread.Sleep(Mapa.Teste != null ? 0 : 1500);
                if (!File.Exists(al))
                    throw new InvalidDataException();
                Anotar(dir, g.Nome, "caso", c.Tipo, c.Pasta, fator.ToString());
            }
            catch (Exception)
            {
                Tirar(dir, g.Nome);
                throw;
            }
            return;
        }
        diz("Usando o que já está no PC");
        aoBaixar = diz;
        var mod = Buscar(dir, "MFGUnlocker.dll");
        string xf = null, xl = null, sl = null, dg = null;
        if (c.Tipo == "xe")
        {
            xf = Buscar(dir, "libxess_fg.dll");
            xl = Buscar(dir, "libxell.dll");
        }
        if (c.Tipo == "entrada")
            sl = Buscar(dir, "sl.interposer.dll");
        if (c.Gerador != null)
            dg = Buscar(dir, "nvngx_dlssg.dll");
        diz("Colocando no jogo");
        try
        {
            Criar(dir, g.Nome, Path.Combine(c.Pasta, PASTA));
            File.WriteAllText(Json(c.Pasta), Ajuste(c.Tipo, m));
            File.WriteAllText(Path.Combine(c.Pasta, PASTA, "RTX40MFG-UI.ini"), MENU);
            if (xf != null)
            {
                var p = Path.Combine(c.Pasta, XESS);
                Criar(dir, g.Nome, p);
                Botar(dir, g.Nome, xf, Path.Combine(p, "libxess_fg.dll"));
                Botar(dir, g.Nome, xl, Path.Combine(p, "libxell.dll"));
            }
            if (sl != null)
            {
                var p = Path.Combine(c.Pasta, STREAM);
                Criar(dir, g.Nome, p);
                Botar(dir, g.Nome, sl, Path.Combine(p, "sl.interposer.dll"));
            }
            if (dg != null)
            {
                var b = Path.Combine(Path.GetDirectoryName(Diario(dir, g.Nome)),
                                     Limpo(g.Nome) + "-nvngx_dlssg.original");
                File.Copy(c.Gerador, b, true);
                if (Hash(b) != Hash(c.Gerador))
                    throw new InvalidDataException();
                Anotar(dir, g.Nome, "troca", c.Gerador, b, Hash(dg));
                File.Copy(dg, c.Gerador, true);
            }
            var alvo = Path.Combine(c.Pasta, c.Dll);
            Botar(dir, g.Nome, mod, alvo);
            Thread.Sleep(Mapa.Teste != null ? 0 : 1500);
            if (!File.Exists(alvo))
                throw new InvalidDataException();
            Anotar(dir, g.Nome, "caso", c.Tipo, c.Pasta, fator.ToString());
        }
        catch (Exception)
        {
            Tirar(dir, g.Nome);
            throw;
        }
    }
    // So apaga o que e igual ao que o app colocou. Se a loja ja trocou o arquivo, ele fica.
    public static void Tirar(string dir, string jogo)
    {
        var l = Linhas(dir, jogo);
        bool certo = true;
        l.Reverse();
        foreach (var x in l)
            try
            {
                if (x[0] == "novo")
                {
                    if (File.Exists(x[1]) && Hash(x[1]) == x[2])
                        File.Delete(x[1]);
                }
                else if (x[0] == "troca")
                {
                    if (File.Exists(x[2]) && File.Exists(x[1]) && Hash(x[1]) == x[3])
                        File.Copy(x[2], x[1], true);
                    File.Delete(x[2]);
                }
                else if (x[0] == "outro")
                    Ini(x[1], x[2]);
                else if (x[0] == "nv")
                    NvVoltar(x[1], x[2]);
                else if (x[0] == "pasta" && Directory.Exists(x[1]))
                {
                    if (Path.GetFileName(x[1]) == PASTA)
                        foreach (var f in Directory.GetFiles(x[1]).Where(
                                     f => Regex.IsMatch(Path.GetFileName(f),
                                                        @"^RTX(40)?MFG-.*\.(json|ini|log|txt|dmp)$",
                                                        RegexOptions.IgnoreCase)))
                            File.Delete(f);
                    if (Path.GetFileName(x[1]) == MEU)
                        foreach (var f in Directory.GetFiles(x[1], "gerador*"))
                            File.Delete(f);
                    if (Directory.GetFileSystemEntries(x[1]).Length == 0)
                        Directory.Delete(x[1]);
                }
            }
            catch (IOException)
            {
                certo = false;
            }
            catch (UnauthorizedAccessException)
            {
                certo = false;
            }
        if (certo)
            File.Delete(Diario(dir, jogo));
        else
            throw new IOException("um arquivo do jogo esta em uso");
    }
    // DLSS Enabler que a pessoa ja usa: so o multiplicador dele. Com v nulo, le.
    static string Ini(string pasta, string v)
    {
        var f = Path.Combine(pasta, "dlss-enabler.ini");
        if (!File.Exists(f))
            return null;
        var e = Encoding.GetEncoding(28591);
        var t = File.ReadAllText(f, e);
        var rx = new Regex(@"^(MFGOverrideMode=)([^\r\n]*)", RegexOptions.Multiline);
        var m = rx.Match(t);
        if (v == null)
            return m.Success ? m.Groups[2].Value : null;
        if (m.Success && m.Groups[2].Value != v)
            File.WriteAllText(f, rx.Replace(t, x => x.Groups[1].Value + v, 1), e);
        return v;
    }
    // Trocar 2x, 3x, 4x. Com o MFG-Unlocker vale na hora, ate com o jogo aberto.
    public static bool Escolher(string dir, string jogo, int fator)
    {
        var l = CasoDe(dir, jogo);
        if (l == null || l[1] == "video")
            return false;
        int m = fator == AUTO ? 2 : fator;
        if (l[1] == "outro")
            Ini(l[2], m.ToString());
        else
            Mandar(l[2], l[1], m, Dlss5(dir, jogo));
        var f = Diario(dir, jogo);
        var t = File.ReadAllLines(f, Encoding.UTF8).Where(x => !x.StartsWith("caso\t")).ToList();
        t.Add(string.Join("\t", "caso", l[1], l[2], fator.ToString()));
        File.WriteAllLines(f, t.ToArray(), Encoding.UTF8);
        return true;
    }
    static void Mandar(string pasta, string tipo, int m, bool dlss5 = false)
    {
        if (tipo == "meu")
        {
            if (Directory.Exists(Path.Combine(pasta, MEU)))
                File.WriteAllText(Vezes(pasta), m.ToString());
            return;
        }
        if (Directory.Exists(Path.Combine(pasta, PASTA)))
            File.WriteAllText(Json(pasta), Ajuste(tipo, m, dlss5));
    }

    // ---- Durante o jogo: quantos quadros o jogo calcula e quantos aparecem.
    public class Leitura
    {
        public double Reais, Tela;
        public int Vezes;
        public bool Cria;
    }
    public static Leitura LerTexto(string s)
    {
        var o = new JavaScriptSerializer { MaxJsonLength = 4000000 }.DeserializeObject(s)
                    as Dictionary<string, object>;
        if (o == null)
            return null;
        Func<string, double> n = k =>
        {
            object v;
            double d;
            return o.TryGetValue(k, out v) && v != null &&
                           double.TryParse(
                               Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture),
                               System.Globalization.NumberStyles.Any,
                               System.Globalization.CultureInfo.InvariantCulture, out d)
                       ? d
                       : 0;
        };
        var r = new Leitura { Reais = n("reais") > 0 ? n("reais") : n("realFpsMilli") / 1000,
                              Tela = n("tela") > 0 ? n("tela") : n("dlssFpsMilli") / 1000 };
        if (r.Reais < 1)
        {
            r.Reais = n("xemfgBaseFpsMilli") / 1000;
            r.Tela = n("xemfgOutputFpsMilli") / 1000;
        }
        r.Cria = r.Reais >= 1 && r.Tela > r.Reais * 1.4;
        r.Vezes = r.Reais >= 1 ? (int)Math.Round(r.Tela / r.Reais) : 0;
        return r;
    }
    public static Leitura Agora(string dir, string jogo)
    {
        var l = CasoDe(dir, jogo);
        if (l == null || l[1] == "outro")
            return null;
        var f = l[1] == "meu" ? Path.Combine(l[2], MEU, "gerador_estado.json")
                              : Path.Combine(l[2], PASTA, "RTXMFG-Universal.status.json");
        try
        {
            if (!File.Exists(f) || (DateTime.UtcNow - File.GetLastWriteTimeUtc(f)).TotalSeconds > 90)
                return null;
            using (var s = new FileStream(
                       f, FileMode.Open, FileAccess.Read,
                       FileShare.ReadWrite |
                           FileShare.Delete)) using (var r =
                                                         new StreamReader(s)) return LerTexto(r.ReadToEnd());
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }
    // O menor multiplicador que enche a tela da pessoa. Quadro calculado responde melhor que quadro criado,
    // entao nunca cria mais do que a tela mostra.
    public static int Quanto(double reais, int hz, int agora)
    {
        if (reais < 5)
            return agora;
        for (int m = 2; m <= 4; m++)
            if (reais * m >= hz * (m < agora ? 1.1 : 0.92))
                return m;
        return 4;
    }
    static readonly List<double> vistos =
        new List<double>(); // quadros reais da partida; so conta com 2 minutos de medida
    public static double Meio(string jogo)
    {
        if (jogo != qual || vistos.Count < 6)
            return 0;
        var l = vistos.OrderBy(x => x).ToList();
        return l[l.Count / 2];
    }
    static DateTime passou;
    static string qual = "";
    static int posto;
    public static string Passo(string dir, string jogo, int hz)
    {
        if (jogo == qual && (DateTime.UtcNow - passou).TotalSeconds < 20)
            return null;
        if (jogo != qual)
        {
            qual = jogo;
            posto = 0;
            vistos.Clear();
        }
        passou = DateTime.UtcNow;
        if (Fator(dir, jogo) != AUTO)
            return null;
        var l = CasoDe(dir, jogo);
        var a = Agora(dir, jogo);
        if (a != null && a.Cria)
            vistos.Add(a.Reais);
        if (l != null && l[1] == "meu")
            return null; /* ele mesmo enche a tela e sai de cena quando sobra */
        if (a == null || !a.Cria || posto != 0 && a.Vezes != posto)
            return null;
        int q = Quanto(a.Reais, hz, a.Vezes);
        if (q == a.Vezes)
        {
            posto = 0;
            return null;
        }
        posto = q;
        try
        {
            Mandar(l[2], l[1], q);
        }
        catch (IOException)
        {
            return null;
        }
        return Math.Round(a.Reais) + " reais, tela de " + hz + " Hz: " + a.Vezes + "x para " + q + "x";
    }

    // ---- A opcao de criar quadros dentro do proprio jogo. So nos que ja conferi; nos outros a pessoa liga
    // uma vez.
    static Dictionary<string, string> Dentro(Jogo g)
    {
        return Dentro(g, 0, 0, 0);
    }
    // Numa tela 4K, placa media: 4K com o DLSS leve e quadros criados. No RE Requiem com uma RTX 4060 deu 44
    // quadros reais e 88 na tela (27/12/2026).
    static Dictionary<string, string> Dentro(Jogo g, int w, int h, int forca)
    {
        switch (g.Nome)
        {
        case "ResidentEvilRequiem":
            var re = new Dictionary<string, string> { { "FrameGeneration", "DLSS 2x" } };
            if (h > 1440 && forca >= 3)
            {
                re["Resolution"] = w + "x" + h;
                re["UpscalingQuality_DLSS"] = forca >= 5   ? "MaxQuality"
                                              : forca == 4 ? "Balanced"
                                                           : "MaxPerformance";
            }
            return re;
        case "Cyberpunk2077":
            return new Dictionary<string, string> { { "FrameGeneration", "DLSS" },
                                                    { "FrameGeneration.idx", "1" },
                                                    { "DLSSFrameGen", "true" },
                                                    { "MaximumFPS_OnOff", "false" } };
        }
        return null;
    }
    public static bool LigaSozinho(Jogo g, string tipo)
    {
        return tipo == "entrada" || tipo == "xe" || tipo == "video" || tipo == "meu" || Dentro(g) != null;
    }
    // Tudo de uma vez: ajustes para as pecas, quadros criados e a opcao do jogo. Devolve o que fez.
    // O console e o app ao lado do relogio sao programas separados: um espera o outro para nao mexerem no
    // mesmo jogo juntos.
    static void NaVez(Action f)
    {
        using (var m = new Mutex(false, "TelaJogosNivel"))
        {
            bool peguei;
            try
            {
                peguei = m.WaitOne(120000);
            }
            catch (AbandonedMutexException)
            {
                peguei = true;
            }
            if (!peguei)
                throw new IOException("outro ajuste em andamento");
            try
            {
                f();
            }
            finally
            {
                m.ReleaseMutex();
            }
        }
    }
    public static string Fazer(string dir, Jogo g, JogoUnreal u, string tela, Caso c, int fator,
                               Action<string> diz)
    {
        string r = "";
        NaVez(() => r = Fazer0(dir, g, u, tela, c, fator, diz));
        return r;
    }
    static string Fazer0(string dir, Jogo g, JogoUnreal u, string tela, Caso c, int fator, Action<string> diz)
    {
        diz("Ajustando os gráficos");
        var fez = Otimo.Aplicar(dir, g, u, tela, "imagem");
        if (!c.Serve)
            return fez;
        try
        {
            Por(dir, g, c, fator, diz);
        }
        catch (Exception)
        {
            Otimo.Voltar(dir, g, u, tela);
            throw;
        }
        var tl = Tela.De(tela) ?? Tela.Grande;
        var d = Dentro(g, tl.W, tl.H, Maquina.Atual.Forca);
        if (c.Tipo == "meu" && d != null)
        {
            if (g.Nome == "ResidentEvilRequiem")
                d["FrameGeneration"] = "Off";
            else
                d = null;
        } /* dois geradores juntos brigam */
        if (c.Tipo != "xe" && c.Tipo != "video" && d != null && !string.IsNullOrEmpty(g.Arquivo) &&
            File.Exists(g.Arquivo))
        {
            var m = new Motor(dir, new List<Jogo> { g });
            var v = m.Valores(g);
            m.PorValores(g, d.Where(x => v.ContainsKey(x.Key)).ToDictionary(x => x.Key, x => x.Value));
            m.Log(g.Nome + ": nivel console ligado, " + c.Tipo);
        }
        return fez;
    }
    public static void Desfazer(string dir, Jogo g, JogoUnreal u, string tela)
    {
        NaVez(() =>
              {
                  Tirar(dir, g.Nome);
                  Otimo.Voltar(dir, g, u, tela);
              });
    }
    // Por que nao da, em palavras.
    public static string Porque(Caso c)
    {
        switch (c.Tipo)
        {
        case "online":
            return "Este jogo é online ou tem proteção contra trapaça. O app não coloca nada nele, só usa " +
                   "os ajustes que o próprio jogo oferece.";
        case "loja":
            return "Não consegui conferir na loja se este jogo é online. Confira a internet e tente de novo.";
        case "ocupado":
            return "Este jogo já tem outro mod na pasta. Para não estragar, o app só cuida dos gráficos.";
        case "velho":
            return c.So9 || c.Bits == 32
                       ? "Este jogo é antigo (" + (c.Bits == 32 ? "32 bits" : "DirectX 9") +
                             "). Ainda não existe aqui um gerador de quadros que funcione nele. O app cuida do resto."
                       : "Este jogo é diferente demais para criar quadros. O app cuida dos gráficos.";
        case "placa":
            return "Esta placa de vídeo não cria quadros. O app cuida dos gráficos.";
        case "driver":
            return "Atualize o driver da NVIDIA para criar quadros neste jogo. O app já cuida dos gráficos.";
        }
        return "Não achei a pasta deste jogo. O app cuida só dos gráficos.";
    }
    public static string Erro(Exception e)
    {
        if (e is IOException && ((e.HResult & 65535) == 32 || (e.HResult & 65535) == 33))
            return "Arquivo em uso. Feche o jogo e aguarde a loja terminar a atualização antes de tentar novamente.";
        var w = e as WebException;
        if (w != null)
            return Atualiza.Porque(w.Response != null);
        if (e is InvalidDataException)
            return "O arquivo chegou diferente ou o antivírus tirou. Deixei o jogo como estava.";
        if (e is UnauthorizedAccessException)
            return "O Windows não deixou gravar na pasta do jogo. Ficou como estava.";
        return Idioma.T("Não deu certo") + ": " + e.Message;
    }

    static IEnumerable<string> TestarPlaca(string d, string p, Jogo g, string exe,
                                           Func<string, bool, string> r, Func<string> retrato)
    {
        var o = new List<string>();
        var l0 = NvLer;
        var p0 = NvPor;
        var v0 = NvVoltar;
        var d0 = DriverDe;
        var a0 = NaPlaca.Amd.Linha;
        try
        {
            o.Add(r("placa: AMD serve em todas, NVIDIA so nas que tem",
                    NaPlaca.Aceita("amd", "Radeon RX 6600", 0, 32, false) &&
                        NaPlaca.Aceita("amd", "Radeon 780M Graphics", 0, 0, false) &&
                        !NaPlaca.Aceita("amd", "Radeon RX 6600", 0, 64, true) &&
                        NaPlaca.Aceita("rtx", "GeForce RTX 4060", 621.47, 0, false) &&
                        NaPlaca.Aceita("rtx", "GeForce RTX 5070 Ti", 580, 64, false) &&
                        !NaPlaca.Aceita("rtx", "GeForce RTX 4060", 580, 64, false) &&
                        !NaPlaca.Aceita("rtx", "GeForce RTX 3060", 621.47, 64, false) &&
                        !NaPlaca.Aceita("rtx", "GeForce RTX 4060", 621.47, 32, false) &&
                        !NaPlaca.Aceita("intel", "Arc A750", 0, 64, false) &&
                        !NaPlaca.Aceita("rtx", "GeForce RTX 4060", 621.47, 64, false, true) &&
                        NaPlaca.Aceita("amd", "Radeon RX 6600", 0, 64, false, true)));
            o.Add(r("placa: online so entra sem protecao e com um jogador",
                    SemProtecao("[{\"id\":2},{\"id\":36}]") &&
                        !SemProtecao("[{\"id\":2},{\"id\":36},{\"id\":8}]") &&
                        !SemProtecao("[{\"id\":36}]") && !SemProtecao("[{\"id\":2},{\"id\":20}]") &&
                        !SemProtecao(null)));
            DriverDe = () => 621.47;
            Func<string, string, bool, string> cai = (tipo, placa, tem) =>
            {
                var c = new Caso { Tipo = tipo, Exe = exe, Pasta = Path.GetDirectoryName(exe), Bits = 64 };
                PelaPlaca(c, placa, f => tem);
                return c.Tipo;
            };
            o.Add(r("placa: entra onde nada entrava", cai("velho", "Radeon RX 7600", true) == "video" &&
                                                          cai("ocupado", "Radeon RX 7600", true) == "video" &&
                                                          cai("placa", "Radeon Graphics", true) == "video" &&
                                                          cai("velho", "GeForce RTX 4060", true) == "video" &&
                                                          cai("velho", "Radeon RX 580", false) == "velho" &&
                                                          cai("xe", "Radeon RX 7600", true) == "xe"));
            o.Add(r("placa: nunca em jogo online", cai("online", "Radeon RX 7600", true) == "online" &&
                                                       cai("loja", "GeForce RTX 4060", true) == "loja"));
            {
                int b;
                var pq = Path.Combine(d, "velho32.exe");
                var by = File.ReadAllBytes(exe);
                int pe = BitConverter.ToInt32(by, 0x3C);
                by[pe + 4] = 0x4C;
                by[pe + 5] = 0x01;
                File.WriteAllBytes(pq, by);
                Pede(pq, out b);
                File.WriteAllText(Path.Combine(d, "fechado.exe"), "trancado");
                int b2;
                o.Add(r("placa: separa 32 bits de arquivo fechado",
                        b == 32 && Pede(pq) == null && Pede(Path.Combine(d, "fechado.exe"), out b2) == null &&
                            b2 == 0));
            }
            var reg = new Dictionary<string, string>();
            NvLer = e => reg.ContainsKey(e) ? reg[e] : "sem";
            NvPor = e => reg[e] = "1";
            NvVoltar = (e, a) =>
            {
                if (a == "sem")
                    reg.Remove(e);
                else
                    reg[e] = a;
            };
            var ca = new Caso { Tipo = "video", Exe = exe, Pasta = Path.GetDirectoryName(exe), Bits = 64 };
            bool radeon = Regex.IsMatch(Maquina.Atual.Placa ?? "", "Radeon");
            var r0 = retrato();
            Por(d, g, ca, AUTO,
                s =>
                {});
            bool pos = Ligado(d, g.Nome) && TipoDe(d, g.Nome) == "video" &&
                       (radeon || reg["Falso.exe"] == "1") && !Escolher(d, g.Nome, 4);
            bool igual = retrato() == r0;
            Tirar(d, g.Nome);
            reg["Falso.exe"] = "0";
            Por(d, g, ca, AUTO,
                s =>
                {});
            Tirar(d, g.Nome);
            o.Add(r("placa: nao toca na pasta do jogo e devolve o que era",
                    pos && igual && retrato() == r0 && reg["Falso.exe"] == "0" && !Ligado(d, g.Nome)));
            if (!radeon)
            {
                NvPor = e =>
                { throw new IOException("recusou"); };
                bool caiu = false;
                try
                {
                    Por(d, g, ca, AUTO,
                        s =>
                        {});
                }
                catch (IOException)
                {
                    caiu = true;
                }
                o.Add(r("placa: driver recusou, nada fica anotado", caiu && !Ligado(d, g.Nome)));
            }
            o.Add(r("placa: AMD, a conversa inteira com o driver", NaPlaca.Amd.Provar()));
            bool lig = false;
            NaPlaca.Amd.Linha = q =>
            {
                if (q != null)
                    lig = q.Value;
                return lig;
            };
            bool c1 = NaPlaca.Amd.Comecou(d) && lig;
            bool c2 = NaPlaca.Amd.Comecou(d) && lig;
            bool f1 = NaPlaca.Amd.Acabou(d) && !lig;
            lig = true;
            bool c3 = NaPlaca.Amd.Comecou(d);
            bool f2 = NaPlaca.Amd.Acabou(d) && lig;
            o.Add(r("placa: AMD liga na partida e devolve no fim", c1 && c2 && f1 && c3 && f2));
            lig = false;
            NaPlaca.Amd.Comecou(d);
            NaPlaca.Amd.Linha = q =>
            { throw new IOException("driver caiu"); };
            bool segura = false;
            try
            {
                NaPlaca.Amd.Acabou(d);
            }
            catch (IOException)
            {
                segura = true;
            }
            NaPlaca.Amd.Linha = q =>
            {
                if (q != null)
                    lig = q.Value;
                return lig;
            };
            o.Add(r("placa: AMD, se o driver falhar devolve depois",
                    segura && lig && NaPlaca.Amd.Acabou(d) && !lig));
            NaPlaca.Amd.Linha = q => null;
            o.Add(r("placa: AMD sem o recurso fica quieta",
                    !NaPlaca.Amd.Comecou(d) && NaPlaca.Amd.Ler() == null));
        }
        finally
        {
            NvLer = l0;
            NvPor = p0;
            NvVoltar = v0;
            DriverDe = d0;
            NaPlaca.Amd.Linha = a0;
        }
        return o;
    }

    static IEnumerable<string> TestarMeu(string d, string p, Jogo g, Func<string, bool, string> r,
                                         Func<string> retrato)
    {
        var o = new List<string>();
        var r0 = retrato();
        var c = Olhar(g, p, "amd", 0);
        var bin = c.Pasta;
        Func<string[], int, bool, string> porta = (l, bits, so9) =>
        {
            var x = new Caso { Pasta = bin, Bits = bits, So9 = so9 };
            PelaMinha(x, new HashSet<string>(l, StringComparer.OrdinalIgnoreCase));
            return x.Meu ? x.MinhaDll : "";
        };
        o.Add(r("meu: escolhe a porta e serve em qualquer placa",
                porta(new[] { "WINMM.dll", "VERSION.dll", "d3d12.dll" }, 64, false) == "version.dll" &&
                    porta(new[] { "DINPUT8.dll", "dxgi.dll" }, 64, false) == "dinput8.dll"));
        o.Add(r("meu: fora em 32 bits, DirectX 9, so Vulkan e sem porta",
                porta(new[] { "version.dll", "d3d11.dll" }, 32, false) == "" &&
                    porta(new[] { "version.dll", "d3d9.dll" }, 64, true) == "" &&
                    porta(new[] { "version.dll", "vulkan-1.dll" }, 64, false) == "" &&
                    porta(new[] { "d3d11.dll" }, 64, false) == ""));
        File.WriteAllText(Path.Combine(bin, "UnityPlayer.dll"), "x");
        o.Add(r("meu: jogo Unity entra",
                porta(new[] { "version.dll", "opengl32.dll" }, 64, false) == "version.dll"));
        File.Delete(Path.Combine(bin, "UnityPlayer.dll"));
        File.WriteAllText(Path.Combine(bin, "dxgi.dll"), "outro mod");
        o.Add(r("meu: nao entra onde ja ha outro mod",
                porta(new[] { "version.dll", "d3d12.dll" }, 64, false) == ""));
        File.Delete(Path.Combine(bin, "dxgi.dll"));
        var m =
            new Caso { Pasta = bin, Exe = c.Exe, Bits = 64, MinhaDll = "version.dll", Meu = true }.ComMeu();
        Por(d, g, m, AUTO,
            s =>
            {});
        var alvo = Path.Combine(bin, "version.dll");
        bool pos = File.Exists(alvo) && Pede(alvo) != null && File.ReadAllText(Vezes(bin)) == "2" &&
                   TipoDe(d, g.Nome) == "meu";
        Escolher(d, g.Nome, 3);
        pos = pos && File.ReadAllText(Vezes(bin)) == "3" && Fator(d, g.Nome) == 3;
        File.WriteAllText(Path.Combine(bin, MEU, "gerador_estado.json"),
                          "{\"reais\":33.4,\"tela\":100.1,\"hz\":100,\"cria\":1,\"sobra\":0}");
        var a = Agora(d, g.Nome);
        o.Add(r("meu: coloca, troca para 3x e le o que o jogo faz",
                pos && a != null && a.Cria && a.Vezes == 3 && Math.Round(a.Tela) == 100));
        File.WriteAllText(Path.Combine(bin, MEU, "gerador.log"), "x");
        Tirar(d, g.Nome);
        o.Add(r("meu: tirar deixa a pasta do jogo identica", retrato() == r0 && !Ligado(d, g.Nome)));
        Por(d, g, m, 2,
            s =>
            {});
        File.WriteAllText(alvo, "a loja trocou");
        File.WriteAllText(Path.Combine(bin, MEU, "nota da pessoa.txt"), "x");
        Tirar(d, g.Nome);
        o.Add(r("meu: nao apaga o que nao e dele",
                File.ReadAllText(alvo) == "a loja trocou" &&
                    File.Exists(Path.Combine(bin, MEU, "nota da pessoa.txt"))));
        File.Delete(alvo);
        Directory.Delete(Path.Combine(bin, MEU), true);
        return o;
    }

    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var antes = Mapa.Teste;
        var busca = Buscar;
        var d = Path.Combine(pasta, "nivel_teste");
        if (Directory.Exists(d))
            Directory.Delete(d, true);
        Directory.CreateDirectory(d);
        Mapa.Teste = d;
        var o = new List<string>();
        try
        {
            o.Add(r("nivel: conhece as placas",
                    Familia("GeForce RTX 4060", 8) == "rtx" && Familia("GeForce RTX 3060 Ti", 8) == "rtx" &&
                        Familia("GeForce RTX 2060", 6) == "rtx" && Familia("GeForce RTX 5090", 32) == "rtx" &&
                        Familia("Radeon RX 7600", 8) == "amd" && Familia("Radeon Graphics", 0.5) == "" &&
                        Familia("Arc A750 Graphics", 8) == "intel" &&
                        Familia("GeForce GTX 1660", 6) == "gtx" && Familia("GeForce GTX 970", 4) == ""));
            o.Add(r("nivel: le a versao do driver", Driver("32.0.16.2147") == 621.47 && Driver("x") == 0));
            o.Add(r("nivel: cria so o que a tela mostra",
                    Quanto(50, 100, 2) == 2 && Quanto(35, 100, 2) == 3 && Quanto(25, 100, 2) == 4 &&
                        Quanto(12, 144, 2) == 4 && Quanto(50, 100, 4) == 3 && Quanto(56, 100, 4) == 2 &&
                        Quanto(60, 60, 2) == 2 && Quanto(0, 60, 3) == 3));
            var a = LerTexto("{\"realFpsMilli\":50500,\"dlssFpsMilli\":202000}");
            var x0 =
                LerTexto("{\"realFpsMilli\":0,\"xemfgBaseFpsMilli\":76000,\"xemfgOutputFpsMilli\":152000}");
            var z0 = LerTexto("{\"realFpsMilli\":0}");
            o.Add(r("nivel: le quadros reais e da tela",
                    a.Cria && a.Vezes == 4 && x0.Cria && x0.Vezes == 2 && !z0.Cria));
            {
                var re = new Jogo("ResidentEvilRequiem", "");
                var q4 = Dentro(re, 3840, 2160, 3);
                var q1 = Dentro(re, 1920, 1080, 3);
                o.Add(r("nivel: tela 4K usa 4K, tela menor fica nela",
                        q4["Resolution"] == "3840x2160" && q4["UpscalingQuality_DLSS"] == "MaxPerformance" &&
                            !q1.ContainsKey("Resolution") && LigaSozinho(re, "dlss") &&
                            !LigaSozinho(new Jogo("x", ""), "dlss")));
            }
            // Um jogo falso: uma copia de um programa de 64 bits do Windows.
            var p = Path.Combine(d, "Jogo Falso");
            var bin = Path.Combine(p, "bin");
            Directory.CreateDirectory(bin);
            var real =
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                             Environment.Is64BitProcess ? @"System32\mspaint.exe" : @"Sysnative\mspaint.exe");
            if (!File.Exists(real))
                real = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                                    "explorer.exe");
            var exe = Path.Combine(bin, "Falso.exe");
            File.Copy(real, exe);
            File.SetAttributes(exe, FileAttributes.Normal);
            using (var fx = File.Open(exe, FileMode.Open))
            {
                var bx = new byte[4];
                fx.Position = 0x3C;
                fx.Read(bx, 0, 4);
                fx.Position = BitConverter.ToInt32(bx, 0) + 4;
                fx.WriteByte(0x64);
                fx.WriteByte(0x86);
            } /* no Windows ARM o programa copiado e de ARM: o jogo de verdade seria de 64 bits comum */
            var g = new Jogo("JogoFalso", "") { Titulo = "The Forest", Abrir = "x" };
            Func<string> retrato = () =>
                string.Join("|", Directory.GetFileSystemEntries(p, "*", SearchOption.AllDirectories)
                                     .OrderBy(q => q, StringComparer.Ordinal)
                                     .Select(q => q + (File.Exists(q) ? Hash(q) : ""))
                                     .ToArray());
            {
                var outro = Path.Combine(d, "Outro Jogo");
                Directory.CreateDirectory(Path.Combine(outro, "bin"));
                var pz = Path.Combine(outro, @"bin\peca.dll");
                File.WriteAllText(pz, "peca certa");
                var sm = Hash(pz);
                var pa = Pastas;
                Pastas = () => new[] { outro, null, Path.Combine(d, "nao existe") };
                bool achou = NoPc(d, "peca.dll", sm, 0) == pz && NoPc(d, "peca.dll", sm, 999) == null;
                File.WriteAllText(pz, "peca mexida");
                bool nega = NoPc(d, "peca.dll", sm, 0) == null;
                File.WriteAllText(pz, "peca certa");
                Pastas = () => new string[0];
                Anotar(d, "Vizinho", "novo", pz, sm, "");
                bool diario = NoPc(d, "outro nome.dll", sm, 0) == pz &&
                              Feito(d, "Vizinho").Count == 1;
                File.Delete(Diario(d, "Vizinho"));
                Pastas = pa;
                Directory.Delete(outro, true);
                o.Add(r("nivel: aproveita a peca de outro jogo, so se for identica", achou && nega && diario));
            }
            var r0 = retrato();
            var c = Olhar(g, p, "rtx", 621.47);
            o.Add(r("nivel: acha o programa do jogo e a porta de entrada",
                    Pede(exe) != null && Pede(exe).Count > 3 && c.Tipo == "entrada" && c.Exe == exe &&
                        c.Dll == "winmm.dll"));
            o.Add(r("nivel: cada placa tem o seu caminho",
                    Olhar(g, p, "amd", 0).Tipo == "xe" && Olhar(g, p, "gtx", 0).Tipo == "xe" &&
                        Olhar(g, p, "", 0).Tipo == "placa" && Olhar(g, p, "rtx", 600).Tipo == "driver"));
            Buscar = (dd, n) =>
            {
                var f = Path.Combine(d, "peca_" + n);
                File.WriteAllText(f, "peca " + n);
                return f;
            };
            File.WriteAllText(Path.Combine(bin, "nvngx_dlssg.dll"), "antigo");
            var r1 = retrato();
            var c1 = Olhar(g, p, "rtx", 621.47);
            c1.Gerador = Path.Combine(bin, "nvngx_dlssg.dll");
            bool bloqueado = false;
            using (File.OpenRead(c1.Gerador))
                try { Por(d, g, c1, AUTO, s => {}); }
                catch (IOException ex) { bloqueado = Erro(ex).Contains("Arquivo em uso"); }
            o.Add(r("nivel: DLL em uso preserva a pasta", bloqueado && retrato() == r1 && !Ligado(d, g.Nome)));
            Por(d, g, c1, AUTO,
                s =>
                {});
            bool pos = c1.Tipo == "dlss" && File.Exists(Path.Combine(bin, "winmm.dll")) &&
                       File.ReadAllText(c1.Gerador) == "peca nvngx_dlssg.dll" &&
                       File.ReadAllText(Json(bin)).Contains("\"multiplier\":2") && Ligado(d, g.Nome) &&
                       Fator(d, g.Nome) == AUTO;
            Escolher(d, g.Nome, 4);
            pos = pos && File.ReadAllText(Json(bin)).Contains("\"multiplier\":4") && Fator(d, g.Nome) == 4;
            File.WriteAllText(Path.Combine(bin, PASTA, "RTXMFG-Falso.log"), "x");
            Tirar(d, g.Nome);
            o.Add(r("nivel: coloca, troca e tira deixando a pasta identica",
                    pos && retrato() == r1 && !Ligado(d, g.Nome)));
            Por(d, g, c1, 2,
                s =>
                {});
            File.WriteAllText(c1.Gerador, "a loja atualizou");
            File.WriteAllText(Path.Combine(bin, "winmm.dll"), "da pessoa");
            Tirar(d, g.Nome);
            o.Add(r("nivel: nao apaga o que a loja ou a pessoa trocou",
                    File.ReadAllText(c1.Gerador) == "a loja atualizou" &&
                        File.ReadAllText(Path.Combine(bin, "winmm.dll")) == "da pessoa"));
            o.Add(r("nivel: jogo com outro mod fica quieto", Olhar(g, p, "rtx", 621.47).Tipo == "ocupado"));
            File.Delete(Path.Combine(bin, "winmm.dll"));
            File.Delete(c1.Gerador);
            var cx = Olhar(g, p, "amd", 0);
            Por(d, g, cx, 3,
                s =>
                {});
            bool xe = File.ReadAllText(Json(bin)).Contains("\"xemfgStandalone\":1,\"xemfgFrames\":3") &&
                      File.Exists(Path.Combine(bin, XESS, "libxell.dll"));
            Tirar(d, g.Nome);
            o.Add(r("nivel: caminho das placas AMD, Intel e GTX", xe && retrato() == r0));
            Buscar = (dd, n) =>
            {
                if (n != "MFGUnlocker.dll")
                    throw new InvalidDataException();
                var f = Path.Combine(d, "peca_" + n);
                File.WriteAllText(f, "peca");
                return f;
            };
            bool caiu = false;
            try
            {
                Por(d, g, cx, 2,
                    s =>
                    {});
            }
            catch (InvalidDataException)
            {
                caiu = true;
            }
            o.Add(r("nivel: arquivo ruim nao deixa rastro", caiu && retrato() == r0 && !Ligado(d, g.Nome)));
            File.WriteAllText(Path.Combine(bin, "dlss-enabler.ini"),
                              "[Performance]\r\nMFGOverrideMode=0\r\nX=1\r\n");
            var ce = Olhar(g, p, "rtx", 621.47);
            Por(d, g, ce, 3,
                s =>
                {});
            bool en = ce.Tipo == "outro" && File.ReadAllText(Path.Combine(bin, "dlss-enabler.ini")) ==
                                                "[Performance]\r\nMFGOverrideMode=3\r\nX=1\r\n";
            Tirar(d, g.Nome);
            o.Add(r("nivel: usa o DLSS Enabler que a pessoa ja tem e devolve",
                    en && File.ReadAllText(Path.Combine(bin, "dlss-enabler.ini")).Contains("Mode=0\r\n")));
            File.Delete(Path.Combine(bin, "dlss-enabler.ini"));
            o.Add(r(
                "nivel: a ficha da loja diz se e online",
                NaLoja("{\"1\":{\"success\":true,\"data\":{\"categories\":[{\"id\":2,\"d\":\"x\"},{\"id\":" +
                       "38}]}}}") == false &&
                    NaLoja("{\"1\":{\"success\":true,\"data\":{\"categories\":[{\"id\":1},{\"id\":20}]}}}") ==
                        true &&
                    NaLoja("{\"1\":{\"success\":true,\"data\":{\"categories\":[{\"id\":2},{\"id\":36}]}}}") ==
                        true &&
                    NaLoja("{\"1\":{\"success\":false}}") == null));
            File.WriteAllBytes(Path.Combine(p, "Guarda.sys"), new byte[30000]);
            o.Add(r("nivel: guarda do sistema na pasta conta como protecao",
                    Olhar(g, p, "rtx", 621.47).Tipo == "online"));
            File.Delete(Path.Combine(p, "Guarda.sys"));
            Directory.CreateDirectory(Path.Combine(p, "EasyAntiCheat"));
            o.Add(r("nivel: nunca em jogo online ou protegido",
                    Olhar(g, p, "rtx", 621.47).Tipo == "online" &&
                        Olhar(new Jogo("Overwatch", "") { Titulo = "Overwatch" }, bin, "rtx", 621.47).Tipo ==
                            "online" &&
                        !new Caso { Tipo = "online" }.Serve));
            bool barrou = false;
            try
            {
                Por(d, g, new Caso { Tipo = "online", Pasta = bin }, 2,
                    s =>
                    {});
            }
            catch (InvalidOperationException)
            {
                barrou = true;
            }
            o.Add(r("nivel: nem por engano coloca em jogo online", barrou));
            Directory.Delete(Path.Combine(p, "EasyAntiCheat"), true);
            o.AddRange(TestarMeu(d, p, g, r, retrato));
            o.AddRange(TestarPlaca(d, p, g, exe, r, retrato));
        }
        catch (Exception e)
        {
            o.Add(r("nivel: sem erro (" + e.Message + ")", false));
        }
        finally
        {
            Mapa.Teste = antes;
            Buscar = busca;
        }
        return o;
    }
}
