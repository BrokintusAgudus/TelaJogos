// "Otimizar para o meu PC": le as pecas e a tela, escolhe a meta e deixa o jogo pronto para ela.
// Resposta rapida: 100 quadros por segundo ou mais (10 ms por quadro). Imagem bonita: o que a tela mostra,
// com a melhor qualidade. Depois disso o app mede as partidas e sobe ou baixa um ajuste por vez ate chegar na
// meta. Tudo pode voltar como era.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

partial class Motor
{
    public Dictionary<string, string> Valores(Jogo g)
    {
        return Ler(g, E.GetString(File.ReadAllBytes(g.Arquivo)));
    }
    // So troca o que o arquivo do jogo ja tem. Guarda antes uma copia inteira.
    public int PorValores(Jogo g, Dictionary<string, string> novo)
    {
        var b = File.ReadAllBytes(g.Arquivo);
        var t = Trocar(g, E.GetString(b), novo);
        if (t.Value == 0)
            return 0;
        File.WriteAllBytes(P("originais\\" + g.Nome + "-ultimo.bak"), b);
        Gravar(g.Arquivo, E.GetBytes(t.Key));
        return t.Value;
    }
    string AntesOtimo(Jogo g, string tela)
    {
        return P("perfis\\" + g.Nome + "." + tela + ".antes");
    }
    public bool TemAntes(Jogo g, string tela)
    {
        return File.Exists(AntesOtimo(g, tela));
    }
    public void GuardarAntes(Jogo g, string tela)
    {
        if (!TemAntes(g, tela))
            Salvar(AntesOtimo(g, tela), Valores(g));
    }
    public void VoltarAntes(Jogo g, string tela, bool apagar)
    {
        var f = AntesOtimo(g, tela);
        if (!File.Exists(f))
            return;
        PorValores(g, Abrir(f));
        if (apagar)
            File.Delete(f);
    }
    public Dictionary<string, string> Antes(Jogo g, string tela)
    {
        return TemAntes(g, tela) ? Abrir(AntesOtimo(g, tela)) : null;
    }
    public string TelaAplicada(Jogo g)
    {
        try
        {
            return File.Exists(Estado(g)) ? File.ReadAllText(Estado(g)) : "";
        }
        catch (IOException)
        {
            return "";
        }
    }
}

class Plano
{
    public string Modo, Resolucao, Resumo, Meta;
    public int Fps, Hz, Medido, Passos;
    public bool Mexe;
    public double Ms
    {
        get {
            return 1000.0 / Fps;
        }
    }
}

static class Otimo
{
    static readonly CultureInfo I = CultureInfo.InvariantCulture;
    static CultureInfo B
    {
        get {
            return Idioma.Cultura;
        }
    }
    static string Arq(string dir)
    {
        return Path.Combine(dir, "otimo.txt");
    }
    static List<string[]> Linhas(string dir)
    {
        try
        {
            return File.Exists(Arq(dir)) ? File.ReadAllLines(Arq(dir), Encoding.UTF8)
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
    public static string Escolhido(string dir, string jogo, string tela)
    {
        var l = Linhas(dir).LastOrDefault(x => x[0] == jogo && x[1] == tela);
        return l == null ? "" : l[2];
    }
    static void Anotar(string dir, string jogo, string tela, string modo, int fps)
    {
        var l = Linhas(dir).Where(x => !(x[0] == jogo && x[1] == tela)).ToList();
        if (modo != "")
            l.Add(new[] { jogo, tela, modo, fps.ToString(I) });
        Motor.Gravar(Arq(dir), Encoding.UTF8.GetBytes(
                                   string.Concat(l.Select(x => string.Join("\t", x) + "\r\n").ToArray())));
    }
    // A meta que as partidas usam para subir ou baixar os graficos. Sem escolha, vale o que a tela mostra.
    public static int Meta(string dir, string jogo, string tela, int hz)
    {
        int f;
        var l = Linhas(dir).LastOrDefault(x => x[0] == jogo && x[1] == tela);
        return l != null && int.TryParse(l[3], out f) && f >= 30 && f <= 480 ? f : hz;
    }
    public static string Milis(double ms)
    {
        return ms.ToString("0.0", B) + " ms";
    }

    public static int FpsDo(string modo, int hz)
    {
        if (modo == "console")
            return hz >= 120 ? hz / 2 : Math.Min(60, hz); // metade exata em 120Hz+ (60/72/90/120 FPS) ou 60 FPS cravados
        return modo == "rapido" ? Math.Max(100, Math.Min(240, hz)) : hz;
    }
    // Resolucao para a meta: 4K a 100 quadros so com placa topo de linha.
    // No modo "console" (Series X), mantem a resolucao nativa na tela para HUD nitido e usa reconstrucao
    // (DLSS/FSR/XeSS + resolucao dinamica) internamente.
    public static int[] Res(string modo, int forca, int w, int h)
    {
        if (modo == "console")
            return h > 1440 && forca < 2 ? Proporcao(w, h, 1440) : new[] { w, h };
        if (modo == "rapido")
        {
            if (h > 1440 && forca < 5)
                return forca >= 3 ? Proporcao(w, h, 1440) : Proporcao(w, h, 1080);
            if (h > 1080 && h <= 1440 && forca < 3)
                return Proporcao(w, h, 1080);
            return new[] { w, h };
        }
        return h > 1440 && forca < 3 ? Proporcao(w, h, 1080) : new[] { w, h };
    }
    static int[] Proporcao(int w, int h, int alvo)
    {
        return w * 9 == h * 16 ? new[] { alvo * 16 / 9, alvo } : new[] { w, h };
    }
    // Quantos ajustes baixar ja de saida. Medido, faz a conta; sem medida, so baixa quando a meta passa muito
    // do que a tela pede.
    public static int Quantos(string modo, int fps, int medido, int hz)
    {
        if (medido > 0)
            return medido >= fps * 0.97 ? 0
                                        : Math.Min(6, (int)Math.Ceiling(((double)fps / medido - 1) / 0.08));
        return modo == "rapido" && hz < 90 ? 3 : 0;
    }

    // O que cada jogo aceita por fora. So entram valores que o proprio jogo grava.
    static Dictionary<string, string> Valores(Jogo g, Dictionary<string, string> v, string modo, int fps,
                                              int[] res, Maquina maq)
    {
        var n = new Dictionary<string, string>();
        bool rap = modo == "rapido", cons = modo == "console";
        var f = fps.ToString(I);
        switch (g.Nome)
        {
        case "NoMansSky":
            n["MaxframeRate"] = f;
            n["VsyncEx"] = cons ? "On" : "Off";
            if (rap)
                n["DLSSFrameGeneration"] = "Off";
            if (cons)
            {
                n["VolumetricsQuality"] = "Standard";
                n["ShadowDetail"] = "Enhanced";
                n["ReflectionsQuality"] = "Standard";
                n["TextureDetail"] = maq.VideoGB > 0 && maq.VideoGB <= 6 ? "Enhanced" : "Ultra";
            }
            break;
        case "Helldivers2":
            n["framerate_limit_enabled"] = "true";
            n["framerate_limit"] = f;
            n["vsync"] = "false";
            break;
        case "ACBlackFlag":
            n["framerate_limiter"] = "1";
            n["framerate_target"] = f + ".00000";
            n["VSyncMode"] = "0";
            if (rap)
                n["frame_generation_interpolation_count"] = "0";
            break;
        case "LeagueOfLegends":
            n["WaitForVerticalSync"] = "0";
            break;
        case "Overwatch":
            n["VerticalSyncEnabled"] = "0";
            break;
        case "Deadlock":
            n["mat_vsync"] = "0";
            break;
        case "ResidentEvilRequiem":
            n["VSync"] = "False";
            {
                var fam = NivelConsole.Familia(maq.Placa, maq.VideoGB);
                if (fam == "rtx")
                {
                    n["UpscalingAlgorithm"] = "DLSS";
                    n["UpscalingQuality_DLSS"] = rap ? "Balanced" : "MaxQuality";
                }
                else if (fam == "amd")
                {
                    n["UpscalingAlgorithm"] = "FSR2";
                    n["UpscalingQuality_FSR2"] = rap ? "Balanced" : "Quality";
                }
                else if (fam == "intel")
                {
                    n["UpscalingAlgorithm"] = "XeSS";
                    n["UpscalingQuality_XeSS"] = rap ? "Balanced" : "Quality";
                }
            }
            if (rap)
                n["FrameGeneration"] = "Off";
            break; // valores conferidos no jogo em 26/12/2026: ele aceita e grava de volta
        case "Cyberpunk2077":
            bool cria = v.ContainsKey("DLSSFrameGen") && v["DLSSFrameGen"].Trim() == "true";
            if (rap)
            {
                n["DLSSFrameGen"] = "false";
                n["FrameGeneration"] = "Off";
                n["FrameGeneration.idx"] = "0";
                n["MotionBlur"] = "Off";
                n["ChromaticAberration"] = "false";
                if (maq.Forca < 4)
                    n["RayTracing"] = "false";
                cria = false;
            } // quadro criado deixa bonito, mas atrasa o controle
            if (NivelConsole.Familia(maq.Placa, maq.VideoGB) == "rtx")
                n["DLSSLowLatency"] = "On";
            if (cons)
            {
                // Preset estilo Xbox Series X (Digital Foundry): nuvens/neblina/sombras distantes no Medio,
                // texturas e nitidez no Alto + upscaling reconstruido + FPS cravado.
                n["VolumetricCloudsQuality"] = "Medium";
                n["VolumetricFogResolution"] = "Medium";
                n["CascadedShadowsResolution"] = "Medium";
                n["ScreenSpaceReflectionsQuality"] = "Medium";
                n["MotionBlur"] = "Off";
                n["ChromaticAberration"] = "false";
                n["FilmGrain"] = "false";
                if (maq.Forca < 4)
                    n["RayTracing"] = "false";
                n["DynamicResolutionScaling"] = "true";
            }
            if (!cria)
            {
                n["MaximumFPS_OnOff"] = "true";
                n["MaximumFPS_Value"] = cons ? f : RitmoConsole.FpsVrr(fps, fps).ToString(I);
            }
            break;
        }
        // Calibracao de VRAM estilo console: evita estouro de memoria de video em placas de <= 6 GB
        if (maq.VideoGB > 0 && maq.VideoGB <= 6)
        {
            if (v.ContainsKey("TextureQualityEx"))
                n["TextureQualityEx"] = "High";
            if (v.ContainsKey("TextureQuality"))
                n["TextureQuality"] = "Medium";
        }
        if (rap)
        {
            if (v.ContainsKey("MotionBlur") && !n.ContainsKey("MotionBlur"))
                n["MotionBlur"] = "Off";
            if (v.ContainsKey("ChromaticAberration") && !n.ContainsKey("ChromaticAberration"))
                n["ChromaticAberration"] = "Off";
        }
        foreach (var c in g.Chaves)
            if (c.LG == "W")
                n[c.Id] = res[0].ToString(I);
            else if (c.LG == "H")
                n[c.Id] = res[1].ToString(I);
            else if (c.LG != null && Regex.IsMatch(c.LG, @"^\d+x\d+$"))
                n[c.Id] = res[0] + "x" + res[1];
        if (g.Nome == "ResidentEvilRequiem")
            n["Resolution"] = res[0] + "x" + res[1];
        return n.Where(x => v.ContainsKey(x.Key)).ToDictionary(x => x.Key, x => x.Value);
    }
    // A resolucao de agora, ou a de antes da primeira otimizacao.
    static int[] DeAgora(string dir, Jogo g, string tela)
    {
        try
        {
            if (string.IsNullOrEmpty(g.Arquivo) || !File.Exists(g.Arquivo))
                return null;
            var m = new Motor(dir, new List<Jogo> { g });
            var v = m.Antes(g, tela) ?? m.Valores(g);
            string s;
            int w, h;
            if (g.Nome == "ResidentEvilRequiem" && v.TryGetValue("Resolution", out s))
            {
                var p = s.Trim().Split('x');
                return p.Length == 2 && int.TryParse(p[0], out w) && int.TryParse(p[1], out h)
                           ? new[] { w, h }
                           : null;
            }
            var cw = g.Chaves.FirstOrDefault(c => c.LG == "W");
            var ch = g.Chaves.FirstOrDefault(c => c.LG == "H");
            return cw != null && ch != null && v.ContainsKey(cw.Id) && v.ContainsKey(ch.Id) &&
                           int.TryParse(v[cw.Id].Trim(), out w) && int.TryParse(v[ch.Id].Trim(), out h) &&
                           w >= 640 && h >= 480
                       ? new[] { w, h }
                       : null;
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
    // Quanto da placa a ultima partida usou; -1 sem partida.
    static int UsoDe(string dir, Jogo g)
    {
        try
        {
            var f = Path.Combine(dir, "partidas.txt");
            if (!File.Exists(f))
                return -1;
            var l = File.ReadAllLines(f, Encoding.UTF8).LastOrDefault(x => x.Contains("  " + g.Titulo + ":"));
            var u = l == null ? null : Regex.Match(l, @"uso m.dio (\d+)%");
            return u != null && u.Success ? int.Parse(u.Groups[1].Value) : -1;
        }
        catch (IOException)
        {
            return -1;
        }
    }
    // Subir a resolucao so com folga provada: placa cheia, ou pressa, ficam no maximo na de agora.
    public static int[] SemPesar(int[] quer, int[] agora, string modo, int uso)
    {
        return agora == null || agora[1] >= quer[1] || modo != "rapido" && uso >= 0 && uso < 75 ? quer
                                                                                                : agora;
    }
    static int[] ResDo(string dir, Jogo g, JogoUnreal u, string tela, string modo, Maquina m, Tela.Dados d)
    {
        var a = u != null && u.Registro != null ? Unity.DeAntes(dir, u)
              : u != null && u.Motor != null    ? MotoresExtra.ResAtual(u)
                                                : DeAgora(dir, g, tela);
        if (a != null && a[0] == 0)
            a = new[] { d.W, d.H };
        // Se o jogo estava salvo para outra tela (ex.: trocou de monitor 1080p para TV 4K),
        // permite adaptar a resolucao para a tela atual em vez de travar na antiga.
        if (a != null && g != null && !string.IsNullOrEmpty(g.Arquivo))
        {
            var est = new Motor(dir, new List<Jogo> { g }).TelaAplicada(g);
            if (!string.IsNullOrEmpty(est) &&
                !est.StartsWith(tela + "|", StringComparison.OrdinalIgnoreCase))
                a = null;
        }
        return SemPesar(Res(modo, m.Forca, d.W, d.H), a, modo, UsoDe(dir, g));
    }
    static bool TemRes(Jogo g)
    {
        return g.Chaves.Any(c => c.LG == "W") || g.Nome == "ResidentEvilRequiem";
    }
    // Jogo feito na Unreal que nao esta na lista: descobre pela pasta dele.
    public static JogoUnreal DaUnreal(string pasta)
    {
        try
        {
            if (pasta == null || !Directory.Exists(pasta))
                return null;
            foreach (var d in new[] { pasta }.Concat(Directory.GetDirectories(pasta)))
            {
                var bin = Path.Combine(d, @"Binaries\Win64");
                if (!Directory.Exists(bin))
                    continue;
                foreach (var e in Directory.GetFiles(bin, "*-Win64-Shipping.exe"))
                {
                    var u = Unreal.De(Regex.Replace(Path.GetFileName(e), "-Win64-Shipping.exe$", "",
                                                    RegexOptions.IgnoreCase));
                    if (u != null)
                        return u;
                }
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        if (Mapa.Protegido(Path.GetFileName((pasta ?? "").TrimEnd('\\')), pasta))
            return null; // com anti-trapaca, nao mexe
        return Unity.De(pasta) ?? MotoresExtra.Detectar(pasta);
    }

    public static Plano Planejar(string dir, Jogo g, JogoUnreal u, string tela, string modo)
    {
        return Planejar(dir, g, u, tela, modo, Maquina.Atual);
    }
    static Plano Planejar(string dir, Jogo g, JogoUnreal u, string tela, string modo, Maquina m)
    {
        var d = Tela.De(tela) ?? Tela.Grande;
        var p = new Plano { Modo = modo, Hz = d.Hz, Fps = FpsDo(modo, d.Hz),
                            Mexe = !string.IsNullOrEmpty(g.Arquivo) && File.Exists(g.Arquivo) || u != null };
        var r = ResDo(dir, g, u, tela, modo, m, d);
        p.Resolucao = r[0] + "x" + r[1];
        var h = Historico.Ler(dir).LastOrDefault(x => x.Nome == g.Nome && x.Tela == tela);
        p.Medido = h == null ? 0 : h.Fps;
        p.Passos = g.Nome == "ResidentEvilRequiem" && p.Medido == 0
                       ? 0
                       : Quantos(modo, p.Fps, p.Medido,
                                 d.Hz); // nele o degrau e a nitidez do DLSS: sem medir, fica no equilibrado
        p.Resumo = (u != null || TemRes(g) ? Nome(r) + "  ·  " : "") + "meta de " + p.Fps + " FPS  ·  " +
                   Milis(p.Ms) + " por quadro";
        p.Meta = "Meta de " + p.Fps + " FPS" + (u != null || TemRes(g) ? "  ·  " + Nome(r) : "");
        return p;
    }
    static string Nome(int[] r)
    {
        return r[1] == 2160 ? "4K" : r[1] == 1440 ? "Quad HD" : r[1] == 1080 ? "Full HD" : r[0] + "x" + r[1];
    }

    // Devolve o que mudou, em palavras, ou lanca o erro. So com o jogo fechado.
    public static string Aplicar(string dir, Jogo g, JogoUnreal u, string tela, string modo)
    {
        return Aplicar(dir, g, u, tela, modo, Maquina.Atual);
    }
    static string Aplicar(string dir, Jogo g, JogoUnreal u, string tela, string modo, Maquina maq)
    {
        var p = Planejar(dir, g, u, tela, modo, maq);
        var d = Tela.De(tela) ?? Tela.Grande;
        var res = ResDo(dir, g, u, tela, modo, maq, d);
        var fez = new List<string>();
        int baixou = 0;
        string extraResumo = null;
        if (u != null && u.Registro != null)
            Unity.Otimizar(dir, u, res[0], res[1], res[0] == d.W && res[1] == d.H);
        else if (u != null && u.Motor != null)
            extraResumo = MotoresExtra.Otimizar(dir, u, modo, p.Fps, res[0], res[1], maq);
        else if (u != null && modo == "console")
        {
            int tex = maq.VideoGB >= 10 ? 3 : maq.VideoGB >= 7 ? 2 : 1;
            if (Unreal.OtimizarConsole(dir, u, tex, p.Fps, res[0], res[1]))
                fez.Add("gráficos (Fidelidade Inteligente)");
        }
        else if (u != null)
        {
            int teto = maq.TetoUnreal(res[1]);
            if (modo == "rapido" && maq.Forca < 5)
                teto = Math.Max(0, teto - 1);
            if (Unreal.Otimizar(dir, u, teto, Math.Min(3, maq.Forca), p.Fps, res[0], res[1]))
                fez.Add("gráficos");
        }
        else if (p.Mexe)
        {
            var m = new Motor(dir, new List<Jogo> { g });
            m.Passo(g, tela, false);
            if (m.TelaAplicada(g) != tela + "|0")
                m.Passo(g, tela, false);
            if (m.TemAntes(g, tela))
                m.VoltarAntes(g, tela, false);
            else
                m.GuardarAntes(g, tela);
            new Busca(dir).Esquecer(g.Nome + "|" + tela);
            new Provas(dir).Tirar(g.Nome + "|" + tela);
            var v = m.Valores(g);
            m.PorValores(g, Valores(g, v, modo, p.Fps, res, maq));
            for (int i = 0; i < p.Passos; i++)
            {
                var x = m.Mexer(g, tela, false, true);
                if (x == null)
                    break;
                baixou++;
            }
            m.Log(g.Nome + ": otimizado, " + modo + ", " + p.Fps + " FPS, " + baixou + " ajustes baixados");
        }
        Anotar(dir, g.Nome, tela, modo, p.Fps);
        if (extraResumo != null)
            return extraResumo == "" ? p.Resumo : extraResumo;
        if (u == null && p.Mexe)
        {
            var m = new Motor(dir, new List<Jogo> { g });
            var a0 = m.Antes(g, tela);
            var a1 = m.Valores(g);
            if (a0 == null)
                return "";
            var dif = a1.Where(x => a0.ContainsKey(x.Key) && !x.Key.EndsWith(".idx") &&
                                    a0[x.Key].Trim() != x.Value.Trim())
                        .Select(x => RotuloChave(x.Key) + " " + a0[x.Key].Trim() + " → " + x.Value.Trim())
                        .ToList();
            return dif.Count == 0
                       ? ""
                       : dif.Count + (dif.Count == 1 ? " ajuste: " : " ajustes: ") +
                             string.Join(" · ", dif.Take(4).ToArray());
        }
        return p.Resumo;
    }
    static string RotuloChave(string k)
    {
        if (k.IndexOf("Width", StringComparison.OrdinalIgnoreCase) >= 0)
            return "Largura";
        if (k.IndexOf("Height", StringComparison.OrdinalIgnoreCase) >= 0)
            return "Altura";
        if (k.IndexOf("Resolution", StringComparison.OrdinalIgnoreCase) >= 0)
            return "Resolução";
        if (k.IndexOf("Vsync", StringComparison.OrdinalIgnoreCase) >= 0 ||
            k.IndexOf("VerticalSync", StringComparison.OrdinalIgnoreCase) >= 0)
            return "VSync";
        if (k.IndexOf("FPS", StringComparison.OrdinalIgnoreCase) >= 0 ||
            k.IndexOf("frame", StringComparison.OrdinalIgnoreCase) >= 0)
            return "FPS";
        if (k.IndexOf("Upscaling", StringComparison.OrdinalIgnoreCase) >= 0 ||
            k.IndexOf("DLSS", StringComparison.OrdinalIgnoreCase) >= 0)
            return "Upscaling";
        return k;
    }
    public static void Voltar(string dir, Jogo g, JogoUnreal u, string tela)
    {
        if (u != null && u.Registro != null)
            Unity.Voltar(dir, u);
        else if (u != null && u.Motor != null)
            MotoresExtra.Voltar(dir, u);
        else if (u != null)
            Unreal.VoltarOtimo(dir, u);
        else if (!string.IsNullOrEmpty(g.Arquivo) && File.Exists(g.Arquivo))
        {
            var m = new Motor(dir, new List<Jogo> { g });
            m.Passo(g, tela, false);
            m.VoltarAntes(g, tela, true);
            new Busca(dir).Esquecer(g.Nome + "|" + tela);
            new Provas(dir).Tirar(g.Nome + "|" + tela);
            m.Log(g.Nome + ": otimizacao desfeita");
        }
        Anotar(dir, g.Nome, tela, "", 0);
    }

    // Com copias dos arquivos dos jogos instalados: o que muda em cada um, e se voltar deixa o arquivo
    // identico.
    public static string[] Provar(string dir, List<Jogo> jogos)
    {
        var o = new List<string>();
        foreach (var g in jogos)
        {
            if (string.IsNullOrEmpty(g.Arquivo) || !File.Exists(g.Arquivo))
                continue;
            try
            {
                var m = new Motor(dir, new List<Jogo> { g });
                m.Passo(g, g.Casa, false);
                if (m.TelaAplicada(g) != g.Casa + "|0")
                    m.Passo(g, g.Casa, false);
                var b0 = File.ReadAllBytes(g.Arquivo);
                var v0 = m.Valores(g);
                foreach (var modo in new[] { "rapido", "imagem" })
                {
                    var s = Aplicar(dir, g, null, g.Casa, modo);
                    var v1 = m.Valores(g);
                    var muda = v1.Where(x => v0.ContainsKey(x.Key) && v0[x.Key] != x.Value)
                                   .Select(x => x.Key + " " + v0[x.Key].Trim() + ">" + x.Value.Trim())
                                   .ToArray();
                    o.Add(g.Nome + " | " + modo + " | " + s + " | " +
                          (muda.Length == 0 ? "NADA MUDOU" : string.Join(", ", muda)));
                }
                Voltar(dir, g, null, g.Casa);
                o.Add((File.ReadAllBytes(g.Arquivo).SequenceEqual(b0) ? "PASSOU  " : "FALHOU  ") +
                      "otimizar de verdade: " + g.Nome + " volta igual");
            }
            catch (Exception x)
            {
                o.Add("FALHOU  otimizar de verdade: " + g.Nome + ": " + x.Message);
            }
        }
        return o.ToArray();
    }

    public static string[] Testar(string pasta)
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
        var d = Path.Combine(pasta, "otimo");
        Directory.CreateDirectory(d);
        var t = Tela.TV;
        var tl = Tela.De(t);
        ok("otimizar: resposta rapida pede no maximo 10 ms",
           FpsDo("rapido", 60) == 100 && FpsDo("rapido", 100) == 100 && FpsDo("rapido", 144) == 144 &&
               FpsDo("imagem", 60) == 60);
        Func<string, int, int, int, string> r = (mo, f, w, h) =>
            string.Join("x", Res(mo, f, w, h).Select(x => x + "").ToArray());
        ok("otimizar: resolucao conforme a placa e a tela",
           r("rapido", 3, 3840, 2160) == "2560x1440" && r("rapido", 5, 3840, 2160) == "3840x2160" &&
               r("rapido", 1, 3840, 2160) == "1920x1080" && r("imagem", 3, 3840, 2160) == "3840x2160" &&
               r("rapido", 3, 1920, 1080) == "1920x1080" && r("rapido", 2, 3440, 1440) == "3440x1440");
        {
            Func<int[], int[], string, int, int> sp = (q, a0, mo, us) => SemPesar(q, a0, mo, us)[1];
            var h4 = new[] { 3840, 2160 };
            var h2 = new[] { 2560, 1440 };
            var h1 = new[] { 1920, 1080 };
            ok("otimizar: nunca deixa mais pesado sem folga provada",
               sp(h2, h1, "rapido", 40) == 1080 && sp(h4, h2, "imagem", 97) == 1440 &&
                   sp(h4, h2, "imagem", 40) == 2160 && sp(h4, h2, "imagem", -1) == 1440 &&
                   sp(h2, h4, "rapido", 99) == 1440 && sp(h2, null, "rapido", -1) == 1440);
        }
        ok("otimizar: baixa conforme o FPS medido",
           Quantos("rapido", 100, 100, 60) == 0 && Quantos("rapido", 100, 80, 60) == 4 &&
               Quantos("rapido", 100, 30, 60) == 6 && Quantos("rapido", 100, 0, 60) == 3 &&
               Quantos("imagem", 60, 0, 60) == 0);
        var a = Path.Combine(d, "nms.txt");
        const string ini = "<Property name=\"ResolutionWidth\" value=\"3840\" " +
                           "/>\r\nMax=60\r\nVs=On\r\nSombra=High\r\nresto=7\r\n";
        File.WriteAllText(a, ini);
        var g = new Jogo("NoMansSky", a, "nms_falso")
                    .K("ResolutionWidth", "ResolutionWidth\" value=\"([^\"]*)\"", "W")
                    .K("MaxframeRate", "^Max=([^\r\n]*)")
                    .K("VsyncEx", "^Vs=([^\r\n]*)")
                    .K("Sombra", "^Sombra=([^\r\n]*)")
                    .Degrau("Sombra", "High", "Medium", "sombras")
                    .Degrau("Sombra", "Medium", "Low", "sombras")
                    .Info("Falso", "ResolutionWidth");
        var pc = new Maquina { Placa = "GeForce RTX 4060", VideoGB = 8 };
        int lw = Res("rapido", 3, tl.W, tl.H)[0], f0 = FpsDo("rapido", tl.Hz);
        Aplicar(d, g, null, t, "rapido", pc);
        var x1 = File.ReadAllText(a);
        ok("otimizar: grava limite, resolucao e graficos",
           x1.Contains("Max=" + f0) && x1.Contains("Vs=Off") && x1.Contains("value=\"" + lw + "\"") &&
               x1.Contains("resto=7") && (tl.Hz >= 90 || x1.Contains("Sombra=Low")) &&
               Meta(d, "NoMansSky", t, tl.Hz) == f0 && Escolhido(d, "NoMansSky", t) == "rapido");
        Aplicar(d, g, null, t, "imagem", pc);
        var x2 = File.ReadAllText(a);
        ok("otimizar: trocar de modo parte do original", x2.Contains("Max=" + tl.Hz) &&
                                                             x2.Contains("Sombra=High") &&
                                                             x2.Contains("value=\"" + tl.W + "\""));
        Voltar(d, g, null, t);
        ok("otimizar: volta exatamente como era", File.ReadAllText(a) == ini &&
                                                      Escolhido(d, "NoMansSky", t) == "" &&
                                                      Meta(d, "NoMansSky", t, 77) == 77);
        File.WriteAllText(Arq(d), "lixo\r\nNoMansSky\t" + t + "\trapido\txx\r\n");
        ok("otimizar: anotacao estragada nao quebra",
           Meta(d, "NoMansSky", t, 60) == 60 && !Planejar(d, new Jogo("X", ""), null, t, "rapido", pc).Mexe);
        // Teste RE Engine (AMD FSR) + reversao exata
        var reDir = Path.Combine(d, "RE4Teste");
        Directory.CreateDirectory(reDir);
        var reIni = Path.Combine(reDir, "config.ini");
        const string reOrig = "[RenderConfig]\r\nResolution=3840x2160\r\nVSync=True\r\nMaxFrameRate=60\r\nUpscalingAlgorithm=None\r\nUpscalingQuality_FSR2=Quality\r\n";
        File.WriteAllText(reIni, reOrig);
        var reU = MotoresExtra.Detectar(reDir);
        var pcAmd = new Maquina { Placa = "AMD Radeon RX 7600", VideoGB = 8 };
        var reRes = reU != null ? MotoresExtra.Otimizar(d, reU, "rapido", 120, 1920, 1080, pcAmd) : "";
        var reNovo = File.ReadAllText(reIni);
        bool reOk = reU != null && reU.Motor == "re" && reNovo.Contains("Resolution=1920x1080") &&
                    reNovo.Contains("VSync=False") && reNovo.Contains("UpscalingAlgorithm=FSR2") &&
                    reNovo.Contains("UpscalingQuality_FSR2=Balanced") && reRes.Contains("→");
        if (reU != null)
            MotoresExtra.Voltar(d, reU);
        ok("otimizar: RE Engine + AMD FSR + resumo Antes->Depois e volta igual",
           reOk && File.ReadAllText(reIni) == reOrig);
        ok("otimizar: teto VRR (Hz - 3) em telas de 100 Hz+",
           RitmoConsole.FpsVrr(100, 100) == 97 && RitmoConsole.FpsVrr(180, 180) == 177 &&
               RitmoConsole.FpsVrr(60, 60) == 60);
        ok("otimizar: Fidelidade Inteligente (metade exata em 120Hz+ e 60 FPS em 60Hz)",
           FpsDo("console", 120) == 60 && FpsDo("console", 144) == 72 && FpsDo("console", 180) == 90 &&
               FpsDo("console", 60) == 60);
        return o.ToArray();
    }
}
