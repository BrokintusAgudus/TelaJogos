// A resolução do Windows é entrada para os perfis. Nenhum perfil altera o modo do monitor.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

static class Modo
{
    public static Dictionary<string, string> Saida(string[] chaves, Dictionary<string, string> atuais, int w, int h)
    {
        var r = new Dictionary<string, string>();
        if (chaves == null || w < 640 || h < 360 || w > 16384 || h > 16384 ||
            !chaves.All(atuais.ContainsKey)) return r;
        if (chaves.Length == 2 && chaves.All(c => Regex.IsMatch(atuais[c], @"^\d{3,5}$")))
        {
            r[chaves[0]] = w.ToString();
            r[chaves[1]] = h.ToString();
        }
        else if (chaves.Length == 1 && Regex.IsMatch(atuais[chaves[0]], @"^\d{3,5}x\d{3,5}$"))
            r[chaves[0]] = w + "x" + h;
        return r;
    }
    public static bool Preparar(Motor motor, string dir, Jogo g, int w, int h)
    {
        if (Mapa.Protegido(g.Titulo, null) || Mapa.Protegido(g.Nome, null)) return false;
        try
        {
            var pasta = NivelConsole.PastaDo(g);
            if (Mapa.Protegido(g.Nome, pasta)) return false;
            if (File.Exists(g.Arquivo) && g.Res != null)
            {
                var atual = motor.Valores(g);
                // Enumeração de resolução e índice devem ser gravados juntos pelo próprio jogo.
                if (!atual.ContainsKey("Resolution.idx"))
                {
                    var mudar = Saida(g.Res, atual, w, h);
                    if (mudar.Count > 0 && motor.PorValores(g, mudar) > 0)
                        motor.Log(g.Nome + ": saída do jogo em " + w + "x" + h);
                }
            }
            else if (!string.IsNullOrEmpty(pasta))
            {
                var u = Otimo.DaUnreal(pasta, true);
                if (u != null && u.Registro != null)
                {
                    var res = Unity.DeAgora(u);
                    if (Mapa.Teste == null && res != null && res[0] > 0 &&
                        (res[0] != w || res[1] != h) && Unity.Otimizar(dir, u, w, h, true))
                        motor.Log(g.Nome + ": saída Unity em " + w + "x" + h);
                }
                else if (u != null && u.Motor != null)
                {
                    if (MotoresExtra.AjustarTela(dir, u, w, h))
                        motor.Log(g.Nome + ": saída do jogo em " + w + "x" + h);
                }
                else if (u != null && Unreal.AjustarTela(dir, u, w, h))
                    motor.Log(g.Nome + ": janela sem bordas em " + w + "x" + h);
            }
            return true;
        }
        catch (Exception e)
        {
            motor.Log(g.Nome + ": não consegui adaptar o vídeo, mantive a abertura normal. " + e.Message);
            return false;
        }
    }

    public static IEnumerable<string> Testar()
    {
        var v = new Dictionary<string, string> { { "w", "1280" }, { "h", "720" }, { "res", "1280x720" } };
        var p = Saida(new[] { "w", "h" }, v, 3840, 2160);
        bool ok = p["w"] == "3840" && p["h"] == "2160" &&
            Saida(new[] { "res" }, v, 3440, 1440)["res"] == "3440x1440" &&
            Saida(new[] { "w", "ausente" }, v, 1920, 1080).Count == 0 &&
            Saida(new[] { "res" }, v, 0, 1080).Count == 0;
        yield return (ok ? "PASSOU  " : "FALHOU  ") + "resolução: adapta chaves reconhecidas sem mudar a tela";
        yield return (Janela.Pequena(1707, 960, 2560, 1440, unchecked((int)0x96000000)) &&
                      !Janela.Pequena(2560, 1440, 2560, 1440, unchecked((int)0x96000000)) &&
                      !Janela.Pequena(1280, 720, 2560, 1440, 0x16CF0000) &&
                      !Janela.Pequena(300, 200, 2560, 1440, unchecked((int)0x96000000))
                      ? "PASSOU  " : "FALHOU  ") + "resolução: janela sem borda menor que a tela cresce; com borda, não";
    }
}
