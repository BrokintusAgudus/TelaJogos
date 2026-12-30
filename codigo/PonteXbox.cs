// PonteXbox: traduz controle PlayStation (DualSense / DualShock 4) para um controle virtual Xbox 360 (XInput)
// via driver oficial ViGEmBus, fazendo jogos antigos (DX8/DX9/DX10/XInput-only) funcionarem com uma unica
// entrada universal sem alterar nenhum arquivo do jogo.
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

static class PonteXbox
{
    static readonly Guid GUID_VIGEM = new Guid("96E42B22-F5E9-42F8-B043-ED0F932F014F");
    const uint IOCTL_VIGEM_PLUGIN_TARGET = 0x002AA004;
    const uint IOCTL_VIGEM_UNPLUG_TARGET = 0x002AA008;
    const uint IOCTL_VIGEM_CHECK_VERSION = 0x002AA00C;
    const uint IOCTL_XUSB_SUBMIT_REPORT = 0x002AA808;

    [StructLayout(LayoutKind.Sequential)]
    struct SP_DEVICE_INTERFACE_DATA
    {
        public int cbSize;
        public Guid InterfaceClassGuid;
        public int Flags;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct VIGEM_CHECK_VERSION
    {
        public uint Size;
        public uint Version;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct VIGEM_PLUGIN_TARGET
    {
        public uint Size;
        public uint SerialNo;
        public uint TargetType; // 0 = Xbox360Wired
        public ushort VendorId;
        public ushort ProductId;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct VIGEM_UNPLUG_TARGET
    {
        public uint Size;
        public uint SerialNo;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct XUSB_SUBMIT_REPORT
    {
        public uint Size;
        public uint SerialNo;
        public ushort wButtons;
        public byte bLeftTrigger;
        public byte bRightTrigger;
        public short sThumbLX;
        public short sThumbLY;
        public short sThumbRX;
        public short sThumbRY;
    }

    [DllImport("setupapi.dll", SetLastError = true)]
    static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr e, IntPtr h, uint f);
    [DllImport("setupapi.dll", SetLastError = true)]
    static extern bool SetupDiEnumDeviceInterfaces(IntPtr s, IntPtr d, ref Guid g, uint i,
                                                   ref SP_DEVICE_INTERFACE_DATA o);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SetupDiGetDeviceInterfaceDetailW(IntPtr s, ref SP_DEVICE_INTERFACE_DATA d, IntPtr b,
                                                        int n, out int r, IntPtr i);
    [DllImport("setupapi.dll", SetLastError = true)]
    static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFileW(string n, uint a, uint s, IntPtr p, uint c, uint f, IntPtr t);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool DeviceIoControl(SafeFileHandle h, uint code, IntPtr inBuf, int inLen, IntPtr outBuf,
                                       int outLen, out int ret, IntPtr ov);

    static string AcharVigem()
    {
        var g = GUID_VIGEM;
        var set = SetupDiGetClassDevs(ref g, IntPtr.Zero, IntPtr.Zero, 0x12);
        if (set == new IntPtr(-1))
            return null;
        try
        {
            var data =
                new SP_DEVICE_INTERFACE_DATA { cbSize = Marshal.SizeOf(typeof(SP_DEVICE_INTERFACE_DATA)) };
            if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, 0, ref data))
                return null;
            int req;
            SetupDiGetDeviceInterfaceDetailW(set, ref data, IntPtr.Zero, 0, out req, IntPtr.Zero);
            if (req <= 4)
                return null;
            var buf = Marshal.AllocHGlobal(req);
            try
            {
                Marshal.WriteInt32(buf, IntPtr.Size == 8 ? 8 : 6);
                if (SetupDiGetDeviceInterfaceDetailW(set, ref data, buf, req, out req, IntPtr.Zero))
                    return Marshal.PtrToStringUni(new IntPtr(buf.ToInt64() + 4));
            }
            finally
            {
                Marshal.FreeHGlobal(buf);
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(set);
        }
        return null;
    }

    public static bool DriverInstalado()
    {
        return Mapa.Teste == null && AcharVigem() != null;
    }

    static string Arq(string dir)
    {
        return Path.Combine(Mapa.Teste ?? dir, "ponte_xbox.txt");
    }

    public static bool LigadoConfig(string dir)
    {
        try
        {
            // Ligado por padrao (modo automatico para jogos antigos sem suporte a PS5).
            return !File.Exists(Arq(dir)) || File.ReadAllText(Arq(dir)).Trim() != "0";
        }
        catch (Exception)
        {
            return true;
        }
    }
    static readonly System.Text.RegularExpressions.Regex
        suporteNativo = new System.Text.RegularExpressions.Regex(
            @"cyberpunk|resident ?evil|helldivers|god ?of ?war|spider-?man|ghost ?of ?tsushima|" +
            @"last ?of ?us|horizon|returnal|ratchet|death ?stranding|final ?fantasy|alan ?wake|" +
            @"silent ?hill|monster ?hunter|elden ?ring|baldur|deadlock|overwatch|fortnite|" +
            @"call ?of ?duty|gta5_enhanced|grand ?theft ?auto ?v ?enhanced|no ?man'?s ?sky|" +
            @"street ?fighter ?6|tekken ?8|hades ?ii|stellar ?blade|black ?myth|star ?wars ?jedi|" +
            @"assassin'?s ?creed|forza ?horizon ?5|f1 ?2",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    public static bool SuportaPS5Nativo(string titulo, string pasta)
    {
        if (suporteNativo.IsMatch(titulo ?? ""))
            return true;
        if (!string.IsNullOrEmpty(pasta) && Directory.Exists(pasta))
        {
            try
            {
                if (Directory.GetFiles(pasta, "*libScePad*.dll", SearchOption.AllDirectories).Length > 0 ||
                    Directory.GetFiles(pasta, "*DualSense*.dll", SearchOption.TopDirectoryOnly).Length > 0)
                    return true;
            }
            catch (Exception)
            {
            }
        }
        return false;
    }
    public static void AvisarTrocaXbox(string tituloJogo, bool driverOk)
    {
        if (Mapa.Teste != null)
            return;
        bool en = Idioma.Qual == "en";
        var l1 = en ? (tituloJogo + " doesn't support PS5 controller")
                    : (tituloJogo + " não suporta controle de PS5");
        var l2 = driverOk
                     ? (en ? "Switching automatically to Xbox 360 (XInput) mode"
                           : "Trocando automaticamente para modo Xbox 360 (XInput)")
                     : (en ? "Open Apps → DS5Dongle to install the Xbox 360 driver"
                           : "Abra Aplicativos → DS5Dongle para instalar o modo Xbox 360");
        var t = new Thread(() =>
        {
            try
            {
                using (var f = new System.Windows.Forms.Form {
                           FormBorderStyle = System.Windows.Forms.FormBorderStyle.None,
                           ShowInTaskbar = false,
                           TopMost = true,
                           StartPosition = System.Windows.Forms.FormStartPosition.Manual,
                           BackColor = System.Drawing.Color.FromArgb(30, 20, 17),
                           Size = new System.Drawing.Size(440, 74)
                       })
                {
                    var scr = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
                    f.Location = new System.Drawing.Point(scr.Right - f.Width - 22, scr.Bottom - f.Height - 22);
                    f.Paint += (s, e) =>
                    {
                        using (var p = new System.Drawing.Pen(System.Drawing.Color.FromArgb(255, 178, 84), 2))
                            e.Graphics.DrawRectangle(p, 1, 1, f.Width - 3, f.Height - 3);
                    };
                    f.Controls.Add(new System.Windows.Forms.Label {
                        Text = l1,
                        ForeColor = System.Drawing.Color.FromArgb(255, 178, 84),
                        Font = new System.Drawing.Font("Segoe UI Semibold", 10f),
                        Location = new System.Drawing.Point(16, 12),
                        Size = new System.Drawing.Size(408, 22)
                    });
                    f.Controls.Add(new System.Windows.Forms.Label {
                        Text = l2,
                        ForeColor = System.Drawing.Color.FromArgb(255, 243, 226),
                        Font = new System.Drawing.Font("Segoe UI", 9f),
                        Location = new System.Drawing.Point(16, 38),
                        Size = new System.Drawing.Size(408, 24)
                    });
                    var tm = new System.Windows.Forms.Timer { Interval = 5500 };
                    tm.Tick += (s, e) => { tm.Stop(); f.Close(); };
                    f.Shown += (s, e) => tm.Start();
                    System.Windows.Forms.Application.Run(f);
                }
            }
            catch (Exception)
            {
            }
        }) { IsBackground = true };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }

    public static void PorConfig(string dir, bool ligar)
    {
        try
        {
            File.WriteAllText(Arq(dir), ligar ? "1" : "0", Encoding.UTF8);
        }
        catch (Exception)
        {
        }
    }

    public static void InstalarDriver()
    {
        try
        {
            Process.Start(new ProcessStartInfo(
                "cmd.exe",
                "/C winget install ViGEm.ViGEmBus --accept-package-agreements --accept-source-agreements & pause") {
                UseShellExecute = true
            });
        }
        catch (Exception)
        {
        }
    }

    static readonly object trava = new object();
    static SafeFileHandle bus;
    static volatile bool rodando;
    static Thread fio;
    const uint SERIAL = 1;

    public static bool Ativo
    {
        get {
            return rodando;
        }
    }

    static bool Ioctl<T>(SafeFileHandle h, uint code, T dados) where T : struct
    {
        int tam = Marshal.SizeOf(typeof(T));
        var ptr = Marshal.AllocHGlobal(tam);
        try
        {
            Marshal.StructureToPtr(dados, ptr, false);
            int ret;
            return DeviceIoControl(h, code, ptr, tam, IntPtr.Zero, 0, out ret, IntPtr.Zero);
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }

    public static bool Ligar(Action<string> log = null)
    {
        if (Mapa.Teste != null)
            return false;
        lock (trava)
        {
            if (rodando)
                return true;
            var path = AcharVigem();
            if (path == null)
                return false;
            var h = CreateFileW(path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (h.IsInvalid)
                return false;
            if (!Ioctl(h, IOCTL_VIGEM_CHECK_VERSION,
                       new VIGEM_CHECK_VERSION { Size = 8, Version = 1 }) ||
                !Ioctl(h, IOCTL_VIGEM_PLUGIN_TARGET,
                       new VIGEM_PLUGIN_TARGET { Size = 16, SerialNo = SERIAL, TargetType = 0,
                                                 VendorId = 0x045E, ProductId = 0x028E }))
            {
                h.Dispose();
                return false;
            }
            bus = h;
            rodando = true;
            fio = new Thread(Loop) { IsBackground = true, Name = "ponte_xbox" };
            fio.Start();
            if (log != null)
                log("Ponte Xbox 360 (XInput) ligada para o DualSense");
            return true;
        }
    }

    public static void Desligar(Action<string> log = null)
    {
        lock (trava)
        {
            if (!rodando)
                return;
            rodando = false;
            try
            {
                if (bus != null && !bus.IsInvalid)
                {
                    Ioctl(bus, IOCTL_VIGEM_UNPLUG_TARGET,
                          new VIGEM_UNPLUG_TARGET { Size = 8, SerialNo = SERIAL });
                    bus.Dispose();
                }
            }
            catch (Exception)
            {
            }
            bus = null;
            if (log != null)
                log("Ponte Xbox 360 (XInput) desligada");
        }
    }

    static ushort ConverterBotoes(Ouvido.Estado e)
    {
        ushort w = 0;
        if (e.Pov == 0 || e.Pov == 4500 || e.Pov == 31500)
            w |= 0x0001; // DPad Up
        if (e.Pov == 18000 || e.Pov == 13500 || e.Pov == 22500)
            w |= 0x0002; // DPad Down
        if (e.Pov == 27000 || e.Pov == 22500 || e.Pov == 31500)
            w |= 0x0004; // DPad Left
        if (e.Pov == 9000 || e.Pov == 4500 || e.Pov == 13500)
            w |= 0x0008; // DPad Right
        if ((e.Bot & 0x0200) != 0)
            w |= 0x0010; // Start (Options)
        if ((e.Bot & 0x0100) != 0)
            w |= 0x0020; // Back (Create)
        if ((e.Bot & 0x0400) != 0)
            w |= 0x0040; // L3
        if ((e.Bot & 0x0800) != 0)
            w |= 0x0080; // R3
        if ((e.Bot & 0x0010) != 0)
            w |= 0x0100; // LB (L1)
        if ((e.Bot & 0x0020) != 0)
            w |= 0x0200; // RB (R1)
        // Nao repassa o botao PS como Guide (0x0400) para evitar abrir a Xbox Game Bar do Windows.
        if ((e.Bot & 0x0002) != 0)
            w |= 0x1000; // A (Cross)
        if ((e.Bot & 0x0004) != 0)
            w |= 0x2000; // B (Circle)
        if ((e.Bot & 0x0001) != 0)
            w |= 0x4000; // X (Square)
        if ((e.Bot & 0x0008) != 0)
            w |= 0x8000; // Y (Triangle)
        return w;
    }

    static void Loop()
    {
        Ouvido sony = null;
        try
        {
            while (rodando)
            {
                if (sony == null)
                {
                    foreach (var p in Bateria.Caminhos())
                    {
                        var o = Ouvido.Abrir(p);
                        if (o != null && o.Sony)
                        {
                            sony = o;
                            break;
                        }
                        if (o != null)
                            o.Fechar();
                    }
                    if (sony == null)
                    {
                        Thread.Sleep(500);
                        continue;
                    }
                }
                Ouvido.Estado e;
                if (!sony.Ler(out e))
                {
                    sony.Fechar();
                    sony = null;
                    Thread.Sleep(300);
                    continue;
                }
                var rep = new XUSB_SUBMIT_REPORT {
                    Size = 20,
                    SerialNo = SERIAL,
                    wButtons = ConverterBotoes(e),
                    bLeftTrigger = (byte)(e.U >> 8),
                    bRightTrigger = (byte)(e.V >> 8),
                    sThumbLX = (short)Math.Max(-32768, Math.Min(32767, e.X - 32768)),
                    sThumbLY = (short)Math.Max(-32768, Math.Min(32767, 32767 - e.Y)),
                    sThumbRX = (short)Math.Max(-32768, Math.Min(32767, e.Z - 32768)),
                    sThumbRY = (short)Math.Max(-32768, Math.Min(32767, 32767 - e.R))
                };
                lock (trava)
                {
                    if (rodando && bus != null && !bus.IsInvalid)
                        Ioctl(bus, IOCTL_XUSB_SUBMIT_REPORT, rep);
                }
                Thread.Sleep(4);
            }
        }
        catch (Exception)
        {
        }
        finally
        {
            if (sony != null)
                sony.Fechar();
        }
    }
}
