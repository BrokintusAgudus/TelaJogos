// Jogos recompilados: versoes para PC feitas por fas, cada uma na pagina oficial do projeto no GitHub.
// O app baixa so a recompilacao. O jogo e da pessoa: sem o arquivo original dela, conferido aqui, nada e
// baixado. O app nao traz jogos nem diz onde achar.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

// A mesma conta (XXH3, 64 bits) que os projetos usam para reconhecer o arquivo original. So para arquivos com
// mais de 240 bytes.
static class Marca3
{
    const ulong A = 0x9E3779B185EBCA87, B = 0xC2B2AE3D27D4EB4F, C = 0x165667B19E3779F9,
                D = 0x85EBCA77C2B2AE63, E = 0x27D4EB2F165667C5;
    const uint X = 0x9E3779B1, Y = 0x85EBCA77, Z = 0xC2B2AE3D;
    static readonly byte[] chave =
        Enumerable.Range(0, 192).Select(i => Convert.ToByte(SEGREDO.Substring(i * 2, 2), 16)).ToArray();
    const string SEGREDO =
        "b8fe6c3923a44bbe7c01812cf721ad1cded46de9839097db7240a4a4b7b3671fcb79e64eccc0e578825ad07dccff7221b8" +
        "084674f743248ee03590e6813a264c3c2852bb91c300cb88d0658b1b532ea371644897a20df94e3819ef46a9deacd8a8fa" +
        "763fe39c343ff9dcbbc7c70b4f1d8a51e04bcdb45931c89f7ec9d9787364eac5ac8334d3ebc3c581a0fffa1363eb170ddd" +
        "51b7f0da49d316552629d4689e2b16be587d47a1fc8ff8b8d17ad031ce45cb3a8f95160428afd7fbcabb4b407e";
    static ulong K(int i)
    {
        return BitConverter.ToUInt64(chave, i);
    }
    static void Somar(ulong[] s, byte[] d, int p, int k)
    {
        for (int i = 0; i < 8; i++)
        {
            ulong v = BitConverter.ToUInt64(d, p + i * 8), m = v ^ K(k + i * 8);
            s[i ^ 1] += v;
            s[i] += (m & 0xFFFFFFFF) * (m >> 32);
        }
    }
    static ulong Dobrar(ulong a, ulong b)
    {
        ulong a0 = (uint)a, a1 = a >> 32, b0 = (uint)b, b1 = b >> 32, p = a0 * b0, q = a1 * b0, r = a0 * b1,
              m = (p >> 32) + (uint)q + (uint)r;
        return (m << 32 | (uint)p) ^ (a1 * b1 + (q >> 32) + (r >> 32) + (m >> 32));
    }
    public static ulong De(byte[] d)
    {
        unchecked
        {
            int n = d.Length;
            if (n <= 240)
                return 0;
            var s = new ulong[] { Z, A, B, C, D, Y, E, X };
            int blocos = (n - 1) / 1024;
            for (int b = 0; b < blocos; b++)
            {
                for (int t = 0; t < 16; t++)
                    Somar(s, d, b * 1024 + t * 64, t * 8);
                for (int i = 0; i < 8; i++)
                    s[i] = (s[i] ^ s[i] >> 47 ^ K(128 + i * 8)) * X;
            }
            int resto = (n - 1 - blocos * 1024) / 64;
            for (int t = 0; t < resto; t++)
                Somar(s, d, blocos * 1024 + t * 64, t * 8);
            Somar(s, d, n - 64, 121);
            ulong h = (ulong)n * A;
            for (int i = 0; i < 4; i++)
                h += Dobrar(s[2 * i] ^ K(11 + 16 * i), s[2 * i + 1] ^ K(19 + 16 * i));
            h ^= h >> 37;
            h *= 0x165667919E3779F9;
            return h ^ h >> 32;
        }
    }
}

class Recomp
{
    public string Nome, Repo, Exe, Guarda, Precisa;
    public bool Xbox;
    public ulong[] Marcas;
    public Pacote Reserva; // Reserva: a versao de 26/12/2026, para quando o GitHub nao responder a consulta.
                           // Marcas: o arquivo original, como o proprio projeto confere
    static readonly string N64 = "Nintendo 64, versão americana";
    public static readonly Recomp[] Todos = {
        new Recomp {
            Nome = "Zelda 64 Recompiled", Repo = "Zelda64Recomp/Zelda64Recomp",
            Reserva =
                new Pacote { Link = "v1.2.2/Zelda64Recompiled-v1.2.2-Windows.zip", Tam = 28940501,
                             Soma = "d02b95f1cf5e4d44d6587fa6136c6db521f61aa41ba8700c05f91bea8b0a26d0" },
            Exe = "Zelda64Recompiled.exe", Guarda = "mm.n64.us.1.0", Precisa = N64,
            Marcas = new[] { 0xEF18B4A9E2386169UL }
        },
        new Recomp {
            Nome = "Banjo Recompiled", Repo = "BanjoRecomp/BanjoRecomp",
            Reserva =
                new Pacote { Link = "v1.0.2/BanjoRecompiled-v1.0.2-Windows.zip", Tam = 18669475,
                             Soma = "fc34aad48e06681878bedd13b88d5332a2f21f6a98cafc931c94d54892a4dd92" },
            Exe = "BanjoRecompiled.exe", Guarda = "bk.n64.us.1.0",
            Precisa = "Nintendo 64, versão americana 1.0", Marcas = new[] { 0x1B67585D56E07F8CUL }
        },
        new Recomp {
            Nome = "Starfox 64 Recompiled", Repo = "sonicdcer/Starfox64Recomp",
            Reserva =
                new Pacote { Link = "1.0.3/Starfox64Recompiled-v1.0.3-Windows-RelWithDebInfo.zip",
                             Tam = 24382268,
                             Soma = "768c18b0aeb325a0102f722338f09a270a76eeebea29154764147a93d0bde530" },
            Exe = "Starfox64Recompiled.exe", Guarda = "sf64.n64.us.1.1",
            Precisa = "Nintendo 64, versão americana 1.1", Marcas = new[] { 0x163FD3FC3813F54EUL }
        },
        new Recomp {
            Nome = "Mario Kart 64 Recompiled", Repo = "sonicdcer/MarioKart64Recomp",
            Reserva =
                new Pacote { Link = "1.0.0/MarioKart64Recompiled-Windows-RelWithDebInfo.zip", Tam = 24396906,
                             Soma = "e9b4133c70afa37f00cebead06a168858f0ad5744a8a844fd3657f60873dd46f" },
            Exe = "MarioKart64Recompiled.exe", Guarda = "mk64.us", Precisa = N64,
            Marcas = new[] { 0x54572403569B87C1UL }
        },
        new Recomp {
            Nome = "Mega Man 64 Recompiled", Repo = "MegaMan64Recomp/MegaMan64Recompiled",
            Reserva =
                new Pacote { Link = "v0.9.1/MegaMan64Recompiled-v0.9.1-Windows.zip", Tam = 24721093,
                             Soma = "21e31bda2cb09808c0ed18c63b89faa6c2328c082fd8880c4acbdf3c6390931a" },
            Exe = "MegaMan64Recompiled.exe", Guarda = "megaman.n64.us.1.0", Precisa = N64,
            Marcas = new[] { 0x0C74C7489D01643BUL }
        },
        new Recomp {
            Nome = "Goemon 64 Recompiled", Repo = "klorfmorf/Goemon64Recomp",
            Reserva =
                new Pacote { Link = "v0.2.0-dev/Goemon64Recompiled-Windows-RelWithDebInfo.zip",
                             Tam = 25007915,
                             Soma = "f74041842f059e65be3cc2ba3d51a82c543a3b16406189afe45951cb40ac5896" },
            Exe = "Goemon64Recompiled.exe", Guarda = "mnsg.us", Precisa = N64,
            Marcas = new[] { 0xDB1BC7EE0E6BEBA1UL }
        },
        new Recomp {
            Nome = "Unleashed Recompiled", Repo = "hedge-dev/UnleashedRecomp",
            Reserva = new Pacote { Link = "v1.0.3/UnleashedRecomp-Windows.zip", Tam = 53386467, Soma = "" },
            Exe = "UnleashedRecomp.exe", Precisa = "Xbox 360, disco e atualização do jogo", Xbox = true,
            Marcas = new[] { 0x8BCB38256AC205C2UL, 0xC031CE0A3D7B711FUL, 0xFFC355823A2FACD5UL,
                             0xCE647662E98BC9D6UL }
        },
        new Recomp {
            Nome = "Marathon Recompiled", Repo = "sonicnext-dev/MarathonRecomp",
            Reserva =
                new Pacote { Link = "v1.0.1/MarathonRecomp-Windows-x64.zip", Tam = 39784674,
                             Soma = "0f6cf1c190bfdfdd8ea7076172522ef277de9d6897dcdd092c452c0cfb71a7c2" },
            Exe = "MarathonRecomp.exe", Precisa = "Xbox 360, disco do jogo", Xbox = true,
            Marcas = new[] { 0x4BABFDEAA4572EF1UL, 0xCE49FAF0CC1E91D1UL, 0x3FAD43EC51B87429UL }
        }
    };
    public string Pagina
    {
        get {
            return "https://github.com/" + Repo;
        }
    }
    public string Tipos
    {
        get {
            return Xbox ? ".iso, default.xex" : ".z64, .n64, .v64";
        }
    }
    public string Pasta(string dir)
    {
        return Path.Combine(Mapa.Teste ?? dir, "recompilados", Nome);
    }
    public string Programa(string dir)
    {
        return Path.Combine(Pasta(dir), Exe);
    }
    public bool Tem(string dir)
    {
        return File.Exists(Programa(dir));
    }

    // ---- O arquivo original
    // Cartucho: os tres jeitos de guardar viram um so, como o projeto faz.
    public static byte[] Cartucho(string arq)
    {
        var i = new FileInfo(arq);
        if (!i.Exists || i.Length < 1 << 20 || i.Length > 128 << 20 || i.Length % 4 != 0)
            return null;
        var d = File.ReadAllBytes(arq);
        int x = d[0] == 0x80 && d[1] == 0x37   ? 0
                : d[0] == 0x37 && d[1] == 0x80 ? 1
                : d[0] == 0x40 && d[1] == 0x12 ? 3
                                               : -1;
        if (x < 0)
            return null;
        if (x == 1)
            for (int k = 0; k < d.Length; k += 2)
            {
                var t = d[k];
                d[k] = d[k + 1];
                d[k + 1] = t;
            }
        else if (x == 3)
            for (int k = 0; k < d.Length; k += 4)
            {
                byte t = d[k], u = d[k + 1];
                d[k] = d[k + 3];
                d[k + 1] = d[k + 2];
                d[k + 2] = u;
                d[k + 3] = t;
            }
        return d;
    }
    // Disco: acha o programa do jogo dentro da imagem, sem copiar nada.
    static byte[] Ler(Stream f, long onde, int n)
    {
        if (onde < 0 || onde + n > f.Length)
            return null;
        f.Position = onde;
        var b = new byte[n];
        int t = 0, q;
        while (t < n && (q = f.Read(b, t, n - t)) > 0)
            t += q;
        return t == n ? b : null;
    }
    public static byte[] DoDisco(string arq)
    {
        using (var f = File.OpenRead(arq)) foreach (var o in new long[] { 0, 0xFB20, 0x20600, 0x2080000,
                                                                          0xFD90000 })
        {
            var c = Ler(f, o + 65536, 28);
            if (c == null || Encoding.ASCII.GetString(c, 0, 20) != "MICROSOFT*XBOX*MEDIA")
                continue;
            long raiz = o + BitConverter.ToUInt32(c, 20) * 2048L;
            var fila = new Stack<int>();
            fila.Push(0);
            for (int voltas = 0; fila.Count > 0 && voltas < 20000; voltas++)
            {
                var h = Ler(f, raiz + fila.Pop() * 4L, 14);
                if (h == null)
                    return null;
                int e = BitConverter.ToUInt16(h, 0), d = BitConverter.ToUInt16(h, 2);
                uint tam = BitConverter.ToUInt32(h, 8);
                if (e != 0 && e != 65535)
                    fila.Push(e);
                if (d != 0 && d != 65535)
                    fila.Push(d);
                var n = Ler(f, f.Position, h[13]);
                if (n == null || (h[12] & 16) != 0 ||
                    !Encoding.ASCII.GetString(n).Equals("default.xex", StringComparison.OrdinalIgnoreCase))
                    continue;
                return tam > 128 << 20 ? null : Ler(f, o + BitConverter.ToUInt32(h, 4) * 2048L, (int)tam);
            }
            return null;
        }
        return null;
    }
    // Devolve o conteudo original, ou null se nao for o arquivo que o projeto aceita.
    public byte[] Original(string arq)
    {
        if (string.IsNullOrEmpty(arq) || !File.Exists(arq))
            return null;
        byte[] d;
        if (!Xbox)
            d = Cartucho(arq);
        else if (Path.GetExtension(arq).ToLowerInvariant() == ".xex")
            d = new FileInfo(arq).Length > 128 << 20 ? null : File.ReadAllBytes(arq);
        else
            d = DoDisco(arq);
        return d != null && Marcas.Contains(Marca3.De(d)) ? d : null;
    }
    // Os arquivos da pessoa que podem servir: Downloads, Documentos e area de trabalho.
    public static string[] Lugares()
    {
        return new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                                    "Downloads"),
                       Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                       Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory) };
    }
    bool Parece(string f)
    {
        var e = Path.GetExtension(f).ToLowerInvariant();
        return Xbox ? e == ".iso" ||
                          Path.GetFileName(f).Equals("default.xex", StringComparison.OrdinalIgnoreCase)
                    : e == ".z64" || e == ".n64" || e == ".v64";
    }
    public List<string> Achados(params string[] pastas)
    {
        var r = new List<string>();
        var fila = new Queue<KeyValuePair<string, int>>(
            pastas.Where(Directory.Exists).Select(x => new KeyValuePair<string, int>(x, 0)));
        int vistas = 0;
        while (fila.Count > 0 && r.Count < 60 && vistas++ < 4000)
        {
            var d = fila.Dequeue();
            try
            {
                r.AddRange(Directory.GetFiles(d.Key).Where(Parece));
                if (d.Value < 3)
                    foreach (var s in Directory.GetDirectories(d.Key))
                        fila.Enqueue(new KeyValuePair<string, int>(s, d.Value + 1));
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
        return r.Distinct()
            .OrderBy(x => Path.GetFileName(x), StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    // ---- A recompilacao, da pagina oficial
    public class Pacote
    {
        public string Link, Soma = "";
        public long Tam;
    }
    public Pacote LerPacote(string json)
    {
        var o = new JavaScriptSerializer { MaxJsonLength = 8000000 }.DeserializeObject(json)
                    as Dictionary<string, object>;
        object l;
        if (o == null || !o.TryGetValue("assets", out l) || !(l is object[]))
            return null;
        Func<Dictionary<string, object>, string, string> s = (d, k) =>
        {
            object v;
            return d.TryGetValue(k, out v) && v != null ? v.ToString() : "";
        };
        foreach (var a in ((object[])l).OfType<Dictionary<string, object>>())
        {
            var n = s(a, "name");
            if (!Regex.IsMatch(n, @"Windows.*\.zip$", RegexOptions.IgnoreCase) ||
                Regex.IsMatch(n, "arm|moddev|pdb-", RegexOptions.IgnoreCase))
                continue;
            var p = new Pacote { Link = s(a, "browser_download_url") };
            long.TryParse(s(a, "size"), out p.Tam);
            var g = s(a, "digest");
            if (g.StartsWith("sha256:"))
                p.Soma = g.Substring(7).ToLowerInvariant();
            return Serve(p) ? p : null;
        }
        return null;
    }
    // O GitHub aceita so 60 consultas por hora de cada internet. Sem resposta, vale a ultima versao
    // conhecida, da mesma pagina.
    Pacote Achar()
    {
        try
        {
            return LerPacote(Texto("https://api.github.com/repos/" + Repo + "/releases/latest"));
        }
        catch (System.Net.WebException)
        {
            if (Reserva == null)
                throw;
            var p = new Pacote { Link = Pagina + "/releases/download/" + Reserva.Link, Tam = Reserva.Tam,
                                 Soma = Reserva.Soma };
            return Serve(p) ? p : null;
        }
    }
    // So o arquivo da pagina do projeto.
    public bool Serve(Pacote p)
    {
        return p.Link.StartsWith(Pagina + "/releases/download/", StringComparison.Ordinal) &&
               p.Link.IndexOf("..") < 0 && p.Tam > 1000000 && p.Tam < 500000000 &&
               (p.Soma == "" || p.Soma.Length == 64);
    }

    public volatile string Fase = "", Erro;
    public volatile int Pct;
    public volatile bool Para; // "", conferindo, errado, baixando, instalando, pronto, erro
    public bool Ocupado
    {
        get {
            return Fase == "conferindo" || Fase == "baixando" || Fase == "instalando";
        }
    }
    public string Frase()
    {
        switch (Fase)
        {
        case "conferindo":
            return Idioma.T("Conferindo o seu arquivo...");
        case "errado":
            return Idioma.T("Este não é o arquivo original que o projeto aceita.");
        case "baixando":
            return string.Format(Idioma.T("Baixando: {0}%"), Pct);
        case "instalando":
            return Idioma.T("Instalando...");
        case "pronto":
            return Idioma.T("Pronto. Já está nos seus jogos.");
        case "erro":
            return Idioma.T(Erro ?? "");
        }
        return "";
    }
    static readonly object trava = new object();
    public static Func<string, string> Texto = Atualiza.Texto;
    public static Func<string, Stream> Abrir = u =>
    {
        var r = Atualiza.Pedir(u).GetResponse();
        if (r.ResponseUri.Scheme != "https")
        {
            r.Dispose();
            throw new InvalidDataException();
        }
        return r.GetResponseStream();
    };
    public void Comecar(string dir, string arquivo, Action muda)
    {
        if (Ocupado)
            return;
        Para = false;
        Pct = 0;
        Fase = "conferindo";
        muda();
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                Fazer(dir, arquivo, muda);
                muda();
            });
    }
    // A ordem importa: primeiro o original, e so com ele certo e que algo e baixado.
    public void Fazer(string dir, string arquivo, Action muda)
    {
        lock (trava)
        {
            var pasta = Pasta(dir);
            var tmp = pasta + ".zip.tmp";
            try
            {
                var original = Original(arquivo);
                if (original == null)
                {
                    Fase = "errado";
                    return;
                }
                var p = Achar();
                if (p == null)
                {
                    Fase = "erro";
                    Erro = "A página oficial não tem uma versão para Windows agora.";
                    return;
                }
                Directory.CreateDirectory(pasta);
                if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(pasta))).AvailableFreeSpace < p.Tam * 6)
                {
                    Fase = "erro";
                    Erro = "O disco está quase cheio. Libere espaço primeiro.";
                    return;
                }
                Fase = "baixando";
                muda();
                using (var e = Abrir(p.Link)) using (var s = File.Create(tmp))
                {
                    var b = new byte[65536];
                    long t = 0;
                    int q;
                    while ((q = e.Read(b, 0, b.Length)) > 0)
                    {
                        if (Para)
                        {
                            Fase = "";
                            return;
                        }
                        t += q;
                        if (t > p.Tam)
                            throw new InvalidDataException();
                        s.Write(b, 0, q);
                        int c = (int)(100 * t / p.Tam);
                        if (c != Pct)
                        {
                            Pct = c;
                            muda();
                        }
                    }
                    if (t != p.Tam)
                        throw new InvalidDataException();
                }
                if (p.Soma != "")
                    using (var f = File.OpenRead(tmp)) using (
                        var h = SHA256.Create()) if (BitConverter.ToString(h.ComputeHash(f))
                                                         .Replace("-", "")
                                                         .ToLowerInvariant() !=
                                                     p.Soma) throw new InvalidDataException();
                Fase = "instalando";
                muda();
                Tirar(tmp, pasta);
                if (!Tem(dir))
                    throw new InvalidDataException();
                if (!Xbox)
                {
                    File.WriteAllText(Path.Combine(pasta, "portable.txt"), "");
                    File.WriteAllBytes(Path.Combine(pasta, Guarda + ".z64"), original);
                } // o progresso fica nesta pasta, e o jogo ja abre com o arquivo da pessoa
                Lojas.Somar(Nome, Programa(dir));
                Fase = "pronto";
            }
            catch (System.Net.WebException e)
            {
                Fase = "erro";
                Erro = Atualiza.Porque(e.Response != null);
            }
            catch (InvalidDataException)
            {
                Fase = "erro";
                Erro = "O arquivo chegou diferente do original. Não instalei.";
            }
            catch (UnauthorizedAccessException)
            {
                Fase = "erro";
                Erro = "Não consegui gravar na pasta do app.";
            }
            catch (IOException)
            {
                Fase = "erro";
                Erro = "Não consegui gravar na pasta do app.";
            }
            catch (Exception)
            {
                Fase = "erro";
                Erro = "Não deu certo. Nada mudou.";
            }
            finally
            {
                try
                {
                    File.Delete(tmp);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }
    }
    // Nada sai da pasta do jogo, e um pacote que incha demais nao abre.
    public static void Tirar(string zip, string pasta)
    {
        var raiz = Path.GetFullPath(pasta).TrimEnd('\\') + "\\";
        using (var z = ZipFile.OpenRead(zip))
        {
            if (z.Entries.Count > 5000 || z.Entries.Sum(x => x.Length) > 1L << 30)
                throw new InvalidDataException();
            var l = z.Entries
                        .Select(x => new KeyValuePair<ZipArchiveEntry, string>(
                                    x, Path.GetFullPath(Path.Combine(raiz, x.FullName.Replace('/', '\\')))))
                        .ToList();
            if (l.Any(x => !x.Value.StartsWith(raiz, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException();
            foreach (var x in l)
            {
                if (x.Key.Name == "")
                {
                    Directory.CreateDirectory(x.Value);
                    continue;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(x.Value));
                x.Key.ExtractToFile(x.Value, true);
            }
        }
    }

    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        Func<int, byte[]> faz = n => Enumerable.Range(0, n).Select(i => (byte)(i * 7 + i / 251)).ToArray();
        yield return r(
            "recomp: a conta e igual a dos projetos",
            Marca3.De(faz(241)) == 0x541b19226f0052e8 && Marca3.De(faz(1024)) == 0xba464919c6bb3ccd &&
                Marca3.De(faz(1025)) == 0x2aa0034e7827ee42 && Marca3.De(faz(5000)) == 0xe69c7c10fe601e8d &&
                Marca3.De(faz(1048583)) == 0x15c2a9ab01df97a9 && Marca3.De(new byte[9]) == 0);
        var d = Path.Combine(pasta, "recomp_teste");
        Directory.CreateDirectory(d);
        var antes = Mapa.Teste;
        var manual = Lojas.Manual;
        var texto = Texto;
        var abrir = Abrir;
        Mapa.Teste = d;
        Lojas.Manual = Path.Combine(d, "adicionados.txt");
        File.Delete(Lojas.Manual);
        try
        {
            Directory.Delete(Path.Combine(d, "recompilados"), true);
        }
        catch (DirectoryNotFoundException)
        {
        }
        var c = faz(1 << 20);
        c[0] = 0x80;
        c[1] = 0x37;
        c[2] = 0x12;
        c[3] = 0x40;
        var v = (byte[])c.Clone();
        for (int k = 0; k < v.Length; k += 2)
        {
            var t = v[k];
            v[k] = v[k + 1];
            v[k + 1] = t;
        }
        var n6 = (byte[])c.Clone();
        for (int k = 0; k < n6.Length; k += 4)
            Array.Reverse(n6, k, 4);
        Func<string, byte[], string> por = (n, b) =>
        {
            var a = Path.Combine(d, n);
            File.WriteAllBytes(a, b);
            return a;
        };
        string fz = por("jogo.z64", c), fv = por("jogo.v64", v), fn = por("jogo.n64", n6);
        c[9]++;
        var ruim = por("ruim.z64", c);
        c[9]--;
        var j = new Recomp { Nome = "Jogo Teste", Repo = "dono/projeto", Exe = "Jogo.exe",
                             Guarda = "x.us",     Precisa = N64,         Marcas = new[] { Marca3.De(c) } };
        yield return r(
            "recomp: aceita o original nos tres formatos",
            new[] { fz, fv, fn }.All(x => j.Original(x) != null && j.Original(x).SequenceEqual(c)));
        yield return r("recomp: recusa arquivo mudado, vazio ou ausente",
                       j.Original(ruim) == null && j.Original(por("curto.z64", new byte[9])) == null &&
                           j.Original(null) == null && j.Original(Path.Combine(d, "nao.z64")) == null);
        // Um disco de mentira: a tabela na raiz com dois arquivos, e o segundo e o programa.
        var xex = faz(6000);
        var iso = new byte[2048 * 60];
        Encoding.ASCII.GetBytes("MICROSOFT*XBOX*MEDIA").CopyTo(iso, 65536);
        BitConverter.GetBytes(40).CopyTo(iso, 65556);
        BitConverter.GetBytes(2048).CopyTo(iso, 65560);
        Action<int, int, int, int, string> item = (p, dir, setor, tam, n) =>
        {
            int o = 40 * 2048 + p;
            BitConverter.GetBytes((ushort)dir).CopyTo(iso, o + 2);
            BitConverter.GetBytes(setor).CopyTo(iso, o + 4);
            BitConverter.GetBytes(tam).CopyTo(iso, o + 8);
            iso[o + 13] = (byte)n.Length;
            Encoding.ASCII.GetBytes(n).CopyTo(iso, o + 14);
        };
        item(0, 8, 50, 10, "a.txt");
        item(32, 0, 45, 6000, "Default.xex");
        xex.CopyTo(iso, 45 * 2048);
        var x3 = new Recomp { Nome = "Disco Teste", Repo = "dono/disco", Exe = "Jogo.exe", Xbox = true,
                              Marcas = new[] { Marca3.De(xex) } };
        yield return r("recomp: acha o programa dentro do disco",
                       x3.Original(por("disco.iso", iso)) != null &&
                           x3.Original(por("default.xex", xex)) != null &&
                           x3.Original(por("lixo.iso", new byte[200000])) == null);
        yield return r("recomp: mostra so arquivos que podem servir",
                       string.Join(",", j.Achados(d).Select(Path.GetFileName)) ==
                               "curto.z64,jogo.n64,jogo.v64,jogo.z64,ruim.z64" &&
                           x3.Achados(d).Count == 3);
        var za = Path.Combine(d, "p.bin");
        File.Delete(za);
        using (var z = ZipFile.Open(za, ZipArchiveMode.Create))
        {
            foreach (var n in new[] { "Jogo.exe", "assets/a.bin" })
                using (var s = z.CreateEntry(n).Open()) s.Write(faz(3000), 0, 3000);
            using (var s = z.CreateEntry("grande.bin", CompressionLevel.NoCompression).Open())
                s.Write(new byte[1100000], 0, 1100000);
        }
        string soma;
        using (var h = SHA256.Create()) soma =
            BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(za))).Replace("-", "").ToLowerInvariant();
        long tz = new FileInfo(za).Length;
        Func<string, string, string> js = (link, dig) =>
            "{\"assets\":[{\"name\":\"J-Linux.zip\",\"size\":1},{\"name\":\"J-Windows-arm64.zip\",\"size\":" +
            "2},{\"name\":\"J-Windows.zip\",\"size\":" +
            tz + ",\"digest\":\"sha256:" + dig + "\",\"browser_download_url\":\"" + link + "\"}]}";
        var bom = "https://github.com/dono/projeto/releases/download/v1/J-Windows.zip";
        int redes = 0;
        var resposta = js(bom, soma);
        Texto = u =>
        {
            redes++;
            return resposta;
        };
        Abrir = u =>
        {
            redes++;
            return File.OpenRead(za);
        };
        yield return r(
            "recomp: so a pagina oficial do projeto",
            j.LerPacote(resposta) != null &&
                j.LerPacote(js("https://github.com/outro/projeto/releases/download/v1/J-Windows.zip",
                               soma)) == null &&
                j.LerPacote(js(bom.Replace("v1", "../../x"), soma)) == null && j.LerPacote("[]") == null);
        j.Fazer(d, ruim,
                () =>
                {});
        yield return r("recomp: sem o original certo nada e baixado", j.Fase == "errado" && redes == 0 &&
                                                                          !Directory.Exists(j.Pasta(d)) &&
                                                                          !File.Exists(Lojas.Manual));
        j.Fazer(d, null,
                () =>
                {});
        yield return r("recomp: sem arquivo nenhum, tambem nao", j.Fase == "errado" && redes == 0);
        resposta = js(bom, new string('a', 64));
        j.Fazer(d, fv,
                () =>
                {});
        yield return r("recomp: pacote trocado no caminho nao instala",
                       j.Fase == "erro" && !j.Tem(d) && !File.Exists(Lojas.Manual));
        resposta = js(bom, soma);
        j.Fazer(d, fv,
                () =>
                {});
        bool ok1 = j.Fase == "pronto" && j.Tem(d) && File.Exists(Path.Combine(j.Pasta(d), @"assets\a.bin")) &&
                   File.ReadAllBytes(Path.Combine(j.Pasta(d), "x.us.z64")).SequenceEqual(c) &&
                   !File.Exists(j.Pasta(d) + ".zip.tmp");
        j.Fazer(d, fz,
                () =>
                {});
        yield return r("recomp: com o original, instala e entra nos jogos uma vez so",
                       ok1 && File.ReadAllLines(Lojas.Manual).Length == 1 &&
                           Lojas.Listar().Count(y => y.Nome == "Jogo Teste") == 1);
        var mau = Path.Combine(d, "mau.bin");
        File.Delete(mau);
        using (var z = ZipFile.Open(mau, ZipArchiveMode.Create)) using (
            var s = z.CreateEntry("../fora.txt").Open()) s.WriteByte(1);
        bool barrou = false;
        try
        {
            Tirar(mau, Path.Combine(d, "recompilados"));
        }
        catch (InvalidDataException)
        {
            barrou = true;
        }
        yield return r("recomp: pacote nao escreve fora da pasta",
                       barrou && !File.Exists(Path.Combine(d, "fora.txt")));
        {
            var link = "";
            Texto = u =>
            { throw new System.Net.WebException(); };
            Abrir = u =>
            {
                link = u;
                return File.OpenRead(za);
            };
            j.Fazer(d, fv,
                    () =>
                    {});
            bool sem = j.Fase == "erro" && link == "";
            j.Reserva = new Pacote { Link = "v1/J-Windows.zip", Tam = tz, Soma = soma };
            j.Fazer(d, fv,
                    () =>
                    {});
            yield return r("recomp: GitHub ocupado usa a ultima versao conhecida",
                           sem && j.Fase == "pronto" && link == bom && Todos.All(x => x.Reserva != null));
        }
        yield return r("recomp: a lista esta completa",
                       Todos.All(x => x.Marcas.Length > 0 && x.Repo.Split('/').Length == 2 &&
                                      x.Exe.EndsWith(".exe") && (x.Xbox || x.Guarda != null) &&
                                      x.Nome.IndexOfAny(Path.GetInvalidFileNameChars()) < 0) &&
                           Todos.Select(x => x.Nome).Distinct().Count() == Todos.Length);
        Mapa.Teste = antes;
        Lojas.Manual = manual;
        Texto = texto;
        Abrir = abrir;
        Lojas.Reler();
    }
}

class JanelaRecomp : Form
{
    readonly string dir;
    readonly Action<string> log;
    readonly Action entrou;
    readonly Panel lista;
    readonly Dictionary<Recomp, KeyValuePair<Label, Button>> linhas =
        new Dictionary<Recomp, KeyValuePair<Label, Button>>();
    public JanelaRecomp(string d, Action<string> l, Action e)
    {
        dir = d;
        log = l;
        entrou = e;
        Text = Idioma.T("Jogos recompilados");
        BackColor = Janela.Fundo;
        ForeColor = Color.FromArgb(255, 243, 226);
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowIcon = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(760, 674);
        Controls.Add(new Label { Text = "Jogos recompilados", Bounds = new Rectangle(22, 16, 700, 38),
                                 Font = new Font("Segoe UI Semibold", 18) });
        Controls.Add(
            new Label { Text = "Versões para PC feitas por fãs. O app baixa só a recompilação, da página " +
                               "oficial de cada projeto. O jogo é seu: sem o arquivo original, nada é " +
                               "baixado. O app não traz jogos nem indica onde achar.",
                        Bounds = new Rectangle(24, 58, 712, 46), ForeColor = Janela.Claro,
                        Font = new Font("Segoe UI", 9.75f) });
        lista = new Panel { Bounds = new Rectangle(24, 116, 730, 546), AutoScroll = true };
        Controls.Add(lista);
        int y = 0;
        foreach (var x in Recomp.Todos)
        {
            var r = x;
            var c = new Cartao { Bounds = new Rectangle(0, y, 706, 62), BackColor = Janela.Linha };
            y += 68;
            c.Controls.Add(Forma.Texto(r.Nome, new Rectangle(18, 9, 360, 24),
                                       new Font("Segoe UI Semibold", 11f), Color.FromArgb(255, 243, 226)));
            var t = Forma.Texto("", new Rectangle(18, 33, 370, 22), new Font("Segoe UI", 9f), Janela.Claro);
            c.Controls.Add(t);
            var p = Janela.Botao("Página oficial", new Rectangle(396, 13, 130, 36), Janela.Cinza);
            p.Font = new Font("Segoe UI", 9.25f);
            p.Click += (s, a) => Vai(r.Pagina);
            c.Controls.Add(p);
            var b = Janela.Botao("Meu arquivo original", new Rectangle(534, 13, 158, 36), Janela.Cinza);
            b.Font = new Font("Segoe UI", 9.25f);
            b.Click += (s, a) =>
            {
                if (r.Tem(dir))
                    Vai(r.Pasta(dir));
                else
                    Escolher(r);
            };
            c.Controls.Add(b);
            linhas[r] = new KeyValuePair<Label, Button>(t, b);
            lista.Controls.Add(c);
            Ver(r);
        }
    }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Janela.BarraEscura(Handle);
        Janela.RolagemEscura(lista);
    }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        foreach (var r in Recomp.Todos)
            r.Para = true;
        base.OnFormClosing(e);
    }
    void Vai(string s)
    {
        try
        {
            Process.Start(new ProcessStartInfo(s) { UseShellExecute = true });
        }
        catch (Exception x)
        {
            log("ERRO ao abrir: " + x.Message);
        }
    }
    void Ver(Recomp r)
    {
        var k = linhas[r];
        bool tem = r.Tem(dir);
        k.Key.Text = r.Fase != "" ? r.Frase() : tem ? Idioma.T("Instalado") : Idioma.T(r.Precisa);
        k.Key.ForeColor = r.Fase != "" ? Color.FromArgb(255, 243, 226) : Janela.Claro;
        k.Value.Text = tem && !r.Ocupado ? Idioma.T("Abrir a pasta") : Idioma.T("Meu arquivo original");
        k.Value.Enabled = !r.Ocupado;
    }
    void Escolher(Recomp r)
    {
        string f;
        using (var d = new OpenFileDialog {
            Title = Idioma.T("Escolha o seu arquivo original") + " (" + r.Tipos + ")",
            Filter = r.Tipos + "|" + (r.Xbox ? "*.iso;default.xex" : "*.z64;*.n64;*.v64")
        })
        {
            if (d.ShowDialog(this) != DialogResult.OK)
                return;
            f = d.FileName;
        }
        bool avisou = false;
        r.Comecar(dir, f,
                  () =>
                  {
                      try
                      {
                          BeginInvoke((Action)(() =>
                                               {
                                                   Ver(r);
                                                   if (r.Fase == "pronto" && !avisou)
                                                   {
                                                       avisou = true;
                                                       log("Recompilado instalado: " + r.Nome);
                                                       entrou();
                                                   }
                                                   else if (r.Fase == "erro")
                                                       log("AVISO: recompilado " + r.Nome + ": " + r.Erro);
                                               }));
                      }
                      catch (InvalidOperationException)
                      {
                      }
                  });
    }
}

partial class Inicio
{
    // ---- Modo console: a lista, o arquivo da pessoa e o andamento.
    Recomp rec;
    List<string> recArqs;
    int recPag;
    Action recVolta;
    const int PREC = 5;
    void VerRecomp(Action volta, int qual = 0)
    {
        if (volta != null)
            recVolta = volta;
        Painel("recomp", "Jogos recompilados",
               "Versões para PC feitas por fãs. O app baixa só a recompilação. O jogo é seu: sem o arquivo " +
               "original, nada é baixado.");
        int n = 0;
        foreach (var x in Recomp.Todos)
        {
            var r = x;
            int k = n++;
            Por(r.Nome,
                () =>
                {
                    recArqs = null;
                    recPag = 0;
                    VerUmRecomp(r);
                },
                r.Tem(dir) ? "Certo" : "Baixar",
                r.Ocupado    ? r.Frase()
                : r.Tem(dir) ? null
                             : r.Precisa,
                null, r.Tem(dir) ? "Instalado" : null, r.Ocupado);
        }
        opcao = qual;
        PeDoPainel();
        Marcar();
    }
    void VerUmRecomp(Recomp r)
    {
        rec = r;
        if (r.Ocupado)
        {
            AndarRecomp();
            return;
        }
        if (r.Tem(dir))
        {
            Painel("recompum", r.Nome,
                   r.Fase == "pronto" ? r.Xbox
                                            ? "Pronto. Na primeira vez, o próprio jogo pede os seus arquivos."
                                            : "Pronto. Já está nos seus jogos."
                                      : "Já está instalado neste PC.");
            Por("Jogar",
                () =>
                {
                    var f = todas.FirstOrDefault(z => z.G.Abrir == r.Programa(dir));
                    if (f != null)
                    {
                        Fechar();
                        Jogar(f);
                    }
                },
                "Jogar");
            DoRecomp(r);
            return;
        }
        if (recArqs == null)
        {
            Painel("recompum", r.Nome, "Procurando o seu arquivo original neste PC.");
            PeDoPainel();
            ThreadPool.QueueUserWorkItem(
                _ =>
                {
                    var l = r.Achados(Recomp.Lugares());
                    Dispatcher.BeginInvoke((Action)(() =>
                                                    {
                                                        recArqs = l;
                                                        if (modo == "recompum" && rec == r)
                                                            VerUmRecomp(r);
                                                    }));
                });
            return;
        }
        int pags = Math.Max(1, (recArqs.Count + PREC - 1) / PREC);
        recPag = Math.Max(0, Math.Min(recPag, pags - 1));
        var pede = Idioma.T("O projeto pede") + ": " + Idioma.T(r.Precisa) + " (" + r.Tipos + ").";
        Painel("recompum", r.Nome,
               (r.Fase == "errado" || r.Fase == "erro" ? r.Frase() + " " : "") + pede + " " +
                   Idioma.T(recArqs.Count == 0 ? "Ponha o seu arquivo na pasta Downloads e procure de novo."
                                               : "Escolha o seu arquivo original."));
        foreach (var a in recArqs.Skip(recPag * PREC).Take(PREC))
        {
            var x = a;
            Por(Path.GetFileName(x),
                () =>
                {
                    AndarRecomp();
                    r.Comecar(dir, x, () => Dispatcher.BeginInvoke((Action)(() => MudouRecomp(r))));
                },
                "Console", "Confere o arquivo e baixa a recompilação");
        }
        if (pags > 1)
            Por("Mais arquivos",
                () =>
                {
                    recPag = (recPag + 1) % pags;
                    VerUmRecomp(r);
                },
                "Mais", recPag + 1 + " / " + pags);
        Por("Procurar de novo",
            () =>
            {
                recArqs = null;
                r.Fase = "";
                VerUmRecomp(r);
            },
            "Reiniciar");
        DoRecomp(r);
    }
    void DoRecomp(Recomp r)
    {
        if (Web.Navegador() != null)
            Por("Página oficial",
                () =>
                {
                    Fechar();
                    daCasa = true;
                    AbrirSite(r.Pagina);
                },
                "Navegador");
        PeDoPainel();
        Marcar();
    }
    void AndarRecomp()
    {
        Painel("recompvai", rec.Nome, rec.Fase == "" ? "Conferindo o seu arquivo..." : rec.Frase());
        Por("Continuar por trás", () => VerRecomp(null, Array.IndexOf(Recomp.Todos, rec)), "Desfazer");
        Por("Cancelar",
            () =>
            { rec.Para = true; },
            "Fechar");
        PeDoPainel();
        Marcar();
    }
    void MudouRecomp(Recomp r)
    {
        if (r.Fase == "pronto" && todas.All(z => z.G.Abrir != r.Programa(dir)))
        {
            todas.Add(new Ficha { G = new Jogo(r.Nome, "") { Titulo = r.Nome, Abrir = r.Programa(dir) },
                                  Id = "", Icone = r.Programa(dir), Info = "", Ultima = "" });
            if (fichas.Count > 0)
                Rearrumar(fichas[sel]);
            leuLivros = DateTime.MinValue;
        }
        if (rec != r || modo != "recompvai")
            return;
        if (r.Ocupado)
        {
            int q = opcao;
            AndarRecomp();
            opcao = q;
            Marcar();
            return;
        }
        Toque.Tocar(r.Fase == "pronto" ? "pronto" : "voltar");
        VerUmRecomp(r);
    }
    bool NoRecomp(Tecla t)
    {
        if (t != Tecla.Voltar || !modo.StartsWith("recomp"))
            return false;
        Toque.Tocar("voltar");
        if (modo == "recomp")
        {
            if (recVolta != null)
                recVolta();
            else
                Fechar();
        }
        else
        {
            if (!rec.Ocupado && rec.Fase != "pronto")
                rec.Fase = "";
            VerRecomp(null, Array.IndexOf(Recomp.Todos, rec));
        }
        return true;
    }
}
