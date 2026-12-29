// Amigos: a lista vem da propria Steam aberta neste PC, sem senha e sem chave. Um processo curto conversa com
// ela e guarda o resultado; o console e o menu do jogo so leem.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using IOPath = System.IO.Path;

class Amigo
{
    public ulong Id, Sala;
    public int Estado;
    public uint Jogo;
    public string Nome = "", NomeJogo = "";
    public bool Ligado
    {
        get {
            return Estado > 0;
        }
    }
    public string Nota
    {
        get {
            return Jogo != 0                    ? (NomeJogo != "" ? "Jogando " + NomeJogo : "Em um jogo")
                   : Estado == 0                ? "Desconectado"
                   : Estado == 2                ? "Ocupado"
                   : Estado == 3 || Estado == 4 ? "Ausente"
                                                : "Disponível";
        }
    }
    // Quem esta no mesmo jogo, quem joga, quem esta livre, quem saiu de perto e, por ultimo, quem esta
    // desconectado.
    public static List<Amigo> Ordem(IEnumerable<Amigo> l, string meu)
    {
        return l
            .OrderBy(a => a.Jogo != 0 && a.Jogo.ToString() == meu ? 0
                          : a.Jogo != 0                           ? 1
                          : a.Estado == 0                         ? 5
                          : a.Estado == 3 || a.Estado == 4        ? 3
                                                                  : 2)
            .ThenBy(a => a.Nome, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
    static string Um(string s)
    {
        return Regex.Replace(s ?? "", @"[\t\r\n]+", " ").Trim();
    }
    public string Linha()
    {
        return string.Join("\t", new[] { Id.ToString(), Estado.ToString(), Jogo.ToString(), Sala.ToString(),
                                         Um(NomeJogo), Um(Nome) });
    }
    public static Amigo Ler(string s)
    {
        var p = s.Split('\t');
        ulong i, sa;
        int e;
        uint j;
        return p.Length == 6 && ulong.TryParse(p[0], out i) && int.TryParse(p[1], out e) &&
                       uint.TryParse(p[2], out j) && ulong.TryParse(p[3], out sa)
                   ? new Amigo { Id = i, Estado = e, Jogo = j, Sala = sa, NomeJogo = p[4], Nome = p[5] }
                   : null;
    }
}

static class Amigos
{
    public static string Pasta(string dir)
    {
        return IOPath.Combine(dir, "amigos");
    }
    public static string Foto(string dir, ulong id)
    {
        return IOPath.Combine(Pasta(dir), id + ".png");
    }
    static string Lista(string dir)
    {
        return IOPath.Combine(Pasta(dir), "lista.tsv");
    }
    // null = nunca leu, ou a Steam esta fechada.
    public static List<Amigo> Ler(string dir)
    {
        try
        {
            return !File.Exists(Lista(dir)) ? null
                                            : File.ReadAllLines(Lista(dir), Encoding.UTF8)
                                                  .Select(Amigo.Ler)
                                                  .Where(x => x != null)
                                                  .ToList();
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
    public static bool SteamAberta
    {
        get {
            return Dll() != null;
        }
    }
    static string Dll()
    {
        using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam\ActiveProcess"))
        {
            if (k == null)
                return null;
            var u = k.GetValue("ActiveUser") as int ? ;
            var d = k.GetValue("SteamClientDll64") as string;
            if (u == null || u == 0 || !File.Exists(d ?? ""))
                return null;
            var l = Process.GetProcessesByName("steam");
            foreach (var p in l)
                p.Dispose();
            return l.Length > 0 ? d : null;
        }
    }
    // Processo curto: se a Steam mudar por dentro e algo der errado, quem para e ele, nunca o console.
    public static bool Rodar(string args, int ms)
    {
        try
        {
            using (var p = Process.Start(
                       new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath,
                                            args) { UseShellExecute = false, CreateNoWindow = true }))
            {
                if (p.WaitForExit(ms))
                    return p.ExitCode == 0;
                p.Kill();
                return false;
            }
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
    public static bool Atualizar()
    {
        return SteamAberta && Rodar("--amigos", 9000);
    }
    public static bool Mandar(ulong id, string texto)
    {
        return SteamAberta &&
               Rodar("--amigo-mensagem " + id + " " + Convert.ToBase64String(Encoding.UTF8.GetBytes(texto)),
                     7000);
    }

    // ---- Conversa com a Steam, pelas funcoes publicas que os jogos usam.
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr LoadLibraryEx(string f, IntPtr z, uint m);
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
    static extern IntPtr GetProcAddress(IntPtr h, string n);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate IntPtr FCriar([MarshalAs(UnmanagedType.LPStr)] string v, IntPtr r);
    delegate int FNum(IntPtr o);
    delegate int FNum1(IntPtr o, int a);
    [return:MarshalAs(UnmanagedType.I1)]
    delegate bool FSim1(IntPtr o, int a);
    delegate void FSolta(IntPtr o, int p, int u);
    delegate IntPtr FParte(IntPtr o, int u, int p, [MarshalAs(UnmanagedType.LPStr)] string v);
    delegate IntPtr FUtil(IntPtr o, int p, [MarshalAs(UnmanagedType.LPStr)] string v);
    delegate IntPtr FQual(IntPtr o, out ulong id, int i, int quais);
    delegate int FDe(IntPtr o, ulong id);
    delegate IntPtr FTexto(IntPtr o, ulong id);
    [return:MarshalAs(UnmanagedType.I1)]
    delegate bool FJogo(IntPtr o, ulong id, out JOGO j);
    [return:MarshalAs(UnmanagedType.I1)]
    delegate bool FTam(IntPtr o, int i, out uint w, out uint h);
    [return:MarshalAs(UnmanagedType.I1)]
    delegate bool FPontos(IntPtr o, int i, byte[] b, int n);
    [return:MarshalAs(UnmanagedType.I1)]
    delegate bool FManda(IntPtr o, ulong id, byte[] t);
    [StructLayout(LayoutKind.Sequential)]
    struct JOGO
    {
        public ulong Id;
        public uint Ip;
        public ushort Porta, Consulta;
        public ulong Sala;
    }
    static T Fn<T>(IntPtr o, int i)
        where T : class
    {
        return Marshal.GetDelegateForFunctionPointer(
            Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), i * IntPtr.Size), typeof(T)) as T;
    }
    static string Utf8(IntPtr p)
    {
        if (p == IntPtr.Zero)
            return "";
        int n = 0;
        while (n < 512 && Marshal.ReadByte(p, n) != 0)
            n++;
        var b = new byte[n];
        Marshal.Copy(p, b, 0, n);
        return Encoding.UTF8.GetString(b);
    }
    static int Com(Func<IntPtr, IntPtr, int> f)
    {
        return Com4((c, eu, cano) =>
                    {
                        var am = Fn<FParte>(c, 8)(c, eu, cano, "SteamFriends017");
                        var ut = Fn<FUtil>(c, 9)(c, cano, "SteamUtils010");
                        return am == IntPtr.Zero || ut == IntPtr.Zero ? 7 : f(am, ut);
                    });
    }
    static IntPtr dll;
    static int Com4(Func<IntPtr, int, int, int> f)
    {
        var d = Dll();
        if (d == null || IntPtr.Size != 8)
            return 2;
        var h = LoadLibraryEx(d, IntPtr.Zero, 8);
        if (h == IntPtr.Zero)
            return 3;
        dll = h;
        var pc = GetProcAddress(h, "CreateInterface");
        if (pc == IntPtr.Zero)
            return 3;
        var c = ((FCriar)Marshal.GetDelegateForFunctionPointer(pc, typeof(FCriar)))("SteamClient020",
                                                                                    IntPtr.Zero);
        if (c == IntPtr.Zero)
            return 4;
        int cano = Fn<FNum>(c, 0)(c);
        if (cano == 0)
            return 5;
        int eu = Fn<FNum1>(c, 2)(c, cano);
        try
        {
            if (eu == 0)
                return 6;
            return f(c, eu, cano);
        }
        finally
        {
            if (eu != 0)
                Fn<FSolta>(c, 4)(c, cano, eu);
            Fn<FSim1>(c, 1)(c, cano);
        }
    }
    // Conquistas feitas de um jogo aberto. So as funcoes de leitura: pedir, contar, nome, texto e "foi feita,
    // e quando".
    [return:MarshalAs(UnmanagedType.I1)]
    delegate bool FPede(IntPtr o);
    delegate IntPtr FNome(IntPtr o, uint i);
    [return:MarshalAs(UnmanagedType.I1)]
    delegate bool FFeita(IntPtr o, IntPtr n, out byte sim, out uint q);
    delegate IntPtr FAtributo(IntPtr o, IntPtr n, [MarshalAs(UnmanagedType.LPStr)] string k);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    [return:MarshalAs(UnmanagedType.I1)]
    delegate bool FRecado(int cano, byte[] b);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate void FSoltaRecado(int cano);
    public static int Feitas(uint jogo, int espera, List<Feito> l)
    {
        Environment.SetEnvironmentVariable("SteamAppId", jogo.ToString());
        Environment.SetEnvironmentVariable("SteamGameId", jogo.ToString());
        return Com4(
            (c, eu, cano) =>
            {
                var s = Fn<FParte>(c, 13)(c, eu, cano, "STEAMUSERSTATS_INTERFACE_VERSION012");
                if (s == IntPtr.Zero)
                    return 7;
                Fn<FPede>(s, 0)(s);
                var quantas = Fn<FNum>(s, 14);
                var nome = Fn<FNome>(s, 15);
                var feita = Fn<FFeita>(s, 9);
                var texto = Fn<FAtributo>(s, 12);
                var a = GetProcAddress(dll, "Steam_BGetCallback");
                var b = GetProcAddress(dll, "Steam_FreeLastCallback");
                if (a == IntPtr.Zero || b == IntPtr.Zero)
                    return 3;
                var recado = (FRecado)Marshal.GetDelegateForFunctionPointer(a, typeof(FRecado));
                var solta = (FSoltaRecado)Marshal.GetDelegateForFunctionPointer(b, typeof(FSoltaRecado));
                var bf = new byte[256];
                for (int v = 0; v < 40; v++)
                {
                    while (recado(cano, bf))
                        solta(cano);
                    l.Clear();
                    int n = quantas(s);
                    for (uint i = 0; i < n && i < 5000; i++)
                    {
                        var p = nome(s, i);
                        byte sim;
                        uint q;
                        if (p != IntPtr.Zero && feita(s, p, out sim, out q) && sim != 0)
                            l.Add(new Feito { Chave = Utf8(p),
                                              Quando = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                                                           .AddSeconds(q)
                                                           .ToLocalTime(),
                                              Nome = Utf8(texto(s, p, "name")),
                                              Des = Utf8(texto(s, p, "desc")) });
                    }
                    if (l.Count > 0 && l.Count >= espera)
                        break;
                    Thread.Sleep(100);
                }
                return l.Count > 0 ? 0 : 8;
            });
    }
    // --amigos
    public static int Guardar(string dir)
    {
        return Com((am, ut) =>
                   {
                       Directory.CreateDirectory(Pasta(dir));
                       int n = Fn<FNum1>(am, 3)(am, 4);
                       var l = new List<Amigo>();
                       var qual = Fn<FQual>(am, 4);
                       var est = Fn<FDe>(am, 6);
                       var nome = Fn<FTexto>(am, 7);
                       var jogo = Fn<FJogo>(am, 8);
                       var foto = Fn<FDe>(am, 35);
                       var tam = Fn<FTam>(ut, 5);
                       var pontos = Fn<FPontos>(ut, 6);
                       for (int i = 0; i < n && i < 2000; i++)
                       {
                           ulong id;
                           qual(am, out id, i, 4);
                           if (id == 0)
                               continue;
                           JOGO j;
                           var a = new Amigo { Id = id, Estado = est(am, id), Nome = Utf8(nome(am, id)) };
                           if (jogo(am, id, out j))
                           {
                               a.Jogo = (uint)(j.Id & 0xffffff);
                               a.Sala = j.Sala;
                               if (j.Id >> 24 != 0)
                                   a.Jogo = 0;
                               if (a.Jogo != 0)
                                   a.NomeJogo = Contas.NomeDe(a.Jogo);
                           }
                           l.Add(a);
                           var f = Foto(dir, id);
                           if (File.Exists(f) && (DateTime.Now - File.GetLastWriteTime(f)).TotalDays < 3)
                               continue;
                           int im = foto(am, id);
                           uint w, h;
                           if (im <= 0 || !tam(ut, im, out w, out h) || w == 0 || w > 256 || h != w)
                               continue;
                           var b = new byte[w * h * 4];
                           if (!pontos(ut, im, b, b.Length))
                               continue;
                           for (int k = 0; k < b.Length; k += 4)
                           {
                               var z = b[k];
                               b[k] = b[k + 2];
                               b[k + 2] = z;
                           }
                           var q = BitmapSource.Create((int)w, (int)h, 96, 96, PixelFormats.Bgra32, null, b,
                                                       (int)w * 4);
                           var e = new PngBitmapEncoder();
                           e.Frames.Add(BitmapFrame.Create(q));
                           try
                           {
                               using (var s = File.Create(f)) e.Save(s);
                           }
                           catch (IOException)
                           {
                           }
                       }
                       Motor.Gravar(Lista(dir),
                                    Encoding.UTF8.GetBytes(
                                        string.Join("\r\n", l.Select(x => x.Linha()).ToArray()) + "\r\n"));
                       return 0;
                   });
    }
    // --amigo-mensagem: so a pessoa manda, um aperto por mensagem.
    public static int Enviar(string id, string b64)
    {
        ulong i;
        if (!ulong.TryParse(id, out i))
            return 1;
        byte[] t;
        try
        {
            t = Convert.FromBase64String(b64);
        }
        catch (FormatException)
        {
            return 1;
        }
        if (t.Length == 0 || t.Length > 1000)
            return 1;
        var z = new byte[t.Length + 1];
        t.CopyTo(z, 0);
        return Com((am, ut) =>
                   {
                       bool ok = Fn<FManda>(am, 65)(am, i, z);
                       Thread.Sleep(900);
                       return ok ? 0 : 8;
                   });
    }

    // ---- O que da para fazer com cada um
    public static string Conversa(ulong id)
    {
        return "steam://friends/message/" + id;
    }
    public static string Perfil(ulong id)
    {
        return "https://steamcommunity.com/profiles/" + id;
    }
    public static string Entrar(Amigo a)
    {
        return a.Jogo != 0 && a.Sala != 0 ? "steam://joinlobby/" + a.Jogo + "/" + a.Sala + "/" + a.Id : null;
    }
    public static readonly string[] PRONTAS = { "Bora jogar?", "Entra no Discord", "Já estou indo",
                                                "Me chama em 10 minutos", "Agora não posso, falo depois" };
    public static string Convite(string jogo)
    {
        return string.IsNullOrEmpty(jogo) ? Idioma.T("Bora jogar?") : Idioma.T("Bora jogar " + jogo + "?");
    }
    // Outros lugares onde a pessoa tem amigos. Eles nao deixam ler a lista de fora: abrem na tela deles.
    static readonly string[] REDES = { "xbox",     "battle.net",      "riot client", "epic games launcher",
                                       "ea",       "ubisoft connect", "gog galaxy",  "whatsapp",
                                       "telegram", "telegram desktop" };
    static List<Atalho> redes;
    public static List<Atalho> Redes()
    {
        if (redes == null)
            try
            {
                redes = Atalho.DoPC().Where(x => REDES.Contains(x.Nome.ToLowerInvariant())).ToList();
            }
            catch (Exception)
            {
                redes = new List<Atalho>();
            }
        return redes;
    }
    public static BitmapSource Figura(string dir, ulong id)
    {
        try
        {
            var a = Foto(dir, id);
            if (!File.Exists(a))
                return null;
            var b = new BitmapImage();
            b.BeginInit();
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.UriSource = new Uri(a);
            b.EndInit();
            b.Freeze();
            return b;
        }
        catch (Exception)
        {
            return null;
        }
    }
    public static string Resumo(List<Amigo> l)
    {
        if (l == null)
            return "Quem está jogando";
        int j = l.Count(x => x.Jogo != 0), o = l.Count(x => x.Ligado);
        return j > 0   ? (j == 1 ? "1 jogando" : j + " jogando")
               : o > 0 ? (o == 1 ? "1 disponível" : o + " disponíveis")
                       : "Ninguém disponível";
    }
    public static List<Amigo> Faz()
    {
        return new List<Amigo> { new Amigo { Id = 1, Nome = "Duda", Estado = 1, Jogo = 1091500,
                                             NomeJogo = "Cyberpunk 2077", Sala = 5 },
                                 new Amigo { Id = 2, Nome = "Rafa", Estado = 1, Jogo = 275850,
                                             NomeJogo = "No Man's Sky" },
                                 new Amigo { Id = 3, Nome = "Nando", Estado = 1 },
                                 new Amigo { Id = 4, Nome = "Bia", Estado = 3 },
                                 new Amigo { Id = 5, Nome = "Téo" },
                                 new Amigo { Id = 6, Nome = "Lia" },
                                 new Amigo { Id = 7, Nome = "Caio" },
                                 new Amigo { Id = 8, Nome = "Malu" } };
    } // fotos de teste, sem ninguem de verdade
    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var l = Faz();
        var v = Amigo.Ordem(((IEnumerable<Amigo>)l).Reverse(), "275850");
        yield return ok("amigos: mesmo jogo primeiro, desconectado por ultimo",
                        v[0].Nome == "Rafa" && v[1].Nome == "Duda" && v[2].Nome == "Nando" &&
                            v[3].Nome == "Bia" && !v[4].Ligado);
        var d = IOPath.Combine(pasta, "amigos_teste");
        Directory.CreateDirectory(Pasta(d));
        File.WriteAllLines(
            Lista(d),
            new[] { new Amigo { Id = 76561190000000001, Nome = "a\tb\nc", Estado = 1, Jogo = 10, Sala = 9 }
                        .Linha(),
                    "lixo", "x\t1\t2\t3\t4\t5" },
            Encoding.UTF8);
        var r = Ler(d);
        yield return ok("amigos: guarda, le e ignora linha estragada",
                        r.Count == 1 && r[0].Nome == "a b c" && r[0].Id == 76561190000000001 &&
                            Ler(IOPath.Combine(d, "nada")) == null);
        yield return ok("amigos: so oferece entrar quando ha sala aberta",
                        Entrar(l[0]) == "steam://joinlobby/1091500/5/1" && Entrar(l[1]) == null &&
                            Entrar(l[2]) == null && Resumo(l) == "2 jogando");
        yield return ok("amigos: mensagem estragada nao sai",
                        Enviar("x", "YQ==") == 1 && Enviar("1", "%%") == 1 && Enviar("1", "") == 1);
    }
}

partial class Inicio
{
    // ---- Amigos no modo console
    List<Amigo> amigos;
    int pagAm;
    Amigo amigo;
    bool lendoAm;
    DateTime amEm;
    const int PAM = 7;
    List<Atalho> redes;
    void LerAmigos(bool ja)
    {
        if (Mapa.Teste != null || lendoAm || !ja && (DateTime.Now - amEm).TotalSeconds < 20)
            return;
        lendoAm = true;
        amEm = DateTime.Now;
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                bool ok = Amigos.Atualizar();
                var l = ok ? Amigos.Ler(dir) : null;
                var rd = redes == null && (ja || modo == "amigos") ? RedesSta() : redes;
                Dispatcher.BeginInvoke((Action)(() =>
                                                {
                                                    lendoAm = false;
                                                    redes = rd;
                                                    MontarAbasAm();
                                                    amigos = l;
                                                    NotaAmigos();
                                                    if (modo == "amigos")
                                                        VerAmigos(pagAm, opcao, true);
                                                }));
            });
    }
    static List<Atalho> RedesSta()
    {
        List<Atalho> r = null;
        var t = new Thread(() => r = Amigos.Redes());
        t.SetApartmentState(ApartmentState.STA);
        t.IsBackground = true;
        t.Start();
        t.Join(6000);
        return r;
    }
    void MontarAbasAm()
    {
        var antes = abasAm[Math.Min(abaAm, abasAm.Count - 1)].Nome;
        abasAm = AbaAmigo.Montar(Web.Discord() != null, redes);
        abaAm = Math.Max(0, abasAm.FindIndex(x => x.Nome == antes));
    }
    void NotaAmigos()
    {
        var a = atalhos.FirstOrDefault(x => x.Nome == "Amigos");
        if (a != null && a.N != null && a.N.Text != Amigos.Resumo(amigos))
        {
            a.N.Text = Amigos.Resumo(amigos);
            if (andar == 2)
                Andares();
        }
    }
    void VerAmigos(int pag = 0, int qual = 0, bool quieto = false)
    {
        if (!quieto)
        {
            Toque.Tocar("abrir");
            LerAmigos(true);
        }
        if (amigos == null)
            amigos = lendoAm ? Amigos.Ler(dir) : null;
        bool aberta = Mapa.Teste != null || Amigos.SteamAberta;
        var l = amigos == null || !aberta ? new List<Amigo>() : Amigo.Ordem(amigos, null);
        int pags = Math.Max(1, (l.Count + PAM - 1) / PAM);
        pagAm = Math.Max(0, Math.Min(pag, pags - 1));
        if (abasAm.Count < 3)
            MontarAbasAm();
        var aba = abasAm[abaAm];
        if (!aba.Le)
        {
            l.Clear();
            pags = 1;
            pagAm = 0;
        }
        Painel("amigos", "Amigos", null);
        var fa = FilaDeAbas(abasAm, abaAm, ctl.Sony, 50, TrocarAbaAm);
        fa.Margin = new Thickness(0, 0, 0, 24);
        painel.Children.Add(fa);
        var diz = !aba.Le        ? "Este app não deixa ler a lista de fora. Ela abre na tela dele."
                  : !aberta      ? "Abra a Steam e entre na sua conta para ver os amigos aqui."
                  : l.Count == 0 ? (lendoAm ? "Lendo os amigos da Steam." : "Nenhum amigo para mostrar.")
                                 : null;
        if (diz != null)
        {
            var td = Texto(diz, 22, FontWeights.Normal, CLARO);
            td.TextWrapping = TextWrapping.Wrap;
            td.LineHeight = 31;
            td.Margin = new Thickness(0, 0, 0, 24);
            painel.Children.Add(td);
        }
        if (!aba.Le)
            Por("Ver os amigos", () => AbrirAbaAm(aba), aba.Figura == null ? aba.Desenho : null, aba.Nome,
                aba.Figura);
        foreach (var a0 in l.Skip(pagAm * PAM).Take(PAM))
        {
            var a = a0;
            PorAmigo(a);
        }
        if (l.Count == 0 && aba.Le)
        {
            if (!aberta)
                Por("Abrir a Steam",
                    () =>
                    {
                        Fechar();
                        try
                        {
                            Process.Start(
                                new ProcessStartInfo("steam://open/main") { UseShellExecute = true });
                        }
                        catch (Exception x)
                        {
                            Falhou(x.Message);
                        }
                    },
                    "Steam");
        }
        var p = Lado();
        p.Margin = new Thickness(0, 24, 0, 0);
        if (pags > 1)
        {
            var n = Texto("\u2190  \u2192   " + (pagAm + 1) + " / " + pags, 20, FontWeights.Normal,
                          Color.FromRgb(238, 224, 206));
            n.VerticalAlignment = VerticalAlignment.Center;
            n.Margin = new Thickness(0, 0, 30, 0);
            p.Children.Add(n);
        }
        if (opcoes.Count > 0)
            Dica(p, Tecla.Ok, "Escolher");
        Dica(p, Tecla.Voltar, "Voltar", true);
        AoPe(p);
        opcao = Math.Max(0, Math.Min(qual, opcoes.Count - 1));
        Marcar();
    }
    // Foto redonda com a luz do estado, nome e o que esta fazendo.
    static readonly Color LUZ = Color.FromRgb(104, 211, 145), JOGA = Color.FromRgb(122, 190, 255),
                          LONGE = Color.FromRgb(236, 190, 96);
    public static FrameworkElement Rosto(string dir, Amigo a, double t, bool selo = false)
    {
        var g = new Grid { Width = t, Height = t };
        var f = Amigos.Figura(dir, a.Id);
        g.Children.Add(new System.Windows.Shapes.Ellipse {
            Fill = f != null ? new ImageBrush(f) { Stretch = Stretch.UniformToFill }
                             : (Brush) new SolidColorBrush(Color.FromRgb(85, 70, 55))
        });
        if (f == null)
        {
            var c = new TextBlock {
                FontFamily = Letra,
                FontSize = t * 0.42,
                FontWeight = FontWeights.SemiBold,
                Foreground = Calor.Creme,
                Text = a.Nome == ""
                           ? "?"
                           : a.Nome.Substring(0, char.IsHighSurrogate(a.Nome[0]) && a.Nome.Length > 1 ? 2 : 1)
                                 .ToUpper(),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 0, t * 0.04)
            };
            g.Children.Add(c);
        }
        if (a.Ligado)
            g.Children.Add(new System.Windows.Shapes.Ellipse {
                Width = t * 0.32, Height = t * 0.32,
                Fill = new SolidColorBrush(a.Jogo != 0                      ? JOGA
                                           : a.Estado == 3 || a.Estado == 4 ? LONGE
                                                                            : LUZ),
                Stroke = new SolidColorBrush(Color.FromRgb(37, 26, 23)), StrokeThickness = t * 0.055,
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, -t * 0.03, -t * 0.03)
            });
        if (selo)
            Selo(g, t);
        g.Opacity = a.Ligado ? 1 : 0.55;
        return g;
    }
    void PorAmigo(Amigo a)
    {
        int k = opcoes.Count;
        Por(a.Nome, () => VerAmigo(a), "Amigos", a.Nota, null, null, true);
        var b = painel.Children[painel.Children.Count - 1] as Border;
        var dp = b == null ? null : b.Child as DockPanel;
        if (dp == null)
            return;
        dp.Children.RemoveAt(0);
        var r = Rosto(dir, a, 50, abasAm[abaAm].Tipo == "todos");
        r.Margin = new Thickness(-6, 1, 18, 0);
        dp.Children.Insert(0, r);
        DockPanel.SetDock(r, Dock.Left);
    }
    void VerAmigo(Amigo a)
    {
        amigo = a;
        Toque.Tocar("abrir");
        Painel("amigo", a.Nome, a.Nota);
        var r = Rosto(dir, a, 104);
        r.HorizontalAlignment = HorizontalAlignment.Left;
        r.Margin = new Thickness(0, 0, 0, 22);
        painel.Children.Insert(0, r);
        var s = Amigos.Entrar(a);
        if (s != null)
            Por("Entrar no jogo",
                () =>
                {
                    Fechar();
                    try
                    {
                        Process.Start(new ProcessStartInfo(s) { UseShellExecute = true });
                    }
                    catch (Exception x)
                    {
                        Falhou(x.Message);
                    }
                },
                "Jogar", a.NomeJogo == "" ? null : a.NomeJogo);
        else
        {
            var f = a.Jogo == 0 ? null : fichas.FirstOrDefault(x => Ficha.Numero(x.G) == a.Jogo.ToString());
            if (f != null)
                Por("Abrir o mesmo jogo",
                    () =>
                    {
                        Fechar();
                        Jogar(f);
                    },
                    "Jogar", f.G.Titulo);
        }
        var g = fichas.Count > 0 ? fichas[sel].G.Titulo : null;
        Por("Chamar para jogar", () => MandarAmigo(a, Amigos.Convite(g)), "Controle", g);
        Por("Mensagem rápida", () => VerProntas(a), "Enviar", "Textos prontos, um aperto e vai");
        Por("Escrever mensagem", () => EscreverAmigo(a), "Teclado", "Com o controle, sem abrir a Steam");
        if (Web.Navegador() != null)
            Por("Ver o perfil",
                () =>
                {
                    Fechar();
                    daCasa = true;
                    AbrirSite(Amigos.Perfil(a.Id));
                },
                "Steam");
        PeDoPainel();
        Marcar();
    }
    void VerProntas(Amigo a)
    {
        Painel("amigoprontas", "Mensagem rápida", "Mensagem para " + a.Nome);
        foreach (var t in Amigos.PRONTAS)
        {
            var x = t;
            Por(x, () => MandarAmigo(a, Idioma.T(x)), "Enviar");
        }
        PeDoPainel(null, "Enviar");
        Marcar();
    }
    void MandarAmigo(Amigo a, string t)
    {
        if (Mapa.Teste != null)
            return;
        SemSteam.Comecar();
        Painel("amigoenvio", "Enviando", null);
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                bool ok = Amigos.Mandar(a.Id, t);
                Dispatcher.BeginInvoke(
                    (Action)(() =>
                             {
                                 if (modo != "amigoenvio")
                                     return;
                                 Toque.Tocar(ok ? "pronto" : "erro");
                                 Painel("amigoenvio",
                                        ok ? "Mensagem enviada" : "A Steam não deixou enviar por aqui",
                                        ok ? a.Nome + ": " + t
                                           : "Confira se a Steam está aberta e tente de novo.");
                                 if (!ok)
                                     Por("Tentar de novo", () => MandarAmigo(a, t), "Enviar");
                                 else
                                     Por("Voltar aos amigos", () => VerAmigos(pagAm), "Amigos");
                                 PeDoPainel();
                                 Marcar();
                             }));
            });
    }
    bool NosAmigos(Tecla t)
    {
        if (!modo.StartsWith("amigo"))
            return false;
        if (modo == "amigos")
        {
            if (t == Tecla.L1 || t == Tecla.R1)
            {
                TrocarAbaAm(abaAm + (t == Tecla.R1 ? 1 : -1));
                return true;
            }
            if (t == Tecla.Esq || t == Tecla.Dir)
            {
                int antes = pagAm;
                VerAmigos(pagAm + (t == Tecla.Dir ? 1 : -1), 0, true);
                if (antes != pagAm)
                    Toque.Tocar("mover");
                return true;
            }
            return false;
        }
        if (t != Tecla.Voltar)
            return false;
        Toque.Tocar("voltar");
        if (modo == "amigoprontas" && amigo != null)
            VerAmigo(amigo);
        else
            VerAmigos(pagAm, 0, true);
        return true;
    }

    // ---- Amigos por cima do jogo
    partial class MenuJogo
    {
        List<Amigo> gente;
        bool lendoGente;
        List<Atalho> outras;
        void BuscarGente()
        {
            if (lendoGente || teste)
                return;
            lendoGente = true;
            ThreadPool.QueueUserWorkItem(
                _ =>
                {
                    bool ok = Amigos.Atualizar();
                    var l = ok ? Amigos.Ler(dir) : null;
                    if (outras == null)
                    {
                        var t = new Thread(() => outras = Amigos.Redes());
                        t.SetApartmentState(ApartmentState.STA);
                        t.Start();
                        t.Join(6000);
                    }
                    rel.Dispatcher.BeginInvoke((Action)(() =>
                                                        {
                                                            lendoGente = false;
                                                            gente = l;
                                                            MontarAbasGente();
                                                            if (sub == "amigos")
                                                                PorGente(Onde());
                                                        }));
                });
        }
        void Amigos0()
        {
            gente = teste ? gente : Amigos.Ler(dir);
            MontarAbasGente();
            PorGente(0);
            BuscarGente();
        }
        void MontarAbasGente()
        {
            var antes = abasGente[abaGente].Nome;
            abasGente = AbaAmigo.Montar(Web.Discord() != null, outras);
            abaGente = Math.Max(0, abasGente.FindIndex(x => x.Nome == antes));
        }
        void PorGente(int qual)
        {
            var aba = abasGente[abaGente];
            if (!aba.Le)
            {
                Abrir("amigos", "Amigos", "Este app não deixa ler a lista de fora. Ela abre na tela dele.",
                      new Linha { Icone = aba.Figura == null ? aba.Desenho : null, Capa = aba.Figura,
                                  Nome = "Ver os amigos", Nota = aba.Nome,
                                  F = () =>
                                  {
                                      if (aba.Tipo == "discord")
                                          Programa("discord");
                                      else
                                          AbrirDoMenu(
                                              new BotoesMenu.Botao { Nome = aba.Nome, Alvo = aba.Alvo });
                                  } });
                return;
            }
            var l = new List<Linha>();
            bool ab = teste || Amigos.SteamAberta;
            if (gente != null && ab)
                foreach (var a0 in Amigo.Ordem(gente, id).Where(x => x.Ligado))
                {
                    var a = a0;
                    l.Add(new Linha { Nome = a.Nome, Nota = a.Nota, Rosto = a, F = () => VerGente(a) });
                }
            if (l.Count == 0)
                Abrir("amigos", "Amigos",
                      lendoGente || gente == null && ab ? "Lendo os amigos da Steam."
                      : !ab                             ? "Abra a Steam para ver os amigos aqui."
                                                        : "Nenhum amigo disponível agora.",
                      L("Amigos", "Procurar de novo", null, BuscarGente));
            else
                AbrirLista("amigos", "Amigos", l, qual);
        }
        void VerGente(Amigo a)
        {
            var s = Amigos.Entrar(a);
            Abrir("amigos_um", a.Nome, null,
                  s != null ? L("Jogar", "Entrar no jogo", a.NomeJogo == "" ? null : a.NomeJogo,
                                () => Fechar(
                                    () => Process.Start(new ProcessStartInfo(s) { UseShellExecute = true })))
                            : null,
                  L("Controle", "Chamar para jogar", titulo, () => MandarGente(a, Amigos.Convite(titulo))),
                  L("Enviar", "Mensagem rápida", "Textos prontos, um aperto e vai", () => VerProntas(a)),
                  L("Teclado", "Escrever mensagem", "Aqui mesmo, sem sair do jogo", () => EscreverGente(a)),
                  L("Steam", "Ver o perfil", null,
                    () => AbrirDoMenu(new BotoesMenu.Botao { Nome = "Perfil", Alvo = Amigos.Perfil(a.Id) })));
        }
        void VerProntas(Amigo a)
        {
            Abrir("amigos_prontas", "Mensagem rápida", null,
                  Amigos.PRONTAS.Select(x => L(null, x, null, () => MandarGente(a, Idioma.T(x)))).ToArray());
        }
        void MandarGente(Amigo a, string t)
        {
            if (teste)
                return;
            SemSteam.Comecar();
            Avisar("Enviando");
            ThreadPool.QueueUserWorkItem(
                _ =>
                {
                    bool ok = Amigos.Mandar(a.Id, t);
                    rel.Dispatcher.BeginInvoke(
                        (Action)(() =>
                                 {
                                     Toque.Tocar(ok ? "pronto" : "erro");
                                     Avisar(ok ? "Mensagem enviada"
                                               : "A Steam não deixou enviar. Tente de novo.",
                                            ok);
                                 }));
                });
            PorGente(0);
        }
    }
}
