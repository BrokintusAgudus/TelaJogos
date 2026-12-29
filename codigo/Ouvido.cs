// Le o controle direto do aparelho, so escutando: nada e escrito nele.
// O caminho antigo do Windows (winmm, que por dentro usa o DirectInput) corrompe a memoria do programa quando
// um controle entra ou sai. Aqui ele nao e mais usado.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;

class Ouvido
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFileW(string n, uint a, int s, IntPtr p, int c, uint f, IntPtr t);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool ReadFile(SafeFileHandle h, IntPtr b, int n, IntPtr lidos, IntPtr ov);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GetOverlappedResult(SafeFileHandle h, IntPtr ov, out int n, bool espera);
    [DllImport("kernel32.dll")]
    static extern bool CancelIoEx(SafeFileHandle h, IntPtr ov);
    [DllImport("kernel32.dll")]
    static extern IntPtr CreateEventW(IntPtr a, bool manual, bool ja, IntPtr n);
    [DllImport("kernel32.dll")]
    static extern int WaitForSingleObject(IntPtr h, int ms);
    [DllImport("kernel32.dll")]
    static extern bool CloseHandle(IntPtr h);
    [DllImport("hid.dll")]
    static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr d);
    [DllImport("hid.dll")]
    static extern bool HidD_FreePreparsedData(IntPtr d);
    [DllImport("hid.dll")]
    static extern bool HidD_SetNumInputBuffers(SafeFileHandle h, int n);
    [DllImport("hid.dll")]
    static extern int HidP_GetCaps(IntPtr d, byte[] c);
    [DllImport("hid.dll")]
    static extern int HidP_GetValueCaps(int tipo, byte[] v, ref ushort n, IntPtr d);
    [DllImport("hid.dll")]
    static extern int HidP_GetUsageValue(int tipo, ushort pag, ushort col, ushort uso, out uint v, IntPtr d,
                                         byte[] b, int n);
    [DllImport("hid.dll")]
    static extern int HidP_GetUsages(int tipo, ushort pag, ushort col, ushort[] l, ref uint n, IntPtr d,
                                     byte[] b, int t);
    const int CERTO = 0x110000, PENDENTE = 0x103;

    // Botoes, setas (em centesimos de grau; 65535 = soltas), eixos de 0 a 65535 e conector P2 do headset.
    public struct Estado
    {
        public int Bot, Pov, X, Y, Z, R, U, V;
        public bool Fone;
    }
    public static Estado Parado
    {
        get {
            return new Estado { Pov = 65535, X = 32768, Y = 32768, Z = 32768,
                                R = 32768,   U = 32768, V = 32768 };
        }
    }
    class Faixa
    {
        public ushort Uso;
        public int Min, Max;
    }

    public readonly string Nome;
    public readonly bool Sony;
    readonly string pid;
    readonly bool bt;
    readonly object vez = new object();
    SafeFileHandle h;
    IntPtr mem, ov, ev, dados;
    int tam;
    bool lendo, morto;
    byte[] b;
    Estado agora = Parado;
    List<Faixa> eixos = new List<Faixa>();
    Ouvido(string n)
    {
        Nome = n;
        var m = Regex.Match(n, @"vid(?:&0002|_)054c.*?pid(?:&|_)([0-9a-f]{4})", RegexOptions.IgnoreCase);
        pid = m.Success ? m.Groups[1].Value.ToUpperInvariant() : "";
        Sony = m.Success;
        bt = DesligaControle.PorBluetooth(n);
    }

    // Abre so o que e controle de jogo. O de Xbox fica de fora: ele tem o caminho dele.
    public static Ouvido Abrir(string nome)
    {
        if (Regex.IsMatch(nome, @"[&#]ig_", RegexOptions.IgnoreCase))
            return null;
        int tam;
        using (var q = CreateFileW(nome, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
        {
            IntPtr d;
            if (q.IsInvalid || !HidD_GetPreparsedData(q, out d))
                return null;
            var c = new byte[64];
            int ok;
            try
            {
                ok = HidP_GetCaps(d, c);
            }
            finally
            {
                HidD_FreePreparsedData(d);
            }
            int uso = BitConverter.ToUInt16(c, 0);
            if (ok != CERTO || BitConverter.ToUInt16(c, 2) != 1 || uso != 4 && uso != 5)
                return null;
            tam = BitConverter.ToUInt16(c, 4);
        }
        if (tam < 2)
            return null;
        var e = new Ouvido(nome) { tam = tam };
        return e.Ligar() ? e : null;
    }
    bool Ligar()
    {
        h = CreateFileW(Nome, 0x80000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero);
        if (h.IsInvalid)
        {
            h.Dispose();
            morto = true;
            return false;
        }
        HidD_SetNumInputBuffers(h, 2); // guarda so as duas leituras mais novas
        b = new byte[tam];
        mem = Marshal.AllocHGlobal(tam);
        ov = Marshal.AllocHGlobal(32);
        ev = CreateEventW(IntPtr.Zero, true, false, IntPtr.Zero);
        if (!HidD_GetPreparsedData(h, out dados))
            dados = IntPtr.Zero;
        else if (!Conhecido)
            Eixos();
        Estado e;
        if (!Ler(out e))
            return false;
        if (lendo)
        {
            WaitForSingleObject(ev, 60);
            return Ler(out e);
        }
        return true; // a primeira leitura chega em poucos milesimos
    }
    bool Conhecido
    {
        get {
            return pid == "0CE6" || pid == "0DF2" || pid == "05C4" || pid == "09CC" || pid == "0BA0";
        }
    }
    void Eixos()
    {
        var c = new byte[64];
        if (HidP_GetCaps(dados, c) != CERTO)
            return;
        ushort n = BitConverter.ToUInt16(c, 48);
        if (n == 0)
            return;
        var v = new byte[n * 72];
        if (HidP_GetValueCaps(0, v, ref n, dados) != CERTO)
            return;
        for (int i = 0; i < n; i++)
        {
            int o = i * 72;
            if (BitConverter.ToUInt16(v, o) != 1)
                continue;
            int de = BitConverter.ToUInt16(v, o + 56),
                ate = v[o + 12] != 0 ? BitConverter.ToUInt16(v, o + 58) : de,
                bits = BitConverter.ToUInt16(v, o + 18), min = BitConverter.ToInt32(v, o + 40),
                max = BitConverter.ToInt32(v, o + 44);
            if (max <= min)
            {
                min = 0;
                max = bits >= 31 ? int.MaxValue : (1 << bits) - 1;
            }
            for (int u = de; u <= ate && u <= 0x39; u++)
                if (u >= 0x30)
                    eixos.Add(new Faixa { Uso = (ushort)u, Min = min, Max = max });
        }
    }

    // Pega a leitura mais nova sem esperar. Falso = o controle saiu.
    public bool Ler(out Estado e)
    {
        lock (vez)
        {
            for (int k = 0; k < 4 && !morto; k++)
            {
                if (!lendo)
                {
                    for (int i = 0; i < 24; i += 8)
                        Marshal.WriteInt64(ov, i, 0);
                    Marshal.WriteIntPtr(ov, 24, ev);
                    if (!ReadFile(h, mem, tam, IntPtr.Zero, ov) && Marshal.GetLastWin32Error() != 997)
                    {
                        Fim();
                        break;
                    }
                    lendo = true;
                }
                if (Marshal.ReadInt32(ov) == PENDENTE)
                    break;
                int n;
                lendo = false;
                if (!GetOverlappedResult(h, ov, out n, false))
                {
                    Fim();
                    break;
                }
                if (n > 1)
                {
                    Marshal.Copy(mem, b, 0, tam);
                    Estado x;
                    if (Entender(n, out x))
                    {
                        agora = x;
                        ouviu = DateTime.UtcNow;
                    }
                }
            }
            e = agora;
            return !morto;
        }
    }
    bool Entender(int n, out Estado e)
    {
        return Conhecido ? DaSony(pid, bt, b, n, out e) : Geral(n, out e);
    }

    static int Seta(int v)
    {
        return v >= 0 && v < 8 ? v * 4500 : 65535;
    }
    // DualSense e DualShock 4: por cabo, por adaptador e por Bluetooth. A ordem dos botoes e a mesma que o
    // Windows usa.
    public static bool DaSony(string pid, bool bt, byte[] b, int n, out Estado e)
    {
        e = Parado;
        bool ds5 = pid == "0CE6" || pid == "0DF2";
        int s, q;
        if (b[0] == 1 && ds5 && !bt)
        {
            s = 1;
            q = 8;
        }
        else if (b[0] == 1)
        {
            s = 1;
            q = 5;
        }
        else if (b[0] == 0x31 && ds5)
        {
            s = 2;
            q = 9;
        }
        else if (b[0] == 0x11 && !ds5)
        {
            s = 3;
            q = 7;
        }
        else
            return false;
        if (n < q + 5 || b.Length < q + 5)
            return false;
        e.X = b[s] * 257;
        e.Y = b[s + 1] * 257;
        e.Z = b[s + 2] * 257;
        e.R = b[s + 3] * 257;
        int g = ds5 && q >= 8 ? s + 4 : q + 3;
        e.U = b[g] * 257;
        e.V = b[g + 1] * 257;
        e.Pov = Seta(b[q] & 15);
        e.Bot = b[q] >> 4 | b[q + 1] << 4 | (b[q + 2] & 3) << 12;
        int st = ds5 ? (b[0] == 1 && !bt ? 54
                        : b[0] == 0x31   ? 55
                                         : -1)
                     : (b[0] == 1      ? 30
                        : b[0] == 0x11 ? 32
                                       : -1);
        if (st > 0 && n > st && b.Length > st && b[st] != 0xFF && (!ds5 || (b[st - 1] >> 4) <= 8))
            e.Fone = (b[st] & (ds5 ? 3 : 0x60)) != 0;
        return true;
    }
    public static int Escala(long v, int min, int max)
    {
        return (int)Math.Max(0, Math.Min(65535, (v - min) * 65535 / Math.Max(1, (long)max - min)));
    }
    bool Geral(int n, out Estado e)
    {
        e = agora;
        if (dados == IntPtr.Zero)
            return false;
        var l = new ushort[128];
        uint q = 128;
        bool leu = false;
        if (HidP_GetUsages(0, 9, 0, l, ref q, dados, b, n) == CERTO)
        {
            leu = true;
            e.Bot = 0;
            for (int i = 0; i < q; i++)
                if (l[i] >= 1 && l[i] <= 31)
                    e.Bot |= 1 << l[i] - 1;
        }
        foreach (var f in eixos)
        {
            uint bruto;
            if (HidP_GetUsageValue(0, 1, 0, f.Uso, out bruto, dados, b, n) != CERTO)
                continue;
            leu = true;
            long v = f.Min < 0 ? (long)(int)bruto : bruto;
            if (f.Min < 0 && f.Max <= 127)
                v = (sbyte)bruto;
            else if (f.Min < 0 && f.Max <= 32767)
                v = (short)bruto;
            if (f.Uso == 0x39)
            {
                int voltas = f.Max - f.Min + 1;
                e.Pov = v < f.Min || v > f.Max || voltas < 4 ? 65535 : (int)((v - f.Min) * 36000 / voltas);
                continue;
            }
            int a = Escala(v, f.Min, f.Max);
            if (f.Uso == 0x30)
                e.X = a;
            else if (f.Uso == 0x31)
                e.Y = a;
            else if (f.Uso == 0x32)
                e.Z = a;
            else if (f.Uso == 0x33)
                e.U = a;
            else if (f.Uso == 0x34)
                e.V = a;
            else if (f.Uso == 0x35)
                e.R = a;
        }
        return leu;
    }

    void Fim()
    {
        if (morto)
            return;
        morto = true;
        if (lendo)
        {
            int n;
            CancelIoEx(h, ov);
            GetOverlappedResult(h, ov, out n, true);
            lendo = false;
        } // a memoria so e solta depois que o Windows larga dela
        h.Dispose();
        if (dados != IntPtr.Zero)
            HidD_FreePreparsedData(dados);
        if (ev != IntPtr.Zero)
            CloseHandle(ev);
        Marshal.FreeHGlobal(mem);
        Marshal.FreeHGlobal(ov);
        dados = ev = mem = ov = IntPtr.Zero;
        agora = Parado;
    }
    DateTime ouviu;
    public bool Morto
    {
        get {
            return morto;
        }
    }
    // Pelo cabo ou por adaptador o controle fala sem parar: calado, ele desligou e so o adaptador ficou. Por
    // Bluetooth ele pode se calar parado na mesa.
    public bool Vivo
    {
        get {
            return !morto && (bt || (DateTime.UtcNow - ouviu).TotalSeconds < 1.5);
        }
    }
    public void Fechar()
    {
        lock (vez) Fim();
    }

    public static IEnumerable<string> Testar()
    {
        Func<string, bool, string> r = (n, x) => (x ? "PASSOU  " : "FALHOU  ") + n;
        Estado e;
        var b = new byte[78];
        b[0] = 1;
        b[1] = 255;
        b[2] = 128;
        b[3] = 0;
        b[4] = 128;
        b[8] = 0x20 | 2;
        b[9] = 0x20;
        b[10] = 1;
        bool usb = DaSony("0CE6", false, b, 64, out e) && e.Bot == (2 | 512 | 4096) && e.Pov == 9000 &&
                   e.X == 65535 && e.Z == 0;
        b = new byte[78];
        b[0] = 0x31;
        b[9] = 0x18;
        b[11] = 2;
        b[55] = 3;
        bool ar = DaSony("0CE6", true, b, 78, out e) && e.Bot == (1 | 8192) && e.Pov == 65535 && e.Fone;
        b = new byte[78];
        b[0] = 1;
        b[5] = 0x40;
        b[6] = 1;
        bool simples = DaSony("0CE6", true, b, 78, out e) && e.Bot == (4 | 16) && e.Pov == 0 && !e.Fone;
        b[30] = 0x20;
        bool ds4 = DaSony("09CC", false, b, 64, out e) && e.Bot == (4 | 16) && e.Fone;
        var bu = new byte[64];
        bu[0] = 1;
        bu[54] = 1;
        Estado eu;
        bool foneUsb = DaSony("0CE6", false, bu, 64, out eu) && eu.Fone;
        bu[54] = 0;
        foneUsb &= DaSony("0CE6", false, bu, 64, out eu) && !eu.Fone;
        yield return r("escuta: DualSense e DualShock 4 no cabo e no Bluetooth",
                       usb && ar && simples && ds4 && foneUsb &&
                           !DaSony("0CE6", false, new byte[78], 64, out e) &&
                           !DaSony("0CE6", false, b, 5, out e));
        yield return r("escuta: eixos de qualquer controle na mesma medida",
                       Escala(0, 0, 255) == 0 && Escala(255, 0, 255) == 65535 &&
                           Escala(-32768, -32768, 32767) == 0 && Escala(99, 0, 10) == 65535);
    }
}
