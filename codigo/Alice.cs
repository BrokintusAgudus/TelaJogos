using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

// UE3: editar somente o INI do jogador, antes da partida. Nunca tocar no DefaultEngine ou nos saves.
sealed class Alice
{
    public static bool Eh(Jogo g)
    {
        return g != null && (Regex.IsMatch(g.Abrir ?? "", @"^steam://(?:rungameid|run)/19680(?:[/?#]|$)", RegexOptions.IgnoreCase) ||
            Regex.IsMatch(g.Titulo ?? g.Nome ?? "", @"^Alice\s*:?\s*Madness Returns[™®]?$", RegexOptions.IgnoreCase) ||
            g.Procs != null && g.Procs.Any(Executavel));
    }
    public static bool Executavel(string nome)
    {
        return string.Equals(nome, "AliceMadnessReturns", StringComparison.OrdinalIgnoreCase);
    }
    static string Marca(string dir) { return Path.Combine(dir, "alice_efeitos_originais.txt"); }
    public static bool Leve(string dir) { return !File.Exists(Marca(dir)); }
    public static void Alternar(string dir)
    {
        if (Leve(dir)) File.WriteAllText(Marca(dir), "1");
        else File.Delete(Marca(dir));
    }
    static readonly Regex Secao = new Regex(@"^[ \t]*\[([^\]\r\n]+)\][^\r\n]*|^[ \t]*([A-Za-z0-9_]+)[ \t]*=[ \t]*([^ \t\r\n;#]+)", RegexOptions.Multiline);
    static byte[] Editar(byte[] antes, int w, int h, bool leve)
    {
        if (w < 640 || h < 360 || w > 16384 || h > 16384) return null;
        // Latin-1 é uma correspondência byte a byte, inclusive em ANSI e UTF-8 com ou sem BOM.
        Encoding enc = Encoding.GetEncoding(28591);
        int inicio = 0;
        if (antes.Take(2).SequenceEqual(new byte[] { 255, 254 })) { enc = Encoding.Unicode; inicio = 2; }
        else if (antes.Take(2).SequenceEqual(new byte[] { 254, 255 })) { enc = Encoding.BigEndianUnicode; inicio = 2; }
        else if (antes.Take(3).SequenceEqual(new byte[] { 239, 187, 191 })) inicio = 3;
        var texto = enc.GetString(antes, inicio, antes.Length - inicio);
        if (texto.Contains("\0") || !enc.GetBytes(texto).SequenceEqual(antes.Skip(inicio))) return null;
        var valores = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
            { "ResX", w.ToString() }, { "ResY", h.ToString() }, { "Fullscreen", "False" }, { "ScreenPercentage", "100.000000" }
        };
        if (leve)
        {
            foreach (string k in new[] { "DynamicShadows", "MotionBlur", "DepthOfField", "AmbientOcclusion", "Bloom" })
                valores[k] = "False";
            valores["MaxMultisamples"] = "1";
        }
        var achou = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool sistema = false, motor = false;
        string novo = Secao.Replace(texto, m => {
            if (m.Groups[1].Success)
            {
                sistema = m.Groups[1].Value.Equals("SystemSettings", StringComparison.OrdinalIgnoreCase);
                motor = m.Groups[1].Value.Equals("Engine.Engine", StringComparison.OrdinalIgnoreCase);
                return m.Value;
            }
            string chave = m.Groups[2].Value, valor;
            if (motor && leve && chave.Equals("PhysXLevel", StringComparison.OrdinalIgnoreCase)) valor = "0";
            else if (!sistema || !valores.TryGetValue(chave, out valor)) return m.Value;
            achou.Add(chave);
            return m.Value.Substring(0, m.Groups[3].Index - m.Index) + valor;
        });
        if (!achou.IsSupersetOf(new[] { "ResX", "ResY", "Fullscreen" })) return null;
        if (texto == novo) return antes;
        return antes.Take(inicio).Concat(enc.GetBytes(novo)).ToArray();
    }
    string caminho;
    public bool Preparado { get; private set; }
    byte[] original, aplicado;
    static void Trocar(string ini, byte[] antes, byte[] depois, string backup)
    {
        string tmp = ini + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(tmp, depois);
            if (!File.ReadAllBytes(ini).SequenceEqual(antes)) throw new IOException("O INI mudou durante o ajuste.");
            File.Replace(tmp, ini, backup);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
    bool Aplicar(string ini, int w, int h, bool leve)
    {
        var f = new FileInfo(ini);
        if (!f.Exists || f.Length > 4194304 || (f.Attributes & (FileAttributes.ReadOnly | FileAttributes.ReparsePoint)) != 0)
            return false;
        byte[] dados = File.ReadAllBytes(ini);
        var novo = Editar(dados, w, h, leve);
        if (novo == null) return false;
        if (novo == dados) return Preparado = true;
        var bak = ini + ".TelaJogos.bak";
        Trocar(ini, dados, novo, File.Exists(bak) ? null : bak);
        caminho = ini;
        original = dados;
        aplicado = novo;
        return Preparado = true;
    }
    public void Antes(string dir, int w, int h, Action<string> log)
    {
        try
        {
            var docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrEmpty(docs)) return;
            var ini = Path.Combine(docs, @"My Games\Alice Madness Returns\AliceGame\Config\AliceEngine.ini");
            bool leve = Leve(dir);
            log(Aplicar(ini, w, h, leve) ? "Alice: " + w + "x" + h + (leve ? " carregamento leve" : " efeitos originais")
                                        : "Alice: INI sem alteração (ausente, protegido, incompatível ou já ajustado)");
        }
        catch (Exception e) { log("Alice: falha ao preparar vídeo: " + e.Message); }
    }
    public void Depois(Action<string> log)
    {
        Preparado = false;
        if (caminho == null) return;
        try
        {
            if (File.Exists(caminho) && File.ReadAllBytes(caminho).SequenceEqual(aplicado))
                Trocar(caminho, aplicado, original, null);
            else log("Alice: INI alterado durante o jogo, mantive as mudanças. Original em AliceEngine.ini.TelaJogos.bak");
        }
        catch (Exception e) { log("Alice: falha ao restaurar INI: " + e.Message); }
        finally { caminho = null; original = aplicado = null; }
    }
    public static string[] Testar(string dir)
    {
        var testes = new List<string>();
        Action<string, bool> ok = (n, b) => testes.Add((b ? "PASSOU  " : "FALHOU  ") + "Alice: " + n);
        ok("identifica Steam e executável sem confundir o primeiro Alice",
           Eh(new Jogo("teste", "") { Abrir = "steam://rungameid/19680" }) &&
           Eh(new Jogo("teste", "", "AliceMadnessReturns")) &&
           !Eh(new Jogo("Alice", "", "Alice") { Abrir = "steam://rungameid/196801" }));
        var texto = "[Engine.Engine]\r\nPhysXLevel=0\r\nbSmoothFrameRate=TRUE\r\nMinSmoothedFrameRate=22\r\nMaxSmoothedFrameRate=31\r\n" +
            "[SystemSettings]\r\nFullscreen=True\r\nResX=1280\r\nResY=720\r\nDynamicShadows=True\r\nMotionBlur=True\r\n" +
            "DepthOfField=True\r\nAmbientOcclusion=True\r\nBloom=True\r\nMaxMultisamples=4 ; ação\r\nUseVsync=True\r\nScreenPercentage=100.000000\r\n" +
            "[SystemSettingsEditor]\r\nResX=1280\r\nResY=720\r\n";
        foreach (var enc in new Encoding[] { new UTF8Encoding(true), Encoding.Unicode, Encoding.GetEncoding(1252) })
        {
            var dados = enc.GetPreamble().Concat(enc.GetBytes(texto)).ToArray();
            var alvo = Editar(dados, 3440, 1440, true);
            string t = enc.GetString(alvo);
            ok("resolução e efeitos em " + enc.WebName, t.Contains("ResX=3440\r\nResY=1440") &&
               t.Contains("Fullscreen=False") && t.Contains("MaxMultisamples=1 ; ação") &&
               t.Contains("MaxSmoothedFrameRate=31") && t.Contains("UseVsync=True") &&
               t.EndsWith("[SystemSettingsEditor]\r\nResX=1280\r\nResY=720\r\n") && Editar(alvo, 3440, 1440, true) == alvo);
        }
        var pasta = Path.Combine(dir, "teste-alice-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(pasta);
        var ini = Path.Combine(pasta, "AliceEngine.ini");
        File.WriteAllText(ini, texto);
        var a = new Alice();
        ok("rejeita tamanho inválido e INI incompleto", !a.Aplicar(ini, 0, 0, true) &&
           Editar(Encoding.ASCII.GetBytes("[SystemSettings]\nResX=1280"), 1920, 1080, true) == null);
        ok("4K sem reduzir efeitos", a.Aplicar(ini, 3840, 2160, false) &&
           File.ReadAllText(ini).Contains("MaxMultisamples=4") && File.ReadAllText(ini).Contains("ResX=3840") &&
           File.ReadAllText(ini + ".TelaJogos.bak") == texto);
        a.Depois(s => {});
        ok("restaura o original ao sair", !a.Preparado && File.ReadAllText(ini) == texto);
        a.Aplicar(ini, 1920, 1080, true);
        File.AppendAllText(ini, "; ajuste manual");
        a.Depois(s => {});
        ok("preserva alterações do jogador e primeiro backup", File.ReadAllText(ini).EndsWith("; ajuste manual") &&
           File.ReadAllText(ini + ".TelaJogos.bak") == texto);
        return testes.ToArray();
    }
}
