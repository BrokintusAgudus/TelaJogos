// A conquista no mesmo instante da Steam. Ela anota neste PC, na hora, cada aviso que poe por cima do jogo e
// a imagem que ele usa: a imagem diz qual conquista foi. Aqui so se le esse arquivo de texto da Steam. O jogo
// nunca e tocado.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using IOPath = System.IO.Path;

class EspiaSteam
{
    const int MAX = 262144;
    readonly string arq, id;
    long pos = -1;
    string resto = "";
    DateTime aviso = DateTime.MinValue;
    public double Larg, Alto; // tamanho do aviso da Steam, em pontos da tela
    public EspiaSteam(string steam, string jogo)
    {
        arq = IOPath.Combine(steam, @"logs\webhelper.txt");
        id = jogo;
        Mudou();
        if (pos < 0) pos = 0; // arquivo criado depois de abrir o jogo
    }
    // So o tamanho do arquivo, por uma porta que fica aberta (so leitura; a Steam segue livre para escrever,
    // trocar e apagar): abrir a cada olhada custava caro. A cada 2 segundos confere se ele foi trocado.
    FileStream porta;
    DateTime feito;
    int olhadas;
    long Tamanho()
    {
        if (porta != null && ++olhadas % 30 != 0)
            return porta.Length;
        var f = new FileInfo(arq);
        bool ha = f.Exists;
        if (porta != null && (!ha || f.CreationTimeUtc != feito || f.Length < pos))
        {
            porta.Dispose();
            porta = null;
            if (pos > 0)
            {
                pos = 0;
                resto = "";
            }
        }
        if (!ha)
            return -1;
        if (porta == null)
        {
            porta = new FileStream(arq, FileMode.Open, FileAccess.Read,
                                   FileShare.ReadWrite | FileShare.Delete, 1);
            feito = f.CreationTimeUtc;
        }
        return porta.Length;
    }
    // Na primeira vez marca onde ele esta: o que ja passou nao interessa.
    public bool Mudou()
    {
        long n;
        try
        {
            n = Tamanho();
        }
        catch (Exception)
        {
            if (porta != null)
            {
                porta.Dispose();
                porta = null;
            }
            return false;
        }
        if (n < 0)
            return false;
        if (pos < 0)
        {
            pos = n;
            return false;
        }
        if (n < pos)
        {
            pos = 0;
            resto = "";
        }
        return n > pos;
    }
    public void Largar()
    {
        if (porta != null)
        {
            porta.Dispose();
            porta = null;
        }
    }
    // As imagens das conquistas avisadas desde a ultima olhada.
    public List<string> Ler(DateTime agora)
    {
        var r = new List<string>();
        string s;
        try
        {
            using (var f = new FileStream(arq, FileMode.Open, FileAccess.Read,
                                          FileShare.ReadWrite | FileShare.Delete))
            {
                long n = f.Length;
                if (n - pos > MAX)
                {
                    pos = n - MAX;
                    resto = "";
                }
                f.Position = pos;
                var b = new byte[(int)Math.Max(0, n - pos)];
                int k = 0, q;
                while (k < b.Length && (q = f.Read(b, k, b.Length - k)) > 0)
                    k += q;
                pos += k;
                s = resto + Encoding.UTF8.GetString(b, 0, k);
            }
        }
        catch (IOException)
        {
            return r;
        }
        catch (UnauthorizedAccessException)
        {
            return r;
        }
        int fim = s.LastIndexOf('\n');
        resto = s.Substring(fim + 1);
        if (resto.Length > 4096)
            resto = "";
        if (fim < 0)
            return r;
        foreach (var l in s.Substring(0, fim).Split('\n'))
        {
            bool abre = l.Contains("CreatingPopup name:notificationtoasts_uid" + id + "-");
            if (!abre && !l.Contains("/achievements/" + id + "/"))
                continue;
            DateTime q;
            if (l.Length < 21 ||
                !DateTime.TryParseExact(l.Substring(1, 19), "yyyy-MM-dd HH:mm:ss",
                                        CultureInfo.InvariantCulture, DateTimeStyles.None, out q) ||
                Math.Abs((agora - q).TotalSeconds) > 5)
                continue;
            if (abre)
            {
                var m = Regex.Match(l, @"\) (\d+)[\d.]*x(\d+)");
                double w, h;
                if (!m.Success || !double.TryParse(m.Groups[1].Value, out w) ||
                    !double.TryParse(m.Groups[2].Value, out h) || h < 1)
                    continue;
                bool conquista = w / h > 3.7;
                aviso = conquista ? q : DateTime.MinValue;
                if (conquista)
                {
                    Larg = w;
                    Alto = h;
                }
                continue;
            } // os outros avisos dela sao mais altos
            var i = Regex.Match(l, @"/achievements/\d+/([0-9a-f]{40}\.(jpg|png))");
            if (i.Success && Math.Abs((q - aviso).TotalSeconds) <= 1 && !r.Contains(i.Groups[1].Value))
                r.Add(i.Groups[1].Value);
        }
        return r;
    }

    // O que a conta tem deste jogo, do arquivo que a Steam guarda no PC: grupo e posicao de cada conquista, e
    // quando. null = nao deu para ler.
    public static Dictionary<string, DateTime> Feitas(string steam, string pasta, string id)
    {
        try
        {
            var u = Regex.Match(pasta ?? "", @"[\\/]userdata[\\/](\d+)[\\/]", RegexOptions.IgnoreCase);
            if (!u.Success)
                return null;
            var a = IOPath.Combine(steam,
                                   @"appcache\stats\UserGameStats_" + u.Groups[1].Value + "_" + id + ".bin");
            if (!File.Exists(a))
                return null;
            var o = Contas.Binario(Contas.Bytes(a));
            if (o == null)
                return null;
            var c = Contas.Sub(o, "cache") ?? o;
            var r = new Dictionary<string, DateTime>();
            foreach (var g in c)
            {
                var t = Contas.Sub(g.Value as Dictionary<string, object>, "AchievementTimes");
                if (t != null)
                    foreach (var x in t)
                    {
                        double q;
                        if (double.TryParse(Convert.ToString(x.Value, CultureInfo.InvariantCulture),
                                            NumberStyles.Any, CultureInfo.InvariantCulture, out q) &&
                            q > 0)
                            r[g.Key + ":" + x.Key] = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                                                         .AddSeconds(q)
                                                         .ToLocalTime();
                    }
            }
            return r;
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

    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var st = IOPath.Combine(pasta, "steam_espia");
        Directory.CreateDirectory(IOPath.Combine(st, "logs"));
        var a = IOPath.Combine(st, @"logs\webhelper.txt");
        var h = new DateTime(2026, 12, 27, 16, 46, 7);
        const string HO = "[2026-12-27 16:46:07] ", I1 = "fb7097c54af91995a06b2e945adc28a73426de19.jpg",
                     I2 = "8f8e23c0c65a73cf980475c2cdc89f0ccca136a3.jpg";
        Func<string, string, string> abre = (j, t) =>
            HO + "SP: CreatingPopup name:notificationtoasts_uid" + j +
            "-105_uid22184 browser:1 parent:0 (-2147483648.00, -2147483648.00) " + t +
            ": url:about:blank\r\n";
        Func<string, string, string> img = (j, i) =>
            HO +
            ("SP: STARTUP ResourceHandler slow 7.0ms " +
             "request:https://steamloopback.host/clientassets/achievements/") +
            j + "/" + i + "\r\n";
        File.WriteAllText(a, abre("77", "566.00x140.00") + img("77", I1));
        var e = new EspiaSteam(st, "77");
        bool velho = !e.Mudou();
        File.AppendAllText(a, abre("77", "566.00x140.00") + img("77", I2).Substring(0, 60));
        bool meio = e.Mudou() && e.Ler(h).Count == 0;
        File.AppendAllText(a, img("77", I2).Substring(60));
        var r = e.Mudou() ? e.Ler(h.AddSeconds(1)) : new List<string>();
        yield return ok("conquista na hora: le a imagem do aviso da Steam, mesmo escrita em pedacos",
                        velho && meio && r.Count == 1 && r[0] == I2 && e.Larg == 566 && e.Alto == 140 &&
                            !e.Mudou());
        File.AppendAllText(a, abre("77", "566.00x180.00") + img("77", I1));
        bool outro = e.Ler(h).Count == 0;
        File.AppendAllText(a, abre("88", "566.00x140.00") + img("88", I1));
        bool jogo = e.Ler(h).Count == 0;
        File.AppendAllText(a, abre("77", "566.00x140.00") + img("77", I1));
        bool passado = e.Ler(h.AddMinutes(3)).Count == 0;
        yield return ok("conquista na hora: outro tipo de aviso, outro jogo e aviso antigo nao contam",
                        outro && jogo && passado);
        File.Move(a, a + ".velho");
        File.WriteAllText(a, abre("77", "283.00x70.00") + img("77", I1));
        r = new List<string>();
        for (int k = 0; k < 31 && r.Count == 0; k++)
            if (e.Mudou())
                r = e.Ler(h);
        File.Delete(a);
        File.Delete(a + ".velho");
        for (int k = 0; k < 30; k++)
            e.Mudou();
        yield return ok("conquista na hora: arquivo trocado pela Steam nao perde nem quebra",
                        r.Count == 1 && e.Alto == 70 && !e.Mudou() && e.Ler(h).Count == 0);
    }
}
