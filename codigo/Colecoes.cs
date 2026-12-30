// Colecoes: grupos de jogos com o nome que a pessoa quiser. Aparecem como filtro na Biblioteca e podem ser a
// fileira da tela inicial.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;

class Colecao
{
    public const int MAX = 16, LETRAS = 24;
    public string Nome;
    public HashSet<string> Jogos =
        new HashSet<string>(); // pelo titulo: vale tambem para jogo que ainda nao foi baixado
    static string Arq(string dir)
    {
        return Path.Combine(Mapa.Teste ?? dir, "colecoes.txt");
    }
    public static List<Colecao> Ler(string dir)
    {
        var r = new List<Colecao>();
        try
        {
            if (File.Exists(Arq(dir)))
                foreach (var p in File.ReadAllLines(Arq(dir), Encoding.UTF8).Select(x => x.Split('\t')))
                {
                    var n = Limpo(p[0]);
                    if (n != "" && r.Count < MAX && Achar(r, n) == null)
                        r.Add(new Colecao { Nome = n,
                                            Jogos = new HashSet<string>(p.Skip(1).Where(x => x != "")) });
                }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return r;
    }
    public static bool Guardar(string dir, List<Colecao> l)
    {
        try
        {
            File.WriteAllLines(
                Arq(dir),
                l.Select(c => string.Join("\t", new[] { c.Nome }.Concat(c.Jogos).ToArray())).ToArray(),
                Encoding.UTF8);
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
    public static string Limpo(string s)
    {
        s = string.Join(
            " ", (s ?? "").Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
        return s.Length > LETRAS ? s.Substring(0, LETRAS).Trim() : s;
    }
    public static Colecao Achar(List<Colecao> l, string nome)
    {
        return l.FirstOrDefault(c => string.Equals(c.Nome, nome, StringComparison.CurrentCultureIgnoreCase));
    }
    // O que vai para a fileira. Grupo vazio, apagado ou sem jogo neste PC mostra todos: a tela inicial nunca
    // fica vazia.
    public static List<Ficha> Do(List<Ficha> todas, string grupo, List<Colecao> l)
    {
        if (grupo == "")
            return todas;
        var c = grupo == "*" ? null : Achar(l, grupo);
        var v =
            todas.Where(f => !f.Fora && (grupo == "*" ? f.Fav : c != null && c.Jogos.Contains(f.G.Titulo)))
                .ToList();
        return v.Count == 0 ? todas : v;
    }

    // Importa grupos criados pela pessoa na Steam (cloud-storage-namespace-1.json).
    public static int ImportarSteam(string steam, IEnumerable<Livro> livros, List<Colecao> l)
    {
        var porId = new Dictionary<string, string>();
        foreach (var z in livros)
            if (!string.IsNullOrEmpty(z.Id) && !porId.ContainsKey(z.Id))
                porId[z.Id] = z.Nome;
        int n = 0;
        foreach (var par in Contas.ColecoesSteam(steam))
        {
            var nome = Limpo(par.Key);
            if (nome == "")
                continue;
            var c = Achar(l, nome);
            if (c == null)
            {
                if (l.Count >= MAX)
                    break;
                c = new Colecao { Nome = nome };
                l.Add(c);
            }
            int antes = c.Jogos.Count;
            foreach (var id in par.Value)
            {
                string titulo;
                if (porId.TryGetValue(id.ToString(), out titulo))
                    c.Jogos.Add(titulo);
            }
            if (c.Jogos.Count == 0 && antes == 0)
                l.Remove(c);
            else if (c.Jogos.Count > antes)
                n++;
        }
        return n;
    }
    // Cria colecoes automaticas pelos generos oficiais da Steam (RPG, Acao, Aventura, Estrategia...).
    public static int OrganizarPorGenero(IEnumerable<Livro> livros, List<Colecao> l)
    {
        var mapa = new Dictionary<string, List<string>>();
        foreach (var z in livros)
        {
            if (string.IsNullOrEmpty(z.Id))
                continue;
            foreach (var g in Contas.Generos(z.Id))
            {
                List<string> lista;
                if (!mapa.TryGetValue(g, out lista))
                    mapa[g] = lista = new List<string>();
                if (!lista.Contains(z.Nome))
                    lista.Add(z.Nome);
            }
        }
        int n = 0;
        foreach (var par in mapa.OrderByDescending(x => x.Value.Count))
        {
            var nome = Limpo(par.Key);
            var c = Achar(l, nome);
            if (c == null)
            {
                if (l.Count >= MAX)
                    break;
                c = new Colecao { Nome = nome };
                l.Add(c);
            }
            int antes = c.Jogos.Count;
            foreach (var t in par.Value)
                c.Jogos.Add(t);
            if (c.Jogos.Count > antes)
                n++;
        }
        return n;
    }

    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var d = Path.Combine(pasta, "colecoes_teste");
        Directory.CreateDirectory(d);
        var antes = Mapa.Teste;
        Mapa.Teste = d;
        try
        {
            File.Delete(Arq(d));
        }
        catch (IOException)
        {
        }
        var l = Ler(d);
        bool vazia = l.Count == 0;
        l.Add(new Colecao { Nome = Limpo("  Com \t amigos  ") });
        l[0].Jogos.Add("Ação: Dois");
        l.Add(new Colecao { Nome = "Zerar" });
        Guardar(d, l);
        var q = Ler(d);
        yield return r("colecoes: guarda e le", vazia && q.Count == 2 && q[0].Nome == "Com amigos" &&
                                                    q[0].Jogos.Single() == "Ação: Dois" &&
                                                    q[1].Jogos.Count == 0 && Achar(q, "ZERAR") == q[1]);
        File.WriteAllText(Arq(d),
                          "\t\tx\r\nA\tj\r\na\tk\r\n" +
                              string.Join("\r\n", Enumerable.Range(0, 20).Select(i => "c" + i).ToArray()));
        q = Ler(d);
        yield return r("colecoes: arquivo estragado, nome repetido e limite",
                       q.Count == MAX && q[0].Nome == "A" && q[0].Jogos.Single() == "j");
        Mapa.Teste = antes;
        Func<string, Ficha> f = n => new Ficha { G = new Jogo(n, "") { Titulo = n } };
        var t = new List<Ficha> { f("a"), f("b"), f("c") };
        t[2].Fav = true;
        var cs = new List<Colecao> { new Colecao { Nome = "X" }, new Colecao { Nome = "Y" } };
        cs[0].Jogos.Add("b");
        cs[1].Jogos.Add("fora do pc");
        yield return r("colecoes: a fileira mostra so o grupo e nunca fica vazia",
                       Do(t, "", cs).Count == 3 && Do(t, "*", cs).Single() == t[2] &&
                           Do(t, "x", cs).Single() == t[1] && Do(t, "Y", cs).Count == 3 &&
                           Do(t, "apagada", cs).Count == 3);
        var b0 = Livro.Juntar(t, new[] { new Titulo { Nome = "fora do pc", Id = "9", Loja = "Steam" } });
        int n0 = Livro.FILTROS.Length;
        yield return r("colecoes: filtro na biblioteca, tambem fora do PC",
                       Livro.Ver(b0, n0, "", cs).Single().Nome == "b" &&
                           Livro.Ver(b0, n0 + 1, "", cs).Single().Id == "9");
    }
}

partial class Inicio
{
    List<Colecao> colecoes = new List<Colecao>();
    Action colVolta;
    string colJogo;
    int Filtros
    {
        get {
            return Livro.FILTROS.Length + colecoes.Count;
        }
    }
    string NomeFiltro(int i)
    {
        return i < Livro.FILTROS.Length ? Idioma.T(Livro.FILTROS[i])
                                        : colecoes[i - Livro.FILTROS.Length].Nome;
    }
    // O jogo, com as colecoes dele. OK poe ou tira.
    void VerColecoes(string jogo, Action volta, int qual = 0)
    {
        if (modo != "colecoes")
            Toque.Tocar("abrir");
        colJogo = jogo;
        colVolta = volta;
        Painel("colecoes", "Coleções", jogo);
        foreach (var c in colecoes)
        {
            var x = c;
            int k = opcoes.Count;
            bool tem = x.Jogos.Contains(jogo);
            Por(x.Nome,
                () =>
                {
                    if (!x.Jogos.Remove(jogo))
                        x.Jogos.Add(jogo);
                    MudouColecao();
                    VerColecoes(jogo, volta, k);
                },
                tem ? "Certo" : "Mais",
                tem                  ? "Este jogo está aqui"
                : x.Jogos.Count == 1 ? "1 jogo"
                                     : x.Jogos.Count + " jogos");
        }
        if (colecoes.Count < Colecao.MAX)
        {
            Por("Nova coleção",
                () =>
                {
                    falaTec = new[] { Idioma.T("Nova coleção"), "Escreva o nome da coleção", "Criar" };
                    AbrirTeclado("", s =>
                                     {});
                    aoMandar = NovaColecao;
                },
                "Estrela", colecoes.Count == 0 ? "Por exemplo: Com amigos, Zerar, Corrida" : null);
            Por("Importar grupos da Steam",
                () =>
                {
                    var ls = livros ?? Livro.Juntar(todas.Concat(programasTV), Contas.ParaBaixar());
                    int n = Colecao.ImportarSteam(Programa.PastaSteam(), ls, colecoes);
                    Toque.Tocar(n > 0 ? "pronto" : "limite");
                    if (n > 0)
                        MudouColecao();
                    VerColecoes(jogo, volta, 0);
                },
                "Baixar", "Copia automaticamente as coleções que você já criou na Steam");
            Por("Organizar por gênero",
                () =>
                {
                    var ls = livros ?? Livro.Juntar(todas.Concat(programasTV), Contas.ParaBaixar());
                    int n = Colecao.OrganizarPorGenero(ls, colecoes);
                    Toque.Tocar(n > 0 ? "pronto" : "limite");
                    if (n > 0)
                        MudouColecao();
                    VerColecoes(jogo, volta, 0);
                },
                "Grade", "Agrupa seus jogos por RPG, Ação, Aventura, Estratégia e mais");
        }
        opcao = Math.Min(qual, opcoes.Count - 1);
        var p = Lado();
        p.Margin = new Thickness(0, 24, 0, 0);
        Dica(p, Tecla.Ok, "Escolher");
        if (colecoes.Count > 0)
            Dica(p, Tecla.Quadrado, "Apagar");
        Dica(p, Tecla.Voltar, "Voltar", true);
        AoPe(p);
        Marcar();
    }
    void NovaColecao(string s)
    {
        var n = Colecao.Limpo(s);
        if (n == "")
        {
            Toque.Tocar("erro");
            return;
        }
        var c = Colecao.Achar(colecoes, n);
        if (c == null)
        {
            if (colecoes.Count >= Colecao.MAX)
                return;
            c = new Colecao { Nome = n };
            colecoes.Add(c);
        }
        c.Jogos.Add(colJogo);
        Toque.Tocar("pronto");
        MudouColecao();
        VerColecoes(colJogo, colVolta, colecoes.IndexOf(c));
    }
    void MudouColecao()
    {
        if (!Colecao.Guardar(dir, colecoes))
            Falhou("Não consegui guardar a escolha.");
        if (pg.Grupo != "" && pg.Grupo != "*" && fichas.Count > 0)
            Rearrumar(fichas[sel]);
        MontarGruposCasa();
    }
    bool autoClassificou;
    void AutoClassificar(IEnumerable<Livro> ls)
    {
        if (autoClassificou || Mapa.Teste != null || colecoes.Count > 0)
            return;
        autoClassificou = true;
        if (File.Exists(Path.Combine(dir, "colecoes.txt")))
            return;
        var lista = ls == null ? new List<Livro>() : ls.ToList();
        if (lista.Count == 0)
            return;
        int n = Colecao.ImportarSteam(Programa.PastaSteam(), lista, colecoes) +
                Colecao.OrganizarPorGenero(lista, colecoes);
        if (n > 0)
        {
            Colecao.Guardar(dir, colecoes);
            MontarGruposCasa();
        }
    }
    void RecarregarNovosJogos()
    {
        try
        {
            Lojas.Esquecer();
            var m = new Motor(dir, todas.Select(x => x.G).ToList());
            var novas = Ficha.Todas(m, dir).Where(x => x.App == null).ToList();
            bool mudou = false;
            foreach (var nf in novas)
            {
                if (!todas.Any(x => string.Equals(x.G.Nome, nf.G.Nome, StringComparison.OrdinalIgnoreCase) ||
                                    (!string.IsNullOrEmpty(nf.Id) && x.Id == nf.Id)))
                {
                    todas.Add(nf);
                    mudou = true;
                }
            }
            if (mudou)
            {
                Gosto.Marcar(todas, Gosto.Ler(dir));
                Rearrumar(fichas.Count > 0 && sel < fichas.Count ? fichas[sel] : null);
            }
        }
        catch (Exception)
        {
        }
    }
    void ApagarColecao(Colecao c)
    {
        Painel("colapagar", string.Format(Idioma.T("Apagar a coleção {0}?"), c.Nome),
               "Os jogos continuam na Biblioteca.");
        Por("Não apagar", () => VerColecoes(colJogo, colVolta), "Desfazer");
        Por("Apagar",
            () =>
            {
                colecoes.Remove(c);
                if (string.Equals(pg.Grupo, c.Nome, StringComparison.CurrentCultureIgnoreCase))
                    PorGrupo("");
                if (filtro >= Livro.FILTROS.Length)
                {
                    filtro = 0;
                    livro = 0;
                }
                MudouColecao();
                VerColecoes(colJogo, colVolta);
            },
            "Fechar");
        PeDoPainel();
        Marcar();
    }
    bool NasColecoes(Tecla t)
    {
        if (modo == "colapagar" && t == Tecla.Voltar)
        {
            Toque.Tocar("voltar");
            VerColecoes(colJogo, colVolta);
            return true;
        }
        if (modo != "colecoes")
            return false;
        if (t == Tecla.Voltar)
        {
            Toque.Tocar("voltar");
            var v = colVolta;
            if (v == null)
                Fechar();
            else
                v();
            return true;
        }
        if (t == Tecla.Quadrado)
        {
            if (opcao < colecoes.Count)
            {
                Toque.Tocar("abrir");
                ApagarColecao(colecoes[opcao]);
            }
            else
                Toque.Tocar("limite");
            return true;
        }
        return false;
    }

    // ---- Quais jogos ficam na fileira da tela inicial: todos, favoritos ou uma colecao.
    List<string> Grupos()
    {
        return new[] { "", "*" }.Concat(colecoes.Select(c => c.Nome)).ToList();
    }
    string NomeGrupo()
    {
        return pg.Grupo == "" ? "Todos" : pg.Grupo == "*" ? "Favoritos" : pg.Grupo;
    }
    void PorGrupo(string g)
    {
        pg.Grupo = g;
        if (!pg.Guardar(dir))
            Falhou("Não consegui guardar a escolha.");
        if (fichas.Count > 0)
            Rearrumar(fichas[sel]);
        MontarGruposCasa();
    }
    bool GrupoVazio()
    {
        return pg.Grupo != "" && Colecao.Do(todas, pg.Grupo, colecoes) == todas;
    }
    // Fora da fileira por causa do grupo escolhido, aberto pela Biblioteca.
    void VerForaDoGrupo(Ficha f)
    {
        Painel("livro", f.G.Titulo, "A tela inicial mostra só uma parte dos jogos.");
        Por("Jogar",
            () =>
            {
                SairApps();
                Jogar(f);
            },
            "Jogar");
        Por("Mostrar todos na tela inicial",
            () =>
            {
                PorGrupo("");
                andar = 1;
                SairApps();
                Ir(Math.Max(0, fichas.IndexOf(f)));
            },
            "Console");
        Por("Coleções", () => VerColecoes(f.G.Titulo, () => VerForaDoGrupo(f)), "Estrela");
        PeDoPainel();
        Marcar();
    }
}
