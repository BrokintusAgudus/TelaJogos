// Jogos antigos: olha o programa do jogo (so leitura), diz de que epoca e, com que DirectX desenha e em que
// motor foi feito, e faz so o que cabe nele. Nenhum arquivo do jogo e trocado aqui: o ajuste de tamanho dos
// menus fica no Windows, anotado para voltar igual.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

class Exame
{
    public string Exe = "", Dx = "", Motor = "", Tipo = "";
    public int Ano, Bits;
    public bool Velho;
    public string Texto
    {
        get {
            var l = new List<string>();
            if (Ano > 0)
                l.Add(Ano.ToString());
            if (Bits > 0)
                l.Add(Bits + " bits");
            if (Dx != "")
                l.Add(Dx);
            if (Motor != "")
                l.Add(Motor);
            return string.Join("  ·  ", l.ToArray());
        }
    }
}

static class Antigo
{
    const string CAMADAS = @"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers",
                 DPI = "HIGHDPIAWARE";
    static readonly object trava = new object();
    static readonly Dictionary<string, Exame> vistos = new Dictionary<string, Exame>();

    // ---- A analise
    public static Exame Guardado(string jogo)
    {
        Exame e;
        lock (trava) return vistos.TryGetValue(jogo ?? "", out e) ? e : null;
    }
    public static void Guardar(string jogo, Exame e) // os testes de tela poem um exame pronto
    {
        lock (trava)
            if (e == null)
                vistos.Remove(jogo);
            else
                vistos[jogo] = e;
    }
    public static Exame Olhar(Jogo g, string pasta)
    {
        var ja = Guardado(g.Nome);
        if (ja != null)
            return ja;
        var e = new Exame();
        try
        {
            // So para achar o programa: a placa aqui nao importa.
            var c = NivelConsole.Olhar(g, pasta, "rtx", 999);
            e.Tipo = c.Tipo;
            if (!string.IsNullOrEmpty(c.Exe))
                e = Ler(c.Exe, pasta, c.Tipo);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        lock (trava) vistos[g.Nome ?? ""] = e;
        return e;
    }
    public static Exame Ler(string exe, string pasta, string tipo)
    {
        var e = new Exame { Exe = exe, Tipo = tipo };
        var pede = NivelConsole.Importa(exe, out e.Bits);
        if (pede == null)
            return e;
        var casa = Path.GetDirectoryName(exe);
        e.Motor = MotorDe(casa, pasta ?? casa);
        e.Dx = Desenha(pede, casa, e.Motor);
        e.Ano = Ano(exe);
        e.Velho = EhVelho(e.Dx, e.Bits, e.Ano);
        return e;
    }
    public static bool EhVelho(string dx, int bits, int ano)
    {
        return dx == "DirectX 9" || dx == "DirectX 8" || dx == "DirectDraw" ||
               bits == 32 && dx != "DirectX 12" && dx != "Vulkan" && ano > 0 && ano <= 2015;
    }
    public static string Desenha(HashSet<string> p, string casa, string motor)
    {
        if (p.Contains("d3d12.dll"))
            return "DirectX 12";
        if (p.Contains("vulkan-1.dll"))
            return "Vulkan";
        if (motor.StartsWith("Unity"))
            return p.Contains("d3d9.dll") && !p.Contains("d3d11.dll") ? "DirectX 9" : "DirectX 11";
        if (p.Contains("d3d11.dll"))
            return "DirectX 11";
        if (p.Contains("d3d10.dll") || p.Contains("d3d10_1.dll"))
            return "DirectX 10";
        // No Source quem desenha e uma peca ao lado.
        if (p.Contains("d3d9.dll") || p.Any(x => x.StartsWith("d3dx9_", StringComparison.OrdinalIgnoreCase)) ||
            File.Exists(Path.Combine(casa, @"bin\shaderapidx9.dll")))
            return "DirectX 9";
        if (p.Contains("d3d8.dll"))
            return "DirectX 8";
        if (p.Contains("ddraw.dll"))
            return "DirectDraw";
        return p.Contains("opengl32.dll") ? "OpenGL" : p.Contains("dxgi.dll") ? "DirectX 11" : "";
    }
    public static string MotorDe(string casa, string pasta)
    {
        try
        {
            if (File.Exists(Path.Combine(casa, "UnityPlayer.dll")) ||
                Directory.GetDirectories(casa, "*_Data").Any(x => Directory.Exists(Path.Combine(x, "Managed"))))
                return "Unity";
            if (File.Exists(Path.Combine(casa, "data.win")))
                return "GameMaker";
            if (File.Exists(Path.Combine(casa, @"bin\engine.dll")) &&
                Directory.GetDirectories(casa).Any(x => File.Exists(Path.Combine(x, "gameinfo.txt"))))
                return "Source";
            if (JogoUe3(pasta) != null)
                return "Unreal Engine 3";
            if (Directory.Exists(Path.Combine(pasta, @"Engine\Binaries")) ||
                casa.EndsWith(@"\Binaries\Win64", StringComparison.OrdinalIgnoreCase))
                return "Unreal Engine";
            var dados = Path.Combine(casa, "Data");
            if (Directory.Exists(dados) && Directory.GetFiles(dados, "*.bsa").Length > 0)
                return "Gamebryo";
            if (Directory.GetFiles(casa, "*.rgssad").Length + Directory.GetFiles(casa, "*.rgss3a").Length > 0)
                return "RPG Maker";
            if (Directory.GetFiles(casa, "*.DAT").Any(x => Regex.IsMatch(Path.GetFileName(x), @"^GAME\d?\.DAT$",
                                                                       RegexOptions.IgnoreCase)) &&
                Regex.IsMatch(Path.GetFileName(pasta.TrimEnd('\\')), "LEGO", RegexOptions.IgnoreCase))
                return "TT Games";
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return "";
    }
    // AliceGame, BmGame...: a pasta do jogo que tem CookedPC ou CookedPCConsole.
    static string JogoUe3(string pasta)
    {
        return Directory.GetDirectories(pasta, "*Game")
            .FirstOrDefault(x => Directory.Exists(Path.Combine(x, "CookedPC")) ||
                                 Directory.Exists(Path.Combine(x, "CookedPCConsole")));
    }
    // O ano em que o programa foi montado. Data impossivel = 0, e o app nao inventa.
    public static int Ano(string exe)
    {
        using (var f = File.OpenRead(exe)) using (var r = new BinaryReader(f))
        {
            f.Position = 0x3C;
            f.Position = r.ReadUInt32() + 8;
            int a = new DateTime(1970, 1, 1).AddSeconds(r.ReadUInt32()).Year;
            return a >= 1995 && a <= DateTime.Now.Year ? a : 0;
        }
    }
    // ---- O arquivo de ajustes dos motores antigos que o app conhece.
    public static JogoUnreal Ajustes(string pasta)
    {
        return Ajustes(pasta, Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                       Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
    }
    static JogoUnreal Ajustes(string pasta, string docs, string dados)
    {
        var nome = Path.GetFileName(pasta.TrimEnd('\\', '/')) ?? "";
        var ue = JogoUe3(pasta);
        var meus = Path.Combine(docs, "My Games");
        // O Alice tem cuidado proprio (Alice.cs).
        if (ue != null && !Path.GetFileName(ue).Equals("AliceGame", StringComparison.OrdinalIgnoreCase) &&
            Directory.Exists(meus))
        {
            var l = Directory.GetDirectories(meus)
                        .Select(x => Path.Combine(x, Path.GetFileName(ue), "Config"))
                        .Where(Directory.Exists)
                        .SelectMany(x => Directory.GetFiles(x, "*Engine.ini"))
                        .Where(x => Texto(x, @"(?m)^[ \t]*\[SystemSettings\]") && Texto(x, @"(?m)^ResX="))
                        .ToList();
            if (l.Count == 1) // dois jogos com a mesma pasta: nao adivinha
                return new JogoUnreal { Nome = "ue3-" + nome, Arquivo = l[0], Motor = "ue3" };
        }
        if (Regex.IsMatch(nome, "LEGO", RegexOptions.IgnoreCase))
        {
            var casa = Path.Combine(dados, "Warner Bros. Interactive Entertainment");
            var chave = Chave(nome);
            if (Directory.Exists(casa))
            {
                var l = Directory.GetDirectories(casa)
                            .Where(x => Chave(Path.GetFileName(x)) == chave)
                            .Select(x => Path.Combine(x, "pcconfig.txt"))
                            .Where(x => File.Exists(x) && Texto(x, @"(?m)^ScreenWidth[ \t]+\d+"))
                            .ToList();
                if (l.Count == 1)
                    return new JogoUnreal { Nome = "lego-" + nome, Arquivo = l[0], Motor = "lego" };
            }
        }
        return null;
    }
    static string Chave(string s)
    {
        return Regex.Replace(Regex.Replace((s ?? "").ToLowerInvariant(), @"\bthe\b", ""), "[^a-z0-9]", "");
    }
    // So arquivo de texto comum: outro formato seria estragado ao gravar.
    static bool Texto(string f, string tem)
    {
        var b = File.ReadAllBytes(f);
        return b.Length < 4194304 && b.All(x => x != 0 && x < 128) &&
               Regex.IsMatch(Encoding.ASCII.GetString(b), tem);
    }

    // ---- Preparar e devolver
    static string Bilhete(string dir, string jogo)
    {
        return Path.Combine(dir, "originais", "antigo-" + Regex.Replace(jogo ?? "jogo", @"[^\w \-]", "_") + ".txt");
    }
    public static string Somar(string antes)
    {
        var p = (antes ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        return p.Any(x => x.Equals(DPI, StringComparison.OrdinalIgnoreCase)) ? antes
               : p.Length == 0                                                ? "~ " + DPI
                                                                              : string.Join(" ", p) + " " + DPI;
    }
    public static Func<string, string> LerCamada = e =>
    {
        using (var k = Registry.CurrentUser.OpenSubKey(CAMADAS)) return k == null ? null : k.GetValue(e) as string;
    };
    public static Action<string, string> PorCamada = (e, v) =>
    {
        using (var k = Registry.CurrentUser.CreateSubKey(CAMADAS))
            if (v == null)
                k.DeleteValue(e, false);
            else
                k.SetValue(e, v, RegistryValueKind.String);
    };
    public static bool Pronto(Exame e)
    {
        var a = LerCamada(e.Exe);
        return a != null && Somar(a) == a;
    }
    public static bool Meu(string dir, string jogo)
    {
        return File.Exists(Bilhete(dir, jogo));
    }
    // true = mudou algo agora.
    public static bool Preparar(string dir, string jogo, Exame e)
    {
        if (e == null || !e.Velho || e.Tipo == "online" || string.IsNullOrEmpty(e.Exe) || Pronto(e))
            return false;
        var antes = LerCamada(e.Exe);
        var f = Bilhete(dir, jogo);
        Directory.CreateDirectory(Path.GetDirectoryName(f));
        File.WriteAllLines(f, new[] { e.Exe, antes == null ? "-" : "=" + antes, Somar(antes) },
                           new UTF8Encoding(false));
        PorCamada(e.Exe, Somar(antes));
        return true;
    }
    // Se a pessoa mudou depois, a escolha dela fica.
    public static void Voltar(string dir, string jogo)
    {
        var f = Bilhete(dir, jogo);
        if (!File.Exists(f))
            return;
        var l = File.ReadAllLines(f, Encoding.UTF8);
        if (l.Length == 3 && LerCamada(l[0]) == l[2])
            PorCamada(l[0], l[1] == "-" ? null : l[1].Substring(1));
        File.Delete(f);
    }

    // ---- Tudo o que o app mudou por causa de um jogo, lido das anotacoes dele.
    public static List<string> Mudou(string dir, string jogo, JogoUnreal u)
    {
        var o = NivelConsole.Feito(dir, jogo);
        if (Meu(dir, jogo))
            o.Add("Windows: menus do jogo no tamanho certo");
        if (File.Exists(GpuWindows.Bak(dir, jogo)))
            o.Add("Windows: jogo na placa de vídeo principal");
        if (u != null && u.Motor != null && File.Exists(MotoresExtra.Backup(dir, u)))
            o.Add(Idioma.T("Gráficos") + ": " + u.Arquivo);
        return o;
    }

    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + "jogo antigo: " + n;
        var o = new List<string>();
        var d = Path.Combine(pasta, "antigo_teste");
        if (Directory.Exists(d))
            Directory.Delete(d, true);
        Directory.CreateDirectory(d);
        Func<string, HashSet<string>> l =
            s => new HashSet<string>(s.Split(' '), StringComparer.OrdinalIgnoreCase);
        o.Add(r("separa DirectX 9, 11, 12 e OpenGL",
                Desenha(l("D3D9.dll xinput1_3.dll"), d, "") == "DirectX 9" &&
                    Desenha(l("d3d9.dll d3d11.dll"), d, "") == "DirectX 11" &&
                    Desenha(l("d3d12.dll d3d11.dll"), d, "") == "DirectX 12" &&
                    Desenha(l("opengl32.dll"), d, "") == "OpenGL" && Desenha(l("user32.dll"), d, "") == ""));
        o.Add(r("nao chama jogo novo de antigo",
                EhVelho("DirectX 9", 64, 2026) && EhVelho("DirectX 11", 32, 2012) &&
                    !EhVelho("DirectX 11", 32, 2022) && !EhVelho("DirectX 11", 64, 2012) &&
                    !EhVelho("", 32, 0) && !EhVelho("DirectX 12", 64, 2024)));
        var jogo = Path.Combine(d, "Velho");
        Directory.CreateDirectory(Path.Combine(jogo, @"VelhoGame\CookedPC"));
        var cfg = Path.Combine(d, @"docs\My Games\Velho Um\VelhoGame\Config");
        Directory.CreateDirectory(cfg);
        var ini = Path.Combine(cfg, "VelhoEngine.ini");
        const string INI = "[Engine.Engine]\r\nResX=7\r\n[SystemSettings]\r\nResX=1280\r\nResY=720\r\n" +
                           "MaxAnisotropy=4\r\n[SystemSettingsEditor]\r\nResX=1280\r\nResY=720\r\n";
        File.WriteAllText(ini, INI);
        var u = Ajustes(jogo, Path.Combine(d, "docs"), d);
        o.Add(r("acha o motor e o arquivo de ajustes", MotorDe(jogo, jogo) == "Unreal Engine 3" && u != null &&
                                                           u.Arquivo == ini && u.Motor == "ue3"));
        MotoresExtra.Otimizar(d, u, "imagem", 60, 3840, 2160, null);
        var t = File.ReadAllText(ini);
        o.Add(r("Unreal 3: muda so a parte certa",
                t == INI.Replace("[SystemSettings]\r\nResX=1280\r\nResY=720\r\nMaxAnisotropy=4",
                                 "[SystemSettings]\r\nResX=3840\r\nResY=2160\r\nMaxAnisotropy=16")));
        MotoresExtra.Voltar(d, u);
        o.Add(r("Unreal 3: volta identico", File.ReadAllText(ini) == INI));
        Directory.CreateDirectory(Path.Combine(d, @"docs\My Games\Velho Dois\VelhoGame\Config"));
        File.Copy(ini, Path.Combine(d, @"docs\My Games\Velho Dois\VelhoGame\Config\VelhoEngine.ini"));
        o.Add(r("na duvida entre dois jogos, nao mexe", Ajustes(jogo, Path.Combine(d, "docs"), d) == null));
        var lj = Path.Combine(d, "LEGO Lord of the Rings");
        var lc = Path.Combine(d, @"Warner Bros. Interactive Entertainment\LEGO The Lord of the Rings");
        Directory.CreateDirectory(lj);
        Directory.CreateDirectory(lc);
        const string PC = "FileVersion                   6\r\nScreenWidth                   1280\r\n" +
                          "ScreenHeight                  720\r\nWindowWidth                   1280\r\n";
        File.WriteAllText(Path.Combine(lc, "pcconfig.txt"), PC);
        u = Ajustes(lj, d, d);
        bool achou = u != null && u.Motor == "lego";
        if (achou)
            MotoresExtra.Otimizar(d, u, "imagem", 60, 1920, 1080, null);
        t = File.ReadAllText(Path.Combine(lc, "pcconfig.txt"));
        if (achou)
            MotoresExtra.Voltar(d, u);
        o.Add(r("LEGO: resolucao da tela e volta identico",
                achou && t == PC.Replace("ScreenWidth                   1280", "ScreenWidth                   1920")
                                  .Replace("720", "1080") &&
                    File.ReadAllText(Path.Combine(lc, "pcconfig.txt")) == PC));
        var reg = new Dictionary<string, string> { { "b.exe", "~ WIN7RTM" } };
        var l0 = LerCamada;
        var p0 = PorCamada;
        LerCamada = e => reg.ContainsKey(e) ? reg[e] : null;
        PorCamada = (e, v) =>
        {
            if (v == null)
                reg.Remove(e);
            else
                reg[e] = v;
        };
        try
        {
            var a = new Exame { Exe = "a.exe", Velho = true };
            var b = new Exame { Exe = "b.exe", Velho = true };
            bool fez = Preparar(d, "A", a) && Preparar(d, "B", b) && !Preparar(d, "A", a) &&
                       reg["a.exe"] == "~ HIGHDPIAWARE" && reg["b.exe"] == "~ WIN7RTM HIGHDPIAWARE" &&
                       !Preparar(d, "C", new Exame { Exe = "c.exe", Velho = true, Tipo = "online" }) &&
                       !Preparar(d, "D", new Exame { Exe = "d.exe" }) && Mudou(d, "A", null).Count == 1;
            Voltar(d, "A");
            reg["b.exe"] = "~ escolha";
            Voltar(d, "B");
            o.Add(r("prepara uma vez, nunca em online, e devolve o que era",
                    fez && !reg.ContainsKey("a.exe") && reg["b.exe"] == "~ escolha" && !Meu(d, "A") &&
                        Mudou(d, "A", null).Count == 0));
        }
        finally
        {
            LerCamada = l0;
            PorCamada = p0;
        }
        return o;
    }
}
