// O jogo continua aberto e a pessoa entra no TelaJogos por cima dele, pelo menu do jogo. Voltar ao jogo nao
// fecha nem recomeca nada.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Threading;

static class Vivo
{
    [DllImport("user32.dll")]
    static extern bool AllowSetForegroundWindow(int pid);
    static string Arq(string dir)
    {
        return Path.Combine(dir, "vivo.txt");
    }
    public static void Anotar(string dir, string jogo, IntPtr h)
    {
        try
        {
            File.WriteAllText(Arq(dir), h.ToInt64() + "\t" + jogo);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    public static void Largar(string dir)
    {
        try
        {
            File.Delete(Arq(dir));
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    // Vale uma vez so: quem le apaga.
    public static KeyValuePair<IntPtr, string>? Pegar(string dir)
    {
        try
        {
            if (!File.Exists(Arq(dir)))
                return null;
            var p = File.ReadAllText(Arq(dir)).Split('\t');
            Largar(dir);
            long h;
            if (p.Length != 2 || p[1] == "" || !long.TryParse(p[0], out h) || h == 0)
                return null;
            return new KeyValuePair<IntPtr, string>(new IntPtr(h), p[1]);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
    // O menu esta na frente: deixa a proxima janela do TelaJogos vir para a frente sem precisar simular
    // tecla.
    public static void DarVez()
    {
        AllowSetForegroundWindow(-1);
    }
    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var d = Path.Combine(pasta, "vivo");
        Directory.CreateDirectory(d);
        Largar(d);
        bool nada = Pegar(d) == null;
        Anotar(d, "Jogo Um", new IntPtr(77));
        var a = Pegar(d);
        bool leu =
            a != null && a.Value.Key == new IntPtr(77) && a.Value.Value == "Jogo Um" && Pegar(d) == null;
        File.WriteAllText(Arq(d), "lixo");
        yield return r("jogo aberto atras: passa de um para o outro uma vez so, e lixo nao quebra",
                       nada && leu && Pegar(d) == null);
    }
}

partial class Inicio
{
    IntPtr vivo;
    string vivoNome = "";
    int semVivo;
    bool emSaida, praWindows;
    bool EhVivo(Ficha f)
    {
        return vivo != IntPtr.Zero && f != null && f.G.Nome == vivoNome;
    }
    string VivoTitulo
    {
        get {
            var f = todas.FirstOrDefault(x => x.G.Nome == vivoNome);
            return f != null ? f.G.Titulo : vivoNome;
        }
    }
    void LerVivo()
    {
        var v = Vivo.Pegar(dir);
        if (v == null || !Janelas.IsWindow(v.Value.Key))
            return;
        vivo = v.Value.Key;
        vivoNome = v.Value.Value;
        int k = fichas.FindIndex(x => x.G.Nome == vivoNome);
        if (k >= 0)
            Ir(k);
        MontarAcoes();
        Dicas();
    }
    // O jogo fechou enquanto a pessoa estava aqui: o botao volta a ser Jogar.
    void OlharVivo()
    {
        if (vivo == IntPtr.Zero || Janelas.IsWindow(vivo))
        {
            semVivo = 0;
            return;
        }
        if (++semVivo < 3)
            return;
        vivo = IntPtr.Zero;
        semVivo = 0;
        if (modo == "energia" || modo == "jogovivo")
            Fechar();
        MontarAcoes();
        Dicas();
    }
    void VoltarAoJogo()
    {
        if (vivo == IntPtr.Zero || emSaida)
            return;
        Toque.Tocar("jogar");
        if (Janelas.IsIconic(vivo))
            Janelas.Restaurar(vivo);
        SetForegroundWindow(vivo);
        SairLiso();
    }
    // Um jogo por vez: o que esta aberto nunca e fechado por aqui.
    bool OutroVivo(Ficha f)
    {
        if (vivo == IntPtr.Zero || f.App != null)
            return false;
        if (EhVivo(f))
        {
            VoltarAoJogo();
            return true;
        }
        Toque.Tocar("abrir");
        Painel("jogovivo", VivoTitulo + " está aberto",
               "Volte para ele, salve e feche antes de abrir outro jogo.");
        Por("Voltar ao jogo", VoltarAoJogo, "Jogar", VivoTitulo);
        Por("Ficar aqui", Fechar, "Desfazer");
        PeDoPainel();
        Marcar();
        return true;
    }

    // Sai mostrando aos poucos o que esta atras, em vez de cortar.
    [DllImport("user32.dll")]
    static extern bool SetLayeredWindowAttributes(IntPtr h, uint cor, byte a, uint f);
    [DllImport("shell32.dll")]
    static extern int SHQueryUserNotificationState(out int e);
    static bool DonoDaTela()
    {
        int e;
        return SHQueryUserNotificationState(out e) == 0 && e == 3;
    }
    void SairLiso()
    {
        if (emSaida)
            return;
        emSaida = true;
        rel.Stop();
        if (Calmo || DonoDaTela())
        {
            Close();
            return;
        }
        var h = Alca0;
        Janelas.SetWindowLong(h, -20, Janelas.GetWindowLong(h, -20) | 0x80000 | 0x20);
        SetLayeredWindowAttributes(h, 0, 255, 2);
        var r = Stopwatch.StartNew();
        const double MS = 380;
        var t = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(12) };
        t.Tick += (s, e) =>
        {
            double v = Math.Min(1, r.ElapsedMilliseconds / MS);
            v = (1 - Math.Cos(Math.PI * v)) / 2;
            SetLayeredWindowAttributes(h, 0, (byte)(255 * (1 - v)), 2);
            if (v >= 1)
            {
                t.Stop();
                Close();
            }
        };
        t.Start();
    }
}

partial class Janela
{
    IntPtr vivoJan;
    bool porCima, irWindows;
    DateTime tapei, consoleVi;
    void Destapar()
    {
        tapei = DateTime.MinValue;
        cortina.PorTras(vivoJan);
    }
    // Pedido do menu do jogo: o TelaJogos abre por cima e o jogo fica como esta.
    void AbrirPorCima(string nome, string alca)
    {
        long h;
        if (NoConsole() || abertosAntes == null || abertosAntes.Count == 0 || !long.TryParse(alca, out h) ||
            !Janelas.IsWindow(new IntPtr(h)))
            return;
        vivoJan = new IntPtr(h);
        irWindows = false;
        Vivo.Anotar(dir, nome, vivoJan);
        if (!Preparo.Ler(dir).ContainsKey(Preparo.FIM))
            Preparo.Por(dir, Preparo.FIM, "PC pronto");
        cortina.Passo(completo && !pausa.Checked);
        cortina.PorCima();
        tapei = DateTime.Now;
        consoleVi = DateTime.MinValue; // a arte do jogo cobre tudo ate o TelaJogos estar na tela: nada de
                                       // area de trabalho piscando
        try
        {
            bool ja = Pronto();
            if (ja)
            {
                console = adianto;
                adianto = null;
                sumiuEm = DateTime.MinValue;
                ordemPrepara.Set();
                ordemVai.Set();
            }
            else
                console = Process.Start(new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath,
                                                             "--console volta") { UseShellExecute = false });
            porCima = true;
            motor.Log("TelaJogos por cima de " + nome + (ja ? ", ja estava carregado" : ""));
        }
        catch (Exception x)
        {
            Vivo.Largar(dir);
            Destapar();
            motor.Log("ERRO por cima do jogo: " + x.Message);
        }
    }
    // A pessoa voltou para o jogo: prepara de novo a volta rapida e cumpre o pedido de ir ao Windows.
    void PassoPorCima()
    {
        if (tapei != DateTime.MinValue)
        {
            bool la = false;
            try
            {
                if (NoConsole())
                {
                    console.Refresh();
                    la = console.MainWindowHandle != IntPtr.Zero && Visivel(console.MainWindowHandle);
                }
            }
            catch (InvalidOperationException)
            {
            }
            if (la && consoleVi == DateTime.MinValue)
                consoleVi = DateTime.Now;
            if (la && (DateTime.Now - consoleVi).TotalMilliseconds > 700 || !NoConsole() ||
                (DateTime.Now - tapei).TotalSeconds > 10)
                Destapar();
        }
        if (!porCima || NoConsole())
            return;
        porCima = false;
        adiantei = DateTime.MinValue;
        Vivo.Largar(dir);
        if (irWindows)
        {
            irWindows = false;
            IrAoWindows();
        }
    }
}
