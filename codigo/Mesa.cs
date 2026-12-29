// Mesa de som: o volume de cada programa e a troca de saida e de microfone, pelos caminhos do proprio Windows
// (os mesmos do Misturador de volume).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

static partial class Audio
{
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISessoes
    {
        void a();
        void b();
        [PreserveSig]
        int Lista(out ILista l);
    }
    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ILista
    {
        [PreserveSig]
        int Quantas(out int n);
        [PreserveSig]
        int Uma(int i, out ISessao s);
    }
    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISessao
    {
        [PreserveSig]
        int Estado(out int e);
        void b();
        void c();
        void d();
        void e();
        void f();
        void g();
        void h();
        void i();
        void j();
        void k();
        [PreserveSig]
        int Processo(out uint p);
        [PreserveSig]
        int DoWindows();
        void n();
    }
    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IUm
    {
        [PreserveSig]
        int Por(float v, ref Guid g);
        [PreserveSig]
        int Ver(out float v);
        [PreserveSig]
        int PorMudo([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid g);
        [PreserveSig]
        int VerMudo([MarshalAs(UnmanagedType.Bool)] out bool m);
    }

    // Um programa que faz som. Alguns abrem varias saidas ao mesmo tempo: todas andam juntas.
    public class Canal
    {
        public string Exe, Nome;
        public uint Pid;
        public int Volume;
        public bool Mudo, Toca, Jogo;
    }
    static void Sessoes(Action<uint, bool, int, IUm> f)
    {
        IEnumerador e = null;
        IAparelho a = null;
        object o = null;
        ILista l = null;
        try
        {
            e = (IEnumerador) new Enumerador();
            if (e.GetDefaultAudioEndpoint(0, 1, out a) != 0)
                return;
            var g = typeof(ISessoes).GUID;
            IntPtr p;
            if (a.Activate(ref g, 23, IntPtr.Zero, out p) != 0)
                return;
            o = Marshal.GetObjectForIUnknown(p);
            Marshal.Release(p);
            int n;
            if (((ISessoes)o).Lista(out l) != 0 || l.Quantas(out n) != 0)
                return;
            for (int i = 0; i < n; i++)
            {
                ISessao s;
                if (l.Uma(i, out s) != 0)
                    continue;
                try
                {
                    int est;
                    uint pid;
                    if (s.Estado(out est) != 0 || est == 2)
                        continue;
                    s.Processo(out pid);
                    f(pid, s.DoWindows() == 0, est, (IUm)s);
                }
                catch (InvalidCastException)
                {
                }
                finally
                {
                    Marshal.ReleaseComObject(s);
                }
            }
        }
        catch (COMException)
        {
        }
        finally
        {
            foreach (var x in new[] { l, o, a, e })
                if (x != null)
                    Marshal.ReleaseComObject(x);
        }
    }
    static string ExeDe(uint pid, bool win)
    {
        if (win || pid == 0)
            return "*";
        var c = Vigia.Caminho(pid);
        return c == null ? null : Path.GetFileNameWithoutExtension(c);
    }
    static string Bonito(uint pid, string exe)
    {
        if (exe == "*")
            return "Sons do Windows";
        var certo = Espaco.Certo(exe);
        if (certo != null)
            return certo;
        try
        {
            var c = Vigia.Caminho(pid);
            var d = c == null ? "" : (FileVersionInfo.GetVersionInfo(c).FileDescription ?? "").Trim();
            return d.Length > 1 && d.Length < 40 ? d : exe;
        }
        catch (IOException)
        {
            return exe;
        }
    }
    public static List<Canal> Canais()
    {
        var r = new List<Canal>();
        Sessoes((pid, win, est, v) =>
                {
                    var x = ExeDe(pid, win);
                    if (x == null)
                        return;
                    float n;
                    bool m;
                    v.Ver(out n);
                    v.VerMudo(out m);
                    var c =
                        r.FirstOrDefault(y => string.Equals(y.Exe, x, StringComparison.OrdinalIgnoreCase));
                    if (c == null)
                        r.Add(c = new Canal { Exe = x, Pid = pid, Nome = Bonito(pid, x),
                                              Volume = (int)Math.Round(n * 100), Mudo = m });
                    c.Toca |= est == 1;
                });
        return r;
    }
    // Na ordem em que a pessoa procura: o jogo, quem esta tocando agora, e por ultimo os avisos do Windows.
    public static List<Canal> Mesa(string titulo = null, Func<string, bool> doJogo = null)
    {
        var l =
            Canais().Where(c => !c.Exe.StartsWith("TelaJogos", StringComparison.OrdinalIgnoreCase)).ToList();
        foreach (var c in l)
            if (doJogo != null && doJogo(c.Exe))
            {
                c.Nome = titulo;
                c.Jogo = true;
            }
        return l.OrderByDescending(c => c.Jogo)
            .ThenBy(c => c.Exe == "*")
            .ThenByDescending(c => c.Toca)
            .ThenBy(c => c.Nome, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
    // O icone do proprio programa.
    public static System.Windows.Media.Imaging.BitmapSource Figura(Canal c)
    {
        if (c.Exe == "*")
            return null;
        try
        {
            var p = Vigia.Caminho(c.Pid);
            return p == null ? null : Atalho.Figura(p);
        }
        catch (Exception)
        {
            return null;
        }
    }
    public static void Por(Canal c, int v)
    {
        c.Volume = Math.Max(0, Math.Min(100, v));
        if (c.Volume > 0)
            c.Mudo = false;
        Canal1(c.Exe, c.Volume, c.Mudo);
    }
    public static void Calar(Canal c)
    {
        c.Mudo = !c.Mudo;
        Canal1(c.Exe, c.Volume, c.Mudo);
    }
    public static void Canal1(string exe, int vol, bool mudo)
    {
        Sessoes((pid, win, est, v) =>
                {
                    if (!string.Equals(ExeDe(pid, win), exe, StringComparison.OrdinalIgnoreCase))
                        return;
                    var g = Guid.Empty;
                    v.Por(Math.Max(0, Math.Min(100, vol)) / 100f, ref g);
                    v.PorMudo(mudo, ref g);
                });
    }
    public static Canal CanalDe(string exe)
    {
        return Canais().FirstOrDefault(c => string.Equals(c.Exe, exe, StringComparison.OrdinalIgnoreCase));
    }
    public static int AjustarApp(string exe, int delta)
    {
        var c = CanalDe(exe);
        if (c == null)
            return -1;
        Por(c, c.Volume + delta);
        return c.Volume;
    }

    // ---- Saidas (0) e microfones (1)
    public class Ponto
    {
        public string Id, Nome, Nota;
    }
    static string Prop(string id, int fluxo, string qual)
    {
        return ((Registry.GetValue(
                    @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\" +
                        (fluxo == 0 ? "Render" : "Capture") + "\\" + id.Substring(id.LastIndexOf('.') + 1) +
                        @"\Properties",
                    qual, null) as string) ??
                "")
            .Trim();
    }
    static Ponto PontoDe(string id, int fluxo)
    {
        return new Ponto { Id = id, Nome = Prop(id, fluxo, "{a45c254e-df1c-4efd-8020-67d146a850e0},2"),
                           Nota = Prop(id, fluxo, "{b3f8fa53-0004-438e-9003-51a46e139bfc},6") };
    }
    public static List<Ponto> Pontos(int fluxo)
    {
        var r = new List<Ponto>();
        IEnumerador e = null;
        IColecao c = null;
        try
        {
            e = (IEnumerador) new Enumerador();
            uint n;
            if (e.EnumAudioEndpoints(fluxo, 1, out c) != 0 || c.GetCount(out n) != 0)
                return r;
            for (uint i = 0; i < n; i++)
            {
                IAparelho a;
                if (c.Item(i, out a) != 0)
                    continue;
                var id = Id(a);
                Marshal.ReleaseComObject(a);
                if (id != null)
                    r.Add(PontoDe(id, fluxo));
            }
        }
        catch (COMException)
        {
        }
        finally
        {
            if (c != null)
                Marshal.ReleaseComObject(c);
            if (e != null)
                Marshal.ReleaseComObject(e);
        }
        return r;
    }
    public static Ponto EmUso(int fluxo)
    {
        IEnumerador e = null;
        IAparelho a = null;
        try
        {
            e = (IEnumerador) new Enumerador();
            var id = e.GetDefaultAudioEndpoint(fluxo, 1, out a) == 0 ? Id(a) : null;
            return id == null ? null : PontoDe(id, fluxo);
        }
        catch (COMException)
        {
            return null;
        }
        finally
        {
            if (a != null)
                Marshal.ReleaseComObject(a);
            if (e != null)
                Marshal.ReleaseComObject(e);
        }
    }
    // A pessoa escolheu: vale para tudo, chamadas de voz tambem.
    public static bool Escolher(string id)
    {
        IPolitica p = null;
        try
        {
            p = (IPolitica) new Politica();
            return p.SetDefaultEndpoint(id, 0) == 0 & p.SetDefaultEndpoint(id, 1) == 0 &
                   p.SetDefaultEndpoint(id, 2) == 0;
        }
        catch (COMException)
        {
            return false;
        }
        finally
        {
            if (p != null)
                Marshal.ReleaseComObject(p);
        }
    }
    public static int MicVolume()
    {
        return NoVolume(-1,
                        v =>
                        {
                            float n;
                            return v.GetNivel(out n) == 0 ? (int)Math.Round(n * 100) : -1;
                        },
                        1);
    }
    public static bool MicVolume(int n)
    {
        return NoVolume(false,
                        v =>
                        {
                            var g = Guid.Empty;
                            return v.SetNivel(Math.Max(0, Math.Min(100, n)) / 100f, ref g) == 0;
                        },
                        1);
    }
    public static bool MicMudo()
    {
        return NoVolume(false,
                        v =>
                        {
                            bool m;
                            return v.GetMudo(out m) == 0 && m;
                        },
                        1);
    }
    public static bool MicMudo(bool m)
    {
        return NoVolume(false,
                        v =>
                        {
                            var g = Guid.Empty;
                            return v.SetMudo(m, ref g) >= 0;
                        },
                        1);
    }
}
