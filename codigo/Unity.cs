// Jogos feitos na Unity guardam a tela no registro do Windows, sempre com os mesmos nomes. So muda o que o
// jogo ja gravou, e guarda antes.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

static class Unity
{
    const string L = "Screenmanager Resolution Width", A = "Screenmanager Resolution Height",
                 N = "Screenmanager Resolution Use Native", F = "Screenmanager Fullscreen mode";
    // O jogo diz quem fez e como se chama em <jogo>_Data\app.info.
    public static string[] Dono(string pasta)
    {
        try
        {
            if (pasta == null || !Directory.Exists(pasta))
                return null;
            foreach (var d in new[] { pasta }.Concat(Directory.GetDirectories(pasta)))
                foreach (var x in Directory.GetDirectories(d, "*_Data"))
                {
                    var f = Path.Combine(x, "app.info");
                    if (!File.Exists(f))
                        continue;
                    var l = File.ReadAllLines(f, Encoding.UTF8)
                                .Select(y => y.Trim())
                                .Where(y => y != "")
                                .ToArray();
                    if (l.Length >= 2 &&
                        l.Take(2).All(y => y.IndexOfAny(new[] { '\\', '/' }) < 0 && y != ".."))
                        return new[] { l[0], l[1] };
                }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return null;
    }
    public static JogoUnreal De(string pasta)
    {
        var d = Dono(pasta);
        if (d == null)
            return null;
        var j =
            new JogoUnreal { Nome = "unity-" + Limpo(d[1]), Registro = @"Software\" + d[0] + "\\" + d[1] };
        return DeAgora(j) == null ? null : j;
    }
    static string Limpo(string s)
    {
        return Regex.Replace(s, @"[^\w \-]", "_");
    }
    static string Nome(RegistryKey k, string q)
    {
        return k.GetValueNames().FirstOrDefault(x => Regex.IsMatch(x, "^" + Regex.Escape(q) + @"_h\d+$") &&
                                                     k.GetValueKind(x) == RegistryValueKind.DWord);
    }
    static int Valor(RegistryKey k, string q)
    {
        var n = Nome(k, q);
        return n == null ? -1 : (int)k.GetValue(n);
    }
    // A tela que o jogo usa agora; null se ele nunca gravou, e 0x0 se ele segue a tela do Windows.
    public static int[] DeAgora(JogoUnreal j)
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(j.Registro))
            {
                if (k == null)
                    return null;
                int w = Valor(k, L), h = Valor(k, A);
                return w < 0 || h < 0 ? null : Valor(k, N) == 1 ? new[] { 0, 0 } : new[] { w, h };
            }
        }
        catch (System.Security.SecurityException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
    static string Copia(string dir, JogoUnreal j)
    {
        return Path.Combine(dir, "originais", "otimo-" + j.Nome + ".txt");
    }
    // A de antes da primeira otimizacao, para a conta nao partir do que o app mesmo pos.
    public static int[] DeAntes(string dir, JogoUnreal j)
    {
        try
        {
            var c = Copia(dir, j);
            if (!File.Exists(c))
                return DeAgora(j);
            var v = Abrir(c);
            int w, h, n;
            return v.TryGetValue(L, out w) && v.TryGetValue(A, out h)
                       ? v.TryGetValue(N, out n) && n == 1 ? new[] { 0, 0 } : new[] { w, h }
                       : DeAgora(j);
        }
        catch (IOException)
        {
            return DeAgora(j);
        }
    }
    static Dictionary<string, int> Abrir(string c)
    {
        var r = new Dictionary<string, int>();
        foreach (var l in File.ReadAllLines(c, Encoding.UTF8))
        {
            var p = l.Split('\t');
            int v;
            if (p.Length == 2 && int.TryParse(p[1], out v))
                r[p[0]] = v;
        }
        return r;
    }
    static void Gravar(RegistryKey k, string q, int v)
    {
        var n = Nome(k, q);
        if (n != null)
            k.SetValue(n, v, RegistryValueKind.DWord);
    }
    public static bool Otimizar(string dir, JogoUnreal j, int w, int h, bool nativa)
    {
        Voltar(dir, j);
        using (var k = Registry.CurrentUser.OpenSubKey(j.Registro, true))
        {
            if (k == null)
                return false;
            var a = new[] { L, A, N, F }
                        .Select(q => new { q, v = Valor(k, q) })
                        .Where(x => x.v >= 0)
                        .ToDictionary(x => x.q, x => x.v);
            var c = Copia(dir, j);
            Directory.CreateDirectory(Path.GetDirectoryName(c));
            File.WriteAllLines(c, a.Select(x => x.Key + "\t" + x.Value).ToArray(), Encoding.UTF8);
            Gravar(k, L, w);
            Gravar(k, A, h);
            Gravar(k, N, nativa ? 1 : 0);
            if (a.ContainsKey(F) && a[F] == 3)
                Gravar(k, F, 1); // em janela: passa para a tela inteira sem borda
            return a.Any(x => Valor(k, x.Key) != x.Value);
        }
    }
    public static bool Voltar(string dir, JogoUnreal j)
    {
        var c = Copia(dir, j);
        if (!File.Exists(c))
            return false;
        using (var k = Registry.CurrentUser.OpenSubKey(
                   j.Registro, true)) if (k != null) foreach (var x in Abrir(c)) Gravar(k, x.Key, x.Value);
        File.Delete(c);
        return true;
    }

    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var r = new List<string>();
        var quem = "TelaJogosTeste" + System.Diagnostics.Process.GetCurrentProcess().Id;
        var d = Path.Combine(pasta, "unity");
        var g = Path.Combine(d, "Jogo");
        Directory.CreateDirectory(Path.Combine(g, "Jogo_Data"));
        File.WriteAllText(Path.Combine(g, @"Jogo_Data\app.info"), quem + "\nJogo Falso");
        r.Add(ok("unity: jogo que nunca gravou a tela fica fora", De(g) == null && De(d + "x") == null));
        try
        {
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\" + quem + @"\Jogo Falso"))
            {
                k.SetValue(L + "_h182942802", 1280, RegistryValueKind.DWord);
                k.SetValue(A + "_h2627697771", 720, RegistryValueKind.DWord);
                k.SetValue(L + " Default_h680557497", 5, RegistryValueKind.DWord);
                k.SetValue(N + "_h1405027254", 0, RegistryValueKind.DWord);
                k.SetValue(F + "_h3630240806", 3, RegistryValueKind.DWord);
                k.SetValue("progresso_h1", 77, RegistryValueKind.DWord);
                var j = De(g);
                r.Add(ok("unity: acha o jogo pelo app.info e le a tela",
                         j != null && DeAgora(j)[0] == 1280 && Otimo.DaUnreal(g) != null));
                Otimizar(d, j, 2560, 1440, false);
                Otimizar(d, j, 1920, 1080, false);
                r.Add(ok("unity: grava so a tela e sai da janela",
                         Valor(k, L) == 1920 && Valor(k, A) == 1080 && Valor(k, F) == 1 &&
                             (int)k.GetValue("progresso_h1") == 77 &&
                             (int)k.GetValue(L + " Default_h680557497") == 5 && DeAntes(d, j)[0] == 1280));
                Voltar(d, j);
                r.Add(ok("unity: volta como era",
                         Valor(k, L) == 1280 && Valor(k, A) == 720 && Valor(k, F) == 3 && !Voltar(d, j)));
                var pl = Otimo.Planejar(d, new Jogo("Falso", "").Info("Falso", ""), j, Tela.TV, "imagem");
                var alvo = Tela.De(Tela.TV);
                r.Add(ok("unity: plano acompanha a tela e preserva o registro até aplicar",
                         pl.Mexe && pl.Resolucao == alvo.W + "x" + alvo.H && DeAgora(j)[0] == 1280));
            }
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\" + quem);
        }
        return r;
    }
}
