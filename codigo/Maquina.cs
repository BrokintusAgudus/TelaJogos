// O que este PC tem, a meta de graficos para ele, e o ajuste dos jogos feitos na Unreal.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

class Maquina
{
    public string Placa = "", Processador = "";
    public double VideoGB;
    public int RamGB, Placas;
    static Maquina atual;
    static readonly object trava = new object();
    public static Maquina Atual
    {
        get {
            lock (trava) return atual ?? (atual = Ler());
        }
    }
    static bool Integrada(string n)
    {
        return Regex.IsMatch(
            n, @"UHD|HD Graphics|Iris|Radeon(\(TM\))? Graphics|Vega \d+ Graphics|Microsoft Basic",
            RegexOptions.IgnoreCase);
    }
    static string Curto(string s)
    {
        return Regex
            .Replace(Regex.Replace(s ?? "",
                                   @"\((R|TM|C)\)|NVIDIA |Intel |AMD |\d+-Core Processor|CPU @.*| Processor",
                                   ""),
                     " +", " ")
            .Trim();
    }
    static Maquina Ler()
    {
        var m = new Maquina();
        try
        {
            m.Processador =
                Curto(Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0",
                                        "ProcessorNameString", "") as string);
            var mem = new Dictionary<string, double>();
            using (var k =
                       Registry.LocalMachine.OpenSubKey(
                           @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-" +
                           @"08002be10318}")) if (k != null) foreach (var s in k.GetSubKeyNames()
                                                                          .Where(x => Regex.IsMatch(
                                                                                     x, @"^\d{4}$")))
            try
            {
                using (var p = k.OpenSubKey(s))
                {
                    var n = p.GetValue("DriverDesc") as string;
                    var q = p.GetValue("HardwareInformation.qwMemorySize");
                    if (n != null && q != null)
                        mem[n] = Convert.ToDouble(q) / 1073741824.0;
                }
            }
            catch (System.Security.SecurityException)
            {
            }
            var l = new List<string>();
            using (var q = new ManagementObjectSearcher("SELECT Name,PNPDeviceID FROM " +
                                                        "Win32_VideoController")) foreach (
                ManagementObject o in q.Get()) using (o) if ((o["PNPDeviceID"] as string ?? "")
                                                                 .StartsWith("PCI"))
                l.Add(o["Name"] as string ?? "");
            m.Placas = l.Count;
            Func<string, double> gb = n =>
            {
                double x;
                return mem.TryGetValue(n, out x) ? x : 0;
            };
            var melhor = l.OrderBy(Integrada).ThenByDescending(gb).FirstOrDefault();
            if (melhor != null)
            {
                m.Placa = Curto(melhor);
                m.VideoGB = Integrada(melhor) ? 0.5 : gb(melhor);
            }
            long ram = 0;
            using (
                var q = new ManagementObjectSearcher(
                    "SELECT TotalPhysicalMemory FROM Win32_ComputerSystem")) foreach (ManagementObject o in q
                                                                                          .Get()) using (o)
                ram = Convert.ToInt64(o["TotalPhysicalMemory"]);
            m.RamGB = (int)Math.Round(ram / 1073741824.0);
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (ManagementException)
        {
        }
        catch (System.Security.SecurityException)
        {
        }
        return m;
    }
    public string Resumo
    {
        get {
            return string.Join("  ·  ", new[] { Placa, Processador, RamGB > 0? RamGB + " GB de RAM" : "" }
                                            .Where(x => x != "")
                                            .ToArray());
        }
    }
    // 0 = video integrado ... 5 = topo de linha. Estimativa pela memoria e geracao da placa: e so o ponto de
    // partida.
    public int Forca
    {
        get {
            if (VideoGB <= 0)
                return 2;
            int n = VideoGB >= 15    ? 5
                    : VideoGB >= 11  ? 4
                    : VideoGB >= 7.5 ? 3
                    : VideoGB >= 5.5 ? 2
                    : VideoGB >= 3.5 ? 1
                                     : 0;
            return n > 0 && !Regex.IsMatch(Placa, @"RTX|RX [679]\d{3}|Arc", RegexOptions.IgnoreCase) ? n - 1
                                                                                                     : n;
        }
    }
    string Ajuda
    {
        get {
            return Regex.IsMatch(Placa, "RTX", RegexOptions.IgnoreCase) ? "DLSS"
                   : Regex.IsMatch(Placa, @"\bArc\b")                   ? "XeSS"
                                                                        : "FSR";
        }
    }
    public string Meta(int h, int hz)
    {
        int f = Forca;
        string res, g;
        if (h > 1440)
        {
            res = f >= 4   ? "4K com " + Ajuda + " Qualidade"
                  : f == 3 ? "4K com " + Ajuda + " Desempenho"
                  : f >= 1 ? "1080p"
                           : "720p";
            g = f >= 5 ? "alto" : f >= 2 ? "médio" : "baixo";
        }
        else if (h > 1080)
        {
            res = f >= 3 ? "1440p com " + Ajuda + " Qualidade" : f >= 1 ? "1080p" : "720p";
            g = f >= 4 ? "alto" : f >= 2 ? "médio" : "baixo";
        }
        else
        {
            res = f >= 1 ? "1080p" : "1080p com " + Ajuda + " Desempenho";
            g = f >= 3 ? "alto" : f == 2 ? "médio" : "baixo";
        }
        return res + ", gráficos no " + g + ", " +
               (f >= 3   ? Math.Max(60, Math.Min(hz, 240))
                : f >= 1 ? 60
                         : 30) +
               " FPS";
    }
    // Nivel mais alto que cada grupo da Unreal deve ter neste PC (0 baixo, 1 medio, 2 alto, 3 epico, 4
    // cinema).
    public int TetoUnreal(int h)
    {
        int f = Forca;
        return f >= 5 ? 3 : f == 4 ? (h > 1440 ? 2 : 3) : f == 3 ? 2 : f;
    }
}

// Muitos jogos feitos na Unreal guardam os graficos no mesmo formato, em AppData\Local\<jogo>\Saved\Config.
class JogoUnreal
{
    public string Nome, Arquivo, Registro, Motor;
} // Registro: jogo da Unity; Motor: re, xml, witcher, elden, source (OtimoExtra.cs)
static class Unreal
{
    static readonly Encoding E = Encoding.GetEncoding(28591);
    // jogos online de competicao: nao mexe
    static readonly HashSet<string> fora = new HashSet<string>(
        StringComparer.OrdinalIgnoreCase) { "FortniteGame", "ShooterGame", "TslGame",   "DeadByDaylight",
                                            "Marvel",       "Valorant",    "Discovery", "PortalWars" };
    static readonly string[] ordem = { "Shadow",     "GlobalIllumination",
                                       "Reflection", "PostProcess",
                                       "Effects",    "Foliage",
                                       "Shading",    "ViewDistance" };
    static readonly Dictionary<string, string> nomes =
        new Dictionary<string, string> { { "Shadow", "sombras" },      { "GlobalIllumination", "iluminação" },
                                         { "Reflection", "reflexos" }, { "PostProcess", "efeitos de imagem" },
                                         { "Effects", "efeitos" },     { "Foliage", "plantas" },
                                         { "Shading", "materiais" },   { "ViewDistance", "distância" } };
    public static string Pasta = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static Regex Rx(string g)
    {
        return new Regex(@"^sg\." + g + @"Quality=(\d+)", RegexOptions.Multiline);
    }
    static readonly Regex fps = new Regex(@"^FrameRateLimit=([\d.]+)", RegexOptions.Multiline);
    public static JogoUnreal De(string nome)
    {
        if (nome == null || fora.Contains(nome))
            return null;
        try
        {
            var a = new[] { "WindowsNoEditor", "Windows", "WindowsClient", "WinGDK" }
                        .Select(x => Path.Combine(Pasta, nome, @"Saved\Config", x, "GameUserSettings.ini"))
                        .Where(File.Exists)
                        .OrderByDescending(File.GetLastWriteTimeUtc)
                        .FirstOrDefault();
            return a != null && Rx("Shadow").Matches(E.GetString(File.ReadAllBytes(a))).Count == 1
                       ? new JogoUnreal { Nome = nome, Arquivo = a }
                       : null;
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return null;
    }
    public static List<JogoUnreal> Listar()
    {
        try
        {
            return Directory.GetDirectories(Pasta)
                .Select(x => De(Path.GetFileName(x)))
                .Where(x => x != null)
                .ToList();
        }
        catch (IOException)
        {
            return new List<JogoUnreal>();
        }
    }
    // Jogo Unreal aberto agora: o programa se chama <jogo>-Win64-Shipping.
    public static JogoUnreal Aberto(IEnumerable<string> procs)
    {
        return procs.Select(x => Regex.Match(x, "^(.+)-(Win64|WinGDK)-Shipping$", RegexOptions.IgnoreCase))
            .Where(x => x.Success)
            .Select(x => De(x.Groups[1].Value))
            .FirstOrDefault(x => x != null);
    }
    static string Por(string t, Regex r, string v)
    {
        var m = r.Matches(t);
        if (m.Count != 1)
            return t;
        var g = m[0].Groups[1];
        return t.Substring(0, g.Index) + v + t.Substring(g.Index + g.Length);
    }
    // So baixa o que passa da meta e poe limite de FPS se o jogo estiver sem.
    public static string Ajustado(string t, int teto, int textura, int hz)
    {
        foreach (var g in ordem)
        {
            var m = Rx(g).Match(t);
            if (m.Success && int.Parse(m.Groups[1].Value) > teto)
                t = Por(t, Rx(g), teto.ToString());
        }
        var x = Rx("Texture").Match(t);
        if (x.Success && int.Parse(x.Groups[1].Value) > textura)
            t = Por(t, Rx("Texture"), textura.ToString());
        var f = fps.Match(t);
        double v;
        if (f.Success &&
            double.TryParse(f.Groups[1].Value, System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out v) &&
            v == 0)
            t = Por(t, fps, hz + ".000000");
        return t;
    }
    public static bool Pesado(JogoUnreal j, int teto, int textura, int hz)
    {
        try
        {
            var t = E.GetString(File.ReadAllBytes(j.Arquivo));
            return Ajustado(t, teto, textura, hz) != t;
        }
        catch (IOException)
        {
            return false;
        }
    }
    static string Copia(string dir, string nome)
    {
        return Path.Combine(dir, "originais", "unreal-" + nome + ".ini");
    }
    static void Gravar(string dir, JogoUnreal j, byte[] antes, string t)
    {
        var c = Copia(dir, j.Nome);
        Directory.CreateDirectory(Path.GetDirectoryName(c));
        if (!File.Exists(c))
            File.WriteAllBytes(c, antes);
        Motor.Gravar(j.Arquivo, E.GetBytes(t));
    }
    public static bool Ajustar(string dir, JogoUnreal j, int teto, int textura, int hz)
    {
        var b = File.ReadAllBytes(j.Arquivo);
        var t = E.GetString(b);
        var n = Ajustado(t, teto, textura, hz);
        if (n == t)
            return false;
        Gravar(dir, j, b, n);
        return true;
    }
    static bool Limitado(string t)
    {
        double v;
        var f = fps.Match(t);
        return f.Success &&
                   double.TryParse(f.Groups[1].Value, System.Globalization.NumberStyles.Float,
                                   System.Globalization.CultureInfo.InvariantCulture, out v) &&
                   v > 0 && v <= 165 ||
               Regex.IsMatch(t, @"^bUseVSync=True", RegexOptions.Multiline);
    }
    static Dictionary<string, int> Niveis(string t)
    {
        return ordem.Select(g => new { g, m = Rx(g).Match(t) })
            .Where(x => x.m.Success)
            .ToDictionary(x => x.g, x => int.Parse(x.m.Groups[1].Value));
    }
    // A placa passou a partida no maximo: baixa um grupo, um nivel, e anota para nao subir de novo.
    public static string Aliviar(string dir, JogoUnreal j)
    {
        var t = Mexer(dir, j, false, false);
        return t == null ? null : t.Nome;
    }
    // Sobrou placa a partida inteira: sobe o que esta mais baixo, ate o epico, menos o que ja nao aguentou.
    public static string Subir(string dir, JogoUnreal j)
    {
        var t = Mexer(dir, j, true, false);
        return t == null ? null : t.Nome;
    }
    public static Mudanca Mexer(string dir, JogoUnreal j, bool subir, bool medido)
    {
        var b = File.ReadAllBytes(j.Arquivo);
        var t = E.GetString(b);
        if (!medido && !Limitado(t))
            return null;
        var n = Niveis(t);
        var c = new Busca(dir);
        var q = "unreal-" + j.Nome;
        int s = subir ? 1 : -1;
        var g = subir ? ordem.Reverse()
                            .Where(n.ContainsKey)
                            .Where(x => n[x] < 3 && !c.Barrado(q, x + "=" + (n[x] + 1)))
                            .OrderBy(x => n[x])
                            .FirstOrDefault()
                      : ordem.Where(n.ContainsKey)
                            .Where(x => n[x] > 0 && !c.Barrado(q, "baixar:" + x + "=" + (n[x] - 1)))
                            .OrderByDescending(x => n[x])
                            .FirstOrDefault();
        if (g == null)
            return null; // do mais alto para o mais baixo; empate segue a ordem
        Gravar(dir, j, b, Por(t, Rx(g), (n[g] + s).ToString()));
        if (!subir)
            c.Barrar(q, g + "=" + n[g]);
        return new Mudanca { Id = g, De = n[g].ToString(), Para = (n[g] + s).ToString(), Nome = nomes[g] };
    }
    public static bool Desfazer(string dir, JogoUnreal j, Mudanca p)
    {
        if (!nomes.ContainsKey(p.Id))
            return false;
        var b = File.ReadAllBytes(j.Arquivo);
        var t = E.GetString(b);
        var m = Rx(p.Id).Match(t);
        if (!m.Success || m.Groups[1].Value != p.Para)
            return false;
        Gravar(dir, j, b, Por(t, Rx(p.Id), p.De));
        return true;
    }
    // Volta so os graficos; o resto do arquivo fica como esta.
    public static bool Voltar(string dir, string nome)
    {
        var c = Copia(dir, nome);
        var j = De(nome);
        if (j == null || !File.Exists(c))
            return false;
        var o = E.GetString(File.ReadAllBytes(c));
        var t = E.GetString(File.ReadAllBytes(j.Arquivo));
        foreach (var r in ordem.Concat(new[] { "Texture" }).Select(Rx).Concat(new[] { fps })
                 .Concat(chavesRes.Concat(new[] { "FullscreenMode", "LastConfirmedFullscreenMode" }).Select(Rc)))
        {
            var m = r.Match(o);
            if (m.Success)
                t = Por(t, r, m.Groups[1].Value);
        }
        Motor.Gravar(j.Arquivo, E.GetBytes(t));
        File.Delete(c);
        new Busca(dir).Esquecer("unreal-" + nome);
        new Provas(dir).Tirar("unreal-" + nome);
        return true;
    }
    // Otimizar pelo botao: graficos ate o teto, limite de FPS, sincronia desligada e a resolucao. Parte
    // sempre do que a pessoa tinha.
    static string CopiaOtimo(string dir, string nome)
    {
        return Path.Combine(dir, "originais", "otimo-" + nome + ".ini");
    }
    static readonly string[] chavesRes = { "ResolutionSizeX", "ResolutionSizeY",
                                           "LastUserConfirmedResolutionSizeX",
                                           "LastUserConfirmedResolutionSizeY" };
    static Regex Rc(string k)
    {
        return new Regex("^" + k + @"=([^\r\n]*)", RegexOptions.Multiline);
    }
    public static bool AjustarTela(string dir, JogoUnreal j, int w, int h)
    {
        if (w < 640 || h < 360 || !File.Exists(j.Arquivo) ||
            !string.Equals(Path.GetFileName(j.Arquivo), "GameUserSettings.ini", StringComparison.OrdinalIgnoreCase))
            return false;
        byte[] b = File.ReadAllBytes(j.Arquivo);
        string t = E.GetString(b);
        // Um único par inequívoco. Não criar opções ausentes nem sobrescrever comentários.
        var rx = chavesRes.Concat(new[] { "FullscreenMode", "LastConfirmedFullscreenMode" })
            .Select(k => new Regex("^" + k + @"=(\d+)(?=\r?$)", RegexOptions.Multiline)).ToArray();
        if (rx[0].Matches(t).Count != 1 || rx[1].Matches(t).Count != 1 ||
            chavesRes.Concat(new[] { "FullscreenMode", "LastConfirmedFullscreenMode" })
                .Any(k => Rc(k).Matches(t).Count > 1)) return false;
        string novo = t;
        for (int i = 0; i < rx.Length; i++)
            novo = Por(novo, rx[i], i >= 4 ? "1" : (i % 2 == 0 ? w : h).ToString());
        if (novo == t || !File.ReadAllBytes(j.Arquivo).SequenceEqual(b)) return false;
        Gravar(dir, j, b, novo);
        return true;
    }
    public static bool Otimizar(string dir, JogoUnreal j, int teto, int textura, int f, int w, int h)
    {
        VoltarOtimo(dir, j);
        var b = File.ReadAllBytes(j.Arquivo);
        var t0 = E.GetString(b);
        var t = Por(Ajustado(t0, teto, textura, f), fps, f + ".000000");
        t = Por(t, Rc("bUseVSync"), "False");
        for (int i = 0; i < 4; i++)
            t = Por(t, Rc(chavesRes[i]), (i % 2 == 0 ? w : h).ToString());
        var c = CopiaOtimo(dir, j.Nome);
        Directory.CreateDirectory(Path.GetDirectoryName(c));
        File.WriteAllBytes(c, b);
        new Busca(dir).Esquecer("unreal-" + j.Nome);
        if (t == t0)
            return false;
        Motor.Gravar(j.Arquivo, E.GetBytes(t));
        return true;
    }
    // Preset estilo Xbox Series X (Digital Foundry / Rockstar): mantem texturas (pela VRAM), distancia e
    // anti-aliasing altos, baixa sombras/reflexos/pos-processamento e aplica reconstrucao interna em 4K/1440p.
    public static bool OtimizarConsole(string dir, JogoUnreal j, int textura, int f, int w, int h)
    {
        VoltarOtimo(dir, j);
        var b = File.ReadAllBytes(j.Arquivo);
        var t0 = E.GetString(b);
        var t = t0;
        var mapa = new Dictionary<string, int> {
            { "Texture", Math.Max(1, Math.Min(3, textura)) },
            { "ViewDistance", 3 },
            { "AntiAliasing", 3 },
            { "Shading", 2 },
            { "GlobalIllumination", 2 },
            { "Effects", 2 },
            { "Foliage", 2 },
            { "Shadow", 1 },
            { "Reflection", 1 },
            { "PostProcess", 1 }
        };
        foreach (var kv in mapa)
            t = Por(t, Rx(kv.Key), kv.Value.ToString());
        int resScale = h >= 2160 ? 78 : h >= 1440 ? 85 : 100;
        t = Por(t, Rc("sg.ResolutionQuality"), resScale + ".000000");
        t = Por(t, fps, f + ".000000");
        t = Por(t, Rc("bUseVSync"), "True");
        for (int i = 0; i < 4; i++)
            t = Por(t, Rc(chavesRes[i]), (i % 2 == 0 ? w : h).ToString());
        var c = CopiaOtimo(dir, j.Nome);
        Directory.CreateDirectory(Path.GetDirectoryName(c));
        File.WriteAllBytes(c, b);
        new Busca(dir).Esquecer("unreal-" + j.Nome);
        if (t == t0)
            return false;
        Motor.Gravar(j.Arquivo, E.GetBytes(t));
        return true;
    }
    public static bool VoltarOtimo(string dir, JogoUnreal j)
    {
        var c = CopiaOtimo(dir, j.Nome);
        if (!File.Exists(c))
            return false;
        var o = E.GetString(File.ReadAllBytes(c));
        var t = E.GetString(File.ReadAllBytes(j.Arquivo));
        foreach (var r in ordem.Concat(new[] { "Texture", "AntiAliasing" })
                     .Select(Rx)
                     .Concat(new[] { fps, Rc("bUseVSync"), Rc("sg.ResolutionQuality") })
                     .Concat(chavesRes.Select(Rc)))
        {
            var m = r.Match(o);
            if (m.Success)
                t = Por(t, r, m.Groups[1].Value);
        }
        Motor.Gravar(j.Arquivo, E.GetBytes(t));
        File.Delete(c);
        new Provas(dir).Tirar("unreal-" + j.Nome);
        return true;
    }
    public static string[] Testar(string pasta)
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
        var antes = Pasta;
        Pasta = Path.Combine(pasta, "local");
        try
        {
            var d = Path.Combine(Pasta, @"JogoU\Saved\Config\Windows");
            Directory.CreateDirectory(d);
            var a = Path.Combine(d, "GameUserSettings.ini");
            const string ini = "[ScalabilityGroups]\r\nsg.ResolutionQuality=100\r\nsg.ViewDistanceQuality=" +
                               "3\r\nsg.ShadowQuality=3\r\nsg.GlobalIlluminationQuality=3\r\nsg." +
                               "TextureQuality=3\r\nsg.EffectsQuality=1\r\n\r\n[/Script/" +
                               "Engine.GameUserSettings]\r\nbUseVSync=False\r\nResolutionSizeX=" +
                               "3840\r\nFrameRateLimit=0.000000\r\n";
            File.WriteAllText(a, ini);
            Directory.CreateDirectory(Path.Combine(Pasta, @"FortniteGame\Saved\Config\WindowsClient"));
            File.WriteAllText(
                Path.Combine(Pasta, @"FortniteGame\Saved\Config\WindowsClient\GameUserSettings.ini"), ini);
            var l = Listar();
            ok("unreal: acha o jogo e pula o online", l.Count == 1 && l[0].Nome == "JogoU");
            ok("unreal: resolução incompleta não muda", !AjustarTela(pasta, l[0], 3440, 1440) &&
               File.ReadAllText(a) == ini);
            string janela = ini + "ResolutionSizeY=2160\r\nFullscreenMode=0\r\nLastConfirmedFullscreenMode=0\r\n";
            File.WriteAllText(a, janela + "ResolutionSizeX=800\r\n");
            ok("unreal: rejeita duplicata", !AjustarTela(pasta, l[0], 3440, 1440));
            File.WriteAllText(a, janela);
            ok("unreal: ultrawide sem borda e volta exata", AjustarTela(pasta, l[0], 3440, 1440) &&
               File.ReadAllText(a).Contains("ResolutionSizeX=3440") && File.ReadAllText(a).Contains("ResolutionSizeY=1440") &&
               File.ReadAllText(a).Contains("FullscreenMode=1") && Voltar(pasta, "JogoU") && File.ReadAllText(a) == janela);
            File.WriteAllText(a, ini);
            ok("unreal: percebe o jogo aberto",
               Aberto(new[] { "explorer", "JogoU-Win64-Shipping" }) != null &&
                   Aberto(new[] { "Outro-Win64-Shipping" }) == null);
            {
                bool mudou = Otimizar(pasta, l[0], 1, 2, 100, 2560, 1440);
                var to = File.ReadAllText(a);
                ok("unreal: botao Otimizar grava e volta igual",
                   mudou && to.Contains("ShadowQuality=1") && to.Contains("FrameRateLimit=100.000000") &&
                       to.Contains("SizeX=2560") && VoltarOtimo(pasta, l[0]) && File.ReadAllText(a) == ini);
            }
            ok("unreal: sem limite de FPS nao baixa sozinho", Aliviar(pasta, l[0]) == null);
            ok("unreal: ajusta para o PC",
               Pesado(l[0], 2, 2, 60) && Ajustar(pasta, l[0], 2, 2, 60) && !Pesado(l[0], 2, 2, 60));
            var t = File.ReadAllText(a);
            ok("unreal: baixa o alto e nao sobe o baixo",
               t.Contains("ShadowQuality=2") && t.Contains("TextureQuality=2") &&
                   t.Contains("EffectsQuality=1") && t.Contains("FrameRateLimit=60.000000") &&
                   t.Contains("ResolutionQuality=100") && t.Contains("SizeX=3840"));
            ok("unreal: placa no limite baixa um por vez",
               Aliviar(pasta, l[0]) == "sombras" && File.ReadAllText(a).Contains("ShadowQuality=1") &&
                   File.ReadAllText(a).Contains("GlobalIlluminationQuality=2"));
            ok("unreal: sobe o mais baixo e nao repete o que nao aguentou",
               Subir(pasta, l[0]) == "efeitos" && Subir(pasta, l[0]) != null &&
                   Enumerable.Range(0, 30).Select(i => Subir(pasta, l[0])).Last() == null &&
                   File.ReadAllText(a).Contains("ShadowQuality=1") &&
                   File.ReadAllText(a).Contains("EffectsQuality=3"));
            File.AppendAllText(a, "novo=1\r\n");
            ok("unreal: desfazer volta os graficos e preserva o resto",
               Voltar(pasta, "JogoU") && File.ReadAllText(a) == ini + "novo=1\r\n" &&
                   !Voltar(pasta, "JogoU"));
            Func<string, double, int> fo = (n, gb) => new Maquina { Placa = n, VideoGB = gb }.Forca;
            ok("meta: cada placa no seu nivel",
               fo("GeForce RTX 4090", 24) == 5 && fo("GeForce RTX 4060", 8) == 3 &&
                   fo("GeForce GTX 1650", 4) == 0 && fo("Radeon RX 580 Series", 8) == 2 &&
                   fo("UHD Graphics", 0.5) == 0);
            var eu = Maquina.Atual;
            ok("meta: leu este PC", eu.Placa != "" && eu.VideoGB > 0 && eu.RamGB > 0);
            o.Add(eu.Resumo + " | video " + eu.VideoGB.ToString("0.0") + " GB, forca " + eu.Forca);
            foreach (var h in new[] { 2160, 1440, 1080 })
                o.Add("meta " + h + ": " + eu.Meta(h, h == 2160 ? 60 : 100));
        }
        finally
        {
            Pasta = antes;
        }
        return o.ToArray();
    }
}

// PC com duas placas (notebook): diz ao Windows para abrir os jogos na placa forte.
static class PlacaForte
{
    public const string CHAVE = @"Software\Microsoft\DirectX\UserGpuPreferences";
    public static List<string> Programas(IEnumerable<string> pastas)
    {
        var r = new List<string>();
        foreach (var p in pastas)
        {
            var a = new List<FileInfo>();
            Andar(p, 0, a);
            r.AddRange(
                a.Where(x => x.Length > 200000 &&
                             !Regex.IsMatch(x.Name, "crash|report|redist|setup|unins|anticheat|helper|prereq",
                                            RegexOptions.IgnoreCase))
                    .OrderByDescending(x => x.Length)
                    .Take(3)
                    .Select(x => x.FullName));
        }
        return r;
    }
    static void Andar(string p, int n, List<FileInfo> a)
    {
        try
        {
            var d = new DirectoryInfo(p);
            a.AddRange(d.GetFiles("*.exe"));
            if (n < 4)
                foreach (var s in d.GetDirectories())
                    Andar(s.FullName, n + 1, a);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    public static List<string> Faltam(IEnumerable<string> exes, string chave)
    {
        using (var k = Registry.CurrentUser.OpenSubKey(chave)) return exes
            .Where(x => k == null || k.GetValue(x) == null)
            .ToList();
    } // escolha feita pela pessoa nao e trocada
    public static void Ligar(IEnumerable<string> exes, string chave)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(chave)) foreach (var x in exes)
            k.SetValue(x, "GpuPreference=2;");
    }
    public static void Desligar(IEnumerable<string> exes, string chave)
    {
        using (var k = Registry.CurrentUser.OpenSubKey(
                   chave,
                   true)) if (k !=
                              null) foreach (var x in exes) if ("GpuPreference=2;".Equals(k.GetValue(x)))
            k.DeleteValue(x, false);
    }
}
