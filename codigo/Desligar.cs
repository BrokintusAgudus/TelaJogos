// Desliga o controle: segurando o botao PS ou Xbox, ou pelos menus. Nada e gravado no controle nem no
// adaptador.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

static class DesligaControle
{
    public enum Fim
    {
        Foi,
        SoSegurando,
        Recusou,
        Nenhum
    }
    [DllImport("hid.dll")]
    static extern bool HidD_GetSerialNumberString(SafeFileHandle h, byte[] b, int n);
    [DllImport("hid.dll")]
    static extern bool HidD_GetFeature(SafeFileHandle h, byte[] b, int n);
    [DllImport("hid.dll")]
    static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr d);
    [DllImport("hid.dll")]
    static extern bool HidD_FreePreparsedData(IntPtr d);
    [DllImport("hid.dll")]
    static extern int HidP_GetCaps(IntPtr d, byte[] c);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFileW(string n, uint a, int s, IntPtr p, int c, uint f, IntPtr t);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool DeviceIoControl(IntPtr h, uint c, ref ulong e, int te, IntPtr s, int ts, out int n,
                                       IntPtr o);
    [DllImport("kernel32.dll")]
    static extern bool CloseHandle(IntPtr h);
    [DllImport("BluetoothAPIs.dll")]
    static extern IntPtr BluetoothFindFirstRadio(ref int p, out IntPtr r);
    [DllImport("BluetoothAPIs.dll")]
    static extern bool BluetoothFindNextRadio(IntPtr f, out IntPtr r);
    [DllImport("BluetoothAPIs.dll")]
    static extern bool BluetoothFindRadioClose(IntPtr f);
    [StructLayout(LayoutKind.Sequential)]
    struct XBOX
    {
        public uint pacote;
        public ushort b;
        public byte lt, rt;
        public short lx, ly, rx, ry;
    }
    [DllImport("xinput1_4.dll")]
    static extern int XInputGetState(int i, out XBOX s);
    [DllImport("xinput1_4.dll", EntryPoint = "#103")]
    static extern int XInputPowerOffController(int i);

    // Aparelho que chegou por Bluetooth do proprio PC. Pelo cabo ou por adaptador, o caminho e outro.
    public static bool PorBluetooth(string c)
    {
        return Regex.IsMatch(c, @"\{0000(1124|1812)-0000-1000-8000-00805f9b34fb\}", RegexOptions.IgnoreCase);
    }
    public static bool DaSony(string c)
    {
        return Regex.IsMatch(c, @"vid(&0002|_)054c", RegexOptions.IgnoreCase);
    }
    public static ulong Endereco(string serie)
    {
        ulong v;
        var s = Regex.Replace(serie ?? "", "[:\\-\\s]", "");
        return Regex.IsMatch(s, "^[0-9a-fA-F]{12}$") &&
                       ulong.TryParse(s, System.Globalization.NumberStyles.HexNumber, null, out v)
                   ? v
                   : 0;
    }
    static ulong Ler(string c)
    {
        using (var h = CreateFileW(c, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
        {
            if (h.IsInvalid)
                return 0;
            IntPtr d;
            if (!HidD_GetPreparsedData(h, out d))
                return 0;
            var k = new byte[64];
            try
            {
                HidP_GetCaps(d, k);
            }
            finally
            {
                HidD_FreePreparsedData(d);
            }
            int uso = BitConverter.ToUInt16(k, 0), pag = BitConverter.ToUInt16(k, 2);
            if (pag != 1 || uso != 4 && uso != 5)
                return 0; // so controle de jogo: teclado e fone ficam ligados
            var b = new byte[254];
            return HidD_GetSerialNumberString(h, b, b.Length)
                       ? Endereco(Encoding.Unicode.GetString(b).Split('\0')[0])
                       : 0;
        }
    }
    static bool Soltar(ulong mac)
    {
        int p = 4;
        IntPtr r;
        var f = BluetoothFindFirstRadio(ref p, out r);
        if (f == IntPtr.Zero)
            return false;
        bool ok = false;
        try
        {
            bool mais = true;
            while (mais)
            {
                int n;
                ulong m = mac;
                ok |= DeviceIoControl(r, 0x41000C, ref m, 8, IntPtr.Zero, 0, out n, IntPtr.Zero);
                CloseHandle(r);
                mais = BluetoothFindNextRadio(f, out r);
            }
        }
        finally
        {
            BluetoothFindRadioClose(f);
        }
        return ok;
    }
    static int PeloBluetooth(bool sony)
    {
        var l = new HashSet<ulong>();
        foreach (var c in Bateria.Caminhos())
            if (PorBluetooth(c) && DaSony(c) == sony)
            {
                ulong m = Ler(c);
                if (m != 0)
                    l.Add(m);
            }
        int n = 0;
        foreach (var m in l)
            if (Soltar(m))
                n++;
        return n;
    }
    static bool Ligado(int i)
    {
        XBOX s;
        return XInputGetState(i, out s) == 0;
    }
    // Demora ate uns 3 segundos: chamar fora da linha da tela.
    public static Fim Agora(bool ligado, bool sony, int numero)
    {
        if (!ligado)
            return Fim.Nenhum;
        try
        {
            if (sony)
                return PeloBluetooth(true) > 0 ? Fim.Foi : Fim.SoSegurando;
            if (numero >= 0 && numero < 4 && Ligado(numero))
            {
                XInputPowerOffController(numero);
                for (int k = 0; k < 15; k++)
                {
                    Thread.Sleep(100);
                    if (!Ligado(numero))
                        return Fim.Foi;
                }
            }
            return PeloBluetooth(false) > 0 ? Fim.Foi : Fim.Recusou;
        }
        catch (DllNotFoundException)
        {
            return Fim.Recusou;
        }
        catch (EntryPointNotFoundException)
        {
            return Fim.Recusou;
        }
    }
    // Leitura 100% segura (somente-leitura, nunca grava): identifica adaptador LCT616-DS5.
    public static bool EhDongleLct()
    {
        try
        {
            foreach (var c in Bateria.Caminhos())
            {
                if (!DaSony(c) || PorBluetooth(c) ||
                    c.IndexOf("mi_03", StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                using (var h = CreateFileW(c, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
                {
                    if (h.IsInvalid)
                        continue;
                    var b = new byte[64];
                    b[0] = 0xF8;
                    if (HidD_GetFeature(h, b, b.Length) &&
                        Encoding.UTF8.GetString(b, 1, 63).IndexOf("LCT616-DS5",
                                                                  StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;
                }
            }
        }
        catch (Exception)
        {
        }
        return false;
    }
    public static string Frase(Fim f, bool segurando)
    {
        return f == Fim.Foi      ? "Controle desligado"
               : f == Fim.Nenhum ? "Nenhum controle ligado"
               : f == Fim.SoSegurando
                   ? segurando ? (EhDongleLct() ? "DS5Dongle: continue segurando PS até a luz apagar"
                                                : "Continue segurando até a luz do controle apagar")
                               : "Segure o botão PS por 10 segundos para desligar"
               : segurando ? "Continue segurando até o controle apagar"
                           : "Este controle só desliga pelo botão dele";
    }

    // Segurou o botao do meio por 3 segundos? Conta uma vez por aperto.
    public class Segura
    {
        readonly double quanto;
        public Segura(double s = 3)
        {
            quanto = s;
        }
        DateTime desde;
        bool feito;
        public bool Passo(bool casa, DateTime t)
        {
            if (!casa)
            {
                desde = DateTime.MinValue;
                feito = false;
                return false;
            }
            if (desde == DateTime.MinValue)
                desde = t;
            if (feito || (t - desde).TotalSeconds < quanto)
                return false;
            feito = true;
            return true;
        }
    }

    public static IEnumerable<string> Testar()
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var t = new DateTime(2026, 1, 1);
        var s = new Segura();
        yield return r("desligar o controle: so segurando 3 segundos, uma vez por aperto",
                       !s.Passo(true, t) && !s.Passo(true, t.AddSeconds(2.8)) &&
                           s.Passo(true, t.AddSeconds(3.1)) && !s.Passo(true, t.AddSeconds(5)) &&
                           !s.Passo(false, t.AddSeconds(6)) && !s.Passo(true, t.AddSeconds(7)) &&
                           !s.Passo(false, t.AddSeconds(8)) && !s.Passo(true, t.AddSeconds(10.5)));
        yield return r(
            "desligar o controle: sabe o que veio por Bluetooth",
            PorBluetooth(@"\\?\hid#{00001124-0000-1000-8000-00805f9b34fb}_vid&0002054c_pid&0ce6#8&1") &&
                !PorBluetooth(@"\\?\hid#vid_054c&pid_0ce6&mi_03#8&1") && DaSony("vid&0002054c_pid&0ce6") &&
                DaSony("vid_054c&pid_0ce6") && !DaSony("vid_3537&pid_2106"));
        yield return r("desligar o controle: endereco do aparelho",
                       Endereco("a0:b1:c2:d3:e4:f5") == 0xA0B1C2D3E4F5 &&
                           Endereco("a0b1c2d3e4f5") == 0xA0B1C2D3E4F5 && Endereco("1234") == 0 &&
                           Endereco(null) == 0);
    }
}

// Recado curto no alto da tela, por cima de tudo e sem tirar o jogo da frente.
class RecadoTela : Form
{
    readonly string s;
    static RecadoTela ultimo;
    protected override bool ShowWithoutActivation
    {
        get {
            return true;
        }
    }
    protected override CreateParams CreateParams
    {
        get {
            var c = base.CreateParams;
            c.ExStyle |= 0x08000000 | 0x80 | 0x8 | 0x20;
            return c;
        }
    }
    RecadoTela(string texto)
    {
        s = Idioma.T(texto);
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.FromArgb(31, 21, 18);
        DoubleBuffered = true;
        var a = Screen.PrimaryScreen.Bounds;
        float k = a.Height / 1080f;
        Font = new Font("Segoe UI", 22 * k, FontStyle.Bold, GraphicsUnit.Pixel);
        var m = System.Windows.Forms.TextRenderer.MeasureText(s, Font);
        int w = m.Width + (int)(64 * k), h = (int)(64 * k);
        Bounds = new Rectangle(a.X + (a.Width - w) / 2, a.Y + (int)(40 * k), w, h);
        using (var fo = new System.Drawing.Drawing2D.GraphicsPath())
        {
            int d = h;
            fo.AddArc(0, 0, d, d, 90, 180);
            fo.AddArc(w - d, 0, d, d, 270, 180);
            fo.CloseFigure();
            Region = new Region(fo);
        }
        var t = new System.Windows.Forms.Timer { Interval = 3500 };
        t.Tick += (o, e) =>
        {
            t.Dispose();
            if (ultimo == this)
                ultimo = null;
            Close();
        };
        t.Start();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        System.Windows.Forms.TextRenderer.DrawText(
            e.Graphics, s, Font, ClientRectangle, Color.FromArgb(255, 243, 226),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
    public static void Mostrar(string texto)
    {
        if (ultimo != null)
            ultimo.Close();
        ultimo = new RecadoTela(texto);
        ultimo.Show();
    }
}
