// Atalhos que a pessoa escolhe para a tela inicial, o que cada botao faz dentro dos aplicativos, e o pulo de
// botao em botao.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using IOPath = System.IO.Path;

class Atalho
{
    public string Nome, Alvo;
    public const int MAX = 5;
    public static bool HubDS5(string alvo)
    {
        return !string.IsNullOrEmpty(alvo) && (alvo.Trim().Trim('"').Replace('/', '\\')
            .Split('\\').Last().Equals("DS5DongleHub.exe", StringComparison.OrdinalIgnoreCase))
            && alvo.IndexOf("://", StringComparison.Ordinal) < 0;
    }
    public bool Site
    {
        get {
            return Alvo.StartsWith("http", StringComparison.OrdinalIgnoreCase);
        }
    }
    static string Arq(string dir)
    {
        return IOPath.Combine(Mapa.Teste ?? dir, "atalhos.txt");
    }
    public static List<Atalho> Ler(string dir)
    {
        try
        {
            if (File.Exists(Arq(dir)))
                return File.ReadAllLines(Arq(dir))
                    .Select(x => x.Split('\t'))
                    .Where(x => x.Length == 2 && x[0] != "" && x[1] != "")
                    .Select(x => new Atalho { Nome = x[0], Alvo = x[1] })
                    .Take(MAX)
                    .ToList();
        }
        catch (IOException)
        {
        }
        return new List<Atalho>();
    }
    static void Gravar(string dir, List<Atalho> l)
    {
        File.WriteAllLines(Arq(dir), l.Select(x => x.Nome + "\t" + x.Alvo).ToArray());
    }
    public static bool Por(string dir, string nome, string alvo)
    {
        var l = Ler(dir);
        if (l.Count >= MAX || l.Any(x => x.Alvo == alvo))
            return false;
        l.Add(new Atalho { Nome = Regex.Replace(nome, @"\s+", " ").Trim(), Alvo = alvo });
        Gravar(dir, l);
        return true;
    }
    public static void Tirar(string dir, string alvo)
    {
        Gravar(dir, Ler(dir).Where(x => x.Alvo != alvo).ToList());
    }

    // Tudo que aparece no menu Iniciar. Desinstalador, manual e link de ajuda ficam de fora.
    static readonly Regex fora = new Regex(
        @"uninst|desinst|readme|read me|\bfaqs?\b|manual|documentation|website|release notes|telajogos",
        RegexOptions.IgnoreCase);
    public static bool Serve(string nome, string id)
    {
        return !string.IsNullOrWhiteSpace(nome) && !string.IsNullOrEmpty(id) && !fora.IsMatch(nome) &&
               !Regex.IsMatch(id, @"^https?:|\.(url|chm|txt|html?|pdf)$|unins", RegexOptions.IgnoreCase);
    }
    static object Pedir(object o, string n, BindingFlags f, params object[] a)
    {
        return o.GetType().InvokeMember(n, f, null, o, a);
    }
    public static List<Atalho> DoPC()
    {
        var l = new List<Atalho>();
        var s = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
        var p = Pedir(s, "NameSpace", BindingFlags.InvokeMethod, "shell:AppsFolder");
        var it = Pedir(p, "Items", BindingFlags.InvokeMethod);
        int n = (int)Pedir(it, "Count", BindingFlags.GetProperty);
        for (int i = 0; i < n; i++)
        {
            var x = Pedir(it, "Item", BindingFlags.InvokeMethod, i);
            var nome = Pedir(x, "Name", BindingFlags.GetProperty) as string;
            var id = Pedir(x, "Path", BindingFlags.GetProperty) as string;
            if (Serve(nome, id))
                l.Add(new Atalho { Nome = nome, Alvo = @"shell:AppsFolder\" + id });
        }
        return l.GroupBy(x => x.Nome)
            .Select(g => g.First())
            .OrderBy(x => x.Nome, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFigura
    {
        [PreserveSig]
        int GetImage(TAM t, int f, out IntPtr h);
    }
    [StructLayout(LayoutKind.Sequential)]
    struct TAM
    {
        public int l, a;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string n, IntPtr c, ref Guid g,
                                                   [MarshalAs(UnmanagedType.Interface)] out IFigura f);
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(IntPtr h);
    static readonly Dictionary<string, BitmapSource> figuras = new Dictionary<string, BitmapSource>();
    public static BitmapSource Figura(string alvo)
    {
        BitmapSource b;
        lock (figuras) if (figuras.TryGetValue(alvo, out b)) return b;
        b = null;
        IntPtr h = IntPtr.Zero;
        try
        {
            var g = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b");
            IFigura f;
            SHCreateItemFromParsingName(alvo, IntPtr.Zero, ref g, out f);
            if (f.GetImage(new TAM { l = 96, a = 96 }, 4, out h) == 0 && h != IntPtr.Zero)
            {
                b = Imaging.CreateBitmapSourceFromHBitmap(h, IntPtr.Zero, Int32Rect.Empty,
                                                          BitmapSizeOptions.FromEmptyOptions());
                b.Freeze();
            }
        }
        catch (Exception)
        {
            b = null;
        }
        finally
        {
            if (h != IntPtr.Zero)
                DeleteObject(h);
        }
        lock (figuras) figuras[alvo] = b;
        return b;
    }
    // O Windows leva ate meio segundo para entregar um icone. Quem busca e outra linha: a tela mostra o lugar
    // vazio e o icone entra quando chega.
    public static readonly BitmapSource Vazia = FazVazia();
    static BitmapSource FazVazia()
    {
        var b = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, new byte[4], 4);
        b.Freeze();
        return b;
    }
    static readonly List<KeyValuePair<bool, Action>> fila = new List<KeyValuePair<bool, Action>>();
    static Thread busca;
    public static BitmapSource Ja(string alvo)
    {
        BitmapSource b;
        lock (figuras) return figuras.TryGetValue(alvo, out b) ? b : Vazia;
    } // null = este programa nao tem icone
    public static void Depois(string alvo, Dispatcher d, Action<BitmapSource> f, bool pagina = false)
    {
        lock (fila)
        {
            fila.Add(new KeyValuePair<bool, Action>(pagina, () =>
                                                            {
                                                                var b = Figura(alvo);
                                                                d.BeginInvoke((Action)(() => f(b)),
                                                                              DispatcherPriority.Background);
                                                            }));
            if (busca != null)
                return;
            busca = new Thread(() =>
                               {
                                   while (true)
                                   {
                                       Action a;
                                       lock (fila)
                                       {
                                           if (fila.Count == 0)
                                           {
                                               busca = null;
                                               return;
                                           }
                                           a = fila[0].Value;
                                           fila.RemoveAt(0);
                                       }
                                       a();
                                   }
                               }) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
            busca.SetApartmentState(ApartmentState.STA);
            busca.Start();
        }
    }
    public static void Largar()
    {
        lock (fila) fila.RemoveAll(x => x.Key);
    } // trocou de pagina: os icones da outra nao importam mais
    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var d = IOPath.Combine(pasta, "atalhos_teste");
        Directory.CreateDirectory(d);
        File.Delete(IOPath.Combine(d, "atalhos.txt"));
        var antes = Mapa.Teste;
        Mapa.Teste = null;
        bool um = Por(d, "Loja\t X", "https://a.com/"), dois = Por(d, "Outro", "https://a.com/");
        for (int i = 0; i < 9; i++)
            Por(d, "p" + i, "x" + i);
        var l = Ler(d);
        Tirar(d, "x0");
        yield return r("atalhos: guarda, nao repete, tem limite e tira",
                       um && !dois && l.Count == MAX && l[0].Nome == "Loja X" && Ler(d).Count == MAX - 1 &&
                           l[0].Site && !l[1].Site);
        Mapa.Teste = antes;
        yield return r("atalhos: lista sem desinstalador nem manual",
                       Serve("Spotify", @"C:\x\Spotify.exe") && !Serve("Uninstall Node.js", "Microsoft.x") &&
                           !Serve("Node.js website", "https://nodejs.org/") &&
                           !Serve("Ajuda", @"C:\x\a.chm") && !Serve("", "x"));
        List<Atalho> pc = null;
        var f = new Thread(() =>
                           {
                               try
                               {
                                   pc = DoPC();
                               }
                               catch (Exception)
                               {
                               }
                           });
        f.SetApartmentState(ApartmentState.STA);
        f.Start();
        f.Join(8000);
        yield return r("atalhos: le os programas do PC", pc != null && pc.Count > 5);
        yield return "programas para escolher: " + (pc == null ? 0 : pc.Count);
    }
}

// O que cada botao faz dentro do navegador, do Discord, do Spotify e dos outros programas.
class Botoes
{
    public static readonly string[] ACOES = { "Nada",
                                              "Clicar",
                                              "Clique direito",
                                              "Voltar",
                                              "Teclado",
                                              "Pesquisar",
                                              "Tocar ou pausar",
                                              "Anterior",
                                              "Próximo",
                                              "Ponteiro lento",
                                              "Tela cheia",
                                              "Atualizar",
                                              "Baixar o volume",
                                              "Aumentar o volume",
                                              "Moldura ou ponteiro" };
    static readonly string[] padrao = { "Clicar",         "Voltar",         "Teclado",
                                        "Pesquisar",      "Anterior",       "Próximo",
                                        "Ponteiro lento", "Clique direito", "Moldura ou ponteiro",
                                        "Nada",           "Nada",           "Tocar ou pausar" };
    public const int N = 12, SAIR = 10;
    public string[] Faz = (string[])padrao.Clone();
    public int Vel = 3;
    public bool Pula = true, Moldura = true;
    static string Arq(string dir)
    {
        return IOPath.Combine(Mapa.Teste ?? dir, "botoes.txt");
    }
    public static Botoes Ler(string dir)
    {
        var b = new Botoes();
        try
        {
            if (File.Exists(Arq(dir)))
                foreach (var p in File.ReadAllLines(Arq(dir))
                             .Select(x => x.Split('='))
                             .Where(x => x.Length == 2))
                {
                    int v, k = Array.IndexOf(Mapa.BOT, p[0]);
                    if (k >= 0 && k < N && k != SAIR && ACOES.Contains(p[1]))
                        b.Faz[k] = p[1];
                    else if (p[0] == "velocidade" && int.TryParse(p[1], out v))
                        b.Vel = Math.Max(1, Math.Min(5, v));
                    else if (p[0] == "setas")
                        b.Pula = p[1] != "teclas";
                    else if (p[0] == "andar")
                        b.Moldura = p[1] != "ponteiro";
                }
        }
        catch (IOException)
        {
        }
        if (!b.Faz.Contains("Clicar"))
            b.Faz[0] = "Clicar";
        return b; // sem clicar, ninguem sai do lugar
    }
    public void Guardar(string dir)
    {
        File.WriteAllLines(Arq(dir),
                           Enumerable.Range(0, N)
                               .Where(k => k != SAIR)
                               .Select(k => Mapa.BOT[k] + "=" + Faz[k])
                               .Concat(new[] { "velocidade=" + Vel, "setas=" + (Pula ? "pulam" : "teclas"),
                                               "andar=" + (Moldura ? "moldura" : "ponteiro") })
                               .ToArray());
    }
    public void Mudar(int k, int p)
    {
        if (k == SAIR)
            return;
        int n = ACOES.Length;
        Faz[k] = ACOES[(Array.IndexOf(ACOES, Faz[k]) + p + n) % n];
    }
    public void Zerar()
    {
        Faz = (string[])padrao.Clone();
    }
    public bool Ap(int bot, string a)
    {
        for (int k = 0; k < N; k++)
            if ((bot & 1 << k) != 0 && Faz[k] == a)
                return true;
        return false;
    }
    public double Passo
    {
        get {
            return new[] { 0.45, 0.7, 1, 1.4, 1.9 }[Vel - 1];
        }
    }
    // Em qual botao esta a acao, para as dicas da barra. Os gatilhos e as alavancas nao tem desenho.
    public Tecla Onde(string a)
    {
        var t = new[] { Tecla.Ok, Tecla.Voltar, Tecla.Quadrado, Tecla.Triangulo, Tecla.L1, Tecla.R1 };
        for (int k = 0; k < 6; k++)
            if (Faz[k] == a)
                return t[k];
        return Faz[11] == a ? Tecla.Opcoes : Faz[8] == a ? Tecla.L3 : Tecla.Nada;
    }
    public string De(Tecla t)
    {
        int k = Array.IndexOf(
            new[] { Tecla.Ok, Tecla.Voltar, Tecla.Quadrado, Tecla.Triangulo, Tecla.L1, Tecla.R1 }, t);
        return k >= 0 ? Faz[k] : t == Tecla.Opcoes ? Faz[11] : t == Tecla.L3 ? Faz[8] : "Nada";
    }
    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> r = (n, x) => (x ? "PASSOU  " : "FALHOU  ") + n;
        var d = IOPath.Combine(pasta, "botoes_teste");
        Directory.CreateDirectory(d);
        File.Delete(IOPath.Combine(d, "botoes.txt"));
        var antes = Mapa.Teste;
        Mapa.Teste = null;
        var b = Ler(d);
        bool igual = b.Ap(1, "Clicar") && b.Ap(128, "Clique direito") &&
                     b.Onde("Teclado") == Tecla.Quadrado && b.Onde("Clique direito") == Tecla.Nada &&
                     !b.Ap(1 << 10, "Tocar ou pausar");
        b.Mudar(2, 1);
        b.Mudar(SAIR, 1);
        b.Vel = 5;
        b.Pula = b.Moldura = false;
        b.Guardar(d);
        var c = Ler(d);
        yield return r("botoes: comeca igual, guarda a troca e o de sair nao muda",
                       igual && c.Faz[2] == "Pesquisar" && c.Faz[SAIR] == "Nada" && c.Vel == 5 && !c.Pula &&
                           !c.Moldura);
        c.Faz[0] = "Nada";
        c.Guardar(d);
        yield return r("botoes: sempre sobra um para clicar", Ler(d).Faz[0] == "Clicar");
        Mapa.Teste = antes;
    }
}

// As setas pulam para o botao ou link mais perto naquela direcao. Quem diz onde eles estao e o proprio
// programa, pelo recurso de acessibilidade do Windows.
static class Pulo
{
    static readonly AutoResetEvent ja = new AutoResetEvent(false);
    static Thread fio;
    static volatile Pedida quer;
    class Pedida
    {
        public IntPtr H;
        public int X, Y;
        public Tecla T;
        public Rect Area;
        public Action<Rect, int> Fim;
    }
    // Devolve o lugar escolhido e quantos itens a janela mostrou.
    public static void Pedir(IntPtr h, int x, int y, Tecla t, Rect area, Action<Rect, int> fim)
    {
        quer = new Pedida { H = h, X = x, Y = y, T = t, Area = area, Fim = fim };
        if (fio == null)
        {
            fio = new Thread(Rodar) { IsBackground = true };
            fio.SetApartmentState(ApartmentState.MTA);
            fio.Start();
        }
        ja.Set();
    }
    static void Rodar()
    {
        while (true)
        {
            ja.WaitOne();
            var p = quer;
            quer = null;
            if (p == null)
                continue;
            List<Rect> l;
            try
            {
                l = Itens(p.H);
            }
            catch (Exception)
            {
                l = new List<Rect>();
            }
            var r = Escolher(l, p.X, p.Y, p.T, p.Area);
            p.Fim(r, l.Count(z => Cabe(z, p.Area)));
        }
    }
    static readonly System.Windows.Automation.Condition vale =
        new AndCondition(new PropertyCondition(AutomationElement.IsOffscreenProperty, false),
                         new PropertyCondition(AutomationElement.IsKeyboardFocusableProperty, true),
                         new PropertyCondition(AutomationElement.IsEnabledProperty, true));
    public static List<Rect> Itens(IntPtr h)
    {
        var raiz = AutomationElement.FromHandle(h);
        var c = new CacheRequest { TreeFilter = Automation.RawViewCondition };
        c.Add(AutomationElement.BoundingRectangleProperty);
        using (c.Activate())
        {
            var l = new List<Rect>();
            foreach (AutomationElement e in raiz.FindAll(TreeScope.Descendants, vale))
            {
                var r = e.Cached.BoundingRectangle;
                if (!r.IsEmpty)
                    l.Add(r);
            }
            return l;
        }
    }
    static bool Cabe(Rect r, Rect area)
    {
        if (r.Width < 10 || r.Height < 10)
            return false;
        var m = new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
        return area.Contains(m) && r.Width * r.Height < area.Width * area.Height * 0.4;
    }
    public static Rect Escolher(List<Rect> l, int x, int y, Tecla t, Rect area)
    {
        bool deitado = t == Tecla.Esq || t == Tecla.Dir;
        int s = t == Tecla.Dir || t == Tecla.Baixo ? 1 : -1;
        var aqui =
            l.Where(r => Cabe(r, area) && r.Contains(x, y)).OrderBy(r => r.Width * r.Height).FirstOrDefault();
        if (aqui.Width == 0)
            aqui = new Rect(x, y, 1, 1);
        Rect melhor = Rect.Empty;
        double menor = double.MaxValue;
        foreach (var r in l)
        {
            if (!Cabe(r, area) || r == aqui)
                continue;
            double cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2,
                   frente = deitado ? (cx - x) * s : (cy - y) * s;
            if (frente < 6)
                continue; // so o que esta daquele lado
            if (r.Contains(aqui) || aqui.Contains(r) && aqui.Width > 1)
                continue;
            double borda = Math.Max(0, deitado ? s > 0 ? r.Left - aqui.Right : aqui.Left - r.Right
                                       : s > 0 ? r.Top - aqui.Bottom
                                               : aqui.Top - r.Bottom),
                   lado = deitado ? Math.Max(0, Math.Max(r.Top - aqui.Bottom, aqui.Top - r.Bottom))
                                  : Math.Max(0, Math.Max(r.Left - aqui.Right, aqui.Left - r.Right)),
                   torto = Math.Abs(deitado ? cy - y : cx - x);
            double v = borda + frente * 0.15 + lado * 3 + torto * 0.35;
            if (v < menor)
            {
                menor = v;
                melhor = r;
            }
        }
        return melhor;
    }
    public static IEnumerable<string> Testar()
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var a = new Rect(0, 64, 1920, 1016);
        var l = new List<Rect>();
        for (int i = 0; i < 3; i++)
            for (int k = 0; k < 4; k++)
                l.Add(new Rect(100 + k * 200, 200 + i * 150, 180, 120));
        l.Add(new Rect(0, 64, 1920, 1016));
        l.Add(new Rect(110, 210, 20, 20));
        yield return r(
            "setas nos aplicativos: pula para o vizinho certo",
            Escolher(l, 390, 260, Tecla.Dir, a) == l[2] && Escolher(l, 390, 260, Tecla.Baixo, a) == l[5] &&
                Escolher(l, 390, 410, Tecla.Cima, a) == l[1] && Escolher(l, 790, 260, Tecla.Dir, a).IsEmpty);
        yield return r("setas nos aplicativos: no fim da pagina nao inventa lugar",
                       Escolher(l, 390, 560, Tecla.Baixo, a).IsEmpty &&
                           Escolher(new List<Rect>(), 5, 5, Tecla.Cima, a).IsEmpty);
    }
}

// Contorno branco em volta do item escolhido, como na tela inicial. O clique passa por ele.
class Contorno : Window
{
    readonly DispatcherTimer some = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
    public bool Aceso;
    public Contorno()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Focusable = false;
        Background = Brushes.Transparent;
        IsHitTestVisible = false;
        Left = Top = -4000;
        Width = Height = 10;
        Content = new Border { BorderBrush = Calor.Creme, BorderThickness = new Thickness(3),
                               CornerRadius = new CornerRadius(10) };
        SourceInitialized += (s, e) =>
        {
            var h = new WindowInteropHelper(this).Handle;
            Janelas.SetWindowLong(h, -20, Janelas.GetWindowLong(h, -20) | 0x08000000 | 0x80 | 0x20);
        };
        some.Tick += (s, e) => Apagar();
    }
    public void Em(Rect r)
    {
        if (!IsVisible)
            Show();
        Janelas.SetWindowPos(new WindowInteropHelper(this).Handle, new IntPtr(-1), (int)r.X - 6, (int)r.Y - 6,
                             (int)r.Width + 12, (int)r.Height + 12, 0x10 | 0x40);
        BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(
                                            Aceso ? 0.5 : 0, 1, TimeSpan.FromMilliseconds(160)));
        Aceso = true;
        some.Stop();
        some.Start();
    }
    public void Subir()
    {
        if (Aceso)
            Janelas.SetWindowPos(new WindowInteropHelper(this).Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
    }
    // Modo moldura: fica acesa e desliza de um item para o outro.
    Rect vai, esta;
    double aperto;
    public void Guiar(Rect r)
    {
        r.Inflate(6, 6);
        some.Stop();
        vai = r;
        if (!IsVisible)
            Show();
        if (!Aceso)
        {
            esta = r;
            Aceso = true;
            Lugar();
            BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(
                                                0, 1, TimeSpan.FromMilliseconds(180)));
        }
    }
    public void Apertar()
    {
        aperto = 1;
    }
    public void Passo(double dt)
    {
        if (!Aceso || vai.IsEmpty)
            return;
        double k = 1 - Math.Exp(-20 * dt);
        aperto *= Math.Exp(-12 * dt);
        if (aperto < 0.02)
            aperto = 0;
        var a = new Rect(esta.X + (vai.X - esta.X) * k, esta.Y + (vai.Y - esta.Y) * k,
                         Math.Max(1, esta.Width + (vai.Width - esta.Width) * k),
                         Math.Max(1, esta.Height + (vai.Height - esta.Height) * k));
        if (Math.Abs(a.X - vai.X) + Math.Abs(a.Y - vai.Y) + Math.Abs(a.Width - vai.Width) +
                Math.Abs(a.Height - vai.Height) <
            1)
            a = vai;
        esta = a;
        Lugar();
    }
    int lx, ly, ll, la;
    void Lugar()
    {
        double e = -5 * aperto;
        int x = (int)Math.Round(esta.X - e), y = (int)Math.Round(esta.Y - e),
            l = (int)Math.Round(esta.Width + 2 * e), a = (int)Math.Round(esta.Height + 2 * e);
        if (x == lx && y == ly && l == ll && a == la)
            return;
        lx = x;
        ly = y;
        ll = l;
        la = a;
        Janelas.SetWindowPos(new WindowInteropHelper(this).Handle, new IntPtr(-1), x, y, Math.Max(8, l),
                             Math.Max(8, a), 0x10 | 0x40);
    }
    public void Apagar()
    {
        if (!Aceso)
            return;
        Aceso = false;
        lx = -9999;
        some.Stop();
        BeginAnimation(OpacityProperty,
                       new System.Windows.Media.Animation.DoubleAnimation(0, TimeSpan.FromMilliseconds(140)));
    }
}

partial class Inicio
{
    // ---- Atalhos da pessoa
    void AbrirAtalho(Atalho a)
    {
        if (Atalho.HubDS5(a.Alvo))
        {
            bool apps = modo == "apps";
            if (apps) SairApps();
            VerDS5Hub(0, null, apps);
            return;
        }
        daCasa = true;
        if (a.Site)
        {
            AbrirSite(a.Alvo);
            return;
        }
        var j =
            fichas.FirstOrDefault(f => string.Equals(f.G.Titulo, a.Nome, StringComparison.OrdinalIgnoreCase));
        if (j != null)
        {
            Jogar(j);
            return;
        }
        AbrirPrograma(a.Nome, a.Alvo, null);
    }
    bool atApps; // a lista foi aberta pela pagina Aplicativos: e para la que ela volta
    void SairAtalhos()
    {
        Fechar();
        if (daConfig)
        {
            VerConfig(cfgQual, cfgLinha);
            return;
        }
        if (atApps)
        {
            atApps = false;
            VerApps();
        }
    }
    // Depois de adicionar, a pessoa volta para onde estava, com o atalho novo escolhido e pronto para abrir.
    void Adicionou(string alvo)
    {
        buscaPC = "";
        bool nosApps = atApps, naConfig = daConfig;
        MontarAtalhos();
        SairAtalhos();
        if (naConfig)
            return;
        var a = Atalho.Ler(dir).FirstOrDefault(x => x.Alvo == alvo);
        if (a == null)
            return;
        if (nosApps)
        {
            for (int i = 0; i < blocos.Count; i++)
            {
                int k = blocos[i].FindIndex(x => x.Nome == a.Nome);
                if (k >= 0)
                {
                    bl = i;
                    bc = k;
                    MarcarApps(0);
                    break;
                }
            }
            return;
        }
        int q = atalhos.FindIndex(x => x.Nome == a.Nome);
        if (q >= 0)
        {
            andar = 2;
            iAtalho = q;
            Andares();
        }
    }
    // Tocar num atalho da lista mostra o que da para fazer. Tirar e sempre uma escolha, nunca o primeiro
    // toque.
    void VerAtalho(Atalho a, int de)
    {
        Toque.Tocar("abrir");
        Painel("atalho", a.Nome, null);
        deAtalho = de;
        Por("Abrir",
            () =>
            {
                Fechar();
                if (atApps)
                {
                    atApps = false;
                    VerApps();
                }
                AbrirAtalho(a);
            },
            a.Site ? "Link" : "Janela");
        Por("Tirar dos atalhos",
            () =>
            {
                Atalho.Tirar(dir, a.Alvo);
                MontarAtalhos();
                VerAtalhos(Math.Max(0, de - 1));
            },
            "Desfazer", "O programa continua no PC");
        PeDoPainel();
        Marcar();
    }
    int deAtalho;
    // Uma linha com o icone de um programa. O icone entra quando ficar pronto.
    void PorPrograma(string nome, string alvo, Action f, string nota, Action refaz)
    {
        var fg = Atalho.Ja(alvo);
        Por(nome, f, fg == null ? "Janela" : null, nota, fg);
        if (fg != Atalho.Vazia)
            return;
        var im = figuraPor;
        var m = modo;
        if (Mapa.Teste != null)
        {
            im.Source = Atalho.Figura(alvo);
            return;
        }
        Atalho.Depois(alvo, Dispatcher,
                      b =>
                      {
                          if (b == null)
                          {
                              if (modo == m && im.IsVisible)
                                  refaz();
                              return;
                          }
                          im.Opacity = 0;
                          im.Source = b;
                          Anima(im, OpacityProperty, 1, 200);
                      },
                      true);
    }
    void LerDoPC()
    {
        if (doPC != null || lendoPC)
            return;
        lendoPC = true;
        var f = new Thread(() =>
                           {
                               List<Atalho> l;
                               try
                               {
                                   l = Atalho.DoPC();
                               }
                               catch (Exception)
                               {
                                   l = new List<Atalho>();
                               }
                               Dispatcher.BeginInvoke((Action)(() =>
                                                               {
                                                                   doPC = l;
                                                                   lendoPC = false;
                                                                   if (modo == "programas")
                                                                       EscolherPrograma(0);
                                                               }));
                           }) { IsBackground = true, Priority = ThreadPriority.BelowNormal };
        f.SetApartmentState(ApartmentState.STA);
        f.Start();
    }
    void VerAtalhos(int qual = 0)
    {
        Toque.Tocar("abrir");
        LerDoPC();
        var l = Atalho.Ler(dir);
        bool cheio = l.Count >= Atalho.MAX;
        Painel("atalhos", "Seus atalhos",
               cheio ? "Cabem 5 atalhos. Tire um para pôr outro."
                     : "Eles ficam na tela inicial, ao lado dos botões de baixo.");
        if (!cheio)
        {
            Por("Adicionar um programa", () => EscolherPrograma(0), "Mais", "Da lista do menu Iniciar");
            if (Web.Navegador() != null)
                Por("Adicionar um site", NovoSite, "Link", "Digite o endereço");
        }
        foreach (var a in l)
        {
            var x = a;
            int k = opcoes.Count;
            if (x.Site)
                Por(x.Nome, () => VerAtalho(x, k), "Link", "Abrir ou tirar");
            else
                PorPrograma(x.Nome, x.Alvo, () => VerAtalho(x, k), "Abrir ou tirar", () => VerAtalhos(opcao));
        }
        PeDoPainel();
        opcao = Math.Max(0, Math.Min(qual, opcoes.Count - 1));
        Marcar();
    }
    Action<string> aoEntrar;
    void NovoSite()
    {
        AbrirTeclado("", s =>
                         {});
        aoEntrar = u =>
        {
            var h = new Uri(u).Host;
            if (h.StartsWith("www."))
                h = h.Substring(4);
            Atalho.Por(dir, h, u);
            Adicionou(u);
        };
    }
    List<Atalho> doPC;
    bool lendoPC;
    string buscaPC = "";
    int pagPC;
    const int PPC = 7;
    void EscolherPrograma(int pag, int qual = 0)
    {
        pagPC = pag;
        if (doPC == null)
        {
            Painel("programas", "Escolha o programa", "Lendo os programas do PC.");
            PeDoPainel();
            LerDoPC();
            return;
        }
        Atalho.Largar();
        var v =
            doPC.Where(x => x.Nome.IndexOf(buscaPC, StringComparison.CurrentCultureIgnoreCase) >= 0).ToList();
        int pags = Math.Max(1, (v.Count + PPC - 1) / PPC);
        pagPC = Math.Max(0, Math.Min(pag, pags - 1));
        Painel("programas", "Escolha o programa", v.Count == 0 ? "Nenhum programa com esse nome." : null);
        foreach (var a in v.Skip(pagPC * PPC).Take(PPC))
        {
            var x = a;
            PorPrograma(x.Nome, x.Alvo,
                        () =>
                        {
                            Atalho.Por(dir, x.Nome, x.Alvo);
                            Adicionou(x.Alvo);
                        },
                        null, () => EscolherPrograma(pagPC, opcao));
        }
        var p = Lado();
        p.Margin = new Thickness(0, 24, 0, 0);
        if (pags > 1)
        {
            var n = Texto("\u2190  \u2192   " + (pagPC + 1) + " / " + pags, 20, FontWeights.Normal,
                          Color.FromRgb(238, 224, 206));
            n.VerticalAlignment = VerticalAlignment.Center;
            n.Margin = new Thickness(0, 0, 30, 0);
            p.Children.Add(n);
        }
        if (opcoes.Count > 0)
            Dica(p, Tecla.Ok, "Adicionar");
        Dica(p, Tecla.Triangulo, "Pesquisar");
        Dica(p, Tecla.Voltar, "Voltar", true);
        AoPe(p);
        opcao = Math.Max(0, Math.Min(qual, opcoes.Count - 1));
        Marcar();
    }

    // ---- Botoes dentro dos aplicativos
    Botoes bots = new Botoes();
    void VerJogosControle() { ListaPerfis(0); }
    void ListaPerfis(int inicio)
    {
        var l = fichas
                    .Where(f => PedeControle(f) && !Mapa.Protegido(f.G.Titulo, null) &&
                                    !Mapa.Protegido(f.G.Nome, null) ||
                                EhLol(f) && PedeControle(f))
                    .ToList();
        bool en = Idioma.Qual == "en";
        Painel("jogosctl", en ? "Game profiles" : "Perfis por jogo",
               l.Count == 0 ? (en ? "No compatible games." : "Nenhum jogo compatível.") :
               (inicio + 1) + " – " + Math.Min(inicio + 6, l.Count) + " / " + l.Count);
        foreach (var f in l.Skip(inicio).Take(6))
        {
            var x = f;
            Por(x.G.Titulo, () => VerControle(x), "Controle");
        }
        if (inicio > 0) Por(en ? "Previous" : "Anterior", () => ListaPerfis(inicio - 6), "Desfazer");
        if (inicio + 6 < l.Count) Por(en ? "Next" : "Próxima", () => ListaPerfis(inicio + 6), "Mais");
        opcao = 0;
        PeDoPainel();
        Marcar();
    }
    void VerBotoesApp(int qual)
    {
        Painel("botoesapp", "Botões nos aplicativos", null);
        var duas = Lado();
        var a = new StackPanel { Width = LP / 2 - 10, Margin = new Thickness(0, 0, 20, 0) };
        var b = new StackPanel { Width = LP / 2 - 10 };
        duas.Children.Add(a);
        duas.Children.Add(b);
        painel.Children.Add(duas);
        for (int i = 0; i < Botoes.N; i++)
        {
            int k = i;
            var g = new DockPanel { Margin = new Thickness(14, 0, 16, 0) };
            var d = Lado();
            d.Children.Add(NomeBotao(k));
            DockPanel.SetDock(d, Dock.Left);
            g.Children.Add(d);
            var t = Texto(k == Botoes.SAIR ? "Sair" : bots.Faz[k], 20, FontWeights.SemiBold, Calor.CREME);
            if (k == Botoes.SAIR)
                t.Opacity = 0.5;
            t.TextAlignment = TextAlignment.Right;
            t.VerticalAlignment = VerticalAlignment.Center;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            g.Children.Add(t);
            var c = new Border { Height = 52,
                                 CornerRadius = new CornerRadius(10),
                                 Margin = new Thickness(0, 0, 0, 8),
                                 Child = g,
                                 Background = B(15, 255),
                                 BorderThickness = new Thickness(2) };
            Opcoes(i < 6 ? a : b, c, () => MudarBotaoApp(1),
                   s =>
                   {
                       c.BorderBrush = s ? Calor.Aceso : Brushes.Transparent;
                       c.Background = B((byte)(s ? 40 : 15), 255);
                   });
        }
        var n =
            Texto("Anterior e Próximo mudam o zoom no navegador, o canal no Discord e a música no Spotify.",
                  18, FontWeights.Normal, CLARO);
        n.TextWrapping = TextWrapping.Wrap;
        n.Margin = new Thickness(0, 14, 0, 0);
        painel.Children.Add(n);
        var p = Lado();
        p.Margin = new Thickness(0, 22, 0, 0);
        var x = Texto("\u2190  \u2192   Trocar", 20, FontWeights.Normal, Color.FromRgb(238, 224, 206));
        x.VerticalAlignment = VerticalAlignment.Center;
        x.Margin = new Thickness(0, 0, 30, 0);
        p.Children.Add(x);
        Dica(p, Tecla.Quadrado, "Voltar ao padrão");
        Dica(p, Tecla.Voltar, "Voltar", true);
        AoPe(p);
        opcao = qual;
        Marcar();
    }
    void MudarBotaoApp(int p)
    {
        bots.Mudar(opcao, p);
        bots.Guardar(dir);
        Toque.Tocar("mover");
        VerBotoesApp(opcao);
    }
    // Teclas dos paineis novos. Devolve true quando era com eles.
    bool NosAtalhos(Tecla t)
    {
        if (VoltarParaConfig(t))
            return true;
        if (modo == "botoesapp")
        {
            if (t == Tecla.Esq || t == Tecla.Dir)
            {
                MudarBotaoApp(t == Tecla.Dir ? 1 : -1);
                return true;
            }
            if (t == Tecla.Quadrado)
            {
                bots.Zerar();
                bots.Guardar(dir);
                VerBotoesApp(opcao);
                return true;
            }
            return false;
        }
        if (t == Tecla.Voltar && modo == "atalho")
        {
            Toque.Tocar("voltar");
            VerAtalhos(deAtalho);
            return true;
        }
        if (t == Tecla.Voltar && modo == "atalhos" && atApps)
        {
            Toque.Tocar("voltar");
            SairAtalhos();
            return true;
        }
        if (modo == "fora")
        {
            if (t == Tecla.Voltar)
                VoltarDeFora();
            return true;
        }
        if (modo != "programas")
            return false;
        if (t == Tecla.Voltar)
        {
            Toque.Tocar("voltar");
            if (buscaPC != "")
            {
                buscaPC = "";
                EscolherPrograma(0);
            }
            else
                VerAtalhos();
            return true;
        }
        if (t == Tecla.Esq || t == Tecla.Dir)
        {
            int antes = pagPC;
            EscolherPrograma(pagPC + (t == Tecla.Dir ? 1 : -1), opcao);
            if (antes != pagPC)
                Toque.Tocar("mover");
            return true;
        }
        if (t == Tecla.Triangulo && doPC != null)
        {
            AbrirTeclado(buscaPC, s =>
                                  {
                                      buscaPC = s;
                                      EscolherPrograma(0);
                                  });
            return true;
        }
        return false;
    }

    // ---- Qualquer programa dentro do console
    void AbrirPrograma(string nome, string alvo, string exe, string args = "")
    {
        if (alvo == null)
            return;
        nomeApp = nome;
        if (Mapa.Protegido(nome, null))
        {
            AbrirFora(nome, alvo);
            return;
        }
        noDiscord = false;
        outro = true;
        var ja = new HashSet<IntPtr>(ProgramaAberto.Todos().Select(x => x.H));
        antesApp = ja;
        exeApp = exe ?? "";
        if (exe != null)
        {
            var h0 = Janelas.De(exe).FirstOrDefault();
            if (h0 != IntPtr.Zero)
            {
                Entrar(h0);
                return;
            }
        }
        var aberta =
            ProgramaAberto.Todos().FirstOrDefault(x => MesmoNome(nome, x.Exe, x.Nome) && Janelas.Grande(x.H));
        if (aberta != null)
        {
            exeApp = Janelas.Dono(aberta.H);
            Entrar(aberta.H);
            return;
        } // ja estava aberto: entra direto
        Abrindo("Abrindo " + nome, alvo, args, () => NovaJanela(ja, exe), 45, true);
    }
    public static bool MesmoNome(string nome, string exe, string programa)
    {
        Func<string, string> so = s =>
            System.Text.RegularExpressions.Regex.Replace((s ?? "").ToLowerInvariant(), "[^a-z0-9]", "");
        var n = so(nome);
        if (n.Length < 4)
            return false;
        var e = so(IOPath.GetFileNameWithoutExtension(exe ?? ""));
        return e.StartsWith(n) || so(programa) == n;
    }
    // A janela que apareceu depois do pedido; ou, se o programa ja estava aberto, a que ele trouxe para a
    // frente.
    IntPtr NovaJanela(HashSet<IntPtr> ja, string exe)
    {
        var l = ProgramaAberto.Todos();
        var n = l.FirstOrDefault(
            x => !ja.Contains(x.H) &&
                 (exe == null || string.Equals(Janelas.Dono(x.H), exe, StringComparison.OrdinalIgnoreCase)) &&
                 Janelas.Grande(x.H));
        if (n == null && exe == null)
        {
            var fr = Janelas.GetForegroundWindow();
            if (fr != Alca0)
                n = l.FirstOrDefault(x => x.H == fr && Janelas.Grande(fr));
        }
        return n == null ? IntPtr.Zero : n.H;
    }
    // Jogo com anti-trapaca nunca recebe clique nem tecla daqui: fica com a tela toda e com o controle.
    bool Intocavel(IntPtr h)
    {
        uint p;
        Janelas.GetWindowThreadProcessId(h, out p);
        var c = Vigia.Caminho(p) ?? "";
        if (Mapa.Protegido(IOPath.GetFileNameWithoutExtension(c), null) ||
            Mapa.Protegido(Janelas.Titulo(h), null))
            return true;
        return c.IndexOf(@"\steamapps\common\", StringComparison.OrdinalIgnoreCase) >= 0 &&
               Mapa.Protegido("", Mapa.Raiz(c));
    }

    // ---- Programa que ocupa a tela toda e ja entende o controle. O console espera atras e volta quando ele
    // fecha.
    DispatcherTimer foraRel;
    Func<bool> foraVivo;
    bool foraSteam, foraViu;
    int foraSem;
    DateTime foraDesde;
    void AbrirFora(string nome, string alvo)
    {
        bool st = alvo.StartsWith("steam:");
        try
        {
            Topmost = false;
            Process.Start(new ProcessStartInfo(alvo) { UseShellExecute = true });
        }
        catch (Exception x)
        {
            Falhou(x.Message);
            return;
        }
        var ja = new HashSet<IntPtr>(ProgramaAberto.Todos().Select(x => x.H));
        IntPtr h = IntPtr.Zero;
        Painel("fora", "Abrindo " + nome, null);
        Sumir(telaApps, 260);
        PeDoPainel();
        Esperar(st ? (Func<bool>)(() => Janelas.DaSteam().Any(x => Janelas.Cheia(x, GetSystemMetrics(0), GetSystemMetrics(1)))) : () => { if (h == IntPtr.Zero || !Janelas.IsWindow(h)) h = NovaJanela(ja, null); return h != IntPtr.Zero && Janelas.Aparece(h) && !Janelas.IsIconic(h); }, st);
    }
    void Esperar(Func<bool> vivo, bool steam)
    {
        foraVivo = vivo;
        foraSteam = steam;
        foraViu = false;
        foraSem = 0;
        foraDesde = DateTime.Now;
        modo = "fora";
        if (foraRel == null)
        {
            foraRel = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            foraRel.Tick += (s, e) =>
            {
                if (foraVivo == null)
                {
                    foraRel.Stop();
                    return;
                }
                if (foraVivo())
                {
                    foraSem = 0;
                    if (!foraViu)
                    {
                        foraViu = true;
                        WindowState = WindowState.Minimized;
                    }
                }
                else if (foraViu ? ++foraSem >= 3 : (DateTime.Now - foraDesde).TotalSeconds > 45)
                    VoltarDeFora();
            };
        }
        foraRel.Start();
    }
    void VoltarDeFora()
    {
        if (foraVivo == null)
            return;
        foraVivo = null;
        foraSteam = false;
        foraRel.Stop();
        WindowState = WindowState.Normal;
        Fechar();
        Ocupar();
        Frente();
        mexeu = DateTime.Now;
        VoltarDosApps();
    }
}
