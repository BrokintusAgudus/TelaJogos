// Progresso dos downloads da Steam dentro do app. O arquivo do jogo so ganha a porcentagem no fim, entao o
// app junta duas coisas: o diario da Steam (o que comecou e o tamanho) e quanto a Steam ja gravou no disco.
// Sem esse numero, vale a internet recebida.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

class Download
{
    public string Id = "", Nome = "";
    public int Feito = -1;
    public long Vel;
    public int Falta = -1;
    public bool Instalando; // Feito -1 = ainda nao da para saber
    public string Porcento
    {
        get {
            return Instalando ? "Instalando" : Feito >= 0 ? Feito + "%" : "Baixando";
        }
    }
    public string Detalhe
    {
        get {
            var l = new List<string>();
            if (Instalando)
                l.Add("Quase pronto");
            else
            {
                if (Vel > 0)
                    l.Add(Velocidade(Vel));
                if (Falta >= 0)
                    l.Add(Falta < 60 ? "Falta menos de 1 min" : "Faltam " + Tempo(Falta));
            }
            return string.Join("  ·  ", l);
        }
    }
    public string Resumo
    {
        get
        {
            return Nome + "  ·  " + Porcento + (Detalhe == "" ? "" : "\n" + Detalhe) +
                "\n" + (Instalando ? "Ver instalação na Steam" : "Abrir a Steam para pausar ou retomar");
        }
    }
    public static string Velocidade(long b)
    {
        double m = b / 1048576.0;
        return (m >= 10 ? m.ToString("0") : m.ToString("0.0")) + " MB/s";
    }
    static string Tempo(int s)
    {
        int m = (s + 30) / 60;
        return m < 60 ? m + " min" : m / 60 + " h" + (m % 60 > 0 ? " " + m % 60 + " min" : "");
    }

    // O app da bandeja mede; o modo console so le daqui.
    static string Arq(string dir)
    {
        return Path.Combine(dir, "baixando.txt");
    }
    public static void Gravar(string dir, Download d, string fim)
    {
        try
        {
            File.WriteAllText(Arq(dir),
                              string.Join("\t", DateTime.UtcNow.Ticks, fim,
                                          d == null ? ""
                                                    : string.Join("\t", d.Id, d.Nome, d.Feito, d.Vel, d.Falta,
                                                                  d.Instalando ? 1 : 0)));
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    public static Download Ler(string dir, out string fim)
    {
        fim = "";
        try
        {
            if (!File.Exists(Arq(dir)))
                return null;
            var p = File.ReadAllText(Arq(dir)).Split('\t');
            long q;
            if (p.Length < 2 || !long.TryParse(p[0], out q))
                return null;
            fim = p[1];
            if (p.Length < 8 || Math.Abs((DateTime.UtcNow.Ticks - q) / 1e7) > 6)
                return null;
            return new Download { Id = p[2],
                                  Nome = p[3],
                                  Feito = int.Parse(p[4]),
                                  Vel = long.Parse(p[5]),
                                  Falta = int.Parse(p[6]),
                                  Instalando = p[7] == "1" };
        }
        catch (IOException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
    }
}

class Rastreio
{
    const double SOBRA = 1.05; // a internet recebida e uns 5% maior que o download (medido em 25/12/2026)
    class Conta
    {
        public long Antes, Total, Rede = -1, NoDisco, Ocupa, Disco = -1;
        public bool Baixa, Instala;
    }
    readonly string arq, memo;
    readonly Dictionary<string, Conta> l = new Dictionary<string, Conta>();
    readonly Queue<KeyValuePair<DateTime, long>> medidas = new Queue<KeyValuePair<DateTime, long>>(),
                                                 partes = new Queue<KeyValuePair<DateTime, long>>();
    Func<long> disco;
    long pos = -1;
    string resto = "";
    readonly Func<string, string> nome;
    int maior;
    string idAntes = "";
    public Download Agora { get; private set; }
    public string Terminou { get; private set; } // nome do jogo que acabou de ser baixado, so nessa passada
    static readonly Regex linha = new Regex(
        @"^\[([\d-]+ [\d:]+)\] AppID (\d+) (update started : download (\d+)/(\d+)(?:.*? stage " +
        @"(?<sa>\d+)/(?<sb>\d+))?|(?:App update|state) changed : (.*)|finished update|(?<canc>update canceled))");
    DateTime leuAcf = DateTime.MinValue, sessao;
    readonly HashSet<string> parados = new HashSet<string>();
    void Parar(string id)
    {
        l.Remove(id);
        parados.Add(id);
        if (cacheAcf != null && cacheAcf.Id == id) cacheAcf = null;
    }
    Download cacheAcf;
    public Rastreio(string steam, string memoria, Func<string, string> n)
    {
        arq = steam == null ? null : Path.Combine(steam, @"logs\content_log.txt");
        memo = memoria;
        nome = n;
    }

    // desde = quando a Steam abriu (nulo = fechada). rede = bytes recebidos pelo PC; so e pedido quando ha
    // download.
    public Download Passo(DateTime? desde, DateTime t, Func<long> rede, Func<long> gravou = null,
                          Func<string, int> porAcf = null)
    {
        disco = gravou;
        Terminou = null;
        if (sessao != desde.GetValueOrDefault())
        {
            sessao = desde.GetValueOrDefault();
            l.Clear();
            parados.Clear();
            cacheAcf = null;
            leuAcf = DateTime.MinValue;
            pos = -1;
            resto = idAntes = "";
            Limpar();
        }
        if (arq == null || desde == null) return Agora = null;
        bool primeira = pos < 0;
        Ler(desde.Value, t, rede, primeira);
        var a = l.FirstOrDefault(x => x.Value.Baixa);
        if (a.Value == null)
            a = l.FirstOrDefault(x => x.Value.Instala && x.Value.Total > 0);
        if (a.Value == null)
        {
            if (Mapa.Teste == null && (t - leuAcf).TotalSeconds >= (cacheAcf == null ? 10 : 2))
            {
                leuAcf = t;
                cacheAcf = Contas.BaixandoAgora();
            }
            if (cacheAcf != null && !parados.Contains(cacheAcf.Id) && Mapa.Teste == null)
            {
                long rAcf = rede(), velAcf = (long)(Ritmo(medidas, t, rAcf) / SOBRA);
                cacheAcf.Vel = velAcf;
                return Agora = cacheAcf;
            }
            Limpar();
            return Agora = null;
        }
        cacheAcf = null;
        var c = a.Value;
        if (a.Key != idAntes)
        {
            idAntes = a.Key;
            maior = 0;
            Limpar();
        }
        if (c.Instala && !c.Baixa)
            return Agora = new Download { Id = a.Key, Nome = nome(a.Key), Feito = 100, Instalando = true };
        long r = rede(), vel = (long)(Ritmo(medidas, t, r) / SOBRA);
        var d = new Download { Id = a.Key, Nome = nome(a.Key), Vel = vel };
        double feito = -1, total = c.Total, passo = vel;
        long g = disco != null && c.Ocupa > 0 && c.Disco >= 0 ? disco() : -1;
        if (g >= c.Disco && g >= 0)
        {
            total = c.Ocupa;
            feito = c.NoDisco + g - c.Disco;
            passo = Ritmo(partes, t, g);
        }
        else if (c.Rede >= 0 && r >= c.Rede && c.Total > 0)
            feito = c.Antes + (r - c.Rede) / SOBRA;
        if (feito >= 0)
        {
            feito = Math.Min(total * 0.99, feito);
            maior = Math.Max(maior, (int)(feito * 100 / total));
            d.Feito = maior;
            if (passo > 50000)
            {
                double f = (total - feito) / passo;
                falta = falta < 0 || (t - faltaEm).TotalSeconds > 10
                            ? f
                            : Math.Max(0, falta - (t - faltaEm).TotalSeconds) * 0.9 + f * 0.1;
                faltaEm = t;
                d.Falta = (int)Math.Min(359999, falta);
            }
        }
        else if (porAcf != null)
        {
            int acf = porAcf(a.Key);
            if (acf >= 0 && acf < 100)
            {
                maior = Math.Max(maior, acf);
                d.Feito = maior;
            }
        }
        return Agora = d;
    }
    // Media dos ultimos 20 segundos: o numero na tela nao fica pulando.
    double falta = -1;
    DateTime faltaEm;
    void Limpar()
    {
        medidas.Clear();
        partes.Clear();
        falta = -1;
    }
    static double Ritmo(Queue<KeyValuePair<DateTime, long>> l, DateTime t, long v)
    {
        l.Enqueue(new KeyValuePair<DateTime, long>(t, v));
        while (l.Count > 2 && (t - l.Peek().Key).TotalSeconds > 20)
            l.Dequeue();
        double s = (t - l.Peek().Key).TotalSeconds;
        return s >= 1 ? Math.Max(0, v - l.Peek().Value) / s : 0;
    }
    void Ler(DateTime desde, DateTime t, Func<long> rede, bool primeira)
    {
        try
        {
            if (!File.Exists(arq))
                return;
            using (var f = new FileStream(arq, FileMode.Open, FileAccess.Read,
                                          FileShare.ReadWrite | FileShare.Delete))
            {
                if (primeira)
                    pos = Math.Max(0, f.Length - 2000000);
                if (f.Length < pos)
                {
                    pos = 0;
                    resto = "";
                }
                if (f.Length == pos)
                    return;
                f.Position = pos;
                var b = new byte[f.Length - pos];
                int n = f.Read(b, 0, b.Length);
                pos += n;
                var s = resto + Encoding.UTF8.GetString(b, 0, n);
                int u = s.LastIndexOf('\n');
                resto = s.Substring(u + 1);
                if (u < 0)
                    return;
                foreach (var x in s.Substring(0, u).Split('\n'))
                {
                    var m = linha.Match(x);
                    DateTime q;
                    if (!m.Success ||
                        !DateTime.TryParseExact(m.Groups[1].Value, "yyyy-MM-dd HH:mm:ss",
                                                CultureInfo.InvariantCulture, DateTimeStyles.None, out q) ||
                        q < desde.AddSeconds(-2))
                        continue;
                    Uma(m, q, t, rede);
                }
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    void Uma(Match m, DateTime q, DateTime t, Func<long> rede)
    {
        var id = m.Groups[2].Value;
        Conta c;
        if (!l.TryGetValue(id, out c))
            l[id] = c = new Conta();
        if (m.Groups[4].Success)
        {
            c.Antes = long.Parse(m.Groups[4].Value);
            c.Total = long.Parse(m.Groups[5].Value);
            var ch = id + "|" + m.Groups[1].Value;
            c.Rede = c.Disco = -1;
            c.NoDisco = c.Ocupa = 0;
            if (m.Groups["sb"].Success)
            {
                c.NoDisco = long.Parse(m.Groups["sa"].Value);
                c.Ocupa = long.Parse(m.Groups["sb"].Value);
            }
            if ((t - q).TotalSeconds < 5)
            {
                c.Rede = rede();
                if (disco != null)
                    c.Disco = disco();
                Lembrar(ch + "|" + c.Rede + "|" + c.Disco);
            }
            else
            {
                var g = (Lembrado() ?? "").Split('|');
                if (g.Length >= 3 && g[0] + "|" + g[1] == ch)
                {
                    long.TryParse(g[2], out c.Rede);
                    if (g.Length < 4 || !long.TryParse(g[3], out c.Disco))
                        c.Disco = -1;
                }
            }
            if (id == idAntes)
            {
                maior = 0;
                Limpar();
            }
        }
        else if (m.Groups["canc"].Success)
            Parar(id);
        else if (m.Groups[6].Success)
        {
            var e = m.Groups[6].Value.Trim();
            if (e == "None" || e.Contains("Stopping") || e.Contains("Paused") ||
                e.Contains("Suspended") || e.Contains("Uninstalling"))
                Parar(id);
            else
            {
                c.Baixa = e.Contains("Downloading");
                if (c.Baixa) parados.Remove(id);
                c.Instala = !c.Baixa && (e.Contains("Committing") || e.Contains("Staging")) &&
                            !e.Contains("Preallocating") && !e.Contains("Reconfiguring");
            }
        }
        else
        {
            if (c.Total > 0 && (t - q).TotalSeconds < 10) Terminou = nome(id);
            Parar(id);
        }
    }
    void Lembrar(string s)
    {
        try
        {
            if (memo != null)
                File.WriteAllText(memo, s);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    string Lembrado()
    {
        try
        {
            return memo != null && File.Exists(memo) ? File.ReadAllText(memo) : null;
        }
        catch (IOException)
        {
            return null;
        }
    }
    public static long Gravou()
    {
        return pidSteam == 0 ? -1 : Vigia.Gravou(pidSteam);
    }
    static DateTime viuSteam;
    static DateTime? abriu;
    static uint pidSteam; // a lista de programas ja esta na mao: so pergunta a hora quando a Steam muda
    public static DateTime? SteamDesde()
    {
        if ((DateTime.Now - viuSteam).TotalSeconds < 5)
            return abriu;
        viuSteam = DateTime.Now;
        uint id = Vigia.Foto()
                      .Where(x => string.Equals(x.Value, "steam", StringComparison.OrdinalIgnoreCase))
                      .Select(x => x.Key)
                      .FirstOrDefault();
        if (id == pidSteam)
            return abriu;
        pidSteam = id;
        abriu = null;
        if (id == 0)
            return null;
        try
        {
            using (var p = Process.GetProcessById((int)id)) abriu = p.StartTime;
        }
        catch (ArgumentException)
        {
            pidSteam = 0;
        }
        catch (Exception)
        {
            abriu = DateTime.Now.AddHours(-12);
        }
        return abriu;
    }

    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var d = Path.Combine(pasta, "baixar_teste");
        Directory.CreateDirectory(Path.Combine(d, "logs"));
        var f = Path.Combine(d, @"logs\content_log.txt");
        var memo = Path.Combine(d, "memo.txt");
        var t = new DateTime(2026, 12, 25, 18, 57, 41);
        var velho = t.AddDays(-1);
        Func<DateTime, string, string> li = (q, s) =>
            "[" + q.ToString("yyyy-MM-dd HH:mm:ss") + "] AppID " + s + "\r\n";
        File.WriteAllText(f, li(velho, "7 update started : download 0/900, store 0/0") +
                                 li(velho, "7 App update changed : Running Update,Downloading,Staging,"));
        long rede = 5000000;
        Func<long> r = () => rede;
        Func<string, string> nome = x => "Jogo " + x;
        var z = new Rastreio(d, memo, nome);
        yield return ok("downloads: sobra de antes da Steam abrir nao conta",
                        z.Passo(t.AddHours(-1), t, r) == null);
        File.AppendAllText(f, li(t, "10 update started : download 0/1000000000, store 0/0, stage 0/9 ") +
                                  li(t, "10 App update changed : Running Update,Downloading,Staging,"));
        var a = z.Passo(t.AddHours(-1), t, r);
        for (int i = 1; i <= 10; i++)
        {
            rede += 42000000;
            a = z.Passo(t.AddHours(-1), t.AddSeconds(i), r);
        }
        yield return ok("downloads: porcentagem, velocidade e tempo",
                        a != null && a.Nome == "Jogo 10" && a.Feito == 40 &&
                            Math.Abs(a.Vel - 40000000) < 200000 && a.Falta >= 14 && a.Falta <= 16);
        var y = new Rastreio(d, memo, nome);
        var b2 = y.Passo(t.AddHours(-1), t.AddSeconds(20), r);
        yield return ok("downloads: app reaberto no meio continua de onde estava",
                        b2 != null && b2.Feito == 40);
        File.Delete(memo);
        var w = new Rastreio(d, memo, nome);
        b2 = w.Passo(t.AddHours(-1), t.AddSeconds(20), r);
        yield return ok("downloads: sem saber o comeco, nao inventa porcentagem",
                        b2 != null && b2.Feito == -1 && b2.Porcento == "Baixando");
        File.AppendAllText(f, li(t.AddSeconds(30), "10 App update changed : Running Update,Committing,"));
        a = z.Passo(t.AddHours(-1), t.AddSeconds(30), r);
        bool inst = a != null && a.Instalando;
        File.AppendAllText(f, li(t.AddSeconds(31), "10 finished update, 1 mounted depots") +
                                  li(t.AddSeconds(31), "10 App update changed : None"));
        a = z.Passo(t.AddHours(-1), t.AddSeconds(31), r);
        yield return ok("downloads: instala, avisa e termina", inst && a == null && z.Terminou == "Jogo 10");
        long gravado = 700;
        Func<long> gr = () => gravado;
        var v2 = new Rastreio(d, memo, nome);
        v2.Passo(t.AddHours(-1), t.AddSeconds(40), r, gr);
        File.AppendAllText(
            f, li(t.AddSeconds(50), "12 update started : download 0/400000000, store 0/0, reuse 0/0, delta " +
                                    "0/0, stage 0/3000000000 ") +
                   li(t.AddSeconds(50), "12 App update changed : Running Update,Downloading,Staging,"));
        a = v2.Passo(t.AddHours(-1), t.AddSeconds(50), r, gr);
        for (int i = 1; i <= 25; i++)
        {
            rede += 90000000;
            gravado += i % 2 == 0 ? 80000000 : 40000000;
            a = v2.Passo(t.AddHours(-1), t.AddSeconds(50 + i), r, gr);
        }
        yield return ok("downloads: vale o que ja esta no disco, sem contar a internet de outros programas",
                        a != null && a.Feito == 49 && a.Falta >= 22 && a.Falta <= 28);
        var v3 = new Rastreio(d, memo, nome);
        a = v3.Passo(t.AddHours(-1), t.AddSeconds(76), r, gr);
        yield return ok("downloads: app reaberto lembra o disco tambem", a != null && a.Feito == 49);
        string fim;
        Download.Gravar(d, new Download { Id = "10", Nome = "Jogo", Feito = 40, Vel = 9, Falta = 3 },
                        "desligar");
        a = Download.Ler(d, out fim);
        yield return ok("downloads: o modo console recebe",
                        a != null && a.Nome == "Jogo" && a.Feito == 40 && fim == "desligar");
        Download.Gravar(d, null, "");
        yield return ok("downloads: o modo console ve que acabou",
                        Download.Ler(d, out fim) == null && fim == "");
        yield return ok(
            "downloads: textos",
            new Download { Vel = 23 << 20, Falta = 130 }.Detalhe == "23 MB/s  ·  Faltam 2 min" &&
                new Download { Vel = 2 << 20, Falta = 7500 }.Detalhe.EndsWith("Faltam 2 h 5 min"));
        var f2 = Path.Combine(d, "baixar_pausa");
        Directory.CreateDirectory(Path.Combine(f2, "logs"));
        var fp = Path.Combine(f2, @"logs\content_log.txt");
        File.WriteAllText(fp,
                          li(t.AddSeconds(80), "14 update started : download 0/500000000, store 0/0") +
                              li(t.AddSeconds(80), "14 App update changed : Running Update,Preallocating,"));
        var v4 = new Rastreio(f2, null, nome);
        var pre = v4.Passo(t.AddHours(-1), t.AddSeconds(81), r, gr);
        File.AppendAllText(
            fp, li(t.AddSeconds(82), "14 App update changed : Running Update,Downloading,Staging,") +
                    li(t.AddSeconds(83), "14 update canceled : Disabled (Suspended)"));
        var canc = v4.Passo(t.AddHours(-1), t.AddSeconds(84), r, gr);
        yield return ok("downloads: prealocando ou pausado nao finge instalando",
                        pre == null && canc == null);
        yield return ok("downloads: fila, pausa e desinstalação não são transferências",
            !Contas.AtualizacaoAtiva(8) && !Contas.AtualizacaoAtiva(1026) &&
            !Contas.AtualizacaoAtiva(256 | 512) && !Contas.AtualizacaoAtiva(2048) &&
            Contas.AtualizacaoAtiva(256 | 1024));
        File.AppendAllText(fp, li(t.AddSeconds(85), "14 App update changed : Running Update,Downloading,") +
                               li(t.AddSeconds(86), "14 App update changed : Paused,Downloading,"));
        bool pausou = v4.Passo(t.AddHours(-1), t.AddSeconds(87), r, gr) == null;
        File.AppendAllText(fp, li(t.AddSeconds(88), "14 App update changed : Running Update,Downloading,"));
        var retomou = v4.Passo(t.AddHours(-1), t.AddSeconds(89), r, gr);
        File.AppendAllText(fp, li(t.AddSeconds(90), "14 finished update"));
        yield return ok("downloads: pausa, retomada e conclusão sem linha None",
            pausou && retomou != null && retomou.Resumo.Contains("Jogo 14") &&
            v4.Passo(t.AddHours(-1), t.AddSeconds(91), r, gr) == null);
    }
}

// O que o PC faz quando os downloads terminarem.
static class Depois
{
    public static readonly string[] Todos = { "", "suspender", "desligar" };
    public static string Proximo(string f)
    {
        return Todos[(Array.IndexOf(Todos, f ?? "") + 1) % 3];
    }
    public static string Frase(string f)
    {
        var s = Texto(f);
        return "Ao terminar: " + char.ToLower(s[0]) + s.Substring(1);
    }
    public static string Texto(string f)
    {
        return f == "desligar" ? "Desligar o PC" : f == "suspender" ? "Suspender o PC" : "Deixar ligado";
    }
}

// Conta 60 segundos antes de desligar; qualquer pessoa na frente do PC consegue cancelar.
class AvisoFim : Form
{
    int s = 60;
    public AvisoFim(string fim, Func<bool> mexeu, string titulo = "Os downloads terminaram")
    {
        Text = "TelaJogos";
        FormBorderStyle = FormBorderStyle.None;
        TopMost = true;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(460, 196);
        BackColor = Color.FromArgb(31, 21, 18);
        ForeColor = Color.FromArgb(255, 243, 226);
        Font = new Font("Segoe UI", 11);
        Paint += (a, b) =>
        {
            using (var p = new Pen(Color.FromArgb(75, 54, 48)))
                b.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        };
        Controls.Add(new Label { Text = titulo, Bounds = new Rectangle(24, 22, 412, 32),
                                 Font = new Font("Segoe UI Semibold", 15), BackColor = BackColor });
        var l = new Label { Bounds = new Rectangle(25, 60, 412, 44), ForeColor = Janela.Claro,
                            BackColor = BackColor };
        Controls.Add(l);
        var no = Janela.Botao("Cancelar", new Rectangle(24, 126, 200, 44), Janela.Acento);
        no.DialogResult = DialogResult.Cancel;
        var ja = Janela.Botao(fim == "desligar"    ? "Desligar já"
                              : fim == "reiniciar" ? "Reiniciar já"
                                                   : "Suspender já",
                              new Rectangle(236, 126, 200, 44), Janela.Cinza);
        ja.DialogResult = DialogResult.OK;
        Controls.Add(no);
        Controls.Add(ja);
        AcceptButton = CancelButton = no;
        Action m = () => l.Text = (fim == "desligar"    ? "O PC desliga em "
                                   : fim == "reiniciar" ? "O PC reinicia em "
                                                        : "O PC suspende em ") +
                                  s + " segundos. Para cancelar, aperte qualquer botão do controle.";
        m();
        mexeu();
        int k = 0;
        var t = new Timer { Interval = 250 };
        t.Tick += (a, b) =>
        {
            if (k > 3 && mexeu())
            {
                t.Stop();
                DialogResult = DialogResult.Cancel;
                return;
            }
            if (++k % 4 != 0)
                return;
            if (--s <= 0)
            {
                t.Stop();
                DialogResult = DialogResult.OK;
            }
            else
                m();
        };
        // Clareia e assenta no lugar; ao fechar, apaga em vez de sumir.
        Opacity = 0;
        var rl = System.Diagnostics.Stopwatch.StartNew();
        int topo = 0;
        var en = new Pulso(this, () =>
                                 {});
        Action passo = () =>
        {
            double q = rl.Elapsed.TotalSeconds;
            Opacity = Deslize.Macio(q / 0.35);
            Top = topo + (int)Math.Round(22 * (1 - Deslize.Freia(q / Deslize.ENTRA)));
            Deslize.Anota("AvisoFim", Top - topo, Opacity);
            if (q > Deslize.ENTRA)
                en.Stop();
        };
        en = new Pulso(this, passo);
        Shown += (a, b) =>
        {
            topo = Top;
            rl.Restart();
            en.Start();
            t.Start();
            Activate();
        };
        FormClosing += (a, b) =>
        {
            en.Stop();
            t.Stop();
            double de = Opacity;
            rl.Restart();
            while (rl.Elapsed.TotalSeconds < 0.2)
            {
                Opacity = de * (1 - Deslize.Macio(rl.Elapsed.TotalSeconds / 0.2));
                Update();
                Deslize.Anota("AvisoFim", 0, Opacity);
                Pulso.Quadro();
            }
            Opacity = 0;
        };
        FormClosed += (a, b) =>
        {
            t.Dispose();
            en.Dispose();
        };
    }
}

// Cartao do download na lateral da janela.
class CartaoBaixar : Panel
{
    Download d;
    string fim = "", chave = null;
    int fila;
    public CartaoBaixar()
    {
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        BackColor = Janela.Lateral;
        AccessibleRole = AccessibleRole.PushButton;
    }
    public void Ver(Download x, int naFila, string f)
    {
        var c = (x == null ? "" : x.Id + x.Nome + x.Porcento + x.Detalhe) + "|" + naFila + "|" + f;
        if (c == chave)
            return;
        chave = c;
        d = x;
        fila = naFila;
        fim = f;
        Visible = true;
        AccessibleName = d == null ? "Downloads" : d.Nome + " " + d.Porcento;
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var p = Forma.Redondo(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), 9)) using (
            var b = new SolidBrush(Janela.Linha)) g.FillPath(b, p);
        const TextFormatFlags F = TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis |
                                  TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter;
        int w = Width - 28;
        using (var n = new Font("Segoe UI Semibold", 9.5f)) using (var q = new Font("Segoe UI", 8.5f))
        {
            if (d == null)
            {
                string rt = fila > 0 ? fila + " na fila" : Idioma.T("Abrir");
                int lr = TextRenderer.MeasureText(g, rt, q, new Size(120, 20), F).Width;
                TextRenderer.DrawText(g, rt, q, new Rectangle(Width - 14 - lr, 10, lr + 2, 20),
                                      fila > 0 ? Color.FromArgb(255, 206, 134) : Janela.Claro, F);
                TextRenderer.DrawText(g, Idioma.T("Downloads"), n, new Rectangle(14, 10, w - lr - 8, 20),
                                      Color.FromArgb(255, 243, 226), F);
            }
            else
            {
                var pc = d.Porcento;
                int lp = TextRenderer.MeasureText(g, pc, n, new Size(200, 20), F).Width;
                TextRenderer.DrawText(g, pc, n, new Rectangle(Width - 14 - lp, 10, lp + 2, 20),
                                      Color.FromArgb(255, 243, 226), F);
                TextRenderer.DrawText(g, d.Nome, n, new Rectangle(14, 10, w - lp - 10, 20),
                                      Color.FromArgb(255, 243, 226), F);
                using (var b = new SolidBrush(Color.FromArgb(87, 64, 57))) g.FillRectangle(b, 14, 37, w, 4);
                if (d.Feito >= 0)
                    g.FillRectangle(Brushes.White, 14, 37, Math.Max(3, w * d.Feito / 100), 4);
                TextRenderer.DrawText(g, d.Detalhe, q, new Rectangle(14, 47, w, 18), Janela.Claro, F);
            }
            int y = d == null ? 36 : 68;
            TextRenderer.DrawText(
                g, d == null && fim == "" ? Idioma.T("Desligar ou suspender no fim") : Depois.Frase(fim), q,
                new Rectangle(14, y, w, 18), fim == "" ? Janela.Claro : Color.FromArgb(255, 243, 226), F);
        }
    }
}
