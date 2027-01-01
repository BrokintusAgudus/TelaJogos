// TelaJogos: percebe a tela em uso e deixa os graficos dos jogos prontos para ela.
// So le e grava arquivos de configuracao, e so com o jogo fechado. Nao toca nos processos dos jogos.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

class Chave
{
    public string Id;
    public Regex Rx;
    public string LG;
}

class Jogo
{
    public string Nome, Arquivo, Titulo, Abrir, Args;
    public string Casa = Tela.TV;
    public Func<string> Onde;
    public Func<Dictionary<string, string>, bool> Limitado, Pode, Gerados;
    public List<string[]> Degraus = new List<string[]>();
    public string[] Procs, Res;
    public List<Chave> Chaves = new List<Chave>();
    public Jogo(string n, string a, params string[] p)
    {
        Nome = n;
        Arquivo = a;
        Procs = p;
    }
    public Jogo Info(string titulo, string res, string abrir = null, string args = null)
    {
        Titulo = titulo;
        Res = res.Split(' ');
        Abrir = abrir;
        Args = args;
        return this;
    }
    // Ajustes que pesam na placa, do que menos se nota para o que mais se nota: id, valor atual, valor mais
    // leve, nome.
    public Jogo Degrau(string id, string de, string para, string nome)
    {
        Degraus.Add(new[] { id, de, para, nome });
        return this;
    }
    public Jogo K(string id, string rx, string lg = null)
    {
        Chaves.Add(new Chave { Id = id, Rx = new Regex(rx, RegexOptions.Multiline), LG = lg });
        return this;
    }
}

static class Tela
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DD
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Str;
        public int Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string ID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Key;
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplayDevicesW(string d, uint i, ref DD x, uint f);
    // TV = tela grande; LG = tela rapida. Os codigos sao so um valor inicial: Telas.Reconhecer descobre os
    // deste PC.
    public class Dados
    {
        public string Id, Nome;
        public int W, H, Hz;
    }
    public static Dados Grande =
                            new Dados { Id = "EPL0102", Nome = "Tela grande", W = 3840, H = 2160, Hz = 60 },
                        Rapida =
                            new Dados { Id = "GSM5C8D", Nome = "Tela rápida", W = 1920, H = 1080, Hz = 100 };
    public static string TV
    {
        get {
            return Grande.Id;
        }
    }
    public static string LG
    {
        get {
            return Rapida.Id;
        }
    }
    public static bool Uma
    {
        get {
            return Grande.Id == Rapida.Id;
        }
    }
    static Dados Linha(string[] p)
    {
        return new Dados { Id = p[0], Nome = p[1], W = int.Parse(p[3]), H = int.Parse(p[4]),
                           Hz = int.Parse(p[5]) };
    }
    public static void Usar(string[] g, string[] r)
    {
        var a = Linha(g);
        var b = Linha(r);
        Grande = a;
        Rapida = b;
    }
    public static Dados De(string id)
    {
        return id == TV ? Grande : id == LG ? Rapida : null;
    }
    public static string Frase(string id)
    {
        var n = NomeDe(id);
        return n.StartsWith("Monitor") ? "o m" + n.Substring(1)
               : n.StartsWith("Tela")  ? "a t" + n.Substring(1)
               : n.StartsWith("TV")    ? "a " + n
                                       : "a tela " + n;
    }
    // A saída do novo perfil segue a tela. Ajustes de qualidade são feitos dentro do jogo.
    public static string Valor(Dados d, string que)
    {
        if (d == null) return null;
        return (que == "W" ? d.W : que == "H" ? d.H : d.Hz).ToString();
    }

    // Tela ativa na saida principal. Se as duas estiverem duplicadas, vale o monitor LG (1080p serve para
    // ambas).
    public static string Atual()
    {
        for (uint i = 0; i < 16; i++)
        {
            var d = new DD();
            d.cb = Marshal.SizeOf(typeof(DD));
            if (!EnumDisplayDevicesW(null, i, ref d, 0))
                break;
            if ((d.Flags & 5) != 5)
                continue; // ligada + principal
            var ativos = new List<string>();
            for (uint j = 0; j < 8; j++)
            {
                var m = new DD();
                m.cb = d.cb;
                if (!EnumDisplayDevicesW(d.Name, j, ref m, 0))
                    break;
                var p = (m.ID ?? "").Split('\\');
                if ((m.Flags & 1) == 1 && p.Length > 1)
                    ativos.Add(p[1]);
            }
            if (ativos.Contains(LG))
                return LG;
            return ativos.FirstOrDefault();
        }
        return null;
    }
    // Em que saida do Windows (\\.\DISPLAY1...) esta tela esta ligada. null = apagada.
    public static string Saida(string id)
    {
        for (uint i = 0; i < 16; i++)
        {
            var d = new DD();
            d.cb = Marshal.SizeOf(typeof(DD));
            if (!EnumDisplayDevicesW(null, i, ref d, 0))
                break;
            if ((d.Flags & 1) == 0)
                continue;
            for (uint j = 0; j < 8; j++)
            {
                var m = new DD();
                m.cb = d.cb;
                if (!EnumDisplayDevicesW(d.Name, j, ref m, 0))
                    break;
                var p = (m.ID ?? "").Split('\\');
                if ((m.Flags & 1) == 1 && p.Length > 1 && p[1] == id)
                    return d.Name;
            }
        }
        return null;
    }
    public static string NomeDe(string id)
    {
        var d = De(id);
        return d == null ? "Tela " + id : d.Nome;
    }
}

partial class Motor
{
    static readonly Encoding E = Encoding.GetEncoding(28591); // preserva os bytes
    readonly string dir;
    public readonly List<Jogo> Jogos;
    public Motor(string d, List<Jogo> j)
    {
        dir = d;
        Jogos = j;
        Directory.CreateDirectory(P("perfis"));
        Directory.CreateDirectory(P("originais"));
    }
    string P(string s)
    {
        return Path.Combine(dir, s);
    }
    string Perfil(Jogo g, string tela)
    {
        return P("perfis\\" + g.Nome + "." + tela + ".txt");
    }
    string Estado(Jogo g)
    {
        return P("perfis\\" + g.Nome + ".estado");
    }

    public void Log(string s)
    {
        try
        {
            var f = P("registro.txt");
            if (File.Exists(f) && new FileInfo(f).Length > 500000)
                File.WriteAllText(f, "");
            File.AppendAllText(f, DateTime.Now.ToString("dd/MM HH:mm:ss ") + s + "\r\n", Encoding.UTF8);
        }
        catch (IOException)
        {
        }
    }

    static Dictionary<string, string> Ler(Jogo g, string t)
    {
        var r = new Dictionary<string, string>();
        foreach (var c in g.Chaves)
        {
            var m = c.Rx.Matches(t);
            if (m.Count == 1)
                r[c.Id] = m[0].Groups[1].Value;
        }
        return r;
    }
    static void Salvar(string f, Dictionary<string, string> v)
    {
        Gravar(f, E.GetBytes(string.Concat(v.Select(k => k.Key + "\t" + k.Value + "\r\n").ToArray())));
    }
    void Marcar(Jogo g, string s)
    {
        Gravar(Estado(g), E.GetBytes(s));
    }
    static Dictionary<string, string> Abrir(string f)
    {
        return File.ReadAllLines(f, E)
            .Where(l => l.Contains("\t"))
            .ToDictionary(l => l.Substring(0, l.IndexOf('\t')), l => l.Substring(l.IndexOf('\t') + 1));
    }

    string Original(Jogo g)
    {
        return P("originais\\" + g.Nome + "-" + Path.GetFileName(g.Arquivo));
    }

    // Grava num arquivo ao lado e troca de uma vez: se o PC cair no meio, o arquivo do jogo continua inteiro.
    public static void Gravar(string f, byte[] b)
    {
        string tmp = f + ".telajogos";
        using (var s = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            s.Write(b, 0, b.Length);
            s.Flush(true);
        }
        for (int i = 0;; i++) // antivirus ou o proprio jogo podem segurar o arquivo por um instante
            try
            {
                if (File.Exists(f))
                    File.Replace(tmp, f, null);
                else
                    File.Move(tmp, f);
                return;
            }
            catch (Exception e)
            {
                if (i < 8 && (e is IOException || e is UnauthorizedAccessException) && File.Exists(tmp))
                {
                    Thread.Sleep(80);
                    continue;
                }
                File.Delete(tmp);
                throw;
            }
    }

    public bool Pendente(Jogo g, string tela)
    {
        try
        {
            if (tela == null || !File.Exists(g.Arquivo))
                return false;
            return !File.Exists(Estado(g)) || File.ReadAllText(Estado(g)) != tela + "|0";
        }
        catch (IOException)
        {
            return true;
        }
    }

    // Resolucao que esta gravada agora no arquivo do jogo (null = nao achei).
    public string Resolucao(Jogo g)
    {
        try
        {
            if (!File.Exists(g.Arquivo))
                return null;
            var v = Ler(g, E.GetString(File.ReadAllBytes(g.Arquivo)));
            return g.Res.All(v.ContainsKey) ? string.Join("x", g.Res.Select(k => v[k]).ToArray())
                                            : "resolução desconhecida";
        }
        catch (IOException)
        {
            return "ocupado";
        }
    }

    public void Restaurar(Jogo g, string tela)
    {
        if (!File.Exists(Original(g)))
            return;
        var o = Ler(g, E.GetString(File.ReadAllBytes(Original(g))));
        var b = File.ReadAllBytes(g.Arquivo);
        var t = Trocar(g, E.GetString(b), o);
        File.WriteAllBytes(P("originais\\" + g.Nome + "-ultimo.bak"), b);
        Gravar(g.Arquivo, E.GetBytes(t.Key));
        foreach (var f in Directory.GetFiles(P("perfis"), g.Nome + ".*"))
            File.Delete(f);
        new Busca(dir).Esquecer(g.Nome);
        foreach (var x in new[] { Tela.TV, Tela.LG })
            new Provas(dir).Tirar(g.Nome + "|" + x);
        Log(g.Nome + ": ajustes originais restaurados");
        Passo(g, tela, false);
    }
    // O jogo tem limite de FPS e mesmo assim a placa ficou no maximo: baixa UM ajuste para a proxima vez. So
    // com o jogo fechado.
    static readonly string[] niveis = { "Low", "Medium", "High" };
    public string Aliviar(Jogo g, string tela)
    {
        var t = Mexer(g, tela, false, false);
        return t == null ? null : t.Nome;
    }
    // A placa sobrou a partida inteira: sobe UM ajuste, menos os que ja nao aguentaram.
    public string Subir(Jogo g, string tela)
    {
        var t = Mexer(g, tela, true, false);
        return t == null ? null : t.Nome;
    }
    // O jogo esta criando quadros (DLSS/FSR)? Nesse caso o FPS medido e maior que o real.
    public bool CriaQuadros(Jogo g)
    {
        try
        {
            return g.Gerados != null && File.Exists(g.Arquivo) &&
                   g.Gerados(Ler(g, E.GetString(File.ReadAllBytes(g.Arquivo))));
        }
        catch (IOException)
        {
            return false;
        }
    }
    public bool Desfazer(Jogo g, string tela, Mudanca p)
    {
        if (!File.Exists(g.Arquivo) || !File.Exists(Estado(g)) || File.ReadAllText(Estado(g)) != tela + "|0")
            return false;
        var b = File.ReadAllBytes(g.Arquivo);
        var t = E.GetString(b);
        var v = Ler(g, t);
        string x;
        if (!v.TryGetValue(p.Id, out x) || x != p.Para)
            return false;
        var novo = new Dictionary<string, string> { { p.Id, p.De } };
        if (g.Chaves.Any(c => c.Id == p.Id + ".idx"))
            novo[p.Id + ".idx"] = Array.IndexOf(niveis, p.De).ToString();
        File.WriteAllBytes(P("originais\\" + g.Nome + "-ultimo.bak"), b);
        Gravar(g.Arquivo, E.GetBytes(Trocar(g, t, novo).Key));
        return true;
    }
    // Sem FPS medido so mexe em jogo com limite de FPS; medido, vale para qualquer um.
    public Mudanca Mexer(Jogo g, string tela, bool subir, bool medido)
    {
        if (g.Degraus.Count == 0 || tela == null || !File.Exists(g.Arquivo) || !File.Exists(Estado(g)) ||
            File.ReadAllText(Estado(g)) != tela + "|0")
            return null;
        var b = File.ReadAllBytes(g.Arquivo);
        var t = E.GetString(b);
        var v = Ler(g, t);
        if (g.Pode != null && !g.Pode(v) || !medido && (g.Limitado == null || !g.Limitado(v)))
            return null;
        var busca = new Busca(dir);
        var quem = g.Nome + "|" + tela;
        foreach (var d0 in subir
                     ? g.Degraus.AsEnumerable().Reverse().Select(z => new[] { z[0], z[2], z[1], z[3] })
                     : g.Degraus)
        {
            var d = d0;
            if (subir && (d[2] == "Ultra" || busca.Barrado(quem, d[0] + "=" + d[2])) ||
                !subir && busca.Barrado(quem, "baixar:" + d[0] + "=" + d[2]))
                continue;
            string x;
            if (!v.TryGetValue(d[0], out x) || x != d[1])
                continue;
            var novo = new Dictionary<string, string> { { d[0], d[2] } };
            if (g.Chaves.Any(c => c.Id == d[0] + ".idx"))
            {
                if (v[d[0] + ".idx"] != Array.IndexOf(niveis, d[1]).ToString())
                    continue;
                novo[d[0] + ".idx"] = Array.IndexOf(niveis, d[2]).ToString();
            }
            File.WriteAllBytes(P("originais\\" + g.Nome + "-ultimo.bak"), b);
            Gravar(g.Arquivo, E.GetBytes(Trocar(g, t, novo).Key));
            Log(g.Nome + ": " + d[0] + " " + d[1] + " -> " + d[2] + " em " + Tela.NomeDe(tela) +
                (subir ? " (placa com folga)" : " (placa no limite)"));
            if (!subir)
                busca.Barrar(quem, d[0] + "=" + d[1]);
            return new Mudanca { Id = d[0], De = d[1], Para = d[2], Nome = d[3] };
        }
        return null;
    }
    static KeyValuePair<string, int> Trocar(Jogo g, string t, Dictionary<string, string> novo)
    {
        int n = 0;
        foreach (var c in g.Chaves)
        {
            string x;
            if (!novo.TryGetValue(c.Id, out x))
                continue;
            var m = c.Rx.Matches(t);
            if (m.Count != 1)
                continue;
            var q = m[0].Groups[1];
            if (q.Value == x)
                continue;
            t = t.Substring(0, q.Index) + x + t.Substring(q.Index + q.Length);
            n++;
        }
        return new KeyValuePair<string, int>(t, n);
    }

    readonly HashSet<string> estranhos = new HashSet<string>();
    // Devolve o nome do jogo se algo mudou no arquivo dele.
    public string Passo(Jogo g, string tela, bool aberto)
    {
        if (!File.Exists(g.Arquivo))
            return null;
        string aplicada;
        bool mudouAberto = false;
        if (!File.Exists(Estado(g)))
        {
            var ini = File.ReadAllBytes(g.Arquivo);
            if (!File.Exists(Original(g)))
                File.WriteAllBytes(Original(g), ini);
            var atual = Ler(g, E.GetString(ini));
            bool temLG = g.Chaves.Any(c => c.LG != null);
            if (Tela.Uma || Tela.De(tela) == null)
                temLG = false;
            // de qual tela sao os graficos que ja estavam no jogo? A resolucao diz.
            var larg = g.Chaves.Where(c => c.LG == "W" && atual.ContainsKey(c.Id))
                           .Select(c => atual[c.Id].Trim())
                           .FirstOrDefault();
            bool eRapida = Tela.Grande.W != Tela.Rapida.W && larg == Tela.Rapida.W.ToString();
            string outra = eRapida ? Tela.TV : Tela.LG;
            aplicada = temLG ? (eRapida ? Tela.LG : Tela.TV) : tela;
            if (temLG)
            {
                Salvar(Perfil(g, aplicada), atual);
                var lg = new Dictionary<string, string>(atual);
                foreach (var c in g.Chaves)
                    if (c.LG != null && lg.ContainsKey(c.Id))
                        lg[c.Id] = Tela.Valor(Tela.De(outra), c.LG);
                Salvar(Perfil(g, outra), lg);
            }
            Log(g.Nome + ": " + atual.Count + " de " + g.Chaves.Count + " ajustes reconhecidos");
            Marcar(g, aplicada + "|0");
        }
        else
        {
            var s = File.ReadAllText(Estado(g)).Split('|');
            aplicada = s[0];
            mudouAberto = s.Length > 1 && s[1] == "1";
            // anotacao estragada (PC caiu na hora de gravar): reaplica o perfil da tela atual sem aprender
            // nada
            if (s.Length != 2 || !Regex.IsMatch(aplicada, "^[A-Za-z0-9]+$"))
            {
                Log(g.Nome + ": anotacao estragada, refazendo");
                aplicada = tela;
                mudouAberto = true;
            }
        }
        if (aberto)
        {
            if (aplicada != tela && !mudouAberto)
                Marcar(g, aplicada + "|1");
            return null;
        }
        if (aplicada == tela && !mudouAberto)
            return null;

        var b = File.ReadAllBytes(g.Arquivo);
        var t = E.GetString(b);
        var v = Ler(g, t);
        // o jogo mudou o formato do arquivo: nao mexe e nao estraga o que ja estava guardado
        foreach (var pf in new[] { Perfil(g, aplicada), Perfil(g, tela) })
            if (File.Exists(pf) && v.Count * 2 < Abrir(pf).Count)
            {
                if (estranhos.Add(g.Nome))
                    Log("AVISO " + g.Nome + ": so reconheci " + v.Count +
                        " ajustes, o jogo mudou o arquivo. Nao mexi nele.");
                return null;
            }
        estranhos.Remove(g.Nome);
        if (!mudouAberto)
            Salvar(Perfil(g, aplicada), v); // guarda o que o usuario ajustou naquela tela
        int n = 0;
        if (File.Exists(Perfil(g, tela)))
        {
            var tr = Trocar(g, t, Abrir(Perfil(g, tela)));
            t = tr.Key;
            n = tr.Value;
            if (n > 0)
            {
                File.WriteAllBytes(P("originais\\" + g.Nome + "-ultimo.bak"), b);
                Gravar(g.Arquivo, E.GetBytes(t));
            }
        }
        else
            Salvar(Perfil(g, tela), v);
        Marcar(g, tela + "|0");
        Log(g.Nome + " -> " + Tela.NomeDe(tela) + ": " + n + " ajustes trocados");
        return n > 0 ? g.Titulo : null;
    }

    public List<string> Rodada(string tela, Func<Jogo, bool> aberto)
    {
        return Rodada(g => tela, aberto);
    }
    public List<string> Rodada(Func<Jogo, string> tela, Func<Jogo, bool> aberto)
    {
        var r = new List<string>();
        foreach (var g in Jogos)
        {
            try
            {
                var x = Passo(g, tela(g), aberto(g));
                if (x != null)
                    r.Add(x);
            }
            catch (Exception e)
            {
                Log("ERRO " + g.Nome + ": " + e.Message);
            }
        }
        return r;
    }
}

static class Programa
{
    public static List<string> Bibliotecas()
    {
        var l = new List<string>();
        try
        {
            var raiz =
                Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
            if (raiz != null)
                foreach (Match m in Regex.Matches(
                             File.ReadAllText(Path.Combine(raiz, @"steamapps\libraryfolders.vdf")),
                             "\"path\"\\s+\"([^\"]+)\""))
                    l.Add(Path.Combine(m.Groups[1].Value.Replace(@"\\", @"\"), "steamapps"));
        }
        catch (Exception)
        {
        }
        return l;
    }
    // Pastas dos jogos da Steam instalados que nao estao na lista do app.
    public static List<string> OutrosInstalados()
    {
        var r = new List<string>();
        foreach (var ap in Bibliotecas())
            try
            {
                foreach (var f in Directory.GetFiles(ap, "appmanifest_*.acf"))
                {
                    var m = Regex.Match(File.ReadAllText(f), "\"installdir\"\\s+\"([^\"]+)\"");
                    if (m.Success && Vigia.EhJogo(m.Groups[1].Value))
                        r.Add(m.Groups[1].Value);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        return r.Distinct().OrderBy(x => x).ToList();
    }
    // Todos os jogos instalados que nao estao na lista: Steam, Epic, GOG, Xbox e os adicionados.
    // Vale por 2 segundos: quem monta a lista pergunta uma vez por jogo, e reler tudo a cada pergunta travava
    // quem tem centenas.
    static List<JogoLoja> lidos;
    static string lidosChave;
    static int lidosEm;
    static readonly object lendo = new object();
    public static List<JogoLoja> Instalados()
    {
        lock (lendo)
        {
            string m = Lojas.Manual, k = m + "|" + Lojas.Conhecidos.Count;
            try
            {
                if (m != null && File.Exists(m))
                {
                    var f = new FileInfo(m);
                    k += "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks;
                }
            }
            catch (IOException)
            {
            }
            if (lidos == null || k != lidosChave || unchecked(Environment.TickCount - lidosEm) > 2000)
            {
                lidos = LerInstalados();
                lidosChave = k;
                lidosEm = Environment.TickCount;
            }
            return new List<JogoLoja>(lidos);
        }
    }
    public static string TestarLista(Func<string, bool, string> ok)
    {
        lidos = null;
        var w = Stopwatch.StartNew();
        int n = Instalados().Count;
        double um = w.Elapsed.TotalMilliseconds;
        w.Restart();
        bool igual = true;
        for (int i = 0; i < 300; i++)
            igual &= Instalados().Count == n;
        return ok("lista: perguntar por 300 jogos nao rele os discos 300 vezes (1 leitura " +
                      um.ToString("0") + " ms, 300 perguntas " + w.ElapsedMilliseconds + " ms)",
                  igual && w.ElapsedMilliseconds < 200 + um * 2);
    }
    static List<JogoLoja> LerInstalados()
    {
        var r = new List<JogoLoja>();
        foreach (var ap in Bibliotecas())
            try
            {
                foreach (var f in Directory.GetFiles(ap, "appmanifest_*.acf"))
                {
                    var t = File.ReadAllText(f);
                    Func<string, string> v = k =>
                        Regex.Match(t, "\"" + k + "\"\\s+\"([^\"]*)\"").Groups[1].Value;
                    var p = v("installdir");
                    if (p != "" && Vigia.EhJogo(p) && !Lojas.EhConhecido(v("name")))
                        r.Add(new JogoLoja { Nome = p, Titulo = Regex.Replace(v("name"), "[®™]", ""),
                                             Pasta = Path.Combine(ap, "common", p),
                                             Abrir = "steam://rungameid/" + v("appid"), Loja = "Steam" });
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        foreach (var x in Lojas.Listar())
            if (r.All(y => y.Nome != x.Nome))
            {
                x.Titulo = x.Nome;
                r.Add(x);
            }
        return r.OrderBy(x => x.Titulo).ToList();
    }
    // Pasta de um jogo da Steam pelo numero, mesmo dos que o app ja conhece. null = nao esta instalado.
    public static string PastaPorId(string id)
    {
        foreach (var ap in Bibliotecas())
            try
            {
                var f = Path.Combine(ap, "appmanifest_" + id + ".acf");
                if (!File.Exists(f))
                    continue;
                var m = Regex.Match(File.ReadAllText(f), "\"installdir\"\\s+\"([^\"]+)\"");
                if (m.Success)
                    return Path.Combine(ap, "common", m.Groups[1].Value);
            }
            catch (IOException)
            {
            }
        return null;
    }
    // Pasta do jogo da Steam em qualquer disco; se nao achar, a pasta padrao.
    static string Steam(string id, string pasta)
    {
        foreach (var ap in Bibliotecas())
            if (File.Exists(Path.Combine(ap, "appmanifest_" + id + ".acf")))
                return Path.Combine(ap, "common", pasta);
        return Path.Combine(PastaSteam(), @"steamapps\common", pasta);
    }
    public static string PastaSteam()
    {
        if (Mapa.Teste != null && Directory.Exists(Path.Combine(Mapa.Teste, "steam_simulada")))
            return Path.Combine(Mapa.Teste, "steam_simulada");
        const string padrao = @"C:\Program Files (x86)\Steam";
        try
        {
            var pasta = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
            return string.IsNullOrWhiteSpace(pasta) ? padrao : pasta.Replace('/', '\\');
        }
        catch (System.Security.SecurityException) { return padrao; }
        catch (UnauthorizedAccessException) { return padrao; }
        catch (IOException) { return padrao; }
    }
    // Cada conta da Steam tem a sua configuracao do Deadlock: vale a usada por ultimo.
    static string Deadlock()
    {
        try
        {
            var u = Path.Combine(PastaSteam(), "userdata");
            if (Directory.Exists(u))
            {
                var f = Directory.GetDirectories(u)
                            .Select(x => Path.Combine(x, @"1422450\local\cfg\video.txt"))
                            .Where(File.Exists)
                            .OrderByDescending(File.GetLastWriteTimeUtc)
                            .FirstOrDefault();
                if (f != null)
                    return f;
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return Path.Combine(PastaSteam(), @"userdata\0\1422450\local\cfg\video.txt");
    }
    // O programa da Riot anota onde esta instalado; o LoL fica na pasta ao lado.
    static string Riot()
    {
        try
        {
            var f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                                 @"Riot Games\RiotClientInstalls.json");
            if (File.Exists(f))
            {
                var m = Regex.Match(File.ReadAllText(f), "\"rc_(?:default|live)\"\\s*:\\s*\"([^\"]+)\"");
                if (m.Success)
                    return Path.GetDirectoryName(
                        Path.GetDirectoryName(m.Groups[1].Value.Replace(@"\\", @"\").Replace('/', '\\')));
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return @"C:\Riot Games";
    }
    // O Battle.net anota no Windows onde o Overwatch esta instalado.
    public static string Overwatch()
    {
        var d = Registry.GetValue(
            @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Overwatch",
            "InstallLocation", null) as string;
        return Path.Combine(string.IsNullOrEmpty(d) ? @"C:\Program Files (x86)\Overwatch" : d,
                            "Overwatch Launcher.exe");
    }

    public static List<Jogo> Lista()
    {
        string la = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
               ra = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
               doc = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        Lojas.Conhecidos.Clear();
        var l = new List<Jogo>();

        var nm = new Jogo("NoMansSky",
                          Steam("275850", "No Man's Sky") + @"\Binaries\SETTINGS\TKGRAPHICSSETTINGS.MXML",
                          "NMS");
        // O jogo ja gravou este arquivo com aspas simples e com aspas duplas: aceita as duas.
        Func<string, string> Q = x =>
            x.Replace("[^']*", "\u0001").Replace("'", "['\"]").Replace("\u0001", "[^'\"]*");
        foreach (var k in
                 ("TextureQuality AnimationQuality ShadowQuality PostProcessingEffects ReflectionsQuality " +
                  "VolumetricsQuality TerrainTessellation PlanetQuality WaterQuality BaseQuality").Split(' '))
            nm.K(k,
                 Q("<Property name='" + k +
                   "' value='TkGraphicsDetailTypes'>\\s*<Property name='GraphicDetail' value='([^']*)'"));
        foreach (var k in ("FullScreen Borderless VsyncEx DLSSQuality DLSSFrameGeneration AmbientOcclusion " +
                           "AnisotropyLevel AntiAliasing HDRMode").Split(' '))
            nm.K(k, Q("<Property name='" + k + "' value='([^']*)'"));
        nm.K("ResolutionWidth", Q("name='ResolutionWidth' value='([^']*)'"), "W")
            .K("ResolutionHeight", Q("name='ResolutionHeight' value='([^']*)'"), "H")
            .K("MaxframeRate", Q("name='MaxframeRate' value='([^']*)'"), "F");
        nm.Limitado = v =>
        {
            double x;
            return v.ContainsKey("MaxframeRate") &&
                   double.TryParse(v["MaxframeRate"], System.Globalization.NumberStyles.Float,
                                   System.Globalization.CultureInfo.InvariantCulture, out x) &&
                   x <= 100;
        };
        foreach (var d in
                 ("ShadowQuality:Ultra:High:sombras|ReflectionsQuality:Ultra:High:reflexos|" +
                  "VolumetricsQuality:High:Medium:névoa|WaterQuality:High:Medium:água|ShadowQuality:High:" +
                  "Medium:sombras|ReflectionsQuality:High:Medium:reflexos|BaseQuality:Ultra:High:bases|" +
                  "VolumetricsQuality:Medium:Low:névoa|PostProcessingEffects:High:Medium:efeitos de " +
                  "imagem|PlanetQuality:Ultra:High:planetas|PlanetQuality:High:Medium:planetas|" +
                  "TerrainTessellation:High:Medium:relevo|BaseQuality:High:Medium:bases|ShadowQuality:" +
                  "Medium:Low:sombras|ReflectionsQuality:Medium:Low:reflexos").Split('|')
                     .Select(x => x.Split(':')))
            nm.Degrau(d[0], d[1], d[2], d[3]);
        nm.Gerados = v => v.ContainsKey("DLSSFrameGeneration") && v["DLSSFrameGeneration"] != "Off" &&
                          v["DLSSFrameGeneration"] != "false";
        l.Add(nm.Info("No Man's Sky", "ResolutionWidth ResolutionHeight", "steam://rungameid/275850"));

        var hd = new Jogo("Helldivers2", ra + @"\Arrowhead\Helldivers2\user_settings.config", "helldivers2")
                     .K("larg", @"^screen_resolution = \[\s*(\d+)", "W")
                     .K("alt", @"^screen_resolution = \[\s*\d+\s+(\d+)", "H");
        foreach (var k in
                 ("resolution_mode_index fullscreen borderless_fullscreen vsync framerate_limit_enabled " +
                  "framerate_limit graphics_preset texture_quality upscaling_method upscaling_quality " +
                  "render_resolution_factor_index object_lod_quality shadows particle_quality " +
                  "reflection_quality space_quality terrain_quality volumetric_fog_quality " +
                  "volumetric_clouds_quality lighting_and_material_quality ssao_enabled motion_blur_enabled")
                     .Split(' '))
            hd.K(k, @"^\s*" + k + @" = ([^\r\n\[\{]+)");
        // Os numeros destes dois jogos nao tem explicacao publica. 0 e 1 existem em todos: sobe so um nivel,
        // e a partida seguinte julga.
        hd.Limitado = v =>
            v.ContainsKey("framerate_limit_enabled") && v["framerate_limit_enabled"].Trim() == "true";
        foreach (var d in
                 ("reflection_quality:reflexos|volumetric_clouds_quality:nuvens|volumetric_fog_quality:" +
                  "névoa|shadows:sombras|space_quality:espaço|particle_quality:partículas|terrain_quality:" +
                  "terreno|lighting_and_material_quality:luz e materiais|object_lod_quality:detalhe ao longe")
                     .Split('|')
                     .Select(x => x.Split(':')))
            hd.Degrau(d[0], "1", "0", d[1]);
        l.Add(hd.Info("Helldivers 2", "larg alt", "steam://rungameid/553850"));

        var ac = new Jogo("ACBlackFlag", doc + @"\Assassin's Creed Black Flag Resynced\ACBlackFlag.ini",
                          "ACBlackFlag*", "ACBF*", "AssassinsCreedBlackFlag*");
        foreach (var k in new[] { "FullscreenWidth", "WindowedWidth" })
            ac.K(k, "^" + k + @"=([^\r\n]*)", "W");
        foreach (var k in new[] { "FullscreenHeight", "WindowedHeight" })
            ac.K(k, "^" + k + @"=([^\r\n]*)", "H");
        foreach (var k in
                 ("upscaler_type upscaler_mode framerate_limiter framerate_target " +
                  "dynamic_resolution_enabled frame_generation_type frame_generation_interpolation_count " +
                  "gi_mode Profile WindowMode VSyncMode RefreshRate textures_texturequality " +
                  "terrain_quality geometry_loadingdistance geometry_drawingdistance " +
                  "volumetriceffects_fogquality terrain_scatterdensity effects_particlequality " +
                  "effects_waterquality geometry_micropolygon raytracing_giquality character_quality " +
                  "lighting_lightquality raytracing_bvhquality effects_posteffects lighting_shadowquality " +
                  "character_hairstrands raytracing_gi lighting_screenspaceeffects " +
                  "volumetriceffects_cloudquality").Split(' '))
            ac.K(k, "^" + k + @"=([^\r\n]*)");
        ac.Limitado = v => v.ContainsKey("framerate_limiter") && v["framerate_limiter"].Trim() == "1";
        ac.Gerados = v => v.ContainsKey("frame_generation_interpolation_count") &&
                          v["frame_generation_interpolation_count"].Trim() != "0";
        foreach (var d in
                 ("volumetriceffects_cloudquality:nuvens|lighting_screenspaceeffects:reflexos na " +
                  "tela|volumetriceffects_fogquality:névoa|effects_waterquality:água|lighting_" +
                  "shadowquality:sombras|effects_particlequality:partículas|terrain_scatterdensity:plantas|" +
                  "character_quality:personagens|terrain_quality:terreno|geometry_drawingdistance:distância")
                     .Split('|')
                     .Select(x => x.Split(':')))
            ac.Degrau(d[0], "1", "0", d[1]);
        l.Add(ac.Info("Assassin's Creed Black Flag", "FullscreenWidth FullscreenHeight"));

        var lol = new Jogo("LeagueOfLegends", Riot() + @"\League of Legends\Config\game.cfg",
                           "League of Legends", "LeagueClient")
                      .K("Width", @"^Width=([^\r\n]*)", "W")
                      .K("Height", @"^Height=([^\r\n]*)", "H");
        foreach (var k in ("WindowMode WaitForVerticalSync ShadowQuality FrameCapType EnvironmentQuality " +
                           "EffectsQuality CharacterQuality EnableFXAA").Split(' '))
            lol.K(k, "^" + k + @"=([^\r\n]*)");
        l.Add(lol.Info("League of Legends", "Width Height", Riot() + @"\Riot Client\RiotClientServices.exe",
                       "--launch-product=league_of_legends --launch-patchline=live"));

        var cp = new Jogo("Cyberpunk2077", la + @"\CD Projekt Red\Cyberpunk 2077\UserSettings.json",
                          "Cyberpunk2077");
        foreach (var k in ("QuickPresets ResolutionScaling DLSS DLSS_BackendPreset FrameGeneration " +
                           "DLSS_MultiFrameGeneration TextureQuality RayTracedLighting VSync WindowMode " +
                           "Resolution HDRModes ReflexMode ShadowMeshQuality LocalShadowsQuality " +
                           "CascadedShadowsRange CascadedShadowsResolution DistantShadowsResolution " +
                           "VolumetricFogResolution VolumetricCloudsQuality MaxDynamicDecals " +
                           "ScreenSpaceReflectionsQuality SubsurfaceScatteringQuality AmbientOcclusion " +
                           "ColorPrecision MirrorQuality LODPreset MotionBlur").Split(' '))
        {
            cp.K(k, "\"name\": \"" + k + "\",[^{}]*?\"value\": \"([^\"]*)\"");
            cp.K(k + ".idx", "\"name\": \"" + k + "\",[^{}]*?\"index\": (-?\\d+)");
        }
        foreach (var k in
                 ("DLSSFrameGen RayTracing RayTracedReflections RayTracedSunShadows RayTracedLocalShadows " +
                  "RayTracedPathTracing MaximumFPS_OnOff MaximumFPS_Value").Split(' '))
            cp.K(k, "\"name\": \"" + k + "\",[^{}]*?\"value\": ([^,\\s]+)");
        cp.Limitado = v =>
        {
            double x;
            return v.ContainsKey("MaximumFPS_OnOff") && v["MaximumFPS_OnOff"].Trim() == "true" &&
                   double.TryParse(v["MaximumFPS_Value"], out x) && x <= 100;
        };
        foreach (var d in
                 ("CascadedShadowsResolution:High:Medium:sombras|MaxDynamicDecals:High:Medium:marcas no " +
                  "chão|SubsurfaceScatteringQuality:High:Medium:pele|VolumetricCloudsQuality:High:Medium:" +
                  "nuvens|CascadedShadowsRange:High:Medium:alcance das " +
                  "sombras|VolumetricCloudsQuality:Medium:Low:nuvens|CascadedShadowsResolution:Medium:Low:" +
                  "sombras|SubsurfaceScatteringQuality:Medium:Low:pele|MaxDynamicDecals:Medium:Low:marcas " +
                  "no chão|LODPreset:High:Medium:detalhe ao longe").Split('|')
                     .Select(x => x.Split(':')))
            cp.Degrau(d[0], d[1], d[2], d[3]);
        cp.Gerados = v => v.ContainsKey("FrameGeneration") && v["FrameGeneration"] != "Off" ||
                          v.ContainsKey("DLSSFrameGen") && v["DLSSFrameGen"].Trim() == "true";
        l.Add(cp.Info("Cyberpunk 2077", "Resolution", "steam://rungameid/1091500"));

        var dl = new Jogo("Deadlock", Deadlock(), "deadlock", "project8");
        foreach (var k in
                 ("defaultres defaultresheight refreshrate_numerator refreshrate_denominator fullscreen " +
                  "nowindowborder mat_vsync r_citadel_ssao_quality r_citadel_antialiasing " +
                  "r_citadel_upscaling r_citadel_dlss_settings_mode r_dlss_preset shaderquality " +
                  "r_citadel_fog_quality r_citadel_motion_blur r_citadel_shadow_quality mat_viewportscale " +
                  "r_citadel_distancefield_ao_quality r_citadel_shader_quality").Split(' '))
            dl.K(k, "\"setting\\." + k + "\"\\s+\"([^\"]*)\"");
        l.Add(dl.Info("Deadlock", "defaultres defaultresheight", "steam://rungameid/1422450"));

        var ow = new Jogo("Overwatch", doc + @"\Overwatch\Settings\Settings_v0.ini", "Overwatch");
        foreach (var k in
                 ("AADetail AnisotropicFiltering DirectionalShadowDetail DLSSPerformanceQualityMode " +
                  "DynamicRenderScale EffectsQuality FullScreenHeight FullScreenRefresh FullScreenWidth " +
                  "GFXPresetLevel GPUScaler LightQuality LocalFogDetail LocalReflections ModelQuality " +
                  "RefractionDetail SSAODetail SSLRDetailLevel TextureDetail VerticalSyncEnabled " +
                  "WindowedFullscreen WindowedRefresh WindowMode").Split(' '))
            ow.K(k, "^" + k + " = \"([^\"]*)\"");
        l.Add(ow.Info("Overwatch", "FullScreenWidth FullScreenHeight", Overwatch(), "--productcode=pro"));
        ow.Onde = Overwatch;

        var re =
            new Jogo("ResidentEvilRequiem",
                     Steam("3764200", "RESIDENT EVIL requiem BIOHAZARD requiem") + @"\config.ini", "re9");
        foreach (var k in
                 ("AOQuality AntiAliasing DrawQualityPreset EffectQuality FrameGeneration FrameRate " +
                  "HDRMode ImageQualityRate MeshQuality ParticleLightingEnable RayTracingSetting " +
                  "RefreshRate Resolution SSREnable SSSQuality ShadowQuality StrandsEnable TextureQuality " +
                  "TextureSamplerQuality TransparentBufferQuality UpscalingAlgorithm UpscalingQuality_DLSS " +
                  "VSync VisualQualityLevel VolumetricFogQuality").Split(' '))
            re.K(k, "^" + k + @"=([^\r\n]*)");
        re.Pode = v => v.ContainsKey("UpscalingAlgorithm") && v["UpscalingAlgorithm"].Trim() == "DLSS";
        re.Gerados = v => v.ContainsKey("FrameGeneration") &&
                          (v["FrameGeneration"].StartsWith("DLSS") || v["FrameGeneration"].StartsWith("FSR"));
        re.Degrau("UpscalingQuality_DLSS", "MaxQuality", "Balanced", "nitidez do DLSS")
            .Degrau("UpscalingQuality_DLSS", "Balanced", "MaxPerformance",
                    "nitidez do DLSS"); // sem limite de FPS no arquivo: so mexe com FPS medido
        l.Add(re.Info("Resident Evil Requiem", "Resolution", "steam://rungameid/3764200"));
        foreach (var g in l)
            if (g.Nome == "Overwatch" || g.Nome == "Deadlock" || g.Nome == "LeagueOfLegends")
                g.Casa = Tela.LG; // jogos rapidos: a tela de mais Hz
        var lojas = Lojas.Listar();
        foreach (var g in l)
        { // jogo da lista comprado em outra loja
            var id = Regex.Match(g.Abrir ?? "", @"rungameid/(\d+)$").Groups[1].Value;
            if (id != "" &&
                Bibliotecas().Any(x => File.Exists(Path.Combine(x, "appmanifest_" + id + ".acf"))))
                continue;
            var o = lojas.FirstOrDefault(x => Lojas.Igual(x.Nome, g.Titulo));
            if (o != null && (id != "" || g.Abrir == null))
                g.Abrir = o.Abrir;
        }
        foreach (var g in l)
            Lojas.Conhecidos.Add(Lojas.Simples(g.Titulo));
        Lojas.Reler();
        return l;
    }

    public static HashSet<string> Processos()
    {
        return new HashSet<string>(Vigia.Foto().Values, StringComparer.OrdinalIgnoreCase);
    }
    public static bool Aberto(Jogo g, HashSet<string> h)
    {
        return g.Procs.Any(p => p.EndsWith("*") ? h.Any(x => x.StartsWith(p.TrimEnd('*'),
                                                                          StringComparison.OrdinalIgnoreCase))
                                                : h.Contains(p));
    }

    // O Windows lembra o que o app usou para abrir e prepara isso em paralelo, nos outros nucleos, na proxima
    // vez.
    static void Adiantar(string dir, string modo)
    {
        if (modo != "--janela" && modo != "--minimizado" && !modo.StartsWith("--console") &&
                !modo.StartsWith("--menu") ||
            Environment.ProcessorCount < 2)
            return;
        try
        {
            var p = Path.Combine(dir, "arranque");
            Directory.CreateDirectory(p);
            System.Runtime.ProfileOptimization.SetProfileRoot(p);
            System.Runtime.ProfileOptimization.StartProfile(modo.Trim('-'));
        }
        catch (Exception)
        {
        }
    }
    // Se o executavel foi baixado na Area de Trabalho ou em Downloads, guarda os arquivos em AppData para nao baguncar a pasta da pessoa.
    static string PastaDados()
    {
        var b = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
        var d1 = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory).TrimEnd('\\', '/');
        var d2 = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory).TrimEnd('\\', '/');
        var dl = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads").TrimEnd('\\', '/');
        if (string.Equals(b, d1, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(b, d2, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(b, dl, StringComparison.OrdinalIgnoreCase))
        {
            var dest = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TelaJogos");
            try
            {
                Directory.CreateDirectory(dest);
                return dest;
            }
            catch (Exception)
            {
            }
        }
        return AppDomain.CurrentDomain.BaseDirectory;
    }
    [STAThread]
    static int Main(string[] a)
    {
        if (a.Length == 2 && a[0] == "--partida")
            return Casca.Partida(a[1]);
        if (a.Length > 0 && (a[0] == "--teste" || a[0] == "--turbo"))
            using (var eu = Process.GetCurrentProcess()) eu.PriorityClass =
                ProcessPriorityClass.Normal; // o teste nao herda a vez baixa de quem o abriu
        Idioma.Conferir();
        string dir = PastaDados();
        Adiantar(dir, a.Length == 0 ? "--janela" : a[0]);
        // --teste <pasta> <tela> [jogo aberto]: uma rodada, usando so as copias em <pasta>\jogos
        if (a.Length >= 3 && a[0] == "--teste")
        {
            var lt = Lista();
            foreach (var g in lt)
                g.Arquivo = Path.Combine(a[1], "jogos", g.Nome + "-" + Path.GetFileName(g.Arquivo));
            new Motor(a[1], lt).Rodada(a[2], g => a.Length > 3 && a[3] == g.Nome);
            return 0;
        }
        // --restaurar <pasta de teste> <tela> <jogo>
        if (a.Length == 4 && a[0] == "--restaurar")
        {
            var lr = Lista();
            foreach (var g in lr)
                g.Arquivo = Path.Combine(a[1], "jogos", g.Nome + "-" + Path.GetFileName(g.Arquivo));
            new Motor(a[1], lr).Restaurar(lr.First(g => g.Nome == a[3]), a[2]);
            return 0;
        }
        // --aliviar <pasta de teste> <tela> <jogo> <arquivo>: baixa todos os degraus, um por um, nas copias
        if (a.Length == 5 && (a[0] == "--aliviar" || a[0] == "--subir"))
        {
            var lr = Lista();
            foreach (var g in lr)
                g.Arquivo = Path.Combine(a[1], "jogos", g.Nome + "-" + Path.GetFileName(g.Arquivo));
            var o = new List<string>();
            var mo = new Motor(a[1], lr);
            var j = lr.First(g => g.Nome == a[3]);
            for (string r;
                 o.Count < 40 && (r = a[0] == "--subir" ? mo.Subir(j, a[2]) : mo.Aliviar(j, a[2])) != null;)
                o.Add(r);
            File.WriteAllLines(a[4], o.ToArray());
            return 0;
        }
        // --caixa <pasta> <inicio do Windows>: confere se a ultima sessao acabou mal
        if (a.Length == 4 && a[0] == "--nivel")
        { // --nivel pasta-de-ajustes jogo|* olhar|tirar|1..4: o mesmo que o botao faz, para testar com jogo
          // de verdade
            var so = new List<string>();
            foreach (var g in Lista()
                         .Concat(Programa.Instalados().Select(
                             j => new Jogo(j.Nome, "") { Titulo = j.Titulo ?? j.Nome, Abrir = j.Abrir }))
                         .Where(x => a[2] == "*" || x.Titulo == a[2] || x.Nome == a[2]))
            {
                var c = NivelConsole.Olhar(g, NivelConsole.PastaDo(g));
                so.Add(g.Nome + " | " + g.Titulo + " | " + c.Tipo + " | " + c.Exe + " | " + c.Dll + " | " +
                       (c.Gerador ?? "-") + " | meu: " + (c.Meu ? c.MinhaDll : "nao"));
                int f;
                try
                {
                    var tl = Tela.Atual() ?? g.Casa;
                    if (a[3] == "tirar")
                        NivelConsole.Desfazer(a[1], g, null, tl);
                    else if (a[3] == "vigia")
                        for (int i = 0; i < 16; i++)
                        {
                            var q = NivelConsole.Passo(a[1], g.Nome, Tela.De(tl).Hz);
                            var ag = NivelConsole.Agora(a[1], g.Nome);
                            so.Add(i * 5 + "s " + Tela.De(tl).Hz + " Hz " +
                                   (ag == null ? "sem leitura"
                                               : Math.Round(ag.Reais) + " > " + Math.Round(ag.Tela)) +
                                   " " + q);
                            Thread.Sleep(5000);
                        }
                    else if (a[3] == "meu")
                    {
                        if (!c.Meu)
                            so.Add("nao serve");
                        else
                        {
                            so.Add(NivelConsole.Fazer(a[1], g, null, tl, c.ComMeu(), NivelConsole.AUTO,
                                                      s => so.Add(s)));
                            so.Add("feito");
                        }
                    }
                    else if (int.TryParse(a[3], out f))
                    {
                        if (!NivelConsole.Escolher(a[1], g.Nome, f))
                            so.Add(NivelConsole.Fazer(a[1], g, null, tl, c, f, s => so.Add(s)));
                        so.Add("feito");
                    }
                }
                catch (Exception x)
                {
                    so.Add("ERRO " + x.GetType().Name + " " + x.Message);
                }
            }
            File.WriteAllLines(Path.Combine(a[1], "nivel_saida.txt"), so.ToArray(), Encoding.UTF8);
            return 0;
        }
        if (a.Length == 3 && a[0] == "--otimo")
        {
            var lo = Lista();
            foreach (var g in lo)
                if (!string.IsNullOrEmpty(g.Arquivo))
                    g.Arquivo = Path.Combine(a[1], "jogos", g.Nome + "-" + Path.GetFileName(g.Arquivo));
            File.WriteAllLines(a[2], Otimo.Provar(a[1], lo));
            return 0;
        } // otimiza copias dos arquivos de verdade
        if (a.Length == 3 && a[0] == "--caixa")
        {
            File.WriteAllText(
                Path.Combine(a[1], "caixa.txt"),
                new Caixa(
                    a[1],
                    x =>
                    {}).Conferir(DateTime.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture)) ??
                    "nada");
            return 0;
        }
        // --diagnostico <arquivo>: onde achou os jogos e quantos erros o Windows tem
        if (a.Length == 2 && a[0] == "--diagnostico")
        {
            int d, v;
            string erros;
            try
            {
                Caixa.Contar(DateTime.UtcNow.AddDays(-14), DateTime.UtcNow, out d, out v);
                erros = "erros em 14 dias: disco " + d + ", video " + v;
            }
            catch (Exception e)
            {
                if (!(e is UnauthorizedAccessException || e is System.Security.SecurityException ||
                      e is System.Diagnostics.Eventing.Reader.EventLogException)) throw;
                erros = "erros em 14 dias: registro do Windows indisponível";
            }
            var o = Lista()
                        .Select(g => g.Nome + " | " + File.Exists(g.Arquivo) + " | " + g.Arquivo + " | " +
                                     g.Abrir)
                        .ToList();
            o.Add(erros);
            o.Add("boot: " + Caixa.Boot());
            File.WriteAllLines(a[1], o.ToArray());
            return 0;
        }
        // --auto <arquivo>: simula abrir e fechar jogos, sem trocar tela nenhuma
        if (a.Length == 2 && a[0] == "--auto")
        {
            var o = new List<string>();
            string agora = Tela.LG;
            bool tv = true, da = true;
            Func<Auto> novo = () =>
            {
                agora = Tela.LG;
                tv = da = true;
                return new Auto(
                    x =>
                    {
                        if (da)
                            agora = x;
                        return da;
                    },
                    x => x != Tela.TV || tv,
                    x =>
                    {}) { Destino = Tela.TV };
            };
            Action<Auto, bool, int> anda = (u, ab, k) =>
            {
                for (int i = 0; i < k; i++)
                    u.Passo(agora, ab, false);
            };
            Action<string, bool> ok = (t, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + t);
            var z = novo();
            anda(z, false, 3);
            anda(z, true, 1);
            ok("abrir o jogo vai para a TV", agora == Tela.TV);
            anda(z, false, 5);
            ok("fechar e abrir rapido nao fica trocando", agora == Tela.TV);
            anda(z, true, 5);
            anda(z, false, 10);
            ok("fechar o jogo volta para o LG", agora == Tela.LG);
            anda(z, true, 1);
            ok("abrir de novo vai de novo", agora == Tela.TV);
            z = novo();
            anda(z, false, 2);
            anda(z, true, 2);
            z.Esquecer();
            agora = Tela.LG;
            anda(z, true, 5);
            ok("trocar na mao durante o jogo e respeitado", agora == Tela.LG);
            agora = Tela.TV;
            anda(z, false, 12);
            ok("e nao volta sozinho depois", agora == Tela.TV);
            z = novo();
            anda(z, true, 5);
            ok("jogo ja aberto quando o app inicia: nao mexe", agora == Tela.LG);
            z = novo();
            tv = false;
            z.Passo(agora, false, false);
            ok("TV desconectada: fica no LG e avisa",
               z.Passo(agora, true, false) != null && agora == Tela.LG);
            z = novo();
            da = false;
            z.Passo(agora, false, false);
            ok("troca falhou: avisa", z.Passo(agora, true, false) != null && agora == Tela.LG);
            z = novo();
            z.Destino = null;
            anda(z, false, 2);
            anda(z, true, 3);
            ok("desligado: nao troca", agora == Tela.LG);
            z = novo();
            z.Passo(agora, false, true);
            z.Passo(agora, true, true);
            ok("pausado: nao troca", agora == Tela.LG);
            z = novo();
            agora = Tela.TV;
            anda(z, false, 2);
            anda(z, true, 3);
            anda(z, false, 12);
            ok("ja estava na TV: continua nela", agora == Tela.TV);
            z = novo();
            z.Preparar(agora);
            ok("botao Jogar troca antes", agora == Tela.TV);
            anda(z, false, 60);
            ok("espera o jogo abrir", agora == Tela.TV);
            anda(z, true, 5);
            anda(z, false, 10);
            ok("e volta quando fecha", agora == Tela.LG);
            z = novo();
            z.Ficar = true;
            z.Preparar(agora);
            anda(z, true, 5);
            anda(z, false, 60);
            ok("modo console: fechou o jogo, fica na mesma tela", agora == Tela.TV);
            z = novo();
            z.Preparar(agora);
            anda(z, false, 200);
            ok("jogo nunca abriu: volta para o LG", agora == Tela.LG);
            z = novo();
            z.Destino = Tela.LG;
            anda(z, false, 2);
            anda(z, true, 3);
            ok("jogo rapido fica no LG de 100 Hz", agora == Tela.LG);
            z = novo();
            agora = Tela.TV;
            z.Destino = Tela.LG;
            anda(z, false, 2);
            anda(z, true, 3);
            ok("jogo rapido aberto na TV vai para o LG", agora == Tela.LG);
            z = novo();
            anda(z, false, 2);
            anda(z, true, 3);
            anda(z, false, 3);
            z.Destino = Tela.LG;
            anda(z, true, 2);
            ok("fechou um da TV e abriu um rapido: vai para o LG", agora == Tela.LG);
            anda(z, false, 12);
            ok("e fica no LG ao fechar", agora == Tela.LG);
            ok("telas de cada jogo",
               string.Join(",", Lista().Where(g => g.Casa == Tela.LG).Select(g => g.Nome).ToArray()) ==
                   "LeagueOfLegends,Deadlock,Overwatch");
            var d0 = new DateTime(2026, 1, 1);
            Func<int, int, int, int, string> pt = (temp, uso, mem, larg) =>
            {
                var q = new Partida("X", d0);
                for (int i = 0; i < 9; i++)
                    q.Ler(temp, uso, mem, 8188, larg);
                return q.Fim(d0.AddMinutes(30));
            };
            ok("partida normal", pt(65, 70, 5000, 8).EndsWith("Tudo normal."));
            ok("placa no limite", pt(65, 97, 5000, 8).Contains("no limite"));
            ok("memoria cheia", pt(65, 70, 8000, 8).Contains("texturas"));
            Func<int, int, bool> cheia = (uso, k) =>
            {
                var q = new Partida("X", d0);
                for (int i = 0; i < k; i++)
                    q.Ler(60, uso, 1, 2, 8);
                return q.NoLimite;
            };
            ok("placa no limite so com tempo suficiente", cheia(98, 40) && !cheia(98, 10) && !cheia(80, 40));
            Func<int, int, int, bool> sobra = (uso, mem, k) =>
            {
                var q = new Partida("X", d0);
                for (int i = 0; i < k; i++)
                    q.Ler(60, i % 20 == 0 ? 99 : uso, mem, 8188, 8);
                return q.Folga;
            };
            ok("placa com folga so com tempo, uso baixo e memoria livre",
               sobra(50, 4000, 80) && !sobra(50, 4000, 30) && !sobra(85, 4000, 80) && !sobra(50, 7600, 80));
            Func<int, int, int, int> rumo = (ms, uso, meta) =>
            {
                var q = new Partida("X", d0);
                for (int i = 0; i < 80; i++)
                    q.Ler(60, uso, 4000, 8188, 8);
                for (int i = 0; i < 30000; i++)
                    q.Q.Jogo.Por(1 + i * ms * 10000L);
                return q.Rumo(meta);
            };
            ok("com FPS medido, vale o FPS e nao o uso da placa",
               rumo(16, 97, 60) == 0 && rumo(25, 97, 60) == -1 && rumo(25, 50, 60) == 0 &&
                   rumo(16, 50, 60) == 1 && rumo(16, 97, 0) == -1);
            {
                var q = new Partida("X", d0);
                for (int i = 0; i < 14; i++)
                    q.Ler(60, 97, 4000, 8188, 8);
                for (int i = 0; i < 6000; i++)
                    q.Q.Jogo.Por(1 + i * 25 * 10000L);
                ok("abrir e ficar 2 minutos no menu nao muda os graficos",
                   q.Q.Serve && q.Rumo(60) == 0 && !q.Longa);
            }
            ok("cor do jogo sempre deixa a letra legivel", Forma.TestarCor());
            ok("conexao caiu", pt(65, 70, 5000, 2).Contains("conexão"));
            ok("partida curta nao conta", new Partida("X", d0).Fim(d0.AddMinutes(1)) == null);
            File.WriteAllLines(a[1], o.ToArray());
            return 0;
        }
        // --geral <pasta>: telas, lojas, meta do PC, jogos Unreal, links e verificacao, sem mudar nada deste
        // PC
        if (a.Length == 2 && a[0] == "--geral")
        {
            var o = new List<string>();
            Lojas.Manual = Path.Combine(a[1], "adicionados.txt");
            var fs = new Func<string[]>[] {
                () => Lojas.Testar(a[1]),
                () => Unreal.Testar(a[1]),
                () => Otimo.Testar(a[1]),
                () => NivelConsole.Testar(a[1]).ToArray(),
                () => Todos.Testar(a[1]).ToArray(),
                () => Apoio.Testar().ToArray(),
                () => Deslize.Testar().ToArray(),
                () => new[] { Janela.TestarPreguica((n, b) => (b ? "PASSOU  " : "FALHOU  ") + n),
                              Programa.TestarLista((n, b) => (b ? "PASSOU  " : "FALHOU  ") + n) },
                () => Problema.Testar((n, b) => (b ? "PASSOU  " : "FALHOU  ") + n, a[1]).ToArray(),
                () => Artista.Testar((n, b) => (b ? "PASSOU  " : "FALHOU  ") + n, a[1]).ToArray(),
                () => Efeitos.Testar(a[1]).ToArray(),
                () => Varrer.Testar(a[1]),
                () => BotoesMenu.Testar(a[1]),
                () => Torrent.Testar(a[1]),
                () => Contas.Testar(a[1]),
                () => Trofeus.Testar(a[1]).ToArray(),
                () => Amigos.Testar(a[1]).ToArray(),
                () => Historico.Testar(a[1]),
                () => Ajustador.Testar(a[1]),
                () => Espaco.Testar(a[1]),
                () => Preparo.Testar(a[1]),
                () => Verifica.Testar(a[1]),
                () => Modo.Testar().ToArray(),
                () => Lancador.Testar(a[1]).ToArray(),
                () => Bateria.Testar().ToArray(),
                () => Standby.Testar().ToArray(),
                () => Rastreio.Testar(a[1]).ToArray(),
                () => Idioma.Testar().ToArray(),
                () => Cronometro.Testar(a[1]).ToArray(),
                () => NoDisco.Testar().ToArray(),
                () => Longe.Testar().ToArray(),
                () => Arranque.Testar(a[1]).ToArray(),
                () => Cortina.Testar().ToArray(),
                () => ProgramaAberto.Testar().ToArray(),
                () => Conquista.Testar(a[1]).ToArray(),
                () => Mapa.Testar(a[1]).ToArray(),
                () => Travada.Testar(),
                () => Antigo.Testar(a[1]).ToArray(),
                () => Raiox.Testar().ToArray(),
                () => Toque.Testar(a[1]).ToArray(),
                () => LolControle.Testar(a[1]).ToArray(),
                () => Troca.Testar().ToArray(),
                () => Quantas.Testar().ToArray(),
                () => Pronta.Testar().ToArray(),
                () => Primeiro.Testar(a[1]).ToArray(),
                () => Casca.Testar().ToArray(),
                () => Vivo.Testar(a[1]).ToArray(),
                () => Presenca.Testar().ToArray(),
                () => AvisoFone.Testar(a[1]).ToArray(),
                () => Calor.Testar().ToArray(),
                () => Cena.Testar().ToArray(),
                () => Unity.Testar(a[1]).ToArray(),
                () => Saves.Testar(a[1]).ToArray()
            };
            foreach (var f in fs)
                try
                {
                    o.AddRange(f());
                }
                catch (Exception e)
                {
                    o.Add("FALHOU  " + e);
                }
            File.WriteAllLines(Path.Combine(a[1], "geral.txt"), o.ToArray());
            return 0;
        }
        if (a.Length == 3 && a[0] == "--olheiro")
        {
            File.WriteAllLines(a[1], Saves.Olheiro(DateTime.Now.AddHours(-double.Parse(a[2]))));
            return 0;
        } // que pastas de jogo salvo mudaram nas ultimas horas
        if (a.Length == 3 && a[0] == "--todos")
        { // liga em todos os jogos do PC ou devolve, com as anotacoes numa pasta a parte
            var so = new List<string>();
            var js = Lista()
                         .Concat(Instalados().Select(
                             j => new Jogo(j.Nome, "") { Titulo = j.Titulo ?? j.Nome, Abrir = j.Abrir }))
                         .GroupBy(x => x.Nome)
                         .Select(x => x.First())
                         .ToList();
            if (a[2] == "ligar")
            {
                Todos.PorLigado(a[1], true);
                so.Add("fez " + Todos.Passar(a[1], js, () => true, NivelConsole.Olhar, s => so.Add(s)));
                foreach (var g in js)
                    so.Add(g.Nome + " | " + Todos.Estado(a[1], g.Nome) + " | " +
                           NivelConsole.TipoDe(a[1], g.Nome));
            }
            else
            {
                var h = Processos();
                so.Add("faltou " + Todos.DevolverTodos(a[1], js, g => Aberto(g, h)));
            }
            File.WriteAllLines(Path.Combine(a[1], "todos_saida.txt"), so);
            return 0;
        }
        if (a.Length == 2 && a[0] == "--saves")
        {
            File.WriteAllLines(a[1], Saves.Olhar(Lista()));
            return 0;
        } // onde cada jogo guarda o progresso, sem copiar nada
        if (a.Length == 2 && a[0] == "--placa")
        {
            File.WriteAllLines(a[1], Placa.Testar());
            return 0;
        }
        if (a.Length == 2 && a[0] == "--ps")
        {
            File.WriteAllLines(a[1], BotaoPS.Testar().Concat(TresToques.Testar()));
            return 0;
        } // filtro do botao PS, sem tocar no teclado
        if (a.Length == 1 && a[0] == "--dormir")
        {
            Thread.Sleep(20000);
            return 0;
        } // faz o papel de um jogo no teste
        // --outros <arquivo>: confere a deteccao dos jogos da Steam fora da lista e a medicao de processador
        if (a.Length == 2 && a[0] == "--outros")
        {
            var o = new List<string>();
            Action<string, bool> ok = (t, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + t);
            const string C = @"E:\SteamLibrary\steamapps\common\";
            ok("jogo da Steam e reconhecido",
               Vigia.PastaDe(C + @"Baldurs Gate 3\bin\bg3.exe") == "Baldurs Gate 3" &&
                   Vigia.PastaDe(C + @"ProjectZomboid\ProjectZomboid64.exe") == "ProjectZomboid");
            ok("ferramenta nao e jogo",
               Vigia.PastaDe(C + @"DSX\DSX.exe") == null &&
                   Vigia.PastaDe(C + @"Lossless Scaling\LosslessScaling.exe") == null);
            ok("jogo da lista nao conta duas vezes",
               Vigia.PastaDe(C + @"Deadlock\game\bin\win64\deadlock.exe") == null);
            ok("aviso de erro do jogo nao conta",
               Vigia.PastaDe(C + @"Aniimo\UnityCrashHandler64.exe") == null);
            {
                var fz = new Dictionary<uint, string> { { 7, "re9" }, { 8, "steam" } };
                ok("volta rapida: jogo encerrado some da lista",
                   Janela.SemEncerrado(fz, 7).Count == 1 && Janela.SemEncerrado(fz, 7).ContainsKey(8) &&
                       Janela.SemEncerrado(fz, 9).Count == 2 && Janela.SemEncerrado(fz, 0) == fz);
                var h0 = DateTime.Now;
                {
                    var ja = new Jogo("a", "");
                    var jb = new Jogo("b", "");
                    var dois = new HashSet<Jogo> { ja, jb };
                    ok("dois jogos abertos: vale o pedido por ultimo",
                       Janela.Vez(ja, dois, new HashSet<Jogo> { ja }, jb) == jb &&
                           Janela.Vez(ja, dois, new HashSet<Jogo> { ja }, null) == jb &&
                           Janela.Vez(jb, dois, dois, null) == jb &&
                           Janela.Vez(ja, new HashSet<Jogo> { jb }, dois, null) == jb &&
                           Janela.Vez(ja, new HashSet<Jogo>(), dois, null) == ja);
                    {
                        var gx = new Jogo("x", "", "re9", "bg3*");
                        var f0 = new Dictionary<uint, string> {
                            { 1, "steam" }, { 2, "re9" }, { 3, "bg3_dx11" }, { 4, "re9x" }
                        };
                        ok("cancelar: so fecha o que nasceu depois do clique",
                           string.Join(",", Cancelar.Alvos(f0, new HashSet<uint> { 1, 2 }, gx).ToArray()) ==
                                   "3" &&
                               Cancelar.JaEstava(f0, gx) &&
                               !Cancelar.JaEstava(
                                   new Dictionary<uint, string> { { 1, "steam" }, { 4, "re9x" } }, gx) &&
                               Cancelar.Media(0, 40) == 40 && Cancelar.Media(30, 60) == 40);
                    }
                    ok("outra janela tomou a frente sozinha: o jogo volta; se foi a pessoa, nao",
                       Janela.Devolve(20, 2, 60, 0) && !Janela.Devolve(20, 2, 2.1, 0) &&
                           !Janela.Devolve(20, 2, 0, 0) && !Janela.Devolve(200, 2, 60, 0) &&
                           !Janela.Devolve(20, 2, 60, 5) && !Janela.Devolve(20, 0.3, 60, 0));
                }
                ok("cancelar: acaba quando o jogo fechou, quando o console saiu e no tempo certo",
                   Cancelar.Acabou(true, 10, 19, 45, true) && !Cancelar.Acabou(true, 7, 9, 45, true) &&
                       Cancelar.Acabou(false, 0, 1, 45, false) && !Cancelar.Acabou(false, 0, 5, 6, true) &&
                       Cancelar.Acabou(false, 0, 6, 6, true) && Cancelar.Cedo(0.4) && !Cancelar.Cedo(1.5));
                ok("musica em outro aparelho nao pausa",
                   Tocador.EmOutroAparelho("Spotify", new[] { "steam" }) &&
                       !Tocador.EmOutroAparelho("Spotify", new[] { "spotify" }) &&
                       !Tocador.EmOutroAparelho("Edge", new string[0]));
                ok("volta rapida: insiste, mas nao para sempre",
                   Janela.Insiste(h0, h0.AddSeconds(5)) && !Janela.Insiste(h0, h0.AddSeconds(13)));
            }
            ok("programa comum nao conta",
               Vigia.PastaDe(@"C:\Windows\explorer.exe") == null && Vigia.PastaDe(null) == null);
            var foto = Vigia.Foto();
            var antigos = Process.GetProcesses().Select(p => p.ProcessName).Distinct().ToList();
            ok("lista leve ve os mesmos programas (" + foto.Count + ")",
               antigos.Count(x => !foto.Values.Contains(x)) <= 3);
            ok("jogo aberto de verdade e percebido", Vigia.Outros(foto).Contains("JogoTeste"));
            ok("e na segunda olhada tambem", Vigia.Outros(Vigia.Foto()).Contains("JogoTeste"));
            ok("o proprio jogo nao entra na medicao", Vigia.NomesDosOutros().Contains("jogoteste"));
            var dt = Path.Combine(Path.GetDirectoryName(a[1]), "discos_teste.txt");
            Func<string, string> cons = x => string.Join(
                ",",
                Saude.Consertados(dt, x.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList())
                    .ToArray());
            ok("disco consertado avisa uma vez so",
               cons("") == "" && cons("C:") == "" && cons("C:") == "" && cons("") == "C:" && cons("") == "");
            using (var np = Process.Start(new ProcessStartInfo(
                       "ping.exe", "-n 30 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true }))
            { // abre um programa e ve se ele entra e sai da lista
                Thread.Sleep(300);
                bool viu = Vigia.Foto().Values.Contains("ping", StringComparer.OrdinalIgnoreCase);
                np.Kill();
                np.WaitForExit();
                ok("programa novo entra na lista e sai ao fechar",
                   viu && !Vigia.Foto().ContainsKey((uint)np.Id));
            }
            var w = Stopwatch.StartNew();
            for (int i = 0; i < 50; i++)
                Vigia.Outros(Vigia.Foto());
            o.Add("lista leve: " + (w.ElapsedMilliseconds / 50.0) + " ms");
            w.Restart();
            for (int i = 0; i < 10; i++)
                foreach (var p in Process.GetProcesses())
                {
                    var x = p.ProcessName;
                    p.Dispose();
                }
            o.Add("lista antiga: " + (w.ElapsedMilliseconds / 10.0) + " ms");
            var mp = Vigia.MaisPesado(3000, x => false);
            o.Add("mais pesado agora: " + mp.Key + " " + mp.Value + "%");
            o.Add("outros instalados: " + string.Join(", ", OutrosInstalados().ToArray()));
            File.WriteAllLines(a[1], o.ToArray());
            return 0;
        }
        // --som <arquivo>: simula a troca de som e confere as saidas de verdade, sem mudar a escolhida
        if (a.Length == 2 && a[0] == "--som")
        {
            var o = new List<string>();
            Action<string, bool> ok = (t, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + t);
            Dictionary<string, string> sai = null;
            string def = null;
            bool da = true;
            Func<Som> novo = () =>
            {
                sai = new Dictionary<string, string> { { "fone", "JBL" }, { "caixa", "Alto-falantes" } };
                def = "fone";
                da = true;
                return new Som(() => sai, () => def,
                               x =>
                               {
                                   if (da)
                                       def = x;
                                   return da;
                               },
                               x => "TV X",
                               x =>
                               {});
            };
            Action<Som, string, bool, int> anda = (z, t, l, k) =>
            {
                for (int i = 0; i < k; i++)
                    z.Passo(t, l);
            };
            Action chega = () => sai["tv"] = "tv x";
            Action sai1 = () =>
            {
                sai.Remove("tv");
                if (def == "tv")
                    def = "caixa";
            }; // o Windows escolhe outra quando a TV some
            var s = novo();
            anda(s, Tela.LG, true, 3);
            ok("no LG nao mexe no som", def == "fone");
            anda(s, Tela.TV, true, 4);
            chega();
            anda(s, Tela.TV, true, 1);
            ok("na TV o som vai para a TV, mesmo que ela demore", def == "tv");
            anda(s, Tela.TV, true, 20);
            sai1();
            anda(s, Tela.LG, true, 1);
            ok("voltou para o LG: som volta para o fone", def == "fone");
            chega();
            anda(s, Tela.TV, true, 2);
            ok("e vai de novo na proxima vez", def == "tv");
            s = novo();
            anda(s, Tela.LG, true, 1);
            chega();
            anda(s, Tela.TV, true, 3);
            def = "caixa";
            anda(s, Tela.TV, true, 3);
            ok("escolheu outra saida usando a TV: respeita", def == "caixa");
            sai1();
            anda(s, Tela.LG, true, 3);
            ok("e nao desfaz ao sair", def == "caixa");
            s = novo();
            anda(s, Tela.LG, true, 1);
            chega();
            anda(s, Tela.TV, true, 3);
            sai1();
            sai.Remove("fone");
            anda(s, Tela.LG, true, 5);
            ok("fone desligado: espera", def == "caixa");
            sai["fone"] = "JBL";
            anda(s, Tela.LG, true, 1);
            ok("fone ligou logo depois: volta para ele", def == "fone");
            s = novo();
            anda(s, Tela.LG, false, 1);
            chega();
            anda(s, Tela.TV, false, 5);
            ok("desligado: nao mexe", def == "fone");
            s = novo();
            anda(s, Tela.LG, true, 1);
            string av = null;
            for (int i = 0; i < 40; i++)
                av = s.Passo(Tela.TV, true) ?? av;
            ok("TV sem som: avisa e deixa como esta", av != null && def == "fone");
            s = novo();
            anda(s, Tela.LG, true, 1);
            chega();
            da = false;
            ok("troca falhou: avisa", s.Passo(Tela.TV, true) != null);
            s = novo();
            chega();
            def = "tv";
            anda(s, Tela.TV, true, 3);
            ok("app abriu ja na TV: fica na TV", def == "tv");
            s = novo();
            anda(s, Tela.LG, true, 3);
            chega();
            def = "tv";
            anda(s, Tela.TV, true, 3);
            anda(s, Tela.LG, true, 2);
            ok("o Windows passou o som para a TV antes do app: com as duas ligadas, ele volta para o fone",
               def == "fone");
            s = novo();
            anda(s, Tela.LG, true, 3);
            chega();
            def = "tv";
            anda(s, Tela.LG, true, 2);
            anda(s, Tela.TV, true, 3);
            anda(s, Tela.LG, true, 2);
            ok("e volta tambem se o app viu a troca pelo meio", def == "fone");
            var gs = Path.Combine(Path.GetTempPath(), "tj_som_" + Guid.NewGuid().ToString("N"));
            Func<Som, Som> com = z =>
            {
                z.Arq = gs;
                return z;
            };
            s = com(novo());
            anda(s, Tela.LG, true, 1);
            chega();
            anda(s, Tela.TV, true, 3);
            bool gravou = File.Exists(gs);
            s = com(novo());
            chega();
            def = "tv";
            anda(s, Tela.TV, true, 5);
            sai1();
            anda(s, Tela.LG, true, 2);
            ok("app reiniciou na TV: o som ainda volta para o fone",
               gravou && def == "fone" && !File.Exists(gs));
            File.WriteAllText(gs, "fone");
            s = com(novo());
            def = "caixa";
            anda(s, Tela.LG, true, 2);
            ok("trocou de tela com o app fechado: o som volta ao abrir", def == "fone" && !File.Exists(gs));
            s = com(novo());
            anda(s, Tela.LG, true, 1);
            chega();
            anda(s, Tela.TV, true, 3);
            def = "caixa";
            anda(s, Tela.TV, true, 2);
            sai1();
            anda(s, Tela.LG, true, 2);
            ok("escolheu outra saida na TV: esquece a antiga", def == "caixa" && !File.Exists(gs));
            File.Delete(gs);
            var p0 = Audio.Padrao();
            var lista = Audio.Ativas();
            ok("le as saidas de verdade", p0 != null && lista.ContainsKey(p0));
            ok("o Windows aceita a troca (a mesma saida)", Audio.Usar(p0) && Audio.Padrao() == p0);
            foreach (var x in lista)
                o.Add((x.Key == p0 ? "* " : "  ") + x.Value);
            o.Add("nome do monitor: LG=" + Troca.Monitor(Tela.LG) + " TV=" + Troca.Monitor(Tela.TV));
            File.WriteAllLines(a[1], o.ToArray());
            return 0;
        }
        // --saude <arquivo> <png>: le a saude do PC de verdade e desenha a janela
        if (a.Length == 3 && a[0] == "--saude")
        {
            Placa.Atualizar();
            Thread.Sleep(2500);
            var l = Saude.Ver();
            File.WriteAllLines(a[1],
                               l.Select(i => (i.Ruim ? "[!] " : "[ ] ") + i.Nome + ": " + i.Texto).ToArray());
            using (var j = new JanelaPartidas(Path.GetDirectoryName(a[1]), x =>
                                                                           {}))
            {
                j.ShowInTaskbar = false;
                j.StartPosition = FormStartPosition.Manual;
                j.Location = new Point(-5000, -5000);
                j.Show();
                Application.DoEvents();
                using (var b = new Bitmap(j.Width, j.Height))
                {
                    j.DrawToBitmap(b, new Rectangle(0, 0, j.Width, j.Height));
                    b.Save(a[2]);
                }
            }
            return 0;
        }
        // --validar <arquivo>: pergunta ao Windows se a troca de tela funcionaria, sem trocar
        if (a.Length == 2 && a[0] == "--validar")
        {
            var o = new List<string> { "conectadas: " + string.Join(", ", Troca.Conectadas().ToArray()),
                                       "atual: " + Tela.Atual() };
            foreach (var t in new[] { Tela.LG, Tela.TV })
            {
                var v = Troca.Ir(t, true);
                o.Add(t + ": ir=" + (v != null) + " voltar=" + (v != null && v()));
            }
            File.WriteAllLines(a[1], o.ToArray());
            return 0;
        }
        // --console: tela de inicio para a TV. --console-teste <pasta> <pasta do app>: desenha as telas em
        // arquivos
        if (a.Length == 2 && a[0] == "--guarda")
        {
            int pg;
            if (int.TryParse(a[1], out pg))
                Cortina.Vigiar(dir, pg);
            return 0;
        } // devolve a barra de tarefas se o app parar
        // --console-tempo <arquivo>: monta o modo console sem mostrar e anota quanto demorou
        if (a.Length == 2 && a[0] == "--console-tempo")
        {
            Lojas.Manual = Path.Combine(dir, "adicionados.txt");
            File.WriteAllText(a[1], Inicio.Tempos(dir, () => new Motor(dir, Lista())));
            System.Runtime.ProfileOptimization.StartProfile(null);
            return 0;
        }
        if (a.Length == 3 && a[0] == "--prova-site")
        {
            Inicio.ProvaSite = new[] { a[1], a[2] };
            a = new[] { "--console" };
        } // abre o site por dentro do modo imersao, sem som, e mede quanto o navegador demora para responder
        if (a.Length >= 2 && a[0] == "--cmd")
        {
            var ac = a[1].ToLowerInvariant();
            if (ac == "tela")
                ac = "alternar";
            var resto = a.Skip(2).ToArray();
            if (ac == "timer" && resto.Length == 1)
                resto = new[] { "desligar", resto[0] };
            return Pedido.Mandar(dir, new[] { ac }.Concat(resto).ToArray()) ? 0 : 1;
        }
        if (a.Length >= 1 && a.Length <= 2 && a[0] == "--console")
        {
            try
            {
                Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.High;
            }
            catch (Exception)
            {
            }
            Forca.Pode = true;
            Mutex mb;
            if (Mutex.TryOpenExisting("TelaJogos_unico", out mb))
                mb.Dispose();
            else
                Process.Start(Application.ExecutablePath, "--minimizado");
            Lojas.Manual = Path.Combine(dir, "adicionados.txt");
            Telas.Reconhecer(dir, x =>
                                  {});
            Inicio.Rodar(dir, () => new Motor(dir, Lista()), a.Length == 1,
                         a.Length == 2 && a[1].Contains(":") ? a[1] : null,
                         a.Length == 2 && a[1] == "adianta");
            return 0;
        }
        if (a.Length == 3 && a[0] == "--fluidez")
        {
            Inicio.Em4K = Environment.GetEnvironmentVariable("TELAJOGOS_4K") == "1";
            Lojas.Manual = Path.Combine(dir, "adicionados.txt");
            Telas.Reconhecer(dir, x =>
                                  {});
            Inicio.Fluidez(dir, new Motor(dir, Lista()), a[1], a[2].EndsWith("fraco"),
                           a[2].StartsWith("trofeus"));
            return 0;
        } // --fluidez pasta normal|fraco|trofeus|trofeusfraco
        if (a.Length == 2 && a[0] == "--cair")
        {
            Problema.Vigiar(a[1]);
            new Thread(() =>
                       { throw new InvalidOperationException("queda de teste"); })
                .Start();
            Thread.Sleep(5000);
            return 0;
        }
        if (a.Length > 2 && a[0] == "--capas")
        {
            Artista.Pasta = a[1];
            foreach (var t0 in a.Skip(2))
                File.AppendAllText(Path.Combine(a[1], "capas.txt"),
                                   t0 + ": " + (Artista.Buscar(t0) ? "chegou" : "nada") + " | " +
                                       string.Join(" ", new[] { "capa", "fundo", "logo", "deitada" }.Where(
                                                            q => Artista.Arquivo(t0, q) != null)) +
                                       "\r\n");
            return 0;
        }
        if (a.Length == 2 && a[0] == "--varrer")
        {
            Lojas.Manual = Path.Combine(dir, "adicionados.txt");
            var h = Stopwatch.StartNew();
            var l = Varrer.NoPC(() => false, (x, n) =>
                                             {});
            File.WriteAllLines(a[1],
                               l.Select(x => x.Nome + " | " + x.Exe)
                                   .Concat(new[] { h.ElapsedMilliseconds + " ms" })
                                   .Concat(Varrer.Contar().Select(c => c.Loja + ": " + c.Frase()))
                                   .ToArray(),
                               Encoding.UTF8);
            return 0;
        } // so mostra, nao adiciona
        if (a.Length == 2 && a[0] == "--passeio")
        {
            Inicio.Em4K = Environment.GetEnvironmentVariable("TELAJOGOS_4K") == "1";
            string[] r;
            try
            {
                Telas.Reconhecer(a[1], x =>
                                       {});
                r = Inicio.Passear(dir, a[1]);
            }
            catch (Exception e)
            {
                r = new[] { "FALHOU  " + e };
            }
            File.WriteAllLines(Path.Combine(a[1], "passeio.txt"), r);
            return 0;
        }
        if (a.Length == 2 && a[0] == "--martelar")
            return Controle.Martelar(int.Parse(a[1])) > 0
                       ? 0
                       : 1; // prova de que a leitura do controle nao derruba o app
        if (a.Length == 1 && a[0] == "--amigos")
            return Amigos.Guardar(dir);
        if (a.Length == 3 && a[0] == "--conquistas")
            return Trofeus.Guardar(dir, a[1], a[2]);
        if (a.Length == 3 && a[0] == "--amigo-mensagem")
            return Amigos.Enviar(a[1], a[2]);
        if (a.Length == 2 && a[0] == "--fotos-avisos")
        {
            AvisoControle.Fotos(a[1]);
            foreach (var x in AvisoBaixar.Testar(a[1]))
                Console.WriteLine(x);
            Inicio.AvisoConquista.Fotos(dir, a[1]);
            return 0;
        }
        if (a.Length == 2 && a[0] == "--ritmo-avisos")
        { // mostra os avisos de verdade, sem som, e grava o tempo de cada quadro
            Deslize.Medida = new List<string>();
            var rl = Stopwatch.StartNew();
            int et = 0;
            AvisoControle.Mostrar(AvisoControle.Que.Entrou, true, new Carga { Nivel = 75 }, false);
            var tm = new System.Windows.Forms.Timer { Interval = 50 };
            tm.Tick += (s, e) =>
            {
                if (et == 0 && rl.ElapsedMilliseconds > 1300)
                {
                    et = 1;
                    AvisoControle.Mostrar(AvisoControle.Que.Saiu, true, null, false);
                }
                else if (et == 1 && !AvisoControle.Tem)
                {
                    tm.Stop();
                    System.Windows.Forms.Application.ExitThread();
                }
            };
            tm.Start();
            System.Windows.Forms.Application.Run();
            rl.Restart();
            using (var f = new AvisoFim("suspender", () => rl.ElapsedMilliseconds > 1500)) f.ShowDialog();
            Inicio.RitmoMenu(dir);
            File.WriteAllLines(a[1], Deslize.Medida);
            return 0;
        }
        if (a.Length == 2 && a[0] == "--ver-aviso")
        {
            Inicio.AvisoConquista.NaMesa(dir, a[1].Split(','));
            return 0;
        } // mostra os avisos de conquista na area de trabalho, sem mudar a escolha da pessoa
        if (a.Length == 5 && a[0] == "--menu")
        {
            Lojas.Manual = Path.Combine(dir, "adicionados.txt");
            Inicio.Menu(dir, a);
            return 0;
        } // menu por cima do jogo
        if ((a.Length == 3 || a.Length == 4) && a[0] == "--console-teste")
        {
            int pt = a.Length == 4 ? int.Parse(a[3]) : 0;
            Inicio.Em4K = Environment.GetEnvironmentVariable("TELAJOGOS_4K") == "1";
            var o = new List<string>();
            try
            {
                if (pt != 2)
                {
                    o.AddRange(Controle.Testar());
                    AvisoControle.Fotos(a[1]);
                    o.AddRange(AvisoBaixar.Testar(a[1]));
                    o.AddRange(Turbo.Testar());
                    o.AddRange(AlexaLocal.Testar());
                }
                o.AddRange(Inicio.Imagens(a[2], new Motor(a[1], Lista()), a[1], pt));
            }
            catch (Exception e)
            {
                o.Add("FALHOU  " + e);
            }
            File.WriteAllLines(Path.Combine(a[1], "console.txt"), o.ToArray());
            return 0;
        }
        if (a.Length == 1 && a[0] == "--peso")
        {
            Turbo.Peso();
            return 0;
        } // programa pesado de mentira
        if (a.Length == 2 && a[0] == "--turbo")
        {
            string[] r;
            try
            {
                r = Turbo.TestarPeso(a[1]);
            }
            catch (Exception e)
            {
                r = new[] { "FALHOU  " + e };
            }
            File.WriteAllLines(Path.Combine(a[1], "turbo_medido.txt"), r);
            return 0;
        }
        if (a.Length == 1 && a[0] == "--janela")
        {
            Application.Run(new JanelaTeste());
            return 0;
        } // programa de mentira para o teste de fechar e abrir
        Application.EnableVisualStyles();
        if (a.Length == 2 && (a[0] == "--ligar-fps" || a[0] == "--desligar-fps"))
            return Permissao.Aplicar(dir, a[1], a[0] == "--ligar-fps");
        // --imagem <pasta de teste> <tela> <png>: desenha a janela num arquivo, sem mostrar
        if (a.Length == 4 && a[0] == "--imagem")
        {
            if (File.Exists(Path.Combine(a[1], "telas_do_pc.txt")))
                Telas.Reconhecer(a[1], x =>
                                       {});
            var li = Lista();
            foreach (var g in li)
                g.Arquivo = Path.Combine(a[1], "jogos", g.Nome + "-" + Path.GetFileName(g.Arquivo));
            Placa.Atualizar();
            Thread.Sleep(2500);
            using (var j = new Janela(new Motor(a[1], li), a[1]))
            {
                j.ShowInTaskbar = false;
                j.StartPosition = FormStartPosition.Manual;
                j.Location = new Point(-5000, -5000);
                j.Show();
                j.Exemplo(a[2]);
                Application.DoEvents();
                using (var b = new Bitmap(j.Width, j.Height,
                                          System.Drawing.Imaging.PixelFormat
                                              .Format24bppRgb)) /* com transparencia o Windows troca um tom
                                                                   quase preto por preto na foto */
                    for (int i = 0; i < 12; i++)
                {
                    j.Pagina(i >= 9 ? 3 : i >= 5 ? 0 : i % 4);
                    if (i >= 9)
                        j.Aba3(i - 8);
                    if (i > 5 && i < 9)
                        j.ExemploCor(i - 5);
                    if (i == 4)
                        j.ExemploBaixar();
                    if (i == 5 && !j.ExemploSemArte())
                        return 9;
                    if (i == 1)
                        j.ExemploPC();
                    if (i == 0)
                        j.ExemploDownload();
                    Application.DoEvents();
                    j.DrawToBitmap(b, new Rectangle(0, 0, j.Width, j.Height));
                    var o = j.PointToScreen(Point.Empty);
                    using (var c = b.Clone(new Rectangle(o.X - j.Left, o.Y - j.Top, j.ClientSize.Width,
                                                         j.ClientSize.Height),
                                           b.PixelFormat))
                        c.Save(i == 0 ? a[3] : Path.Combine(a[1], "pagina" + i + ".png"));
                }
                foreach (var w in new Form[] { new BoasVindas(), new NomesTelas(), new PerguntaTelas(),
                                               new JanelaBotoes(a[1], new Motor(a[1], Lista()).Jogos),
                                               new JanelaEspaco(a[1], x =>
                                                                      {}),
                                               new JanelaDisco(x =>
                                                               {}),
                                               new JanelaLonge(x =>
                                                               {}),
                                               new JanelaRecomp(a[1],
                                                                x =>
                                                                {},
                                                                () =>
                                                                {}),
                                               new JanelaVarrer(x =>
                                                                {},
                                                   () =>
                                                                {}),
                                               new JanelaProblema(a[1]),
                                               new JanelaNovas(Atualiza.VERSAO, Atualiza.DESTA, true) })
                    using (w)
                    {
                        w.ShowInTaskbar = false;
                        w.StartPosition = FormStartPosition.Manual;
                        w.Location = new Point(-5000, -5000);
                        w.Show();
                        if (w is JanelaVarrer)
                        {
                            ((JanelaVarrer)w)
                                .Mostrar(new List<Achado> {
                                    new Achado { Nome = "Aventura", Pasta = @"D:\Jogos\Aventura" },
                                    new Achado { Nome = "Corrida", Pasta = @"E:\Games\Corrida" }
                                });
                            Thread.Sleep(1500);
                            Application.DoEvents();
                        }
                        if (w is JanelaEspaco)
                            ((JanelaEspaco)w).Encher(Espaco.Ver());
                        if (w is JanelaDisco)
                            ((JanelaDisco)w).Encher(NoDisco.Todos(), DateTime.Now);
                        if (w is JanelaLonge)
                            ((JanelaLonge)w).Encher(Longe.Ver());
                        Application.DoEvents();
                        using (var b = new Bitmap(w.Width, w.Height))
                        {
                            w.DrawToBitmap(b, new Rectangle(0, 0, w.Width, w.Height));
                            b.Save(Path.Combine(a[1], w is JanelaVarrer     ? "varrer.png"
                                                      : w is JanelaProblema ? "problema.png"
                                                      : w is JanelaRecomp   ? "recomp.png"
                                                      : w is JanelaNovas    ? "novas.png"
                                                      : w is BoasVindas     ? "boasvindas.png"
                                                      : w is JanelaBotoes   ? "botoes.png"
                                                      : w is JanelaEspaco   ? "espaco.png"
                                                      : w is JanelaDisco    ? "disco.png"
                                                      : w is PerguntaTelas  ? "telas.png"
                                                      : w is JanelaLonge    ? "longe.png"
                                                                            : "nomes.png"));
                        }
                    }
            }
            return 0;
        }
        if (a.Length >= 3 && a[0] == "--trocar")
            return Atualiza.Ajudar(a, new Motor(Path.GetDirectoryName(a[2]), new List<Jogo>()).Log);
        bool nova;
        var mx = new Mutex(true, "TelaJogos_unico", out nova);
        var ev = new EventWaitHandle(false, EventResetMode.AutoReset, "TelaJogos_mostrar");
        if (!nova)
        {
            if (!a.Contains("--minimizado"))
                ev.Set();
            return 0;
        } // ja esta rodando: so mostra a janela
        try
        {
            Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.High;
        }
        catch (Exception)
        {
        }
        Problema.Vigiar(dir);
        var passos = new List<string>();
        var rel = Stopwatch.StartNew();
        Action<string> marca = n => passos.Add(n + " " + rel.ElapsedMilliseconds);
        if (a.Contains("--minimizado") && Primeiro.Deve(dir, Entrada.Hora(), DateTime.Now))
            try
            {
                var tc0 = TelaConsole.Destino(TelaConsole.Ler(dir), Tela.Atual(), Troca.Conectadas());
                if (tc0 != null)
                {
                    Troca.So = Quantas.Ler(dir) != "duas";
                    Troca.Ir(tc0, false);
                    marca("tela");
                }
            }
            catch (Exception)
            {
            }
        if (a.Contains("--minimizado") && Primeiro.Cobrir(dir))
        {
            marca("cobriu");
            Preparo.Comecar(dir);
            try
            {
                Janela.Adiantado = Process.Start(new ProcessStartInfo(
                    Application.ExecutablePath, "--console") { UseShellExecute = false });
                Primeiro.Ate(Janela.Adiantado.Id);
            }
            catch (Exception)
            {
            }
            marca("console");
        }
        Lojas.Manual = Path.Combine(dir, "adicionados.txt");
        var diz = new Motor(dir, new List<Jogo>());
        Telas.Reconhecer(dir, diz.Log);
        marca("telas");
        var li0 = Lista();
        marca("jogos");
        var mo0 = new Motor(dir, li0);
        marca("motor");
        Janela.SemPagina = a.Contains("--minimizado");
        Janela.Marca = marca;
        var jan = new Janela(mo0, dir);
        marca("janela");
        Janela.Marca = null;
        jan.Ligar(ev, a.Contains("--minimizado"));
        marca("pronto");
        mo0.Log("Tempos (ms): " + string.Join(", ", passos.ToArray()));
        BotaoPS.Iniciar(dir, () => !Janela.PSnaGameBar());
        if (!a.Contains("--minimizado") || !a.Contains("--volta-console") && Atualiza.Voltando(dir))
            jan.Mostrar();
        if (a.Contains("--volta-console"))
            jan.VoltaConsole();
        Atualiza.Limpar(dir);
        Forca.Pode = true;
        var fila = SynchronizationContext.Current;
        if (fila != null)
            Travada.Vigiar("app", f => fila.Post(_ => f(), null), mo0.Log);
        Application.Run();
        GC.KeepAlive(mx);
        return 0;
    }
}
