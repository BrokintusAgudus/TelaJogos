// Preparo do PC ao ligar o modo console. A bandeja faz o trabalho e anota cada etapa; a tela de inicio le e
// mostra o que aconteceu de verdade.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

static class Preparo
{
    public const string FIM = "fim";
    static readonly object trava = new object();
    public static readonly string[][] Etapas = { new[] { "fundo", "Programas de fundo" },
                                                 new[] { "graficos", "Gráficos dos jogos" },
                                                 new[] { "espaco", "Memória da placa" },
                                                 new[] { "windows", "Windows" },
                                                 new[] { "placa", "Placa de vídeo" } };
    static string Arq(string dir)
    {
        return Path.Combine(dir, "preparo.txt");
    }
    static string Nao(string dir)
    {
        return Path.Combine(dir, "nao_mexer.txt");
    }
    public static void Comecar(string dir)
    {
        lock (trava)
        try
        {
            File.WriteAllText(Arq(dir), "");
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    public static void Por(string dir, string id, string texto, bool bom = true)
    {
        lock (trava)
        try
        {
            File.AppendAllText(Arq(dir), id + "\t" + texto + "\t" + (bom ? 1 : 0) + "\r\n", Encoding.UTF8);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    // id -> texto e se deu certo. Linha ainda sendo escrita fica para a proxima leitura.
    public static Dictionary<string, KeyValuePair<string, bool>> Ler(string dir)
    {
        var r = new Dictionary<string, KeyValuePair<string, bool>>();
        try
        {
            if (!File.Exists(Arq(dir)))
                return r;
            string t;
            using (var s = new FileStream(Arq(dir), FileMode.Open, FileAccess.Read,
                                          FileShare.ReadWrite)) using (var l =
                                                                           new StreamReader(s, Encoding.UTF8))
                t = l.ReadToEnd();
            int f = t.LastIndexOf('\n');
            if (f < 0)
                return r;
            foreach (var p in t.Substring(0, f)
                         .Split('\n')
                         .Select(x => x.Trim('\r', '\uFEFF').Split('\t'))
                         .Where(x => x.Length == 3))
                r[p[0]] = new KeyValuePair<string, bool>(p[1], p[2] == "1");
        }
        catch (IOException)
        {
        }
        return r;
    }
    // O que a pessoa desfez nao e refeito sozinho. Se ela mesma ajustar de novo, volta a valer.
    public static HashSet<string> Recusados(string dir)
    {
        try
        {
            if (File.Exists(Nao(dir)))
                return new HashSet<string>(File.ReadAllLines(Nao(dir)).Where(x => x != ""));
        }
        catch (IOException)
        {
        }
        return new HashSet<string>();
    }
    public static void Recusar(string dir, string id, bool sim)
    {
        var r = Recusados(dir);
        if (sim ? r.Add(id) : r.Remove(id))
            try
            {
                File.WriteAllLines(Nao(dir), r.ToArray());
            }
            catch (IOException)
            {
            }
    }

    // So correcoes seguras e com volta. Mudar os Hz da tela pede confirmacao, entao fica para a pagina Meu
    // PC. Devolve quantas fez e quantas nao deram.
    public static int[] Corrigir(string dir, IEnumerable<Ponto> l, Func<bool> parar, Action<string> log)
    {
        var nao = Recusados(dir);
        int fez = 0, falhou = 0;
        foreach (var p in l.Where(x => x.Corrigir != null && !x.Id.StartsWith("hz:") && !nao.Contains(x.Id)))
        {
            if (parar())
                break;
            bool foi = false;
            try
            {
                foi = Verifica.Corrigir(dir, p, log);
            }
            catch (Exception e)
            {
                log("ERRO no preparo, " + p.Id + ": " + e.Message);
            }
            if (foi)
                fez++;
            else
                falhou++;
        }
        return new[] { fez, falhou };
    }
    public static string Vez(int n)
    {
        return n == 0 ? "Nada pesando" : n == 1 ? "1 programa deu a vez" : n + " programas deram a vez";
    }
    public static string Graficos(int prontos, int faltam)
    {
        return prontos + faltam == 0 ? "Nada para ajustar"
               : faltam > 0   ? faltam + (faltam == 1 ? " jogo ainda a ajustar" : " jogos ainda a ajustar")
               : prontos == 1 ? "1 jogo pronto"
                              : prontos + " jogos prontos";
    }
    public static string Windows(int[] r)
    {
        return r[1] > 0   ? r[1] + (r[1] == 1 ? " ajuste não deu certo" : " ajustes não deram certo")
               : r[0] > 0 ? r[0] + (r[0] == 1 ? " ajuste feito agora" : " ajustes feitos agora")
                          : "Ajustes certos";
    }

    public static string[] Testar(string pasta)
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
        var d = Path.Combine(pasta, "preparo");
        Directory.CreateDirectory(d);
        ok("preparo: sem arquivo nao quebra", Ler(d).Count == 0);
        Comecar(d);
        Por(d, "fundo", "3 programas deram a vez");
        Por(d, "placa", "Atenção", false);
        File.AppendAllText(Arq(d), "windows\tpela met");
        var l = Ler(d);
        ok("preparo: etapas vao e voltam, e linha pela metade espera",
           l.Count == 2 && l["fundo"].Value && !l["placa"].Value && l["placa"].Key == "Atenção");
        Comecar(d);
        ok("preparo: comecar de novo limpa", Ler(d).Count == 0);
        int a = 0, b1 = 0, h = 0;
        Func<string, Func<string>, Ponto> pt = (id, f) =>
            new Ponto { Id = id, Nome = id, Texto = "", Corrigir = f };
        var ps = new[] { pt("bom",
                            () =>
                            {
                                a++;
                                return "0";
                            }),
                         pt("recusado",
                            () =>
                            {
                                b1++;
                                return "0";
                            }),
                         pt("hz:x",
                            () =>
                            {
                                h++;
                                return "60";
                            }),
                         pt("ruim", () => null), new Ponto { Id = "so aviso", Texto = "" } };
        Recusar(d, "recusado", true);
        var r = Corrigir(d, ps, () => false,
                         x =>
                         {});
        ok("preparo: corrige o que e seguro e conta o que falhou",
           a == 1 && r[0] == 1 && r[1] == 1 && Verifica.Feitas(d).ContainsKey("bom"));
        ok("preparo: nao refaz o que a pessoa desfez nem muda os Hz sozinho", b1 == 0 && h == 0);
        Recusar(d, "recusado", false);
        ok("preparo: ajustou de novo a mao, volta a valer", Recusados(d).Count == 0);
        ok("preparo: para se um jogo for aberto", Corrigir(d, ps, () => true,
                                                           x =>
                                                           {})[0] == 0 &&
                                                      a == 1);
        ok("preparo: textos", Vez(1) == "1 programa deu a vez" && Vez(25) == "25 programas deram a vez" &&
                                  Graficos(5, 0) == "5 jogos prontos" &&
                                  Graficos(4, 1) == "1 jogo ainda a ajustar" &&
                                  Windows(new[] { 0, 0 }) == "Ajustes certos" &&
                                  Windows(new[] { 2, 0 }) == "2 ajustes feitos agora");
        return o.ToArray();
    }
}
