// Otimizacao automatica para motores adicionais (RE Engine, Rockstar XML, Witcher 3, Elden Ring, Source/Source 2)
// e preferencia de GPU dedicada (Alto Desempenho) no Windows por jogo. Tudo 100% reversivel via backup original.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

static class MotoresExtra
{
    static readonly CultureInfo I = CultureInfo.InvariantCulture;

    // So dentro de [SystemSettings]: as outras partes do arquivo tem as mesmas palavras.
    const string UE3 = @"^(?<=(?:^|\n)\[SystemSettings\][^\[]*)";

    static string Limpo(string s)
    {
        return Regex.Replace(s ?? "jogo", @"[^\w \-]", "_");
    }

    public static string Backup(string dir, JogoUnreal u)
    {
        return Path.Combine(dir, "originais", "otimo-" + Limpo(u.Nome) + ".bak");
    }

    public static JogoUnreal Detectar(string pasta)
    {
        if (string.IsNullOrEmpty(pasta) || !Directory.Exists(pasta))
            return null;
        string nomePasta = Path.GetFileName(pasta.TrimEnd('\\', '/')) ?? "";
        if (Mapa.Protegido(nomePasta, pasta))
            return null;
        try
        {
            // 1. RE Engine (Capcom: RE2/3/4/7/8/Requiem, DMC5, Monster Hunter, SF6, DD2)
            var reIni = Path.Combine(pasta, "config.ini");
            if (File.Exists(reIni))
            {
                var txt = File.ReadAllText(reIni, Encoding.UTF8);
                if (txt.IndexOf("[RenderConfig]", StringComparison.OrdinalIgnoreCase) >= 0)
                    return new JogoUnreal { Nome = "re-" + Limpo(nomePasta), Arquivo = reIni, Motor = "re" };
            }

            // 2. Rockstar XML (GTA V, GTA V Enhanced, Red Dead Redemption 2)
            var docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (!string.IsNullOrEmpty(docs))
            {
                if (Regex.IsMatch(nomePasta, @"Grand Theft Auto V|GTAV|GTA V", RegexOptions.IgnoreCase))
                {
                    bool enh = nomePasta.IndexOf("Enhanced", StringComparison.OrdinalIgnoreCase) >= 0;
                    var cand = Path.Combine(docs, "Rockstar Games",
                                            enh ? "GTA V Enhanced" : "GTA V", "settings.xml");
                    if (!File.Exists(cand))
                        cand = Path.Combine(docs, "Rockstar Games", "GTA V", "settings.xml");
                    if (File.Exists(cand))
                        return new JogoUnreal { Nome = "xml-" + Limpo(nomePasta), Arquivo = cand,
                                                Motor = "xml" };
                }
                if (Regex.IsMatch(nomePasta, @"Red Dead Redemption 2|RDR2", RegexOptions.IgnoreCase))
                {
                    var cand = Path.Combine(docs, "Rockstar Games", "Red Dead Redemption 2", "Settings",
                                            "system.xml");
                    if (File.Exists(cand))
                        return new JogoUnreal { Nome = "xml-" + Limpo(nomePasta), Arquivo = cand,
                                                Motor = "xml" };
                }
                // 3. The Witcher 3
                if (Regex.IsMatch(nomePasta, @"Witcher ?3", RegexOptions.IgnoreCase))
                {
                    var cand = Path.Combine(docs, "The Witcher 3", "user.settings");
                    if (File.Exists(cand))
                        return new JogoUnreal { Nome = "w3-" + Limpo(nomePasta), Arquivo = cand,
                                                Motor = "witcher" };
                }
            }

            // 4. Elden Ring
            if (Regex.IsMatch(nomePasta, @"ELDEN RING", RegexOptions.IgnoreCase))
            {
                var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                var cand = Path.Combine(appData, "EldenRing", "GraphicsConfig.xml");
                if (File.Exists(cand))
                    return new JogoUnreal { Nome = "er-" + Limpo(nomePasta), Arquivo = cand,
                                            Motor = "elden" };
            }

            // 5. Source / Source 2 (local cfg)
            foreach (var rel in new[] { @"game\csgo\cfg\cs2_video.txt", @"game\dota\cfg\video.txt",
                                        @"cfg\video.txt" })
            {
                var cand = Path.Combine(pasta, rel);
                if (File.Exists(cand))
                    return new JogoUnreal { Nome = "src-" + Limpo(nomePasta), Arquivo = cand,
                                            Motor = "source" };
            }
            // 6. Motores antigos: Unreal 3 e LEGO (Antigo.cs)
            return Antigo.Ajustes(pasta);
        }
        catch (Exception)
        {
        }
        return null;
    }

    public static int[] ResAtual(JogoUnreal u)
    {
        if (u == null || string.IsNullOrEmpty(u.Arquivo) || !File.Exists(u.Arquivo))
            return null;
        try
        {
            var txt = File.ReadAllText(u.Arquivo, Encoding.UTF8);
            int w = 0, h = 0;
            if (u.Motor == "re" || u.Motor == "witcher")
            {
                var m = Regex.Match(txt, @"(?:^|\n)Resolution\s*=\s*""?(\d+)x(\d+)""?",
                                    RegexOptions.IgnoreCase);
                if (m.Success && int.TryParse(m.Groups[1].Value, out w) &&
                    int.TryParse(m.Groups[2].Value, out h))
                    return new[] { w, h };
            }
            else if (u.Motor == "xml")
            {
                var mw = Regex.Match(txt, @"<(?:ScreenWidth|screenWidth)\s+value=""(\d+)""",
                                     RegexOptions.IgnoreCase);
                var mh = Regex.Match(txt, @"<(?:ScreenHeight|screenHeight)\s+value=""(\d+)""",
                                     RegexOptions.IgnoreCase);
                if (mw.Success && mh.Success && int.TryParse(mw.Groups[1].Value, out w) &&
                    int.TryParse(mh.Groups[1].Value, out h))
                    return new[] { w, h };
            }
            else if (u.Motor == "elden")
            {
                var mw = Regex.Match(txt, @"<Resolution-(?:FullScreen|Borderless)Width>(\d+)<",
                                     RegexOptions.IgnoreCase);
                var mh = Regex.Match(txt, @"<Resolution-(?:FullScreen|Borderless)Height>(\d+)<",
                                     RegexOptions.IgnoreCase);
                if (mw.Success && mh.Success && int.TryParse(mw.Groups[1].Value, out w) &&
                    int.TryParse(mh.Groups[1].Value, out h))
                    return new[] { w, h };
            }
            else if (u.Motor == "source")
            {
                var mw = Regex.Match(txt, @"""setting\.defaultres""\s+""(\d+)""", RegexOptions.IgnoreCase);
                var mh = Regex.Match(txt, @"""setting\.defaultresheight""\s+""(\d+)""",
                                     RegexOptions.IgnoreCase);
                if (mw.Success && mh.Success && int.TryParse(mw.Groups[1].Value, out w) &&
                    int.TryParse(mh.Groups[1].Value, out h))
                    return new[] { w, h };
            }
            else if (u.Motor == "ue3" || u.Motor == "lego")
            {
                bool ue = u.Motor == "ue3";
                var mw = Regex.Match(txt, ue ? UE3 + @"ResX=(\d+)" : @"^ScreenWidth[ \t]+(\d+)",
                                     RegexOptions.Multiline);
                var mh = Regex.Match(txt, ue ? UE3 + @"ResY=(\d+)" : @"^ScreenHeight[ \t]+(\d+)",
                                     RegexOptions.Multiline);
                if (mw.Success && mh.Success && int.TryParse(mw.Groups[1].Value, out w) &&
                    int.TryParse(mh.Groups[1].Value, out h))
                    return new[] { w, h };
            }
        }
        catch (Exception)
        {
        }
        return null;
    }

    public static string Otimizar(string dir, JogoUnreal u, string modo, int fps, int w, int h, Maquina maq)
    {
        if (u == null || string.IsNullOrEmpty(u.Arquivo) || !File.Exists(u.Arquivo))
            return "";
        var bak = Backup(dir, u);
        if (!File.Exists(bak))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(bak));
            File.Copy(u.Arquivo, bak, true);
        }
        var orig = File.ReadAllText(bak, Encoding.UTF8);
        var txt = orig;
        bool rap = modo == "rapido", cons = modo == "console";
        var mudou = new List<string>();
        var fam = NivelConsole.Familia(maq != null ? maq.Placa : "", maq != null ? maq.VideoGB : 0);

        Action<string, string, string> trocarRegex = (padrao, novoVal, rotulo) =>
        {
            var m = Regex.Match(txt, padrao, RegexOptions.IgnoreCase | RegexOptions.Multiline);
            if (!m.Success)
                return;
            var antes = m.Groups[2].Value.Trim();
            if (string.Equals(antes, novoVal, StringComparison.OrdinalIgnoreCase))
                return;
            txt = Regex.Replace(txt, padrao, "${1}" + novoVal + "${3}",
                                RegexOptions.IgnoreCase | RegexOptions.Multiline);
            mudou.Add(rotulo + " " + antes + " → " + novoVal);
        };

        if (u.Motor == "re")
        {
            int fpsAlvo = RitmoConsole.FpsVrr(fps, fps);
            trocarRegex(@"^(Resolution\s*=\s*)([^\r\n]+)()", w + "x" + h, "Resolução");
            trocarRegex(@"^(VSync\s*=\s*)([^\r\n]+)()", "False", "VSync");
            trocarRegex(@"^((?:Max)?FrameRate\s*=\s*)(\d+)()", fpsAlvo.ToString(I), "FPS");
            if (fam == "rtx")
            {
                trocarRegex(@"^(UpscalingAlgorithm\s*=\s*)([^\r\n]+)()", "DLSS", "Upscaling");
                trocarRegex(@"^(UpscalingQuality_DLSS\s*=\s*)([^\r\n]+)()",
                            rap ? "Balanced" : "MaxQuality", "DLSS");
            }
            else if (fam == "amd")
            {
                trocarRegex(@"^(UpscalingAlgorithm\s*=\s*)([^\r\n]+)()", "FSR2", "Upscaling");
                trocarRegex(@"^(UpscalingQuality_FSR\d*\s*=\s*)([^\r\n]+)()",
                            rap ? "Balanced" : "Quality", "FSR");
            }
            else if (fam == "intel")
            {
                trocarRegex(@"^(UpscalingAlgorithm\s*=\s*)([^\r\n]+)()", "XeSS", "Upscaling");
                trocarRegex(@"^(UpscalingQuality_XeSS\s*=\s*)([^\r\n]+)()",
                            rap ? "Balanced" : "Quality", "XeSS");
            }
            if (rap)
                trocarRegex(@"^(FrameGeneration\s*=\s*)([^\r\n]+)()", "Off", "FrameGen");
        }
        else if (u.Motor == "xml")
        {
            trocarRegex(@"(<(?:ScreenWidth|screenWidth)\s+value="")(\d+)("")", w.ToString(I), "Largura");
            trocarRegex(@"(<(?:ScreenHeight|screenHeight)\s+value="")(\d+)("")", h.ToString(I), "Altura");
            trocarRegex(@"(<(?:VSync|vSync)\s+value="")([^""]+)("")", cons ? "1" : "0", "VSync");
            if (cons)
            {
                // Preset Rockstar / Xbox Series X (GTA V / RDR2): texturas e anisotropico altos,
                // grama/sombras/reflexos/agua calibrados para frametime cravado sem perda visual.
                int tex = maq != null && maq.VideoGB > 0 && maq.VideoGB <= 6 ? 1 : 2;
                trocarRegex(@"(<(?:TextureQuality|textureQuality)\s+value="")(\d+)("")", tex.ToString(I),
                            "Texturas");
                trocarRegex(@"(<(?:AnisotropicQualityLevel|anisotropicFiltering)\s+value="")(\d+)("")",
                            "16", "Anisotrópico");
                trocarRegex(@"(<(?:ShadowQuality|shadowQuality)\s+value="")(\d+)("")", "1", "Sombras");
                trocarRegex(@"(<(?:ReflectionQuality|reflectionQuality)\s+value="")(\d+)("")", "1",
                            "Reflexos");
                trocarRegex(@"(<(?:GrassQuality|grassQuality)\s+value="")(\d+)("")", "1", "Vegetação");
                trocarRegex(@"(<(?:WaterQuality|waterQuality)\s+value="")(\d+)("")", "1", "Água");
                trocarRegex(@"(<(?:PostFX|postFX)\s+value="")(\d+)("")", "1", "Pós-FX");
            }
        }
        else if (u.Motor == "witcher")
        {
            trocarRegex(@"^(Resolution\s*=\s*""?)(\d+x\d+)(""?)", w + "x" + h, "Resolução");
            trocarRegex(@"^(VSync\s*=\s*)([^\r\n]+)()", "false", "VSync");
            trocarRegex(@"^(LimitFPS\s*=\s*)(\d+)()", fps.ToString(I), "Limite FPS");
        }
        else if (u.Motor == "elden")
        {
            trocarRegex(@"(<Resolution-FullScreenWidth>)(\d+)(</Resolution-FullScreenWidth>)",
                        w.ToString(I), "Largura");
            trocarRegex(@"(<Resolution-FullScreenHeight>)(\d+)(</Resolution-FullScreenHeight>)",
                        h.ToString(I), "Altura");
            trocarRegex(@"(<Resolution-BorderlessWidth>)(\d+)(</Resolution-BorderlessWidth>)",
                        w.ToString(I), "Largura");
            trocarRegex(@"(<Resolution-BorderlessHeight>)(\d+)(</Resolution-BorderlessHeight>)",
                        h.ToString(I), "Altura");
        }
        else if (u.Motor == "source")
        {
            trocarRegex(@"(""setting\.defaultres""\s+"")(\d+)("")", w.ToString(I), "Largura");
            trocarRegex(@"(""setting\.defaultresheight""\s+"")(\d+)("")", h.ToString(I), "Altura");
            trocarRegex(@"(""setting\.mat_vsync""\s+"")(\d+)("")", "0", "VSync");
        }

        else if (u.Motor == "ue3")
        {
            trocarRegex(UE3 + @"(ResX=)(\d+)()", w.ToString(I), "Largura");
            trocarRegex(UE3 + @"(ResY=)(\d+)()", h.ToString(I), "Altura");
            trocarRegex(UE3 + @"(MaxAnisotropy=)(\d+)()", "16", "Nitidez do chão");
        }
        else if (u.Motor == "lego")
        {
            trocarRegex(@"^(ScreenWidth[ \t]+)(\d+)()", w.ToString(I), "Largura");
            trocarRegex(@"^(ScreenHeight[ \t]+)(\d+)()", h.ToString(I), "Altura");
        }

        if (txt != orig)
            Motor.Gravar(u.Arquivo, Encoding.UTF8.GetBytes(txt));
        return mudou.Count == 0 ? ""
                                : mudou.Count + (mudou.Count == 1 ? " ajuste: " : " ajustes: ") +
                                      string.Join(" · ", mudou.Take(4).ToArray());
    }

    public static bool Voltar(string dir, JogoUnreal u)
    {
        var bak = Backup(dir, u);
        if (!File.Exists(bak) || string.IsNullOrEmpty(u.Arquivo))
            return false;
        File.Copy(bak, u.Arquivo, true);
        File.Delete(bak);
        return true;
    }

    // Ajusta apenas resolucao de saida e tela cheia antes de abrir o jogo (sem mexer em graficos).
    public static bool AjustarTela(string dir, JogoUnreal u, int w, int h)
    {
        if (u == null || string.IsNullOrEmpty(u.Arquivo) || !File.Exists(u.Arquivo) || w < 640 || h < 360)
            return false;
        try
        {
            var dados = File.ReadAllBytes(u.Arquivo);
            var utf = new UTF8Encoding(false, true);
            int inicio = dados.Take(3).SequenceEqual(Encoding.UTF8.GetPreamble()) ? 3 : 0;
            var orig = utf.GetString(dados, inicio, dados.Length - inicio);
            if (orig.Contains("\0") || Regex.IsMatch(orig, @"(?im)^\s*Resolution\.idx\s*=")) return false;
            var txt = orig;
            Action<string, string> rep = (padrao, val) =>
            {
                txt = Regex.Replace(txt, padrao, "${1}" + val + "${3}",
                                    RegexOptions.IgnoreCase | RegexOptions.Multiline);
            };
            if (u.Motor == "re")
                rep(@"^([ \t]*Resolution[ \t]*=[ \t]*)(\d+x\d+)(?=[ \t]*(?:[;#]|\r?$))()", w + "x" + h);
            else if (u.Motor == "xml")
            {
                rep(@"(<(?:ScreenWidth|screenWidth)\s+value="")(\d+)("")", w.ToString(I));
                rep(@"(<(?:ScreenHeight|screenHeight)\s+value="")(\d+)("")", h.ToString(I));
            }
            else if (u.Motor == "witcher")
                rep(@"^(Resolution\s*=\s*""?)(\d+x\d+)(""?)", w + "x" + h);
            else if (u.Motor == "elden")
            {
                rep(@"(<Resolution-FullScreenWidth>)(\d+)(</Resolution-FullScreenWidth>)", w.ToString(I));
                rep(@"(<Resolution-FullScreenHeight>)(\d+)(</Resolution-FullScreenHeight>)", h.ToString(I));
                rep(@"(<Resolution-BorderlessWidth>)(\d+)(</Resolution-BorderlessWidth>)", w.ToString(I));
                rep(@"(<Resolution-BorderlessHeight>)(\d+)(</Resolution-BorderlessHeight>)", h.ToString(I));
            }
            else if (u.Motor == "source")
            {
                rep(@"(""setting\.defaultres""\s+"")(\d+)("")", w.ToString(I));
                rep(@"(""setting\.defaultresheight""\s+"")(\d+)("")", h.ToString(I));
            }
            else if (u.Motor == "ue3")
            {
                rep(UE3 + @"(ResX=)(\d+)()", w.ToString(I));
                rep(UE3 + @"(ResY=)(\d+)()", h.ToString(I));
            }
            else if (u.Motor == "lego")
            {
                rep(@"^(ScreenWidth[ \t]+)(\d+)()", w.ToString(I));
                rep(@"^(ScreenHeight[ \t]+)(\d+)()", h.ToString(I));
            }
            if (txt == orig)
                return false;
            var bak = Backup(dir, u);
            if (!File.Exists(bak))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(bak));
                File.Copy(u.Arquivo, bak, false);
            }
            if (!File.ReadAllBytes(u.Arquivo).SequenceEqual(dados)) return false;
            Motor.Gravar(u.Arquivo, dados.Take(inicio).Concat(utf.GetBytes(txt)).ToArray());
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}

// Forca o Windows a abrir o executavel do jogo na placa de video dedicada (Alto Desempenho = GpuPreference=2).
static class GpuWindows
{
    const string CHAVE = @"Software\Microsoft\DirectX\UserGpuPreferences";

    static string Limpo(string s)
    {
        return Regex.Replace(s ?? "jogo", @"[^\w \-]", "_");
    }

    public static string Bak(string dir, string nome)
    {
        return Path.Combine(dir, "originais", "gpu-" + Limpo(nome) + ".txt");
    }

    static readonly Regex ignora = new Regex(
        @"crash|unins|setup|redist|helper|report|launcher|updater|vc_|dxsetup|cef|webview|cleanup",
        RegexOptions.IgnoreCase);

    public static string AcharExePrincipal(string pasta)
    {
        if (string.IsNullOrEmpty(pasta) || !Directory.Exists(pasta))
            return null;
        try
        {
            var todos = new List<FileInfo>();
            Action<DirectoryInfo, int> varrer = null;
            varrer = (d, nivel) =>
            {
                try
                {
                    foreach (var f in d.GetFiles("*.exe"))
                        if (!ignora.IsMatch(f.Name))
                            todos.Add(f);
                    if (nivel < 3)
                        foreach (var sub in d.GetDirectories())
                            if ((sub.Attributes & FileAttributes.ReparsePoint) == 0)
                                varrer(sub, nivel + 1);
                }
                catch (Exception)
                {
                }
            };
            varrer(new DirectoryInfo(pasta), 0);
            var melhor = todos.OrderByDescending(f => f.Length).FirstOrDefault();
            return melhor != null ? melhor.FullName : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static bool ForcarDedicada(string dir, string nome, string pastaOuExe)
    {
        if (Mapa.Teste != null || string.IsNullOrEmpty(pastaOuExe))
            return false;
        string exe = File.Exists(pastaOuExe) &&
                             pastaOuExe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                         ? pastaOuExe
                         : AcharExePrincipal(pastaOuExe);
        if (string.IsNullOrEmpty(exe) || !File.Exists(exe))
            return false;
        try
        {
            using (var k = Registry.CurrentUser.CreateSubKey(CHAVE))
            {
                if (k == null)
                    return false;
                var bak = Bak(dir, nome);
                if (!File.Exists(bak))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(bak));
                    var antes = k.GetValue(exe) as string;
                    File.WriteAllLines(bak, new[] { exe, antes ?? "" }, new UTF8Encoding(false));
                }
                var atual = k.GetValue(exe) as string ?? "";
                if (atual.IndexOf("GpuPreference=2;", StringComparison.OrdinalIgnoreCase) >= 0)
                    return false;
                k.SetValue(exe, "GpuPreference=2;", RegistryValueKind.String);
                return true;
            }
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static void Voltar(string dir, string nome)
    {
        if (Mapa.Teste != null)
            return;
        try
        {
            var bak = Bak(dir, nome);
            if (!File.Exists(bak))
                return;
            var ls = File.ReadAllLines(bak, Encoding.UTF8);
            if (ls.Length > 0 && !string.IsNullOrEmpty(ls[0]))
            {
                using (var k = Registry.CurrentUser.OpenSubKey(CHAVE, true))
                {
                    if (k != null)
                    {
                        if (ls.Length > 1 && !string.IsNullOrEmpty(ls[1]))
                            k.SetValue(ls[0], ls[1], RegistryValueKind.String);
                        else
                            k.DeleteValue(ls[0], false);
                    }
                }
            }
            File.Delete(bak);
        }
        catch (Exception)
        {
        }
    }
}

// Ritmo nivel console: timer de 1 ms (timeBeginPeriod) apenas enquanto um jogo esta aberto (reduz
// micro-stutters e melhora 1% low em DX11/DX12), Windows Game Mode ativo e teto VRR (Hz - 3) para
// telas de 100 Hz+ (evita bater no VSync e corta atraso no controle).
static class RitmoConsole
{
    [System.Runtime.InteropServices.DllImport("winmm.dll")]
    static extern uint timeBeginPeriod(uint uPeriod);
    [System.Runtime.InteropServices.DllImport("winmm.dll")]
    static extern uint timeEndPeriod(uint uPeriod);

    static bool ativo, viuGameMode;

    public static int FpsVrr(int fps, int hz)
    {
        return hz >= 100 && fps >= hz ? hz - 3 : fps;
    }

    public static void GarantirGameMode()
    {
        if (viuGameMode || Mapa.Teste != null)
            return;
        viuGameMode = true;
        try
        {
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar"))
                if (k != null && k.GetValue("AllowAutoGameMode") == null)
                    k.SetValue("AllowAutoGameMode", 1, RegistryValueKind.DWord);
        }
        catch (Exception)
        {
        }
    }

    public static void Atualizar(bool jogando, Action<string> log)
    {
        if (Mapa.Teste != null)
            return;
        if (jogando)
        {
            GarantirGameMode();
            if (!ativo)
            {
                try
                {
                    if (timeBeginPeriod(1) == 0)
                    {
                        ativo = true;
                        if (log != null)
                            log("Ritmo console: timer 1 ms ativado durante o jogo");
                    }
                }
                catch (Exception)
                {
                }
            }
        }
        else if (ativo)
        {
            ativo = false;
            try
            {
                timeEndPeriod(1);
                if (log != null)
                    log("Ritmo console: timer devolvido ao normal");
            }
            catch (Exception)
            {
            }
        }
    }
}

