// Em qual tela o modo console e a janela do app abrem. Quem escolhe e a pessoa: a tela em uso, ou sempre a
// mesma. Ao sair, a imagem volta para onde estava.
using System;
using System.Collections.Generic;
using System.IO;

static class TelaConsole
{
    static string Arq(string dir, bool janela)
    {
        return Path.Combine(Mapa.Teste ?? dir, janela ? "tela_janela.txt" : "tela_console.txt");
    }
    // "" = a tela em uso
    public static string Ler(string dir, bool janela = false)
    {
        try
        {
            var a = Arq(dir, janela);
            return File.Exists(a) ? File.ReadAllText(a).Trim() : "";
        }
        catch (IOException)
        {
            return "";
        }
    }
    public static bool Gravar(string dir, string id, bool janela = false)
    {
        try
        {
            File.WriteAllText(Arq(dir, janela), id ?? "");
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
    public static string[] Opcoes()
    {
        return Tela.Uma ? new[] { "" } : new[] { "", Tela.TV, Tela.LG };
    }
    public static string Nome(string id)
    {
        return id == "" || Tela.De(id) == null ? "Tela em uso" : Tela.NomeDe(id);
    }
    public static string Rodar(string id, int d, string[] o)
    {
        int i = Math.Max(0, Array.IndexOf(o, id));
        return o[((i + d) % o.Length + o.Length) % o.Length];
    }
    // Para onde levar a imagem agora: null = ja esta certo, ou a tela escolhida esta desconectada.
    public static string Destino(string quer, string atual, ICollection<string> conectadas)
    {
        return string.IsNullOrEmpty(quer) || quer == atual || !conectadas.Contains(quer) ? null : quer;
    }
    // So devolve se ninguem mudou de tela enquanto o console estava aberto.
    public static bool Devolve(string antes, string levou, string atual, bool console, bool jogo)
    {
        return antes != null && !console && !jogo && atual == levou && antes != levou;
    }
    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var c = new[] { "A", "B" };
        var o = new[] { "", "A", "B" };
        yield return r("tela do console: so muda quando precisa e a tela existe",
                       Destino("", "A", c) == null && Destino("A", "A", c) == null &&
                           Destino("B", "A", c) == "B" && Destino("C", "A", c) == null);
        yield return r("tela do console: devolve ao sair, menos com jogo aberto ou se a pessoa mudou",
                       Devolve("A", "B", "B", false, false) && !Devolve("A", "B", "B", true, false) &&
                           !Devolve("A", "B", "B", false, true) && !Devolve("A", "B", "A", false, false) &&
                           !Devolve(null, "B", "B", false, false));
        yield return r("tela do console: a escolha da a volta nos dois sentidos",
                       Rodar("", 1, o) == "A" && Rodar("B", 1, o) == "" && Rodar("", -1, o) == "B" &&
                           Rodar("sumiu", 1, o) == "A");
        var t = Mapa.Teste;
        Mapa.Teste = pasta;
        File.Delete(Arq(pasta, false));
        File.Delete(Arq(pasta, true));
        bool vazio = Ler(pasta) == "" && Ler(pasta, true) == "";
        Gravar(pasta, "B");
        bool leu = Ler(pasta) == "B" && Ler(pasta, true) == "";
        Gravar(pasta, "A", true);
        leu &= Ler(pasta) == "B" && Ler(pasta, true) == "A";
        File.Delete(Arq(pasta, false));
        File.Delete(Arq(pasta, true));
        Mapa.Teste = t;
        yield return r("tela do console: comeca na tela em uso e guarda a escolha, separada da janela",
                       vazio && leu);
    }
}
