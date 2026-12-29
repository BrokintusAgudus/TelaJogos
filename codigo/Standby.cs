// Standby que continua baixando: a tela apaga, o PC segue ligado e quieto e, quando os downloads acabam, ele
// suspende sozinho. Suspenso de verdade o PC desliga a internet, e nenhum programa consegue baixar; por isso
// ele so dorme no fim.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

// Decide quando acabou. Serve para qualquer loja ou torrent, porque olha a internet; a Steam tambem diz o que
// falta.
class Vigilia
{
    public const int
        MINIMO = 120 * 1024,
        QUIETO = 4,
        PARADO = 15; // bytes por segundo, minutos sem baixar, minutos se a Steam diz que falta mas nada anda
    DateTime movimento, antes;
    long bytes = -1;
    public long Total;
    public bool Baixou;
    public int Quieto = QUIETO;
    public Vigilia(DateTime t)
    {
        movimento = antes = t;
    }
    // agenda = a Steam marcou uma atualizacao para as proximas horas: espera por ela.
    public bool Acabou(long recebidos, bool falta, bool agenda, DateTime t)
    {
        if (agenda)
            movimento = t;
        double seg = (t - antes).TotalSeconds;
        if (bytes >= 0 && recebidos >= bytes && seg > 0)
        {
            long d = recebidos - bytes;
            if (d / seg >= MINIMO)
            {
                movimento = t;
                Total += d;
                Baixou = true;
            }
        }
        bytes = recebidos;
        antes = t;
        return (t - movimento).TotalMinutes >= (falta ? PARADO : Quieto);
    }
}

// Um jogo da Steam que falta baixar. Quando = horario marcado pela Steam; nulo = ja pode baixar.
class Baixa
{
    public string Nome;
    public int Feito;
    public DateTime? Quando;
    public string Texto(DateTime t)
    {
        return Quando == null                ? Feito + "%"
               : Quando.Value.Date == t.Date ? "às " + Quando.Value.ToString("HH:mm")
                                             : "em " + Quando.Value.ToString("dd/MM");
    }
}

class Standby
{
    public const int ESPERA = 12; // horas acordado, no maximo, por algo que a Steam marcou para depois
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct MOTIVO
    {
        public int versao, flags;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string texto;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct ULTIMA
    {
        public int tam;
        public uint quando;
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr PowerCreateRequest(ref MOTIVO m);
    [DllImport("kernel32.dll")]
    static extern bool PowerSetRequest(IntPtr h, int tipo);
    [DllImport("kernel32.dll")]
    static extern bool PowerClearRequest(IntPtr h, int tipo);
    [DllImport("kernel32.dll")]
    static extern bool CloseHandle(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool GetLastInputInfo(ref ULTIMA u);
    [DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")]
    static extern void mouse_event(uint f, int x, int y, uint d, UIntPtr e);

    readonly Action<string> log;
    readonly Action<string, bool> acabou;
    long conta;
    bool viuSteam;
    public string Fim { get; private set; }
    public bool Apagada { get; private set; } // tela apagada; sem isso, a pessoa continua usando o PC
    IntPtr pedido, janela;
    Vigilia v;
    DateTime comecou, medir;
    uint toque;
    bool apagou;
    public bool Ativo
    {
        get {
            return v != null;
        }
    }
    public Standby(Action<string> l, Action<string, bool> a)
    {
        log = l;
        acabou = a;
        Fim = "";
    }
    public static double SemTocar()
    {
        return unchecked((uint)Environment.TickCount - Toque()) / 1000.0;
    } // segundos desde o ultimo toque no mouse ou no teclado
    static uint Toque()
    {
        var u = new ULTIMA { tam = 8 };
        return GetLastInputInfo(ref u) ? u.quando : 0;
    }
    // Vale a placa de rede que mais recebeu, para nao contar duas vezes a mesma coisa.
    public static long Recebidos()
    {
        long m = 0;
        try
        {
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
                if (n.OperationalStatus == OperationalStatus.Up &&
                    n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    m = Math.Max(m, n.GetIPv4Statistics().BytesReceived);
        }
        catch (NetworkInformationException)
        {
        }
        return m;
    }
    public static bool Falta(string acf)
    {
        Func<string, long> n = k =>
        {
            long x;
            return long.TryParse(Regex.Match(acf, "\"" + k + "\"\\s+\"(\\d+)\"").Groups[1].Value, out x) ? x
                                                                                                         : 0;
        };
        return n("BytesToDownload") > 0 && n("BytesDownloaded") < n("BytesToDownload") ||
               n("BytesToStage") > 0 && n("BytesStaged") < n("BytesToStage");
    }

    // Jogos da Steam que ainda nao terminaram. Nenhum comando de fora faz a Steam adiantar o que ela agendou;
    // so o botao dela.
    public static List<Baixa> Pendentes()
    {
        var r = new List<Baixa>();
        foreach (var ap in Programa.Bibliotecas())
            try
            {
                foreach (var f in Directory.GetFiles(ap, "appmanifest_*.acf"))
                {
                    var b = Ler(File.ReadAllText(f), DateTime.Now);
                    if (b != null)
                        r.Add(b);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        return r.OrderBy(x => x.Quando ?? DateTime.MinValue).ThenByDescending(x => x.Feito).ToList();
    }
    public static Baixa Ler(string acf, DateTime agora)
    {
        if (!Falta(acf))
            return null;
        long q;
        long.TryParse(Regex.Match(acf, "\"ScheduledAutoUpdate\"\\s+\"(\\d+)\"").Groups[1].Value, out q);
        var d = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(q).ToLocalTime();
        return new Baixa { Nome = Regex.Match(acf, "\"name\"\\s+\"([^\"]*)\"").Groups[1].Value,
                           Feito = Feito(acf), Quando = q > 0 && d > agora ? d : (DateTime?)null };
    }
    public static bool Espera(IEnumerable<Baixa> l, DateTime comecou)
    {
        return l.Any(x => x.Quando != null && x.Quando.Value < comecou.AddHours(ESPERA));
    }
    public static string NomeDe(string id)
    {
        foreach (var ap in Programa.Bibliotecas())
            try
            {
                var f = Path.Combine(ap, "appmanifest_" + id + ".acf");
                if (File.Exists(f))
                    return Regex.Match(File.ReadAllText(f), "\"name\"\\s+\"([^\"]*)\"").Groups[1].Value;
            }
            catch (IOException)
            {
            }
        return "Jogo da Steam";
    }
    public static int Feito(string acf)
    {
        var a = Regex.Match(acf, "\"BytesDownloaded\"\\s+\"(\\d+)\"");
        var b = Regex.Match(acf, "\"BytesToDownload\"\\s+\"(\\d+)\"");
        double t = b.Success ? double.Parse(b.Groups[1].Value) : 0;
        return t <= 0 || !a.Success ? 0 : (int)Math.Min(99, 100 * double.Parse(a.Groups[1].Value) / t);
    }

    // fim = "suspender" ou "desligar". apagar = desliga a tela agora; senao so espera, com o PC em uso.
    public void Comecar(IntPtr h, string fim, bool apagar)
    {
        if (Ativo)
            Parar(null);
        Fim = fim;
        Apagada = apagar;
        janela = h;
        var m = new MOTIVO { flags = 1, texto = "TelaJogos: baixando jogos" };
        pedido = PowerCreateRequest(ref m);
        if (pedido != IntPtr.Zero && pedido != new IntPtr(-1))
        {
            PowerSetRequest(pedido, 1);
        }
        comecou = medir = DateTime.Now;
        v = new Vigilia(comecou);
        conta = 0;
        apagou = viuSteam = false;
        var l = Pendentes();
        if (l.Count > 0 && Process.GetProcessesByName("steam").Length == 0)
            try
            {
                Process.Start(Path.Combine(Programa.PastaSteam(), "steam.exe"), "-silent");
            }
            catch (Exception x)
            {
                log("Downloads: a Steam nao abriu: " + x.Message);
            } // sem ela aberta, nada continua
        log("Downloads: " + (apagar ? "tela apagada, " : "") + "ao terminar vai " + fim +
            (l.Count > 0
                 ? " (na Steam: " + string.Join(", ", l.Select(x => x.Nome + " " + x.Texto(comecou))) + ")"
                 : ""));
    }
    public void Parar(string porque)
    {
        if (!Ativo)
            return;
        long mb = v.Total >> 20;
        v = null;
        Fim = "";
        Apagada = false;
        if (pedido != IntPtr.Zero && pedido != new IntPtr(-1))
        {
            PowerClearRequest(pedido, 1);
            CloseHandle(pedido);
        }
        pedido = IntPtr.Zero;
        if (porque != null)
            log("Downloads: " + porque + (mb > 0 ? ", " + mb + " MB recebidos" : ""));
    }
    // Chamado a cada meio segundo. usou = a pessoa mexeu no controle. d = o que a Steam baixa agora.
    public void Passo(bool usou, bool jogo, Download d)
    {
        if (!Ativo)
            return;
        var t = DateTime.Now;
        double seg = (t - comecou).TotalSeconds;
        if (d != null)
            viuSteam = true;
        if (Apagada)
        {
            if (jogo)
            {
                Parar("um jogo abriu");
                return;
            }
            if (seg < 3)
            {
                toque = Toque();
                return;
            } // tempo de soltar o botao
            if (!apagou)
            {
                apagou = true;
                PostMessage(janela, 0x112, new IntPtr(0xF170), new IntPtr(2));
                toque = Toque();
                return;
            }
            if (seg > 5 && (usou || Toque() != toque))
            {
                mouse_event(1, 1, 0, 0, UIntPtr.Zero);
                mouse_event(1, -1, 0, 0, UIntPtr.Zero);
                Parar("a pessoa voltou");
                return;
            }
            if (seg <= 5)
                toque = Toque();
        }
        if (t < medir)
            return;
        medir = t.AddSeconds(10);
        bool anda = d != null && (d.Instalando || d.Vel > Vigilia.MINIMO);
        var l = Pendentes();
        long r;
        if (Apagada || !viuSteam)
            r = Recebidos();
        else
        {
            r = conta;
            v.Quieto = 1;
        } // com a pessoa usando o PC, a internet dela nao conta: vale o que a Steam diz
        if (!v.Acabou(r, l.Any(x => x.Quando == null), jogo || anda || Espera(l, comecou), t))
            return;
        bool algo = v.Baixou || viuSteam, tela = Apagada;
        var f = Fim;
        if (!algo && !tela)
        {
            Parar("nada para baixar, fica ligado");
            return;
        }
        Parar(algo ? "terminaram" : "nada para baixar");
        acabou(f, tela);
    }
    public static IEnumerable<string> Testar()
    {
        Func<string, bool, string> ok = (n, x) => (x ? "PASSOU  " : "FALHOU  ") + n;
        var t = new DateTime(2026, 1, 1);
        long b = 1000;
        var v = new Vigilia(t);
        bool cedo = false;
        int m = 0;
        for (; m < 60; m++)
        {
            b += 60L * 5 * 1024 * 1024;
            cedo |= v.Acabou(b, true, false, t.AddMinutes(m));
        }
        int fim = 0;
        for (int k = 1; k < 30 && fim == 0; k++)
            if (v.Acabou(b += 60 * 2000, false, false, t.AddMinutes(59 + k)))
                fim = k;
        yield return ok("standby: espera baixar tudo e dorme " + Vigilia.QUIETO + " min depois",
                        !cedo && fim == Vigilia.QUIETO && v.Baixou);
        v = new Vigilia(t);
        fim = 0;
        for (int k = 0; k < 30 && fim == 0; k++)
            if (v.Acabou(5, true, false, t.AddMinutes(k)))
                fim = k;
        yield return ok("standby: download travado nao deixa o PC ligado a noite toda",
                        fim == Vigilia.PARADO && !v.Baixou);
        yield return ok(
            "standby: sabe o que falta na Steam",
            Falta("\"BytesToDownload\" \"200\" \"BytesDownloaded\" \"84\"") &&
                Falta("\"BytesToDownload\" \"200\" \"BytesDownloaded\" \"200\" \"BytesToStage\" \"9\" " +
                      "\"BytesStaged\" \"3\"") &&
                !Falta("\"StateFlags\" \"4\" \"BytesToDownload\" \"200\" \"BytesDownloaded\" \"200\"") &&
                !Falta("\"StateFlags\" \"4\""));
        yield return ok("standby: le a internet do PC", Recebidos() > 0);
        v = new Vigilia(t);
        fim = 0;
        for (int k = 0; k < 400 && fim == 0; k++)
            if (v.Acabou(5, false, k < 180, t.AddMinutes(k)))
                fim = k;
        yield return ok("standby: espera o horario que a Steam marcou", fim == 179 + Vigilia.QUIETO);
        var hoje = DateTime.Now;
        Func<DateTime, string> acf = d =>
            "\"name\" \"Jogo\" \"BytesToDownload\" \"200\" \"BytesDownloaded\" \"50\" " +
            "\"ScheduledAutoUpdate\" \"" +
            (long)(d.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds +
            "\"";
        var perto = Ler(acf(hoje.AddHours(3)), hoje);
        var longe = Ler(acf(hoje.AddDays(9)), hoje);
        var ja = Ler(acf(hoje.AddHours(-1)), hoje);
        yield return ok("standby: separa o que baixa agora, hoje e outro dia",
                        perto.Quando != null && longe.Quando != null && ja.Quando == null &&
                            ja.Texto(hoje) == "25%" && Espera(new[] { perto }, hoje) &&
                            !Espera(new[] { longe }, hoje) && !Espera(new[] { ja }, hoje) &&
                            longe.Texto(hoje).StartsWith("em "));
        yield return "falta baixar na Steam agora: " +
            string.Join(", ", Pendentes().Select(x => x.Nome + " " + x.Texto(hoje)));
    }
}
