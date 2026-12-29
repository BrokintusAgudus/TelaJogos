// O teclado da tela acompanha o campo onde a pessoa digita: acha o campo, puxa ele para a parte visivel,
// contorna e repete o texto em letra grande.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Text;

// Le o campo em uso numa linha propria, para o teclado nunca engasgar. O texto so fica na tela: nada e
// guardado.
class Leitor
{
    public class Lido
    {
        public bool Tem, Senha;
        public Rect Onde;
        public string Antes = "", Depois = "", Nome = "";
        public bool Igual(Lido o)
        {
            return o != null && o.Tem == Tem && o.Senha == Senha && o.Onde == Onde && o.Antes == Antes &&
                   o.Depois == Depois && o.Nome == Nome;
        }
    }
    volatile bool vivo = true;
    readonly AutoResetEvent ja = new AutoResetEvent(false);
    public Leitor(IntPtr h, int x, int y, bool busca, Action<Lido> fim)
    {
        var t = new Thread(() => Rodar(h, x, y, busca, fim)) { IsBackground = true };
        t.SetApartmentState(ApartmentState.MTA);
        t.Start();
    }
    public void Parar()
    {
        vivo = false;
        ja.Set();
    }
    public void Agora()
    {
        ja.Set();
    }
    void Rodar(IntPtr h, int x, int y, bool busca, Action<Lido> fim)
    {
        uint pid;
        Janelas.GetWindowThreadProcessId(h, out pid);
        if (busca)
            try
            {
                Escolher(h, x, y, true);
            }
            catch (Exception)
            {
            }
        Lido velho = null;
        AutomationElement campo = null;
        int vez = 0;
        bool puxei = false;
        while (vivo)
        {
            var n = new Lido();
            try
            {
                var e = AutomationElement.FocusedElement;
                if (e != null && Escrevivel(e) && MesmoApp(e, h, pid))
                {
                    if (!puxei || e.Current.IsOffscreen)
                    {
                        puxei = true;
                        object s;
                        if (e.Current.IsOffscreen && e.TryGetCurrentPattern(ScrollItemPattern.Pattern, out s))
                            ((ScrollItemPattern)s).ScrollIntoView();
                    }
                    campo = e;
                    n = Ler(e);
                }
                else if (campo != null && NaLista(e) && !campo.Current.IsOffscreen)
                    n = Ler(campo);
                else if (vez == 3 || vez == 9 || vez == 18 || vez == 30)
                    Escolher(h, x, y, busca);
            }
            catch (Exception)
            {
            } // o programa pode fechar ou trocar a pagina no meio da leitura
            if (vivo && !n.Igual(velho))
            {
                velho = n;
                fim(n);
            }
            vez++;
            ja.WaitOne(130);
        }
    }
    // Sugestoes abertas: o destaque anda pela lista, mas a pessoa continua escrevendo no campo.
    static bool NaLista(AutomationElement e)
    {
        if (e == null)
            return true;
        var t = e.Current.ControlType;
        return t == ControlType.ListItem || t == ControlType.List || t == ControlType.DataItem ||
               t == ControlType.MenuItem || t == ControlType.TreeItem || t == ControlType.Custom ||
               t == ControlType.Hyperlink;
    }
    static bool MesmoApp(AutomationElement e, IntPtr h, uint pid)
    {
        if (e.Current.ProcessId == (int)pid)
            return true;
        uint p;
        Janelas.GetWindowThreadProcessId(Janelas.GetForegroundWindow(), out p);
        return Janelas.GetForegroundWindow() == h;
    }
    static bool Escrevivel(AutomationElement e)
    {
        var c = e.Current;
        if (!c.IsEnabled)
            return false;
        object v;
        bool valor = e.TryGetCurrentPattern(ValuePattern.Pattern, out v);
        if (valor && ((ValuePattern)v).Current.IsReadOnly)
            return false;
        if (c.ControlType == ControlType.Edit || c.ControlType == ControlType.ComboBox && valor)
            return true;
        return c.ControlType == ControlType.Document && c.FrameworkId != "Chrome" ||
               c.ControlType == ControlType.Group && valor;
    }
    // Ninguem com o cursor de texto: vai para o campo mais perto do ponteiro.
    static void Escolher(IntPtr h, int x, int y, bool busca)
    {
        var l = AutomationElement.FromHandle(h)
                    .FindAll(TreeScope.Descendants,
                             new AndCondition(
                                 new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,
                                                                       ControlType.Edit),
                                                 new PropertyCondition(AutomationElement.ControlTypeProperty,
                                                                       ControlType.ComboBox)),
                                 new PropertyCondition(AutomationElement.IsOffscreenProperty, false),
                                 new PropertyCondition(AutomationElement.IsKeyboardFocusableProperty, true),
                                 new PropertyCondition(AutomationElement.IsEnabledProperty, true)))
                    .Cast<AutomationElement>()
                    .Where(Escrevivel)
                    .ToList();
        var m = l.OrderBy(e => busca ? (EhBusca(e) ? 0 : 1e9) + e.Current.BoundingRectangle.Top
                                     : Longe(e.Current.BoundingRectangle, x, y))
                    .FirstOrDefault();
        if (m != null)
        {
            m.SetFocus();
            return;
        }
        if (!busca)
            return;
        var falso =
            AutomationElement.FromHandle(h)
                .FindAll(TreeScope.Descendants,
                         new AndCondition(
                             new PropertyCondition(AutomationElement.IsOffscreenProperty, false),
                             new PropertyCondition(AutomationElement.IsKeyboardFocusableProperty, true),
                             new PropertyCondition(AutomationElement.IsEnabledProperty, true)))
                .Cast<AutomationElement>()
                .Where(e => BotaoDeBusca(e.Current.ClassName, e.Current.AutomationId))
                .OrderBy(e => e.Current.BoundingRectangle.Top)
                .FirstOrDefault();
        if (falso == null)
            return;
        object p;
        if (falso.TryGetCurrentPattern(InvokePattern.Pattern, out p))
        {
            ((InvokePattern)p).Invoke();
            return;
        }
        var r = falso.Current.BoundingRectangle;
        if (r.IsEmpty || r.Width < 60)
            return;
        Rato.SetCursorPos((int)(r.Left + r.Width / 2), (int)(r.Top + r.Height / 2));
        Rato.Botao(true);
        Rato.Botao(false);
    }
    // Alguns programas (Stremio) mostram um botao com cara de busca, que so vira campo depois do clique.
    public static bool BotaoDeBusca(string classe, string id)
    {
        var s = (classe + " " + id).ToLowerInvariant();
        return System.Text.RegularExpressions.Regex.IsMatch(s, "search-?(input|box|field|bar)") &&
               !s.Contains("submit");
    }
    static bool EhBusca(AutomationElement e)
    {
        var c = e.Current;
        return System.Text.RegularExpressions.Regex.IsMatch(
            c.Name + " " + c.AutomationId + " " + c.HelpText,
            "search|pesquis|busca|procur|buscar|recherch|suche",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }
    public static double Longe(Rect r, double x, double y)
    {
        if (r.IsEmpty)
            return double.MaxValue;
        double dx = Math.Max(0, Math.Max(r.Left - x, x - r.Right)),
               dy = Math.Max(0, Math.Max(r.Top - y, y - r.Bottom));
        return dx * dx + dy * dy;
    }
    static Lido Ler(AutomationElement e)
    {
        var c = e.Current;
        var n = new Lido { Tem = true, Onde = c.BoundingRectangle, Nome = (c.Name ?? "").Trim(),
                           Senha = c.IsPassword };
        if (n.Senha)
            return n;
        object p;
        if (e.TryGetCurrentPattern(TextPattern.Pattern, out p))
        {
            var tp = (TextPattern)p;
            var tudo = tp.DocumentRange;
            var s = tp.GetSelection();
            if (s != null && s.Length > 0)
            {
                var a = tudo.Clone();
                a.MoveEndpointByRange(TextPatternRangeEndpoint.End, s[0], TextPatternRangeEndpoint.End);
                var d = tudo.Clone();
                d.MoveEndpointByRange(TextPatternRangeEndpoint.Start, s[0], TextPatternRangeEndpoint.End);
                n.Antes = a.GetText(6000);
                n.Depois = d.GetText(200);
            }
            else
                n.Antes = tudo.GetText(6000);
        }
        if (n.Antes == "" && n.Depois == "" && e.TryGetCurrentPattern(ValuePattern.Pattern, out p))
            n.Antes = ((ValuePattern)p).Current.Value ?? "";
        if (n.Antes + n.Depois == n.Nome)
            n.Antes = n.Depois = "";
        return n; // o programa mostrou a dica do campo como se fosse texto
    }
    // A linha em que a pessoa esta, com o pedaco perto do cursor.
    public static string Linha(string antes, string depois)
    {
        antes = Limpa(antes);
        depois = Limpa(depois);
        int i = antes.LastIndexOf('\n');
        if (i >= 0)
            antes = antes.Substring(i + 1);
        i = depois.IndexOf('\n');
        if (i >= 0)
            depois = depois.Substring(0, i);
        if (antes.Length > 72)
            antes = "…" + antes.Substring(antes.Length - 71);
        if (depois.Length > 20)
            depois = depois.Substring(0, 19) + "…";
        return antes + "|" + depois;
    }
    static string Limpa(string s)
    {
        return (s ?? "")
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Replace("\uFEFF", "")
            .Replace("\u200B", "")
            .Replace("\uFFFC", "");
    }
    // Quanto a janela puxa para o campo aparecer entre a barra de cima e o teclado.
    public static int Subir(Rect campo, int agora, int topo, int chao)
    {
        double t = campo.Top + agora, b = campo.Bottom + agora;
        if (campo.IsEmpty || agora == 0 && t >= topo && b <= chao - 8)
            return 0;
        if (b <= chao - 8)
            return 0;
        double alvo = b - chao + 24;
        if (t - alvo < topo)
            alvo = t - topo - 8;
        return (int)Math.Max(0, Math.Round(alvo));
    }
    public static IEnumerable<string> Testar()
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        yield return r("digitar: acha a busca disfarcada de botao",
                       BotaoDeBusca("search-input-IQ0ZW button-container-zVLH6", "") &&
                           !BotaoDeBusca("submit-button search-input", "") &&
                           !BotaoDeBusca("nav-tab-button", ""));
        yield return r("digitar: campo atras do teclado puxa, campo visivel fica",
                       Subir(new Rect(100, 300, 500, 40), 0, 64, 600) == 0 &&
                           Subir(new Rect(100, 900, 500, 40), 0, 64, 600) == 364 &&
                           Subir(new Rect(100, 536, 500, 40), 364, 64, 600) == 364 &&
                           Subir(new Rect(100, 500, 500, 700), 0, 64, 600) == 428);
        yield return r("digitar: mostra a linha do cursor", Linha("oi\r\nbom di", "a\nfim") == "bom di|a" &&
                                                                Linha("", "") == "|" &&
                                                                Linha(new string('a', 200), "").Length == 73);
        yield return r("digitar: escolhe o campo mais perto do ponteiro",
                       Longe(new Rect(0, 0, 10, 10), 5, 5) == 0 &&
                           Longe(new Rect(0, 0, 10, 10), 13, 14) == 25);
    }
}

partial class Inicio
{
    Leitor leitor;
    int puxa;
    Rect marcado = Rect.Empty;
    bool acharBusca;
    void Acompanhar()
    {
        PararLeitor();
        if (!tecAberto || !dentro || tec.Campo != null)
            return;
        Leitor meu = null;
        meu = new Leitor(daFrente, (int)fx, (int)fy, acharBusca,
                         n => Dispatcher.BeginInvoke((Action)(() =>
                                                              {
                                                                  if (meu == null || leitor != meu ||
                                                                      !tecAberto || !dentro)
                                                                      return;
                                                                  Campo(n);
                                                              })));
        leitor = meu;
        acharBusca = false;
    }
    void Campo(Leitor.Lido n)
    {
        tec.Ver(n.Tem, n.Senha, n.Nome, n.Senha ? "" : Leitor.Linha(n.Antes, n.Depois),
                n.Antes == "" && n.Depois == "");
        if (!n.Tem || n.Onde.IsEmpty)
            return;
        int s = cheia ? 0
                      : Math.Min(Leitor.Subir(n.Onde, puxa, AltBarra, Chao),
                                 Math.Max(0, Janelas.Fundo(daFrente) + puxa - Chao));
        int mudou = s - puxa;
        if (mudou != 0)
        {
            puxa = s;
            Janelas.Encaixar(daFrente, LA, Chao, AltBarra, puxa, XA);
        }
        var r = n.Onde;
        r.Offset(0, -mudou);
        r.Intersect(new Rect(XA, AltBarra, LA, Math.Max(1, Chao - AltBarra)));
        if (r.IsEmpty || r.Width < 8 || r.Height < 8 ||
            !marcado.IsEmpty &&
                Math.Abs(r.X - marcado.X) + Math.Abs(r.Y - marcado.Y) + Math.Abs(r.Width - marcado.Width) < 6)
            return;
        marcado = r;
        if (contorno == null)
            contorno = new Contorno();
        contorno.Em(r);
    }
    void PararLeitor()
    {
        if (leitor != null)
        {
            leitor.Parar();
            leitor = null;
        }
        puxa = 0;
        marcado = Rect.Empty;
    }

    // Um programa que o console ja encaixou veio para a frente sozinho (terminou o login, chegou uma
    // chamada): o console entra nele de novo, com a barra e o controle.
    bool aquiDeNovo;
    void Adotar()
    {
        if (IsActive)
        {
            aquiDeNovo = true;
            return;
        }
        if (!aquiDeNovo || dentro || sobre != null || abrindo != null || achar != null || foraVivo != null ||
            !IsVisible || WindowState == WindowState.Minimized || presas.Count == 0)
            return;
        var fr = Janelas.GetForegroundWindow();
        var p = presas.FirstOrDefault(x => x.H == fr);
        if (p == null || Janelas.IsIconic(fr) || Intocavel(fr))
            return;
        aquiDeNovo = false;
        exeApp = Janelas.Dono(fr);
        nomeApp = p.Nome;
        noDiscord = exeApp == "Discord";
        outro = p.Programa && !noDiscord;
        if (antesApp == null)
            antesApp = new HashSet<IntPtr>();
        if (modo != "")
            Fechar();
        daCasa = true;
        Entrar(fr);
    }
}
