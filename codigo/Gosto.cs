// A tela inicial do jeito da pessoa: favoritos vem primeiro e jogos escondidos ficam so na Biblioteca. E o
// aviso de pausa durante o jogo.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

static class Gosto
{
    static string Arq(string dir)
    {
        return Path.Combine(dir, "gosto.txt");
    }
    // Nome do jogo -> "fav" ou "fora".
    public static Dictionary<string, string> Ler(string dir)
    {
        var r = new Dictionary<string, string>();
        try
        {
            if (File.Exists(Arq(dir)))
                foreach (var p in File.ReadAllLines(Arq(dir), Encoding.UTF8).Select(x => x.Split('\t')))
                    if (p.Length == 2 && p[1] != "" && (p[0] == "fav" || p[0] == "fora"))
                        r[p[1]] = p[0];
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return r;
    }
    public static bool Guardar(string dir, string nome, string que)
    {
        var r = Ler(dir);
        if (que == null)
            r.Remove(nome);
        else
            r[nome] = que;
        try
        {
            File.WriteAllLines(Arq(dir), r.Select(x => x.Value + "\t" + x.Key).ToArray(), Encoding.UTF8);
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
    public static void Marcar(IEnumerable<Ficha> l, Dictionary<string, string> g)
    {
        foreach (var f in l)
        {
            string q;
            g.TryGetValue(f.G.Nome, out q);
            f.Fav = q == "fav";
            f.Fora = q == "fora";
        }
    }
    // Favoritos na frente, cada grupo do jogado ha pouco para o antigo. Tudo escondido nao vale: a tela
    // ficaria vazia.
    public static List<Ficha> Ordenar(List<Ficha> l)
    {
        var v = l.Where(f => !f.Fora).ToList();
        if (v.Count == 0)
            v = l;
        return v.Where(f => f.Fav).Concat(v.Where(f => !f.Fav)).ToList();
    }

    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var d = Path.Combine(pasta, "gosto_teste");
        Directory.CreateDirectory(d);
        try
        {
            File.Delete(Arq(d));
        }
        catch (IOException)
        {
        }
        Func<string, Ficha> f = n => new Ficha { G = new Jogo(n, "") { Titulo = n } };
        var l = new List<Ficha> { f("a"), f("b"), f("ç"), f("d") };
        Guardar(d, "ç", "fav");
        Guardar(d, "a", "fora");
        Guardar(d, "d", "fav");
        Guardar(d, "d", null);
        Marcar(l, Ler(d));
        yield return r("favoritos: na frente, e o escondido sai da tela inicial",
                       string.Join("", Ordenar(l).Select(x => x.G.Nome)) == "çbd");
        foreach (var x in l)
        {
            x.Fav = false;
            x.Fora = true;
        }
        yield return r("favoritos: nunca deixa a tela inicial vazia", Ordenar(l).Count == 4);
        l[0].Fora = false;
        l[1].Fora = false;
        l[1].Fav = true;
        var b0 = Livro.Juntar(l, new Titulo[0]);
        yield return r("biblioteca: filtros de favoritos e escondidos",
                       Livro.Ver(b0, 0, "").Count == 4 && Livro.Ver(b0, 4, "").Single().Nome == "b" &&
                           Livro.Ver(b0, 5, "").Count == 2);
        Pausa.Por(d, 60);
        int dito = 0;
        bool cedo = Pausa.Hora(d, 59, ref dito), um = Pausa.Hora(d, 60, ref dito),
             rep = Pausa.Hora(d, 61, ref dito), dois = Pausa.Hora(d, 125, ref dito);
        Pausa.Por(d, 0);
        int z = 0;
        yield return r("pausa: avisa uma vez por periodo e respeita o desligado",
                       !cedo && um && !rep && dois && !Pausa.Hora(d, 600, ref z));
    }
}

static class Pausa
{
    public static readonly int[] TEMPOS = { 0, 60, 120, 180 };
    static string Arq(string dir)
    {
        return Path.Combine(dir, "pausa.txt");
    }
    public static int Ler(string dir)
    {
        int v;
        try
        {
            return File.Exists(Arq(dir)) && int.TryParse(File.ReadAllText(Arq(dir)).Trim(), out v) &&
                           TEMPOS.Contains(v)
                       ? v
                       : 0;
        }
        catch (IOException)
        {
            return 0;
        }
        catch (UnauthorizedAccessException)
        {
            return 0;
        }
    }
    public static void Por(string dir, int v)
    {
        try
        {
            File.WriteAllText(Arq(dir), v.ToString());
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    public static string Nome(int v)
    {
        return v == 0     ? "Desligado"
               : v == 60  ? "A cada 1 hora"
               : v == 120 ? "A cada 2 horas"
                          : "A cada 3 horas";
    }
    public static bool Hora(string dir, int min, ref int dito)
    {
        int c = Ler(dir);
        if (c == 0)
            return false;
        int k = min / c * c;
        if (k <= dito)
            return false;
        dito = k;
        return true;
    }
    public static string Frase(int min)
    {
        return string.Format(Idioma.T("{0} de jogo. Que tal uma pausa?"), Ficha.Tempo(min));
    }
}

partial class Inicio
{
    List<Ficha> todas; // tambem os escondidos
    void MontarCapas()
    {
        for (int i = 0; i < fichas.Count; i++)
        {
            var c = NovaCapa(fichas[i]);
            int k = i;
            c.G.MouseLeftButtonUp += (s, e) =>
            {
                if (modo != "")
                    return;
                if (andar != 1)
                    Mudar(1);
                if (sel == k)
                    Usar(Tecla.Ok);
                else
                    Ir(k);
            };
            c.MX = new Mola { X = Lugar(i, 0), Alvo = Lugar(i, 0), Por = v => c.T.X = v };
            c.ME = new Mola { X = LARG / LARGA, Alvo = LARG / LARGA, Escala = 1,
                              Por = v => c.E.ScaleX = c.E.ScaleY = v };
            c.T.X = Lugar(i, 0);
            if (fichas[i].Fav)
                c.G.Children.Add(Selo("Estrela", 32));
            fila.Children.Add(c.G);
            capas.Add(c);
        }
    }
    static Border Selo(string des, double t)
    {
        var e = Desenho(des, t * 0.58);
        e.HorizontalAlignment = HorizontalAlignment.Center;
        e.VerticalAlignment = VerticalAlignment.Center;
        return new Border { Width = t,
                            Height = t,
                            CornerRadius = new CornerRadius(t / 2),
                            Background = new SolidColorBrush(Color.FromArgb(200, 28, 18, 16)),
                            Margin = new Thickness(10),
                            HorizontalAlignment = HorizontalAlignment.Right,
                            VerticalAlignment = VerticalAlignment.Top,
                            Child = e };
    }
    // Refaz a fileira na ordem nova, com o jogo escolhido ainda na mao.
    void Rearrumar(Ficha f)
    {
        int era = sel;
        var l = Gosto.Ordenar(Colecao.Do(todas, pg.Grupo, colecoes));
        fichas.Clear();
        fichas.AddRange(l);
        livros = null;
        leuLivros = DateTime.MinValue;
        fila.Children.Clear();
        capas.Clear();
        MontarCapas();
        fila.Children.Add(moldura);
        int k = fichas.IndexOf(f);
        Ir(k >= 0 ? k : Math.Min(era, fichas.Count - 1), true);
        MontarAcoes();
    }
    void Gostar(Ficha f, string que)
    {
        if (!Gosto.Guardar(dir, f.G.Nome, que))
        {
            Falhou("Não consegui guardar a escolha.");
            return;
        }
        f.Fav = que == "fav";
        f.Fora = que == "fora";
        Toque.Tocar("pronto");
        Rearrumar(f);
    }
    void VerGosto(Ficha f)
    {
        Toque.Tocar("abrir");
        Painel("gosto", f.G.Titulo, "Só muda o que aparece aqui. O jogo continua instalado.");
        Por(f.Fav ? "Tirar dos favoritos" : "Pôr nos favoritos",
            () =>
            {
                Gostar(f, f.Fav ? null : "fav");
                Fechar();
            },
            "Estrela", f.Fav ? "Volta para a ordem dos jogados há pouco" : "Fica no começo da tela inicial");
        if (todas.Count(x => !x.Fora) > 1)
            Por("Esconder da tela inicial",
                () =>
                {
                    Gostar(f, "fora");
                    Fechar();
                },
                "Escondido", "Continua na Biblioteca, em Escondidos");
        Por("Coleções", () => VerColecoes(f.G.Titulo, () => VerGosto(f)), "Mais",
            "Separe os jogos em grupos seus");
        PeDoPainel();
        Marcar();
    }
    // Escondido, aberto pela Biblioteca: jogar ou mostrar de novo.
    void VerEscondido(Ficha f)
    {
        Painel("livro", f.G.Titulo, "Escondido da tela inicial");
        Por("Mostrar na tela inicial",
            () =>
            {
                Gostar(f, null);
                andar = 1;
                SairApps();
            },
            "Escondido");
        Por("Jogar",
            () =>
            {
                SairApps();
                Jogar(f);
            },
            "Jogar");
        PeDoPainel();
        Marcar();
    }
}
