// Otimizacao maxima em todos os jogos: a pessoa liga uma vez e o app cuida dos jogos de hoje e dos que ela
// instalar depois. Vem desligado. So trabalha sem jogo aberto, nunca mexe em jogo online e desfaz sozinho se
// um jogo fechar por causa disso.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

static class Todos
{
    // Como ficou cada jogo: feito (quadros criados), graficos, online, nada, nao (a pessoa tirou), caiu
    // (fechou sozinho), sobra (ja passa da tela), loja e erro (tenta de novo).
    static readonly object trava = new object();
    static readonly string[] DEVOLVE = { "feito", "certo", "graficos" };
    static string Arq(string dir, string f)
    {
        return Path.Combine(Mapa.Teste ?? dir, "nivel", f);
    }
    public static bool Ligado(string dir)
    {
        try
        {
            var f = Arq(dir, "_todos.ini");
            return File.Exists(f) && File.ReadAllText(f).Trim() == "sim";
        }
        catch (IOException)
        {
            return false;
        }
    }
    public static void PorLigado(string dir, bool v)
    {
        var f = Arq(dir, "_todos.ini");
        Directory.CreateDirectory(Path.GetDirectoryName(f));
        File.WriteAllText(f, v ? "sim" : "nao");
    }
    static List<string[]> Ler(string dir)
    {
        try
        {
            var f = Arq(dir, "_todos.tsv");
            return File.Exists(f) ? File.ReadAllLines(f, Encoding.UTF8)
                                        .Select(x => x.Split('\t'))
                                        .Where(x => x.Length == 4)
                                        .ToList()
                                  : new List<string[]>();
        }
        catch (IOException)
        {
            return new List<string[]>();
        }
    }
    public static string Estado(string dir, string jogo)
    {
        lock (trava)
        {
            var x = Ler(dir).FirstOrDefault(y => y[0] == jogo);
            return x == null ? "" : x[1];
        }
    }
    public static void Marcar(string dir, string jogo, string estado, string marca = "", string tela = "")
    {
        lock (trava)
        {
            var l = Ler(dir);
            var v = l.FirstOrDefault(x => x[0] == jogo);
            l.RemoveAll(x => x[0] == jogo);
            if (v != null && marca == "")
                marca = v[2];
            if (v != null && tela == "")
                tela = v[3];
            if (estado != "")
                l.Add(new[] { jogo, estado, marca, tela });
            var f = Arq(dir, "_todos.tsv");
            Directory.CreateDirectory(Path.GetDirectoryName(f));
            File.WriteAllLines(f, l.Select(x => string.Join("\t", x)).ToArray(), Encoding.UTF8);
        }
    }
    // A pessoa escolheu outra coisa num jogo: o app respeita e nao volta nele.
    public static void Largar(string dir, string jogo)
    {
        if (Ligado(dir) || Estado(dir, jogo) != "")
            Marcar(dir, jogo, "nao");
    }
    public static int[] Contar(string dir)
    {
        var l = Ler(dir);
        return new[] { l.Count(x => x[1] == "feito" || x[1] == "certo"), l.Count(x => x[1] == "graficos"),
                       l.Count(x => x[1] == "online") };
    }

    // O "b" muda quando o app aprende um caminho novo: os jogos que ficaram sem quadros criados sao olhados
    // de novo.
    static string Marca(string pasta, Jogo g)
    {
        try
        {
            var p = pasta ?? g.Arquivo;
            return string.IsNullOrEmpty(p) ? "-"
                   : Directory.Exists(p)   ? Directory.GetLastWriteTimeUtc(p).Ticks + "b"
                                           : "-";
        }
        catch (IOException)
        {
            return "-";
        }
        catch (UnauthorizedAccessException)
        {
            return "-";
        }
    }
    public static string TelaDo(Jogo g)
    {
        return Troca.Conectadas().Contains(g.Casa) ? g.Casa : Tela.Atual() ?? g.Casa;
    }
    static JogoUnreal Un(Jogo g, string pasta)
    {
        return string.IsNullOrEmpty(g.Arquivo) ? Otimo.DaUnreal(pasta) : null;
    }
    // So olha de novo se o jogo mudou de versao, ou se da outra vez faltou internet.
    public static bool Olha(string estado, string marca, string agora)
    {
        if (estado == "")
            return true;
        if (estado == "loja" || estado == "erro")
            return true;
        return (estado == "nada" || estado == "graficos" || estado == "online") && marca != agora;
    }

    // Uma passada por todos os jogos. pode() diz se ainda da para trabalhar: sem jogo aberto e com o app no
    // ar.
    public static int Passar(string dir, List<Jogo> jogos, Func<bool> pode,
                             Func<Jogo, string, NivelConsole.Caso> olhar, Action<string> log)
    {
        int fez = 0;
        foreach (var g in jogos)
        {
            if (!pode() || !Ligado(dir))
                break;
            if (NivelConsole.Ligado(dir, g.Nome))
                continue;
            string pasta = null, tela = null, marca = "-";
            bool pos = false;
            JogoUnreal u = null;
            try
            {
                pasta = NivelConsole.PastaDo(g);
                if (pasta == null && (string.IsNullOrEmpty(g.Arquivo) || !File.Exists(g.Arquivo)))
                    continue;
                marca = Marca(pasta, g);
                string[] v;
                lock (trava) v = Ler(dir).FirstOrDefault(x => x[0] == g.Nome);
                if (v != null && !Olha(v[1], v[2], marca))
                    continue;
                tela = TelaDo(g);
                if (Mapa.Protegido(g.Nome, pasta))
                {
                    Marcar(dir, g.Nome, "online", marca, tela);
                    continue;
                }
                var esc = Otimo.Escolhido(dir, g.Nome, tela);
                if (esc == "rapido" && (v == null || v[1] != "graficos"))
                {
                    Marcar(dir, g.Nome, "nao", marca, tela);
                    continue;
                } // ja tem uma escolha da pessoa
                var c = olhar(g, pasta);
                if (c.Tipo == "online" || c.Tipo == "loja")
                {
                    Marcar(dir, g.Nome, c.Tipo, marca, tela);
                    continue;
                }
                u = Un(g, pasta);
                bool mexe = Otimo.Planejar(dir, g, u, tela, "imagem").Mexe;
                if (!c.Serve && (!mexe || esc != ""))
                {
                    Marcar(dir, g.Nome, v != null && v[1] == "graficos" ? "graficos" : "nada", marca, tela);
                    continue;
                }
                if (!pode())
                    break;
                pos = true;
                if (c.Serve)
                {
                    NivelConsole.Fazer(dir, g, u, tela, c, NivelConsole.AUTO,
                                       s =>
                                       {});
                    Marcar(dir, g.Nome, "feito", Marca(pasta, g), tela);
                }
                else
                {
                    Otimo.Aplicar(dir, g, u, tela, "imagem");
                    Marcar(dir, g.Nome, "graficos", Marca(pasta, g), tela);
                }
                fez++;
                log("Otimizacao maxima em todos: " + g.Nome + ", " + (c.Serve ? c.Tipo : "graficos"));
            }
            catch (Exception x)
            {
                log("AVISO nivel console em " + g.Nome + ": " + x.Message);
                try
                {
                    Marcar(dir, g.Nome, pos && !(x is System.Net.WebException) ? "nada" : "erro", marca,
                           tela ?? "");
                }
                catch (IOException)
                {
                }
            }
        }
        return fez;
    }
    public static void Devolver(string dir, Jogo g, string estado)
    {
        string t;
        lock (trava)
        {
            var v = Ler(dir).FirstOrDefault(x => x[0] == g.Nome);
            t = v == null || v[3] == "" ? TelaDo(g) : v[3];
        }
        var pasta = NivelConsole.PastaDo(g);
        NivelConsole.Desfazer(dir, g, Un(g, pasta), t);
        Marcar(dir, g.Nome, estado);
    }
    // Devolve so o que esta opcao mudou. O que a pessoa ligou por conta propria fica.
    public static int DevolverTodos(string dir, List<Jogo> jogos, Func<Jogo, bool> aberto)
    {
        PorLigado(dir, false);
        int faltou = 0;
        foreach (var x in Ler(dir))
        {
            if (!DEVOLVE.Contains(x[1]))
            {
                Marcar(dir, x[0], "");
                continue;
            }
            var g = jogos.FirstOrDefault(y => y.Nome == x[0]);
            if (g == null)
            {
                if (NivelConsole.Ligado(dir, x[0]))
                    NivelConsole.Tirar(dir, x[0]);
                Marcar(dir, x[0], "");
                continue;
            }
            if (aberto(g))
            {
                faltou++;
                continue;
            }
            try
            {
                Devolver(dir, g, "");
            }
            catch (IOException)
            {
                faltou++;
            }
            catch (UnauthorizedAccessException)
            {
                faltou++;
            }
        }
        return faltou;
    }

    // ---- Depois de cada partida
    // fechou: o Windows anotou que o programa do jogo parou de funcionar. Sem anotacao, uma primeira partida
    // de segundos tambem conta como falha.
    public static string Depois(string estado, bool fechou, double segundos, double reais, int hz)
    {
        if (estado == "feito" && (fechou && segundos < 900 || segundos < 25))
            return "caiu";
        if (estado == "certo" && fechou && segundos < 120)
            return "caiu";
        if ((estado == "feito" || estado == "certo") && reais >= hz * 1.1)
            return "sobra";
        return estado == "feito" && segundos >= 180 ? "certo" : null;
    }
    public static bool Fechou(string pasta, DateTime desde)
    {
        if (string.IsNullOrEmpty(pasta))
            return false;
        try
        {
            using (var l = new EventLog("Application")) for (int i = l.Entries.Count - 1, n = 0;
                                                             i >= 0 && n < 400; i--, n++)
            {
                var e = l.Entries[i];
                if (e.TimeGenerated < desde)
                    break;
                if (e.Source == "Application Error" &&
                    e.ReplacementStrings.Any(s => s.StartsWith(pasta, StringComparison.OrdinalIgnoreCase) &&
                                                  s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)))
                    return true;
            }
        }
        catch (Exception)
        {
        }
        return false;
    }
    // Devolve o aviso para a pessoa, ou null.
    public static string[] Fim(string dir, Jogo g, DateTime desde, DateTime ate, double reais, int hz)
    {
        var e = Estado(dir, g.Nome);
        if (e != "feito" && e != "certo" || !NivelConsole.Ligado(dir, g.Nome))
            return null;
        var r = Depois(e, Fechou(NivelConsole.PastaDo(g), desde), (ate - desde).TotalSeconds, reais, hz);
        if (r == null)
            return null;
        if (r == "certo")
        {
            Marcar(dir, g.Nome, r);
            return null;
        }
        Devolver(dir, g, r);
        return r == "caiu"
                   ? new[] { "Desfiz a otimização máxima neste jogo",
                             "Ele fechou logo depois do ajuste. Os arquivos originais voltaram." }
                   : new[] {
                         "Este jogo não precisa criar quadros",
                         "Ele já passa do que a sua tela mostra. Tirei para o controle responder antes."
                     };
    }

    public static IEnumerable<string> Testar(string d)
    {
        var antes = Mapa.Teste;
        Mapa.Teste = null;
        var o = new List<string>();
        Func<string, bool, string> r = (n, c) => (c ? "PASSOU  " : "FALHOU  ") + "todos: " + n;
        d = Path.Combine(d, "todos");
        Directory.CreateDirectory(d);
        try
        {
            o.Add(r("vem desligado", !Ligado(d)));
            int olhou = 0;
            string ini = Path.Combine(d, "a.ini");
            File.WriteAllText(ini, "x");
            var js = new List<Jogo>();
            foreach (var n in new[] { "JA", "JB", "JC" })
            {
                var p = Path.Combine(d, n);
                Directory.CreateDirectory(p);
                File.WriteAllText(Path.Combine(p, n + ".exe"), "x");
                js.Add(new Jogo(n, "") { Titulo = n, Abrir = Path.Combine(p, n + ".exe") });
            }
            Func<Jogo, string, NivelConsole.Caso> olhar = (g, p) =>
            {
                olhou++;
                if (g.Nome == "JC")
                    return new NivelConsole.Caso { Tipo = "loja" };
                if (g.Nome == "JB")
                    return new NivelConsole.Caso { Tipo = "online" };
                File.WriteAllText(Path.Combine(p, "dlss-enabler.ini"), "MFGOverrideMode=0\r\n");
                return new NivelConsole.Caso { Tipo = "outro", Pasta = p, Exe = g.Abrir };
            };
            o.Add(r("desligado nao toca em nada", Passar(d, js, () => true, olhar,
                                                         s =>
                                                         {}) == 0 &&
                                                      olhou == 0));
            PorLigado(d, true);
            o.Add(r("com jogo aberto espera", Passar(d, js, () => false, olhar,
                                                     s =>
                                                     {}) == 0 &&
                                                  olhou == 0));
            int fez = Passar(d, js, () => true, olhar,
                             s =>
                             {});
            o.Add(r("faz no offline e pula o online",
                    fez == 1 && NivelConsole.Ligado(d, "JA") && !NivelConsole.Ligado(d, "JB") &&
                        Estado(d, "JA") == "feito" && Estado(d, "JB") == "online" && Contar(d)[0] == 1));
            olhou = 0;
            Passar(d, js, () => true, olhar,
                   s =>
                   {});
            o.Add(r("so olha de novo o que faltou conferir", olhou == 1));
            o.Add(r("fechou sozinho desfaz", Depois("feito", true, 300, 0, 60) == "caiu" &&
                                                 Depois("feito", false, 9, 0, 60) == "caiu" &&
                                                 Depois("certo", false, 9, 0, 60) == null &&
                                                 Depois("nao", true, 9, 0, 60) == null));
            o.Add(r("sobra quadro na tela tira", Depois("certo", false, 600, 111, 60) == "sobra" &&
                                                     Depois("feito", false, 600, 44, 60) == "certo"));
            Fim(d, js[0], DateTime.Now, DateTime.Now.AddSeconds(5), 0, 60);
            o.Add(r("desfez e nao tenta de novo",
                    !NivelConsole.Ligado(d, "JA") && Estado(d, "JA") == "caiu" &&
                        File.ReadAllText(Path.Combine(d, "JA", "dlss-enabler.ini")).Contains("=0") &&
                        Passar(d, js, () => true, olhar,
                               s =>
                               {}) == 0));
            Marcar(d, "JA", "");
            Passar(d, js, () => true, olhar,
                   s =>
                   {});
            Largar(d, "JB");
            int f = DevolverTodos(d, js, g => false);
            o.Add(r("devolver todos limpa e desliga",
                    f == 0 && !Ligado(d) && !NivelConsole.Ligado(d, "JA") && Ler(d).Count == 0));
        }
        finally
        {
            Mapa.Teste = antes;
        }
        return o;
    }
}

partial class Inicio
{
    bool fazTodos;
    List<Jogo> TodosJogos()
    {
        return Programa.Lista()
            .Concat(Programa.Instalados().Select(
                j => new Jogo(j.Nome, "") { Titulo = j.Titulo ?? j.Nome, Abrir = j.Abrir }))
            .GroupBy(x => x.Nome)
            .Select(x => x.First())
            .ToList();
    }
    void VerTodos(string feito = null)
    {
        Toque.Tocar("abrir");
        bool lig = Todos.Ligado(dir);
        var c = Todos.Contar(dir);
        Painel("todos", "Otimização máxima em todos", Maquina.Atual.Resumo);
        if (feito != null)
            Frase(feito, 21, System.Windows.FontWeights.SemiBold, 1, 20);
        if (!lig)
        {
            Frase("Você liga uma vez e o app ajusta cada jogo offline para as suas peças: os que você tem " +
                  "e os que instalar depois.",
                  21, System.Windows.FontWeights.Normal, 0.85, 14);
            Frase("Jogo online fica como está. Se um jogo fechar sozinho por causa disso, o app desfaz. " +
                  "Pode dar falha na imagem em alguns jogos. O gerador de quadros é o MFG-Unlocker, de " +
                  "dashdogy, baixado da página dele no GitHub.",
                  18, System.Windows.FontWeights.Normal, 0.62, 22);
        }
        else
        {
            if (feito == null)
                Frase("Ligado. O app trabalha quando não há jogo aberto.", 21,
                      System.Windows.FontWeights.Normal, 0.85, 14);
            if (c.Sum() > 0)
                Frase(
                    string.Format(
                        Idioma.T("Com quadros criados: {0}  ·  Só gráficos: {1}  ·  Online, sem mexer: {2}"),
                        c[0], c[1], c[2]),
                    20, System.Windows.FontWeights.SemiBold, 0.95, 22);
        }
        if (!lig)
        {
            Por("Ligar em todos os jogos",
                () =>
                {
                    try
                    {
                        Todos.PorLigado(dir, true);
                        VerTodos("Ligado. Pode sair desta tela, o app vai ajustando os jogos.");
                    }
                    catch (System.IO.IOException x)
                    {
                        VerTodos(NivelConsole.Erro(x));
                    }
                },
                "Turbo", "Só os offline. Você pode voltar atrás quando quiser");
            Por("Agora não", () => Fechar(), "Desfazer");
        }
        else
            Por("Parar de ajustar jogos novos",
                () =>
                {
                    try
                    {
                        Todos.PorLigado(dir, false);
                        VerTodos("Desligado. Os jogos já ajustados ficam como estão.");
                    }
                    catch (System.IO.IOException x)
                    {
                        VerTodos(NivelConsole.Erro(x));
                    }
                },
                "Desfazer");
        if (Mapa.Teste == null)
        {
            Action<string, string> lote = (modoOtimo, rotulo) =>
            {
                if (fazTodos)
                    return;
                fazTodos = true;
                Painel("todos", "Otimizando biblioteca (" + rotulo + ")", "Um instante.");
                Marcar();
                var telaAtual = Tela.Atual() ?? Tela.Grande.Id;
                var lista = fichas.ToList();
                new Thread(() =>
                           {
                               int okN = 0, pulou = 0;
                               try
                               {
                                   var h = Programa.Processos();
                                   foreach (var fi in lista)
                                   {
                                       var gg = fi.G;
                                       if (gg == null || Programa.Aberto(gg, h))
                                       {
                                           pulou++;
                                           continue;
                                       }
                                       var pastaF = PastaDe(fi);
                                       var uu = string.IsNullOrEmpty(gg.Arquivo) ? Otimo.DaUnreal(pastaF) : null;
                                       var pl = Otimo.Planejar(dir, gg, uu, telaAtual, modoOtimo);
                                       if (pl.Mexe)
                                       {
                                           try
                                           {
                                               Otimo.Aplicar(dir, gg, uu, telaAtual, modoOtimo);
                                               GpuWindows.ForcarDedicada(dir, gg.Nome, pastaF);
                                               okN++;
                                           }
                                           catch (Exception)
                                           {
                                           }
                                       }
                                       else if (GpuWindows.ForcarDedicada(dir, gg.Nome, pastaF))
                                           okN++;
                                   }
                               }
                               catch (Exception)
                               {
                               }
                               Dispatcher.BeginInvoke((Action)(() =>
                                                               {
                                                                   fazTodos = false;
                                                                   if (modo == "todos")
                                                                       VerTodos(
                                                                           okN + (okN == 1 ? " jogo otimizado (" : " jogos otimizados (") +
                                                                           rotulo + ")" +
                                                                           (pulou > 0 ? " · " + pulou + " aberto(s)/pulado(s)" : "") + ".");
                                                               }));
                           }) { IsBackground = true }
                    .Start();
            };
            Por("Otimizar biblioteca agora (Resposta rápida)", () => lote("rapido", "Resposta rápida"),
                "Medidor", "Aplica FPS alto, resolução da tela atual e GPU dedicada em todos os jogos");
            Por("Otimizar biblioteca agora (Imagem bonita)", () => lote("imagem", "Imagem bonita"),
                "Tela", "Aplica máxima nitidez da tela atual e GPU dedicada em todos os jogos");
        }
        if (c[0] + c[1] > 0)
            Por("Devolver todos os jogos",
                () =>
                {
                    if (fazTodos)
                        return;
                    fazTodos = true;
                    Painel("todos", "Devolvendo", "Um instante.");
                    Marcar();
                    new Thread(() =>
                               {
                                   string s;
                                   try
                                   {
                                       var h = Programa.Processos();
                                       int n =
                                           Todos.DevolverTodos(dir, TodosJogos(), g => Programa.Aberto(g, h));
                                       s = n == 0 ? "Todos voltaram a ser como eram."
                                                  : "Um jogo está aberto. Feche e devolva de novo.";
                                   }
                                   catch (Exception x)
                                   {
                                       s = NivelConsole.Erro(x);
                                   }
                                   Dispatcher.BeginInvoke((Action)(() =>
                                                                   {
                                                                       fazTodos = false;
                                                                       if (modo == "todos")
                                                                           VerTodos(s);
                                                                   }));
                               }) { IsBackground = true }
                        .Start();
                },
                "Baixar", "Desliga e põe os arquivos originais de volta");
        PeDoPainel();
        Marcar();
    }
}
