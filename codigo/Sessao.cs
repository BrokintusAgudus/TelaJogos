// O que faz o modo console parecer um console: programas esperam a vez, a area de trabalho some e os
// programas abertos trocam pelo controle. Nada do Windows e fechado: a barra so fica escondida, e um vigia a
// devolve se o app parar.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Entrada
{
    // Hora em que a pessoa entrou no Windows. A hora em que o PC ligou nao serve: ela pode demorar para
    // digitar o PIN.
    public static DateTime Hora()
    {
        var fz = Environment.GetEnvironmentVariable("TELAJOGOS_ENTROU");
        if (fz != null)
            return DateTime.ParseExact(fz, "yyyy-MM-dd HH:mm:ss", null); // so para ensaiar a ligada do PC
        int s;
        using (var eu = Process.GetCurrentProcess()) s = eu.SessionId;
        DateTime? h = null;
        foreach (var n in new[] { "sihost", "explorer" })
        {
            foreach (var p in Process.GetProcessesByName(n))
                using (p)
                try
                {
                    if (p.SessionId == s && (h == null || p.StartTime < h))
                        h = p.StartTime;
                }
                catch (Exception)
                {
                }
            if (h != null)
                return h.Value;
        }
        return Caixa.Boot();
    }
    public static bool Agora(DateTime entrou, DateTime agora)
    {
        return (agora - entrou).TotalMinutes < 5;
    }
}

// Programas que abrem com o Windows esperam ate a pessoa sair do modo console. Usa a mesma chave do
// Gerenciador de Tarefas, e guarda como estava.
static class Arranque
{
    const string RUN = @"Software\Microsoft\Windows\CurrentVersion\Run",
                 OK = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    static readonly Regex fica = new Regex(
        @"telajogos|realtek|dolby|dualsense|dsx|ds4windows|nvidia|amd|radeon|intel|security|defender|avast|" +
        @"avg|kaspersky|bitdefender|norton|mcafee|eset|malware|audio|driver|touchpad|synaptics|tailscale|vpn",
        RegexOptions.IgnoreCase); // som, controle, video e protecao abrem na hora
    static readonly Regex depois =
        new Regex(@"jbl|quantum|logi|razer|corsair|steelseries|hyperx|nahimic",
                  RegexOptions.IgnoreCase); // paineis de fone, mouse e teclado: abrem com o console ja pronto
    static string Arq(string dir)
    {
        return Path.Combine(dir, "arranque.txt");
    }
    static string Texto(byte[] b)
    {
        return b == null ? "-" : Convert.ToBase64String(b);
    }
    static List<string[]> Lidos(string dir)
    {
        try
        {
            return File.Exists(Arq(dir)) ? File.ReadAllLines(Arq(dir))
                                               .Select(x => x.Split('\t'))
                                               .Where(x => x.Length == 3)
                                               .ToList()
                                         : new List<string[]>();
        }
        catch (IOException)
        {
            return new List<string[]>();
        }
    }
    public static bool Ligado(string dir)
    {
        return File.Exists(Arq(dir));
    }
    static bool Aberto(byte[] b)
    {
        return b == null || b.Length == 0 || (b[0] & 1) == 0;
    }
    // Cada linha: nome, valor de antes e "espera" ou "livre" (a pessoa religou no Windows: respeita).
    public static int Aplicar(string dir, string raiz = "")
    {
        var l = Lidos(dir);
        using (var run = Registry.CurrentUser.OpenSubKey(raiz + RUN)) using (
            var ok = Registry.CurrentUser.CreateSubKey(raiz + OK))
        {
            if (run != null)
                foreach (var n in run.GetValueNames())
                {
                    var cmd = run.GetValue(n) as string;
                    if (n == "" || n.Contains("\t") || cmd == null || fica.IsMatch(n + " " + cmd))
                        continue;
                    var b = ok.GetValue(n) as byte[];
                    var eu = l.FirstOrDefault(x => x[0] == n);
                    if (!Aberto(b))
                        continue;
                    if (eu != null)
                    {
                        eu[2] = "livre";
                        continue;
                    }
                    l.Add(new[] { n, Texto(b), depois.IsMatch(n + " " + cmd) ? "depois" : "espera" });
                }
            File.WriteAllLines(
                Arq(dir),
                l.Select(x => string.Join("\t", x)).ToArray()); // primeiro anota como estava, depois muda
            foreach (var x in l.Where(x => x[2] != "livre"))
                if (run != null && run.GetValue(x[0]) != null && Aberto(ok.GetValue(x[0]) as byte[]))
                    ok.SetValue(x[0],
                                new byte[] { 3, 0, 0, 0 }
                                    .Concat(BitConverter.GetBytes(DateTime.Now.ToFileTime()))
                                    .ToArray(),
                                RegistryValueKind.Binary);
        }
        return l.Count(x => x[2] != "livre");
    }
    public static void Desfazer(string dir, string raiz = "")
    {
        if (!Ligado(dir))
            return;
        using (var ok = Registry.CurrentUser.CreateSubKey(
                   raiz + OK)) foreach (var x in Lidos(dir)) if (x[2] != "livre" &&
                                                                 !Aberto(ok.GetValue(x[0]) as byte[]))
        {
            if (x[1] == "-")
                ok.DeleteValue(x[0], false);
            else
                ok.SetValue(x[0], Convert.FromBase64String(x[1]), RegistryValueKind.Binary);
        }
        File.Delete(Arq(dir));
    }
    public static List<string> Comandos(string dir, string raiz = "", string fila = "espera")
    {
        using (var run = Registry.CurrentUser.OpenSubKey(raiz + RUN)) return run == null
            ? new List<string>()
            : Lidos(dir)
                  .Where(x => x[2] == fila)
                  .Select(x => run.GetValue(x[0]) as string)
                  .Where(x => x != null)
                  .ToList();
    }
    public static List<string> Nomes(string dir, string raiz = "", string fila = "espera")
    {
        using (var run = Registry.CurrentUser.OpenSubKey(raiz + RUN)) return run == null
            ? new List<string>()
            : Lidos(dir).Where(x => x[2] == fila && run.GetValue(x[0]) is string).Select(x => x[0]).ToList();
    }
    // "C:\a b\c.exe" -x  ou  C:\a b\c.exe -x
    public static string[] Partir(string s)
    {
        s = Environment.ExpandEnvironmentVariables(s.Trim());
        if (s.StartsWith("\""))
        {
            int f = s.IndexOf('"', 1);
            return f < 0 ? null : new[] { s.Substring(1, f - 1), s.Substring(f + 1).Trim() };
        }
        var m = Regex.Match(s, @"^(.+?\.(?:exe|cmd|bat|com))(?:\s+(.*))?$", RegexOptions.IgnoreCase);
        return m.Success ? new[] { m.Groups[1].Value, m.Groups[2].Value } : null;
    }
    public static int Abrir(List<string> l, Action<string> log)
    {
        int n = 0;
        foreach (var c in l)
        {
            var p = Partir(c);
            if (p == null)
            {
                log("AVISO: nao entendi como abrir um programa do inicio");
                continue;
            }
            try
            {
                using (Process.Start(new ProcessStartInfo(
                    p[0], p[1]) { UseShellExecute = true,
                                  WorkingDirectory = File.Exists(p[0]) ? Path.GetDirectoryName(p[0]) : "" }))
                    n++;
            }
            catch (Exception x)
            {
                log("AVISO: " + Path.GetFileName(p[0]) + " nao abriu: " + x.Message);
            }
        }
        return n;
    }
    // O Windows espera quase meio minuto parado antes de abrir os programas do inicio. Com o modo console
    // logo ao ligar, essa espera sai. Guarda como estava.
    const string FILA = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize";
    static readonly string[] PRESSA = { "StartupDelayInMSec", "WaitForIdleState" };
    static string ArqP(string dir)
    {
        return Path.Combine(dir, "arranque_espera.txt");
    }
    public static bool ComPressa(string dir)
    {
        return File.Exists(ArqP(dir));
    }
    public static void Apressar(string dir, bool sim, string raiz = "")
    {
        if (sim)
        {
            using (var k = Registry.CurrentUser.CreateSubKey(raiz + FILA))
            {
                if (!ComPressa(dir))
                    File.WriteAllLines(ArqP(dir), PRESSA
                                                      .Select(n =>
                                                              {
                                                                  var v = k.GetValue(n);
                                                                  return n + "\t" +
                                                                         (v is int ? v.ToString() : "-");
                                                              })
                                                      .ToArray());
                foreach (var n in PRESSA)
                    k.SetValue(n, 0, RegistryValueKind.DWord);
            }
            return;
        }
        if (!ComPressa(dir))
            return;
        using (var k = Registry.CurrentUser.CreateSubKey(
                   raiz + FILA)) foreach (var x in File.ReadAllLines(ArqP(dir))
                                              .Select(x => x.Split('\t'))
                                              .Where(x => x.Length == 2 && PRESSA.Contains(x[0])))
        {
            int v;
            if (int.TryParse(x[1], out v))
                k.SetValue(x[0], v, RegistryValueKind.DWord);
            else
                k.DeleteValue(x[0], false);
        }
        File.Delete(ArqP(dir));
    }
    // Uma vez por entrada no Windows, mesmo que o app reinicie.
    public static bool Primeira(string dir, DateTime entrou)
    {
        var a = Path.Combine(dir, "arranque_vez.txt");
        var s = entrou.ToString("yyyy-MM-dd HH:mm:ss");
        try
        {
            if (File.Exists(a) && File.ReadAllText(a) == s)
                return false;
            File.WriteAllText(a, s);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        const string raiz = @"Software\TelaJogosTeste\";
        var d = Path.Combine(pasta, "arranque");
        Directory.CreateDirectory(d);
        var o = new List<string>();
        try
        {
            byte[] dois = { 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                   tres = { 3, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0 };
            Func<string, byte[]> le = n =>
            { using (var k = Registry.CurrentUser.OpenSubKey(raiz + OK)) return k.GetValue(n) as byte[]; };
            using (var k = Registry.CurrentUser.CreateSubKey(raiz + RUN))
            {
                k.SetValue("Conversa", "\"C:\\a b\\c.exe\" --x");
                k.SetValue("Nuvem", @"C:\n v\n.exe /bg");
                k.SetValue("Parado", @"C:\p.exe");
                k.SetValue("JBL Som", @"C:\j.exe");
                k.SetValue("Realtek", @"C:\r.exe");
                k.SetValue("TelaJogos", @"C:\t.exe");
            }
            using (var k = Registry.CurrentUser.CreateSubKey(raiz + OK))
            {
                k.SetValue("Nuvem", dois);
                k.SetValue("Parado", tres);
            }
            int q = Aplicar(d, raiz);
            o.Add(r("inicio: os programas esperam, o painel do fone vem depois, menos som, controle e o " +
                    "que ja estava desligado",
                    q == 3 && !Aberto(le("Conversa")) && !Aberto(le("Nuvem")) && !Aberto(le("JBL Som")) &&
                        Comandos(d, raiz, "depois").Count == 1 && le("Realtek") == null &&
                        le("TelaJogos") == null && le("Parado").SequenceEqual(tres) &&
                        Comandos(d, raiz).Count == 2));
            q = Aplicar(d, raiz);
            o.Add(r("inicio: repetir nao perde como estava antes",
                    q == 3 && Lidos(d).First(x => x[0] == "Nuvem") [1] == Texto(dois)));
            using (var k = Registry.CurrentUser.CreateSubKey(raiz + OK)) k.SetValue("Conversa", dois);
            q = Aplicar(d, raiz);
            o.Add(r("inicio: religou no Windows, o app respeita",
                    q == 2 && Aberto(le("Conversa")) && Comandos(d, raiz).Count == 1));
            Desfazer(d, raiz);
            o.Add(r("inicio: desligar devolve tudo",
                    !Ligado(d) && le("JBL Som") == null && le("Nuvem").SequenceEqual(dois) &&
                        le("Conversa").SequenceEqual(dois) && le("Parado").SequenceEqual(tres)));
            using (var k = Registry.CurrentUser.CreateSubKey(raiz + FILA))
            {
                k.SetValue("StartupDelayInMSec", 5000);
                Apressar(d, true, raiz);
                Apressar(d, true, raiz);
                bool z =
                    (int)k.GetValue("StartupDelayInMSec") == 0 && (int)k.GetValue("WaitForIdleState") == 0;
                Apressar(d, false, raiz);
                o.Add(r("inicio: tira a espera do Windows e devolve igual",
                        z && (int)k.GetValue("StartupDelayInMSec") == 5000 &&
                            k.GetValue("WaitForIdleState") == null && !ComPressa(d)));
            }
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\TelaJogosTeste", false);
        }
        var a = Partir("\"C:\\a b\\c.exe\" --x 1");
        var b2 = Partir(@"C:\n v\n.exe /bg");
        var c2 = Partir(@"C:\p.exe");
        o.Add(r("inicio: separa programa e opcoes", a[0] == @"C:\a b\c.exe" && a[1] == "--x 1" &&
                                                        b2[0] == @"C:\n v\n.exe" && b2[1] == "/bg" &&
                                                        c2[1] == "" && Partir("nada") == null));
        var e = new DateTime(2026, 12, 25, 8, 39, 10);
        o.Add(r("inicio: conta de quando a pessoa entrou",
                Entrada.Agora(e, e.AddMinutes(1)) && !Entrada.Agora(e, e.AddMinutes(6)) &&
                    Entrada.Hora() <= DateTime.Now && Primeira(d, e) && !Primeira(d, e) &&
                    Primeira(d, e.AddDays(1))));
        return o;
    }
}

// O PC acabou de ligar direto no modo console: tela preta ja no primeiro instante, antes de carregar o resto
// do app. Sai quando a janela do console aparece, ou em 90 s.
class Primeiro : Form
{
    static volatile bool fim;
    static volatile int console;
    Primeiro()
    {
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Color.Black;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Bounds = Screen.PrimaryScreen.Bounds;
        TopMost = true;
        DoubleBuffered = true;
    }
    readonly DateTime nasceu = DateTime.Now;
    protected override bool ShowWithoutActivation
    {
        get {
            return true;
        }
    }
    protected override CreateParams CreateParams
    {
        get {
            var p = base.CreateParams;
            p.ExStyle |= 0x08000000 | 0x80;
            return p;
        }
    }
    // As quatro barras da marca respirando, para uma ligada lenta nao parecer travada. So aparecem depois de
    // um segundo e meio.
    protected override void OnPaint(PaintEventArgs e)
    {
        double t = (DateTime.Now - nasceu).TotalSeconds - 1.5;
        if (t <= 0)
            return;
        double u = Height / 1080.0;
        var alt = new[] { 0.49, 0.76, 1.0, 0.64 };
        int cx = Width / 2, ba = (int)(Height / 2 + 48 * u);
        double entra = Math.Min(1, t / 0.8);
        for (int i = 0; i < 4; i++)
        {
            double o = 0.5 + 0.5 * Math.Sin(t * 2.6 - i * 0.7);
            int c = (int)((60 + 150 * o) * entra), h = (int)(96 * u * alt[i]), l = (int)(15 * u);
            using (var b = new SolidBrush(Color.FromArgb(c, c, c)))
                e.Graphics.FillRectangle(b, cx + (int)((i - 2) * 23 * u + 4 * u), ba - h, l, h);
        }
    }
    static bool Diz(string dir, string a, string v)
    {
        var f = Path.Combine(dir, a);
        return File.Exists(f) && File.ReadAllText(f).Trim() == v;
    }
    public static bool Deve(string dir, DateTime entrou, DateTime agora)
    {
        try
        {
            return Diz(dir, "direto.txt", "sim") && !Diz(dir, "completo.txt", "nao") &&
                   Entrada.Agora(entrou, agora) &&
                   !Diz(dir, "arranque_vez.txt", entrou.ToString("yyyy-MM-dd HH:mm:ss"));
        }
        catch (IOException)
        {
            return false;
        }
    }
    public static bool Cobrir(string dir)
    {
        if (!Deve(dir, Entrada.Hora(), DateTime.Now))
            return false;
        var t = new System.Threading.Thread(() =>
                                            {
                                                try
                                                {
                                                    using (var f = new Primeiro())
                                                    {
                                                        var de = DateTime.Now;
                                                        var r =
                                                            new System.Windows.Forms.Timer { Interval = 40 };
                                                        int vista = 0;
                                                        r.Tick += (s, e) =>
                                                        {
                                                            f.Invalidate();
                                                            if (NaTela() && ++vista > 6)
                                                                fim = true;
                                                            if (fim || (DateTime.Now - de).TotalSeconds > 90)
                                                            {
                                                                r.Stop();
                                                                f.Close();
                                                            }
                                                        };
                                                        r.Start();
                                                        Application.Run(f);
                                                    }
                                                }
                                                catch (Exception)
                                                {
                                                }
                                            });
        t.IsBackground = true;
        t.SetApartmentState(System.Threading.ApartmentState.STA);
        t.Start();
        return true;
    }
    public static void Sair()
    {
        fim = true;
    }
    public static void Ate(int pid)
    {
        console = pid;
    } // sai quando a janela do console ja estiver na tela
    static bool NaTela()
    {
        if (console == 0)
            return false;
        try
        {
            using (var p = Process.GetProcessById(console)) return p.MainWindowHandle != IntPtr.Zero;
        }
        catch (ArgumentException)
        {
            fim = true;
            return false;
        }
        catch (InvalidOperationException)
        {
            fim = true;
            return false;
        }
    }
    public static IEnumerable<string> Testar(string pasta)
    {
        var d = Path.Combine(pasta, "primeiro");
        Directory.CreateDirectory(d);
        var e = new DateTime(2026, 12, 25, 8, 0, 0);
        var g = e.AddSeconds(8);
        bool a = Deve(d, e, g);
        File.WriteAllText(Path.Combine(d, "direto.txt"), "sim");
        bool b = Deve(d, e, g), tarde = Deve(d, e, e.AddMinutes(9));
        Arranque.Primeira(d, e);
        bool c = Deve(d, e, g);
        Directory.Delete(d, true);
        yield return (!a && b && !tarde && !c ? "PASSOU  " : "FALHOU  ") +
            "inicio: cobre a tela so quando o PC acabou de ligar, uma vez";
    }
}

// Fundo preto no lugar da area de trabalho, sem barra de tarefas. Fica atras de tudo, entao avisos e jogos
// aparecem normalmente.
class Cortina : Form
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindowW(string c, string t);
    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr h, int n);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int l, int a, uint f);
    readonly string marca;
    readonly Action<string> log;
    bool posta;
    Process vigia;
    public bool Posta
    {
        get {
            return posta;
        }
    }
    public Cortina(string dir, Action<string> l)
    {
        marca = Path.Combine(dir, "cortina.txt");
        log = l;
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Color.Black;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Text = "";
    }
    protected override bool ShowWithoutActivation
    {
        get {
            return true;
        }
    }
    protected override CreateParams CreateParams
    {
        get {
            var p = base.CreateParams;
            p.ExStyle |= 0x08000000 | 0x80;
            return p;
        }
    } // nunca pega o foco nem aparece no Alt+Tab
    static void Barra(bool sim)
    {
        var h = FindWindowW("Shell_TrayWnd", null);
        if (h != IntPtr.Zero && IsWindowVisible(h) != sim)
            ShowWindow(h, sim ? 8 : 0);
    }
    // Do modo console ate a pessoa pedir o Windows: vale tambem com o jogo abrindo, rodando e fechando.
    // Ctrl+Shift+F12 devolve o Windows na hora.
    public static bool Quer(bool console, bool pediu, bool jogando, bool sessao)
    {
        return console || sessao && (pediu || jogando);
    }
    public void Passo(bool sim)
    {
        if (sim)
        {
            var b = Screen.PrimaryScreen.Bounds;
            if (!posta)
            {
                posta = true;
                try
                {
                    File.WriteAllText(marca, "");
                    vigia = Process.Start(new ProcessStartInfo(
                        Application.ExecutablePath,
                        "--guarda " + Process.GetCurrentProcess().Id) { UseShellExecute = false });
                }
                catch (Exception x)
                {
                    log("AVISO: area de trabalho continua a mostra: " + x.Message);
                    posta = false;
                    sim = false;
                }
                if (sim)
                {
                    Barra(false);
                    Bounds = b;
                    Show();
                    Cobrir();
                }
            }
            else
            {
                Barra(false);
                if (Bounds != b)
                {
                    SetWindowPos(Handle, IntPtr.Zero, b.X, b.Y, b.Width, b.Height, 0x14);
                    Invalidate();
                }
            }
        }
        else if (posta)
        {
            posta = false;
            Barra(true);
            Hide();
            Arte(null);
            try
            {
                File.Delete(marca);
                if (vigia != null && !vigia.HasExited)
                    vigia.Kill();
            }
            catch (Exception)
            {
            }
            if (vigia != null)
                vigia.Dispose();
            vigia = null;
        }
    }
    // Na frente de tudo que a pessoa ja tinha aberto; o console, o launcher e o jogo ficam na frente dela.
    public void Cobrir()
    {
        if (!posta)
            return;
        SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
        SetWindowPos(Handle, new IntPtr(-2), 0, 0, 0, 0, 0x13);
    }
    // Presa na frente de tudo por um instante, e depois de volta para tras do jogo.
    public void PorCima()
    {
        if (posta)
            SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
    }
    public void PorTras(IntPtr h)
    {
        if (!posta)
            return;
        SetWindowPos(Handle, new IntPtr(-2), 0, 0, 0, 0, 0x13);
        if (h != IntPtr.Zero && (GetWindowLong(h, -20) & 8) == 0)
            SetWindowPos(Handle, h, 0, 0, 0, 0, 0x13);
    }
    [DllImport("user32.dll")]
    static extern int GetWindowLong(IntPtr h, int i);
    public void Atras(IntPtr h)
    {
        if (posta && h != IntPtr.Zero && (GetWindowLong(h, -20) & 8) == 0)
            SetWindowPos(Handle, h, 0, 0, 0, 0, 0x13);
    }
    Bitmap arte;
    public void Arte(string arq)
    {
        var velha = arte;
        arte = null;
        try
        {
            if (!string.IsNullOrEmpty(arq) && File.Exists(arq))
                using (var o = Image.FromFile(arq)) arte =
                    new Bitmap(o, new Size(Math.Min(1920, o.Width),
                                           Math.Max(1, o.Height * Math.Min(1920, o.Width) / o.Width)));
        }
        catch (Exception)
        {
        }
        if (velha != null)
            velha.Dispose();
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        if (arte == null)
            return;
        double k = Math.Max((double)Width / arte.Width, (double)Height / arte.Height);
        int w = (int)(arte.Width * k) + 1, a = (int)(arte.Height * k) + 1;
        e.Graphics.DrawImage(arte, (Width - w) / 2, (Height - a) / 2, w, a);
        using (var b = new SolidBrush(Color.FromArgb(150, 15, 8, 7)))
            e.Graphics.FillRectangle(b, ClientRectangle);
    }
    // O app caiu com a barra escondida: devolve ao abrir de novo.
    public static void Socorro(string dir)
    {
        var m = Path.Combine(dir, "cortina.txt");
        try
        {
            if (File.Exists(m))
            {
                Barra(true);
                File.Delete(m);
            }
        }
        catch (IOException)
        {
            Barra(true);
        }
    }
    public static void Vigiar(string dir, int pid)
    {
        try
        {
            using (var p = Process.GetProcessById(pid)) p.WaitForExit();
        }
        catch (ArgumentException)
        {
        }
        Socorro(dir);
    }
    public static IEnumerable<string> Testar()
    {
        yield return (Quer(true, false, false, false) && Quer(false, true, false, true) &&
                              Quer(false, true, true, true) && Quer(false, false, true, true) &&
                              !Quer(false, false, true, false) && !Quer(false, true, true, false) &&
                              !Quer(false, false, false, true)
                          ? "PASSOU  "
                          : "FALHOU  ") +
            "area de trabalho: some no console e no jogo aberto por ele, e volta quando a pessoa pede";
    }
}

// Programas abertos com janela, o usado por ultimo primeiro.
class ProgramaAberto
{
    public IntPtr H;
    public string Nome, Titulo, Exe;
    delegate bool Cada(IntPtr h, IntPtr l);
    [DllImport("user32.dll")]
    static extern bool EnumWindows(Cada f, IntPtr l);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]
    static extern IntPtr GetWindow(IntPtr h, uint q);
    [DllImport("dwmapi.dll")]
    static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int t);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int GetClassNameW(IntPtr h, StringBuilder s, int n);
    static readonly Regex fora = new Regex(@"^(Progman|WorkerW|Shell_TrayWnd|Shell_SecondaryTrayWnd|" +
                                           @"Windows\.UI\.Core\.CoreWindow|XamlExplorerHostIslandWindow)$"),
                          exes = new Regex(@"^(TelaJogos.*|Taskmgr|TextInputHost|ShellExperienceHost|" +
                                           @"SearchHost|StartMenuExperienceHost|LockApp)$",
                                           RegexOptions.IgnoreCase);
    public static bool Conta(bool visivel, bool temDono, int estilo, int oculta, string classe, string titulo,
                             string exe)
    {
        return visivel && titulo != "" && oculta == 0 && (!temDono || (estilo & 0x40000) != 0) &&
               (estilo & 0x80) == 0 && !fora.IsMatch(classe) && !exes.IsMatch(exe);
    }
    public static List<ProgramaAberto> Todos()
    {
        var l = new List<ProgramaAberto>();
        EnumWindows(
            (h, z) =>
            {
                if (!IsWindowVisible(h))
                    return true;
                var t = Janelas.Titulo(h);
                if (t == "")
                    return true;
                int o = 0;
                DwmGetWindowAttribute(h, 14, out o, 4);
                var c = new StringBuilder(100);
                GetClassNameW(h, c, 100);
                var exe = Janelas.Dono(h);
                if (Conta(true, GetWindow(h, 4) != IntPtr.Zero, Janelas.GetWindowLong(h, -20), o,
                          c.ToString(), t, exe))
                {
                    uint p;
                    Janelas.GetWindowThreadProcessId(h, out p);
                    var cam = Vigia.Caminho(p);
                    l.Add(new ProgramaAberto { H = h, Titulo = t, Exe = cam,
                                               Nome = Chamar(cam, exe, c.ToString(), t) });
                }
                return true;
            },
            IntPtr.Zero);
        return l;
    }
    static string Chamar(string cam, string exe, string classe, string titulo)
    {
        if (classe == "ApplicationFrameWindow")
            return titulo;
        var certo = Espaco.Certo(exe);
        if (certo != null)
            return certo;
        try
        {
            if (cam != null && File.Exists(cam))
            {
                var d = FileVersionInfo.GetVersionInfo(cam).FileDescription;
                if (!string.IsNullOrWhiteSpace(d))
                    return d.Trim();
            }
        }
        catch (Exception)
        {
        }
        return exe == "" ? titulo : exe;
    }
    public static IEnumerable<string> Testar()
    {
        bool ok = Conta(true, false, 0, 0, "Chrome_WidgetWin_1", "Pagina", "chrome") &&
                  !Conta(true, false, 0, 0, "Progman", "Program Manager", "explorer") &&
                  Conta(true, false, 0, 0, "CabinetWClass", "Downloads", "explorer") &&
                  !Conta(true, false, 0x80, 0, "X", "Dica", "a") &&
                  !Conta(true, false, 0, 2, "ApplicationFrameWindow", "Loja", "ApplicationFrameHost") &&
                  !Conta(true, true, 0, 0, "#32770", "Salvar", "a") &&
                  !Conta(true, false, 0, 0, "HwndWrapper", "Modo console", "TelaJogos_v33") &&
                  !Conta(true, false, 0, 0, "X", "", "a");
        yield return (ok ? "PASSOU  " : "FALHOU  ") + "abertos: so programas de verdade, com janela";
        yield return "abertos agora: " + Todos().Count;
    }
}
