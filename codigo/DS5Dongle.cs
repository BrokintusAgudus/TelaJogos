// DS5Dongle nativo do TelaJogos: controle seguro para DualSense no adaptador USB DS5Dongle (LCT616-DS5).
// NUNCA grava 0xF6/0xFA/0xFB na flash do adaptador: usa apenas leitura (0xF8 / 0x01) e
// Report USB HID padrao 0x02 em RAM + Audio HD do Windows.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32.SafeHandles;

static class DS5Dongle
{
    static readonly Guid GUID_HID = new Guid("4D1E55B2-F16F-11CF-88CB-001111000030");

    [StructLayout(LayoutKind.Sequential)]
    struct SP_DEVICE_INTERFACE_DATA
    {
        public int cbSize;
        public Guid InterfaceClassGuid;
        public int Flags;
        public IntPtr Reserved;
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

    [DllImport("hid.dll")]
    static extern bool HidD_GetFeature(SafeFileHandle h, byte[] b, int n);
    [DllImport("hid.dll")]
    static extern bool HidD_GetSerialNumberString(SafeFileHandle h, byte[] b, int n);
    [DllImport("hid.dll")]
    static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr d);
    [DllImport("hid.dll")]
    static extern bool HidD_FreePreparsedData(IntPtr d);
    [DllImport("hid.dll")]
    static extern int HidP_GetCaps(IntPtr d, byte[] c);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFileW(string n, uint a, uint s, IntPtr p, uint c, uint f, IntPtr t);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool WriteFile(SafeFileHandle h, byte[] b, uint n, out uint w, IntPtr o);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool ReadFile(SafeFileHandle h, byte[] b, uint n, out uint r, IntPtr o);

    const uint GENERIC_READ = 0x80000000;
    const uint GENERIC_WRITE = 0x40000000;
    const uint FILE_SHARE_RW = 3;
    const uint OPEN_EXISTING = 3;

    public class Status
    {
        public bool Presente;
        public bool Ativo;
        public bool EhLct616;
        public string Firmware = "";
        public string Serial = "";
        public int Bateria = -1;
        public bool Carregando;
        public int DriftL = -1, DriftR = -1;
    }

    static string AcharHid()
    {
        var g = GUID_HID;
        var set = SetupDiGetClassDevs(ref g, IntPtr.Zero, IntPtr.Zero, 0x12);
        if (set == new IntPtr(-1))
            return null;
        try
        {
            var data =
                new SP_DEVICE_INTERFACE_DATA { cbSize = Marshal.SizeOf(typeof(SP_DEVICE_INTERFACE_DATA)) };
            for (uint i = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref data); i++)
            {
                int req;
                SetupDiGetDeviceInterfaceDetailW(set, ref data, IntPtr.Zero, 0, out req, IntPtr.Zero);
                if (req <= 4)
                    continue;
                var buf = Marshal.AllocHGlobal(req);
                try
                {
                    Marshal.WriteInt32(buf, IntPtr.Size == 8 ? 8 : 6);
                    if (!SetupDiGetDeviceInterfaceDetailW(set, ref data, buf, req, out req, IntPtr.Zero))
                        continue;
                    var path = Marshal.PtrToStringUni(new IntPtr(buf.ToInt64() + 4));
                    if (string.IsNullOrEmpty(path) ||
                        !Regex.IsMatch(path, @"vid_054c&pid_(0ce6|0df2)", RegexOptions.IgnoreCase) ||
                        Regex.IsMatch(path, @"mi_05|col0[2-9]", RegexOptions.IgnoreCase))
                        continue;
                    using (var h = CreateFileW(path, 0, FILE_SHARE_RW, IntPtr.Zero, OPEN_EXISTING, 0,
                                               IntPtr.Zero))
                    {
                        if (h.IsInvalid)
                            continue;
                        IntPtr ppd;
                        if (!HidD_GetPreparsedData(h, out ppd))
                            continue;
                        var caps = new byte[64];
                        try
                        {
                            HidP_GetCaps(ppd, caps);
                        }
                        finally
                        {
                            HidD_FreePreparsedData(ppd);
                        }
                        int usage = BitConverter.ToUInt16(caps, 0);
                        int page = BitConverter.ToUInt16(caps, 2);
                        if (page == 1 && (usage == 4 || usage == 5))
                            return path;
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(buf);
                }
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(set);
        }
        return null;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool CancelIoEx(SafeFileHandle file, IntPtr overlapped);
    static int leituraPendente;
    public static Status Ler()
    {
        var st = new Status();
        if (Mapa.Teste != null)
            return st;
        var path = AcharHid();
        if (path == null)
            return st;
        st.Presente = true;
        using (var h = CreateFileW(path, 0, FILE_SHARE_RW, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero))
        {
            if (!h.IsInvalid)
            {
                var sb = new byte[256];
                if (HidD_GetSerialNumberString(h, sb, sb.Length))
                    st.Serial = Encoding.Unicode.GetString(sb).Split('\0')[0].Trim();
                var feat = new byte[64];
                feat[0] = 0xF8;
                if (HidD_GetFeature(h, feat, feat.Length))
                {
                    var txt = Encoding.ASCII.GetString(feat, 1, 32).Split('\0')[0].Trim();
                    if (txt.Length > 0 && Regex.IsMatch(txt, @"^[A-Za-z0-9\-\.\s_]+$"))
                    {
                        st.Firmware = txt;
                        st.EhLct616 = txt.IndexOf("LCT616", StringComparison.OrdinalIgnoreCase) >= 0;
                    }
                }
            }
        }
        try
        {
            using (var h = CreateFileW(path, GENERIC_READ, FILE_SHARE_RW, IntPtr.Zero, OPEN_EXISTING, 0,
                                       IntPtr.Zero))
            {
                if (!h.IsInvalid)
                {
                    var buf = new byte[64];
                    if (Interlocked.Exchange(ref leituraPendente, 1) != 0) return st;
                    var task = System.Threading.Tasks.Task.Factory.StartNew(() =>
                    {
                        try
                        {
                            uint lidos;
                            return ReadFile(h, buf, (uint)buf.Length, out lidos, IntPtr.Zero) ? (int)lidos : 0;
                        }
                        catch (ObjectDisposedException) { return 0; }
                        finally { Interlocked.Exchange(ref leituraPendente, 0); }
                    });
                    if (!task.Wait(180))
                    {
                        CancelIoEx(h, IntPtr.Zero);
                        return st;
                    }
                    if (task.Result >= 54 && buf[0] == 1)
                    {
                        float lx = (buf[1] - 128f) / 128f, ly = (buf[2] - 128f) / 128f;
                        float rx = (buf[3] - 128f) / 128f, ry = (buf[4] - 128f) / 128f;
                        st.DriftL = (int)Math.Round(Math.Min(1f, (float)Math.Sqrt(lx * lx + ly * ly)) * 100);
                        st.DriftR = (int)Math.Round(Math.Min(1f, (float)Math.Sqrt(rx * rx + ry * ry)) * 100);
                        byte bat = buf[53];
                        int nivel = bat & 0x0F;
                        int estado = (bat >> 4) & 0x0F;
                        if (nivel <= 10)
                        {
                            st.Bateria = Math.Min(100, nivel * 10 + 5);
                            st.Carregando = estado == 1 || estado == 2;
                            st.Ativo = true;
                        }
                    }
                }
            }
        }
        catch (Exception)
        {
        }
        return st;
    }

    static bool Enviar02(byte[] rep)
    {
        if (Mapa.Teste != null)
            return true;
        var path = AcharHid();
        if (path == null)
            return false;
        using (var h = CreateFileW(path, GENERIC_WRITE | GENERIC_READ, FILE_SHARE_RW, IntPtr.Zero,
                                   OPEN_EXISTING, 0, IntPtr.Zero))
        {
            if (h.IsInvalid)
                return false;
            uint w;
            return WriteFile(h, rep, (uint)rep.Length, out w, IntPtr.Zero) && w == rep.Length;
        }
    }

    public static bool Cor(string hex)
    {
        if (string.IsNullOrEmpty(hex) || hex == "jogo")
            return true;
        if (!hex.StartsWith("#") || hex.Length != 7)
            return false;
        byte r = Convert.ToByte(hex.Substring(1, 2), 16);
        byte g = Convert.ToByte(hex.Substring(3, 2), 16);
        byte b = Convert.ToByte(hex.Substring(5, 2), 16);
        var rep = new byte[48];
        rep[0] = 0x02;
        rep[2] = 0x04;
        rep[45] = r;
        rep[46] = g;
        rep[47] = b;
        return Enviar02(rep);
    }

    public static bool Gatilho(string modo)
    {
        if (string.IsNullOrEmpty(modo) || modo == "jogo")
            return true;
        var rep = new byte[48];
        rep[0] = 0x02;
        rep[1] = 0x0C;
        if (modo == "resistencia")
        {
            rep[11] = 0x01; rep[12] = 0x20; rep[13] = 0xB5;
            rep[22] = 0x01; rep[23] = 0x20; rep[24] = 0xB5;
        }
        else if (modo == "arma")
        {
            rep[11] = 0x02; rep[12] = 0x28; rep[13] = 0x68; rep[14] = 0xFF;
            rep[22] = 0x02; rep[23] = 0x28; rep[24] = 0x68; rep[25] = 0xFF;
        }
        else if (modo == "arco")
        {
            rep[11] = 0x01; rep[12] = 0x10; rep[13] = 0xEE;
            rep[22] = 0x01; rep[23] = 0x10; rep[24] = 0xEE;
        }
        else
        {
            rep[11] = 0x05;
            rep[22] = 0x05;
        }
        return Enviar02(rep);
    }

    public static bool Vibrar()
    {
        var on = new byte[48];
        on[0] = 0x02;
        on[1] = 0x03;
        on[3] = 160;
        on[4] = 180;
        bool ok = Enviar02(on);
        if (ok && Mapa.Teste == null)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                Thread.Sleep(260);
                var off = new byte[48];
                off[0] = 0x02;
                off[1] = 0x03;
                Enviar02(off);
            });
        }
        return ok;
    }
}

partial class Inicio
{
    System.Windows.Threading.DispatcherTimer ds5Timer;
    System.Windows.Controls.TextBlock ds5Texto;
    DS5Dongle.Status ds5Estado = new DS5Dongle.Status();
    string ds5Aviso;
    bool ds5Alerta = true, ds5Lendo;
    string luzEnviada, luzPendente;
    volatile int luzGeracao;
    volatile bool luzOcupada;
    DateTime luzProxima;
    void ReiniciarLuz()
    {
        luzGeracao++;
        luzEnviada = luzPendente = null;
        luzProxima = DateTime.MinValue;
    }
    static string CorLed(string escolha, System.Windows.Media.Color cor, bool alerta, int nivel, bool carga)
    {
        if (escolha == "jogo") return null;
        if (alerta && nivel >= 0 && nivel <= 20 && !carga) return "#E62323";
        if (escolha != "layout") return escolha;
        return string.Format("#{0:X2}{1:X2}{2:X2}", cor.R, cor.G, cor.B);
    }
    System.Windows.Media.Color CorDoLayout()
    {
        if (modo == "apps" && bl >= 0 && bl < blocos.Count && bc >= 0 && bc < blocos[bl].Count)
            return Tom(blocos[bl][bc]);
        if (modo == "biblioteca" && livro >= 0 && livro < estante.Count)
        {
            var capa = estante[livro].Capa;
            System.Windows.Media.Imaging.BitmapSource mini;
            if (capa != null)
                lock (climas) if (climas.TryGetValue(capa, out mini)) return Media(mini);
            return Calor.AMBAR;
        }
        var f = pagina ?? (sel >= 0 && sel < fichas.Count ? fichas[sel] : null);
        if (f == null || modo == "ds5hub" || modo == "config") return Calor.AMBAR;
        // O carregamento das artes já calcula os tons. Não decodificar imagens no tique.
        System.Windows.Media.Color c;
        if (f.Fundo != null)
            lock (tonsJogo) if (tonsJogo.TryGetValue(f.Fundo, out c)) return c;
        return f.Tinta ?? Calor.AMBAR;
    }
    void AtualizarLuz()
    {
        if (Mapa.Teste != null) return;
        bool hub = modo == "ds5hub" && ds5Estado.Ativo;
        if (!IsActive || !IsLoaded || fechou || emSaida || dentro || sobre != null || abrindo != null ||
            vivo != IntPtr.Zero || (!hub && (!ctl.Sony || !ctl.Ligado)) || ds5CorIdx == 0)
        {
            if (luzPendente != null) ReiniciarLuz();
            return;
        }
        var agora = DateTime.UtcNow;
        if (luzOcupada || agora < luzProxima) return;
        luzProxima = agora.AddMilliseconds(160);
        var pilha = Bateria.Agora;
        var escolha = DS5_CORES_HEX[ds5CorIdx];
        var hex = CorLed(escolha, escolha == "layout" ? CorDoLayout() : Calor.AMBAR, ds5Alerta,
                         hub ? ds5Estado.Bateria : pilha.Nivel, hub ? ds5Estado.Carregando : pilha.Carregando);
        // Duas leituras iguais evitam piscar ao passar rapidamente pelas capas.
        if (luzPendente != hex) { luzPendente = hex; return; }
        if (hex == luzEnviada) return;
        int geracao = luzGeracao;
        luzOcupada = true;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            bool ok = false;
            try { if (geracao == luzGeracao) ok = DS5Dongle.Cor(hex); }
            catch (Exception) { }
            if (Dispatcher.HasShutdownStarted) return;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                luzOcupada = false;
                if (geracao != luzGeracao) return;
                if (ok) luzEnviada = hex;
                else luzProxima = DateTime.UtcNow.AddSeconds(5);
            }));
        });
    }
    string ArquivoDS5 { get { return Path.Combine(Mapa.Teste ?? dir, "ds5dongle_config.txt"); } }
    bool SalvarDS5()
    {
        try
        {
            File.WriteAllLines(ArquivoDS5, new[] { "cor=" + DS5_CORES_HEX[ds5CorIdx],
                "gatilho=" + DS5_GAT_ID[ds5GatIdx], "autoBat=" + (ds5Alerta ? "1" : "0") });
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
    void MostrarSinalDS5()
    {
        bool en = Idioma.Qual == "en";
        var s = ds5Estado;
        string texto = !s.Presente ? (en ? "Connect a DualSense via USB-C or DS5Dongle" :
            "Conecte o DualSense por USB-C ou DS5Dongle") : !s.Ativo ?
            (en ? "Waiting for controller" : "Aguardando o controle") :
            (en ? "Battery " : "Bateria ") + s.Bateria + "%" +
            (s.Carregando ? (en ? " (charging)" : " (carregando)") : "") +
            "   ·   L3 " + s.DriftL + "%   ·   R3 " + s.DriftR + "%";
        if (!string.IsNullOrEmpty(s.Firmware)) texto += "   ·   " + s.Firmware;
        ds5Texto.Text = texto + (string.IsNullOrEmpty(ds5Aviso) ? "" : "\n" + ds5Aviso);
    }
    void LerPreferenciasDS5()
    {
        try
        {
            if (File.Exists(ArquivoDS5))
                foreach (string l in File.ReadAllLines(ArquivoDS5))
                {
                    if (l.StartsWith("cor=")) ds5CorIdx = Math.Max(0, Array.IndexOf(DS5_CORES_HEX, l.Substring(4)));
                    if (l.StartsWith("gatilho=")) ds5GatIdx = Math.Max(0, Array.IndexOf(DS5_GAT_ID, l.Substring(8)));
                    if (l.StartsWith("autoBat=")) ds5Alerta = l != "autoBat=0";
                }
        }
        catch (IOException) {}
        catch (UnauthorizedAccessException) {}
    }
    void IniciarPainelDS5()
    {
        ds5Estado = new DS5Dongle.Status();
        ds5Timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
        ds5Timer.Tick += LerPainelDS5;
        ds5Timer.Start();
    }
    void LerPainelDS5(object sender, EventArgs args)
    {
        if (modo != "ds5hub" || !IsLoaded && Mapa.Teste == null)
        {
            ds5Timer.Stop();
            ds5Timer = null;
            return;
        }
        if (ds5Lendo || Mapa.Teste != null) return;
        ds5Lendo = true;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            DS5Dongle.Status novo;
            try { novo = DS5Dongle.Ler(); }
            catch (Exception) { novo = new DS5Dongle.Status(); }
            Dispatcher.BeginInvoke(new Action(() =>
            {
                ds5Lendo = false;
                if (modo != "ds5hub" || ds5Timer != sender || !IsLoaded) return;
                bool reconectou = novo.Ativo && !ds5Estado.Ativo;
                ds5Estado = novo;
                MostrarSinalDS5();
                if (!novo.Ativo) return;
                if (reconectou) ReiniciarLuz();
                if (reconectou && ds5GatIdx != 0) DS5Dongle.Gatilho(DS5_GAT_ID[ds5GatIdx]);
            }));
        });
    }
}
