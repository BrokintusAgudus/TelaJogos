// Modo Platina: o caminho de cada jogo ate a ultima conquista, os jogos ja completos e os trofeus do proprio
// app. Tudo sai do que a Steam ja guardou neste PC para a conta usada por ultimo. So leitura.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using IOPath = System.IO.Path;

class Caminho
{
    public string Id, Nome, Loja = "Steam";
    public List<Feito> L = new List<Feito>();
    public int Feitas, Total;
    public Ficha F;
    public bool Completo
    {
        get {
            return Total > 1 && Feitas >= Total;
        }
    }
    public int Faltam
    {
        get {
            return Math.Max(0, Total - Feitas);
        }
    }
    public double Parte
    {
        get {
            return Total == 0 ? 0 : (double)Feitas / Total;
        }
    }
    public bool Inteiro
    {
        get {
            return L.Count >= Total;
        }
    } // a lista completa esta no PC
    public DateTime Ultima
    {
        get {
            return L.Where(x => x.Feita).Select(x => x.Quando).DefaultIfEmpty(DateTime.MinValue).Max();
        }
    }
    // As que mais gente tem primeiro; as secretas no fim.
    public List<Feito> AsQueFaltam()
    {
        return L.Where(x => !x.Feita).OrderBy(x => x.Oculta).ThenByDescending(x => x.Quantos).ToList();
    }
    public List<Feito> AsFeitas()
    {
        return L.Where(x => x.Feita).OrderByDescending(x => x.Quando).ToList();
    }
}

// Trofeu do app. Tipo: 0 bronze, 1 prata, 2 ouro, 3 platina.
class Premio
{
    public string Id, Nome, Des;
    public int Tipo, Tem, Meta;
    public bool Feito
    {
        get {
            return Tem >= Meta;
        }
    }
}

static class Platina
{
    static readonly Dictionary<string, KeyValuePair<DateTime, Dictionary<string, Feito>>> lidos =
        new Dictionary<string, KeyValuePair<DateTime, Dictionary<string, Feito>>>();
    static Dictionary<string, Feito> Esquema(string arq)
    {
        if (!File.Exists(arq))
            return null;
        var d = File.GetLastWriteTimeUtc(arq);
        lock (lidos)
        {
            KeyValuePair<DateTime, Dictionary<string, Feito>> v;
            if (lidos.TryGetValue(arq, out v) && v.Key == d)
                return v.Value;
        }
        var t = Trofeus.Todas(Contas.Bytes(arq));
        lock (lidos) lidos[arq] = new KeyValuePair<DateTime, Dictionary<string, Feito>>(d, t);
        return t;
    }
    static uint Num(Dictionary<string, object> d, string k)
    {
        object o;
        return d != null && d.TryGetValue(k, out o) && o is uint ? (uint)o : 0;
    }
    // Pasta da conta -> numero dela, que tambem esta no nome dos arquivos de progresso.
    public static string Conta(string pasta)
    {
        try
        {
            return pasta == null
                       ? null
                       : IOPath.GetFileName(IOPath.GetDirectoryName(IOPath.GetDirectoryName(pasta)));
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
    public static Caminho Um(string steam, string pasta, string id, Dictionary<string, int[]> resumo)
    {
        var c = new Caminho { Id = id };
        var st = IOPath.Combine(steam, @"appcache\stats");
        var conta = Conta(pasta);
        try
        {
            var t = Esquema(IOPath.Combine(st, "UserGameStatsSchema_" + id + ".bin"));
            var arq = IOPath.Combine(st, "UserGameStats_" + conta + "_" + id + ".bin");
            var feito = conta != null && File.Exists(arq) ? Contas.Binario(Contas.Bytes(arq)) : null;
            feito = Contas.Sub(feito, "cache") ?? feito;
            if (t != null)
                foreach (var x in t.Values)
                {
                    var g = Contas.Sub(feito, x.Grupo);
                    bool tem = g != null && (Num(g, "data") >> x.Bit & 1) == 1;
                    uint q = tem ? Num(Contas.Sub(g, "AchievementTimes"), x.Bit.ToString()) : 0;
                    c.L.Add(new Feito { Chave = x.Chave, Nome = x.Nome == "" ? x.Chave : x.Nome, Des = x.Des,
                                        Icone = x.Icone, Jogo = x.Jogo, Id = id, Oculta = x.Oculta,
                                        Feita = tem,
                                        Quando = q == 0 ? DateTime.MinValue
                                                        : new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                                                              .AddSeconds(q)
                                                              .ToLocalTime() });
                }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        // Quantos jogadores tem cada uma: so nas que a Steam mostrou na pagina do jogo.
        var porNome = c.L.GroupBy(x => x.Nome).ToDictionary(x => x.Key, x => x.First());
        foreach (var q in Conquista.Lista(pasta, id))
        {
            Feito f;
            if (!porNome.TryGetValue(q.Nome, out f))
            {
                if (c.L.Count > 0 && porNome.Count == c.L.Count)
                    continue;
                f = new Feito { Chave = q.Nome,  Nome = q.Nome, Des = q.Des,
                                Icone = q.Icone, Id = id,       Oculta = q.Oculta };
                c.L.Add(f);
            }
            if (q.Quantos > 0)
                f.Quantos = q.Quantos;
            if (q.Feita && !f.Feita)
            {
                f.Feita = true;
                f.Quando = q.Quando;
            }
        }
        int[] r;
        c.Feitas = c.L.Count(x => x.Feita);
        c.Total = c.L.Count;
        if (resumo != null && resumo.TryGetValue(id, out r))
        {
            c.Total = Math.Max(c.Total, r[1]);
            c.Feitas = Math.Min(c.Total, Math.Max(c.Feitas, r[0]));
        }
        return c;
    }
    // Steam e o que o GOG Galaxy reuniu das outras contas. O mesmo jogo nas duas aparece uma vez por loja,
    // porque as conquistas sao separadas.
    public static List<Caminho> Ler(string steam)
    {
        var p = Conquista.Pasta(steam);
        var l = Ler(steam, p,
                    x =>
                    {
                        uint n;
                        return uint.TryParse(x, out n) ? Contas.NomeDe(n) : "";
                    });
        l.AddRange(ConquistasGalaxy.Ler(Galaxy.Arq()));
        return l;
    }
    // Muda quando a Steam ou o Galaxy gravam algo: assim a tela acompanha sem ficar relendo tudo.
    public static string Marca(string steam)
    {
        long m = 0;
        Action<string> v = a =>
        {
            if (File.Exists(a))
                m = Math.Max(m, File.GetLastWriteTimeUtc(a).Ticks);
        };
        var p = Conquista.Pasta(steam);
        var c = Conta(p);
        try
        {
            var st = IOPath.Combine(steam, @"appcache\stats");
            if (c != null && Directory.Exists(st))
                foreach (var a in new DirectoryInfo(st).GetFiles("UserGameStats_" + c + "_*.bin"))
                    m = Math.Max(m, a.LastWriteTimeUtc.Ticks);
            if (p != null)
                v(IOPath.Combine(p, "achievement_progress.json"));
            v(Galaxy.Arq());
            v(Galaxy.Arq() + "-wal");
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return c + ":" + m;
    }
    public static List<Caminho> Ler(string steam, string pasta, Func<string, string> nome)
    {
        var r = new List<Caminho>();
        var conta = Conta(pasta);
        if (conta == null)
            return r;
        var resumo = Conquista.Progresso(pasta);
        var ids = new HashSet<string>(resumo.Keys);
        var st = IOPath.Combine(steam, @"appcache\stats");
        try
        {
            if (Directory.Exists(st))
                foreach (var a in Directory.GetFiles(st, "UserGameStats_" + conta + "_*.bin"))
                    ids.Add(Regex.Match(a, @"_(\d+)\.bin$").Groups[1].Value);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        foreach (var id in ids.Where(x => x != ""))
        {
            Caminho c;
            try
            {
                c = Um(steam, pasta, id, resumo);
            }
            catch (Exception)
            {
                continue;
            }
            if (c.Total < 2)
                continue;
            c.Nome = Regex.Replace(nome(id) ?? "", "[®™]", "").Trim();
            if (c.Nome == "")
                c.Nome = c.L.Select(x => x.Jogo).FirstOrDefault(x => !string.IsNullOrEmpty(x)) ?? "";
            if (c.Nome != "")
                r.Add(c);
        }
        return r;
    }
    public static readonly string[] FILTROS = { "Para platinar", "Platinados", "Por começar",
                                                "Troféus do app" };
    public static List<Caminho> Ver(List<Caminho> l, int filtro)
    {
        return filtro == 0   ? l.Where(x => x.Feitas > 0 && !x.Completo)
                                   .OrderByDescending(x => x.Parte)
                                   .ThenBy(x => x.Faltam)
                                   .ToList()
               : filtro == 1 ? l.Where(x => x.Completo).OrderByDescending(x => x.Ultima).ToList()
               : filtro == 2 ? l.Where(x => x.Feitas == 0).OrderBy(x => x.Total).ToList()
                             : new List<Caminho>();
    }

    // ---- Trofeus do app: contas sobre as conquistas de verdade da pessoa.
    public static List<Premio> Premios(List<Caminho> l)
    {
        var r = new List<Premio>();
        var feitas = l.SelectMany(x => x.L).Where(x => x.Feita).ToList();
        int todas = l.Sum(x => x.Feitas), plat = l.Count(x => x.Completo);
        var com = feitas.Where(x => x.Quando.Year > 2000).ToList();
        int dia = com.GroupBy(x => x.Quando.Date).Select(x => x.Count()).DefaultIfEmpty(0).Max();
        int jogos = l.Count(x => x.Feitas > 0);
        Action<string, int, string, string, int, int> p = (id, tipo, nome, des, tem, meta) =>
            r.Add(new Premio { Id = id, Tipo = tipo, Nome = nome, Des = des, Tem = Math.Min(tem, meta),
                               Meta = meta });
        p("primeira", 0, "O começo de tudo", "Ganhe a primeira conquista", todas, 1);
        p("c50", 0, "Pegando gosto", "Ganhe 50 conquistas", todas, 50);
        p("jogos5", 0, "De tudo um pouco", "Ganhe conquistas em 5 jogos", jogos, 5);
        p("metade", 0, "Meio caminho", "Passe da metade em um jogo", l.Any(x => x.Parte >= 0.5) ? 1 : 0, 1);
        p("noite", 0, "Só mais uma partida", "Ganhe uma conquista entre 3 e 5 da manhã",
          com.Any(x => x.Quando.Hour >= 3 && x.Quando.Hour < 5) ? 1 : 0, 1);
        p("c250", 1, "Colecionador", "Ganhe 250 conquistas", todas, 250);
        p("dia10", 1, "Dia inspirado", "Ganhe 10 conquistas no mesmo dia", dia, 10);
        p("rara", 1, "Poucos conseguem", "Ganhe uma que menos de 10% dos jogadores têm",
          feitas.Count(x => x.Rara), 1);
        p("quase", 1, "Falta pouco", "Chegue a 90% em um jogo", l.Any(x => x.Parte >= 0.9) ? 1 : 0, 1);
        p("jogos20", 1, "Explorador", "Ganhe conquistas em 20 jogos", jogos, 20);
        p("plat1", 2, "Primeira platina", "Complete todas as conquistas de um jogo", plat, 1);
        p("c1000", 2, "Mil histórias", "Ganhe 1000 conquistas", todas, 1000);
        p("plat5", 2, "Estante cheia", "Platine 5 jogos", plat, 5);
        p("rara10", 2, "Raridade", "Ganhe 10 que menos de 10% dos jogadores têm", feitas.Count(x => x.Rara),
          10);
        p("tudo", 3, "Platina do TelaJogos", "Ganhe todos os outros troféus do app", r.Count(x => x.Feito),
          r.Count);
        return r;
    }
    // Os que acabaram de sair. Na primeira vez so guarda, para nao chover aviso do que ja era da pessoa.
    public static List<Premio> Novos(string dir, List<Premio> l)
    {
        var a = IOPath.Combine(IOPath.Combine(dir, "conquistas"), "trofeus_app.txt");
        try
        {
            bool havia = File.Exists(a);
            var ja = new HashSet<string>(havia ? File.ReadAllLines(a) : new string[0]);
            var n = l.Where(x => x.Feito && !ja.Contains(x.Id)).ToList();
            if (n.Count > 0 || !havia)
            {
                Directory.CreateDirectory(IOPath.GetDirectoryName(a));
                File.WriteAllLines(a, ja.Concat(n.Select(x => x.Id)).ToArray());
            }
            return havia ? n : new List<Premio>();
        }
        catch (IOException)
        {
            return new List<Premio>();
        }
        catch (UnauthorizedAccessException)
        {
            return new List<Premio>();
        }
    }
    // So para as fotos e os testes.
    static readonly string[] NOMES = { "Sem pressa",         "Mãos leves",
                                       "Caminho mais longo", "Ninguém fica para trás",
                                       "Olhos de águia",     "Colecionador de histórias",
                                       "Até a última gota",  "Bem na hora" },
                             DICAS = { "Termine um capítulo sem correr",
                                       "Complete uma missão sem ser visto",
                                       "Visite todas as regiões do mapa",
                                       "Salve todos os aliados em uma partida",
                                       "Acerte 50 tiros de longe",
                                       "Ache todas as páginas do diário",
                                       "Vença uma luta com a vida no fim",
                                       "Termine uma corrida no último segundo" };
    public static List<Caminho> Exemplo()
    {
        var r = new List<Caminho>();
        int[][] n = { new[] { 45, 54 }, new[] { 20, 20 }, new[] { 30, 57 }, new[] { 0, 43 }, new[] { 12, 12 },
                      new[] { 28, 38 }, new[] { 41, 57 }, new[] { 18, 27 }, new[] { 9, 41 } };
        for (int i = 0; i < n.Length; i++)
        {
            var c = new Caminho { Id = "", Nome = "Jogo de exemplo " + (i + 1), Feitas = n[i][0],
                                  Total = n[i][1] };
            for (int k = 0; k < c.Total; k++)
                c.L.Add(new Feito { Chave = "c" + k, Nome = NOMES[k % 8], Des = DICAS[k % 8],
                                    Feita = k < c.Feitas, Oculta = k == c.Total - 1,
                                    Quantos = k % 3 == 0 ? -1 : 90 - k,
                                    Quando = k < c.Feitas ? new DateTime(2026, 12, 20, 18, 0, 0).AddDays(-k)
                                                          : DateTime.MinValue });
            r.Add(c);
        }
        return r;
    }

    public static IEnumerable<string> Testar(string pasta, string steam77)
    {
        Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var st = IOPath.Combine(steam77, @"appcache\stats");
        var conta = IOPath.Combine(steam77, @"userdata\5\config\librarycache");
        Directory.CreateDirectory(conta);
        File.WriteAllText(IOPath.Combine(conta, "achievement_progress.json"), "[]");
        Action<uint> grava = v =>
            File.WriteAllBytes(IOPath.Combine(st, "UserGameStats_5_77.bin"),
                               Trofeus.Kv(w =>
                                          {
                                              Trofeus.No(w, 0, "cache");
                                              Trofeus.No(w, 0, "1");
                                              Trofeus.No(w, 2, "data");
                                              w.Write(v);
                                              Trofeus.No(w, 0, "AchievementTimes");
                                              for (int i = 0; i < 3; i++)
                                                  if ((v >> i & 1) == 1)
                                                  {
                                                      Trofeus.No(w, 2, i.ToString());
                                                      w.Write((uint)(1700000000 + i * 60));
                                                  }
                                              Trofeus.Fim(w, 4);
                                          }));
        grava(5);
        var l = Ler(steam77, conta, x => "Jogo™ " + x);
        yield return ok("platina: le cada conquista do arquivo da Steam",
                        l.Count == 1 && l[0].Nome == "Jogo 77" && l[0].Total == 3 && l[0].Feitas == 2 &&
                            l[0].AsQueFaltam().Single().Chave == "ACH1" &&
                            l[0].AsFeitas()[0].Chave == "ACH2" && l[0].Inteiro && !l[0].Completo);
        grava(7);
        var c = Ler(steam77, conta, x => "");
        yield return ok("platina: com todas, o jogo esta platinado e com data",
                        c.Count == 1 && c[0].Nome == "Jogo" && c[0].Completo && c[0].Ultima.Year == 2023 &&
                            Ver(c, 1).Count == 1 && Ver(c, 0).Count == 0);
        yield return ok("platina: sem a conta ou sem o arquivo nao quebra",
                        Ler(steam77, null, x => x).Count == 0 && Um(steam77, conta, "999", null).Total == 0);
        var e = Exemplo();
        yield return ok("platina: filtros e o mais perto primeiro",
                        Ver(e, 0).Select(x => x.Feitas).SequenceEqual(new[] { 45, 28, 41, 18, 30, 9 }) &&
                            Ver(e, 1).Count == 2 && Ver(e, 2).Single().Feitas == 0 &&
                            e[0].AsQueFaltam().Last().Oculta);
        var p = Premios(e);
        yield return ok("trofeus do app: contam o que a pessoa fez",
                        p.First(x => x.Id == "primeira").Feito && p.First(x => x.Id == "plat1").Feito &&
                            p.First(x => x.Id == "plat5").Tem == 2 && !p.Last().Feito &&
                            p.Select(x => x.Id).Distinct().Count() == p.Count &&
                            Premios(new List<Caminho>()).All(x => !x.Feito));
        var d = IOPath.Combine(pasta, "trofeus_app");
        try
        {
            Directory.Delete(d, true);
        }
        catch (IOException)
        {
        }
        var a = Novos(d, Premios(new List<Caminho>()));
        var b2 = Novos(d, p);
        yield return ok("trofeus do app: avisa uma vez so, e na primeira vez fica quieto",
                        a.Count == 0 && b2.Count > 0 && Novos(d, p).Count == 0);
    }
}

partial class Inicio
{
    // ---- Bronze, prata, ouro e platina. O desenho fica em Torres.cs.
    static readonly Color[][] METAIS = { new[] { Color.FromRgb(232, 170, 122), Color.FromRgb(146, 86, 50) },
                                         new[] { Color.FromRgb(247, 233, 215), Color.FromRgb(128, 136, 150) },
                                         new[] { Color.FromRgb(255, 224, 138), Color.FromRgb(196, 138, 38) },
                                         new[] { Color.FromRgb(240, 250, 255),
                                                 Color.FromRgb(104, 164, 214) } };
    static Color Metal(int t)
    {
        return Mescla(METAIS[t][0], METAIS[t][1], 0.25);
    }
    // Quanto mais rara, melhor a medalha. Sem o numero de jogadores, nenhuma.
    static int Raridade(Feito f)
    {
        return f.Quantos <= 0 ? -1 : f.Quantos < 10 ? 2 : f.Quantos < 35 ? 1 : 0;
    }

    static void DaquiAPouco(double s, Action a)
    {
        var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(s) };
        t.Tick += (x, y) =>
        {
            t.Stop();
            a();
        };
        t.Start();
    }

    // ---- Aba Trofeus
    const int PCOL = 3, PPAG = 12;
    List<Caminho> caminhos;
    List<Caminho> naTela = new List<Caminho>();
    List<Premio> premios = new List<Premio>();
    int tFiltro, tSel;
    bool lendoPlat;
    DateTime leuPlat;
    class CartaoT
    {
        public SolidColorBrush Chapa, Borda;
        public Border B;
    }
    readonly List<CartaoT> placas = new List<CartaoT>();
    int Itens
    {
        get {
            return tFiltro == 3 ? premios.Count : naTela.Count;
        }
    }

    void VerTrofeus()
    {
        Toque.Tocar("aba");
        int antes = Onde;
        LerPlatina();
        if (antes > 0 && antes < 4)
            Largar(-60, 0);
        modo = "trofeus";
        opcoes.Clear();
        VigiarPlat();
        ArrumarTrofeus();
        if (antes != 4)
            Chegar(4, antes);
        Surgir(telaApps, 380);
        Anima(frente, OpacityProperty, 0, 220);
    }
    // Fora da linha da tela. Depois de uma partida o arquivo muda, entao le de novo quando a tela abre.
    void LerPlatina(Action pronto = null)
    {
        if (Mapa.Teste != null)
        {
            if (caminhos == null)
            {
                caminhos = Platina.Exemplo();
                for (int i = 0; i < Math.Min(caminhos.Count, fichas.Count); i++)
                {
                    caminhos[i].F = fichas[i];
                    caminhos[i].Nome = fichas[i].G.Titulo;
                }
                premios = Platina.Premios(caminhos);
            }
            if (pronto != null)
                pronto();
            return;
        }
        if (caminhos != null && (DateTime.Now - leuPlat).TotalSeconds < 2)
        {
            if (pronto != null)
                pronto();
            return;
        }
        if (lendoPlat)
            return;
        lendoPlat = true;
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                List<Caminho> l;
                string mk = null;
                try
                {
                    mk = Platina.Marca(Programa.PastaSteam());
                    l = Platina.Ler(Programa.PastaSteam());
                }
                catch (Exception)
                {
                    l = new List<Caminho>();
                }
                var p = Platina.Premios(l);
                var novos = l.Count == 0 ? new List<Premio>() : Platina.Novos(dir, p);
                Dispatcher.BeginInvoke(
                    (Action)(() =>
                             {
                                 lendoPlat = false;
                                 leuPlat = DateTime.Now;
                                 marcaPlat = mk;
                                 bool mudou = caminhos == null || caminhos.Count != l.Count ||
                                              caminhos.Sum(x => x.Feitas) != l.Sum(x => x.Feitas);
                                 caminhos = l;
                                 premios = p;
                                 foreach (var c in caminhos)
                                     c.F = todas.FirstOrDefault(f => f.App == null &&
                                                                     (c.Loja == "Steam"
                                                                          ? f.Id == c.Id
                                                                          : Lojas.Igual(f.G.Titulo, c.Nome)));
                                 if (modo == "trofeus" && mudou)
                                     ArrumarTrofeus();
                                 if (modo == "caminho" && cam != null)
                                 {
                                     var nv = l.FirstOrDefault(x => x.Id == cam.Id);
                                     if (nv != null && (nv.Feitas != cam.Feitas || nv.Total != cam.Total))
                                     {
                                         nv.F = cam.F;
                                         nv.Nome = cam.Nome;
                                         cam = nv;
                                         camNova = true;
                                         MontarCaminho();
                                     }
                                 }
                                 if (pronto != null)
                                     pronto();
                                 if (Trofeus.Ligado(dir))
                                     foreach (var n in novos.OrderBy(x => x.Tipo)
                                                  .Skip(Math.Max(0, novos.Count - 3)))
                                         new AvisoConquista(
                                             new Feito { Chave = "app", Cabeca = "Troféu do TelaJogos",
                                                         Nome = n.Nome, Des = n.Des, Tipo = n.Tipo },
                                             null, 26, true, LugarAviso.Ler(dir))
                                             .Mostrar();
                             }));
            });
    }
    // Com a tela aberta, acompanha a conta: ganhou, por este PC ou por outro, a torre acende sozinha. So olha
    // a data dos arquivos.
    string marcaPlat;
    System.Windows.Threading.DispatcherTimer vigiaPlat;
    bool olhandoPlat;
    void VigiarPlat()
    {
        if (Mapa.Teste != null || vigiaPlat != null && vigiaPlat.IsEnabled)
            return;
        if (vigiaPlat == null)
        {
            vigiaPlat = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            vigiaPlat.Tick += (s, e) =>
            {
                if (modo != "trofeus" && modo != "caminho")
                {
                    vigiaPlat.Stop();
                    return;
                }
                if (olhandoPlat || lendoPlat)
                    return;
                olhandoPlat = true;
                ThreadPool.QueueUserWorkItem(
                    _ =>
                    {
                        string m;
                        try
                        {
                            m = Platina.Marca(Programa.PastaSteam());
                        }
                        catch (Exception)
                        {
                            m = null;
                        }
                        Dispatcher.BeginInvoke((Action)(() =>
                                                        {
                                                            olhandoPlat = false;
                                                            if (m != null && m != marcaPlat)
                                                                LerPlatina();
                                                        }));
                    });
            };
        }
        vigiaPlat.Start();
    }
    void ArrumarTrofeus()
    {
        naTela = caminhos == null ? new List<Caminho>() : Platina.Ver(caminhos, tFiltro);
        tSel = Math.Max(0, Math.Min(tSel, Itens - 1));
        MontarTrofeus();
    }
    Canvas LimparTela(int aba)
    {
        ++montagem;
        telaApps.Children.Clear();
        blocos.Clear();
        placas.Clear();
        quadros.Clear();
        inteira = null;
        telaApps.Children.Add(FundoLargo());
        PorClima();
        if (aba >= 0)
            Abas(telaApps, aba);
        var hr = Texto(27, FontWeights.SemiBold);
        hr.Text = DateTime.Now.ToString("HH:mm");
        hr.Width = 200;
        hr.TextAlignment = TextAlignment.Right;
        Por(hr, 1920 - X0 - 200, 68);
        telaApps.Children.Add(hr);
        horaApps = hr;
        return telaApps;
    }
    StackPanel Pilulas(string[] nomes, int qual, Action<int> ir)
    {
        var fi = Lado();
        for (int i = 0; i < nomes.Length; i++)
        {
            int k = i;
            bool s = i == qual;
            var t = Texto(nomes[i], 19, FontWeights.SemiBold, s ? CHAO : Calor.CREME);
            t.VerticalAlignment = VerticalAlignment.Center;
            var b = new Border { Height = 42,
                                 CornerRadius = new CornerRadius(21),
                                 Padding = new Thickness(20, 0, 20, 2),
                                 Margin = new Thickness(0, 0, 10, 0),
                                 Background = s ? Calor.Aceso : Branco(0.08),
                                 Child = t };
            b.MouseLeftButtonUp += (o, e) =>
            {
                e.Handled = true;
                ir(k);
            };
            fi.Children.Add(b);
        }
        return fi;
    }
    // L1 e R1 trocam as abas de cima; L2 e R2, a fileira logo abaixo. Igual em todas as telas.
    StackPanel ComGatilhos(UIElement fila)
    {
        var p = Lado();
        var a = Lateral(Tecla.L2);
        var b = Lateral(Tecla.R2);
        a.VerticalAlignment = b.VerticalAlignment = VerticalAlignment.Center;
        a.Margin = new Thickness(0, 0, 14, 0);
        b.Margin = new Thickness(4, 0, 0, 0);
        p.Children.Add(a);
        p.Children.Add(fila);
        p.Children.Add(b);
        return p;
    }
    static Grid BarraDe(double w, double h, double parte, Brush cheia)
    {
        var g = Barra(w, h, parte);
        ((Rectangle)g.Children[0]).Fill = Branco(0.14);
        ((Rectangle)g.Children[1]).Fill = cheia;
        return g;
    }
    CartaoT NovaPlaca(double x, double y, double w, double h, UIElement dentro, Action f)
    {
        var p = new CartaoT { Chapa = new SolidColorBrush(Color.FromArgb(16, 255, 243, 226)),
                              Borda = new SolidColorBrush(Color.FromArgb(0, 255, 243, 226)) };
        p.B = new Border { Width = w,
                           Height = h,
                           CornerRadius = new CornerRadius(16),
                           BorderThickness = new Thickness(2),
                           Background = p.Chapa,
                           BorderBrush = p.Borda,
                           Child = dentro };
        int k = placas.Count;
        p.B.MouseLeftButtonUp += (s, e) =>
        {
            e.Handled = true;
            f();
        };
        Por(p.B, x, y);
        telaApps.Children.Add(p.B);
        placas.Add(p);
        return p;
    }
    void MarcarPlacas(int qual)
    {
        for (int i = 0; i < placas.Count; i++)
        {
            bool s = i == qual;
            Cobrir(placas[i].Chapa, Color.FromArgb((byte)(s ? 40 : 16), 255, 243, 226));
            Cobrir(placas[i].Borda, Color.FromArgb((byte)(s ? 255 : 0), 255, 201, 138));
        }
    }
    void NoVazio(string a, string b)
    {
        var p = new StackPanel { Width = 1920 };
        var ic = Taca(3, 96, false);
        ic.HorizontalAlignment = HorizontalAlignment.Center;
        p.Children.Add(ic);
        var t = Texto(a, 38, FontWeights.SemiBold, Calor.CREME);
        t.HorizontalAlignment = HorizontalAlignment.Center;
        t.Margin = new Thickness(0, 24, 0, 8);
        p.Children.Add(t);
        if (b != null)
        {
            var u = Texto(b, 23, FontWeights.Normal, CLARO);
            u.HorizontalAlignment = HorizontalAlignment.Center;
            p.Children.Add(u);
        }
        Por(p, 0, 390);
        telaApps.Children.Add(p);
    }

    void MontarTrofeus()
    {
        LimparTela(4);
        var fi = Pilulas(Platina.FILTROS, tFiltro, FiltrarTrofeus);
        var fg = ComGatilhos(fi);
        Por(fg, X0, 138);
        telaApps.Children.Add(fg);
        int pag = tSel / PPAG, pags = Math.Max(1, (Itens + PPAG - 1) / PPAG);
        if (caminhos != null && caminhos.Count > 0)
        {
            int pl = caminhos.Count(x => x.Completo), to = caminhos.Sum(x => x.Feitas);
            var r = Lado();
            var tp = Taca(3, 30, pl > 0);
            tp.Margin = new Thickness(0, 0, 10, 0);
            r.Children.Add(tp);
            r.Children.Add(
                Texto(pl == 1 ? "1 platina" : pl + " platinas", 21, FontWeights.SemiBold, Calor.CREME));
            var c = Texto(to == 1 ? "1 conquista" : to + " conquistas", 21, FontWeights.Normal, CLARO);
            c.Margin = new Thickness(24, 0, 0, 0);
            r.Children.Add(c);
            foreach (var t in r.Children.OfType<TextBlock>())
                t.VerticalAlignment = VerticalAlignment.Center;
            r.Measure(new Size(900, 42));
            r.Height = 42;
            Por(r, 1920 - X0 - r.DesiredSize.Width, 138);
            telaApps.Children.Add(r);
        }
        if (caminhos == null)
            NoVazio("Lendo as suas conquistas", null);
        else if (Itens == 0)
        {
            if (caminhos.Count == 0)
                NoVazio("Nenhuma conquista por aqui",
                        "Aparecem as dos jogos da Steam, depois que você abre um deles neste PC.");
            else
                NoVazio(tFiltro == 1   ? "Nenhuma platina ainda"
                        : tFiltro == 2 ? "Você já começou todos"
                                       : "Nenhum jogo começado",
                        tFiltro == 1 ? "Veja em Para platinar qual jogo está mais perto." : null);
        }
        if (tFiltro != 3 && Itens > 0)
            MontarCidade();
        const double VAOP = 20, H = 166;
        double w = (1920 - 2 * X0 - VAOP * (PCOL - 1)) / PCOL;
        for (int i = tFiltro == 3 ? pag * PPAG : Itens; i < Math.Min(Itens, pag * PPAG + PPAG); i++)
        {
            int k = i, q = i % PPAG;
            double x = X0 + q % PCOL * (w + VAOP), y = 206 + q / PCOL * (H + VAOP);
            NovaPlaca(x, y, w, H, DoPremio(premios[i], w - 4, H - 4),
                      () =>
                      {
                          tSel = k;
                          MarcarPlacas(k % PPAG);
                          AbrirTrofeu();
                      });
        }
        if (pags > 1 && tFiltro == 3)
        {
            var n = Texto((pag + 1) + " de " + pags, 20, FontWeights.Normal, CLARO);
            Por(n, X0, 1002);
            telaApps.Children.Add(n);
        }
        var g = new Grid { Width = 1920 - 2 * X0 };
        var d = Lado();
        d.HorizontalAlignment = HorizontalAlignment.Right;
        if (tFiltro != 3 && Itens > 0)
            Dica(d, Tecla.Ok, tFiltro == 1 ? "Ver as conquistas" : "Ver o que falta");
        Dica(d, Tecla.Voltar, "Jogos", true);
        g.Children.Add(d);
        Por(g, X0, 996);
        telaApps.Children.Add(g);
        Segurar();
        MarcarTrofeus();
    }
    static string CapaPlat(Caminho c)
    {
        return c.F != null && c.F.Capa != null ? c.F.Capa
               : c.Id == "" || c.Loja != "Steam"
                   ? null
                   : Ficha.CapaDe(new Jogo("", "") { Titulo = c.Nome, Abrir = "steam://rungameid/" + c.Id });
    }
    UIElement DoPremio(Premio x, double w, double h)
    {
        var g = new Grid { Width = w, Height = h };
        var t = Taca(x.Tipo, 84, x.Feito);
        t.HorizontalAlignment = HorizontalAlignment.Left;
        t.Margin = new Thickness(26, 0, 0, 0);
        g.Children.Add(t);
        double wt = w - 136 - 26;
        var p = new StackPanel { Margin = new Thickness(136, 0, 26, 2),
                                 VerticalAlignment = VerticalAlignment.Center };
        var n = Texto(x.Nome, 24, FontWeights.SemiBold, Calor.CREME);
        n.TextTrimming = TextTrimming.CharacterEllipsis;
        n.Opacity = x.Feito ? 1 : 0.8;
        p.Children.Add(n);
        var d = Texto(x.Des, 19, FontWeights.Normal, CLARO);
        d.TextWrapping = TextWrapping.Wrap;
        d.MaxHeight = 54;
        d.Margin = new Thickness(0, 2, 0, 0);
        p.Children.Add(d);
        if (!x.Feito && x.Meta > 1)
        {
            var b = Lado();
            b.Margin = new Thickness(0, 10, 0, 0);
            var ba = BarraDe(wt - 130, 5, (double)x.Tem / x.Meta, Calor.Creme);
            ba.VerticalAlignment = VerticalAlignment.Center;
            b.Children.Add(ba);
            var q = Texto(x.Tem + " de " + x.Meta, 18, FontWeights.Normal, CLARO);
            q.Width = 130;
            q.TextAlignment = TextAlignment.Right;
            b.Children.Add(q);
            p.Children.Add(b);
        }
        g.Children.Add(p);
        return g;
    }
    void MarcarTrofeus()
    {
        if (tFiltro == 3)
            MarcarPlacas(tSel % PPAG);
        if (tFiltro == 3 || Itens == 0)
            Clima(null);
    }
    void FiltrarTrofeus(int k)
    {
        int n = Platina.FILTROS.Length;
        tFiltro = (k + n) % n;
        tSel = 0;
        Toque.Tocar("trocar");
        Largar(0, 0);
        ArrumarTrofeus();
    }
    static int PassoEm(int i, Tecla t, int total, int col)
    {
        int n = i + (t == Tecla.Esq     ? -1
                     : t == Tecla.Dir   ? 1
                     : t == Tecla.Cima  ? -col
                     : t == Tecla.Baixo ? col
                                        : 0);
        if (t == Tecla.Baixo && n >= total && i / col < (total - 1) / col)
            n = total - 1;
        return n < 0 || n >= total ? i : n;
    }
    void NosTrofeus(Tecla t)
    {
        if (modo == "caminho")
        {
            NoCaminho(t);
            return;
        }
        if (t == Tecla.Voltar)
        {
            Toque.Tocar("voltar");
            SairApps();
            return;
        }
        if (t == Tecla.L1 || t == Tecla.R1)
        {
            Aba(t == Tecla.L1 ? 3 : 0);
            return;
        }
        if (t == Tecla.Quadrado || t == Tecla.R2 || t == Tecla.L2)
        {
            FiltrarTrofeus(tFiltro + (t == Tecla.L2 ? -1 : 1));
            return;
        }
        if (Itens == 0)
            return;
        if (t == Tecla.Ok)
        {
            AbrirTrofeu();
            return;
        }
        if (tFiltro != 3)
        {
            int m = Math.Max(0, Math.Min(Itens - 1, tSel + (t == Tecla.Esq     ? -1
                                                            : t == Tecla.Dir   ? 1
                                                            : t == Tecla.Cima  ? -5
                                                            : t == Tecla.Baixo ? 5
                                                                               : 0)));
            if (m == tSel)
                return;
            Toque.Tocar("mover");
            tSel = m;
            AndarCidade(460);
            return;
        }
        int n = PassoEm(tSel, t, Itens, PCOL);
        if (n == tSel)
            return;
        Toque.Tocar("mover");
        int vira = n / PPAG - tSel / PPAG;
        tSel = n;
        if (vira != 0)
        {
            Largar(0, vira > 0 ? -70 : 70);
            MontarTrofeus();
            Virar(vira);
        }
        else
            MarcarTrofeus();
    }
    void AbrirTrofeu()
    {
        if (tFiltro == 3 || tSel >= naTela.Count)
        {
            Toque.Tocar("limite");
            return;
        }
        VerCaminho(naTela[tSel], false);
    }

    // ---- Um jogo: o que falta e o que ja foi, uma por uma.
    const int CPAG = 7;
    Caminho cam;
    bool camCasa, camFeitas, daCam;
    int cSel;
    List<Feito> cLista = new List<Feito>();
    readonly HashSet<string> reveladas = new HashSet<string>();
    void VerCaminho(Caminho c, bool daInicial)
    {
        Deixar();
        Toque.Tocar("abrir");
        cam = c;
        camCasa = daInicial;
        camFeitas = c.Completo;
        cSel = 0;
        reveladas.Clear();
        camNova = true;
        modo = "caminho";
        VigiarPlat();
        opcoes.Clear();
        Largar(0, 0);
        if (daInicial)
            telaApps.RenderTransform = Transform.Identity;
        MontarCaminho();
        if (daInicial)
        {
            Surgir(telaApps, 380);
            Anima(frente, OpacityProperty, 0, 220);
        }
    }
    void MontarCaminho()
    {
        var c = cam;
        cLista = camFeitas ? c.AsFeitas() : c.AsQueFaltam();
        cSel = Math.Max(0, Math.Min(cSel, cLista.Count - 1));
        LimparTela(-1);
        int vez = montagem;
        var arte = new Image { Opacity = 0 };
        telaApps.Children.Insert(2, arte);
        telaApps.Children.Insert(3, Sombra(new Point(0, 0), new Point(1, 0), new[] { 0, 0.32, 0.6 },
                                           new byte[] { 150, 205, 238 }));
        Clima(null);
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                var a = c.F != null && c.F.Fundo != null ? c.F.Fundo
                        : c.Loja != "Steam"              ? null
                                                         : Ficha.FundoDe(c.Id);
                var b = a == null ? null : Abre(a, Pontos(a, 1920, 1920));
                if (b != null)
                    Dispatcher.BeginInvoke((Action)(() =>
                                                    {
                                                        if (vez != montagem)
                                                            return;
                                                        arte.Source = b;
                                                        Encaixar(arte);
                                                        Anima(arte, OpacityProperty, 0.75, 300);
                                                    }));
            });
        const double WL = 500, PE = 942;
        var e = new StackPanel { Width = WL };
        var n = Texto(42, FontWeights.SemiBold);
        n.Text = c.Nome;
        n.TextWrapping = TextWrapping.Wrap;
        n.MaxHeight = 114;
        n.TextTrimming = TextTrimming.CharacterEllipsis;
        e.Children.Add(n);
        var fr = Texto(c.Completo      ? "Jogo platinado"
                       : c.Faltam == 1 ? "Falta 1 para platinar"
                                       : "Faltam " + c.Faltam + " para platinar",
                       27, FontWeights.SemiBold, c.Completo ? Metal(3) : Calor.CREME);
        fr.Margin = new Thickness(0, 10, 0, 0);
        e.Children.Add(fr);
        var sub = Texto(c.Completo && c.Ultima.Year > 2000
                            ? "Todas as " + c.Total + " conquistas, " + Foto.Faz(c.Ultima, DateTime.Now)
                            : c.Feitas + " de " + c.Total + " conquistas",
                        21, FontWeights.Normal, CLARO);
        sub.Margin = new Thickness(0, 2, 0, 0);
        e.Children.Add(sub);
        if (!c.Inteiro)
        {
            var a = Texto(
                c.Loja == "Steam"
                    ? "A Steam só guardou uma parte da lista neste PC. Abra o jogo uma vez para ver todas."
                    : "O GOG Galaxy só guardou os números deste jogo, sem a lista.",
                19, FontWeights.Normal, CLARO);
            a.TextWrapping = TextWrapping.Wrap;
            a.Margin = new Thickness(0, 14, 0, 0);
            e.Children.Add(a);
        }
        Por(e, X0, 138);
        e.Measure(new Size(WL, 900));
        telaApps.Children.Add(e);
        double alt = Math.Min(520, PE - 138 - e.DesiredSize.Height - 74);
        var tn = CorDoCaminho(c);
        torreCam = new Edificio(c.Total, c.Feitas, tn.A, 136, alt, 0, true, 380,
                                tn.B) { Farol = c.Completo ? 0.8 : 0 };
        telaApps.Children.Insert(4, Penumbra(0.16));
        Por(torreCam, X0 + 90, PE - torreCam.Height);
        var chao = new Rectangle { Width = 420, Height = 1.5,
                                   Fill = Sombreado(Color.FromArgb(0, 255, 243, 226),
                                                    Color.FromArgb(80, 255, 243, 226),
                                                    Color.FromArgb(0, 255, 243, 226)) };
        Por(chao, X0 - 60, PE);
        telaApps.Children.Add(chao);
        telaApps.Children.Add(torreCam);
        if (camNova)
        {
            camNova = false;
            Entra(torreCam, Edificio.LuzP, 0, 1, 120, 1100);
            if (c.Completo)
                Entra(torreCam, Edificio.FarolP, 0, 1, 900, 800);
        }
        ligacao = new Polyline { Stroke = Branco(0.55), StrokeThickness = 1.5,
                                 StrokeLineJoin = PenLineJoin.Round, IsHitTestVisible = false };
        telaApps.Children.Add(ligacao);
        const double XL = 660, HL = 102, VL = 10;
        double w = 1920 - X0 - XL;
        var fi = Pilulas(new[] { "Faltam", "Já ganhas" }, camFeitas ? 1 : 0, k => TrocarCaminho(k == 1));
        var fg = ComGatilhos(fi);
        Por(fg, XL, 138);
        telaApps.Children.Add(fg);
        int pag = cSel / CPAG, pags = Math.Max(1, (cLista.Count + CPAG - 1) / CPAG);
        if (pags > 1)
        {
            var q = Texto((pag + 1) + " de " + pags, 20, FontWeights.Normal, CLARO);
            q.Width = 200;
            q.TextAlignment = TextAlignment.Right;
            Por(q, 1920 - X0 - 200, 146);
            telaApps.Children.Add(q);
        }
        if (cLista.Count == 0)
        {
            var v = Texto(camFeitas    ? "Nenhuma ainda. A primeira está perto."
                          : c.Completo ? "Não falta nenhuma. Parabéns!"
                                       : "A lista aparece depois que você abrir o jogo.",
                          26, FontWeights.SemiBold, Calor.CREME);
            v.Opacity = 0.8;
            Por(v, XL, 236);
            telaApps.Children.Add(v);
        }
        var ims = new List<KeyValuePair<Feito, ImageBrush>>();
        for (int i = pag * CPAG; i < Math.Min(cLista.Count, pag * CPAG + CPAG); i++)
        {
            int k = i;
            ImageBrush br;
            NovaPlaca(XL, 206 + i % CPAG * (HL + VL), w, HL, DaConquista(cLista[i], w - 4, out br),
                      () =>
                      {
                          cSel = k;
                          MarcarLinha();
                          UsarConquista();
                      });
            if (br != null)
                ims.Add(new KeyValuePair<Feito, ImageBrush>(cLista[i], br));
        }
        if (Mapa.Teste == null)
            ThreadPool.QueueUserWorkItem(
                _ =>
                {
                    foreach (var x in ims)
                    {
                        if (vez != montagem)
                            return;
                        var b = c.Loja != "Steam" ? null : Trofeus.Imagem(dir, c.Id, x.Key.Icone);
                        if (b == null)
                            continue;
                        var z = x.Value;
                        Dispatcher.BeginInvoke((Action)(() =>
                                                        {
                                                            if (vez == montagem)
                                                                z.ImageSource = b;
                                                        }));
                    }
                });
        var g = new Grid { Width = 1920 - 2 * X0 };
        var d = Lado();
        d.HorizontalAlignment = HorizontalAlignment.Right;
        if (cLista.Count > 0 && !camFeitas)
            DicaCaminho(d);
        if (c.F != null && fichas.Contains(c.F))
            Dica(d, Tecla.Triangulo, "Ir para o jogo");
        if (JogosDaqui().Count > 1)
        {
            Dica(d, Tecla.L1, "");
            ((FrameworkElement)d.Children[d.Children.Count - 1]).Margin = new Thickness(0);
            Dica(d, Tecla.R1, "Outro jogo");
        }
        Dica(d, Tecla.Voltar, "Voltar", true);
        g.Children.Add(d);
        Por(g, X0, 996);
        telaApps.Children.Add(g);
        MarcarLinha();
    }
    Edificio torreCam;
    Polyline ligacao;
    bool camNova;
    // A janela da torre que e esta conquista acende em volta, e um fio liga as duas. As ganhas contam de
    // baixo para cima, da mais antiga para a mais nova.
    void MarcarLinha()
    {
        MarcarPlacas(cSel % CPAG);
        if (torreCam == null)
            return;
        int j = cLista.Count == 0 ? -1 : camFeitas ? cam.Feitas - 1 - cSel : cam.Feitas + cSel;
        if (j < 0 || j >= cam.Total)
            j = -1;
        if (torreCam.Marca >= 0 && j >= 0)
            Anima(torreCam, Edificio.MarcaP, j, 260);
        else
        {
            torreCam.BeginAnimation(Edificio.MarcaP, null);
            torreCam.Marca = j;
        }
        ligacao.Points = new PointCollection();
        if (j < 0)
            return;
        var q = torreCam.Andar(j);
        double x = Canvas.GetLeft(torreCam) + q.X + 4, y = Canvas.GetTop(torreCam) + q.Y,
               yl = 206 + cSel % CPAG * 112 + 51;
        ligacao.Points = new PointCollection { new Point(x, y), new Point(596, y), new Point(596, yl),
                                               new Point(660, yl) };
        if (!Calmo)
            Entra(ligacao, OpacityProperty, 0, 1, 0, 260);
    }
    bool Secreta(Feito f)
    {
        return f.Oculta && !f.Feita && !reveladas.Contains(f.Chave);
    }
    void DicaCaminho(Panel d)
    {
        if (cLista.Any(Secreta))
            Dica(d, Tecla.Ok, "Revelar ou procurar dica");
        else
            Dica(d, Tecla.Ok, "Procurar dica");
    }
    UIElement DaConquista(Feito f, double w, out ImageBrush br)
    {
        bool sec = Secreta(f);
        var g = new DockPanel { Width = w, Margin = new Thickness(0, 0, 0, 0) };
        var ic = new Grid { Width = 70, Height = 70, Margin = new Thickness(15, 0, 22, 0),
                            Opacity = f.Feita ? 1 : 0.55, VerticalAlignment = VerticalAlignment.Center };
        ic.Children.Add(new Rectangle { RadiusX = 14, RadiusY = 14, Fill = Branco(0.12) });
        br = null;
        if (sec)
        {
            var q = Texto("?", 34, FontWeights.SemiBold, Calor.CREME);
            q.HorizontalAlignment = HorizontalAlignment.Center;
            q.VerticalAlignment = VerticalAlignment.Center;
            ic.Children.Add(q);
        }
        else
        {
            var t = Taca(0, 40, false);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.VerticalAlignment = VerticalAlignment.Center;
            t.Opacity = 0.5;
            ic.Children.Add(t);
            br = new ImageBrush { Stretch = Stretch.UniformToFill };
            RenderOptions.SetBitmapScalingMode(br, BitmapScalingMode.HighQuality);
            ic.Children.Add(new Rectangle { RadiusX = 14, RadiusY = 14, Fill = br });
        }
        g.Children.Add(ic);
        var lado = Lado();
        lado.VerticalAlignment = VerticalAlignment.Center;
        lado.Margin = new Thickness(26, 0, 24, 0);
        int r = Raridade(f);
        var tx = f.Feita && f.Quando.Year > 2000 ? Foto.Faz(f.Quando, DateTime.Now)
                 : f.Quantos > 0
                     ? (f.Quantos < 10 ? f.Quantos.ToString("0.#") : Math.Round(f.Quantos).ToString()) +
                           "% dos jogadores têm"
                     : null;
        if (tx != null)
        {
            var a = Texto(tx, 18, FontWeights.Normal, CLARO);
            a.VerticalAlignment = VerticalAlignment.Center;
            lado.Children.Add(a);
        }
        if (r >= 1)
        {
            var t = Taca(r, 34, true);
            t.Opacity = f.Feita ? 1 : 0.7;
            t.Margin = new Thickness(18, 0, 0, 0);
            lado.Children.Add(t);
        }
        DockPanel.SetDock(lado, Dock.Right);
        g.Children.Add(lado);
        var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center,
                                 Margin = new Thickness(0, 0, 0, 2) };
        var n = Texto(23, FontWeights.SemiBold);
        if (sec)
            n.Text = "Conquista secreta";
        else
            n.Text = f.Nome;
        n.TextTrimming = TextTrimming.CharacterEllipsis;
        p.Children.Add(n);
        var ds = sec ? "Pode contar parte da história. Aperte para revelar." : f.Des;
        if (ds != "")
        {
            var d = Texto(ds, 18, FontWeights.Normal, CLARO);
            d.TextTrimming = TextTrimming.CharacterEllipsis;
            d.TextWrapping = TextWrapping.Wrap;
            d.MaxHeight = 50;
            p.Children.Add(d);
        }
        g.Children.Add(p);
        return g;
    }
    void TrocarCaminho(bool feitas)
    {
        if (camFeitas == feitas)
            return;
        Toque.Tocar("trocar");
        camFeitas = feitas;
        cSel = 0;
        Largar(0, 0);
        MontarCaminho();
    }
    public static string Procura(string jogo, string nome)
    {
        return "https://www.youtube.com/results?search_query=" + Uri.EscapeDataString(jogo + " " + nome);
    }
    void UsarConquista()
    {
        if (cSel >= cLista.Count)
            return;
        var f = cLista[cSel];
        if (Secreta(f))
        {
            Toque.Tocar("escolher");
            reveladas.Add(f.Chave);
            MontarCaminho();
            return;
        }
        if (f.Feita || Web.Navegador() == null || Mapa.Teste != null)
        {
            Toque.Tocar("limite");
            return;
        }
        Toque.Tocar("escolher");
        daCam = true;
        var v = volta;
        volta = null;
        SairApps();
        volta = v;
        AbrirSite(Procura(cam.Nome, f.Nome));
    }
    // De um jogo para o seguinte sem voltar para a cidade.
    List<Caminho> JogosDaqui()
    {
        return camCasa ? new List<Caminho>() : naTela;
    }
    void OutroCaminho(int d)
    {
        var v = JogosDaqui();
        int k = v.IndexOf(cam);
        if (k < 0 || v.Count < 2)
        {
            Toque.Tocar("limite");
            return;
        }
        k = (k + d + v.Count) % v.Count;
        Toque.Tocar("aba");
        tSel = k;
        cam = v[k];
        camFeitas = cam.Completo;
        cSel = 0;
        reveladas.Clear();
        camNova = true;
        Largar(0, 0);
        MontarCaminho();
    }
    void SairCaminho()
    {
        Toque.Tocar("voltar");
        if (camCasa)
        {
            SairApps();
            return;
        }
        modo = "trofeus";
        Largar(0, 0);
        ArrumarTrofeus();
    }
    void NoCaminho(Tecla t)
    {
        if (t == Tecla.Voltar)
        {
            SairCaminho();
            return;
        }
        if (t == Tecla.L1 || t == Tecla.R1)
        {
            OutroCaminho(t == Tecla.R1 ? 1 : -1);
            return;
        }
        if (t == Tecla.Quadrado || t == Tecla.L2 || t == Tecla.R2)
        {
            TrocarCaminho(!camFeitas);
            return;
        }
        if (t == Tecla.Triangulo)
        {
            int k = cam.F == null ? -1 : fichas.IndexOf(cam.F);
            if (k < 0)
                return;
            Toque.Tocar("escolher");
            andar = 1;
            SairApps();
            Ir(k);
            return;
        }
        if (t == Tecla.Ok)
        {
            UsarConquista();
            return;
        }
        int n = t == Tecla.Dir   ? Math.Min(cLista.Count - 1, (cSel / CPAG + 1) * CPAG)
                : t == Tecla.Esq ? Math.Max(0, (cSel / CPAG - 1) * CPAG)
                                 : PassoEm(cSel, t, cLista.Count, 1);
        if ((t == Tecla.Dir || t == Tecla.Esq) && n / CPAG == cSel / CPAG || n == cSel || n < 0)
            return;
        Toque.Tocar("mover");
        bool vira = n / CPAG != cSel / CPAG;
        cSel = n;
        if (vira)
        {
            Largar(0, 0);
            MontarCaminho();
        }
        else
            MarcarLinha();
    }
    // Da pagina do jogo: le so este e abre.
    void VerConquistas(Ficha f)
    {
        if (Mapa.Teste != null)
        {
            LerPlatina();
            var e = caminhos[0];
            Fechar();
            VerCaminho(e, true);
            return;
        }
        var id = f.Id;
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                Caminho c;
                try
                {
                    var st = Programa.PastaSteam();
                    var p = Conquista.Pasta(st);
                    c = Platina.Um(st, p, id, Conquista.Progresso(p));
                }
                catch (Exception)
                {
                    c = null;
                }
                Dispatcher.BeginInvoke((Action)(() =>
                                                {
                                                    if (modo != "mais" && modo != "jogo" || c == null ||
                                                        c.Total == 0)
                                                        return;
                                                    c.Nome = f.G.Titulo;
                                                    c.F = f;
                                                    Fechar();
                                                    VerCaminho(c, true);
                                                }));
            });
    }
}
