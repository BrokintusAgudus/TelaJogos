// Bateria do controle. So le o que o controle ja manda sozinho; nada e gravado nele nem no adaptador.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32.SafeHandles;

class Carga
{
    public int Nivel = -1;
    public bool Carregando; // Nivel de 0 a 100; -1 = nao sei
    public bool Baixa
    {
        get {
            return Nivel >= 0 && Nivel <= 15 && !Carregando;
        }
    }
    public string Texto
    {
        get {
            return Nivel < 0 ? "" : Carregando ? Nivel + "%, carregando" : Nivel + "%";
        }
    }
}

static class Bateria
{
    [StructLayout(LayoutKind.Sequential)]
    struct IFACE
    {
        public int tam;
        public Guid g;
        public int flags;
        public IntPtr r;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct XBAT
    {
        public byte tipo, nivel;
    }
    [DllImport("hid.dll")]
    static extern void HidD_GetHidGuid(out Guid g);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SetupDiGetClassDevsW(ref Guid g, IntPtr e, IntPtr h, uint f);
    [DllImport("setupapi.dll")]
    static extern bool SetupDiEnumDeviceInterfaces(IntPtr s, IntPtr d, ref Guid g, int i, ref IFACE f);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
    static extern bool SetupDiGetDeviceInterfaceDetailW(IntPtr s, ref IFACE f, IntPtr b, int n, out int quer,
                                                        IntPtr d);
    [DllImport("setupapi.dll")]
    static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFileW(string n, uint a, int s, IntPtr p, int c, uint f, IntPtr t);
    [DllImport("xinput1_4.dll")]
    static extern int XInputGetBatteryInformation(int i, byte tipo, out XBAT b);

    public static IEnumerable<string> Caminhos()
    {
        Guid g;
        HidD_GetHidGuid(out g);
        var s = SetupDiGetClassDevsW(ref g, IntPtr.Zero, IntPtr.Zero, 0x12);
        if (s == new IntPtr(-1))
            yield break;
        try
        {
            var f = new IFACE { tam = Marshal.SizeOf(typeof(IFACE)) };
            for (int i = 0; SetupDiEnumDeviceInterfaces(s, IntPtr.Zero, ref g, i, ref f); i++)
            {
                int n;
                SetupDiGetDeviceInterfaceDetailW(s, ref f, IntPtr.Zero, 0, out n, IntPtr.Zero);
                if (n <= 0)
                    continue;
                var b = Marshal.AllocHGlobal(n);
                string c = null;
                try
                {
                    Marshal.WriteInt32(b, IntPtr.Size == 8 ? 8 : 6);
                    if (SetupDiGetDeviceInterfaceDetailW(s, ref f, b, n, out n, IntPtr.Zero))
                        c = Marshal.PtrToStringUni(b + 4);
                }
                finally
                {
                    Marshal.FreeHGlobal(b);
                }
                if (c != null)
                    yield return c;
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(s);
        }
    }
    // Uma leitura curta: espera no maximo 400 ms pelo proximo aviso do controle.
    static byte[] Ouvir(string c)
    {
        using (var h = CreateFileW(c, 0x80000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero))
        {
            if (h.IsInvalid)
                return null;
            var b = new byte[547];
            try
            {
                using (var f = new FileStream(h, FileAccess.Read, 1, true))
                {
                    var a = f.BeginRead(b, 0, b.Length, null, null);
                    if (!a.AsyncWaitHandle.WaitOne(400))
                    {
                        f.Close();
                        try
                        {
                            f.EndRead(a);
                        }
                        catch (Exception)
                        {
                        }
                        return null;
                    }
                    int n = f.EndRead(a);
                    return b.Take(n).ToArray();
                }
            }
            catch (IOException)
            {
                return null;
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
        }
    }
    // pid: 0CE6 e 0DF2 = DualSense; 05C4 e 09CC = DualShock 4.
    public static Carga Entender(string pid, byte[] b)
    {
        var r = new Carga();
        if (b == null || b.Length < 32)
            return r;
        bool ds5 = pid == "0CE6" || pid == "0DF2";
        int onde = ds5 ? (b[0] == 1 ? 53 : b[0] == 0x31 ? 54 : -1) : b[0] == 1 ? 30 : b[0] == 0x11 ? 32 : -1;
        if (onde < 0 || onde >= b.Length)
            return r;
        int v = b[onde] & 15, e = b[onde] >> 4;
        if (ds5)
        {
            if (e > 2)
                return r;
            r.Carregando = e == 1;
            r.Nivel = e == 2 ? 100 : Math.Min(100, v * 10 + 5);
        }
        else
        {
            bool cabo = (e & 1) != 0;
            r.Carregando = cabo && v < 11;
            r.Nivel = v >= 10 ? 100 : v * 10 + 5;
        }
        return r;
    }
    static Carga Sony()
    {
        foreach (var c in Caminhos())
        {
            var m = Regex.Match(c, @"vid(?:&0002|_)054c.*?pid(?:&|_)(0ce6|0df2|05c4|09cc)(.*)",
                                RegexOptions.IgnoreCase);
            if (!m.Success || Regex.IsMatch(m.Groups[2].Value, "&col0[2-9]|mi_05", RegexOptions.IgnoreCase))
                continue;
            var r = Entender(m.Groups[1].Value.ToUpper(), Ouvir(c));
            if (r.Nivel >= 0)
                return r;
        }
        return new Carga();
    }
    public static Carga DoXbox(int tipo, int nivel)
    {
        return new Carga { Nivel = tipo != 2 && tipo != 3
                                       ? -1
                                       : new[] { 5, 25, 60, 100 }[Math.Max(0, Math.Min(3, nivel))] };
    } // o Xbox so diz vazia, baixa, media ou cheia
    static Carga Xbox(int i)
    {
        XBAT b;
        try
        {
            return XInputGetBatteryInformation(i, 0, out b) == 0 ? DoXbox(b.tipo, b.nivel) : new Carga();
        }
        catch (DllNotFoundException)
        {
            return new Carga();
        }
        catch (EntryPointNotFoundException)
        {
            return new Carga();
        }
    }

    public static volatile Carga Agora = new Carga();
    static DateTime vez;
    static int lendo;
    public static void Esquecer()
    {
        Agora = new Carga();
        vez = DateTime.MinValue;
    } // controle novo: a carga do outro nao serve
    // Chamado a toda hora pelas telas; so le de verdade uma vez por minuto, fora da tela.
    public static void Atualizar(Controle c)
    {
        if (!c.Ligado)
        {
            Agora = new Carga();
            vez = DateTime.MinValue;
            return;
        }
        if (DateTime.Now < vez || Interlocked.Exchange(ref lendo, 1) == 1)
            return;
        vez = DateTime.Now.AddMinutes(1);
        bool sony = c.Sony;
        int id = c.Numero;
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                try
                {
                    Agora = sony ? Sony() : Xbox(id);
                }
                catch (Exception)
                {
                    Agora = new Carga();
                }
                finally
                {
                    if (Agora.Nivel < 0)
                        vez = DateTime.Now.AddSeconds(5);
                    lendo = 0;
                }
            });
    }
    // Desenho da pilha, no tamanho da letra. Cheia conforme a carga.
    public static System.Windows.FrameworkElement Desenho(out System.Windows.Shapes.Rectangle carga)
    {
        var c = new System.Windows.Controls.Canvas { Width = 34, Height = 17 };
        var br = System.Windows.Media.Brushes.White;
        c.Children.Add(new System.Windows.Shapes.Rectangle { Width = 29, Height = 17, RadiusX = 4.5,
                                                             RadiusY = 4.5, Stroke = br,
                                                             StrokeThickness = 1.8, Opacity = 0.75 });
        var p = new System.Windows.Shapes.Rectangle { Width = 2.5,   Height = 7, RadiusX = 1.2,
                                                      RadiusY = 1.2, Fill = br,  Opacity = 0.75 };
        System.Windows.Controls.Canvas.SetLeft(p, 30.5);
        System.Windows.Controls.Canvas.SetTop(p, 5);
        c.Children.Add(p);
        carga = new System.Windows.Shapes.Rectangle { Width = 0, Height = 10, RadiusX = 2, RadiusY = 2,
                                                      Fill = br };
        System.Windows.Controls.Canvas.SetLeft(carga, 3.5);
        System.Windows.Controls.Canvas.SetTop(carga, 3.5);
        c.Children.Add(carga);
        return c;
    }
    public static IEnumerable<string> Testar()
    {
        Func<string, bool, string> ok = (n, v) => (v ? "PASSOU  " : "FALHOU  ") + n;
        Func<int, int, byte, byte[]> p = (id, onde, v) =>
        {
            var b = new byte[78];
            b[0] = (byte)id;
            b[onde] = v;
            return b;
        };
        var a = Entender("0CE6", p(1, 53, 0x07));
        var c = Entender("0CE6", p(1, 53, 0x13));
        var d = Entender("0DF2", p(0x31, 54, 0x2A));
        yield return ok("bateria: DualSense, cabo e Bluetooth", a.Nivel == 75 && !a.Carregando &&
                                                                    c.Nivel == 35 && c.Carregando &&
                                                                    d.Nivel == 100 && !d.Carregando);
        yield return ok("bateria: aviso curto ou com erro nao vira numero",
                        Entender("0CE6", new byte[10]).Nivel == -1 &&
                            Entender("0CE6", p(1, 53, 0xF4)).Nivel == -1 &&
                            Entender("0CE6", null).Nivel == -1);
        yield return ok("bateria: DualShock 4 e Xbox", Entender("09CC", p(1, 30, 0x04)).Nivel == 45 &&
                                                           Entender("09CC", p(1, 30, 0x15)).Carregando &&
                                                           DoXbox(2, 1).Nivel == 25 &&
                                                           DoXbox(1, 3).Nivel == -1);
        yield return ok("bateria: avisa quando esta baixa", Entender("0CE6", p(1, 53, 0x01)).Baixa &&
                                                                !Entender("0CE6", p(1, 53, 0x11)).Baixa &&
                                                                !a.Baixa);
        foreach (var h in Caminhos().Where(x => x.IndexOf("vid_054c", StringComparison.OrdinalIgnoreCase) >=
                                                0))
        {
            var b = Ouvir(h);
            yield return "bateria, leitura: " + Regex.Match(h, @"mi_\d+(&col\d+)?").Value + " " +
                (b == null
                     ? "sem resposta"
                     : b.Length + " bytes, id " + b[0] +
                           (b.Length > 54 ? ", seq " + b[7] + ", carga 0x" + b[53].ToString("X2") : ""));
        }
        var s = Sony();
        yield return "bateria do PlayStation agora: " + (s.Nivel < 0 ? "nao sei" : s.Texto);
        for (int i = 0; i < 4; i++)
        {
            var x = Xbox(i);
            if (x.Nivel >= 0)
                yield return "bateria do Xbox " + i + ": " + x.Texto;
        }
    }
}
