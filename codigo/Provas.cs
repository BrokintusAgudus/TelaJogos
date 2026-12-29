// Cada ajuste automatico e uma aposta: anota como o jogo estava antes e deixa a partida seguinte julgar.
// Subiu e o FPS nao aguentou: desfaz e nao tenta de novo. Baixou e nao ajudou: devolve a qualidade.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

class Mudanca
{
    public string Id, De, Para, Nome;
}
class Prova : Mudanca
{
    public string Quem, Tela;
    public bool Subiu;
    public int Fps, Piores;
}
class Provas
{
    static readonly CultureInfo I = CultureInfo.InvariantCulture;
    readonly string arq, feitos;
    public Provas(string dir)
    {
        arq = Path.Combine(dir, "provas.txt");
        feitos = Path.Combine(dir, "ajustes.txt");
    }
    static string[] Linhas(string f)
    {
        try
        {
            return File.Exists(f) ? File.ReadAllLines(f, Encoding.UTF8) : new string[0];
        }
        catch (IOException)
        {
            return new string[0];
        }
    }
    public Prova De(string quem)
    {
        var p = Linhas(arq).Select(x => x.Split('\t')).LastOrDefault(x => x.Length == 9 && x[0] == quem);
        int f, w;
        if (p == null || !int.TryParse(p[7], out f) || !int.TryParse(p[8], out w))
            return null;
        return new Prova { Quem = p[0], Tela = p[1],         Id = p[2], De = p[3], Para = p[4],
                           Nome = p[5], Subiu = p[6] == "1", Fps = f,   Piores = w };
    }
    public void Tirar(string quem)
    {
        var l = Linhas(arq);
        if (l.Any(x => x.StartsWith(quem + "\t")))
            File.WriteAllLines(arq, l.Where(x => !x.StartsWith(quem + "\t")).ToArray(), Encoding.UTF8);
    }
    public void Por(Prova p)
    {
        Tirar(p.Quem);
        File.AppendAllText(
            arq,
            string.Join("\t", new[] { p.Quem, p.Tela, p.Id, p.De, p.Para, p.Nome, p.Subiu ? "1" : "0",
                                      p.Fps.ToString(I), p.Piores.ToString(I) }) +
                "\r\n",
            Encoding.UTF8);
    }
    public void Contar(string titulo, string texto)
    {
        File.AppendAllText(feitos,
                           DateTime.Now.ToString("dd/MM HH:mm", I) + "  " + titulo + ": " + texto + "\r\n",
                           Encoding.UTF8);
    }
    public string[] Feitos(int n)
    {
        return Linhas(feitos).Where(x => x.Trim() != "").Reverse().Take(n).ToArray();
    }
    // null = ainda nao da para saber; true = fica; false = desfaz.
    public static bool? Julgar(Prova p, Registro r, int meta)
    {
        if (r == null || r.Tela != p.Tela || r.Min < 5 || meta <= 0)
            return null;
        bool abaixo = r.Fps < meta * 0.93 || r.Piores < meta * 0.6;
        if (p.Subiu)
            return !abaixo || r.Uso < 80; // caiu com a placa folgada: a culpa e de outra coisa
        return !abaixo || r.Fps >= p.Fps * 1.02 || r.Piores >= p.Piores * 1.05;
    }
}

static class Ajustador
{
    // Um passo depois da partida. Devolve titulo e texto do aviso, ou null se nada mudou.
    public static string[] Passo(Motor m, string dir, Jogo g, JogoUnreal u, string tela, Registro r, int rumo,
                                 int meta)
    {
        string quem = u != null ? "unreal-" + u.Nome : g.Nome + "|" + tela;
        var ps = new Provas(dir);
        var p = ps.De(quem);
        bool medido = r != null;
        if (p != null)
        {
            var fica = Provas.Julgar(p, r, meta);
            if (fica == null)
            {
                if (medido)
                    return null;
                ps.Tirar(quem);
            } // mediu pouco: espera outra partida antes de mexer de novo
            else
            {
                ps.Tirar(quem);
                string antes =
                    p.Fps + " para " + r.Fps + " FPS, piores momentos de " + p.Piores + " para " + r.Piores;
                if (fica == false)
                {
                    if (!(u != null ? Unreal.Desfazer(dir, u, p) : m.Desfazer(g, tela, p)))
                    {
                        m.Log(g.Nome + ": " + p.Id + " foi mudado no jogo, deixei como esta");
                        return null;
                    }
                    new Busca(dir).Barrar(quem, (p.Subiu ? "" : "baixar:") + p.Id + "=" + p.Para);
                    m.Log(g.Nome + ": desfiz " + p.Id + " " + p.Para + " -> " + p.De + " (" + antes + ")");
                    var x = (p.Subiu ? "subir " : "baixar ") + p.Nome +
                            (p.Subiu ? " pesou demais" : " não ajudou") + ", desfiz. Foi de " + antes + ".";
                    ps.Contar(g.Titulo, x);
                    return new[] { "Desfiz um ajuste em " + g.Titulo, char.ToUpper(x[0]) + x.Substring(1) };
                }
                m.Log(g.Nome + ": aprovado " + p.Id + "=" + p.Para + " (" + antes + ")");
                ps.Contar(g.Titulo, (p.Subiu ? "subir " : "baixar ") + p.Nome +
                                        " deu certo e ficou. Foi de " + antes + ".");
            }
        }
        if (rumo == 0)
            return null;
        bool sobe = rumo > 0;
        var t = u != null ? Unreal.Mexer(dir, u, sobe, medido) : m.Mexer(g, tela, sobe, medido);
        if (t == null)
            return null;
        if (u != null)
            m.Log(g.Nome + ": " + t.Id + " " + t.De + " -> " + t.Para);
        if (medido)
            ps.Por(new Prova { Quem = quem, Tela = r.Tela, Id = t.Id, De = t.De, Para = t.Para, Nome = t.Nome,
                               Subiu = sobe, Fps = r.Fps, Piores = r.Piores });
        return new[] { (sobe ? "Gráficos melhores em " : "Gráficos mais leves em ") + g.Titulo,
                       (sobe ? "Sobrou desempenho. Subi um pouco: "
                             : "O jogo pesou demais. Baixei um pouco: ") +
                           t.Nome +
                           (medido ? ". Se não compensar, eu desfaço depois da próxima partida."
                                   : ". Vale para a próxima vez.") };
    }

    // Joga muitas partidas de mentira num arquivo de mentira, com um custo conhecido por ajuste, e confere
    // onde ele para.
    public static string[] Testar(string pasta)
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
        int caso = 0;
        Func<string, Func<Dictionary<string, int>, double>, int, string[]> jogar = (ini, custo, partidas) =>
        { // custo em ms por quadro
            var d = Path.Combine(pasta, "prova" + caso++);
            Directory.CreateDirectory(d);
            var a = Path.Combine(d, "jogo.ini");
            File.WriteAllText(a, ini);
            var g = new Jogo("Falso", a, "falso")
                        .K("A", "^A=([^\r\n]*)")
                        .K("B", "^B=([^\r\n]*)")
                        .K("C", "^C=([^\r\n]*)")
                        .Degrau("A", "2", "1", "a")
                        .Degrau("B", "2", "1", "b")
                        .Degrau("C", "2", "1", "c")
                        .Degrau("A", "1", "0", "a")
                        .Degrau("B", "1", "0", "b")
                        .Degrau("C", "1", "0", "c")
                        .Info("Falso", "A");
            g.Limitado = v => true;
            var m = new Motor(d, new List<Jogo> { g });
            m.Passo(g, Tela.TV, false);
            var hist = new List<string>();
            for (int i = 0; i < partidas; i++)
            {
                var v = File.ReadAllLines(a)
                            .Where(x => x.Contains("="))
                            .ToDictionary(x => x.Split('=')[0], x => int.Parse(x.Split('=')[1]));
                double ms = custo(v);
                int fps = (int)Math.Min(60, 1000 / ms), uso = (int)Math.Min(99, ms * 6);
                hist.Add(string.Join("", v.Values.Select(x => x + "").ToArray()) + ":" + fps);
                var r = new Registro { Nome = "Falso", Titulo = "Falso",           Tela = Tela.TV, Min = 20,
                                       Fps = fps,      Piores = (int)(fps * 0.85), Uso = uso };
                Passo(m, d, g, null, Tela.TV, r, Medida.Decidir(fps, r.Piores, 60, uso, uso, 0.7), 60);
            }
            return hist.ToArray();
        };
        Func<string[], bool> parou = h => h.Skip(h.Length - 5).Distinct().Count() == 1;
        Func<string[], int> fim = h => int.Parse(h.Last().Split(':')[1]);
        var h1 = jogar("A=2\r\nB=2\r\nC=2\r\n", v => 9 + v["A"] * 2.5 + v["B"] * 2.5 + v["C"] * 2, 20);
        ok("prova: jogo pesado chega em 60 FPS e para", fim(h1) >= 58 && parou(h1));
        var h2 = jogar("A=2\r\nB=2\r\nC=2\r\n", v => 12 + v["B"] * 5 + v["A"] * 0 + v["C"] * 0.2, 20);
        ok("prova: ajuste que nao ajuda volta para a qualidade alta",
           fim(h2) >= 56 && parou(h2) && h2.Last()[0] == '2');
        var h3 = jogar("A=0\r\nB=0\r\nC=0\r\n", v => 8 + v["A"] * 1 + v["B"] * 12 + v["C"] * 1, 30);
        ok("prova: com folga sobe, desfaz so o que pesou e nao repete",
           fim(h3) >= 58 && parou(h3) && h3.Last()[0] != '0' && h3.Last()[1] == '0' &&
               h3.Count(x => x[1] == '1') == 1);
        var p = new Prova { Quem = "q", Tela = "T",   Id = "A", De = "1",   Para = "2",
                            Nome = "a", Subiu = true, Fps = 60, Piores = 55 };
        Func<string, int, int, int, bool?> jg = (t, min, fps, uso) => Provas.Julgar(
            p, new Registro { Tela = t, Min = min, Fps = fps, Piores = fps * 8 / 10, Uso = uso }, 60);
        ok("prova: partida curta ou em outra tela nao julga",
           jg("T", 3, 40, 99) == null && jg("X", 20, 40, 99) == null && Provas.Julgar(p, null, 60) == null);
        ok("prova: queda com placa folgada nao culpa o grafico",
           jg("T", 20, 40, 50) == true && jg("T", 20, 40, 97) == false && jg("T", 20, 60, 90) == true);
        var e = Path.Combine(pasta, "provaarq");
        Directory.CreateDirectory(e);
        var ps = new Provas(e);
        ps.Por(p);
        ps.Por(new Prova { Quem = "q2", Tela = "T", Id = "Z", De = "1", Para = "2", Nome = "z", Fps = 1,
                           Piores = 1 });
        var l = ps.De("q");
        ps.Tirar("q");
        ok("prova: anotacao vai e volta",
           l != null && l.Subiu && l.Fps == 60 && l.Para == "2" && ps.De("q") == null && ps.De("q2") != null);
        File.WriteAllText(Path.Combine(e, "provas.txt"), "lixo\r\nq\t1\t2\r\nq\tT\tA\t1\t2\ta\t1\tx\ty\r\n");
        ok("prova: anotacao estragada nao quebra", ps.De("q") == null);
        o.Add("caminho pesado: " + string.Join(" ", h1));
        o.Add("caminho inutil: " + string.Join(" ", h2));
        o.Add("caminho folga: " + string.Join(" ", h3));
        return o.ToArray();
    }
}
