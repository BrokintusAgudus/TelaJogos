// Quadros criados pela propria placa de video, para o jogo onde nada pode entrar na pasta: antigo, fechado,
// do Xbox ou com outro mod. AMD: Fluid Motion Frames, pelo ADLX, que vem com o driver. NVIDIA RTX 40 e 50:
// Smooth Motion, pelo perfil do jogo no driver. Nenhum arquivo do jogo e tocado e nada e baixado. Nunca em
// jogo online: quem decide isso e o NivelConsole, antes de chegar aqui.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

static class NaPlaca
{
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr LoadLibraryEx(string f, IntPtr z, uint como);
    [DllImport("kernel32", CharSet = CharSet.Ansi)]
    static extern IntPtr GetProcAddress(IntPtr m, string n);
    [DllImport("kernel32")]
    static extern bool FreeLibrary(IntPtr m);
    const uint SO_SYSTEM32 = 0x800; // nunca procura a dll na pasta do app

    // Qual jogo cada placa aceita. so9 = so conhece DirectX 9; gl = so OpenGL, que o Smooth Motion nao
    // atende; bits = 64, 32 ou 0 quando o arquivo e fechado.
    public static bool Aceita(string fam, string placa, double driver, int bits, bool so9, bool gl = false)
    {
        if (so9)
            return false;
        if (fam == "amd")
            return true;
        if (gl)
            return false;
        var m = Regex.Match(placa ?? "", @"RTX *(\d{2})\d{2}", RegexOptions.IgnoreCase);
        if (fam != "rtx" || !m.Success || bits == 32)
            return false;
        int s = int.Parse(m.Groups[1].Value);
        return s >= 50 && driver >= 571.86 || s == 40 && driver >= 590.26;
    }
    // ---- O que a placa da pessoa responde agora. Lido uma vez.
    static bool? amd;
    static readonly object trava = new object();
    public static bool Tem(string fam)
    {
        if (Mapa.Teste != null)
            return false;
        if (fam != "amd")
            return fam == "rtx";
        lock (trava)
        {
            if (amd == null)
                amd = Amd.Ler() != null;
            return amd.Value;
        }
    }

    // ================= AMD
    // Ordem das funcoes conforme os cabecalhos publicos do ADLX (GPUOpen, MIT): ISystem.h, I3DSettings.h e
    // I3DSettings1.h.
    public static class Amd
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int VersaoFn(out ulong v);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int AbreFn(ulong v, out IntPtr sis);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int FechaFn();
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int Pega(IntPtr eu, out IntPtr o);
        [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Unicode)]
        delegate int Outra(IntPtr eu, [MarshalAs(UnmanagedType.LPWStr)] string nome, out IntPtr o);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int Solta(IntPtr eu);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int LeSim(IntPtr eu, out byte v);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int PoeSim(IntPtr eu, byte v);
        static T Fn<T>(IntPtr o, int i)
            where T : class
        {
            return Marshal.GetDelegateForFunctionPointer(
                Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), i * IntPtr.Size), typeof(T)) as T;
        }
        static T Exp<T>(IntPtr m, string n)
            where T : class
        {
            var p = GetProcAddress(m, n);
            return p == IntPtr.Zero ? null : Marshal.GetDelegateForFunctionPointer(p, typeof(T)) as T;
        }
        static void Largar(IntPtr o)
        {
            if (o != IntPtr.Zero)
                Fn<Solta>(o, 1)(o);
        }
        public const int S_3D = 7, S_OUTRA = 2, C_FLUIDO = 17, F_TEM = 3, F_LIGADO = 4, F_LIGA = 5;
        // null = esta placa ou este driver nao tem. Com quer, muda e confere.
        static bool? Falar(bool? quer)
        {
            var m =
                LoadLibraryEx(IntPtr.Size == 8 ? "amdadlx64.dll" : "amdadlx32.dll", IntPtr.Zero, SO_SYSTEM32);
            if (m == IntPtr.Zero)
                return null;
            FechaFn fecha = null;
            bool abriu = false;
            IntPtr sis;
            try
            {
                var ver = Exp<VersaoFn>(m, "ADLXQueryFullVersion");
                var abre = Exp<AbreFn>(m, "ADLXInitialize");
                fecha = Exp<FechaFn>(m, "ADLXTerminate");
                ulong v;
                if (ver == null || abre == null || fecha == null || ver(out v) != 0 ||
                    abre(v, out sis) != 0 || sis == IntPtr.Zero)
                    return null;
                abriu = true;
                return Conversar(sis, quer);
            }
            finally
            {
                if (abriu)
                    fecha();
                FreeLibrary(m);
            }
        }
        static bool? Conversar(IntPtr sis, bool? quer)
        {
            IntPtr s0 = IntPtr.Zero, s1 = IntPtr.Zero, fl = IntPtr.Zero;
            try
            {
                if (Fn<Pega>(sis, S_3D)(sis, out s0) != 0 || s0 == IntPtr.Zero ||
                    Fn<Outra>(s0, S_OUTRA)(s0, "IADLX3DSettingsServices1", out s1) != 0 ||
                    s1 == IntPtr.Zero || Fn<Pega>(s1, C_FLUIDO)(s1, out fl) != 0 || fl == IntPtr.Zero)
                    return null;
                byte b;
                if (Fn<LeSim>(fl, F_TEM)(fl, out b) != 0 || b == 0)
                    return null;
                if (quer != null && Fn<PoeSim>(fl, F_LIGA)(fl, (byte)(quer.Value ? 1 : 0)) > 2)
                    throw new IOException("o driver da AMD recusou");
                return Fn<LeSim>(fl, F_LIGADO)(fl, out b) == 0 ? (bool?)(b != 0) : null;
            }
            finally
            {
                Largar(fl);
                Largar(s1);
                Largar(s0);
            }
        }
        // Um driver de mentira, com as tabelas na mesma ordem dos cabecalhos: prova o caminho inteiro das
        // chamadas sem ter a placa.
        public static bool Provar()
        {
            var guarda = new List<object>();
            var mem = new List<IntPtr>();
            bool lig = false, tem = true;
            int soltos = 0, dados = 0;
            Func<int, Dictionary<int, Delegate>, IntPtr> obj = (n, fs) =>
            {
                var tab = Marshal.AllocHGlobal(n * IntPtr.Size);
                var o = Marshal.AllocHGlobal(IntPtr.Size);
                mem.Add(tab);
                mem.Add(o);
                for (int i = 0; i < n; i++)
                    Marshal.WriteIntPtr(tab, i * IntPtr.Size, IntPtr.Zero);
                foreach (var x in fs)
                {
                    guarda.Add(x.Value);
                    Marshal.WriteIntPtr(tab, x.Key * IntPtr.Size,
                                        Marshal.GetFunctionPointerForDelegate(x.Value));
                }
                Marshal.WriteIntPtr(o, tab);
                return o;
            };
            try
            {
                Solta sol = e =>
                {
                    soltos++;
                    return 0;
                };
                LeSim le1 =
                          (IntPtr e, out byte v) =>
                {
                    v = (byte)(tem ? 1 : 0);
                    return 0;
                },
                      le2 = (IntPtr e, out byte v) =>
                {
                    v = (byte)(lig ? 1 : 0);
                    return 0;
                };
                PoeSim poe = (e, v) =>
                {
                    lig = v != 0;
                    return 0;
                };
                var fl = obj(6, new Dictionary<int, Delegate> {
                    { 1, sol }, { F_TEM, le1 }, { F_LIGADO, le2 }, { F_LIGA, poe }
                });
                Pega pf = (IntPtr e, out IntPtr o) =>
                {
                    o = fl;
                    dados++;
                    return 0;
                };
                var s1 = obj(18, new Dictionary<int, Delegate> { { 1, sol }, { C_FLUIDO, pf } });
                Outra qi = (IntPtr e, string n, out IntPtr o) =>
                {
                    bool ok = n == "IADLX3DSettingsServices1";
                    o = ok ? s1 : IntPtr.Zero;
                    if (ok)
                        dados++;
                    return ok ? 0 : 6;
                };
                var s0 = obj(17, new Dictionary<int, Delegate> { { 1, sol }, { S_OUTRA, qi } });
                Pega p3 = (IntPtr e, out IntPtr o) =>
                {
                    o = s0;
                    dados++;
                    return 0;
                };
                var sis = obj(12, new Dictionary<int, Delegate> { { S_3D, p3 } });
                bool a = Conversar(sis, null) == false, b = Conversar(sis, true) == true && lig,
                     c = Conversar(sis, false) == false && !lig;
                tem = false;
                bool d = Conversar(sis, true) == null && !lig;
                return a && b && c && d && soltos == dados && dados == 12;
            }
            finally
            {
                foreach (var p in mem)
                    Marshal.FreeHGlobal(p);
                GC.KeepAlive(guarda);
            }
        }
        public static Func<bool?, bool?> Linha = Falar; // os testes trocam por uma placa de mentira
        public static bool? Ler()
        {
            try
            {
                return Linha(null);
            }
            catch (Exception)
            {
                return null;
            }
        }
        public static bool Por(bool v)
        {
            return Linha(v) == v;
        }

        // Vale para o PC inteiro, entao so fica ligado durante a partida. O que era antes fica anotado no
        // disco: se a luz cair, volta na proxima abertura.
        static string Arq(string dir)
        {
            return Path.Combine(Mapa.Teste ?? dir, "nivel", "_amd_antes.txt");
        }
        static readonly object vez = new object();
        public static bool Comecou(string dir)
        {
            lock (vez)
            {
                if (File.Exists(Arq(dir)))
                    return true;
                var a = Ler();
                if (a == null)
                    return false;
                if (a.Value)
                    return true;
                Directory.CreateDirectory(Path.GetDirectoryName(Arq(dir)));
                File.WriteAllText(Arq(dir), "desligado");
                if (Por(true))
                    return true;
                File.Delete(Arq(dir));
                return false;
            }
        }
        public static bool Acabou(string dir)
        {
            lock (vez)
            {
                if (!File.Exists(Arq(dir)))
                    return true;
                if (!Por(false))
                    return false;
                File.Delete(Arq(dir));
                return true;
            }
        }
    }

    // ================= NVIDIA
    // Estruturas e numeros conforme a NVAPI publica (NVIDIA/nvapi, MIT).
    public static class Nv
    {
        public const uint LIGA = 0xB0D384C0;
        const string PERFIL = "TelaJogos - ";
        const int TEXTO = 4096, VALOR = 4100, OPCAO = 4 + TEXTO + 4 * 5 + VALOR * 2,
                  JOGO = 8 + TEXTO * 4 + 4 + TEXTO, FICHA = 4 + TEXTO + 4 * 4;
        [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface",
                   CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern IntPtr Q64(uint id);
        [DllImport("nvapi.dll", EntryPoint = "nvapi_QueryInterface",
                   CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern IntPtr Q32(uint id);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int F0();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int F1(IntPtr s);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int FS(out IntPtr s);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int F2(IntPtr s, IntPtr p);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int FAcha(IntPtr s, IntPtr nome, out IntPtr p, IntPtr app);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int FNome(IntPtr s, IntPtr nome, out IntPtr p);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int F3(IntPtr s, IntPtr p, IntPtr x);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int F5(IntPtr s, IntPtr p, IntPtr x, uint a, uint b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int FLe2(IntPtr s, IntPtr p, uint id, IntPtr x, ref uint a);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int FLe(IntPtr s, IntPtr p, uint id, IntPtr x);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int FTira(IntPtr s, IntPtr p, uint id);
        static T Fn<T>(uint id)
            where T : class
        {
            var p = IntPtr.Size == 8 ? Q64(id) : Q32(id);
            if (p == IntPtr.Zero)
                throw new IOException("driver da NVIDIA sem esta funcao");
            return Marshal.GetDelegateForFunctionPointer(p, typeof(T)) as T;
        }
        static bool Ha(uint id)
        {
            return (IntPtr.Size == 8 ? Q64(id) : Q32(id)) != IntPtr.Zero;
        }
        // O Smooth Motion nao esta na lista publica da NVAPI: so os comandos novos o aceitam, os mesmos que o
        // NVIDIA Profile Inspector (Orbmu2k, MIT) usa. Sem eles, tenta o publico.
        static int LerOpcao(IntPtr s, IntPtr p, IntPtr x)
        {
            uint a = 0;
            return Ha(0xEA99498D) ? Fn<FLe2>(0xEA99498D)(s, p, LIGA, x, ref a)
                                  : Fn<FLe>(0x73bf8338)(s, p, LIGA, x);
        }
        static int PorOpcao(IntPtr s, IntPtr p, IntPtr x)
        {
            return Ha(0x8A2CF5F5) ? Fn<F5>(0x8A2CF5F5)(s, p, x, 0, 0) : Fn<F3>(0x577dd202)(s, p, x);
        }
        static void Certo(int r, string que)
        {
            if (r != 0)
                throw new IOException("driver da NVIDIA: " + que + " " + r);
        }
        static IntPtr Caixa(int tam, int versao, List<IntPtr> l)
        {
            var p = Marshal.AllocHGlobal(tam);
            l.Add(p);
            Marshal.Copy(new byte[tam], 0, p, tam);
            if (versao > 0)
                Marshal.WriteInt32(p, tam | versao << 16);
            return p;
        }
        static void Letras(IntPtr p, int onde, string s)
        {
            var b = Encoding.Unicode.GetBytes(s.Length > 2000 ? s.Substring(0, 2000) : s);
            Marshal.Copy(b, 0, IntPtr.Add(p, onde), b.Length);
        }
        static T Sessao<T>(Func<IntPtr, List<IntPtr>, T> f)
        {
            lock (trava)
            {
                var l = new List<IntPtr>();
                IntPtr s = IntPtr.Zero;
                Certo(Fn<F0>(0x0150e828)(), "abrir");
                try
                {
                    Certo(Fn<FS>(0x0694d52e)(out s), "sessao");
                    Certo(Fn<F1>(0x375dbd6b)(s), "ler");
                    return f(s, l);
                }
                finally
                {
                    if (s != IntPtr.Zero)
                        Fn<F1>(0xdad9cff8)(s);
                    foreach (var p in l)
                        Marshal.FreeHGlobal(p);
                    Fn<F0>(0xd22bdd7e)();
                }
            }
        }
        static IntPtr Do(IntPtr s, string exe, List<IntPtr> l)
        {
            var n = Caixa(TEXTO, 0, l);
            Letras(n, 0, exe.ToLowerInvariant());
            IntPtr p;
            int r = Fn<FAcha>(0xeee566b2)(s, n, out p, Caixa(JOGO, 4, l));
            if (r == -166)
                return IntPtr.Zero;
            Certo(r, "achar o jogo");
            return p;
        }
        // "" = a pessoa nunca mexeu; senao o valor que esta gravado neste perfil.
        static string Valor(IntPtr s, IntPtr p, List<IntPtr> l)
        {
            var x = Caixa(OPCAO, 1, l);
            int r = LerOpcao(s, p, x);
            if (r == -160)
                return "";
            Certo(r, "ler o ajuste");
            return Marshal.ReadInt32(x, 4 + TEXTO + 8) != 0 || Marshal.ReadInt32(x, 4 + TEXTO + 12) != 0
                       ? ""
                       : ((uint)Marshal.ReadInt32(x, 4 + TEXTO + 20 + VALOR))
                             .ToString(CultureInfo.InvariantCulture);
        }
        static void Gravar(IntPtr s, IntPtr p, uint v, List<IntPtr> l)
        {
            var x = Caixa(OPCAO, 1, l);
            Marshal.WriteInt32(x, 4 + TEXTO, unchecked((int)LIGA));
            Marshal.WriteInt32(x, 4 + TEXTO + 20 + VALOR, (int)v);
            Certo(PorOpcao(s, p, x), "gravar o ajuste");
        }
        // Como esta: "sem" quando o driver nao conhece o jogo, ou o valor.
        public static string Ler(string exe)
        {
            return Sessao((s, l) =>
                          {
                              var p = Do(s, exe, l);
                              return p == IntPtr.Zero ? "sem" : Valor(s, p, l);
                          });
        }
        public static void Por(string exe)
        {
            Sessao((s, l) =>
                   {
                       var p = Do(s, exe, l);
                       if (p == IntPtr.Zero)
                       {
                           var f = Caixa(FICHA, 1, l);
                           Letras(f, 4, PERFIL + exe);
                           Marshal.WriteInt32(f, 4 + TEXTO, 1);
                           Certo(Fn<FCria>(0xcc176068)(s, f, out p), "criar o perfil");
                           var a = Caixa(JOGO, 4, l);
                           Letras(a, 8, exe.ToLowerInvariant());
                           Letras(a, 8 + TEXTO, exe);
                           Certo(Fn<F3>(0x4347a9de)(s, p, a), "por o jogo");
                       }
                       Gravar(s, p, 1, l);
                       Certo(Fn<F1>(0xfcbc7e14)(s), "salvar");
                       return 0;
                   });
            if (Ler(exe) != "1")
                throw new IOException("o driver da NVIDIA nao guardou o ajuste");
        }
        // Devolve o que era. So apaga o perfil que o app criou.
        public static void Voltar(string exe, string antes)
        {
            Sessao((s, l) =>
                   {
                       if (antes == "sem")
                       {
                           var n = Caixa(TEXTO, 0, l);
                           Letras(n, 0, PERFIL + exe);
                           IntPtr meu;
                           if (Fn<FNome>(0x7e4a9a0b)(s, n, out meu) != 0)
                               return 0;
                           Certo(Fn<F2>(0x17093206)(s, meu), "apagar o perfil");
                       }
                       else
                       {
                           var p = Do(s, exe, l);
                           if (p == IntPtr.Zero)
                               return 0;
                           uint v;
                           if (uint.TryParse(antes, out v))
                               Gravar(s, p, v, l);
                           else
                           {
                               int r = Fn<FTira>(Ha(0xD20D29DF) ? 0xD20D29DF : 0xe4a26362)(s, p, LIGA);
                               if (r != 0 && r != -160)
                                   Certo(r, "tirar o ajuste");
                           }
                       }
                       Certo(Fn<F1>(0xfcbc7e14)(s), "salvar");
                       return 0;
                   });
        }
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int FCria(IntPtr s, IntPtr ficha, out IntPtr p);
    }
}
