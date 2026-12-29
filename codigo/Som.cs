// O som acompanha a tela: TV em uso, som na TV; saiu da TV, volta para a saida de antes.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

static partial class Audio
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class Enumerador
    {
    }
    [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
    class Politica
    {
    }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEnumerador
    {
        [PreserveSig]
        int EnumAudioEndpoints(int fluxo, int estado, out IColecao c);
        [PreserveSig]
        int GetDefaultAudioEndpoint(int fluxo, int papel, out IAparelho a);
    }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IColecao
    {
        [PreserveSig]
        int GetCount(out uint n);
        [PreserveSig]
        int Item(uint i, out IAparelho a);
    }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAparelho
    {
        [PreserveSig]
        int Activate(ref Guid g, int c, IntPtr p, out IntPtr o);
        [PreserveSig]
        int OpenPropertyStore(int m, out IntPtr p);
        [PreserveSig]
        int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig]
        int GetState(out int e);
    }
    // Interface interna do Windows (a mesma que os programas de trocar som usam). So a penultima funcao e
    // chamada; as outras guardam lugar.
    [ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPolitica
    {
        void a();
        [PreserveSig]
        int GetFormato([MarshalAs(UnmanagedType.LPWStr)] string id, int padrao, out IntPtr f);
        void c();
        [PreserveSig]
        int SetFormato([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr f, IntPtr mistura);
        void e();
        void f();
        void g();
        void h();
        void i();
        void j();
        [PreserveSig]
        int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int papel);
        void k();
    }

    static string Id(IAparelho a)
    {
        string s;
        return a.GetId(out s) == 0 ? s : null;
    }
    // Saidas de som ligadas agora: codigo -> nome.
    public static Dictionary<string, string> Ativas()
    {
        var r = new Dictionary<string, string>();
        var e = (IEnumerador) new Enumerador();
        IColecao c = null;
        try
        {
            uint n;
            if (e.EnumAudioEndpoints(0, 1, out c) != 0 || c.GetCount(out n) != 0)
                return r;
            for (uint i = 0; i < n; i++)
            {
                IAparelho a;
                if (c.Item(i, out a) != 0)
                    continue;
                var id = Id(a);
                Marshal.ReleaseComObject(a);
                if (id != null)
                    r[id] = Nome(id);
            }
        }
        finally
        {
            if (c != null)
                Marshal.ReleaseComObject(c);
            Marshal.ReleaseComObject(e);
        }
        return r;
    }
    public static string Nome(string id)
    {
        var k = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render\" +
                id.Substring(id.LastIndexOf('.') + 1) + @"\Properties";
        return ((Registry.GetValue(k, "{a45c254e-df1c-4efd-8020-67d146a850e0},2", null) as string) ?? "")
            .Trim();
    }
    public static string Aparelho(string id)
    {
        var k = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render\" +
                id.Substring(id.LastIndexOf('.') + 1) + @"\Properties";
        return ((Registry.GetValue(k, "{b3f8fa53-0004-438e-9003-51a46e139bfc},6", null) as string) ?? "")
            .Trim();
    }
    public static string Padrao()
    {
        var e = (IEnumerador) new Enumerador();
        IAparelho a = null;
        try
        {
            return e.GetDefaultAudioEndpoint(0, 1, out a) == 0 ? Id(a) : null;
        }
        finally
        {
            if (a != null)
                Marshal.ReleaseComObject(a);
            Marshal.ReleaseComObject(e);
        }
    }
    // Volume do Windows na saida em uso.
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVolume
    {
        void a();
        void b();
        void c();
        void d();
        [PreserveSig]
        int SetNivel(float v, ref Guid g);
        void e();
        [PreserveSig]
        int GetNivel(out float v);
        void f();
        void g();
        void h();
        void i();
        [PreserveSig]
        int SetMudo([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid g);
        [PreserveSig]
        int GetMudo([MarshalAs(UnmanagedType.Bool)] out bool m);
    }
    static T NoVolume<T>(T sem, Func<IVolume, T> f, int fluxo = 0)
    {
        IEnumerador e = null;
        IAparelho a = null;
        object o = null;
        try
        {
            e = (IEnumerador) new Enumerador();
            if (e.GetDefaultAudioEndpoint(fluxo, 1, out a) != 0)
                return sem;
            var g = typeof(IVolume).GUID;
            IntPtr p;
            if (a.Activate(ref g, 23, IntPtr.Zero, out p) != 0)
                return sem;
            o = Marshal.GetObjectForIUnknown(p);
            Marshal.Release(p);
            return f((IVolume)o);
        }
        catch (COMException)
        {
            return sem;
        }
        finally
        {
            foreach (var x in new[] { o, a, e })
                if (x != null)
                    Marshal.ReleaseComObject(x);
        }
    }
    public static int Volume()
    {
        return NoVolume(-1, v =>
                            {
                                float n;
                                return v.GetNivel(out n) == 0 ? (int)Math.Round(n * 100) : -1;
                            });
    } // -1 = sem saida de som
    public static bool Volume(int n)
    {
        return NoVolume(false, v =>
                               {
                                   var g = Guid.Empty;
                                   return v.SetNivel(Math.Max(0, Math.Min(100, n)) / 100f, ref g) == 0;
                               });
    }
    public static bool Mudo()
    {
        return NoVolume(false, v =>
                               {
                                   bool m;
                                   return v.GetMudo(out m) == 0 && m;
                               });
    }
    public static bool Mudo(bool m)
    {
        return NoVolume(false, v =>
                               {
                                   var g = Guid.Empty;
                                   return v.SetMudo(m, ref g) >= 0;
                               });
    }
    // ---- Tipo de som: quantas caixas e a qualidade. So aparece o que a saida aceita de verdade.
    [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ICliente
    {
        void a();
        void b();
        void c();
        void d();
        [PreserveSig]
        int Aceita(int modo, IntPtr f, IntPtr perto);
    }
    public class Formato
    {
        public int Canais, Hz, Bits, Caixa;
        public string Som
        {
            get {
                return Canais == 8   ? "Surround 7.1"
                       : Canais == 6 ? "Surround 5.1"
                       : Canais == 1 ? "Mono"
                                     : "Estéreo";
            }
        }
        public string Nivel
        {
            get {
                return Bits + " bits, " +
                       (Hz % 1000 == 0 ? (Hz / 1000).ToString() : (Hz / 1000.0).ToString("0.0")) + " kHz";
            }
        }
        public bool Igual(Formato f)
        {
            return f != null && f.Canais == Canais && f.Hz == Hz && f.Bits == Bits;
        }
    }
    static readonly Guid PCM = new Guid("00000001-0000-0010-8000-00aa00389b71");
    static IntPtr Escrever(Formato f)
    {
        var p = Marshal.AllocCoTaskMem(40);
        int bloco = f.Canais * f.Caixa / 8;
        Marshal.WriteInt16(p, 0, unchecked((short)0xFFFE));
        Marshal.WriteInt16(p, 2, (short)f.Canais);
        Marshal.WriteInt32(p, 4, f.Hz);
        Marshal.WriteInt32(p, 8, f.Hz * bloco);
        Marshal.WriteInt16(p, 12, (short)bloco);
        Marshal.WriteInt16(p, 14, (short)f.Caixa);
        Marshal.WriteInt16(p, 16, 22);
        Marshal.WriteInt16(p, 18, (short)f.Bits);
        Marshal.WriteInt32(p, 20, f.Canais == 8 ? 0x63F : f.Canais == 6 ? 0x3F : f.Canais == 1 ? 4 : 3);
        Marshal.Copy(PCM.ToByteArray(), 0, new IntPtr(p.ToInt64() + 24), 16);
        return p;
    }
    static Formato Ler(IntPtr p)
    {
        var f = new Formato { Canais = Marshal.ReadInt16(p, 2), Hz = Marshal.ReadInt32(p, 4),
                              Caixa = Marshal.ReadInt16(p, 14) };
        f.Bits = (ushort)Marshal.ReadInt16(p, 0) == 0xFFFE ? Marshal.ReadInt16(p, 18) : f.Caixa;
        return f;
    }
    public static Formato EmUso(string id)
    {
        if (id == null)
            return null;
        IPolitica p = null;
        try
        {
            p = (IPolitica) new Politica();
            IntPtr f;
            if (p.GetFormato(id, 0, out f) != 0 || f == IntPtr.Zero)
                return null;
            var r = Ler(f);
            Marshal.FreeCoTaskMem(f);
            return r;
        }
        catch (COMException)
        {
            return null;
        }
        finally
        {
            if (p != null)
                Marshal.ReleaseComObject(p);
        }
    }
    public static List<Formato> Aceitos()
    {
        var l = new List<Formato>();
        IEnumerador e = null;
        IAparelho a = null;
        object o = null;
        try
        {
            e = (IEnumerador) new Enumerador();
            if (e.GetDefaultAudioEndpoint(0, 1, out a) != 0)
                return l;
            var g = typeof(ICliente).GUID;
            IntPtr p;
            if (a.Activate(ref g, 23, IntPtr.Zero, out p) != 0)
                return l;
            o = Marshal.GetObjectForIUnknown(p);
            Marshal.Release(p);
            var c = (ICliente)o;
            foreach (var n in new[] { 2, 6, 8 })
                foreach (var hz in new[] { 44100, 48000, 96000, 192000 })
                    foreach (var b in new[] { new[] { 16, 16 }, new[] { 24, 24 }, new[] { 24, 32 } })
                    {
                        var f = new Formato { Canais = n, Hz = hz, Bits = b[0], Caixa = b[1] };
                        if (l.Any(x => x.Igual(f)))
                            continue;
                        var q = Escrever(f);
                        try
                        {
                            if (c.Aceita(1, q, IntPtr.Zero) == 0)
                                l.Add(f);
                        }
                        finally
                        {
                            Marshal.FreeCoTaskMem(q);
                        }
                    }
        }
        catch (COMException)
        {
        }
        finally
        {
            foreach (var x in new[] { o, a, e })
                if (x != null)
                    Marshal.ReleaseComObject(x);
        }
        return l;
    }
    // Troca e confere; se o Windows nao aceitou, volta para o que era.
    public static bool Usar(string id, Formato f)
    {
        var antes = EmUso(id);
        if (antes == null)
            return false;
        Por(id, f);
        if (f.Igual(EmUso(id)))
            return true;
        Por(id, antes);
        return false;
    }
    static void Por(string id, Formato f)
    {
        IPolitica p = null;
        var a = Escrever(f);
        var b = Escrever(f);
        try
        {
            p = (IPolitica) new Politica();
            p.SetFormato(id, a, b);
        }
        catch (COMException)
        {
        }
        finally
        {
            Marshal.FreeCoTaskMem(a);
            Marshal.FreeCoTaskMem(b);
            if (p != null)
                Marshal.ReleaseComObject(p);
        }
    }
    // Jogos, videos e musica. Chamadas de voz (Discord) usam outra escolha do Windows e ficam como estao.
    public static bool Usar(string id)
    {
        var p = (IPolitica) new Politica();
        try
        {
            return p.SetDefaultEndpoint(id, 0) == 0 & p.SetDefaultEndpoint(id, 1) == 0;
        }
        finally
        {
            Marshal.ReleaseComObject(p);
        }
    }
}

class Som
{
    readonly Func<Dictionary<string, string>> ativas;
    readonly Func<string> padrao;
    readonly Func<string, bool> usar;
    readonly Func<string, string> monitor;
    readonly Action<string> log;
    string tela, antes, tv, ultimo, fora, fora2;
    int falta;
    public string Onde
    {
        get {
            return tela;
        }
    }
    // A saida de antes tambem fica num arquivo: se o app ou o PC reiniciar com a TV ligada, o som ainda sabe
    // para onde voltar.
    public string Arq;
    string Lida()
    {
        try
        {
            var s = Arq != null && File.Exists(Arq) ? File.ReadAllText(Arq).Trim() : "";
            return s == "" ? null : s;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
    void Lembrar(string s)
    {
        if (Arq == null)
            return;
        try
        {
            if (s == null)
                File.Delete(Arq);
            else
                File.WriteAllText(Arq, s);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    const int ESPERA = 30; // a saida de som da TV demora alguns segundos para aparecer
    public Som(Func<Dictionary<string, string>> a, Func<string> p, Func<string, bool> u,
               Func<string, string> m, Action<string> l)
    {
        ativas = a;
        padrao = p;
        usar = u;
        monitor = m;
        log = l;
    }

    // Uma vez por segundo. Devolve um aviso para mostrar, ou null.
    public string Passo(string agora, bool ligado)
    {
        if (agora == null)
            return null;
        // Ao ligar a TV, o Windows pode passar o som para ela antes do app perceber. Guarda as duas ultimas
        // saidas de fora dela para saber para onde voltar.
        if (ligado && agora != Tela.TV && (agora == tela || tela == null) && falta == 0)
        {
            var pf = padrao();
            if (pf != null && pf != fora)
            {
                fora2 = fora;
                fora = pf;
            }
        }
        if (agora != tela)
        {
            if (tela == Tela.TV)
            {
                falta = 0;
                if (ligado && antes != null && ultimo == tv)
                    falta = -ESPERA;
                else
                {
                    antes = null;
                    Lembrar(null);
                }
            }
            else if (tela == null && agora != Tela.TV && ligado && (antes = Lida()) != null)
                falta = -ESPERA; // se o usuario escolheu outra saida enquanto usava a TV, respeita
            tela = agora;
            if (agora == Tela.TV)
            {
                falta = ligado ? ESPERA : 0;
                tv = ultimo = null;
            }
        }
        if (!ligado)
        {
            falta = 0;
            if (antes != null)
                Lembrar(null);
            antes = null;
            tv = null;
            return null;
        }
        if (falta > 0)
        { // indo para a TV
            falta--;
            var nome = monitor(Tela.TV);
            var a = ativas();
            var id =
                string.IsNullOrEmpty(nome)
                    ? null
                    : a.Where(x => string.Equals(x.Value, nome.Trim(), StringComparison.OrdinalIgnoreCase))
                          .Select(x => x.Key)
                          .FirstOrDefault();
            if (id == null)
            {
                if (falta > 0)
                    return null;
                log("SOM: nao achei a saida de som da TV");
                return "Não achei a saída de som d" + Tela.Frase(Tela.TV) + ". O som ficou onde estava.";
            }
            falta = 0;
            tv = id;
            var p = padrao();
            if (p != id && antes == null)
                Lembrar(antes = p);
            else if (p == id && antes == null)
            {
                antes = Lida();
                if (antes == null)
                {
                    antes = fora != id ? fora : fora2;
                    if (antes != null)
                        Lembrar(antes);
                }
            }
            if (antes == id)
                antes = null;
            bool ok = p == id || usar(id);
            ultimo = padrao();
            log("SOM: na TV: " + (ok ? "ok" : "FALHOU"));
            return ok ? null : "Não consegui passar o som para " + Tela.Frase(Tela.TV) + ".";
        }
        if (falta < 0)
        { // saindo da TV: a saida de antes pode demorar a responder
            falta++;
            if (ativas().ContainsKey(antes))
            {
                bool ok = padrao() == antes || usar(antes);
                log("SOM: de volta para " + Audio.Nome(antes) + ": " + (ok ? "ok" : "FALHOU"));
                falta = 0;
                antes = null;
                Lembrar(null);
            }
            else if (falta == 0)
            {
                log("SOM: a saida de antes nao esta ligada");
                antes = null;
                Lembrar(null);
            }
            return null;
        }
        if (tela == Tela.TV && tv != null)
        {
            var p = padrao();
            if (p != null && ativas().ContainsKey(tv))
                ultimo = p;
        }
        return null;
    }
}
