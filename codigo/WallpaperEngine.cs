// Integracao nativa com o Wallpaper Engine + papel de parede animado/estatico personalizado no Modo Imersao.
// Le os wallpapers instalados da Steam Workshop (431960) e pastas do Wallpaper Engine, controla via CLI oficial
// (-control openWallpaper / pause / play / nextWallpaper) e tambem aceita qualquer video/imagem do PC.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

static class WallpaperEngine
{
    public class Papel
    {
        public string Titulo;
        public string Tipo;      // video, scene, web, image
        public string Projeto;   // caminho para project.json (se for do Wallpaper Engine)
        public string Midia;     // video (.mp4/.webm/.wmv) ou imagem (.jpg/.png) para exibir no TelaJogos
        public bool EhVideo
        {
            get {
                return EhArquivoVideo(Midia);
            }
        }
    }

    public static bool EhArquivoVideo(string arq)
    {
        if (string.IsNullOrEmpty(arq))
            return false;
        var ext = Path.GetExtension(arq).ToLowerInvariant();
        return ext == ".mp4" || ext == ".webm" || ext == ".wmv" || ext == ".mov" || ext == ".mkv";
    }

    static string cacheExe;
    static DateTime cacheExeAte = DateTime.MinValue;
    static List<Papel> cacheLista;
    static DateTime cacheListaAte = DateTime.MinValue;
    static string cacheEscDir;
    static Papel cacheEsc;
    static bool temCacheEsc;
    static bool pausadoPorJogo;

    public static string AcharExe()
    {
        if (DateTime.Now < cacheExeAte)
            return cacheExe;
        cacheExeAte = DateTime.Now.AddSeconds(60);
        cacheExe = null;
        foreach (var ap in Programa.Bibliotecas())
        {
            var baseDir = Path.Combine(ap, @"common\wallpaper_engine");
            foreach (var nome in new[] { "wallpaper64.exe", "wallpaper32.exe" })
            {
                var p = Path.Combine(baseDir, nome);
                if (File.Exists(p))
                {
                    cacheExe = p;
                    return p;
                }
            }
        }
        return null;
    }

    public static bool Instalado()
    {
        return AcharExe() != null;
    }

    public static bool EstaRodando()
    {
        try
        {
            foreach (var nome in new[] { "wallpaper64", "wallpaper32" })
            {
                var ps = Process.GetProcessesByName(nome);
                bool tem = ps.Length > 0;
                foreach (var p in ps)
                    try
                    {
                        p.Dispose();
                    }
                    catch (Exception)
                    {
                    }
                if (tem)
                    return true;
            }
        }
        catch (Exception)
        {
        }
        return false;
    }

    public static void AtualizarComJogo(bool jogando, Action<string> log)
    {
        if (jogando)
        {
            if (pausadoPorJogo)
                return;
            if (EstaRodando())
            {
                Pausar();
                pausadoPorJogo = true;
                if (log != null)
                    log("Wallpaper Engine: pausado automaticamente durante o jogo");
            }
        }
        else if (pausadoPorJogo)
        {
            pausadoPorJogo = false;
            if (EstaRodando())
            {
                Retomar();
                if (log != null)
                    log("Wallpaper Engine: retomado apos encerrar o jogo");
            }
        }
    }

    public static void Comando(string args)
    {
        var exe = AcharExe();
        if (exe == null)
            return;
        try
        {
            Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true });
        }
        catch (Exception)
        {
        }
    }

    public static void AbrirNoWE(string projectJson)
    {
        if (!string.IsNullOrEmpty(projectJson) && File.Exists(projectJson))
            Comando("-control openWallpaper -file \"" + projectJson + "\"");
    }

    public static void Pausar()
    {
        Comando("-control pause");
    }

    public static void Retomar()
    {
        Comando("-control play");
    }

    public static void Proximo()
    {
        Comando("-control nextWallpaper");
    }

    public static void AbrirNavegadorWE()
    {
        if (Instalado())
            Comando("-control openBrowser");
        else
            try
            {
                Process.Start(new ProcessStartInfo("https://store.steampowered.com/app/431960/Wallpaper_Engine/") {
                    UseShellExecute = true
                });
            }
            catch (Exception)
            {
            }
    }

    public static List<Papel> Listar(int max = 40)
    {
        if (cacheLista != null && DateTime.Now < cacheListaAte)
            return cacheLista.Take(max).ToList();
        var r = new List<Papel>();
        var pastas = new List<string>();
        foreach (var ap in Programa.Bibliotecas())
        {
            pastas.Add(Path.Combine(ap, @"workshop\content\431960"));
            pastas.Add(Path.Combine(ap, @"common\wallpaper_engine\projects\myprojects"));
            pastas.Add(Path.Combine(ap, @"common\wallpaper_engine\projects\defaultprojects"));
        }
        foreach (var raiz in pastas.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!Directory.Exists(raiz))
                continue;
            try
            {
                foreach (var d in Directory.GetDirectories(raiz))
                {
                    if (r.Count >= max)
                        break;
                    var pj = Path.Combine(d, "project.json");
                    if (!File.Exists(pj))
                        continue;
                    var p = LerProjeto(pj, d);
                    if (p != null)
                        r.Add(p);
                }
            }
            catch (Exception)
            {
            }
            if (r.Count >= max)
                break;
        }
        cacheLista = r;
        cacheListaAte = DateTime.Now.AddSeconds(30);
        return r;
    }

    static Papel LerProjeto(string pj, string dir)
    {
        try
        {
            var txt = File.ReadAllText(pj, Encoding.UTF8);
            Func<string, string> campo = k =>
            {
                var m = Regex.Match(txt, "\"" + k + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"",
                                    RegexOptions.IgnoreCase);
                return m.Success ? Regex.Unescape(m.Groups[1].Value).Trim() : "";
            };
            var titulo = campo("title");
            if (titulo == "")
                titulo = Path.GetFileName(dir);
            var tipo = campo("type").ToLowerInvariant();
            var arq = campo("file");
            var prev = campo("preview");
            string midia = null;
            if (arq != "")
            {
                var cand = Path.Combine(dir, arq.Replace('/', '\\'));
                if (File.Exists(cand) && (EhArquivoVideo(cand) || EhImagem(cand)))
                    midia = cand;
            }
            if (midia == null && prev != "")
            {
                var cand = Path.Combine(dir, prev.Replace('/', '\\'));
                if (File.Exists(cand))
                    midia = cand;
            }
            if (midia == null)
                return null;
            return new Papel { Titulo = titulo, Tipo = tipo == "" ? "wallpaper" : tipo, Projeto = pj,
                               Midia = midia };
        }
        catch (Exception)
        {
            return null;
        }
    }

    static bool EhImagem(string arq)
    {
        var ext = Path.GetExtension(arq ?? "").ToLowerInvariant();
        return ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".bmp" || ext == ".webp" ||
               ext == ".gif";
    }

    static string ArqEscolha(string dir)
    {
        return Path.Combine(Mapa.Teste ?? dir, "wallpaper.txt");
    }

    // Guarda: linha 1 = caminho da midia (vazio = padrao arte dos jogos), linha 2 = project.json (opcional),
    // linha 3 = titulo.
    public static Papel LerEscolha(string dir)
    {
        var chave = Mapa.Teste ?? dir ?? "";
        if (temCacheEsc && cacheEscDir == chave)
            return cacheEsc;
        cacheEscDir = chave;
        temCacheEsc = true;
        cacheEsc = null;
        try
        {
            var f = ArqEscolha(dir);
            if (!File.Exists(f))
                return null;
            var ls = File.ReadAllLines(f, Encoding.UTF8);
            if (ls.Length == 0 || string.IsNullOrWhiteSpace(ls[0]) || !File.Exists(ls[0].Trim()))
                return null;
            cacheEsc = new Papel {
                Midia = ls[0].Trim(),
                Projeto = ls.Length > 1 ? ls[1].Trim() : "",
                Titulo = ls.Length > 2 && !string.IsNullOrWhiteSpace(ls[2])
                             ? ls[2].Trim()
                             : Path.GetFileNameWithoutExtension(ls[0].Trim())
            };
            return cacheEsc;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static void GuardarEscolha(string dir, Papel p)
    {
        cacheEscDir = Mapa.Teste ?? dir ?? "";
        temCacheEsc = true;
        cacheEsc = p != null && !string.IsNullOrEmpty(p.Midia) ? p : null;
        try
        {
            var f = ArqEscolha(dir);
            if (cacheEsc == null)
            {
                if (File.Exists(f))
                    File.Delete(f);
                return;
            }
            File.WriteAllLines(f, new[] { p.Midia ?? "", p.Projeto ?? "", p.Titulo ?? "" },
                               new UTF8Encoding(false));
        }
        catch (Exception)
        {
        }
    }
}
