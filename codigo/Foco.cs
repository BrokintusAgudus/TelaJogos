// Andar pelas paginas so com o controle: uma moldura passa de item em item, sem ponteiro na tela.
// Quem diz onde estao os botoes e o proprio programa, pelo recurso de acessibilidade do Windows. Nada e lido
// alem do lugar de cada item.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Interop;
using IOPath = System.IO.Path;

class Foco
{
    public class Item
    {
        public Rect R;
        public AutomationElement E;
        public int S;
        public bool Fora, Sub;
        public Rect? C;
        public Rect Q
        {
            get {
                return C == null ? R
                                 : new Rect(R.X + C.Value.X, R.Y + C.Value.Y, C.Value.Width, C.Value.Height);
            }
        }
        public Point M
        {
            get {
                return new Point(R.X + R.Width / 2, R.Y + R.Height / 2);
            }
        }
    }
    const int TOPO = -1, BAIXO = 98, SOLTO = 99;

    // ---- Escolha, sem depender de nenhum programa
    static double Junto(double a, double b, double c, double d)
    {
        return Math.Min(b, d) - Math.Max(a, c);
    }
    static bool Igual(Rect a, Rect b, double f)
    {
        return Math.Abs(a.X - b.X) < f && Math.Abs(a.Y - b.Y) < f && Math.Abs(a.Right - b.Right) < f &&
               Math.Abs(a.Bottom - b.Bottom) < f;
    }
    static bool Dentro(Rect fora, Rect r)
    {
        return r.Width * r.Height < fora.Width * fora.Height * 0.9 && r.X >= fora.X - 3 &&
               r.Y >= fora.Y - 3 && r.Right <= fora.Right + 3 && r.Bottom <= fora.Bottom + 3;
    }
    static bool Largo(Rect r)
    {
        return r.Width > r.Height * 4;
    }
    // Tira o que confunde: caixas enormes que so guardam outros itens, itens repetidos e o que esta dentro de
    // um cartao que ja e clicavel.
    public static List<Item> Limpar(List<Item> l, Rect area)
    {
        double tela = area.Width * area.Height;
        var v =
            l.Where(i => i.R.Width >= 10 && i.R.Height >= 10 && i.R.Width * i.R.Height < tela * 0.4).ToList();
        v = v.Where(i => i.R.Width * i.R.Height < tela * 0.1 && i.R.Height < area.Height * 0.5 ||
                         v.Count(o => o != i && Dentro(i.R, o.R)) < 3)
                .ToList();
        var r = new List<Item>();
        foreach (var i in v.OrderByDescending(x => x.R.Width * x.R.Height))
        {
            if (r.Any(o => Igual(o.R, i.R, 7) ||
                           !Largo(o.R) && o.R.Width * o.R.Height < tela * 0.1 && Dentro(o.R, i.R)))
                continue;
            r.Add(i);
        }
        return r;
    }
    // Num site, so o titulo do video e um botao, mas a pessoa ve um cartao: miniatura e titulo. A moldura
    // abraca o cartao; o clique continua no titulo.
    public static Rect? Cartao(Item i, IEnumerable<Rect> pais, List<Item> l, Rect area)
    {
        Rect? m = null;
        var r = i.R;
        foreach (var p in pais)
        {
            if (p.IsEmpty || p.Width * p.Height > area.Width * area.Height * 0.2 ||
                p.Height > area.Height * 0.7)
                break;
            if (Largo(p) || p.Height < r.Height * 2.5 || r.Width < p.Width * 0.5 || p.X > r.X + 3 ||
                p.Y > r.Y + 3 || p.Right < r.Right - 3 || p.Bottom < r.Bottom - 3)
                continue;
            if (l.Any(o => o != i && !Igual(o.R, r, 7) && Dentro(p, o.R) && o.R.Width >= p.Width * 0.5))
                break;
            m = new Rect(p.X - r.X, p.Y - r.Y, p.Width, p.Height);
        }
        return m;
    }
    // O que ficou no mesmo lugar depois de a pagina rolar esta preso na tela, como a barra do alto de um
    // site: ela cobre o que passa por baixo.
    static bool Preso(List<Rect> presos, Rect r)
    {
        return presos.Any(p => Igual(p, r, 3));
    }
    public static List<Rect> Parados(List<Item> antes, List<Item> agora, Rect area)
    {
        return agora
            .Where(i => !i.Fora && !i.Sub && i.C == null && i.R.Height < area.Height * 0.1 &&
                        antes.Any(o => !o.Fora && o.C == null && Igual(o.R, i.R, 2)))
            .Select(i => i.R)
            .ToList();
    }
    public static Rect Livre(Rect c, Rect q, List<Rect> presos)
    {
        double y = c.Y;
        foreach (var p in presos)
            if (p.Y < c.Y + c.Height * 0.25 && p.Bottom > y && p.X < q.Right && p.Right > q.X)
                y = p.Bottom + 24;
        return y > c.Y ? new Rect(c.X, y, c.Width, Math.Max(10, c.Bottom - y)) : c;
    }
    List<Rect> presos = new List<Rect>();
    Rect Area(Item i)
    {
        var c = Caixa(i.S);
        return Preso(presos, i.R) ? c : Livre(c, i.Q, presos);
    }
    // Da a cada titulo o cartao dele e marca o que e detalhe dentro de um cartao: foto do canal, tres
    // pontinhos.
    public static void Cartoes(List<Item> l, List<Rect> grupos, Rect area, List<Rect> presos)
    {
        var livres = l.Where(i => !Preso(presos, i.R)).ToList();
        var g = grupos
                    .Where(p => p.Width * p.Height <= area.Width * area.Height * 0.2 &&
                                p.Width >= area.Width * 0.06 && p.Height >= area.Height * 0.08)
                    .OrderBy(p => p.Width * p.Height)
                    .ToList();
        foreach (var i in l)
            if (i.R.Height <= area.Height * 0.12 && i.R.Width >= area.Width * 0.06)
            {
                var r = i.R;
                i.C = Cartao(i,
                             g.Where(p => p.X <= r.X + 3 && p.Y <= r.Y + 3 && p.Right >= r.Right - 3 &&
                                          p.Bottom >= r.Bottom - 3),
                             livres, area);
            }
        var c = l.Where(i => i.C != null).ToList();
        foreach (var i in l)
            i.Sub = i.C == null && c.Any(o => Dentro(o.Q, i.R));
    }
    // Cada parte da pagina que rola sozinha e uma area: lista da esquerda, conteudo, painel da direita. O
    // resto fica no topo ou embaixo.
    public static void Separar(List<Item> l, List<Rect> cx, Rect area)
    {
        foreach (var i in l)
        {
            var m = i.M;
            int s = -9;
            double menor = double.MaxValue;
            for (int k = 0; k < cx.Count; k++)
            {
                var c = cx[k];
                bool nele =
                    c.Contains(m) ||
                    i.Fora && (m.X > c.X && m.X < c.Right && m.Y > c.Y - c.Height * 1.5 &&
                                   m.Y < c.Bottom + c.Height * 1.5 ||
                               m.Y > c.Y && m.Y < c.Bottom && m.X > c.X - c.Width && m.X < c.Right + c.Width);
                double t = c.Width * c.Height;
                if (nele && t < menor)
                {
                    menor = t;
                    s = k;
                }
            }
            if (s == -9)
                s = cx.Count == 0                 ? SOLTO
                    : m.Y < cx.Min(c => c.Y)      ? TOPO
                    : m.Y > cx.Max(c => c.Bottom) ? BAIXO
                                                  : SOLTO;
            i.S = s;
        }
    }
    public static Item Vizinho(IEnumerable<Item> l, Rect a, Tecla t)
    {
        bool deitado = t == Tecla.Esq || t == Tecla.Dir;
        int s = t == Tecla.Dir || t == Tecla.Baixo ? 1 : -1;
        double x = a.X + a.Width / 2, y = a.Y + a.Height / 2, menor = double.MaxValue;
        Item melhor = null;
        foreach (var i in l)
        {
            var r = i.Q;
            if (Igual(r, a, 3) || Dentro(r, a) || Dentro(a, r))
                continue;
            var m = new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
            double frente = deitado ? (m.X - x) * s : (m.Y - y) * s;
            if (frente < 6)
                continue;
            double cobre = deitado ? Junto(r.X, r.Right, a.X, a.Right) : Junto(r.Y, r.Bottom, a.Y, a.Bottom);
            if (cobre > 0.5 * (deitado ? Math.Min(r.Width, a.Width) : Math.Min(r.Height, a.Height)))
                continue; // esta ao lado, nao adiante
            double lado = Math.Max(0, deitado ? -Junto(r.Y, r.Bottom, a.Y, a.Bottom)
                                              : -Junto(r.X, r.Right, a.X, a.Right));
            if (deitado && lado > Math.Max(a.Height, r.Height))
                continue; // para os lados, so o que esta na mesma altura
            double v =
                Math.Max(0, -cobre) + frente * 0.15 + lado * 3 + Math.Abs(deitado ? m.Y - y : m.X - x) * 0.35;
            if (v < menor)
            {
                menor = v;
                melhor = i;
            }
        }
        return melhor;
    }
    // Linha larga com botoes dentro, como uma faixa de musica: direita entra nela, esquerda volta para ela.
    public static Item NaLinha(List<Item> l, Rect a, Tecla t)
    {
        if (t == Tecla.Dir && Largo(a))
            return l.Where(i => !i.Fora && Dentro(a, i.R)).OrderBy(i => i.R.X).FirstOrDefault();
        var pai = l.Where(i => !i.Fora && Largo(i.R) && Dentro(i.R, a))
                      .OrderBy(i => i.R.Width * i.R.Height)
                      .FirstOrDefault();
        if (pai == null || t != Tecla.Esq && t != Tecla.Dir)
            return null;
        var irmao = Vizinho(l.Where(i => !i.Fora && Dentro(pai.R, i.R)), a, t);
        return irmao ?? (t == Tecla.Esq ? pai : null);
    }
    static bool Longe(Item i, Item eu)
    {
        return -Junto(i.Q.X, i.Q.Right, eu.Q.X, eu.Q.Right) > eu.Q.Width * 0.5;
    }
    // Primeiro de cartao em cartao; os detalhes de dentro so quando nao ha mais nada naquela direcao.
    public static Item Ir(List<Item> l, Item eu, Tecla t, bool rola, out bool precisaRolar)
    {
        if (l.Any(i => i.Sub))
        {
            var n = Ir0(l.Where(i => !i.Sub || i == eu).ToList(), eu, t, rola, out precisaRolar);
            if (n != null || precisaRolar)
                return n;
        }
        return Ir0(l, eu, t, rola, out precisaRolar);
    }
    static Item Ir0(List<Item> l, Item eu, Tecla t, bool rola, out bool precisaRolar)
    {
        precisaRolar = false;
        var n = NaLinha(l, eu.R, t);
        if (n != null)
            return n;
        bool emPe = t == Tecla.Cima || t == Tecla.Baixo;
        n = Vizinho(l.Where(i => i.S == eu.S && !i.Fora), eu.Q, t);
        if (emPe && n != null && Longe(n, eu))
            n = Vizinho(l.Where(i => i.S == eu.S && !Longe(i, eu)), eu.Q, t) ??
                n; // o de baixo, mesmo fora da tela, ganha de um botao la no canto
        if (t == Tecla.Cima && eu.C != null && n != null && n.C == null)
            n = Vizinho(l.Where(i => i.S == eu.S && i.C != null && !Longe(i, eu)), eu.Q, t) ??
                n; // a barra presa no alto da pagina fica na frente dos videos de cima
        n = n ??
            Vizinho(l.Where(i => i.S == eu.S && i.Fora &&
                                 (emPe ? Junto(i.R.X, i.R.Right, eu.R.X, eu.R.Right) > -eu.R.Width
                                       : Junto(i.R.Y, i.R.Bottom, eu.R.Y, eu.R.Bottom) > eu.R.Height * 0.4)),
                    eu.Q, t);
        if (n != null)
            return n;
        if (emPe && rola)
        {
            precisaRolar = true;
            return null;
        }
        return Vizinho(l.Where(i => i.S != eu.S && !i.Fora), eu.Q, t);
    }
    public static Item Perto(IEnumerable<Item> l, Point p)
    {
        return l.OrderBy(i => (i.M - p).Length).FirstOrDefault();
    }
    // O primeiro item de uma area: o mais alto, depois o mais a esquerda.
    static Item Primeiro(IEnumerable<Item> l)
    {
        return l.OrderBy(i => i.R.Y + i.R.X * 0.25).FirstOrDefault();
    }

    // ---- Leitura do programa, em linha propria
    [DllImport("oleacc.dll")]
    static extern int AccessibleObjectFromWindow(IntPtr h, uint o, ref Guid g,
                                                 [MarshalAs(UnmanagedType.Interface)] out object a);
    static readonly System.Windows.Automation.Condition
        foca = new AndCondition(new PropertyCondition(AutomationElement.IsKeyboardFocusableProperty, true),
                                new PropertyCondition(AutomationElement.IsEnabledProperty, true)),
        rolavel =
            new AndCondition(new PropertyCondition(AutomationElement.IsScrollPatternAvailableProperty, true),
                             new PropertyCondition(ScrollPattern.VerticallyScrollableProperty, true),
                             new PropertyCondition(AutomationElement.IsOffscreenProperty, false));
    static readonly System.Windows.Automation.Condition grupo =
        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Group);
    public volatile bool Site;
    readonly Queue<Action> fila = new Queue<Action>();
    readonly AutoResetEvent ja = new AutoResetEvent(false);
    Thread fio;
    volatile bool fim;
    IntPtr h;
    Rect area;
    List<Item> l = new List<Item>();
    List<Rect> cx = new List<Rect>();
    List<AutomationElement> cxE = new List<AutomationElement>();
    readonly Dictionary<int, Rect> guardado = new Dictionary<int, Rect>();
    Item eu;
    DateTime lido, lidoCx, segue, clicou, olhar, entrou;
    double porEntalhe = 100;
    int tentou, parado;
    double antesY;
    Tecla depois;
    volatile bool tem;
    Rect aqui = Rect.Empty;
    readonly object tranca = new object();
    string titulo = "";
    public int Quantos, Tempo, Vezes;
    bool novoMenu;
    Point pMenu;
    HashSet<string> haviam;
    public Action<Rect> Mudou;
    public bool Tem
    {
        get {
            return tem;
        }
    }
    public Rect Aqui
    {
        get {
            lock (tranca) return aqui;
        }
    }
    public void Entrar(IntPtr janela, Rect a)
    {
        Pedir(() =>
              {
                  h = janela;
                  area = a;
                  try
                  {
                      porEntalhe = Math.Max(100, GetDpiForWindow(janela) * 100.0 / 96);
                  }
                  catch (EntryPointNotFoundException)
                  {
                  }
                  eu = null;
                  l.Clear();
                  presos.Clear();
                  cx.Clear();
                  cxE.Clear();
                  guardado.Clear();
                  tem = mexido = dorme = false;
                  ativo = DateTime.Now;
                  lidoCx = lido = DateTime.MinValue;
                  entrou = DateTime.Now;
                  Acordar();
              });
        if (fio == null)
        {
            fio = new Thread(Rodar) { IsBackground = true, Name = "foco" };
            fio.SetApartmentState(ApartmentState.MTA);
            fio.Start();
        }
    }
    public void Area(Rect a)
    {
        Pedir(() =>
              {
                  if (area != a)
                  {
                      area = a;
                      lidoCx = lido = DateTime.MinValue;
                  }
              });
    }
    public void Parar()
    {
        Pedir(() =>
              {
                  h = IntPtr.Zero;
                  eu = null;
                  tem = false;
                  l.Clear();
              });
    }
    // Ler a pagina custa caro ao navegador, que para um instante para responder. Quem esta so assistindo nao
    // precisa disso: em tela cheia a leitura para, e depois de 12 segundos sem mexer a moldura descansa.
    volatile bool dorme, cheia;
    DateTime ativo;
    const double DESCANSA = 12;
    public bool Dorme
    {
        get {
            return dorme;
        }
    }
    public void Cheia(bool c)
    {
        if (c == cheia)
            return;
        cheia = c;
        if (!c)
            Pedir(() =>
                  {
                      ativo = DateTime.Now;
                      dorme = false;
                      lidoCx = lido = DateTime.MinValue;
                  });
    }
    public void Chamar()
    {
        Pedir(() =>
              {
                  Mexeu();
                  if (eu != null)
                      Por(eu);
              });
    }
    void Mexeu()
    {
        ativo = DateTime.Now;
        mexido = true;
        if (dorme)
        {
            dorme = false;
            Conferir();
        }
    }
    // Milissegundos ate a proxima leitura. Pagina pesada e lida com menos frequencia.
    public static int Espera(bool nada, bool anda, bool clicou, bool procura, int tempo)
    {
        return nada                ? 60000
               : anda              ? 25
               : clicou || procura ? Math.Max(250, tempo * 3)
                                   : Math.Max(1200, tempo * 15);
    }
    bool mexido;
    public void Mover(Tecla t)
    {
        Pedir(() =>
              {
                  Mexeu();
                  Andar(t, true);
              });
    }
    public void Trocar(int d)
    {
        Pedir(() =>
              {
                  Mexeu();
                  TrocarArea(d);
              });
    }
    public void Clicou(bool menu, Point p)
    {
        Pedir(() =>
              {
                  mexido = true;
                  dorme = false;
                  ativo = clicou = DateTime.Now;
                  novoMenu = menu;
                  pMenu = p;
                  if (menu)
                      haviam = new HashSet<string>(l.Select(i => Nome(i.R)));
              });
    }
    // A pessoa rolou com a alavanca: se o item saiu da tela, a moldura fica com o mais perto do meio.
    public void Rolou()
    {
        Pedir(() =>
              {
                  mexido = true;
                  dorme = false;
                  ativo = DateTime.Now;
                  segue = DateTime.Now.AddMilliseconds(700);
                  solta = true;
              });
    }
    bool solta;
    static string Nome(Rect r)
    {
        return (int)(r.X / 4) + "," + (int)(r.Y / 4) + "," + (int)(r.Width / 4);
    }
    [DllImport("user32.dll")]
    static extern uint GetDpiForWindow(IntPtr h);
    void Pedir(Action a)
    {
        lock (fila)
        {
            if (fila.Count < 6)
                fila.Enqueue(a);
        }
        ja.Set();
    }
    void Acordar()
    {
        var g = new Guid("618736E0-3C3D-11CF-810C-00AA00389B71");
        object o;
        foreach (var x in Janelas.Filhas(h))
            try
            {
                AccessibleObjectFromWindow(x, 0xFFFFFFFC, ref g, out o);
                AccessibleObjectFromWindow(x, 1, ref g, out o);
            }
            catch (Exception)
            {
            }
    } // sem este pedido, alguns programas so mostram a moldura da janela
    void Rodar()
    {
        while (!fim)
        {
            bool anda = DateTime.Now < segue;
            ja.WaitOne(Espera(h == IntPtr.Zero || dorme || cheia, anda,
                              (DateTime.Now - clicou).TotalSeconds < 2,
                              !tem && (DateTime.Now - entrou).TotalSeconds < 15, Tempo));
            try
            {
                Action a;
                while (true)
                {
                    lock (fila) a = fila.Count > 0 ? fila.Dequeue() : null;
                    if (a == null)
                        break;
                    a();
                }
                if (h == IntPtr.Zero || dorme || cheia)
                    continue;
                if (DateTime.Now >= segue && (DateTime.Now - ativo).TotalSeconds > DESCANSA)
                {
                    dorme = true;
                    if (Mudou != null)
                        Mudou(Rect.Empty);
                    continue;
                }
                if (DateTime.Now < segue)
                    Seguir();
                else
                    Conferir();
            }
            catch (ElementNotAvailableException)
            {
                lido = DateTime.MinValue;
            }
            catch (COMException)
            {
                lido = DateTime.MinValue;
            }
            catch (InvalidOperationException)
            {
                lido = DateTime.MinValue;
            }
            catch (Exception)
            {
                Thread.Sleep(200);
            }
        }
    }
    void Ler()
    {
        var re = System.Diagnostics.Stopwatch.StartNew();
        var raiz = AutomationElement.FromHandle(h);
        var c = new CacheRequest { TreeFilter = Automation.RawViewCondition };
        c.Add(AutomationElement.BoundingRectangleProperty);
        c.Add(AutomationElement.IsOffscreenProperty);
        c.Add(AutomationElement.IsKeyboardFocusableProperty);
        c.Add(AutomationElement.IsEnabledProperty);
        c.Add(AutomationElement.IsScrollPatternAvailableProperty);
        c.Add(ScrollPattern.VerticallyScrollableProperty);
        c.Add(AutomationElement.ControlTypeProperty);
        using (c.Activate())
        {
            // Uma pergunta so para botoes, areas que rolam e cartoes: o navegador percorre a pagina uma vez,
            // nao tres.
            bool areas = (DateTime.Now - lidoCx).TotalSeconds > 4 || (DateTime.Now - clicou).TotalSeconds < 2;
            var pede = new List<System.Windows.Automation.Condition> { foca };
            if (areas)
                pede.Add(rolavel);
            if (Site)
                pede.Add(grupo);
            var tudo =
                raiz.FindAll(TreeScope.Descendants, pede.Count == 1 ? foca : new OrCondition(pede.ToArray()))
                    .Cast<AutomationElement>()
                    .ToList();
            if (areas)
            {
                cx.Clear();
                cxE.Clear();
                foreach (var e in tudo.Where(x => true.Equals(x.GetCachedPropertyValue(
                                                      AutomationElement.IsScrollPatternAvailableProperty)) &&
                                                  true.Equals(x.GetCachedPropertyValue(
                                                      ScrollPattern.VerticallyScrollableProperty)) &&
                                                  !x.Cached.IsOffscreen))
                {
                    var r = e.Cached.BoundingRectangle;
                    if (r.IsEmpty || r.Width < area.Width * 0.09 || r.Height < area.Height * 0.18)
                        continue;
                    r.Intersect(area);
                    if (r.IsEmpty || r.Height < area.Height * 0.15 || cx.Any(z => Igual(z, r, 12)))
                        continue;
                    cx.Add(r);
                    cxE.Add(e);
                }
                lidoCx = DateTime.Now;
            }
            var n = new List<Item>();
            foreach (var e in tudo.Where(x => x.Cached.IsKeyboardFocusable && x.Cached.IsEnabled))
            {
                var r = e.Cached.BoundingRectangle;
                if (r.IsEmpty)
                    continue;
                n.Add(new Item { R = r, E = e,
                                 Fora = e.Cached.IsOffscreen ||
                                        !area.Contains(new Point(r.X + r.Width / 2, r.Y + r.Height / 2)) });
            }
            var perto = area;
            perto.Inflate(area.Width, area.Height * 1.5);
            n = Limpar(n.Where(i => perto.Contains(i.M)).ToList(), area);
            if (Site)
            {
                var gs = new List<Rect>();
                foreach (var e in tudo.Where(x => x.Cached.ControlType == ControlType.Group))
                {
                    var r = e.Cached.BoundingRectangle;
                    if (!r.IsEmpty)
                        gs.Add(r);
                }
                Cartoes(n, gs, area, presos);
            }
            Separar(n, cx, area);
            l = n;
        }
        Vezes++;
        lido = DateTime.Now;
        Quantos = l.Count(i => !i.Fora);
        Tempo = (int)re.ElapsedMilliseconds;
    }
    public Rect Moldura
    {
        get {
            lock (tranca) return quadro;
        }
    }
    Rect quadro = Rect.Empty;
    void Por(Item i)
    {
        eu = i;
        lock (tranca)
        {
            aqui = i == null ? Rect.Empty : i.R;
            quadro = i == null ? Rect.Empty : i.Q;
        }
        if (i != null && !i.Fora)
            guardado[i.S] = i.R;
        tem = i != null && Quantos >= 3;
        if (i != null && Mudou != null)
        {
            var v = i.Q;
            v.Intersect(Caixa(i.S));
            Mudou(v.IsEmpty ? i.Q : v);
        }
    }
    // De tempos em tempos: a pagina mudou? o item ainda existe?
    void Conferir()
    {
        if (solta)
        {
            solta = false;
            Ler();
            if (eu != null && !Vista(eu))
            {
                var ar = Caixa(eu.S);
                var o = Perto(l.Where(i => i.S == eu.S && !i.Fora && ar.Contains(i.M)),
                              new Point(ar.X + ar.Width / 2, ar.Y + ar.Height / 2));
                if (o != null)
                {
                    Por(o);
                    return;
                }
            }
        }
        if (!tem && (DateTime.Now - entrou).TotalSeconds < 12)
            Acordar();
        Ler();
        bool clique = (DateTime.Now - clicou).TotalSeconds < 2;
        if (novoMenu && clique)
        {
            var m = l.Where(i => !i.Fora && !haviam.Contains(Nome(i.R))).ToList();
            if (m.Count > 1)
            {
                novoMenu = false;
                Por(Primeiro(m.Where(i => (i.M - pMenu).Length < area.Height * 0.6)) ?? Primeiro(m));
                return;
            }
        }
        if (eu == null || !mexido && (DateTime.Now - entrou).TotalSeconds < 9)
        {
            var e0 = eu;
            Comecar();
            if (eu != null || e0 == null)
                return;
        } /* a pagina ainda esta aparecendo: enquanto ninguem mexeu, a moldura procura o melhor comeco */
        var igual = l.FirstOrDefault(i => i.S == eu.S && Igual(i.R, eu.R, 14));
        if (igual != null)
        {
            if (igual.C == null)
                igual.C = eu.C;
            if (igual.R != eu.R || !tem)
                Por(igual);
            else
                eu = igual;
            return;
        }
        Rect vivo = Rect.Empty;
        try
        {
            vivo = eu.E.Current.BoundingRectangle;
        }
        catch (Exception)
        {
        }
        if (!vivo.IsEmpty && vivo.Width > 0)
        {
            var v = l.FirstOrDefault(i => Igual(i.R, vivo, 14));
            if (v != null && !v.Fora)
            {
                Por(v);
                return;
            }
        }
        var mesma = l.Where(i => i.S == eu.S && !i.Fora).ToList();
        var s = clique ? Primeiro(mesma) : Perto(mesma, eu.M);
        if (s != null)
            Por(s);
        else
            Comecar();
    }
    // Ao entrar, a moldura ja nasce no conteudo, que e a maior area.
    void Comecar()
    {
        var v = l.Where(i => !i.Fora).ToList();
        if (v.Count < 3)
        {
            tem = false;
            return;
        }
        int s = -9;
        double maior = 0;
        for (int k = 0; k < cx.Count; k++)
            if (cx[k].Width * cx[k].Height > maior && v.Any(i => i.S == k))
            {
                maior = cx[k].Width * cx[k].Height;
                s = k;
            }
        var da = v.Where(i => i.S == s).ToList();
        bool toda = s < 0 || maior > area.Width * area.Height * 0.75;
        Por(Inicial(da.Count > 0 ? da : v, area, toda) ?? Primeiro(v));
    }
    // Pagina de cartoes: comeca no primeiro cartao. Quando a pagina inteira e uma area so, como nos sites,
    // pula o cabecalho.
    public static Item Inicial(List<Item> l, Rect a, bool toda)
    {
        var g = l.Where(i => !Largo(i.R) && i.R.Width * i.R.Height > a.Width * a.Height * 0.012).ToList();
        if (g.Count >= 3)
            return Primeiro(g);
        return (toda ? Primeiro(l.Where(i => i.M.Y > a.Y + a.Height * 0.22 && i.R.Width > a.Width * 0.1))
                     : null) ??
               Primeiro(l);
    }
    Rect Caixa(int s)
    {
        return s >= 0 && s < cx.Count ? cx[s] : area;
    }
    bool Vista(Item i)
    {
        var c = Area(i);
        var r = i.Q;
        return !i.Fora && r.Y >= c.Y - 4 && r.Bottom <= c.Bottom + 4 ||
               r.Height > c.Height * 0.8 && c.Contains(i.M);
    }
    double Onde(int s)
    {
        try
        {
            return s >= 0 && s < cxE.Count ? ((ScrollPattern)cxE[s].GetCurrentPattern(ScrollPattern.Pattern))
                                                 .Current.VerticalScrollPercent
                                           : -1;
        }
        catch (Exception)
        {
            return -1;
        }
    }
    void Andar(Tecla t, bool primeira)
    {
        if (h == IntPtr.Zero)
            return;
        if ((DateTime.Now - lido).TotalMilliseconds > 1500 || DateTime.Now < segue)
            Ler();
        if (eu == null)
        {
            Comecar();
            return;
        }
        Reler();
        double p = t == Tecla.Cima || t == Tecla.Baixo ? Onde(eu.S) : -1;
        bool pode = primeira && p >= 0 && (t == Tecla.Baixo ? p < 99.5 : p > 0.5), rolar;
        var n = Ir(l, eu, t, pode, out rolar);
        if (rolar)
        {
            var c = Caixa(eu.S);
            depois = t;
            Rolar(c, (t == Tecla.Baixo ? 1 : -1) * c.Height * 0.45);
            tentou = 9;
            return;
        }
        depois = Tecla.Nada;
        if (n == null)
            return;
        Por(n);
        tentou = 0;
        Trazer();
    }
    void Reler()
    {
        try
        {
            var r = eu.E.Current.BoundingRectangle;
            if (!r.IsEmpty && r.Width > 0)
                eu.R = r;
        }
        catch (Exception)
        {
        }
    }
    void TrocarArea(int d)
    {
        if (h == IntPtr.Zero)
            return;
        Ler();
        if (eu == null)
        {
            Comecar();
            return;
        }
        var v = l.Where(i => !i.Fora)
                    .GroupBy(i => i.S)
                    .Where(g => g.Count() > 0)
                    .OrderBy(g => g.Key == TOPO    ? -1e9
                                  : g.Key == BAIXO ? 1e9
                                  : g.Key == SOLTO ? 1e8
                                                   : cx[g.Key].X * 10 + cx[g.Key].Y)
                    .ToList();
        if (v.Count < 2)
            return;
        int k = v.FindIndex(g => g.Key == eu.S);
        var a = v[((k < 0 ? 0 : k + d) + v.Count) % v.Count];
        Rect r;
        Por(guardado.TryGetValue(a.Key, out r) ? Perto(a, new Point(r.X + r.Width / 2, r.Y + r.Height / 2))
                                               : Primeiro(a));
        tentou = 0;
        Trazer();
    }
    // Rola a pagina ate o item ficar inteiro na tela. Primeiro com a roda, que e macia; se o programa nao
    // obedecer, pede direto a ele.
    void Trazer()
    {
        if (Vista(eu))
            return;
        var c = Area(eu);
        segue = DateTime.Now.AddMilliseconds(900);
        parado = 0;
        antesY = eu.R.Y;
        tentou++;
        if (tentou > 2 || eu.Q.Y >= c.Y - 4 && eu.Q.Bottom <= c.Bottom + 4)
        {
            try
            {
                ((ScrollItemPattern)eu.E.GetCurrentPattern(ScrollItemPattern.Pattern)).ScrollIntoView();
            }
            catch (Exception)
            {
            }
            return;
        }
        var qd = eu.Q;
        Rolar(c, qd.Y + qd.Height / 2 - (c.Y + c.Height / 2));
    }
    void Rolar(Rect c, double px)
    {
        int d = (int)Math.Round(-px / porEntalhe * 120);
        if (d == 0)
            return;
        segue = DateTime.Now.AddMilliseconds(900);
        parado = 0;
        antesY = eu.R.Y;
        pedido = px;
        Janelas.Rolar(h, (int)(c.X + c.Width / 2), (int)(c.Y + c.Height / 2), d);
    }
    double pedido;
    // Enquanto a pagina rola, a moldura vai junto com o item.
    void Seguir()
    {
        if (eu == null)
            return;
        double y0 = eu.R.Y;
        Reler();
        if (Math.Abs(eu.R.Y - y0) > 0.5 || eu.R.X != aqui.X)
        {
            parado = 0;
            var c = Caixa(eu.S);
            eu.Fora = !c.Contains(eu.M);
            lock (tranca)
            {
                aqui = eu.R;
                quadro = eu.Q;
            }
            if (Mudou != null && !solta && tentou != 9)
            {
                var r = eu.Q;
                r.Intersect(c);
                if (!r.IsEmpty)
                    Mudou(r);
            }
            return;
        }
        if (++parado < 7)
            return;
        if (solta)
        {
            segue = DateTime.MinValue;
            return;
        }
        double andou = antesY - eu.R.Y;
        if (pedido != 0 && Math.Abs(andou) > 30 && Math.Abs(pedido) > 60 && tentou <= 2)
        {
            double q = andou / pedido * porEntalhe;
            if (q > 20 && q < 600)
                porEntalhe = porEntalhe * 0.3 + q * 0.7;
        }
        pedido = 0;
        segue = DateTime.MinValue;
        var antes = l;
        Ler();
        if (Math.Abs(andou) > 60)
        {
            int np = presos.Count;
            presos = Parados(antes, l, area);
            if (np == 0 && presos.Count > 0)
                Ler();
        }
        if (depois != Tecla.Nada)
        {
            var t = depois;
            depois = Tecla.Nada;
            tentou = 0;
            Andar(t, false);
            return;
        }
        var novo = l.FirstOrDefault(i => Igual(i.R, eu.R, 6));
        if (novo != null)
        {
            if (novo.C == null)
                novo.C = eu.C;
            eu = novo;
        }
        if (!Vista(eu) && tentou < 3)
            Trazer();
        else
            Por(eu);
    }

    public static IEnumerable<string> Testar()
    {
        yield return (Espera(true, true, true, true, 0) == 60000 &&
                              Espera(false, true, false, false, 90) == 25 &&
                              Espera(false, false, false, false, 20) == 1200 &&
                              Espera(false, false, false, false, 200) == 3000 &&
                              Espera(false, false, true, false, 20) == 250
                          ? "PASSOU  "
                          : "FALHOU  ") +
            "moldura: descansa com quem so assiste e le menos a pagina pesada";
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var a = new Rect(0, 64, 1920, 1016);
        var l = new List<Item>();
        Action<double, double, double, double> p = (x, y, w, h) =>
            l.Add(new Item { R = new Rect(x, y, w, h), Fora = y > 960 });
        var cx = new List<Rect> { new Rect(10, 150, 300, 800), new Rect(330, 150, 1100, 800) };
        p(20, 80, 60, 44);
        p(500, 76, 500, 52);
        for (int i = 0; i < 8; i++)
            p(20, 160 + i * 70, 280, 64);
        for (int k = 0; k < 4; k++)
        {
            p(350 + k * 260, 200, 240, 300);
            p(370 + k * 260, 460, 100, 24);
        }
        for (int i = 0; i < 8; i++)
        {
            p(350, 560 + i * 60, 1060, 56);
            p(1300, 570 + i * 60, 36, 36);
            p(1350, 570 + i * 60, 36, 36);
        }
        p(900, 1000, 60, 60);
        l.Last().Fora = false;
        p(330, 150, 1100, 800);
        var v = Limpar(l, a);
        Separar(v, cx, a);
        Func<double, double, Item> em = (x, y) => v.First(i => i.R.X == x && i.R.Y == y);
        bool rl;
        Func<Item, Tecla, bool, Item> ir = (i, t, rola) => Ir(v, i, t, rola, out rl);
        yield return r("moldura: tira caixas grandes e itens dentro de cartao",
                       v.All(i => i.R.Width < 1100) && !v.Any(i => i.R.Y == 460) &&
                           v.Count(i => i.R.Y == 200) == 4 && em(20, 80).S == TOPO &&
                           em(900, 1000).S == BAIXO && em(20, 160).S == 0 && em(350, 200).S == 1);
        yield return r("moldura: anda na area antes de sair dela",
                       ir(em(350, 200), Tecla.Dir, false) == em(610, 200) &&
                           ir(em(350, 200), Tecla.Esq, false).S == 0 &&
                           ir(em(610, 200), Tecla.Baixo, false) == em(350, 560) &&
                           ir(em(20, 160), Tecla.Dir, false) == em(350, 200) &&
                           ir(em(350, 200), Tecla.Cima, false).S == TOPO);
        yield return r("moldura: entra na linha e volta para ela",
                       ir(em(350, 560), Tecla.Dir, false) == em(1300, 570) &&
                           ir(em(1300, 570), Tecla.Dir, false) == em(1350, 570) &&
                           ir(em(1300, 570), Tecla.Esq, false) == em(350, 560) &&
                           ir(em(1350, 570), Tecla.Baixo, false) == em(1350, 630));
        {
            var tit = new Item { R = new Rect(420, 700, 480, 40) };
            var canal = new Item { R = new Rect(420, 745, 160, 22) };
            var viz = new Item { R = new Rect(980, 700, 480, 40) };
            var ls = new List<Item> { tit, canal, viz };
            var cart = new Rect(380, 380, 556, 430);
            var pais = new[] { new Rect(420, 700, 500, 90), cart, new Rect(370, 370, 1700, 5000) };
            var q = Cartao(tit, pais, ls, a);
            tit.C = q;
            yield return r("moldura: abraca a miniatura e o titulo do video",
                           q != null && tit.Q == cart && Cartao(canal, pais, ls, a) == null &&
                               Cartao(tit, new[] { new Rect(380, 380, 1100, 430) }, ls, a) == null);
            tit.C = null;
            Cartoes(ls, new List<Rect> { cart, new Rect(940, 380, 556, 430) }, a, new List<Rect>());
            bool q0;
            yield return r("moldura: anda de video em video, sem parar na foto do canal",
                           canal.Sub && !viz.Sub && Ir(ls, tit, Tecla.Dir, false, out q0) == viz &&
                               Ir(ls, viz, Tecla.Esq, false, out q0) == tit);
            var pontos = new Item { R = new Rect(1500, 850, 40, 40) };
            var baixo = new Item { R = new Rect(420, 1100, 480, 40), Fora = true };
            ls.Add(pontos);
            ls.Add(baixo);
            yield return r("moldura: descer vai para o video de baixo, nao para um botao no canto",
                           Ir(ls, tit, Tecla.Baixo, true, out q0) == baixo &&
                               Ir(ls, viz, Tecla.Baixo, true, out q0) != null);
            var barra = new Item { R = new Rect(420, 100, 120, 40) };
            var alto =
                new Item { R = new Rect(420, 240, 480, 40), Fora = true, C = new Rect(-40, -320, 556, 430) };
            ls.Add(barra);
            bool topo = Ir(ls, tit, Tecla.Cima, true, out q0) == barra;
            ls.Add(alto);
            yield return r("moldura: subir passa pela barra presa no alto",
                           topo && Ir(ls, tit, Tecla.Cima, true, out q0) == alto);
            var de = new List<Item> { barra, tit };
            var pa =
                new List<Item> { new Item { R = barra.R }, new Item { R = new Rect(420, 300, 480, 40) } };
            var pr = Parados(de, pa, a);
            var lv = Livre(a, cart, pr);
            yield return r("moldura: nota a barra presa e desconta o espaco dela",
                           pr.Count == 1 && pr[0] == barra.R && lv.Y == 164 && lv.Bottom == a.Bottom &&
                               Livre(a, new Rect(1200, 300, 300, 300), pr) == a);
            var larga = new Item { R = new Rect(400, 500, 400, 40) };
            var so = new List<Item> { new Item { R = tit.R }, larga };
            Cartoes(so, new List<Rect> { cart }, a, new List<Rect>());
            bool sem = so[0].C == null;
            Cartoes(so, new List<Rect> { cart }, a, new List<Rect> { larga.R });
            yield return r("moldura: barra por cima do video nao desfaz o cartao", sem && so[0].C != null);
        }
        bool pedeu;
        Ir(v, em(20, 650), Tecla.Baixo, true, out pedeu);
        var ult = ir(em(350, 920), Tecla.Baixo, true);
        yield return r("moldura: no fim da area rola antes de sair", pedeu && ult == em(350, 980));
        yield return r("moldura: botoes da mesma linha com alturas diferentes nao contam como abaixo",
                       ir(em(20, 80), Tecla.Baixo, false).S == 0 &&
                           ir(em(20, 80), Tecla.Dir, false) == em(500, 76));
    }
}

partial class Inicio
{
    // ---- Modo moldura dentro dos aplicativos
    Foco foco;
    bool rodouFoco;
    DateTime guardaMouse;
    bool contouFoco;
    bool ComFoco
    {
        get {
            return dentro && !appSemFoco && !proprio && bots.Moldura && !solta && !cheia && !tecAberto && foco != null &&
                   foco.Tem;
        }
    }
    Rect AreaDoApp
    {
        get {
            return new Rect(XA, AltBarra, LA, H0 - AltBarra);
        }
    }
    // Com a tela de carregamento na frente, a moldura espera: ela so aparece junto com o aplicativo.
    bool esperaCortina;
    void DepoisDaCortina()
    {
        if (esperaCortina)
            return;
        esperaCortina = true;
        var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        t.Tick += (o, e) =>
        {
            if (dentro && Coberto)
                return;
            t.Stop();
            esperaCortina = false;
            if (dentro && ComFoco && foco != null && foco.Tem)
                foco.Mudou(foco.Moldura);
        };
        t.Start();
    }
    void LigarFoco()
    {
        if (!bots.Moldura || solta || !dentro || proprio)
        {
            PararFoco();
            return;
        }
        if (foco == null)
        {
            foco = new Foco();
            foco.Mudou = r => Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input,
                                                     (Action)(() =>
                                                              {
                                                                  if (r.IsEmpty)
                                                                  {
                                                                      if (contorno != null)
                                                                          contorno.Apagar();
                                                                      return;
                                                                  }
                                                                  if (!ComFoco || ratoNaMao)
                                                                      return;
                                                                  Despertar();
                                                                  if (Coberto)
                                                                  {
                                                                      DepoisDaCortina();
                                                                      return;
                                                                  }
                                                                  if (contorno == null)
                                                                      contorno = new Contorno();
                                                                  contorno.Guiar(r);
                                                                  if (!contouFoco)
                                                                  {
                                                                      contouFoco = true;
                                                                      Estacionar();
                                                                      DicasDaBarra();
                                                                  }
                                                              }));
        }
        contouFoco = false;
        foco.Site = !noDiscord && !outro;
        foco.Entrar(daFrente, AreaDoApp);
    }
    void PararFoco()
    {
        if (foco != null)
            foco.Parar();
        if (contorno != null)
            contorno.Apagar();
        contouFoco = false;
    }
    // O ponteiro espera no canto, onde ninguem ve. So sai de la no instante do clique.
    void Estacionar()
    {
        Rato.SetCursorPos(W0 - 1, H0 - 1);
        guardaMouse = DateTime.MinValue;
    }
    void AlternarMoldura()
    {
        bots.Moldura = !bots.Moldura;
        bots.Guardar(dir);
        Toque.Tocar("trocar");
        if (bots.Moldura)
            LigarFoco();
        else
        {
            var r = foco == null ? Rect.Empty : foco.Aqui;
            PararFoco();
            fx = r.IsEmpty ? XA + LA / 2 : r.X + r.Width / 2;
            fy = r.IsEmpty ? H0 / 2 : r.Y + r.Height / 2;
            Rato.SetCursorPos((int)fx, (int)fy);
        }
        DicasDaBarra();
    }
    // Um passo por quadro no modo moldura.
    void NoFoco(double dt, bool clique, bool outroClique, bool volta, int novo, List<Tecla> novas,
                DateTime agora)
    {
        if (contorno != null)
            contorno.Passo(dt);
        if (guardaMouse != DateTime.MinValue && agora > guardaMouse && !clique && !outroClique)
            Estacionar();
        var r = foco.Aqui;
        int mx = (int)(r.X + r.Width / 2), my = (int)(r.Y + r.Height / 2);
        if (foco.Dorme && (clique || outroClique))
        {
            foco.Chamar();
            soltar = direito = true;
        } // a moldura estava descansando: o primeiro toque so a traz de volta
        if (soltar)
        {
            if (!clique && !volta)
                soltar = false;
        }
        else
        {
            if (clique != clicando && !r.IsEmpty)
            {
                clicando = clique;
                if (clique)
                {
                    Rato.SetCursorPos(mx, my);
                    if (contorno != null)
                        contorno.Apertar();
                    Rato.Botao(true);
                }
                else
                {
                    bool texto = Rato.EmTexto();
                    Rato.Botao(false);
                    if (NoSpotify && r.Width > LA * 0.3 && r.Width > r.Height * 4)
                    {
                        Rato.Botao(true);
                        Rato.Botao(false);
                    }
                    guardaMouse = agora.AddMilliseconds(260);
                    foco.Clicou(false, new Point(mx, my));
                    if (texto)
                    {
                        AbrirTeclado(null);
                        return;
                    }
                }
            }
            if (outroClique && !direito)
            {
                direito = true;
                Rato.SetCursorPos(mx, my);
                Rato.Botao(true, true);
                Rato.Botao(false, true);
                guardaMouse = agora.AddMilliseconds(260);
                foco.Clicou(true, new Point(mx, my));
            }
            else if (!outroClique)
                direito = false;
            if (volta && !voltando)
            {
                voltando = true;
                voltou = agora;
            }
            else if (voltando && volta && (agora - voltou).TotalMilliseconds > 700)
            {
                voltando = false;
                soltar = true;
                FecharPagina();
                return;
            }
            else if (!volta && voltando)
            {
                voltando = false;
                if (noDiscord)
                    Rato.Tecla(0x1B);
                else
                    Rato.Tecla(0x25, 0x12);
                foco.Clicou(false, new Point(mx, my));
            }
        }
        for (int k = 0; k < Botoes.N; k++)
            if ((novo & 1 << k) != 0)
            {
                var f = bots.Faz[k];
                if ((k == 4 || k == 5) && (f == "Anterior" || f == "Próximo"))
                {
                    Toque.Tocar("mover");
                    foco.Trocar(k == 4 ? -1 : 1);
                }
                else
                    Fazer(f);
                if (!dentro || tecAberto)
                    return;
            }
        foreach (var t in novas)
            if (t == Tecla.Cima || t == Tecla.Baixo || t == Tecla.Esq || t == Tecla.Dir)
            {
                Toque.Tocar("mover");
                foco.Mover(t);
            }
            else if (t == Tecla.PS || t == Tecla.Criar)
            {
                Apertar(t);
                if (!dentro || tecAberto)
                    return;
            }
    }
}
