// Conquistas que a Steam ja guardou neste PC. So leitura, sem internet e sem conta.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using IOPath = System.IO.Path;

class Conquista
{
    public string Nome, Des, Icone = "";
    public bool Feita, Oculta;
    public DateTime Quando;
    public double Quantos; // Quantos = % dos jogadores que tem
    // A conta usada por ultimo, quando ha mais de uma no PC.
    public static string Pasta(string steam)
    {
        try
        {
            var u = IOPath.Combine(steam, "userdata");
            return !Directory.Exists(u)
                       ? null
                       : Directory.GetDirectories(u)
                             .Select(c => IOPath.Combine(c, @"config\librarycache"))
                             .Where(p => File.Exists(IOPath.Combine(p, "achievement_progress.json")))
                             .OrderByDescending(
                                 p => File.GetLastWriteTime(IOPath.Combine(p, "achievement_progress.json")))
                             .FirstOrDefault();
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
    // Numero do jogo -> feitas e total.
    public static Dictionary<string, int[]> Progresso(string pasta)
    {
        var r = new Dictionary<string, int[]>();
        if (pasta == null)
            return r;
        try
        {
            foreach (Match m in Regex.Matches(
                         File.ReadAllText(IOPath.Combine(pasta, "achievement_progress.json")),
                         "\"appid\":(\\d+),\"unlocked\":(\\d+),\"total\":(\\d+)"))
            {
                int f, t;
                if (int.TryParse(m.Groups[2].Value, out f) && int.TryParse(m.Groups[3].Value, out t) &&
                    t > 0 && f <= t)
                    r[m.Groups[1].Value] = new[] { f, t };
            }
            foreach (var a in Directory.GetFiles(pasta, "*.json")
                         .Where(x => Regex.IsMatch(IOPath.GetFileName(x), @"^\d+\.json$")))
            {
                var s = File.ReadAllText(a);
                int f, t;
                if (int.TryParse(Regex.Match(s, "\"nAchieved\":(\\d+)").Groups[1].Value, out f) &&
                    int.TryParse(Regex.Match(s, "\"nTotal\":(\\d+)").Groups[1].Value, out t) && t > 0 &&
                    f <= t)
                {
                    var k = IOPath.GetFileNameWithoutExtension(a);
                    int[] ja;
                    if (!r.TryGetValue(k, out ja) || f >= ja[0])
                        r[k] = new[] { f, t };
                }
            } // o resumo so tem alguns jogos
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return r;
    }
    public static List<Conquista> Lista(string pasta, string id)
    {
        var r = new List<Conquista>();
        if (pasta == null || !Regex.IsMatch(id ?? "", @"^\d+$"))
            return r;
        try
        {
            var f = IOPath.Combine(pasta, id + ".json");
            if (!File.Exists(f))
                return r;
            var tudo = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(
                File.ReadAllText(f, Encoding.UTF8)) as object[];
            if (tudo == null)
                return r;
            foreach (var par in tudo.OfType<object[]>().Where(x => x.Length == 2 &&
                                                                   (x[0] as string) == "achievements"))
            {
                var cx = par[1] as Dictionary<string, object>;
                object d;
                if (cx == null || !cx.TryGetValue("data", out d))
                    continue;
                var dd = d as Dictionary<string, object>;
                if (dd == null)
                    continue;
                foreach (var k in new[] { "vecHighlight", "vecUnachieved" })
                {
                    object l;
                    if (!dd.TryGetValue(k, out l) || !(l is object[]))
                        continue;
                    foreach (var c in ((object[])l).OfType<Dictionary<string, object>>())
                    {
                        Func<string, object> v = n =>
                        {
                            object o;
                            return c.TryGetValue(n, out o) ? o : null;
                        };
                        var nome = v("strName") as string;
                        if (string.IsNullOrWhiteSpace(nome) || r.Any(x => x.Nome == nome))
                            continue;
                        var q = v("rtUnlocked");
                        var p = v("flAchieved");
                        r.Add(new Conquista {
                            Icone =
                                Regex.Match(v("strImage") as string ?? "", @"[0-9a-f]{40}\.(jpg|png)$").Value,
                            Nome = nome, Des = v("strDescription") as string ?? "",
                            Feita = true.Equals(v("bAchieved")), Oculta = true.Equals(v("bHidden")),
                            Quando = q == null
                                         ? DateTime.MinValue
                                         : new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                                               .AddSeconds(Convert.ToDouble(q, CultureInfo.InvariantCulture))
                                               .ToLocalTime(),
                            Quantos = p == null ? 0 : Convert.ToDouble(p, CultureInfo.InvariantCulture)
                        });
                    }
                }
            }
        }
        catch (Exception)
        {
            r.Clear();
        }
        return r; // formato mudou: fica so o total
    }
    public static List<Conquista> Ultimas(List<Conquista> l)
    {
        return l.Where(x => x.Feita).OrderByDescending(x => x.Quando).Take(3).ToList();
    }
    public static List<Conquista> Faltam(List<Conquista> l)
    {
        return l.Where(x => !x.Feita && !x.Oculta).OrderByDescending(x => x.Quantos).Take(3).ToList();
    }
    public static IEnumerable<string> Testar(string pasta)
    {
        var d = IOPath.Combine(pasta, "conquistas");
        Directory.CreateDirectory(d);
        File.WriteAllText(IOPath.Combine(d, "achievement_progress.json"),
                          "{\"mapCache\":[[10,{\"appid\":10,\"unlocked\":3,\"total\":9}],[20,{\"appid\":20," +
                          "\"unlocked\":0,\"total\":0}]]}");
        var p = Progresso(d);
        yield return (p.Count == 1 && p["10"][0] == 3 && p["10"][1] == 9 && Progresso(null).Count == 0
                          ? "PASSOU  "
                          : "FALHOU  ") +
            "conquistas: progresso de cada jogo";
        File.WriteAllText(
            IOPath.Combine(d, "10.json"),
            "[[\"outro\",1],[\"achievements\",{\"data\":{\"vecHighlight\":[{\"strName\":\"A\"," +
            "\"bAchieved\":true,\"rtUnlocked\":100},{\"strName\":\"B\",\"bAchieved\":true,\"rtUnlocked\":" +
            "200}],\"vecUnachieved\":[{\"strName\":\"C\",\"flAchieved\":5.5},{\"strName\":\"D\"," +
            "\"flAchieved\":60},{\"strName\":\"E\",\"flAchieved\":90,\"bHidden\":true}]}}]]");
        File.WriteAllText(IOPath.Combine(d, "11.json"), "{estragado");
        File.WriteAllText(IOPath.Combine(d, "12.json"),
                          "[[\"achievements\",{\"data\":{\"nTotal\":57,\"nAchieved\":30}}]]");
        p = Progresso(d);
        yield return (p.Count == 2 && p["12"][0] == 30 && p["12"][1] == 57 ? "PASSOU  " : "FALHOU  ") +
            "conquistas: jogo que nao esta no resumo";
        var l = Lista(d, "10");
        yield return (Ultimas(l).Select(x => x.Nome).SequenceEqual(new[] { "B", "A" }) &&
                              Faltam(l).Select(x => x.Nome).SequenceEqual(new[] { "D", "C" }) &&
                              Lista(d, "11").Count == 0 && Lista(d, "../10").Count == 0
                          ? "PASSOU  "
                          : "FALHOU  ") +
            "conquistas: ultimas e as que faltam, sem contar segredo";
    }
}

partial class Inicio
{
    // ---- Numeros do jogo, grandes, so com o que existe de verdade.
    readonly StackPanel placar = Lado();
    static Grid Barra(double w, double h, double parte)
    {
        var g = new Grid { Width = w, Height = h, HorizontalAlignment = HorizontalAlignment.Left };
        g.Children.Add(new Rectangle { Fill = Branco(0.24), RadiusX = h / 2, RadiusY = h / 2 });
        g.Children.Add(new Rectangle { Fill = Calor.Creme, RadiusX = h / 2, RadiusY = h / 2,
                                       HorizontalAlignment = HorizontalAlignment.Left,
                                       Width = parte <= 0 ? 0 : Math.Max(h, w * Math.Min(1, parte)) });
        return g;
    }
    void Placar(Ficha f)
    {
        Numeros(f, placar);
        info.Text = f.App != null ? f.Info : placar.Children.Count == 0 ? "Pronto para jogar" : "";
    }
    void Numeros(Ficha f, StackPanel placar, bool tudo = true)
    {
        placar.Children.Clear();
        Action<string, string, double> col = (v, n, parte) =>
        {
            if (placar.Children.Count > 0)
                placar.Children.Add(new Rectangle { Width = 1, Height = 44, Fill = Branco(0.22),
                                                    Margin = new Thickness(30, 4, 30, 0),
                                                    VerticalAlignment = VerticalAlignment.Top });
            var p = new StackPanel();
            p.Children.Add(Texto(v, 29, FontWeights.SemiBold, Calor.CREME));
            p.Children.Add(Texto(n, 18, FontWeights.Normal, Color.FromRgb(218, 204, 186)));
            if (parte >= 0)
            {
                var b = Barra(150, 4, parte);
                b.Margin = new Thickness(0, 8, 0, 0);
                p.Children.Add(b);
            }
            placar.Children.Add(p);
        };
        if (f.App == null)
        {
            if (f.Min > 0)
                col(Ficha.Tempo(f.Min), "Tempo de jogo", -1);
            if (f.Jogado > 0)
            {
                var d = Foto.Faz(
                    new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(f.Jogado).ToLocalTime(),
                    DateTime.Now);
                col(char.ToUpper(d[0]) + d.Substring(1), "Última vez", -1);
            }
            var me = medidas.LastOrDefault(x => x.Nome == f.G.Nome);
            if (me != null && tudo)
                col(me.Fps + " FPS", "Última medida", -1);
            if (f.Total > 0 && tudo)
                col(f.Feitas + " de " + f.Total,
                    f.Total > 1 && f.Feitas >= f.Total ? "Platinado" : "Conquistas",
                    (double)f.Feitas / f.Total);
        }
    }
    // ---- A sombra da tela pega um pouco da cor do jogo.
    readonly List<GradientStop> tons = new List<GradientStop>();
    readonly Dictionary<string, Color> cores = new Dictionary<string, Color>();
    int corVez;
    Rectangle Tom(Rectangle r)
    {
        tons.AddRange(((LinearGradientBrush)r.Fill).GradientStops);
        return r;
    }
    void Tingir(Ficha f, int ms)
    {
        int vez = ++corVez;
        if (f.Fundo == null)
        {
            Tingir(Cor(f), ms);
            return;
        }
        Color c;
        lock (cores) if (cores.TryGetValue(f.Fundo, out c))
        {
            Tingir(c, ms);
            return;
        }
        System.Threading.ThreadPool.QueueUserWorkItem(
            _ =>
            {
                var n = CorDa(f.Fundo);
                lock (cores) cores[f.Fundo] = n;
                Dispatcher.BeginInvoke((Action)(() =>
                                                {
                                                    if (vez == corVez)
                                                        Tingir(n, 500);
                                                }));
            });
    }
    void Tingir(Color c, int ms)
    {
        var m = Mescla(CHAO, Mescla(c, Calor.AMBAR, 0.4), 0.13);
        foreach (var g in tons)
            g.BeginAnimation(GradientStop.ColorProperty, new System.Windows.Media.Animation.ColorAnimation(
                                                             Color.FromArgb(g.Color.A, m.R, m.G, m.B),
                                                             TimeSpan.FromMilliseconds(Calmo ? 0 : ms)));
    }
}
