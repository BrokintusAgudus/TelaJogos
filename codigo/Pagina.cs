// A pagina inicial do jeito da pessoa: tamanho das capas, fundo, moldura, o que aparece, a ordem dos botoes
// de baixo e a musica da abertura. Muda ao vivo.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using IOPath = System.IO.Path;

class Pagina
{
    public static readonly string[] MUSICAS = { "original", "calma", "minha", "nenhuma" };
    static readonly string[] SONS = { ".mp3", ".m4a", ".wav", ".wma", ".flac", ".aac" };
    public int Capas = 1, Fundo, Moldura;
    public bool Numeros = true, Musica = true, Dicas = true, Data, Segue;
    public string Abertura = "original", Arquivo = "", Grupo = "";
    public int Descanso, Espera = 5;
    public static readonly int[] ESPERAS = { 2, 5, 10, 20 };
    public List<KeyValuePair<string, bool>> Barra =
        new List<KeyValuePair<string, bool>>(); // nome do botao, aparece
    static string Arq(string dir)
    {
        return IOPath.Combine(Mapa.Teste ?? dir, "pagina.txt");
    }
    public static Pagina Ler(string dir)
    {
        var p = new Pagina();
        try
        {
            if (File.Exists(Arq(dir)))
                foreach (var c in File.ReadAllLines(Arq(dir), Encoding.UTF8).Select(x => x.Split('\t')))
                {
                    if (c.Length < 2)
                        continue;
                    int n;
                    bool num = int.TryParse(c[1], out n) && n >= 0 && n < 3, sim = c[1] == "sim";
                    switch (c[0])
                    {
                    case "capas":
                        if (num)
                            p.Capas = n;
                        break;
                    case "fundo":
                        if (num)
                            p.Fundo = n;
                        break;
                    case "moldura":
                        if (num && n < 2)
                            p.Moldura = n;
                        break;
                    case "numeros":
                        p.Numeros = sim;
                        break;
                    case "musica":
                        p.Musica = sim;
                        break;
                    case "dicas":
                        p.Dicas = sim;
                        break;
                    case "data":
                        p.Data = sim;
                        break;
                    case "segue":
                        p.Segue = sim;
                        break;
                    case "abertura":
                        if (MUSICAS.Contains(c[1]))
                            p.Abertura = c[1];
                        break;
                    case "arquivo":
                        p.Arquivo = c[1];
                        break;
                    case "grupo":
                        p.Grupo = c[1];
                        break;
                    case "descanso":
                        if (num)
                            p.Descanso = n;
                        break;
                    case "espera":
                        if (int.TryParse(c[1], out n) && ESPERAS.Contains(n))
                            p.Espera = n;
                        break;
                    case "botao":
                        if (c.Length > 2 && c[1] != "" && p.Barra.All(x => x.Key != c[1]))
                            p.Barra.Add(new KeyValuePair<string, bool>(c[1], c[2] != "nao"));
                        break;
                    }
                }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return p;
    }
    public bool Guardar(string dir)
    {
        Func<bool, string> s = v => v ? "sim" : "nao";
        var l = new List<string> { "capas\t" + Capas,        "fundo\t" + Fundo,      "moldura\t" + Moldura,
                                   "numeros\t" + s(Numeros), "musica\t" + s(Musica), "dicas\t" + s(Dicas),
                                   "data\t" + s(Data),       "segue\t" + s(Segue),   "abertura\t" + Abertura,
                                   "arquivo\t" + Arquivo,    "grupo\t" + Grupo,      "descanso\t" + Descanso,
                                   "espera\t" + Espera };
        l.AddRange(Barra.Select(x => "botao\t" + x.Key + "\t" + s(x.Value)));
        try
        {
            File.WriteAllLines(Arq(dir), l.ToArray(), Encoding.UTF8);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
    // Junta a escolha guardada com os botoes que existem agora. Botao novo entra depois do vizinho dele.
    // De fabrica, a barra fica com o essencial; estes moram no botao Mais.
    public static readonly string[] GUARDADOS = { "Compartilhar", "Abertos", "Desempenho", "Sua semana",
                                                  "Personalizar" };
    public void Completar(List<string> agora)
    {
        bool nova = Barra.Count == 0;
        for (int i = 0; i < agora.Count; i++)
        {
            if (Barra.Any(x => x.Key == agora[i]))
                continue;
            int k = i == 0 ? -1 : Barra.FindIndex(x => x.Key == agora[i - 1]);
            Barra.Insert(k + 1,
                         new KeyValuePair<string, bool>(agora[i], !(nova && GUARDADOS.Contains(agora[i]))));
        }
    }
    // Troca de lugar com o proximo que existe neste PC. Devolve se andou.
    public bool Mover(string nome, int lado, List<string> agora)
    {
        int i = Barra.FindIndex(x => x.Key == nome), k = i + lado;
        while (k >= 0 && k < Barra.Count && !agora.Contains(Barra[k].Key))
            k += lado;
        if (i < 0 || k < 0 || k >= Barra.Count)
            return false;
        var t = Barra[i];
        Barra[i] = Barra[k];
        Barra[k] = t;
        return true;
    }
    public void Trocar(string nome)
    {
        int i = Barra.FindIndex(x => x.Key == nome);
        if (i >= 0)
            Barra[i] = new KeyValuePair<string, bool>(nome, !Barra[i].Value);
    }
    // As musicas da pessoa: pasta Musicas e Downloads, no maximo 400.
    public static List<string> DoPC(params string[] pastas)
    {
        var r = new List<string>();
        var fila = new Queue<KeyValuePair<string, int>>(
            pastas.Where(Directory.Exists).Select(x => new KeyValuePair<string, int>(x, 0)));
        while (fila.Count > 0 && r.Count < 400)
        {
            var d = fila.Dequeue();
            try
            {
                r.AddRange(Directory.GetFiles(d.Key).Where(
                    f => SONS.Contains(IOPath.GetExtension(f).ToLowerInvariant())));
                if (d.Value < 3)
                    foreach (var s in Directory.GetDirectories(d.Key))
                        fila.Enqueue(new KeyValuePair<string, int>(s, d.Value + 1));
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
        return r.Take(400)
            .OrderBy(x => IOPath.GetFileNameWithoutExtension(x), StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
    public static string[] Pastas()
    {
        return new[] { Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
                       IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                                      "Downloads") };
    }

    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var d = IOPath.Combine(pasta, "pagina_teste");
        Directory.CreateDirectory(IOPath.Combine(d, "sub"));
        var antes = Mapa.Teste;
        Mapa.Teste = d;
        try
        {
            File.Delete(Arq(d));
        }
        catch (IOException)
        {
        }
        var p = Ler(d);
        bool fabrica = p.Capas == 1 && p.Numeros && p.Barra.Count == 0 && p.Abertura == "original";
        p.Capas = 2;
        p.Fundo = 1;
        p.Data = true;
        p.Abertura = "minha";
        p.Arquivo = @"C:\Músicas\Canção.mp3";
        p.Completar(new List<string> { "a", "ausente", "c" });
        p.Trocar("c");
        p.Guardar(d);
        var q = Ler(d);
        yield return r("pagina: guarda e le as escolhas", fabrica && q.Capas == 2 && q.Fundo == 1 && q.Data &&
                                                              !q.Segue && q.Arquivo == p.Arquivo &&
                                                              q.Barra.Count == 3 && !q.Barra[2].Value);
        var agora = new List<string> { "a", "b", "c" };
        q.Completar(agora);
        bool novo = q.Barra[1].Key == "b", andou = q.Mover("c", -1, agora),
             pula = string.Join("", q.Barra.Where(x => agora.Contains(x.Key)).Select(x => x.Key)) == "acb";
        yield return r("pagina: botao novo entra no lugar dele e a ordem muda",
                       novo && andou && pula && !q.Mover("a", -1, agora));
        File.WriteAllText(Arq(d), "lixo\r\ncapas\t99\r\nabertura\tx\r\nbotao\t\tsim\r\n");
        var e = Ler(d);
        yield return r("pagina: arquivo estragado nao quebra",
                       e.Capas == 1 && e.Abertura == "original" && e.Barra.Count == 0);
        File.WriteAllText(IOPath.Combine(d, "b.MP3"), "");
        File.WriteAllText(IOPath.Combine(d, "sub", "a.flac"), "");
        File.WriteAllText(IOPath.Combine(d, "x.txt"), "");
        yield return r("pagina: acha as musicas da pessoa",
                       string.Join(",", DoPC(d, @"Z:\nao existe").Select(IOPath.GetFileName)) ==
                           "a.flac,b.MP3");
        Mapa.Teste = antes;
        var v = Onda.Calma();
        yield return r("abertura calma: som sem estourar",
                       v.Max(x => Math.Abs(x)) < 0.9 && v.Max(x => Math.Abs(x)) > 0.08);
    }
}

partial class Inicio
{
    Pagina pg = new Pagina();
    double LARG = 150, LARGA = 186, ALT = 279, YCAPAS = 620, DESCE = 372, sobeBloco;
    static readonly double[] TAMANHO = { 0.8, 1, 1.25 }, SOBE = { -40, 0, 64 }, FORCA = { 1, 0.4, 0 };
    // As capas crescem para cima: o pe fica no mesmo lugar e o que esta acima se afasta.
    void Medir()
    {
        double k = TAMANHO[pg.Capas];
        LARG = Math.Round(150 * k);
        LARGA = Math.Round(186 * k);
        ALT = Math.Round(279 * k);
        YCAPAS = 899 - ALT;
        DESCE = 992 - YCAPAS;
        sobeBloco = SOBE[pg.Capas];
        moldura.Width = LARGA + 12;
        moldura.Height = ALT + 12;
        Canvas.SetTop(fila, YCAPAS);
        if (bandeja != null)
        {
            Canvas.SetTop(bandeja, YCAPAS - 26);
            bandeja.Height = 1106 - YCAPAS;
            if (mGaveta.Por != null)
                mGaveta.Por(mGaveta.X);
        }
    }
    void Mostrados()
    {
        placar.Visibility = pg.Numeros ? Visibility.Visible : Visibility.Collapsed;
        dicas.Visibility = pg.Dicas ? Visibility.Visible : Visibility.Collapsed;
    }
    static string HoraDe(DateTime t, bool data)
    {
        if (!data)
            return t.ToString("HH:mm");
        var c = new System.Globalization.CultureInfo(Idioma.Qual == "pt" ? "pt-BR" : Idioma.Qual);
        return t.ToString("ddd", c).TrimEnd('.') + " " + t.ToString("d MMM", c).TrimEnd('.') + "   " +
               t.ToString("HH:mm");
    }
    void CorDaMoldura(Ficha f)
    {
        var c = Calor.FOCO;
        if (pg.Moldura == 1)
        {
            var t = TomDe(f);
            double m = Math.Max(1.0, Math.Max((double)t.R, Math.Max((double)t.G, (double)t.B)));
            Func<byte, byte> l = x => (byte)(255 * (0.25 + 0.75 * x / m));
            c = Color.FromRgb(l(t.R), l(t.G), l(t.B));
        }
        moldura.BorderBrush = new SolidColorBrush(c);
    }
    void RefazerCapas()
    {
        Medir();
        if (fichas.Count == 0)
            return;
        fila.Children.Clear();
        capas.Clear();
        MontarCapas();
        fila.Children.Add(moldura);
        Ir(sel, true);
    }

    // ---- O painel. A tela inicial fica acesa ao lado, para a pessoa ver cada mudanca.
    void Aovivo()
    {
        veu.Background =
            new LinearGradientBrush(Color.FromArgb(0, 15, 8, 7), Color.FromArgb(110, 15, 8, 7), 0);
        Anima(frente, OpacityProperty, 1, 200);
    }
    void Mudou(Action muda, Action ver)
    {
        muda();
        if (!pg.Guardar(dir))
        {
            Falhou("Não consegui guardar a escolha.");
            return;
        }
        ver();
    }
    static readonly string[] NDESCANSO = { "Arte dos jogos", "Só escurecer", "Nunca" };
    static readonly string[] NCAPAS = { "Pequenas", "Normais", "Grandes" },
                             NFUNDO = { "Arte do jogo", "Arte suave", "Escuro" },
                             NMOLDURA = { "Dourada", "Cor do jogo" };
    List<Action<int>> gira = new List<Action<int>>(); // o que esquerda e direita fazem em cada linha
    void Troca0(string nome, string valor, string des, Action<int> f)
    {
        while (gira.Count < opcoes.Count)
            gira.Add(null);
        gira.Add(f);
        Por(nome, () => f(1), des, null, null, "\u2039  " + Idioma.T(valor) + "  \u203A");
    }
    void VerPersonalizar(int qual = 0)
    {
        if (modo != "personalizar")
            Toque.Tocar("abrir");
        Painel("personalizar", "Personalizar", null);
        Aovivo();
        gira.Clear();
        Func<int, Action> eu = k => () => VerPersonalizar(k);
        Troca0("Estilo da página", NomeEstilo(estilo), "Tela",
               d =>
               {
                   PorEstilo(ESTILOS[Roda(Array.IndexOf(ESTILOS, estilo), d, 3)]);
                   VerPersonalizar(0);
               });
        Troca0("Tamanho das capas", NCAPAS[pg.Capas], "Lupa",
               d => Mudou(
                   () =>
                   {
                       pg.Capas = Roda(pg.Capas, d, 3);
                       RefazerCapas();
                   },
                   eu(1)));
        Troca0("Fundo", NFUNDO[pg.Fundo], "Captura",
               d => Mudou(
                   () =>
                   {
                       pg.Fundo = Roda(pg.Fundo, d, 3);
                       if (fichas.Count > 0)
                           Assentar(fichas[sel], 0, true);
                   },
                   eu(2)));
        Troca0("Moldura do jogo", NMOLDURA[pg.Moldura], "Janela",
               d => Mudou(
                   () =>
                   {
                       pg.Moldura = Roda(pg.Moldura, d, 2);
                       if (fichas.Count > 0)
                           CorDaMoldura(fichas[sel]);
                   },
                   eu(3)));
        Por("O que aparece", () => VerAparece(), "Escondido", "Jogos, números, data e descanso");
        Por("Música de abertura", () => VerAbertura(), "Som", null, null, NomeAbertura());
        Por("Botões de baixo",
            () =>
            {
                iBarra = 0;
                VerBarra();
            },
            "Ajustes", "Escolher e pôr em ordem");
        Por("Programas e sites", () => VerAtalhos(), "Link", "Adicione os seus aos botões de baixo");
        Por("Voltar ao original",
            () => Mudou(
                () =>
                {
                    pg = new Pagina();
                    PorEstilo("fileira");
                    andar = 2;
                    Mostrados();
                    PararMinha();
                    RefazerCapas();
                    MontarAtalhos();
                    Relogio();
                },
                () => VerPersonalizar(8)),
            "Desfazer");
        opcao = Math.Min(qual, opcoes.Count - 1);
        PeDoPainel();
        Marcar();
    }
    void VerAparece(int qual = 0)
    {
        Painel("aparece", "O que aparece", null);
        Aovivo();
        gira.Clear();
        Action<int, string, string, bool, Action> l = (k, n, des, v, f) =>
            Por(n,
                () => Mudou(
                    () =>
                    {
                        f();
                        Mostrados();
                        Relogio();
                        MontarAcoes();
                    },
                    () => VerAparece(k)),
                des, null, null, v ? "Aparece" : "Escondido");
        Troca0("Jogos na tela inicial", NomeGrupo(), "Console",
               d =>
               {
                   var g = Grupos();
                   int k = g.FindIndex(
                       x => string.Equals(x, pg.Grupo, StringComparison.CurrentCultureIgnoreCase));
                   PorGrupo(g[Roda(Math.Max(0, k), d, g.Count)]);
                   VerAparece(0);
                   if (GrupoVazio())
                   {
                       var a = Texto("Nenhum jogo deste PC está neste grupo. Por enquanto, aparecem todos.",
                                     19, FontWeights.Normal, CLARO);
                       a.TextWrapping = TextWrapping.Wrap;
                       a.Margin = new Thickness(0, 18, 0, 0);
                       painel.Children.Add(a);
                   }
               });
        l(1, "Horas, última vez e conquistas", "Trofeu", pg.Numeros, () => pg.Numeros = !pg.Numeros);
        l(2, "Música que está tocando", "Som", pg.Musica, () => pg.Musica = !pg.Musica);
        l(3, "Data ao lado da hora", "Relogio", pg.Data, () => pg.Data = !pg.Data);
        l(4, "Dicas dos botões", "Controle", pg.Dicas, () => pg.Dicas = !pg.Dicas);
        Troca0("Tela de descanso", NDESCANSO[pg.Descanso], "Lua",
               d => Mudou(() => pg.Descanso = Roda(pg.Descanso, d, 3), () => VerAparece(5)));
        if (pg.Descanso != 2)
            Troca0("Descansar depois de", pg.Espera + " minutos", "Relogio",
                   d => Mudou(() => pg.Espera =
                                  Pagina.ESPERAS[Roda(Array.IndexOf(Pagina.ESPERAS, pg.Espera), d, 4)],
                              () => VerAparece(6)));
        opcao = qual;
        PeDoPainel();
        Marcar();
    }

    // ---- Botoes de baixo: aparecer, esconder e mudar de lugar.
    int iBarra;
    const int PBARRA = 9;
    List<string> naBarra = new List<string>();
    static bool Preso(string n)
    {
        return n == "Configurações" || n == "Mais";
    } // sem ele a pessoa nao acharia o caminho de volta
    List<Alvo> Arrumar(List<Alvo> l)
    {
        var fim = l[l.Count - 1];
        l.RemoveAt(l.Count - 1);
        naBarra = l.Select(a => a.Nome).ToList();
        var tudo = l;
        if (pg.Barra.Count == 0)
            l = l.Where(a => !Pagina.GUARDADOS.Contains(a.Nome)).ToList();
        else
        {
            pg.Completar(naBarra);
            l = pg.Barra.Where(x => x.Value || Preso(x.Key))
                    .Select(x => l.FirstOrDefault(a => a.Nome == x.Key))
                    .Where(a => a != null)
                    .ToList();
        }
        guardados = tudo.Where(a => !l.Contains(a)).ToList();
        l.Add(fim);
        return l;
    }
    // O botao Mais: tudo o que nao esta na barra. Voltar de um painel aberto por ele cai nele de novo.
    List<Alvo> guardados = new List<Alvo>();
    bool daMais;
    int iMais;
    static readonly string[] PAINEIS = { "Amigos",     "Downloads", "Abertos",      "Desempenho",
                                         "Sua semana", "Som",       "Personalizar", "Energia" };
    void VerMais(int qual = 0)
    {
        Toque.Tocar("abrir");
        Painel("mais", "Mais", guardados.Count == 0 ? "Tudo já está na barra." : null);
        for (int i = 0; i < guardados.Count; i++)
        {
            int k = i;
            var a = guardados[i];
            Por(a.Nome,
                () =>
                {
                    iMais = k;
                    if (PAINEIS.Contains(a.Nome))
                        daMais = true;
                    else
                        Fechar();
                    a.F();
                },
                a.Figura == null ? a.Des : null, a.Nota, a.Figura);
        }
        opcao = Math.Max(0, Math.Min(qual, opcoes.Count - 1));
        PeDoPainel();
        Marcar();
    }
    bool VoltarParaMais(Tecla t)
    {
        if (!daMais || t != Tecla.Voltar ||
            !new[] { "abertos", "saude", "semana", "energia", "amigos", "standby", "volume", "personalizar" }
                 .Contains(modo))
            return false;
        daMais = false;
        if (modo == "saude")
            Anima(desliza, TranslateTransform.XProperty, 700, 0);
        Toque.Tocar("voltar");
        VerMais(iMais);
        return true;
    }
    List<string> Ordem()
    {
        return pg.Barra.Select(x => x.Key).Where(naBarra.Contains).ToList();
    }
    void VerBarra()
    {
        pg.Completar(naBarra);
        var o = Ordem();
        iBarra = Math.Max(0, Math.Min(iBarra, o.Count - 1));
        int pag = iBarra / PBARRA, pags = (o.Count + PBARRA - 1) / PBARRA;
        Painel("barra", Idioma.T("Botões de baixo") + (pags > 1 ? "   " + (pag + 1) + " / " + pags : ""),
               null);
        Aovivo();
        foreach (var n in o.Skip(pag * PBARRA).Take(PBARRA))
        {
            var x = n;
            bool sim = Preso(x) || pg.Barra.First(b => b.Key == x).Value;
            Por(x,
                () =>
                {
                    if (Preso(x))
                    {
                        Toque.Tocar("limite");
                        return;
                    }
                    Mudou(
                        () =>
                        {
                            pg.Trocar(x);
                            MontarAtalhos();
                        },
                        VerBarra);
                },
                null, null, null,
                Preso(x) ? "Sempre aparece"
                : sim    ? "Aparece"
                         : "Escondido");
            if (!sim)
                ((UIElement)painel.Children[painel.Children.Count - 1]).Opacity = 0.55;
        }
        var p = Lado();
        p.Margin = new Thickness(0, 18, 0, 0);
        Dica(p, Tecla.Ok, "Trocar");
        Dica(p, Tecla.L1, "Antes");
        Dica(p, Tecla.R1, "Depois");
        Dica(p, Tecla.Voltar, "Voltar", true);
        AoPe(p);
        opcao = iBarra % PBARRA;
        Marcar();
        int k = atalhos.FindIndex(a => a.Nome == o[iBarra]);
        if (k >= 0)
        {
            andar = 2;
            iAtalho = k;
            Andares();
        }
    }
    bool NaPagina(Tecla t)
    {
        if (NasColecoes(t))
            return true;
        if ((modo == "personalizar" || modo == "aparece") && (t == Tecla.Esq || t == Tecla.Dir))
        {
            var f = opcao < gira.Count ? gira[opcao] : null;
            if (f != null)
            {
                Toque.Tocar("trocar");
                f(t == Tecla.Dir ? 1 : -1);
            }
            return true;
        }
        if (t == Tecla.Voltar && (modo == "aparece" || modo == "abertura" || modo == "barra"))
        {
            Toque.Tocar("voltar");
            PararPrevia();
            VerPersonalizar(modo == "aparece" ? 4 : modo == "abertura" ? 5 : 6);
            return true;
        }
        if (modo == "minhas")
        {
            if (t == Tecla.Voltar)
            {
                Toque.Tocar("voltar");
                PararPrevia();
                VerAbertura(2);
                return true;
            }
            if (t == Tecla.Esq || t == Tecla.Dir)
            {
                int a = pagMinhas;
                EscolherMusica(pagMinhas + (t == Tecla.Dir ? 1 : -1));
                if (a != pagMinhas)
                    Toque.Tocar("mover");
                return true;
            }
            return false;
        }
        if (modo != "barra")
            return false;
        var o = Ordem();
        if (o.Count == 0)
            return false;
        if (t == Tecla.Cima || t == Tecla.Baixo)
        {
            Toque.Tocar("mover");
            iBarra = Roda(iBarra, t == Tecla.Baixo ? 1 : -1, o.Count);
            VerBarra();
            return true;
        }
        if (t == Tecla.L1 || t == Tecla.R1)
        {
            int d = t == Tecla.R1 ? 1 : -1;
            if (!pg.Mover(o[iBarra], d, naBarra))
            {
                Toque.Tocar("limite");
                return true;
            }
            Toque.Tocar("mover");
            iBarra += d;
            Mudou(MontarAtalhos, VerBarra);
            return true;
        }
        return false;
    }

    // ---- Musica da abertura
    static readonly string[] NMUSICA = { "Original", "Calma", "Uma música minha", "Sem música" };
    List<string> minhas;
    int pagMinhas;
    const int PMIN = 8;
    string NomeAbertura()
    {
        return pg.Abertura == "minha" && pg.Arquivo != ""
                   ? IOPath.GetFileNameWithoutExtension(pg.Arquivo)
                   : NMUSICA[Array.IndexOf(Pagina.MUSICAS, pg.Abertura)];
    }
    void VerAbertura(int qual = -1)
    {
        Painel("abertura", "Música de abertura",
               "Toca quando o modo imersão abre. Segue o volume e o modo noturno dos sons do app.");
        Aovivo();
        for (int i = 0; i < 4; i++)
        {
            int k = i;
            var m = Pagina.MUSICAS[i];
            bool uso = pg.Abertura == m;
            Por(NMUSICA[i],
                () =>
                {
                    if (m == "minha")
                    {
                        EscolherMusica(0);
                        return;
                    }
                    Mudou(
                        () =>
                        {
                            pg.Abertura = m;
                            PararMinha();
                            Previa();
                        },
                        () => VerAbertura(k));
                },
                i == 3   ? "Mudo"
                : i == 2 ? "Janela"
                         : "Som",
                i == 2 ? uso ? NomeAbertura() : "Da pasta Músicas ou Downloads" : null, null,
                uso ? "Em uso" : null);
        }
        if (pg.Abertura == "minha")
            Por("Continuar na tela inicial", () => Mudou(() => pg.Segue = !pg.Segue, () => VerAbertura(4)),
                "Repetir", pg.Segue ? "Ligado. Toca baixinho e para ao abrir um jogo" : "Desligado");
        opcao = qual >= 0 ? Math.Min(qual, opcoes.Count - 1) : Array.IndexOf(Pagina.MUSICAS, pg.Abertura);
        PeDoPainel();
        Marcar();
    }
    void EscolherMusica(int pag, int qual = 0)
    {
        if (minhas == null)
        {
            Painel("minhas", "Escolha a música", "Procurando nas pastas Músicas e Downloads.");
            Aovivo();
            PeDoPainel();
            ThreadPool.QueueUserWorkItem(
                _ =>
                {
                    var l = Pagina.DoPC(Pagina.Pastas());
                    Dispatcher.BeginInvoke((Action)(() =>
                                                    {
                                                        minhas = l;
                                                        if (modo == "minhas")
                                                            EscolherMusica(0);
                                                    }));
                });
            return;
        }
        int pags = Math.Max(1, (minhas.Count + PMIN - 1) / PMIN);
        pagMinhas = Math.Max(0, Math.Min(pag, pags - 1));
        Painel("minhas", "Escolha a música",
               minhas.Count == 0 ? "Nenhuma música nas pastas Músicas e Downloads. Ponha um arquivo MP3, " +
                                   "M4A, WAV, WMA, AAC ou FLAC numa delas."
                                 : null);
        Aovivo();
        int n = 0;
        foreach (var m in minhas.Skip(pagMinhas * PMIN).Take(PMIN))
        {
            var x = m;
            int k = n++;
            Por(IOPath.GetFileNameWithoutExtension(x),
                () => Mudou(
                    () =>
                    {
                        pg.Abertura = "minha";
                        pg.Arquivo = x;
                        Previa();
                    },
                    () => EscolherMusica(pagMinhas, k)),
                "Som", null, null, pg.Abertura == "minha" && pg.Arquivo == x ? "Em uso" : null);
        }
        var p = Lado();
        p.Margin = new Thickness(0, 24, 0, 0);
        if (pags > 1)
        {
            var t = Texto("\u2190  \u2192   " + (pagMinhas + 1) + " / " + pags, 20, FontWeights.Normal,
                          Color.FromRgb(238, 224, 206));
            t.VerticalAlignment = VerticalAlignment.Center;
            t.Margin = new Thickness(0, 0, 30, 0);
            p.Children.Add(t);
        }
        if (n > 0)
            Dica(p, Tecla.Ok, "Usar e ouvir");
        Dica(p, Tecla.Voltar, "Voltar", true);
        AoPe(p);
        opcao = Math.Max(0, Math.Min(qual, opcoes.Count - 1));
        Marcar();
        minhas = modo == "minhas" && minhas.Count == 0 ? null : minhas;
    }

    // ---- Tocar a musica da pessoa: cheia na abertura, baixinha na tela inicial, e some aos poucos quando
    // sai dela.
    MediaPlayer minha;
    double volMinha;
    DateTime previa;
    bool minhaPausada;
    bool ComMinha
    {
        get {
            return pg.Abertura == "minha" && pg.Arquivo != "" && File.Exists(pg.Arquivo);
        }
    }
    void TocarMinha()
    {
        if (Mapa.Teste != null || Toque.Ganho <= 0)
            return;
        PararMinha();
        try
        {
            minha = new MediaPlayer();
            var eu = minha;
            volMinha = 0;
            eu.Volume = 0;
            eu.MediaFailed += (s, e) =>
            {
                if (minha == eu)
                    PararMinha();
            };
            eu.MediaEnded += (s, e) =>
            {
                if (minha == eu)
                {
                    eu.Position = TimeSpan.Zero;
                    eu.Play();
                }
            };
            eu.Open(new Uri(pg.Arquivo));
            eu.Play();
            minhaPausada = false;
        }
        catch (Exception)
        {
            minha = null;
        }
    }
    void PararMinha()
    {
        var m = minha;
        minha = null;
        if (m != null)
        {
            m.Stop();
            m.Close();
        }
    }
    void PararPrevia()
    {
        previa = DateTime.MinValue;
        fundoSom.Parar();
    }
    void Previa()
    {
        fundoSom.Parar();
        float g = Toque.Ganho;
        if (Mapa.Teste != null || g <= 0)
            return;
        if (pg.Abertura == "minha")
        {
            TocarMinha();
            previa = DateTime.Now.AddSeconds(12);
        }
        else if (pg.Abertura != "nenhuma")
        {
            var v =
                pg.Abertura == "calma" ? Onda.Calma() : Onda.Fundo(new[] { 0.6, 1.1, 1.6, 2.1, 2.6, 3.1 });
            fundoSom.Tocar(v, g);
        }
    }
    // Quanto a musica deve tocar agora, de 0 a 1.
    public static double Alvo0(bool abertura, bool previa, bool segue, bool naTela, bool outra)
    {
        return abertura || previa ? 0.7 : segue && naTela && !outra ? 0.2 : 0;
    }
    void OlharMinha()
    {
        if (minha == null)
        {
            if (pg.Segue && abertura == null && IsActive && sobre == null && tique % 60 == 0 && ComMinha)
                TocarMinha();
            if (minha == null)
                return;
        }
        var o = Tocador.Agora;
        double al =
            Alvo0(abertura != null, DateTime.Now < previa, pg.Segue,
                  IsActive && abrindo == null && !dentro && achar == null && !dormindo, o != null && o.Toca) *
            Toque.Ganho;
        double passo = al > volMinha ? 0.02 : 0.012;
        volMinha = Math.Abs(al - volMinha) <= passo ? al : volMinha + Math.Sign(al - volMinha) * passo;
        minha.Volume = volMinha;
        if (volMinha > 0 && minhaPausada)
        {
            minha.Play();
            minhaPausada = false;
        }
        else if (volMinha <= 0 && al <= 0 && !minhaPausada)
        {
            if (!pg.Segue)
            {
                PararMinha();
                return;
            }
            minha.Pause();
            minhaPausada = true;
        }
    }

    // ---- Atualizar, no alto da tela
    Border falaNova;
    Alvo aNova;
    readonly List<Alvo> altos = new List<Alvo>();
    UIElement NoAlto()
    {
        aNova = new Alvo { Nome = "atualizar", F = () => VerNova() };
        aNova.I = Desenho("Reiniciar", 22);
        aNova.I.VerticalAlignment = VerticalAlignment.Center;
        aNova.T = Texto("Atualizar", 20, FontWeights.SemiBold, Calor.CREME);
        aNova.T.VerticalAlignment = VerticalAlignment.Center;
        aNova.T.Margin = new Thickness(10, 0, 4, 2);
        falaNova = new Border { Child = aNova.T, MaxWidth = 0, Opacity = 0, ClipToBounds = true };
        var g = Lado();
        g.Children.Add(aNova.I);
        g.Children.Add(falaNova);
        aNova.B = new Border { Height = 44,
                               MinWidth = 44,
                               CornerRadius = new CornerRadius(22),
                               BorderThickness = new Thickness(1),
                               Padding = new Thickness(10, 0, 10, 0),
                               Margin = new Thickness(0, -3, 28, 0),
                               VerticalAlignment = VerticalAlignment.Top,
                               Child = g };
        aNova.B.MouseLeftButtonUp += (s, e) =>
        {
            if (modo != "")
                return;
            e.Handled = true;
            andar = 3;
            Andares();
            VerNova();
        };
        altos.Add(aNova);
        return aNova.B;
    }
    void NotaNova()
    {
        if (aNova == null)
            return;
        bool tem = Atualiza.Fase == "nova" || Atualiza.Fase == "pronta" || Atualiza.Fase == "baixando";
        aNova.Forte = tem;
        aNova.T.Text =
            Idioma.T("Atualizar") + (tem && Atualiza.Achada != null ? "  " + Atualiza.Achada.Titulo : "");
        bool abre = tem || andar == 3;
        Anima(falaNova, FrameworkElement.MaxWidthProperty, abre ? 320 : 0, 300);
        Anima(falaNova, OpacityProperty, abre ? 1 : 0, abre ? 320 : 120);
    }
    void VerNova(bool olha = true)
    {
        Action v = () => Dispatcher.BeginInvoke((Action)(() =>
                                                         {
                                                             NotaNova();
                                                             if (modo == "nova")
                                                                 VerNova(false);
                                                         }));
        if (olha)
            Toque.Tocar("abrir");
        if (olha && Mapa.Teste == null &&
            (Atualiza.Fase == "" || Atualiza.Fase == "igual" || Atualiza.Fase == "erro"))
            Atualiza.Olhar(v);
        Painel("nova", "Atualizar o TelaJogos",
               string.Format(Idioma.T("Você está na versão {0}."), Atualiza.Nome(Atualiza.VERSAO)));
        var n = Atualiza.Achada;
        bool outra = n != null && n.Versao > Atualiza.VERSAO;
        Notas(outra ? n.Versao : Atualiza.VERSAO, outra ? n.Notas : Atualiza.DESTA);
        if (Atualiza.Ocupada)
        {
            var a = Texto(Atualiza.Frase(), 25, FontWeights.SemiBold, Calor.CREME);
            a.Margin = new Thickness(0, 10, 0, 0);
            painel.Children.Add(a);
        }
        else
            Por(Atualiza.Frase(),
                () =>
                {
                    if (Mapa.Teste != null)
                        return;
                    if (Atualiza.Fase == "nova")
                        Atualiza.Baixar(dir, v,
                                        () =>
                                        {
                                            v();
                                            if (Atualiza.Fase == "pronta")
                                                Mandar(v);
                                        });
                    else if (Atualiza.Fase == "pronta")
                        Mandar(v);
                    else
                        Atualiza.Olhar(v);
                    v();
                },
                "Reiniciar", Atualiza.Fase == "nova" ? "O app volta sozinho no fim" : null);
        PeDoPainel();
        Marcar();
    }
    void Notas(int v, string[] l)
    {
        var c = Texto(string.Format(Idioma.T("Novidades da versão {0}"), Atualiza.Nome(v)), 24,
                      FontWeights.SemiBold, Calor.CREME);
        c.Margin = new Thickness(0, 4, 0, 14);
        painel.Children.Add(c);
        foreach (var x in l.Take(8))
        {
            var a = Texto("\u2022  " + Idioma.T(x), 21, FontWeights.Normal, CLARO);
            a.TextWrapping = TextWrapping.Wrap;
            a.LineHeight = 29;
            a.Margin = new Thickness(0, 0, 0, 12);
            painel.Children.Add(a);
        }
        painel.Children.Add(new Border { Height = 14 });
    }
    // Na primeira vez que a versao nova abre, as novidades aparecem sozinhas. Uma vez so.
    bool querNovas;
    void VerNovidades()
    {
        querNovas = false;
        Atualiza.Viu(dir);
        Painel("novidades", "TelaJogos atualizado", null);
        Notas(Atualiza.VERSAO, Atualiza.DESTA);
        Por("Continuar", () => Fechar(), "Certo");
        Por("Personalizar a tela inicial", () => VerPersonalizar(), "Pincel");
        PeDoPainel();
        Marcar();
    }
    // O app ao lado do relogio olha uma vez por dia. Se ele ja viu uma nova, o botao do alto acende.
    void OlharNova()
    {
        if (Mapa.Teste == null && sobre == null && Atualiza.Fase == "" && Atualiza.Sabida(dir))
            Atualiza.Olhar(() => Dispatcher.BeginInvoke((Action)(() =>
                                                                 {
                                                                     if (Atualiza.Fase == "erro")
                                                                         Atualiza.Fase = "";
                                                                     NotaNova();
                                                                     if (modo == "")
                                                                         Andares();
                                                                 })));
    }
}
