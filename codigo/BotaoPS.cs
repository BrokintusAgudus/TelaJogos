// A plaquinha do controle PS5 manda Windows+G junto com o botao PS, e a Game Bar abre em cima da tela da
// Steam. Com um jogo da Steam na frente, barra so esse Windows+G. As duas teclas da plaquinha chegam no mesmo
// instante; na mao isso nao acontece. Fora dos jogos da Steam (Overwatch, LoL, area de trabalho) a escuta do
// teclado nem fica ligada.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

// So a decisao, sem Windows no meio, para dar para testar.
class FiltroPS
{
    public const int WIN = 0x5B, WIN2 = 0x5C, G = 0x47, JUNTO = 8; // milissegundos entre as duas teclas
    bool win, outra, barrado;
    public bool Pulso;
    uint quando;
    // true = barrar esta tecla
    public bool Tecla(int vk, bool desce, uint t)
    {
        Pulso = false;
        if (vk == WIN || vk == WIN2)
        {
            if (desce && !win)
            {
                quando = t;
                outra = false;
            }
            win = desce;
            return false;
        }
        if (vk == G)
        {
            if (!desce)
            {
                bool b = barrado;
                Pulso = b && t - quando < ToqueCurto.MAX;
                barrado = false;
                return b;
            }
            if (barrado)
                return true; // repeticao da mesma tecla
            if (win && !outra && t - quando <= JUNTO)
            {
                outra = true;
                barrado = true;
                return true;
            }
        }
        if (desce)
            outra = true;
        return false;
    }
}

// No modo console a tecla Windows chama o console, como num videogame: nada do menu Iniciar. Windows+L
// continua bloqueando o PC.
class FiltroConsole
{
    readonly FiltroPS adaptador = new FiltroPS();
    public bool Pulso { get { return adaptador.Pulso; } }
    bool win, outra, ctrl, shift;
    uint visto;
    readonly System.Collections.Generic.HashSet<int> presas = new System.Collections.Generic.HashSet<int>();
    public bool Chamou, Trancar;
    public bool Tecla(int vk, bool desce, uint t)
    {
        adaptador.Tecla(vk, desce, t);
        if (vk == 0x11 || vk == 0xA2 || vk == 0xA3)
            ctrl = desce;
        if (vk == 0x10 || vk == 0xA0 || vk == 0xA1)
            shift = desce;
        if (vk == FiltroPS.WIN || vk == FiltroPS.WIN2)
        {
            if (desce)
            {
                if (!win)
                {
                    win = true;
                    outra = false;
                }
                visto = t;
            }
            else if (win)
            {
                win = false;
                if (!outra)
                    Chamou = true;
            }
            return true;
        }
        if (!desce)
            return presas.Remove(vk);
        if (win && t - visto > 3000)
            win = false; // o Windows engoliu a soltura (tela de seguranca): nao deixa o teclado preso
        if (win)
        {
            outra = true;
            if (vk == 0x4C && !presas.Contains(vk))
                Trancar = true;
            presas.Add(vk);
            return true;
        }
        if (vk == 0x1B && ctrl && !shift)
        {
            if (presas.Add(vk))
                Chamou = true;
            return true;
        } // Ctrl+Esc tambem abre o menu Iniciar; Ctrl+Shift+Esc continua
        return false;
    }
}

static class BotaoPS
{
    public static volatile bool Console;
    public static Action Chamar;
    static volatile bool barraWin;
    static readonly FiltroConsole tudo = new FiltroConsole();
    [DllImport("user32.dll")]
    static extern bool LockWorkStation();
    static readonly bool ensaio = Environment.GetEnvironmentVariable("TELAJOGOS_CONTROLE_TESTE") !=
                                  null; // so nos ensaios vale tecla simulada
    static uint pidProt;
    static bool prot;
    // Jogo com anti-trapaca na frente: nenhuma escuta nova do teclado.
    static bool ProtegidoNaFrente()
    {
        uint p;
        GetWindowThreadProcessId(GetForegroundWindow(), out p);
        if (p != pidProt)
        {
            pidProt = p;
            var c = p == 0 ? null : Vigia.Caminho(p);
            prot = c == null || Mapa.Protegido(Path.GetFileNameWithoutExtension(c), null) ||
                   Mapa.Protegido(Vigia.PastaDe(c) ?? "", null);
        }
        return prot;
    }
    delegate IntPtr Gancho(int c, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential)]
    struct TECLA
    {
        public uint vk, scan, flags, time;
        public IntPtr extra;
    }
    [DllImport("user32.dll", SetLastError = true)]
    static extern IntPtr SetWindowsHookEx(int id, Gancho f, IntPtr m, uint t);
    [DllImport("user32.dll")]
    static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")]
    static extern IntPtr CallNextHookEx(IntPtr h, int c, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr GetModuleHandle(string n);
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
    [DllImport("user32.dll")]
    static extern void keybd_event(byte vk, byte scan, uint f, UIntPtr e);

    static readonly Gancho guarda = Chegou; // nao deixa o .NET apagar a funcao em uso
    static IntPtr gancho;
    static FiltroPS filtro;
    static int barrados;
    static uint pidAntes;
    static bool jogoAntes;

    public static bool JogoDaSteam(string caminho)
    {
        var m = Regex.Match(caminho ?? "", @"\\steamapps\\common\\([^\\]+)\\", RegexOptions.IgnoreCase);
        return m.Success &&
               !Regex.IsMatch(
                   m.Groups[1].Value,
                   "^(DSX|Lossless Scaling|wallpaper_engine|Soundpad|Borderless Gaming|Steamworks Shared)$",
                   RegexOptions.IgnoreCase);
    }
    static bool JogoNaFrente()
    {
        uint p;
        GetWindowThreadProcessId(GetForegroundWindow(), out p);
        if (p != pidAntes)
        {
            pidAntes = p;
            var c = p == 0 ? null : Vigia.Caminho(p);
            jogoAntes = JogoDaSteam(c) ||
                        string.Equals(c, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase);
        } // no modo console o botao abre a lista de programas
        return jogoAntes;
    }
    static IntPtr Chegou(int c, IntPtr w, IntPtr l)
    {
        if (c == 0)
        {
            var k = (TECLA)Marshal.PtrToStructure(l, typeof(TECLA));
            if (barraWin && ((k.flags & 0x10) == 0 || ensaio))
            {
                bool b = tudo.Tecla((int)k.vk, (k.flags & 0x80) == 0, k.time);
                if (tudo.Pulso) ThreadPool.QueueUserWorkItem(_ => Inicio.PulsoAdaptador());
                if (tudo.Chamou)
                {
                    tudo.Chamou = false;
                    var f = Chamar;
                    if (f != null)
                        ThreadPool.QueueUserWorkItem(
                            _ => f());
                }
                if (tudo.Trancar)
                {
                    tudo.Trancar = false;
                    ThreadPool.QueueUserWorkItem(
                        _ => LockWorkStation());
                }
                if (b)
                    return new IntPtr(1);
            }
            else if ((k.flags & 0x10) == 0 && filtro.Tecla((int)k.vk, (k.flags & 0x80) == 0, k.time))
            { // 0x10 = tecla simulada por programa
                if (filtro.Pulso) ThreadPool.QueueUserWorkItem(_ => Inicio.PulsoAdaptador());
                if ((k.flags & 0x80) == 0)
                {
                    barrados++;
                    keybd_event(0xE8, 0, 0, UIntPtr.Zero);
                    keybd_event(0xE8, 0, 2, UIntPtr.Zero);
                } // tecla vazia: sem ela o Windows abriria o menu Iniciar
                return new IntPtr(1);
            }
        }
        return CallNextHookEx(gancho, c, w, l);
    }
    public static bool Ligar(bool sim)
    {
        if (sim && gancho == IntPtr.Zero)
        {
            filtro = new FiltroPS();
            gancho = SetWindowsHookEx(13, guarda, GetModuleHandle(null), 0);
        }
        else if (!sim && gancho != IntPtr.Zero)
        {
            UnhookWindowsHookEx(gancho);
            gancho = IntPtr.Zero;
        }
        return gancho != IntPtr.Zero;
    }
    // Linha propria: se o resto do app demorar, o teclado nao sente.
    public static void Iniciar(string dir, Func<bool> soSteam)
    {
        var th = new Thread(() =>
                            {
                                int anotados = 0;
                                // Sem associação, filtrar também o Win+G simultâneo do adaptador
                                // nos jogos Steam, mesmo que o Windows ainda marque o atalho como ligado.
                                bool semBarra = !BarraXbox.Disponivel();
                                var t = new System.Windows.Forms.Timer { Interval = 250 };
                                t.Tick += delegate
                                {
                                    try
                                    {
                                        bool w = Console && !ProtegidoNaFrente();
                                        barraWin = w;
                                        Ligar(w || JogoNaFrente() && !ProtegidoNaFrente() && (semBarra || soSteam()));
                                        if (barrados != anotados)
                                        {
                                            anotados = barrados;
                                            File.WriteAllText(Path.Combine(dir, "botaops.txt"),
                                                              DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") +
                                                                  " barrados nesta sessao: " + anotados);
                                        }
                                    }
                                    catch (Exception)
                                    {
                                        Ligar(false);
                                    }
                                };
                                t.Start();
                                Application.Run();
                            });
        th.IsBackground = true;
        th.Priority = ThreadPriority.AboveNormal;
        th.SetApartmentState(ApartmentState.STA);
        th.Start();
    }
    public static string[] Testar()
    {
        var o = new System.Collections.Generic.List<string>();
        Action<string, bool> ok = (x, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + x);
        const int W = FiltroPS.WIN, G = FiltroPS.G;
        var f = new FiltroPS();
        ok("PS: barra o G que vem junto", !f.Tecla(W, true, 100) && f.Tecla(G, true, 100) &&
                                              !f.Tecla(W, false, 127) && f.Tecla(G, false, 127));
        ok("PS de novo: barra de novo", !f.Tecla(W, true, 900) && f.Tecla(G, true, 901) &&
                                            f.Tecla(G, true, 1400) && f.Tecla(G, false, 1500) &&
                                            !f.Tecla(W, false, 1501));
        ok("Windows + G na mao passa", !f.Tecla(W, true, 2000) && !f.Tecla(G, true, 2060) &&
                                           !f.Tecla(G, false, 2100) && !f.Tecla(W, false, 2120));
        ok("G sozinho passa", !f.Tecla(G, true, 3000) && !f.Tecla(G, false, 3050));
        ok("outros atalhos passam", !f.Tecla(W, true, 4000) && !f.Tecla(0x44, true, 4001) &&
                                        !f.Tecla(0x44, false, 4020) && !f.Tecla(W, false, 4030));
        ok("Windows preso e G depois passa", !f.Tecla(W, true, 5000) && !f.Tecla(W, true, 5500) &&
                                                 !f.Tecla(G, true, 5501) && !f.Tecla(G, false, 5520) &&
                                                 !f.Tecla(W, false, 5530));
        ok("jogos da Steam contam",
           JogoDaSteam(@"F:\SteamLibrary\steamapps\common\Cyberpunk 2077\bin\x64\Cyberpunk2077.exe") &&
               JogoDaSteam(@"F:\SteamLibrary\steamapps\common\Deadlock\game\bin\win64\deadlock.exe"));
        ok("Overwatch, LoL e Windows nao contam",
           !JogoDaSteam(@"E:\WINDOWS\Overwatch\_retail_\Overwatch.exe") &&
               !JogoDaSteam(@"E:\Riot Games\League of Legends\Game\League of Legends.exe") &&
               !JogoDaSteam(@"C:\Windows\explorer.exe") && !JogoDaSteam(null));
        var c = new FiltroConsole();
        var dongle = new FiltroConsole();
        ok("PS: identifica apenas o aviso do protocolo de jogos",
           BarraXbox.Aviso("Obter um aplicativo para abrir este 'ms-gamingoverlay' link") &&
           BarraXbox.Aviso("Open ‘ms-gamingoverlay:’") && !BarraXbox.Aviso("ms-gamingoverlay-extra") &&
           !BarraXbox.Aviso("Abrir este arquivo .txt") && !BarraXbox.Aviso(null));
        ok("PS do adaptador: um pulso ao soltar, mesmo com repetição",
           dongle.Tecla(W, true, 10) && dongle.Tecla(G, true, 12) && !dongle.Pulso &&
           dongle.Tecla(G, true, 33) && !dongle.Pulso && dongle.Tecla(W, false, 72) &&
           dongle.Tecla(G, false, 73) && dongle.Pulso && !dongle.Chamou);
        ok("PS do adaptador: segurar não abre o menu",
           dongle.Tecla(W, true, 100) && dongle.Tecla(G, true, 101) &&
           dongle.Tecla(G, false, 1200) && !dongle.Pulso && dongle.Tecla(W, false, 1201) && !dongle.Chamou);
        ok("PS do adaptador: tecla Windows direita e toque curto",
           !f.Tecla(FiltroPS.WIN2, true, 6000) && f.Tecla(G, true, 6003) &&
           f.Tecla(G, false, 6100) && f.Pulso && !f.Tecla(FiltroPS.WIN2, false, 6101));
        ok("Windows no console: chama o console e o Iniciar nao abre",
           c.Tecla(W, true, 100) && !c.Chamou && c.Tecla(W, false, 180) && c.Chamou);
        c.Chamou = false;
        ok("Windows com outra tecla no console: nada acontece",
           c.Tecla(W, true, 1000) && c.Tecla(0x44, true, 1100) && c.Tecla(0x44, false, 1150) &&
               c.Tecla(W, false, 1200) && !c.Chamou && !c.Trancar);
        ok("Windows + L no console: bloqueia o PC", c.Tecla(W, true, 2000) && c.Tecla(0x4C, true, 2100) &&
                                                        c.Trancar && c.Tecla(0x4C, false, 2150) &&
                                                        c.Tecla(W, false, 2200) && !c.Chamou);
        ok("no console o resto do teclado passa", !c.Tecla(0x41, true, 3000) && !c.Tecla(0x41, false, 3050) &&
                                                      !c.Tecla(0x1B, true, 3100) &&
                                                      !c.Tecla(0x1B, false, 3150));
        ok("Ctrl+Esc nao abre o Iniciar; Ctrl+Shift+Esc passa",
           !c.Tecla(0xA2, true, 4000) && c.Tecla(0x1B, true, 4050) && c.Chamou &&
               c.Tecla(0x1B, false, 4080) && !c.Tecla(0xA0, true, 4100) && !c.Tecla(0x1B, true, 4150) &&
               !c.Tecla(0x1B, false, 4160) && !c.Tecla(0xA0, false, 4170) && !c.Tecla(0xA2, false, 4180));
        ok("soltura perdida nao prende o teclado", c.Tecla(W, true, 5000) && !c.Tecla(0x41, true, 9000));
        var w = System.Diagnostics.Stopwatch.StartNew();
        for (uint i = 0; i < 100000; i++)
            f.Tecla(0x41, i % 2 == 0, i);
        o.Add("custo por tecla: " + (w.Elapsed.TotalMilliseconds / 100000).ToString("0.00000") + " ms");
        return o.ToArray();
    }
}
