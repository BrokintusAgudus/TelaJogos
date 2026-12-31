// Capa, arte de fundo e logo dos jogos que nao vieram da Steam. Procura pelo nome na loja publica da Steam e
// guarda no PC. So sai o nome do jogo, sem conta nem senha. A pessoa pode desligar em Configuracoes >
// Sistema.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

static class Artista
{
    public static string Pasta; // a do app; vazia nos testes que nao pedem
    static string Opcao(string dir)
    {
        return Path.Combine(dir, "capas_internet.txt");
    }
    public static bool Ligada(string dir)
    {
        try
        {
            return !File.Exists(Opcao(dir)) || File.ReadAllText(Opcao(dir)).Trim() != "nao";
        }
        catch (IOException)
        {
            return false;
        }
    }
    public static void PorLigada(string dir, bool v)
    {
        try
        {
            File.WriteAllText(Opcao(dir), v ? "sim" : "nao");
        }
        catch (IOException)
        {
        }
    }

    static string Lugar(string titulo)
    {
        var s = Lojas.Simples(titulo);
        return Pasta == null || s == ""
                   ? null
                   : Path.Combine(Pasta, "artes", "loja", s.Length > 60 ? s.Substring(0, 60) : s);
    }
    // qual: "capa", "fundo", "logo" ou "deitada"
    public static string Arquivo(string titulo, string qual)
    {
        var p = Lugar(titulo);
        if (p == null)
            return null;
        p = Path.Combine(p, qual + (qual == "logo" ? ".png" : ".jpg"));
        return File.Exists(p) ? p : null;
    }
    static bool JaOlhou(string titulo)
    {
        var p = Lugar(titulo);
        if (p == null)
            return true;
        var f = Path.Combine(p, "id.txt");
        try
        {
            if (Lojas.Simples(titulo) == "alicemadnessreturns")
                return Faltam(titulo, null, null, null) == 0;
            if (!File.Exists(f)) return false;
            var dias = (DateTime.Now - File.GetLastWriteTime(f)).TotalDays;
            if (File.ReadAllText(f).Trim() == "") return dias < 30;
            return dias < 7 || Arquivo(titulo, "capa") != null && Arquivo(titulo, "fundo") != null;
        }
        catch (IOException)
        {
            return true;
        }
    }

    // Palavras de edicao que nao mudam o jogo: "Remastered" ainda serve de capa, "Vice City" nao.
    static readonly Regex edicao = new Regex(
        @"^(\W|the|of|year|game|remaster(ed)?|remake|enhanced|definitive|complete|deluxe|ultimate|gold|" +
        @"goty|standard|special|legendary|director'?s|cut|edition|pc|windows|version|and|hd)*$",
        RegexOptions.IgnoreCase);
    static readonly Regex anexo =
        new Regex(@"soundtrack|\bost\b|artbook|\bdlc\b|\bpack\b|season pass|\bdemo\b|wallpaper|playtest",
                  RegexOptions.IgnoreCase);
    // Escolhe o jogo de mesmo nome. Na duvida, nenhum: capa errada e pior que sem capa.
    public static string Escolher(string titulo, List<KeyValuePair<string, string>> achados)
    {
        var s = Lojas.Simples(titulo);
        if (s == "")
            return "";
        var bons = achados.Where(x => !anexo.IsMatch(x.Value) || anexo.IsMatch(titulo)).ToList();
        var igual = bons.FirstOrDefault(x => Lojas.Simples(x.Value) == s);
        if (igual.Key != null)
            return igual.Key;
        var t = Limpo(titulo);
        foreach (var x in bons)
        {
            var n = Limpo(x.Value);
            if (n.StartsWith(t + " ", StringComparison.OrdinalIgnoreCase) &&
                    edicao.IsMatch(n.Substring(t.Length)) ||
                t.StartsWith(n + " ", StringComparison.OrdinalIgnoreCase) &&
                    edicao.IsMatch(t.Substring(n.Length)))
                return x.Key;
        }
        return "";
    }
    static string Limpo(string s)
    {
        return Regex.Replace(Regex.Replace(s ?? "", "[®™©]", ""), @"[\s:\-–—_]+", " ").Trim();
    }

    public static List<KeyValuePair<string, string>> LerBusca(string json)
    {
        var r = new List<KeyValuePair<string, string>>();
        var o = Ler(json);
        object l;
        if (o == null || !o.TryGetValue("items", out l) || !(l is object[]))
            return r;
        foreach (var i in ((object[])l).OfType<Dictionary<string, object>>())
        {
            object t, n, d;
            if (i.TryGetValue("type", out t) && t as string == "app" && i.TryGetValue("id", out d) &&
                Regex.IsMatch(d + "", @"^\d{1,10}$") && i.TryGetValue("name", out n))
                r.Add(new KeyValuePair<string, string>(d + "", n + ""));
        }
        return r;
    }
    // Os enderecos das artes: capa, fundo e deitada. So nomes simples entram no endereco.
    public static Dictionary<string, string> LerArtes(string json, string id)
    {
        var r = new Dictionary<string, string>();
        var o = Ler(json);
        try
        {
            var a = (Dictionary<string, object>)((Dictionary<string, object>)((object[])(
                (Dictionary<string, object>)o["response"])["store_items"])[0])["assets"];
            var molde = a["asset_url_format"] + "";
            if (!Regex.IsMatch(molde, @"^steam/apps/" + id + @"/[\w/]*\$\{FILENAME\}(\?t=\d+)?$"))
                return r;
            Action<string, string[]> por = (q, ns) =>
            {
                foreach (var n in ns)
                {
                    object v;
                    if (a.TryGetValue(n, out v) && Regex.IsMatch(v + "", @"^[\w/\-]+\.(jpg|png)$"))
                    {
                        r[q] = "https://shared.steamstatic.com/store_item_assets/" +
                               molde.Replace("${FILENAME}", v + "");
                        return;
                    }
                }
            };
            por("capa", new[] { "library_capsule_2x", "library_capsule" });
            por("fundo", new[] { "library_hero_2x", "library_hero" });
            por("deitada", new[] { "header", "main_capsule" });
        }
        catch (NullReferenceException)
        {
        }
        catch (KeyNotFoundException)
        {
        }
        catch (InvalidCastException)
        {
        }
        catch (IndexOutOfRangeException)
        {
        }
        return r;
    }
    static Dictionary<string, object> Ler(string json)
    {
        try
        {
            return new JavaScriptSerializer { MaxJsonLength = 4000000 }.DeserializeObject(json ?? "")
                as Dictionary<string, object>;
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

    static byte[] Pedir(string url, int max)
    {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
        var p = (HttpWebRequest)WebRequest.Create(url);
        p.Timeout = p.ReadWriteTimeout = 8000;
        p.AllowAutoRedirect = false;
        var m = new MemoryStream();
        using (var r = (HttpWebResponse)p.GetResponse())
        {
            if (r.StatusCode != HttpStatusCode.OK)
                return null;
            using (var s = r.GetResponseStream())
            {
                var b = new byte[65536];
                int n;
                while ((n = s.Read(b, 0, b.Length)) > 0)
                {
                    m.Write(b, 0, n);
                    if (m.Length > max)
                        return null;
                }
            }
        }
        return m.ToArray();
    }
    // Endereco que veio do app de outra loja: so os servidores de imagem delas, e em jpg, que todo Windows
    // abre.
    public static string DaLoja(string u)
    {
        u = (u ?? "").Trim();
        if (u.StartsWith("//"))
            u = "https:" + u;
        Uri e;
        if (!Uri.TryCreate(u, UriKind.Absolute, out e) || e.Scheme != "https" ||
            !Regex.IsMatch(e.Host, @"(^|\.)(epicgames\.com|unrealengine\.com|gog\.com|gog-statics\.com|rgpub\.io|leagueoflegends\.com|steamstatic\.com)$"))
            return null;
        return Regex.Replace(e.AbsoluteUri, @"\.webp(?=\?|$)", ".jpg");
    }
    static bool Baixar(string url, string arq)
    {
        try
        {
            var b = Pedir(url, 12000000);
            if (b == null || b.Length == 0)
                return false;
            var q =
                BitmapDecoder
                    .Create(new MemoryStream(b), BitmapCreateOptions.DelayCreation, BitmapCacheOption.None)
                    .Frames[0];
            if (q.PixelWidth < 32 || q.PixelWidth > 8000 || q.PixelHeight > 8000)
                return false;
            var parte = arq + "." + System.Diagnostics.Process.GetCurrentProcess().Id + ".parte";
            File.WriteAllBytes(parte, b);
            if (File.Exists(arq))
                File.Delete(arq);
            File.Move(parte, arq);
            return true;
        }
        catch (Exception)
        {
            return false;
        } // sem internet, disco cheio ou imagem ruim: fica como estava
    }
    // Diz se chegou arte nova. Sem internet nao marca nada, e tenta de novo na proxima vez.
    static readonly Dictionary<string, string[]> FORA_STEAM = new Dictionary<string, string[]> {
        { "leagueoflegends", new[] { "https://ddragon.leagueoflegends.com/cdn/img/champion/loading/Ahri_0.jpg", "https://ddragon.leagueoflegends.com/cdn/img/champion/splash/Ahri_0.jpg" } },
        { "valorant", new[] { "https://cmsassets.rgpub.io/sanity/images/dsfx7636/news/9eb028de391e65072d06e77f06d0955f66b9fa2c-736x1104.jpg", "https://cmsassets.rgpub.io/sanity/images/dsfx7636/news/c8157d71a4776ddccd21d64f489806389a4d5c9a-1920x1080.jpg" } },
        { "teamfighttactics", new[] { "https://ddragon.leagueoflegends.com/cdn/img/champion/loading/Lux_0.jpg", "https://ddragon.leagueoflegends.com/cdn/img/champion/splash/Lux_0.jpg" } },
        { "rocketleague", new[] { "https://shared.steamstatic.com/store_item_assets/steam/apps/252950/library_600x900_2x.jpg", "https://shared.steamstatic.com/store_item_assets/steam/apps/252950/library_hero.jpg" } },
        { "fallguys", new[] { "https://shared.steamstatic.com/store_item_assets/steam/apps/1097150/library_600x900_2x.jpg", "https://shared.steamstatic.com/store_item_assets/steam/apps/1097150/library_hero.jpg" } }
    };
    static readonly object vez = new object();
    const int Capa = 1, Fundo = 2, Logo = 4;
    static int Faltam(string titulo, string capa, string fundo, string logo)
    {
        return (capa == null && Arquivo(titulo, "capa") == null ? Capa : 0) |
               (fundo == null && Arquivo(titulo, "fundo") == null ? Fundo : 0) |
               (logo == null && Arquivo(titulo, "logo") == null ? Logo : 0);
    }
    static readonly Dictionary<string, DateTime> tentativas = new Dictionary<string, DateTime>();
    static bool Completar(string titulo, string id, int falta)
    {
        if (falta == 0 || !Regex.IsMatch(id ?? "", @"^\d{1,10}$")) return false;
        lock (vez)
        {
            string p = Lugar(titulo);
            if (p == null) return false;
            var chave = p + "|" + id + "|" + falta;
            DateTime ultima;
            if (tentativas.TryGetValue(chave, out ultima) && DateTime.UtcNow - ultima < TimeSpan.FromMinutes(15))
                return false;
            tentativas[chave] = DateTime.UtcNow;
            try
            {
                Directory.CreateDirectory(p);
                var url = "https://shared.steamstatic.com/store_item_assets/steam/apps/" + id + "/";
                bool chegou = false;
                Action<int, string, string> obter = (tipo, arquivo, remoto) =>
                {
                    string destino = Path.Combine(p, arquivo);
                    if ((falta & tipo) != 0 && !File.Exists(destino) && Baixar(url + remoto, destino))
                    {
                        chegou = true;
                        falta &= ~tipo;
                    }
                };
                obter(Capa, "capa.jpg", "library_600x900_2x.jpg");
                obter(Capa, "capa.jpg", "library_600x900.jpg");
                obter(Fundo, "fundo.jpg", "library_hero.jpg");
                obter(Logo, "logo.png", "logo.png");
                if ((falta & (Capa | Fundo)) != 0)
                {
                    try
                    {
                        foreach (var a in Enderecos(id))
                            if ((a.Key == "capa" && (falta & Capa) != 0 || a.Key == "fundo" && (falta & Fundo) != 0)
                                && !File.Exists(Path.Combine(p, a.Key + ".jpg")))
                                chegou |= Baixar(a.Value, Path.Combine(p, a.Key + ".jpg"));
                    }
                    catch (WebException) { }
                }
                if (chegou) File.WriteAllText(Path.Combine(p, "id.txt"), id);
                return chegou;
            }
            catch (Exception) { return false; }
        }
    }
    static Dictionary<string, string> Enderecos(string id)
    {
        var js = Pedir("https://api.steampowered.com/IStoreBrowseService/GetItems/v1?input_json=" +
            Uri.EscapeDataString("{\"ids\":[{\"appid\":" + id +
                "}],\"context\":{\"language\":\"english\",\"country_code\":\"US\"},\"data_request\":{\"include_assets\":true}}"), 2000000);
        return js == null ? new Dictionary<string, string>() : LerArtes(Encoding.UTF8.GetString(js), id);
    }
    public static bool Buscar(string titulo)
    {
        lock (vez)
        {
            if (JaOlhou(titulo))
                return false;
            var p = Lugar(titulo);
            try
            {
                if (Lojas.Simples(titulo) == "alicemadnessreturns")
                    return Completar(titulo, "19680", Faltam(titulo, null, null, null));
                var dono = Contas.Epic(Contas.ArqEpic())
                               .Concat(Galaxy.Conta(Galaxy.Arq()))
                               .FirstOrDefault(x => DaLoja(x.Capa) != null && Lojas.Igual(x.Nome, titulo));
                if (dono != null)
                {
                    Directory.CreateDirectory(p);
                    if (Baixar(DaLoja(dono.Capa), Path.Combine(p, "capa.jpg")))
                    {
                        var fu = DaLoja(dono.Fundo);
                        if (fu != null)
                        {
                            Baixar(fu, Path.Combine(p, "fundo.jpg"));
                        }
                        File.WriteAllText(Path.Combine(p, "id.txt"), "loja");
                        return true;
                    }
                }
                string[] fix;
                if (FORA_STEAM.TryGetValue(Lojas.Simples(titulo), out fix))
                {
                    Directory.CreateDirectory(p);
                    if (Baixar(fix[0], Path.Combine(p, "capa.jpg")))
                    {
                        if (fix.Length > 1 && fix[1] != "")
                            Baixar(fix[1], Path.Combine(p, "fundo.jpg"));
                        File.WriteAllText(Path.Combine(p, "id.txt"), "loja");
                        return true;
                    }
                }
                var ach = Pedir("https://store.steampowered.com/api/storesearch/?l=english&cc=US&term=" +
                                    Uri.EscapeDataString(titulo),
                                2000000);
                if (ach == null)
                    return false;
                var id = Escolher(titulo, LerBusca(Encoding.UTF8.GetString(ach)));
                Directory.CreateDirectory(p);
                if (id == "")
                {
                    File.WriteAllText(Path.Combine(p, "id.txt"), "");
                    return false;
                }
                int n = 0;
                foreach (var a in Enderecos(id))
                    if (!File.Exists(Path.Combine(p, a.Key + ".jpg")) && Baixar(a.Value, Path.Combine(p, a.Key + ".jpg")))
                        n++;
                bool novas = Completar(titulo, id, Faltam(titulo, null, null, null));
                if (n > 0)
                    File.WriteAllText(Path.Combine(p, "id.txt"), id);
                return n > 0 || novas;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
    // Os jogos sem capa, um de cada vez e com calma.
    public static void Faltando(string dir, IEnumerable<Ficha> jogos, Action<string> chegou)
    {
        if (Mapa.Teste != null || Pasta == null || !Ligada(dir))
            return;
        var lista = jogos.Where(f => f != null && f.App == null && !string.IsNullOrWhiteSpace(f.G.Titulo) &&
            (f.Capa == null || f.Fundo == null || f.Logo == null)).ToArray();
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                try
                {
                    foreach (var f in lista)
                    {
                        if (!Ligada(dir))
                            return;
                        var t = f.G.Titulo;
                        int falta = Faltam(t, f.Capa, f.Fundo, f.Logo);
                        if (falta == 0) { chegou(t); continue; }
                        var id = Alice.Eh(f.G) ? "19680" : !string.IsNullOrEmpty(f.Id) ? f.Id : Ficha.Numero(f.G);
                        if (!string.IsNullOrEmpty(id) ? Completar(t, id, falta) :
                            (falta & (Capa | Fundo)) != 0 && !JaOlhou(t) && Buscar(t))
                            chegou(t);
                        Thread.Sleep(400);
                    }
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
                catch (InvalidOperationException)
                {
                }
            }); // janela fechada no meio: para
    }

    // Pedidos da biblioteca: o que apareceu por ultimo na tela vem primeiro, um por vez, numa linha so.
    static readonly List<KeyValuePair<string, Action>> fila = new List<KeyValuePair<string, Action>>();
    static bool andando;
    public static void Querer(string dir, string titulo, Action pronto, string id = null, bool fundo = false)
    {
        bool steam = Regex.IsMatch(id ?? "", @"^\d{1,10}$");
        if (Mapa.Teste != null || Pasta == null || !Ligada(dir) || !steam && JaOlhou(titulo))
            return;
        string chave = titulo + (fundo ? "|fundo" : "|capa");
        lock (fila)
        {
            fila.RemoveAll(x => x.Key == chave);
            fila.Add(new KeyValuePair<string, Action>(chave, () =>
            {
                if (!Ligada(dir)) return;
                if (Arquivo(titulo, fundo ? "fundo" : "capa") != null ||
                    (steam ? Completar(titulo, id, fundo ? Fundo : Capa) : Buscar(titulo)))
                    pronto();
            }));
            if (fila.Count > 40)
                fila.RemoveAt(0);
            if (andando)
                return;
            andando = true;
        }
        var l = new Thread(() =>
                           {
                               while (true)
                               {
                                   KeyValuePair<string, Action> x;
                                   lock (fila)
                                   {
                                       if (fila.Count == 0)
                                       {
                                           andando = false;
                                           return;
                                       }
                                       x = fila[fila.Count - 1];
                                       fila.RemoveAt(fila.Count - 1);
                                   }
                                   x.Value();
                               }
                           }) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
        l.Start();
    }

    public static List<string> Testar(Func<string, bool, string> ok, string pasta)
    {
        var r = new List<string>();
        Func<string[], List<KeyValuePair<string, string>>> l = ns =>
            ns.Select((n, i) => new KeyValuePair<string, string>((i + 1).ToString(), n)).ToList();
        r.Add(ok("arte: o nome igual vence",
                 Escolher("Hades", l(new[] { "Hades II", "Hades", "Hades Original Soundtrack" })) == "2"));
        r.Add(ok("arte: edicao do mesmo jogo serve",
                 Escolher("The Witcher 3 Wild Hunt", l(new[] { "The Witcher 3: Wild Hunt — Remastered" })) ==
                         "1" &&
                     Escolher("Skyrim Special Edition", l(new[] { "Skyrim" })) == "1"));
        r.Add(ok("arte: na duvida, nenhuma",
                 Escolher("Minecraft", l(new[] { "Minecraft Dungeons II", "Minecraft Legends" })) == "" &&
                     Escolher("Portal", l(new[] { "Portal 2", "Portal Soundtrack" })) == "" &&
                     Escolher("", l(new[] { "X" })) == ""));
        var b = LerBusca("{\"items\":[{\"type\":\"app\",\"name\":\"A\",\"id\":5},{\"type\":\"sub\"," +
                         "\"name\":\"B\",\"id\":6},{\"type\":\"app\",\"name\":\"C\",\"id\":\"../x\"}]}");
        r.Add(ok("arte: le a busca", b.Count == 1 && b[0].Key == "5" && LerBusca("<html>").Count == 0 &&
                                         LerBusca("").Count == 0));
        Func<string, string, string> js = (m, c) =>
            "{\"response\":{\"store_items\":[{\"assets\":{\"asset_url_format\":\"" + m +
            "\",\"library_capsule\":\"" + c + "\",\"library_hero\":\"abc/library_hero.jpg\"}}]}}";
        var a = LerArtes(js("steam/apps/5/${FILENAME}?t=1", "portrait.png"), "5");
        r.Add(ok("arte: monta o endereco",
                 a.Count == 2 &&
                     a["capa"] ==
                         "https://shared.steamstatic.com/store_item_assets/steam/apps/5/portrait.png?t=1"));
        r.Add(ok("arte: endereco estranho nao passa",
                 LerArtes(js("steam/apps/9/${FILENAME}", "a.jpg"), "5").Count == 0 &&
                     !LerArtes(js("steam/apps/5/${FILENAME}", "../../a.jpg"), "5").ContainsKey("capa") &&
                     LerArtes("{}", "5").Count == 0));
        r.Add(ok("arte: so aceita imagem dos servidores das lojas",
                 DaLoja("https://images.gog.com/a.webp?x=1") == "https://images.gog.com/a.jpg?x=1" &&
                     DaLoja("https://cdn1.epicgames.com/a.jpg") != null &&
                     DaLoja("http://cdn1.epicgames.com/a.jpg") == null &&
                     DaLoja("https://epicgames.com.mau.net/a.jpg") == null &&
                     DaLoja("file:///c:/a.jpg") == null && DaLoja(null) == null));
        var antes = Pasta;
        Pasta = pasta;
        try
        {
            var p = Lugar("Jogo: Um");
            Directory.CreateDirectory(p);
            File.WriteAllText(Path.Combine(p, "capa.jpg"), "x");
            r.Add(ok("arte: acha a guardada",
                     Arquivo("JOGO UM", "capa") != null && Arquivo("Jogo Dois", "capa") == null));
            File.WriteAllText(Path.Combine(p, "id.txt"), "");
            bool um = JaOlhou("Jogo Um");
            File.SetLastWriteTime(Path.Combine(p, "id.txt"), DateTime.Now.AddDays(-31));
            r.Add(ok("arte: quem nao tem e olhado de novo em 30 dias", um && !JaOlhou("Jogo Um")));
            const string nomeAlice = "Alice: Madness Returns";
            var alice = Lugar(nomeAlice);
            Directory.CreateDirectory(alice);
            File.WriteAllText(Path.Combine(alice, "id.txt"), "19680");
            File.WriteAllText(Path.Combine(alice, "capa.jpg"), "x");
            r.Add(ok("arte: capa do Alice não bloqueia fundo e logotipo", !JaOlhou(nomeAlice)));
            r.Add(ok("arte: completa só o que falta em qualquer jogo", Faltam("Jogo Um", null, null, "local") == Fundo &&
                Faltam("Jogo Dois", "local", "local", "local") == 0 && Faltam("Jogo Dois", null, "local", null) == (Capa | Logo) &&
                !Completar("Jogo Dois", "../42", Fundo)));
            PorLigada(pasta, false);
            bool des = !Ligada(pasta);
            PorLigada(pasta, true);
            r.Add(ok("arte: da para desligar", des && Ligada(pasta)));
            File.Delete(Opcao(pasta));
        }
        finally
        {
            Pasta = antes;
        }
        return r;
    }
}

partial class Inicio
{
    void BuscarCapas()
    {
        if (sobre != null)
            return;
        Artista.Faltando(dir, fichas,
                         t => Dispatcher.BeginInvoke((Action)(() => ChegouCapa(t))));
    }
    // Poe a capa no lugar sem remontar a fila: quem esta escolhendo nao perde o ponto.
    void ChegouCapa(string t)
    {
        for (int i = 0; i < fichas.Count && i < capas.Count; i++)
        {
            var f = fichas[i];
            if (f.G.Titulo != t)
                continue;
            f.Capa = f.Capa ?? Artista.Arquivo(t, "capa");
            f.Fundo = f.Fundo ?? Artista.Arquivo(t, "fundo");
            f.Logo = f.Logo ?? Artista.Arquivo(t, "logo");
            var g = capas[i].G;
            var n = NovaCapa(f);
            var l = n.G.Children.Cast<UIElement>().ToList();
            n.G.Children.Clear();
            g.Children.Clear();
            foreach (var x in l)
                g.Children.Add(x);
            if (f.Fav)
                g.Children.Add(Selo("Estrela", 32));
            if (!Calmo)
                Anima(g, OpacityProperty, i == sel ? 1 : 0.75, 400);
            if (i == sel && modo == "")
                Assentar(f, 0, false);
            if (pagina == f && modo == "jogo") MontarJogo();
        }
    }
}
