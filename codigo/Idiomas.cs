// Idiomas. O app e escrito em portugues; o texto so e traduzido na hora de aparecer, entao registros e
// arquivos continuam iguais. As traducoes ficam em idiomas.tsv: uma linha por texto, uma coluna por idioma.
// {0}, {1}... sao os pedacos que mudam.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

static class Idioma
{
    public static readonly string[][] Todos = { new[] { "pt", "Português" }, new[] { "en", "English" },
                                                new[] { "es", "Español" }, new[] { "fr", "Français" },
                                                new[] { "de", "Deutsch" } };
    class Molde
    {
        public Regex R;
        public string Para;
        public int Peso;
    }
    static Dictionary<string, string> certos;
    static List<Molde> moldes;
    static readonly Dictionary<string, string> feitos = new Dictionary<string, string>();
    static readonly object trava = new object();
    static string qual;
    public static HashSet<string> Faltas; // so nos testes: textos que apareceram sem traducao
    static string Arq
    {
        get {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "idioma.txt");
        }
    }
    // Escolha da pessoa; sem escolha, o idioma do Windows; se ele nao existe aqui, ingles.
    public static CultureInfo Cultura
    {
        get {
            return new CultureInfo(Qual == "pt" ? "pt-BR" : Qual);
        }
    }
    public static string Qual
    {
        get {
            if (qual == null)
                qual = Decidir(Environment.GetEnvironmentVariable("TELAJOGOS_IDIOMA") ?? Guardado(),
                               CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
            return qual;
        }
    }
    static string Guardado()
    {
        try
        {
            return File.Exists(Arq) ? File.ReadAllText(Arq).Trim() : null;
        }
        catch (IOException)
        {
            return null;
        }
    }
    public static string Decidir(string escolha, string windows)
    {
        return Todos.Any(x => x[0] == escolha) ? escolha : Todos.Any(x => x[0] == windows) ? windows : "en";
    }
    public static void Escolher(string id)
    {
        File.WriteAllText(Arq, id);
    }
    public static string Nome
    {
        get {
            return Todos.First(x => x[0] == Qual)[1];
        }
    }
    public static void Usar(string id)
    {
        lock (trava)
        {
            qual = id;
            certos = null;
            feitos.Clear();
        }
    } // testes

    static string Solto(string s)
    {
        return s.Replace("\\n", "\n");
    }
    public static List<string[]> Tabela()
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("idiomas.tsv")) using (
            var r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd()
            .Replace("\r", "")
            .Split('\n')
            .Where(x => x != "" && x[0] != '#')
            .Select(x => x.Split('\t').Select(Solto).ToArray())
            .ToList();
    }
    static void Abrir()
    {
        certos = new Dictionary<string, string>();
        moldes = new List<Molde>();
        var t = Tabela();
        int c = Array.IndexOf(t[0], Qual);
        if (c < 1)
            return;
        foreach (var l in t.Skip(1))
        {
            if (l.Length <= c || l[c] == "")
                continue;
            certos[l[0]] = l[c];
            if (!l[0].Contains("{0}"))
                continue;
            bool curto = Regex.Replace(l[0], @"\{\d}", "").Count(char.IsLetter) <
                         5; /* modelo curto, como "{0} de {1}", so vale com numeros: nome de jogo nao pode ser
                               traduzido */
            var p = Regex.Escape(l[0]);
            p = Regex.Replace(p, @"\\\{(\d)}",
                              m => "(?<p" + m.Groups[1].Value + ">" +
                                   (curto ? @"\d[^ ]*(?: [^ ]+)??" : ".+?") + ")");
            moldes.Add(new Molde { R = new Regex("^" + p + "$", RegexOptions.Singleline), Para = l[c],
                                   Peso = Regex.Replace(l[0], @"\{\d}", "").Length });
        }
        moldes = moldes.OrderByDescending(x => x.Peso).ToList();
    }
    static readonly string[] cortes = { "\n\n", "\n", "   |   ", "   •   ", "  ·  ",
                                        " · ",  ". ", ", ",      ": ",      "; " };
    static string Buscar(string s, int fundo)
    {
        string r;
        if (certos.TryGetValue(s, out r))
            return r;
        var a = s.Trim();
        if (a.Length != s.Length)
        {
            if (a == "")
                return s;
            r = Buscar(a, fundo);
            return r == null ? null : s.Replace(a, r);
        }
        if (!s.Any(char.IsLetter))
            return s;
        if (fundo > 5)
            return null;
        foreach (var m in moldes)
        {
            var x = m.R.Match(s);
            if (x.Success)
                return Regex.Replace(m.Para, @"\{(\d)}",
                                     y =>
                                     {
                                         var v = x.Groups["p" + y.Groups[1].Value].Value;
                                         return Buscar(v, fundo + 1) ?? v;
                                     });
        }
        foreach (var c in cortes)
        {
            if (s.IndexOf(c, StringComparison.Ordinal) < 0)
                continue;
            bool achou = false;
            var sem = new List<string>();
            var l = s.Split(new[] { c }, StringSplitOptions.None)
                        .Select(x =>
                                {
                                    var q = Buscar(x, fundo + 1);
                                    if (q != null && q != x)
                                        achou = true;
                                    if (q == null)
                                        sem.Add(x);
                                    return q ?? x;
                                })
                        .ToArray();
            if (!achou)
                continue;
            if (Faltas != null)
                foreach (var x in sem)
                    Faltas.Add("~ " + x);
            return string.Join(c, l);
        }
        if (s.EndsWith(".") && (r = Buscar(s.TrimEnd('.'), fundo + 1)) != null && r != s.TrimEnd('.'))
            return r + ".";
        return null;
    }
    public static string T(string s)
    {
        if (string.IsNullOrEmpty(s) || Qual == "pt" && Faltas == null)
            return s;
        lock (trava)
        {
            if (Qual == "pt")
                return s;
            string r;
            if (feitos.TryGetValue(s, out r))
                return r;
            if (certos == null)
                Abrir();
            r = Buscar(s, 0);
            if (r == null)
            {
                if (Faltas != null)
                    Faltas.Add(s);
                r = s;
            }
            if (feitos.Count > 3000)
                feitos.Clear();
            feitos[s] = r;
            return r;
        }
    }
    // Conferencia: com TELAJOGOS_FALTAS, anota no fim tudo o que apareceu sem traducao.
    public static void Conferir()
    {
        var f = Environment.GetEnvironmentVariable("TELAJOGOS_FALTAS");
        if (string.IsNullOrEmpty(f))
            return;
        Faltas = new HashSet<string>();
        AppDomain.CurrentDomain.ProcessExit += (s, e) =>
        {
            lock (trava)
                File.WriteAllLines(f, Faltas.OrderBy(x => x).Select(x => x.Replace("\n", "\\n")).ToArray());
        };
    }
    // So nos testes: o primeiro pedaco que ficou em portugues, ou vazio.
    public static string SemTraducao(IEnumerable<string> l)
    {
        var velho = Qual;
        var f0 = Faltas;
        try
        {
            foreach (var x in Todos.Skip(1))
            {
                Usar(x[0]);
                Faltas = new HashSet<string>();
                foreach (var s in l)
                    T(s);
                if (Faltas.Count > 0)
                    return x[0] + " " + string.Join(" / ", Faltas.Take(4));
            }
            return "";
        }
        finally
        {
            Usar(velho);
            Faltas = f0;
        }
    }
    public static IEnumerable<string> Testar()
    {
        Func<string, bool, string> ok = (n, v) => (v ? "PASSOU  " : "FALHOU  ") + n;
        var t = Tabela();
        int cols = Todos.Length;
        var ruins = t.Where(l => l.Length != cols || l.Any(x => x.Trim() == "")).Select(l => l[0]).ToList();
        yield return ok("idiomas: toda linha tem os " + cols + " idiomas" +
                            (ruins.Count > 0 ? ": " + string.Join(" / ", ruins.Take(5)) : ""),
                        ruins.Count == 0 && t[0].SequenceEqual(Todos.Select(x => x[0])));
        var marca = new Regex(@"\{\d}");
        ruins = t.Skip(1)
                    .Where(l => l.Skip(1).Any(x => !marca.Matches(x)
                                                        .Cast<Match>()
                                                        .Select(m => m.Value)
                                                        .Distinct()
                                                        .OrderBy(z => z)
                                                        .SequenceEqual(marca.Matches(l[0])
                                                                           .Cast<Match>()
                                                                           .Select(m => m.Value)
                                                                           .Distinct()
                                                                           .OrderBy(z => z))))
                    .Select(l => l[0])
                    .ToList();
        yield return ok("idiomas: os pedacos que mudam estao em todos" +
                            (ruins.Count > 0 ? ": " + string.Join(" / ", ruins.Take(5)) : ""),
                        ruins.Count == 0);
        ruins = t.Skip(1).GroupBy(l => l[0]).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        yield return ok("idiomas: nenhuma linha repetida" +
                            (ruins.Count > 0 ? ": " + string.Join(" / ", ruins.Take(5)) : ""),
                        ruins.Count == 0);
        yield return ok("idiomas: escolha, Windows e reserva",
                        Decidir("es", "pt") == "es" && Decidir(null, "pt") == "pt" &&
                            Decidir("xx", "ja") == "en" && Decidir(null, "de") == "de");
        var velho = Qual;
        try
        {
            Usar("en");
            yield return ok(
                "idiomas: texto certo, com pedacos e em partes",
                T("Jogar") == "Play" && T("há 5 dias") == "5 days ago" &&
                    T("20 h jogadas  ·  Última vez ontem") == "20 h played  ·  Last played yesterday" &&
                    T("Elden Ring") == "Elden Ring" && T("Senhor de Todos") == "Senhor de Todos" &&
                    T("3 de 12") == "3 of 12" && T("Faltam 2 h 5 min") == "2 h 5 min left" && T(" ") == " ");
            Usar("pt");
            yield return ok("idiomas: portugues fica como esta", T("Jogar") == "Jogar");
        }
        finally
        {
            Usar(velho);
        }
    }
}

// As mesmas pecas do Windows, com o texto traduzido na entrada. Por terem o mesmo nome, o resto do app usa
// estas sem mudar nada.
class Label : System.Windows.Forms.Label
{
    public override string Text
    {
        get {
            return base.Text;
        }
        set {
            base.Text = Idioma.T(value);
        }
    }
}
class TextBlock : System.Windows.Controls.TextBlock
{
    public new string Text
    {
        get {
            return base.Text;
        }
        set {
            base.Text = Idioma.T(value);
        }
    }
}
class ToolTip : System.Windows.Forms.ToolTip
{
    public new void SetToolTip(System.Windows.Forms.Control c, string s)
    {
        base.SetToolTip(c, Idioma.T(s));
    }
}
class ContextMenuStrip : System.Windows.Forms.ContextMenuStrip
{
    protected override void OnOpening(System.ComponentModel.CancelEventArgs e)
    {
        base.OnOpening(e);
        Traduz(Items);
    }
    static void Traduz(System.Windows.Forms.ToolStripItemCollection l)
    {
        foreach (System.Windows.Forms.ToolStripItem i in l)
        {
            i.Text = Idioma.T(i.Text);
            var m = i as System.Windows.Forms.ToolStripMenuItem;
            if (m != null)
                Traduz(m.DropDownItems);
        }
    }
}
static class TextRenderer
{
    public static void DrawText(System.Drawing.IDeviceContext g, string s, System.Drawing.Font f,
                                System.Drawing.Rectangle r, System.Drawing.Color c,
                                System.Windows.Forms.TextFormatFlags l)
    {
        System.Windows.Forms.TextRenderer.DrawText(g, Idioma.T(s), f, r, c, l);
    }
    public static System.Drawing.Size MeasureText(System.Drawing.IDeviceContext g, string s,
                                                  System.Drawing.Font f, System.Drawing.Size t,
                                                  System.Windows.Forms.TextFormatFlags l)
    {
        return System.Windows.Forms.TextRenderer.MeasureText(g, Idioma.T(s), f, t, l);
    }
    public static System.Drawing.Size MeasureText(string s, System.Drawing.Font f, System.Drawing.Size t,
                                                  System.Windows.Forms.TextFormatFlags l)
    {
        return System.Windows.Forms.TextRenderer.MeasureText(Idioma.T(s), f, t, l);
    }
}
static class MessageBox
{
    public static System.Windows.Forms.DialogResult Show(
        System.Windows.Forms.IWin32Window w, string s, string t,
        System.Windows.Forms.MessageBoxButtons b = System.Windows.Forms.MessageBoxButtons.OK,
        System.Windows.Forms.MessageBoxIcon i = System.Windows.Forms.MessageBoxIcon.None)
    {
        return System.Windows.Forms.MessageBox.Show(w, Idioma.T(s), Idioma.T(t), b, i);
    }
}
