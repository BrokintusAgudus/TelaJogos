// Raio-x do jogo: junta o que o app mediu na ultima partida com o disco onde o jogo esta e diz o que vale a
// pena mudar. So le; quem decide e a pessoa. Sem medida, nao ha palpite.
using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

static class Raiox
{
    public class Dados
    {
        public string Disco = "", Tipo = "", Melhor = "";
        public double Travadas, Mem, LivreMelhor, Livre, Total, Tam;
        public int Fps, Piores, Hz, Erros;
        public bool Cheia, Velho, Criando;
    }
    const double GB = 1073741824.0;

    // ---- Que disco e este: "nvme", "ssd", "hdd", "usb" ou "" quando o Windows nao diz.
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(string n, uint a, uint c, IntPtr s, uint d,
                                                                         uint f, IntPtr t);
    [DllImport("kernel32", SetLastError = true)]
    static extern bool DeviceIoControl(Microsoft.Win32.SafeHandles.SafeFileHandle h, uint c, byte[] e, int te,
                                       byte[] s, int ts, out int veio, IntPtr o);
    public static string Tipo(string letra, out int numero)
    {
        numero = -1;
        // Sem pedir leitura nem escrita: so a ficha do disco, e nao precisa de administrador.
        using (var h = CreateFileW(@"\\.\" + letra + ":", 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
        {
            if (h.IsInvalid)
                return "";
            int v;
            var s = new byte[1024];
            if (DeviceIoControl(h, 0x2D1080, null, 0, s, 12, out v, IntPtr.Zero) && v >= 8)
                numero = BitConverter.ToInt32(s, 4);
            int bus = DeviceIoControl(h, 0x2D1400, new byte[12], 12, s, s.Length, out v, IntPtr.Zero) && v >= 32
                          ? BitConverter.ToInt32(s, 28)
                          : 0;
            var gira = new byte[12];
            gira[0] = 7;
            bool sabe = DeviceIoControl(h, 0x2D1400, gira, 12, s, s.Length, out v, IntPtr.Zero) && v >= 9;
            return Nome(bus, sabe, sabe && s[8] != 0);
        }
    }
    public static string Nome(int bus, bool sabe, bool gira)
    {
        return bus == 17 ? "nvme" : bus == 7 ? "usb" : !sabe ? "" : gira ? "hdd" : bus == 11 || bus == 3 ? "ssd" : "";
    }
    // Quantas vezes, em 7 dias, o Windows precisou repetir leitura ou achou erro neste disco.
    static int Erros(int numero)
    {
        if (numero < 0)
            return 0;
        int n = 0;
        var q = "*[System[Provider[@Name='disk'] and (EventID=7 or EventID=51 or EventID=153) and " +
                "TimeCreated[@SystemTime>'" + DateTime.UtcNow.AddDays(-7).ToString("o") + "']]]";
        try
        {
            using (var r = new EventLogReader(new EventLogQuery("System", PathType.LogName, q)))
                for (var e = r.ReadEvent(); e != null; e = r.ReadEvent())
                    using (e)
                        if (e.Properties.Count > 0 &&
                            Regex.IsMatch(Convert.ToString(e.Properties[0].Value) ?? "",
                                          @"Harddisk" + numero + @"(\\|$)", RegexOptions.IgnoreCase))
                            n++;
        }
        catch (EventLogException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return n;
    }
    static long Soma(DirectoryInfo d)
    {
        long t = 0;
        try
        {
            foreach (var f in d.GetFiles())
                t += f.Length;
            foreach (var s in d.GetDirectories())
                if ((s.Attributes & FileAttributes.ReparsePoint) == 0)
                    t += Soma(s);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return t;
    }
    // A ultima linha deste jogo no diario de partidas.
    public static void DaPartida(IEnumerable<string> linhas, string titulo, Dados d)
    {
        var l = linhas.LastOrDefault(x => x.IndexOf("  " + titulo + ": ", StringComparison.OrdinalIgnoreCase) >= 0);
        if (l == null)
            return;
        var m = Regex.Match(l, @"memória ([\d.,]+) GB");
        double v;
        if (m.Success && double.TryParse(m.Groups[1].Value.Replace(',', '.'), NumberStyles.Float,
                                         CultureInfo.InvariantCulture, out v))
            d.Mem = v;
        d.Cheia = l.Contains("memória de vídeo cheia");
        m = Regex.Match(l, @"(\d+) FPS \((\d+) nos piores momentos\), ([\d.,]+) travadas por minuto");
        if (m.Success && double.TryParse(m.Groups[3].Value.Replace(',', '.'), NumberStyles.Float,
                                         CultureInfo.InvariantCulture, out v))
        {
            d.Fps = int.Parse(m.Groups[1].Value);
            d.Piores = int.Parse(m.Groups[2].Value);
            d.Travadas = v;
        }
    }
    // Com rapido, pula o que obriga a varrer a pasta do jogo e o registro do Windows.
    public static Dados Juntar(string dir, Jogo g, string pasta, int hz, Exame e, bool rapido = false)
    {
        var d = new Dados { Hz = hz, Velho = e != null && e.Velho, Criando = NivelConsole.Ligado(dir, g.Nome) };
        var h = Historico.Ler(dir).LastOrDefault(x => x.Nome == g.Nome);
        if (h != null)
        {
            d.Fps = h.Fps;
            d.Piores = h.Piores;
            d.Travadas = h.Travadas;
        }
        try
        {
            var f = Path.Combine(dir, "partidas.txt");
            if (File.Exists(f))
                DaPartida(File.ReadAllLines(f, Encoding.UTF8), g.Titulo, d);
            if (pasta == null || pasta.Length < 3 || pasta[1] != ':' || !Directory.Exists(pasta))
                return d;
            d.Disco = pasta.Substring(0, 1).ToUpperInvariant();
            int n, x;
            d.Tipo = Tipo(d.Disco, out n);
            if (rapido)
                return d;
            d.Erros = Erros(n);
            var eu = new DriveInfo(d.Disco);
            d.Livre = eu.AvailableFreeSpace / GB;
            d.Total = eu.TotalSize / GB;
            if (d.Tipo == "nvme" || d.Tipo == "")
                return d;
            d.Tam = Soma(new DirectoryInfo(pasta)) / GB;
            foreach (var o in DriveInfo.GetDrives().Where(
                         q => q.DriveType == DriveType.Fixed && q.IsReady && q.Name[0] != d.Disco[0]))
            {
                var t = Tipo(o.Name.Substring(0, 1), out x);
                if (Forca(t) > Forca(d.Tipo) &&
                    (d.Melhor == "" || o.AvailableFreeSpace / GB > d.LivreMelhor))
                {
                    d.Melhor = o.Name.Substring(0, 1) + "|" + t;
                    d.LivreMelhor = o.AvailableFreeSpace / GB;
                }
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return d;
    }
    // Uma linha por jogo, para a lista: o que foi medido, sem conselho. Vazio quando o jogo vai bem.
    public static string Curto(Dados d)
    {
        var o = new List<string>();
        if (d.Cheia)
            o.Add(Idioma.T("Memória de vídeo cheia"));
        if (d.Travadas >= 8)
            o.Add(string.Format(Idioma.T("{0} travadas por minuto"), Math.Round(d.Travadas)));
        // Disco lento so conta com o jogo ja medido: instalado e nunca aberto nao tem queixa.
        if (o.Count > 0 && (d.Tipo == "hdd" || d.Tipo == "usb"))
            o.Add(Idioma.T(d.Tipo == "hdd" ? "HD comum" : "Disco USB"));
        return string.Join("  ·  ", o.ToArray());
    }
    public static double Peso(Dados d)
    {
        return d.Travadas + (d.Cheia ? 20 : 0);
    }
    static int Forca(string t)
    {
        return t == "nvme" ? 3 : t == "ssd" ? 2 : t == "hdd" ? 1 : 0;
    }
    static string Gb(double v)
    {
        return Math.Round(v) + " GB";
    }
    // Da mais importante para a menos. Cada dica diz o que foi medido e o que fazer.
    public static List<string> Pensar(Dados d)
    {
        var o = new List<string>();
        bool engasga = d.Travadas >= 8;
        if (d.Erros > 0)
            o.Add("O Windows precisou repetir leituras no disco " + d.Disco + ": " + d.Erros +
                  (d.Erros == 1 ? " vez" : " vezes") + " em 7 dias. Guarde uma cópia do que importa e confira o cabo " +
                  "e a porta do disco. Isso também pode travar o jogo.");
        if (d.Cheia)
            o.Add("A memória de vídeo encheu na última partida (" + d.Mem.ToString("0.0", new CultureInfo("pt-BR")) +
                  " GB). Baixe as texturas um nível dentro do jogo. Com ela cheia, o jogo troca texturas o tempo " +
                  "todo e engasga.");
        if (d.Tipo == "hdd" || d.Tipo == "usb" || d.Tipo == "ssd" && engasga && !d.Velho)
        {
            var s = d.Tipo == "hdd" ? "O jogo está num HD comum (" + d.Disco + ":), o tipo mais lento para carregar."
                    : d.Tipo == "usb" ? "O jogo está num disco USB (" + d.Disco + ":), que pode demorar para carregar."
                    : "O jogo está num SSD SATA (" + d.Disco + ":), que lê até uns 550 MB por segundo. Jogo de mundo " +
                      "aberto busca texturas enquanto você anda e pode engasgar.";
            if (d.Melhor != "")
            {
                var p = d.Melhor.Split('|');
                bool cabe = d.LivreMelhor > d.Tam * 1.1 + 15;
                s += " O " + p[0] + ": é " + (p[1] == "nvme" ? "um SSD NVMe, mais rápido" : "um SSD, mais rápido") +
                     (cabe ? ", e o jogo cabe lá (" + Gb(d.Tam) + " de " + Gb(d.LivreMelhor) + " livres). Mova pela loja."
                           : ". O jogo tem " + Gb(d.Tam) + " e lá há " + Gb(d.LivreMelhor) +
                                 " livres: libere mais " + Gb(Math.Max(1, d.Tam * 1.1 + 15 - d.LivreMelhor)) +
                                 " antes de mover, para o disco não ficar cheio.");
                if (cabe && d.Criando)
                    s += " Antes de mover, use Voltar como estava e ligue a otimização de novo depois.";
            }
            o.Add(s);
        }
        if (d.Total > 0 && d.Livre < Math.Max(15, d.Total * 0.08))
            o.Add("O disco " + d.Disco + ": está quase cheio (" + Gb(d.Livre) + " livres). Libere espaço: SSD cheio " +
                  "fica mais lento.");
        if (d.Fps > 0 && d.Hz > 0 && d.Fps > d.Hz * 1.1)
            o.Add("O jogo fez " + d.Fps + " imagens por segundo e a tela mostra " + d.Hz + ". Limite o jogo a " +
                  (d.Hz >= 90 ? d.Hz - 3 : d.Hz) + (d.Criando ? " ou crie menos quadros" : "") +
                  ": sobra placa e fica mais estável.");
        if (engasga && o.Count == 0)
            o.Add("O jogo travou " + Math.Round(d.Travadas) + " vezes por minuto na última partida. Feche programas " +
                  "pesados e tente a Resposta rápida.");
        return o;
    }

    public static IEnumerable<string> Testar()
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + "raio-x: " + n;
        var a = new Dados { Hz = 100, Disco = "E", Tipo = "ssd",
                            Melhor = "F|nvme", LivreMelhor = 124, Tam = 90, Livre = 325, Total = 953 };
        DaPartida(new[] { "01/01 12:33  Jogo B: 57 min, memória 3,0 GB. Tudo normal.",
                          "01/01 12:33  Jogo A: 57 min, 136 FPS (41 nos piores momentos), 39,8 travadas por minuto, memória 7,6 GB. Atenção: memória de vídeo cheia, " +
                              "baixe as texturas." },
                  "Jogo A", a);
        var l = Pensar(a);
        yield return r("memoria cheia, SSD SATA e FPS acima da tela",
                       a.Cheia && a.Mem == 7.6 && a.Fps == 136 && a.Travadas == 39.8 && l.Count == 3 && l[0].Contains("7,6 GB") && l[1].Contains("NVMe") &&
                           l[1].Contains("cabe") && l[2].Contains("a 97"));
        a.Tam = 120;
        yield return r("nao manda mover o que nao cabe", !Pensar(a)[1].Contains("Mova") && Pensar(a)[1].Contains("libere mais 23 GB"));
        yield return r("jogo liso no SSD SATA nao ganha palpite",
                       Pensar(new Dados { Hz = 100, Fps = 99, Travadas = 1, Disco = "E", Tipo = "ssd", Livre = 300,
                                          Total = 900, Melhor = "F|nvme", LivreMelhor = 300, Tam = 50 }).Count == 0);
        yield return r("HD comum, disco com erro e disco cheio",
                       Pensar(new Dados { Disco = "D", Tipo = "hdd", Erros = 4, Livre = 9, Total = 931 }).Count == 3);
        yield return r("lista: diz o que mediu e cala quando vai bem",
                       Curto(a).Contains("40") && Curto(new Dados { Tipo = "hdd", Fps = 60 }) == "" &&
                           Peso(a) > Peso(new Dados { Travadas = 30 }));
        var todas = new List<string>(Atualiza.DESTA);
        foreach (var t in new[] { "ssd", "hdd", "usb" })
            foreach (var m in new[] { "F|nvme", "F|ssd", "" })
                foreach (var tam in new[] { 20, 200 })
                    todas.AddRange(Pensar(new Dados { Disco = "E", Tipo = t, Melhor = m, LivreMelhor = 120, Tam = tam,
                                                      Livre = 9, Total = 900, Hz = 100, Fps = 136, Travadas = 30,
                                                      Cheia = true, Mem = 7.6, Erros = tam / 20, Criando = tam == 20 }));
        todas.AddRange(Pensar(new Dados { Travadas = 12 }));
        var falta = Idioma.SemTraducao(todas);
        yield return r("conselhos e novidades nos cinco idiomas" + (falta == "" ? "" : ": " + falta), falta == "");
        yield return r("separa NVMe, SSD, HD e USB", Nome(17, true, false) == "nvme" && Nome(11, true, false) == "ssd" &&
                                                         Nome(11, true, true) == "hdd" && Nome(7, true, false) == "usb" &&
                                                         Nome(11, false, false) == "");
    }
}
