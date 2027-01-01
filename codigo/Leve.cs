// Gastar pouco: o que ninguem ve nao anda, o controle parado e lido com calma, e a memoria que sobrou volta
// para o PC. E o mouse no modo console: aparece quando anda, a roda passa a lista e o botao direito volta.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

static class Memoria
{
    [DllImport("kernel32.dll")]
    static extern bool SetProcessWorkingSetSize(IntPtr p, IntPtr min, IntPtr max);
    [DllImport("kernel32.dll")]
    static extern IntPtr GetCurrentProcess();
    // dorme: este processo vai ficar parado por muito tempo (durante um jogo); as paginas dele podem sair da
    // frente.
    public static void Soltar(bool dorme)
    {
        ThreadPool.QueueUserWorkItem(
            _ => Agora(dorme));
    }
    public static void Agora(bool dorme)
    {
        if (!dorme)
        {
            GC.Collect(2, GCCollectionMode.Optimized, false);
            return;
        }
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        if (dorme)
            SetProcessWorkingSetSize(GetCurrentProcess(), new IntPtr(-1), new IntPtr(-1));
    }
}

partial class Inicio
{
    // ---- Animacoes sem fim: so andam com a pagina inicial na tela.
    readonly List<Clock> voltas = new List<Clock>();
    List<Clock> doZoom = new List<Clock>();
    bool vivendo = true;
    Clock Volta(IAnimatable e, DependencyProperty p, DoubleAnimation a)
    {
        Timeline.SetDesiredFrameRate(a, 30);
        var c = a.CreateClock();
        e.ApplyAnimationClock(p, c);
        if (!vivendo || Efeitos.Leve > 0)
            c.Controller.Pause();
        voltas.Add(c);
        return c;
    }
    // A arte que saiu continua andando ate sumir; depois para de vez.
    void LargarZoom()
    {
        var l = doZoom;
        doZoom = new List<Clock>();
        if (l.Count == 0)
            return;
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
        t.Tick += (s, e) =>
        {
            t.Stop();
            foreach (var c in l)
            {
                voltas.Remove(c);
                c.Controller.Pause();
            }
        };
        t.Start();
    }
    public static bool Viva(bool dentro, string modo, bool abrindo, bool dormindo, bool abertura,
                            bool naFrente)
    {
        return !dentro && modo == "" && !abrindo && !dormindo && !abertura && naFrente;
    }
    void Ritmo()
    {
        RitmoWallpaper();
        bool v = Efeitos.Leve == 0 &&
                 Viva(dentro, modo, abrindo != null, dormindo, abertura != null, IsActive) &&
                 (DateTime.Now - mexeu).TotalSeconds < (Efeitos.Modo == "completos" ? 10 : 3);
        if (v == vivendo)
            return;
        vivendo = v;
        foreach (var c in voltas)
            if (v)
                c.Controller.Resume();
            else
                c.Controller.Pause();
    }

    // ---- Dentro de um programa: 2 segundos sem mexer no controle e a leitura passa de cada quadro para 30
    // vezes por segundo.
    DispatcherTimer soneca;
    bool cochila, limpou;
    DateTime tocou;
    void Comecou()
    {
        cochila = limpou = false;
        tocou = DateTime.Now;
        AndarJa();
    }
    // Com um programa na frente, a tela do app nao esta desenhando nada e o Windows baixa o ritmo dela para
    // uns 50 passos por segundo. O ponteiro e a moldura andam pelo ritmo da tela de verdade.
    Pulso passada;
    readonly System.Diagnostics.Stopwatch relPasso = System.Diagnostics.Stopwatch.StartNew();
    double passoEm = -1;
    List<double> medePasso;
    void AndarJa()
    {
        passoEm = -1;
        if (passada == null)
        {
            passada = new Pulso(a => Dispatcher.BeginInvoke(DispatcherPriority.Render, a), Andar);
            Closed += (s, e) => passada.Dispose();
        }
        passada.Start();
    }
    void Andar()
    {
        double t = relPasso.Elapsed.TotalSeconds, dt = passoEm < 0 ? 1 / 60.0 : Math.Min(0.05, t - passoEm);
        if (medePasso != null && passoEm >= 0)
            medePasso.Add((t - passoEm) * 1000);
        passoEm = t;
        Passo(dt);
        Cochilar();
    }
    void Parou()
    {
        if (limpou)
            Vizinhos();
        if (passada != null)
            passada.Stop();
        cochila = false;
        if (soneca != null)
            soneca.Stop();
        rel.Interval = TimeSpan.FromMilliseconds(16);
    }
    void Cochilar()
    {
        if (cochila || !dentro || tecAberto || Coberto || (DateTime.Now - tocou).TotalSeconds < 2)
            return;
        cochila = true;
        if (passada != null)
            passada.Stop();
        rel.Interval = TimeSpan.FromMilliseconds(64);
        if (soneca == null)
        {
            soneca =
                new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(33) };
            soneca.Tick += (s, e) =>
            {
                if (!dentro || !cochila)
                {
                    soneca.Stop();
                    return;
                }
                int intervalo = ctl.Ligado ? 33 : 100;
                if (soneca.Interval.TotalMilliseconds != intervalo)
                    soneca.Interval = TimeSpan.FromMilliseconds(intervalo);
                Passo(intervalo / 1000.0);
                if ((DateTime.Now - tocou).TotalSeconds < 2)
                    Despertar();
            };
        }
        soneca.Start();
        if (!limpou)
        {
            limpou = true;
            EnxugarArtes();
            Memoria.Soltar(true);
        }
    }
    // Com um programa na frente, ninguem ve as artes dos jogos vizinhos nem as da Biblioteca. Voltam sozinhas
    // quando a pagina aparece.
    long CacheVisual()
    {
        long bytes;
        lock (imagens) bytes = imagens.Values.Sum(b => BytesArte(b));
        lock (minis) return bytes + bytesMini;
    }
    void EnxugarArtes(bool tudo = false)
    {
        ++perto;
        var a = !tudo && sel >= 0 && sel < fichas.Count ? Melhor(fichas[sel]) : null;
        lock (imagens)
        {
            foreach (var k in imagens
                                  .Where(x => x.Value != null &&
                                              (a == null || !x.Key.StartsWith(a + "|")))
                                  .Select(x => x.Key)
                                  .ToList())
                RetirarArte(k);
        }
        lock (limpas) limpas.Clear();
        lock (climas) climas.Clear();
        lock (minis)
        {
            minis.Clear();
            ordemMini.Clear();
            bytesMini = 0;
        }
        lock (cinzaTrava) { cinzaDe = null; cinza = null; }
        LimparMedias();
        var velho = usaA ? fundoB : fundoA;
        if (velho.Opacity < 0.01)
            velho.Source = null;
    }
    void Despertar()
    {
        tocou = DateTime.Now;
        if (!cochila)
            return;
        cochila = false;
        soneca.Stop();
        rel.Interval = TimeSpan.FromMilliseconds(16);
        passoR = TimeSpan.Zero;
        if (dentro)
            AndarJa();
    }

    // ---- A primeira visita a uma pagina engasgava: o Windows so prepara o codigo dela na hora de usar. Aqui
    // ele fica pronto antes, com calma e fora da linha da tela.
    static readonly string[] CIDADE = { "MontarCidade", "AndarCidade", "CoresDaCidade", "Erguer",
                                        "Acender",      "Clarear",     "Penumbra",      "Sombreado",
                                        "CorDoCaminho", "TintaDe",     "Misturar",      "ArrumarTrofeus",
                                        "LerPlatina",   "VigiarPlat" };
    static readonly string[] PAGINAS = {
        "MontarApps",   "Faixada",      "Secao2",        "MarcarApps",  "FundoDoApp",    "PintarFundo",
        "Media",        "Tom",          "VerApps",       "VerTrofeus",  "MontarTrofeus", "LimparTela",
        "Pilulas",      "ComGatilhos",  "MarcarTrofeus", "Taca",        "DoPremio",      "NovaPlaca",
        "MarcarPlacas", "MontarLivros", "MarcarLivros",  "CapaDoLivro", "VerBiblioteca", "MontarFotos",
        "VerFotos",     "Abas",         "Clima",         "PorClima",    "Borrado",       "Painel",
        "Por",          "PeDoPainel",   "MontarJogo",    "Energia"
    };
    static bool DePagina(string nome)
    {
        if (nome.StartsWith("Testar") || nome.StartsWith("Prov"))
            return false;
        if (nome.StartsWith("<"))
        {
            int f = nome.IndexOf('>');
            nome = f > 1 ? nome.Substring(1, f - 1) : nome;
        }
        return PAGINAS.Contains(nome) || CIDADE.Contains(nome);
    }
    static int Aquecer()
    {
        int n = 0;
        const System.Reflection.BindingFlags TUDO =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static |
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.DeclaredOnly;
        var tipos = new List<Type> { typeof(Inicio) };
        tipos.AddRange(typeof(Inicio)
                           .GetNestedTypes(System.Reflection.BindingFlags.NonPublic)
                           .Where(t => t.Name.StartsWith("<>c")));
        tipos.Add(typeof(Edificio));
        foreach (var t in tipos)
            foreach (var m in t.GetMethods(TUDO).Cast<System.Reflection.MethodBase>().Concat(
                         t == typeof(Edificio) ? t.GetConstructors(TUDO)
                                               : new System.Reflection.ConstructorInfo[0]))
                if (!m.IsAbstract && !m.ContainsGenericParameters &&
                    (t == typeof(Edificio) || DePagina(m.Name)))
                    try
                    {
                        System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(m.MethodHandle);
                        n++;
                        if (n % 8 == 0)
                            Thread.Sleep(5);
                    }
                    catch (Exception)
                    {
                    }
        try
        {
            Web.Navegador();
            Musica.Spotify();
            Web.Discord();
            Janelas.De("Discord");
        }
        catch (Exception)
        {
        }
        return n;
    }
    void AquecerDepois()
    {
        var fs = fichas.Take(24).ToList();
        var t = new Thread(() =>
                           {
                               try
                               {
                                   Thread.Sleep(1200);
                                   Aquecer();
                                   foreach (var f in fs)
                                       if (f.Capa != null)
                                       {
                                           TintaDe(f.Capa, string.IsNullOrEmpty(f.Id) ? f.G.Titulo : f.Id);
                                           Thread.Sleep(10);
                                       }
                               }
                               catch (Exception)
                               {
                               }
                           }) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
        t.Start();
    }

    // ---- Mouse
    bool comRato = true, ratoNaMao;
    static string ArqRato(string d)
    {
        return System.IO.Path.Combine(Mapa.Teste ?? d, "mouse_console.txt");
    }
    public static bool LerRato(string d)
    {
        try
        {
            return !File.Exists(ArqRato(d)) || File.ReadAllText(ArqRato(d)).Trim() != "nao";
        }
        catch (IOException)
        {
            return true;
        }
    }
    void PorRato(bool v)
    {
        comRato = v;
        try
        {
            File.WriteAllText(ArqRato(dir), v ? "sim" : "nao");
        }
        catch (IOException)
        {
        }
        if (!v)
            Cursor = Cursors.None;
    }
    // A roda anda para o lado na fila de jogos e para baixo no resto.
    public static Tecla DaRoda(int d, string modo)
    {
        bool lado = modo == "";
        return d < 0 ? lado ? Tecla.Dir : Tecla.Baixo : lado ? Tecla.Esq : Tecla.Cima;
    }
    void LigarRato()
    {
        comRato = LerRato(dir);
        Func<bool> pode = () =>
            comRato && !dentro && !lancMouse && !tecAberto && abertura == null && !ctl.EmUso();
        PreviewMouseWheel += (s, e) =>
        {
            if (!pode())
                return;
            e.Handled = true;
            mouseAndou = DateTime.Now;
            Cursor = Cursors.Arrow;
            Receber(DaRoda(e.Delta, modo));
        };
        PreviewMouseDown += (s, e) =>
        {
            if (e.ChangedButton != MouseButton.Right && e.ChangedButton != MouseButton.XButton1 || !pode())
                return;
            e.Handled = true;
            Receber(Tecla.Voltar);
        };
    }
    void EsconderRato()
    {
        if (!dentro && !lancMouse && Cursor != Cursors.None && (DateTime.Now - mouseAndou).TotalSeconds > 4)
            Cursor = Cursors.None;
    }
    // Nos aplicativos com moldura, o ponteiro mora no canto. Se saiu de la sem o controle, e a mao da pessoa
    // no mouse: a moldura sai da frente ate o controle voltar.
    public static bool Saiu(int x, int y, int w, int h)
    {
        return Math.Abs(x - (w - 1)) > 6 || Math.Abs(y - (h - 1)) > 6;
    }
    void OlharRato(bool controle)
    {
        if (!comRato || !ComFoco || !contouFoco)
        {
            if (ratoNaMao && !ComFoco)
                ratoNaMao = false;
            return;
        }
        if (ratoNaMao)
        {
            if (!controle)
                return;
            ratoNaMao = false;
            Estacionar();
            if (!foco.Aqui.IsEmpty)
                foco.Mudou(foco.Moldura);
            return;
        }
        if (controle || clicando || direito || guardaMouse != DateTime.MinValue)
            return;
        Rato.PT p;
        if (Rato.GetCursorPos(out p) && Saiu(p.x, p.y, W0, H0))
        {
            ratoNaMao = true;
            if (contorno != null)
                contorno.Apagar();
        }
    }

    static IEnumerable<string> TestarLeve(string pasta)
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        yield return r(
            "leve: animacao so com a pagina inicial na tela",
            Viva(false, "", false, false, false, true) && !Viva(true, "app", false, false, false, true) &&
                !Viva(false, "apps", false, false, false, true) &&
                !Viva(false, "", false, false, false, false) && !Viva(false, "", true, false, false, true));
        {
            bool certo = true;
            int a10 = 0, a30 = 0, a300 = 0, m = 7;
            for (int k = 0; k < 300; k++)
            {
                int era = m;
                m = Janela.Conta(m, 2000);
                certo &= m % 2 == 0 && m - era <= 2;
                if (m % 10 == 0)
                    a10++;
                if (m % 30 == 0)
                    a30++;
                if (m % 300 == 0)
                    a300++;
            }
            yield return r("leve: a ronda calma nao pula tarefa",
                           certo && a10 == 60 && a30 == 20 && a300 == 2 && Janela.Conta(7, 1000) == 8 &&
                               Janela.Ritmo(true, 61) == 2000 && Janela.Ritmo(true, 5) == 1000 &&
                               Janela.Ritmo(false, 999) == 1000);
        }
        yield return r("leve: as paginas ficam prontas antes da primeira visita",
                       Aquecer() > 40 && DePagina("<MontarApps>b__1") && !DePagina("TestarLeve"));
        yield return r("mouse: a roda anda para o lado nos jogos e para baixo nas listas",
                       DaRoda(-120, "") == Tecla.Dir && DaRoda(120, "") == Tecla.Esq &&
                           DaRoda(-120, "config") == Tecla.Baixo && DaRoda(120, "abertos") == Tecla.Cima);
        yield return r("mouse: sabe quando a pessoa pegou nele", !Saiu(3839, 2159, 3840, 2160) &&
                                                                     !Saiu(3836, 2157, 3840, 2160) &&
                                                                     Saiu(1900, 2159, 3840, 2160));
        var t = Mapa.Teste;
        Mapa.Teste = pasta;
        var a = ArqRato(pasta);
        File.Delete(a);
        bool p = LerRato(pasta);
        File.WriteAllText(a, "nao");
        bool q = LerRato(pasta);
        File.Delete(a);
        Mapa.Teste = t;
        yield return r("mouse: comeca ligado e guarda a escolha", p && !q);
    }
}
