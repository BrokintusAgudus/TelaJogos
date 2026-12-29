// Mede FPS e travadas de cada partida. So escuta os avisos de quadro que o proprio Windows publica (ETW),
// do mesmo jeito que o PresentMon: nao entra no jogo, nao injeta nada e nao le a memoria dele.
// O Windows so deixa escutar quem esta no grupo "Usuarios de log de desempenho". Quem liga e a pessoa, pelo
// botao.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

// Tempo entre quadros de uma partida. Guarda so uma contagem por duracao, entao nao cresce com o tempo.
class Contagem
{
    readonly int[] hist = new int[10001];
    long ultimo;
    double media, soma;
    public int Quadros, Travadas; // hist: decimos de milissegundo, ate 1 s
    public double Segundos
    {
        get {
            return soma / 1000;
        }
    }
    public double Fps
    {
        get {
            return soma > 0? Quadros * 1000.0 / soma : 0;
        }
    }
    public void Parar()
    {
        ultimo = 0;
        media = 0;
    }
    public void Por(long t)
    { // t em unidades de 100 ns
        if (ultimo == 0 || t <= ultimo)
        {
            if (ultimo == 0)
                ultimo = t;
            return;
        }
        double d = (t - ultimo) / 10000.0;
        ultimo = t;
        if (d > 1000)
        {
            media = 0;
            return;
        } // carregando: nao e travada
        Quadros++;
        soma += d;
        hist[(int)(d * 10)]++;
        if (media > 0 && d > 25 && d > media * 2.5)
            Travadas++;
        media = media == 0 ? d : media * 0.95 + Math.Min(d, media * 4) * 0.05;
    }
    // FPS nos 1% de quadros mais lentos.
    public double Piores
    {
        get {
            int falta = Math.Max(1, Quadros / 100);
            if (Quadros == 0)
                return 0;
            for (int i = 10000; i >= 0; i--)
                if ((falta -= hist[i]) <= 0)
                    return Math.Min(Fps, 10000.0 / Math.Max(1, i));
            return 0;
        }
    }
}
class Medida
{
    public readonly Contagem
        Jogo = new Contagem(),
        Sistema = new Contagem(); // o que o jogo pediu (DirectX) e o que o Windows recebeu (vale para Vulkan)
    public Contagem Boa
    {
        get {
            return Jogo.Quadros >= 100 ? Jogo : Sistema;
        }
    }
    public bool Serve
    {
        get {
            return Boa.Segundos >= 120;
        }
    }
    public double PorMinuto
    {
        get {
            return Boa.Segundos > 0? Boa.Travadas * 60 / Boa.Segundos : 0;
        }
    }
    public void Parar()
    {
        Jogo.Parar();
        Sistema.Parar();
    }
    // -1 baixa os graficos, 1 sobe, 0 deixa como esta. Se o FPS cai com a placa folgada, a culpa nao e dos
    // graficos.
    public static int Decidir(double fps, double piores, int meta, int usoMedio, int usoAlto, double memoria)
    {
        if (fps < meta * 0.93 || piores < meta * 0.6)
            return usoMedio >= 88 || usoAlto >= 97 ? -1 : 0;
        if (fps >= meta * 1.4 && piores >= meta * 1.1 && memoria < 0.88)
            return 1; // jogo sem limite: a placa vive cheia, mas sobra FPS
        return fps >= meta * 0.97 && piores >= meta * 0.75 && usoAlto < 80 && memoria < 0.88 ? 1 : 0;
    }
}

class Escuta : IDisposable
{
    const string NOME = "TelaJogos_FPS";
    const int FILTRO = unchecked((int)0x80000200);
    static readonly Guid Dxgi = new Guid("CA11C036-0102-4A2D-A6AD-F03CFED5D3C9"),
                         Kernel = new Guid("802EC45A-1E99-4B83-9920-87C98277BA9D");
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate void Aviso(IntPtr r);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    static extern int StartTraceW(out ulong h, string nome, IntPtr p);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
    static extern int ControlTraceW(ulong h, string nome, IntPtr p, uint c);
    [DllImport("advapi32.dll")]
    static extern int EnableTraceEx2(ulong h, ref Guid g, uint c, byte nivel, ulong qualquer, ulong todos,
                                     uint espera, IntPtr p);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern ulong OpenTraceW(IntPtr l);
    [DllImport("advapi32.dll")]
    static extern int ProcessTrace(ulong[] h, uint n, IntPtr a, IntPtr b);
    [DllImport("advapi32.dll")]
    static extern int CloseTrace(ulong h);
    readonly object trava = new object();
    ulong sessao, leitor;
    Aviso aviso;
    IntPtr log, nome;
    Thread fio;
    uint pid;
    Medida alvo;
    public int Avisos; // Avisos = todos os quadros ouvidos, de qualquer programa
    static IntPtr Zerado(int n)
    {
        var p = Marshal.AllocHGlobal(n);
        for (int i = 0; i < n; i++)
            Marshal.WriteByte(p, i, 0);
        return p;
    }
    static IntPtr Propriedades()
    {
        var p = Zerado(1144);
        Marshal.WriteInt32(p, 0, 1144);
        Marshal.WriteInt32(p, 40, 1);
        Marshal.WriteInt32(p, 44, 0x20000);
        Marshal.WriteInt32(p, 48, 64);
        Marshal.WriteInt32(p, 52, 8);
        Marshal.WriteInt32(p, 56, 32);
        Marshal.WriteInt32(p, 64, 0x100);
        Marshal.WriteInt32(p, 68, 1);
        Marshal.WriteInt32(p, 116, 120);
        return p;
    }
    static void Encerrar()
    {
        var p = Propriedades();
        try
        {
            ControlTraceW(0, NOME, p, 1);
        }
        finally
        {
            Marshal.FreeHGlobal(p);
        }
    }
    static int Ouvir(ulong s, Guid g, ulong chave, params short[] ids)
    { // so os avisos de quadro, para nao pesar
        IntPtr par = Zerado(48), des = Zerado(16), fil = Zerado(4 + ids.Length * 2);
        try
        {
            Marshal.WriteByte(fil, 0, 1);
            Marshal.WriteInt16(fil, 2, (short)ids.Length);
            for (int i = 0; i < ids.Length; i++)
                Marshal.WriteInt16(fil, 4 + i * 2, ids[i]);
            Marshal.WriteInt64(des, 0, fil.ToInt64());
            Marshal.WriteInt32(des, 8, 4 + ids.Length * 2);
            Marshal.WriteInt32(des, 12, FILTRO);
            Marshal.WriteInt32(par, 0, 2);
            Marshal.WriteIntPtr(par, 32, des);
            Marshal.WriteInt32(par, 40, 1);
            return EnableTraceEx2(s, ref g, 1, 5, chave, 0, 0, par);
        }
        finally
        {
            Marshal.FreeHGlobal(par);
            Marshal.FreeHGlobal(des);
            Marshal.FreeHGlobal(fil);
        }
    }
    // 0 = ligou; 5 = o Windows negou.
    public int Ligar()
    {
        Encerrar();
        var p = Propriedades();
        int e;
        try
        {
            e = StartTraceW(out sessao, NOME, p);
        }
        finally
        {
            Marshal.FreeHGlobal(p);
        }
        if (e != 0)
        {
            sessao = 0;
            return e;
        } // sobra de uma queda e encerrada antes
        int a = Ouvir(sessao, Dxgi, 0, 42, 55), b = Ouvir(sessao, Kernel, 0x8000000, 184);
        if (a != 0 && b != 0)
        {
            Encerrar();
            sessao = 0;
            return a;
        }
        aviso = Chegou;
        log = Zerado(448);
        nome = Marshal.StringToHGlobalUni(NOME);
        Marshal.WriteIntPtr(log, 8, nome);
        Marshal.WriteInt32(log, 28, 0x10000100);
        Marshal.WriteIntPtr(log, 424, Marshal.GetFunctionPointerForDelegate(aviso));
        leitor = OpenTraceW(log);
        if (leitor == ulong.MaxValue)
        {
            e = Marshal.GetLastWin32Error();
            Encerrar();
            sessao = 0;
            Soltar();
            return e == 0 ? -1 : e;
        }
        fio = new Thread(() => ProcessTrace(new[] { leitor }, 1, IntPtr.Zero,
                                            IntPtr.Zero)) { IsBackground = true, Name = "FPS" };
        fio.Start();
        return 0;
    }
    // Quem esta na frente. Zero: nenhum jogo na frente, nao conta.
    public void Seguir(uint p, Medida m)
    {
        lock (trava)
        {
            if (p == pid && m == alvo)
                return;
            if (alvo != null)
                alvo.Parar();
            if (m != null)
                m.Parar();
            pid = p;
            alvo = m;
        }
    }
    void Chegou(IntPtr r)
    {
        try
        {
            Avisos++;
            uint q = (uint)Marshal.ReadInt32(r, 12);
            if (q != pid || q == 0)
                return;
            long t = Marshal.ReadInt64(r, 16);
            bool k = Marshal.ReadInt16(r, 40) == 184;
            lock (trava)
            {
                if (alvo != null && q == pid)
                    (k ? alvo.Sistema : alvo.Jogo).Por(t);
            }
        }
        catch (Exception)
        {
        } // nada pode escapar para dentro do Windows
    }
    void Soltar()
    {
        if (log != IntPtr.Zero)
            Marshal.FreeHGlobal(log);
        if (nome != IntPtr.Zero)
            Marshal.FreeHGlobal(nome);
        log = nome = IntPtr.Zero;
    }
    public void Dispose()
    {
        if (sessao == 0)
            return;
        Seguir(0, null);
        Encerrar();
        CloseTrace(leitor);
        sessao = 0;
        if (fio == null || fio.Join(3000))
            Soltar();
    } // se o Windows ainda estiver lendo, nao solta a memoria
}

// Permissao para medir. So muda quando a pessoa clica e confirma na pergunta do Windows.
static class Permissao
{
    [StructLayout(LayoutKind.Sequential)]
    struct Membro
    {
        public IntPtr Sid;
    }
    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    static extern int NetLocalGroupAddMembers(string s, string g, int nivel, ref Membro m, int n);
    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    static extern int NetLocalGroupDelMembers(string s, string g, int nivel, ref Membro m, int n);
    static readonly SecurityIdentifier Grupo = new SecurityIdentifier("S-1-5-32-559");
    static string Arq(string dir)
    {
        return Path.Combine(dir, "fps_permissao.txt");
    }
    public static bool Vale
    {
        get {
            using (var i = WindowsIdentity.GetCurrent())
            {
                var p = new WindowsPrincipal(i);
                return p.IsInRole(Grupo) || p.IsInRole(WindowsBuiltInRole.Administrator);
            }
        }
    }
    public static string Estado(string dir)
    {
        try
        {
            return File.Exists(Arq(dir)) ? File.ReadAllText(Arq(dir)).Trim() : "";
        }
        catch (IOException)
        {
            return "";
        }
    }
    public static bool Pedir(string dir, bool ligar)
    {
        string sid;
        using (var i = WindowsIdentity.GetCurrent()) sid = i.User.Value;
        try
        {
            using (var p = Process.Start(new ProcessStartInfo(
                       Application.ExecutablePath, (ligar ? "--ligar-fps " : "--desligar-fps ") +
                                                       sid) { UseShellExecute = true, Verb = "runas" }))
            {
                p.WaitForExit(30000);
                return p.HasExited && p.ExitCode == 0;
            }
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        } // a pessoa disse nao
    }
    // Roda ja com a permissao da pessoa: entra ou sai do grupo e faz um teste curto.
    public static int Aplicar(string dir, string sid, bool ligar)
    {
        if (!Regex.IsMatch(sid, @"^S-1-(5-21|12-1)-[\d-]+$"))
            return 2;
        var s = new SecurityIdentifier(sid);
        var b = new byte[s.BinaryLength];
        s.GetBinaryForm(b, 0);
        var g = ((NTAccount)Grupo.Translate(typeof(NTAccount))).Value.Split('\\').Last();
        var h = GCHandle.Alloc(b, GCHandleType.Pinned);
        int e;
        try
        {
            var m = new Membro { Sid = h.AddrOfPinnedObject() };
            e = ligar ? NetLocalGroupAddMembers(null, g, 0, ref m, 1)
                      : NetLocalGroupDelMembers(null, g, 0, ref m, 1);
        }
        finally
        {
            h.Free();
        }
        if (e != 0 && e != 1378 && e != 1377)
            return 3;
        if (!ligar)
        {
            File.Delete(Arq(dir));
            return 0;
        } // ja estava, ou ja nao estava
        int ouviu = 0, erro;
        using (var x = new Escuta())
        {
            erro = x.Ligar();
            if (erro == 0)
                Thread.Sleep(3000);
            ouviu = x.Avisos;
        }
        File.WriteAllText(Arq(dir), "ligada; teste: erro " + erro + ", " + ouviu + " quadros");
        return 0;
    }
}

class Registro
{
    public DateTime Quando;
    public string Nome, Titulo, Tela;
    public int Min, Fps, Piores, Uso;
    public double Travadas;
}
static class Historico
{
    static readonly CultureInfo I = CultureInfo.InvariantCulture;
    static string Arq(string dir)
    {
        return Path.Combine(dir, "fps.txt");
    }
    public static void Guardar(string dir, Registro r)
    {
        File.AppendAllText(Arq(dir),
                           string.Join("\t", new[] { r.Quando.ToString("yyyy-MM-dd HH:mm", I), r.Nome,
                                                     r.Titulo.Replace("\t", " "), r.Tela, r.Min.ToString(I),
                                                     r.Fps.ToString(I), r.Piores.ToString(I),
                                                     r.Travadas.ToString("0.0", I), r.Uso.ToString(I) }) +
                               "\r\n",
                           Encoding.UTF8);
    }
    public static List<Registro> Ler(string dir)
    {
        var l = new List<Registro>();
        try
        {
            if (File.Exists(Arq(dir)))
                foreach (var p in File.ReadAllLines(Arq(dir), Encoding.UTF8)
                             .Select(x => x.Split('\t'))
                             .Where(x => x.Length == 9))
                {
                    DateTime q;
                    int m, f, w, u;
                    double t;
                    if (DateTime.TryParseExact(p[0], "yyyy-MM-dd HH:mm", I, DateTimeStyles.None, out q) &&
                        int.TryParse(p[4], out m) && int.TryParse(p[5], out f) && int.TryParse(p[6], out w) &&
                        double.TryParse(p[7], NumberStyles.Float, I, out t) && int.TryParse(p[8], out u))
                        l.Add(new Registro { Quando = q, Nome = p[1], Titulo = p[2], Tela = p[3], Min = m,
                                             Fps = f, Piores = w, Travadas = t, Uso = u });
                }
        }
        catch (IOException)
        {
        }
        return l;
    }
    public static string[] Testar(string pasta)
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
        Func<int, Func<int, double>, Contagem> faz = (n, ms) =>
        {
            var c = new Contagem();
            double t = 1e7;
            for (int i = 0; i < n; i++)
            {
                c.Por((long)t);
                t += ms(i) * 10000;
            }
            return c;
        };
        var a = faz(6001, i => 1000 / 60.0);
        ok("fps: 60 firme",
           Math.Abs(a.Fps - 60) < 0.2 && a.Piores > 59 && a.Travadas == 0 && Math.Abs(a.Segundos - 100) < 1);
        var b1 = faz(6001, i => i % 600 == 300 ? 90 : 1000 / 60.0);
        ok("fps: conta as travadas", b1.Travadas == 10 && b1.Fps > 57 && b1.Fps < 60);
        var c1 = faz(6001, i => i % 50 == 0 ? 40 : 1000 / 60.0);
        ok("fps: 1% piores", Math.Abs(c1.Piores - 25) < 0.5);
        var d = faz(2001, i => i == 1000 ? 8000 : 10);
        ok("fps: tela de carregar nao conta", d.Travadas == 0 && Math.Abs(d.Fps - 100) < 0.5);
        ok("fps: 30 firme nao e travada", faz(3000, i => 1000 / 30.0).Travadas == 0);
        var m = new Medida();
        for (int i = 0; i < 50; i++)
            m.Jogo.Por(1 + i * 100000L);
        for (int i = 0; i < 15000; i++)
            m.Sistema.Por(1 + i * 100000L);
        ok("fps: jogo Vulkan usa a outra fonte", m.Boa == m.Sistema && m.Serve);
        ok("fps: vazio nao quebra",
           new Medida().Boa.Fps == 0 && new Contagem().Piores == 0 && !new Medida().Serve);
        ok("graficos: baixa so se a placa for a culpada",
           Medida.Decidir(48, 40, 60, 96, 99, 0.8) == -1 && Medida.Decidir(48, 40, 60, 55, 70, 0.8) == 0);
        ok("graficos: 60 firme com a placa cheia fica como esta",
           Medida.Decidir(60, 55, 60, 93, 96, 0.8) == 0);
        ok("graficos: sem limite de FPS, sobe se passar muito da meta",
           Medida.Decidir(95, 75, 60, 98, 99, 0.7) == 1 && Medida.Decidir(70, 60, 60, 98, 99, 0.7) == 0);
        ok("graficos: sobe com folga e sem travar", Medida.Decidir(60, 57, 60, 55, 70, 0.7) == 1 &&
                                                        Medida.Decidir(60, 40, 60, 55, 70, 0.7) == 0 &&
                                                        Medida.Decidir(60, 57, 60, 55, 70, 0.95) == 0);
        var x = Path.Combine(pasta, "hist");
        Directory.CreateDirectory(x);
        File.WriteAllText(Arq(x), "lixo\r\n1\t2\t3\t4\t5\t6\t7\t8\t9\r\n");
        Guardar(x, new Registro { Quando = new DateTime(2026, 1, 2, 3, 4, 0), Nome = "A", Titulo = "Jogo A",
                                  Tela = "T", Min = 9, Fps = 60, Piores = 51, Travadas = 1.5, Uso = 70 });
        var l = Ler(x);
        ok("fps: historico vai e volta",
           l.Count == 1 && l[0].Fps == 60 && l[0].Travadas == 1.5 && l[0].Quando.Minute == 4);
        using (var e = new Escuta())
            o.Add("escuta neste PC: codigo " + e.Ligar() + " | permissao " + Permissao.Vale);
        return o.ToArray();
    }
}

class JanelaPartidas : Form
{
    readonly string dir;
    readonly Action<string> log;
    readonly Panel lista;
    readonly Label estado;
    readonly Button b;
    public JanelaPartidas(string d, Action<string> l)
    {
        dir = d;
        log = l;
        Text = Idioma.T("FPS e partidas");
        BackColor = Janela.Fundo;
        ForeColor = Color.FromArgb(255, 243, 226);
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowIcon = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(720, 600);
        Controls.Add(new Label { Text = "FPS e partidas", Bounds = new Rectangle(22, 16, 600, 38),
                                 Font = new Font("Segoe UI Semibold", 18) });
        var c = new Cartao { Bounds = new Rectangle(24, 62, 672, 76), BackColor = Janela.Linha };
        c.Controls.Add(Forma.Texto("Medir o FPS dos jogos", new Rectangle(18, 11, 440, 24),
                                   new Font("Segoe UI Semibold", 11), Color.FromArgb(255, 243, 226)));
        estado = Forma.Texto("", new Rectangle(18, 38, 480, 22), new Font("Segoe UI", 9.5f), Janela.Claro);
        c.Controls.Add(estado);
        b = Janela.Botao("", new Rectangle(530, 18, 124, 40), Janela.Acento);
        b.Click += (s, e) => Mudar();
        c.Controls.Add(b);
        Controls.Add(c);
        lista = new Panel { Bounds = new Rectangle(24, 154, 690, 434), AutoScroll = true };
        Controls.Add(lista);
        Encher();
    }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Janela.BarraEscura(Handle);
        Janela.RolagemEscura(lista);
    }
    void Mudar()
    {
        bool ligar = Permissao.Estado(dir) == "";
        if (ligar &&
            MessageBox.Show(this,
                            "O Windows só deixa medir o FPS com uma permissão.\n\nVou colocar o seu " +
                            "usuário no grupo \"Usuários de log de desempenho\". Ele permite ler medições " +
                            "do Windows, como o FPS. O Windows vai pedir a sua confirmação, e dá para " +
                            "desfazer aqui.\n\nDepois, reinicie o PC uma vez.",
                            "TelaJogos", MessageBoxButtons.OKCancel) != DialogResult.OK)
            return;
        if (Permissao.Pedir(dir, ligar))
            log("Medicao de FPS: " + (ligar ? Permissao.Estado(dir) : "desligada"));
        else
            log("Medicao de FPS: a permissao nao foi mudada");
        Encher();
    }
    public void Encher()
    {
        bool pediu = Permissao.Estado(dir) != "";
        estado.Text = !pediu ? "Desligado. Sem isso, o app escolhe os gráficos só pelo uso da placa."
                      : Permissao.Vale ? "Ligado. Só escuta o Windows, sem tocar no jogo."
                                       : "Quase lá: reinicie o PC para começar a medir.";
        b.Text = pediu ? "Desligar" : "Ligar";
        b.BackColor = pediu ? Janela.Cinza : Janela.Acento;
        lista.SuspendLayout();
        foreach (Control c in lista.Controls.Cast<Control>().ToArray())
            c.Dispose();
        lista.Controls.Clear();
        int y = 0;
        var peq = new Font("Segoe UI", 9);
        var semi = new Font("Segoe UI Semibold", 11.5f);
        Action<string> titulo = t =>
        {
            lista.Controls.Add(
                Forma.Texto(t, new Rectangle(0, y, 660, 26), semi, Color.FromArgb(255, 243, 226)));
            y += 32;
        };
        var h = Historico.Ler(dir)
                    .GroupBy(x => x.Nome + "|" + x.Tela)
                    .OrderByDescending(x => x.Last().Quando)
                    .ToList();
        titulo("Primeira medição e agora");
        if (h.Count == 0)
        {
            lista.Controls.Add(
                Forma.Texto("Nada medido ainda. Aparece aqui depois de uma partida de alguns minutos.",
                            new Rectangle(0, y, 660, 24), Font, Janela.Claro));
            y += 36;
        }
        foreach (var g in h)
        {
            var p = g.First();
            var u = g.Last();
            bool dois = p != u;
            var c = new Cartao { Bounds = new Rectangle(0, y, 664, 78), BackColor = Janela.Linha };
            y += 86;
            c.Controls.Add(
                Forma.Texto(u.Titulo, new Rectangle(18, 14, 250, 24), semi, Color.FromArgb(255, 243, 226)));
            c.Controls.Add(Forma.Texto(Tela.NomeDe(u.Tela) + "  ·  " + u.Quando.ToString("dd/MM HH:mm"),
                                       new Rectangle(18, 40, 250, 20), peq, Janela.Claro));
            Action<int, string, string, string, bool> col = (x, n, de, para, pior) =>
            {
                c.Controls.Add(Forma.Texto(n, new Rectangle(x, 14, 126, 18), peq, Janela.Claro));
                c.Controls.Add(
                    Forma.Texto(dois && de != para ? de + "  →  " + para : para,
                                new Rectangle(x - 1, 34, 128, 28), new Font("Segoe UI Semibold", 13),
                                pior ? Color.FromArgb(255, 178, 84) : Color.FromArgb(255, 243, 226)));
            };
            col(280, "FPS médio", p.Fps + "", u.Fps + "", dois && u.Fps < p.Fps * 0.95);
            col(410, "Nos 1% piores", p.Piores + "", u.Piores + "", dois && u.Piores < p.Piores * 0.9);
            col(540, "Travadas por min", p.Travadas.ToString("0.#"), u.Travadas.ToString("0.#"),
                dois && u.Travadas > p.Travadas + 1);
            lista.Controls.Add(c);
        }
        var fe = new Provas(dir).Feitos(4);
        if (fe.Length > 0)
        {
            y += 6;
            titulo("O que o app ajustou");
            foreach (var x in fe)
            {
                lista.Controls.Add(new Label { Text = x, Bounds = new Rectangle(0, y, 660, 38),
                                               Font = new Font("Segoe UI", 9.25f), ForeColor = Janela.Claro,
                                               UseMnemonic = false });
                y += 42;
            }
        }
        y += 6;
        titulo("Últimas partidas");
        string[] l = new string[0];
        try
        {
            var f = Path.Combine(dir, "partidas.txt");
            if (File.Exists(f))
                l = File.ReadAllLines(f, Encoding.UTF8)
                        .Where(x => x.Trim() != "")
                        .Reverse()
                        .Take(8)
                        .ToArray();
        }
        catch (IOException)
        {
        }
        if (l.Length == 0)
            l = new[] { "Nenhuma ainda." };
        foreach (var x in l)
        {
            lista.Controls.Add(new Label { Text = x, Bounds = new Rectangle(0, y, 660, 38),
                                           Font = new Font("Segoe UI", 9.25f), ForeColor = Janela.Claro,
                                           UseMnemonic = false });
            y += 42;
        }
        lista.ResumeLayout();
    }
}
