// Enquanto o jogo abre, so existe o palco: a arte do jogo cobre tudo e o launcher, se houver, fica sozinho no
// meio, com o controle virando mouse.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

static class Cena
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    public static extern bool IsHungAppWindow(IntPtr h);
    public static string Estado(bool iniciou, double segundos, int normal)
    {
        if (segundos < 5) return iniciou ? "Entrando no jogo" : "Ajustando os gráficos e a tela";
        string fase = iniciou ? "Aguardando a janela do jogo" : "Esperando o jogo abrir";
        int s = (int)segundos;
        string tempo = (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        return Idioma.T(fase) + "   ·   " + tempo + (normal >= 5 && !iniciou && s < normal
            ? "   ·   " + string.Format(Idioma.T("Costuma abrir em {0} s"), normal) : "");
    }
    public static bool PodeGuiar(string dono, bool nova, bool dialogo)
    {
        return !string.IsNullOrEmpty(dono) && (EhLauncher(dono) ||
            dono.Equals("steam", StringComparison.OrdinalIgnoreCase) ||
            dono.Equals("steamwebhelper", StringComparison.OrdinalIgnoreCase) ||
            nova && dialogo && (dono.Equals("msiexec", StringComparison.OrdinalIgnoreCase) ||
                                dono.Equals("DXSETUP", StringComparison.OrdinalIgnoreCase)));
    }
    public static bool Demorou(bool aberto, double espera, double processo, int costuma)
    {
        return aberto ? Math.Min(espera, processo) >= 60 : espera >= Math.Max(60, costuma + 30);
    }
    public static string Arq(string dir)
    {
        return Path.Combine(dir, "palco.txt");
    }
    public static bool EhDoJogo(string dono, IEnumerable<string> procs)
    {
        return dono != null && dono != "" &&
               procs.Any(p => p.EndsWith("*")
                                  ? dono.StartsWith(p.TrimEnd('*'), StringComparison.OrdinalIgnoreCase)
                                  : string.Equals(dono, p, StringComparison.OrdinalIgnoreCase));
    }
    public static bool Cobre(int w, int h, int telaW, int telaH)
    {
        return w >= 0.97 * telaW && h >= 0.92 * telaH;
    } // janela quase do tamanho da tela ainda e janela
    // Quando mostrar o jogo. Pequeno, ele espera escondido ate crescer; so aparece assim se for mesmo jogo de
    // janela, se pedir uma resposta ou se demorar demais.
    public const int JANELA = 8, LIMITE = 30;
    public static bool Mostra(bool dono, bool pergunta, double cobrindo, double visto, double parado,
                              bool moldura)
    {
        return dono || pergunta && visto >= 0.8 || cobrindo >= 1.2 ||
               cobrindo < 0 && (moldura && parado >= JANELA || visto >= LIMITE);
    }
    // O "abrindo" da Steam some sozinho: ela so passa na frente se a janela ficar, porque ai e uma pergunta.
    public static bool Passageiro(string dono, double seg)
    {
        return dono != null && dono.StartsWith("steam", StringComparison.OrdinalIgnoreCase) && seg < 10;
    }
    static readonly string[] LANCS = { "launcher",   "rockstar", "socialclub",  "playgtav",
                                       "eadesktop",  "ubisoft",  "upc",         "battle.net",
                                       "riotclient", "origin",   "bootstrapper", "battleye",
                                       "beservice",  "bedaisy",  "easyanticheat", "eac_" };
    public static bool EhLauncher(string dono)
    {
        return dono != null &&
               (dono.EndsWith("_be", StringComparison.OrdinalIgnoreCase) ||
                LANCS.Any(k => dono.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0));
    }
    // A janela grande da Steam nao faz falta para abrir um jogo. Recolhida antes, os avisos dela nascem
    // separados; se ela voltar sozinha, e porque precisa de uma resposta.
    public static bool Sobra(string dono, string titulo)
    {
        return string.Equals(dono, "steamwebhelper", StringComparison.OrdinalIgnoreCase) && titulo == "Steam";
    }
    public static IEnumerable<string> Testar()
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        yield return r("palco: tempo real e estimativa só enquanto útil",
            Estado(false, 7, 30).Contains("00:07") && Estado(false, 7, 30).Contains("30") &&
            !Estado(false, 67, 30).Contains("30") && Estado(true, 67, 30).Contains("01:07"));
        yield return r("palco: não toma navegador nem programa de trabalho por launcher",
            !PodeGuiar("msedge", true, false) && !PodeGuiar("notepad", true, true) &&
            PodeGuiar("steamwebhelper", false, false) && PodeGuiar("DXSETUP", true, true) &&
            !PodeGuiar("DXSETUP", false, true));
        yield return r("palco: separa o jogo do launcher",
                       EhDoJogo("re9", new[] { "re9" }) && EhDoJogo("bg3_dx11", new[] { "bg3*" }) &&
                           !EhDoJogo("REDlauncher", new[] { "Cyberpunk2077" }) &&
                           !EhDoJogo("", new[] { "a" }));
        yield return r("palco: processo sem janela oferece cancelar e permite esperar de novo",
                       !Demorou(true, 61, 2, 0) && Demorou(true, 90, 60, 0) &&
                       !Demorou(true, 1, 91, 0) && !Demorou(false, 65, 0, 50) && Demorou(false, 80, 0, 50));
        yield return r("palco: so sai com o jogo cobrindo a tela",
                       Cobre(2560, 1440, 2560, 1440) && Cobre(2560, 1400, 2560, 1440) &&
                           !Cobre(1100, 700, 2560, 1440) && !Cobre(1600, 900, 1920, 1080));
        yield return r("palco: janela pequena fica escondida ate encher a tela",
                       !Mostra(false, false, -1, 5, 5, true) && !Mostra(false, false, -1, 20, 20, false) &&
                           !Mostra(false, false, 0.5, 6, 6, false) && Mostra(false, false, 1.3, 6, 1, false));
        yield return r("palco: jogo de janela, pergunta do jogo e demora aparecem mesmo assim",
                       Mostra(false, false, -1, 9, 8.5, true) && Mostra(false, true, -1, 1, 1, true) &&
                           Mostra(false, false, -1, 31, 1, false) && Mostra(true, false, -1, 0, 0, false) &&
                           EhLauncher("REDlauncher") && EhLauncher("GTA5_Enhanced_BE") &&
                           EhLauncher("BEService") && !EhLauncher("GTA5_Enhanced") && !EhLauncher("re9"));
        yield return r("palco: o abrindo da Steam fica escondido, a pergunta dela aparece",
                       Passageiro("steamwebhelper", 1.5) && !Passageiro("steamwebhelper", 10.5) &&
                           !Passageiro("REDlauncher", 0));
        yield return r("palco: esconde a janela da Steam e mostra os avisos",
                       Sobra("steamwebhelper", "Steam") && !Sobra("steamwebhelper", "Atualizando") &&
                           !Sobra("EADesktop", "Steam"));
    }
}

partial class Inicio
{
    HashSet<IntPtr> antesLanc = new HashSet<IntPtr>();
    IntPtr lancador;
    bool lancMouse;
    DateTime cobriu, nasceu;
    int lancW, lancH;
    Grid palcoLogo;
    Canvas palcoTrilho;
    StackPanel palcoPe;
    static double Desloca(FrameworkElement e)
    {
        return ((e.RenderTransform as TransformGroup).Children[1] as TranslateTransform).Y;
    }
    static void Movel(FrameworkElement e, double ox, double oy)
    {
        var g = new TransformGroup();
        g.Children.Add(new ScaleTransform(1, 1, ox, oy));
        g.Children.Add(new TranslateTransform());
        e.RenderTransform = g;
    }
    void Desliza(FrameworkElement e, double y, double escala)
    {
        var g = (TransformGroup)e.RenderTransform;
        Func<double, DoubleAnimation> a = v =>
            new DoubleAnimation(v, TimeSpan.FromMilliseconds(Calmo ? 1 : 520)) {
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
        g.Children[0].BeginAnimation(ScaleTransform.ScaleXProperty, a(escala));
        g.Children[0].BeginAnimation(ScaleTransform.ScaleYProperty, a(escala));
        g.Children[1].BeginAnimation(TranslateTransform.YProperty, a(y));
    }
    // Com launcher: a logo sobe e a linha desce, abrindo espaco para ele no meio.
    void Arrumar(bool com)
    {
        if (palcoLogo == null)
            return;
        if (palcoCancela != null)
            palcoCancela.Visibility = com ? Visibility.Collapsed : Visibility.Visible;
        Desliza(palcoLogo, com ? -466 : 0, com ? 0.45 : 1);
        Desliza(palcoTrilho, com ? 338 : 0, 1);
        Desliza(recado, com ? 334 : 0, 1);
        palcoPe.Children.Clear();
        if (com && lancMouse)
        {
            Dica(palcoPe, Tecla.Ok, "Clicar");
            Dica(palcoPe, Tecla.Criar, "Cancelar", true);
        }
        else if (com)
            Dica(palcoPe, Tecla.Voltar, "Cancelar", true);
    }
    int recolhi;
    void RecolherSteam()
    {
        foreach (var x in Janelas.Soltas())
            if (Cena.Sobra(Janelas.Dono(x), Janelas.Titulo(x)))
            {
                Janelas.Esconder(x);
                recolhi++;
            }
    }
    void ComecarPalco(Ficha f)
    {
        antesLanc = new HashSet<IntPtr>(Janelas.Soltas());
        lancador = IntPtr.Zero;
        cobriu = nasceu = DateTime.MinValue;
        try
        {
            File.WriteAllText(Cena.Arq(dir), f.Fundo ?? "");
        }
        catch (IOException)
        {
        }
    }

    // O jogo e desta abertura: pelo nome do programa ou, sem nome conhecido, pela pasta dele.
    bool DoPalco(IntPtr x, string dono)
    {
        if (abrindo.G.Procs.Length > 0)
            return Cena.EhDoJogo(dono, abrindo.G.Procs);
        uint p;
        Janelas.GetWindowThreadProcessId(x, out p);
        return !Cena.EhLauncher(dono) && Vigia.DeQuem(Vigia.Caminho(p)) == abrindo.G.Nome;
    }
    DateTime parou, avisoEm;
    IntPtr avisoJan;
    int palcoW, palcoH;
    IntPtr palcoJan;
    // Fica por cima de tudo, menos quando o launcher ou um aviso precisa da pessoa.
    void Tapar(bool sim)
    {
        if (Topmost != sim)
            Topmost = sim;
    }
    void VerCancelar(bool sim)
    {
        var v = sim ? Visibility.Visible : Visibility.Collapsed;
        if (palcoCancela != null && palcoCancela.Visibility != v)
            palcoCancela.Visibility = v;
    }
    // Duas vezes por segundo, enquanto o jogo abre. Devolve true quando o jogo ja ocupou a tela e o console
    // pode sair.
    bool OlharPalco(bool aberto)
    {
        if (Janelas.NaSegura())
        {
            Tapar(false);
            return false;
        } // UAC aberto: nunca prende a permissao atras do console
        int w = GetSystemMetrics(0), a = GetSystemMetrics(1);
        var agora = DateTime.Now;
        var soltas = Janelas.Soltas()
                         .Where(x => x != Alca0)
                         .Select(x => new KeyValuePair<IntPtr, string>(x, Janelas.Dono(x)))
                         .ToList();
        Func<string, bool> nosso = d => d.StartsWith("TelaJogos", StringComparison.OrdinalIgnoreCase);
        if (soltas.Any(x => nosso(x.Value) && Janelas.Classe(x.Key) == "#32770"))
        {
            Tapar(false);
            return false;
        } // aviso do proprio TelaJogos
        var js = soltas.Where(x => !nosso(x.Value)).ToList();
        IntPtr jogo = IntPtr.Zero;
        IntPtr dialogo = IntPtr.Zero;
        int jw = 0, jh = 0;
        foreach (var x in js)
        {
            int l, h;
            Janelas.Medida(x.Key, out l, out h);
            bool c = Cena.Cobre(l, h, w, a), dele = DoPalco(x.Key, x.Value);
            if (dele && Janelas.Classe(x.Key) == "#32770")
            {
                if (dialogo == IntPtr.Zero) dialogo = x.Key;
                continue;
            }
            if (dele && l >= 640 && h >= 360)
            {
                jogo = x.Key;
                jw = l;
                jh = h;
                if (c)
                    break;
            }
        }
        if (dialogo != IntPtr.Zero)
        {
            // Uma confirmação do jogo não pode ficar atrás da cortina ou do próprio jogo.
            cobriu = nasceu = DateTime.MinValue;
            MostrarLancador(dialogo, w, a);
            return false;
        }
        if (jogo != IntPtr.Zero)
        {
            LargarLancador();
            if (Cena.IsHungAppWindow(jogo))
            {
                cobriu = nasceu = DateTime.MinValue;
                VerCancelar(true);
                recado.Text = "O jogo ainda não respondeu. Aguarde ou cancele.";
                return false;
            }
            VerCancelar(nasceu != DateTime.MinValue && (agora - nasceu).TotalSeconds >= 3);
            Tapar(true);
            if (nasceu == DateTime.MinValue)
                nasceu = agora;
            if (jogo != palcoJan || jw != palcoW || jh != palcoH)
            {
                palcoJan = jogo;
                palcoW = jw;
                palcoH = jh;
                parou = agora;
            }
            if (Janelas.GetForegroundWindow() == Alca0)
                Janelas.SetForegroundWindow(jogo);
            // Medir a área de jogo, não o retângulo externo com barra e moldura.
            // Se o jogo rejeitar o ajuste, não deixar a tela de carregamento presa.
            bool inteira = TelaInteira.Ocupa(jogo);
            if (!inteira)
                cobriu = DateTime.MinValue;
            else if (cobriu == DateTime.MinValue)
                cobriu = agora; // o jogo recebe a vez mesmo coberto: muitos so enchem a tela assim
            if (!inteira) recado.Text = "Ajustando a janela à tela";
            return Cena.Mostra(DonoDaTela() && inteira, false,
                               cobriu == DateTime.MinValue ? -1 : (agora - cobriu).TotalSeconds,
                               (agora - nasceu).TotalSeconds, (agora - parou).TotalSeconds,
                               !inteira);
        }
        nasceu = cobriu = DateTime.MinValue;
        palcoJan = IntPtr.Zero;
        if (aberto)
            js = js.Where(x => Cena.EhLauncher(x.Value) ||
                               x.Value.StartsWith("steam", StringComparison.OrdinalIgnoreCase) &&
                                   !Cena.Sobra(x.Value, Janelas.Titulo(x.Key)))
                     .ToList(); // o jogo ja nasceu: launcher ou aviso/download da Steam ainda podem precisar
                                // da pessoa
        if (recolhi == 0 && !aberto)
        {
            int r0 = recolhi;
            RecolherSteam();
            if (recolhi != r0)
                return false;
        }
        var fr = Janelas.GetForegroundWindow();
        var ls = js.Where(x => Cena.PodeGuiar(x.Value, !antesLanc.Contains(x.Key),
                          Janelas.Classe(x.Key) == "#32770")).Select(x => x.Key).ToList();
        var lan = ls.FirstOrDefault(x => x == fr);
        if (lan == IntPtr.Zero)
            lan = ls.FirstOrDefault(x => !antesLanc.Contains(x));
        if (lan == IntPtr.Zero)
        {
            LargarLancador();
            VerCancelar(true);
            // Respeitar a troca manual de aplicativo sem mover a janela alheia.
            bool outra = fr != Alca0 && soltas.Any(x => x.Key == fr && !nosso(x.Value));
            Tapar(!outra);
            if (!outra && !aberto && fr != Alca0) Frente();
            return false;
        } // ninguem na tela: o botao Voltar precisa funcionar
        if (lan != avisoJan)
        {
            avisoJan = lan;
            avisoEm = agora;
        }
        if (Cena.Passageiro(js.First(x => x.Key == lan).Value, (agora - avisoEm).TotalSeconds))
        {
            LargarLancador();
            Tapar(true);
            return false;
        }
        MostrarLancador(lan, w, a);
        return false;
    }
    void MostrarLancador(IntPtr lan, int w, int a)
    {
        Tapar(false);
        int lw, lh;
        Janelas.Medida(lan, out lw, out lh);
        if (lan != lancador || lw != lancW || lh != lancH)
        {
            bool novo = lan != lancador;
            lancador = lan;
            lancW = lw;
            lancH = lh;
            Janelas.NoMeio(lan, w, a);
            if (novo)
                PegarLancador();
        }
    }
    void PegarLancador()
    {
        Janelas.SetForegroundWindow(lancador);
        bool mouse = ctl.Ligado && !Mapa.Protegido(abrindo.G.Titulo, null) &&
                     !Mapa.Protegido(abrindo.G.Nome, PastaDe(abrindo));
        if (mouse && !lancMouse)
        {
            lancMouse = true;
            soltar = true;
            clicando = false;
            ctl.SoSetas = true;
            Rato.EmUso = ctl.EmUso;
            Rato.Filtro(true);
            W0 = GetSystemMetrics(0);
            H0 = GetSystemMetrics(1);
            fx = W0 / 2;
            fy = H0 / 2;
            Rato.SetCursorPos((int)fx, (int)fy);
            passoR = TimeSpan.Zero;
            vx = vy = vr = 0;
            Cursor = System.Windows.Input.Cursors.Arrow;
            CompositionTarget.Rendering += NoLancador;
        }
        Arrumar(true);
    }
    void LargarLancador()
    {
        bool tinha = lancador != IntPtr.Zero;
        lancador = IntPtr.Zero;
        if (lancMouse)
        {
            lancMouse = false;
            CompositionTarget.Rendering -= NoLancador;
            Rato.Filtro(false);
            if (clicando)
                Rato.Botao(false);
            clicando = false;
            ctl.SoSetas = false;
            Cursor = System.Windows.Input.Cursors.None;
        }
        if (tinha && palcoLogo != null)
            Arrumar(false);
    }
    // O controle vale como mouse so no launcher. Assim que o jogo aparece, para.
    void NoLancador(object s, EventArgs e)
    {
        var rt = ((RenderingEventArgs)e).RenderingTime;
        if (rt == passoR)
            return;
        double dt = passoR == TimeSpan.Zero ? 1 / 60.0 : Math.Min(0.05, (rt - passoR).TotalSeconds);
        passoR = rt;
        var x = ctl.Olhar();
        var novas = ctl.Novas();
        if (AvisoFone.Aberto)
        {
            soltar = true;
            return;
        }
        if (!x.Tem || !lancMouse)
            return;
        if (x.Mexeu)
        {
            mexeu = DateTime.Now;
            SetThreadExecutionState(1 | 2);
        }
        if (novas.Contains(Tecla.Criar))
        {
            var l = lancador;
            LargarLancador();
            Janelas.Fechar(l);
            Frente();
            NoPainel(Tecla.Voltar);
            return;
        }
        var fr = Janelas.GetForegroundWindow();
        if (fr != lancador && fr != Alca0 && Janelas.Dono(fr) != Janelas.Dono(lancador))
            return;
        double ry = x.Ry;
        vr = Embalo(vr, ry * Math.Abs(ry) * 2600, dt, ry == 0 ? 7 : 14);
        roda -= vr * dt;
        if (Math.Abs(roda) >= 8)
        {
            int r = (int)roda;
            roda -= r;
            Rato.Roda(r);
        }
        double f = Math.Sqrt(x.Lx * x.Lx + x.Ly * x.Ly), v = (120 + 1500 * f * f) * H0 / 1080.0;
        vx = Embalo(vx, x.Lx * v, dt, 26);
        vy = Embalo(vy, x.Ly * v, dt, 26);
        if (vx != 0 || vy != 0)
        {
            Rato.PT p;
            Rato.GetCursorPos(out p);
            if (Math.Abs(p.x - (int)fx) > 2 || Math.Abs(p.y - (int)fy) > 2)
            {
                fx = p.x;
                fy = p.y;
            }
            fx = Math.Max(0, Math.Min(W0 - 1, fx + vx * dt));
            fy = Math.Max(0, Math.Min(H0 - 1, fy + vy * dt));
            Rato.SetCursorPos((int)fx, (int)fy);
        }
        if (soltar)
        {
            if (!x.Ok)
                soltar = false;
        }
        else if (x.Ok != clicando)
        {
            clicando = x.Ok;
            Rato.Botao(clicando);
        }
    }
}
