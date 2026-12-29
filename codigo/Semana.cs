// Sua semana: quanto a pessoa jogou em cada um dos ultimos 7 dias e em quais jogos. Vem das partidas que o
// proprio app anotou neste PC.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

class Semana
{
    public int[] Dia = new int[7];
    public int Total, Antes = -1;
    public List<KeyValuePair<string, int>> Jogos =
        new List<KeyValuePair<string, int>>(); // Dia[6] = hoje; Antes = os 7 dias anteriores, -1 = o app
                                               // ainda nao anotava
    static readonly Regex linha =
        new Regex(@"^\uFEFF?(\d\d/\d\d \d\d:\d\d)  (.+?): (?:(\d+) h ?)?(?:(\d+) min)?,");
    public static Semana De(IEnumerable<string> ls, DateTime agora)
    {
        var s = new Semana();
        var soma = new Dictionary<string, double>();
        var dia = new double[7];
        double antes = 0;
        var hoje = agora.Date;
        DateTime velha = DateTime.MaxValue;
        foreach (var x in ls)
        {
            var m = linha.Match(x);
            DateTime fim;
            if (!m.Success ||
                !DateTime.TryParseExact(agora.Year + "/" + m.Groups[1].Value, "yyyy/dd/MM HH:mm",
                                        CultureInfo.InvariantCulture, DateTimeStyles.None, out fim))
                continue;
            if (fim > agora.AddMinutes(5))
                fim = fim.AddYears(-1); // a linha nao guarda o ano
            int min = (m.Groups[3].Success ? int.Parse(m.Groups[3].Value) * 60 : 0) +
                      (m.Groups[4].Success ? int.Parse(m.Groups[4].Value) : 0);
            if (min <= 0 || min > 2880)
                continue;
            var de = fim.AddMinutes(-min);
            if (de < velha)
                velha = de;
            for (var d = de.Date; d <= fim.Date; d = d.AddDays(1))
            { // partida que passou da meia-noite conta nos dois dias
                double q = ((fim < d.AddDays(1) ? fim : d.AddDays(1)) - (de > d ? de : d)).TotalMinutes;
                if (q <= 0)
                    continue;
                int k = 6 - (int)(hoje - d).TotalDays;
                if (k >= 0 && k < 7)
                {
                    dia[k] += q;
                    double a;
                    soma.TryGetValue(m.Groups[2].Value, out a);
                    soma[m.Groups[2].Value] = a + q;
                }
                else if (k < 0 && k >= -7)
                    antes += q;
            }
        }
        s.Dia = dia.Select(x => (int)Math.Round(x)).ToArray();
        s.Total = (int)Math.Round(dia.Sum());
        if (velha.Date <= hoje.AddDays(-13))
            s.Antes = (int)Math.Round(antes);
        s.Jogos = soma.Where(x => x.Value >= 1)
                      .OrderByDescending(x => x.Value)
                      .Select(x => new KeyValuePair<string, int>(x.Key, (int)Math.Round(x.Value)))
                      .ToList();
        return s;
    }
    public static Semana Ler(string dir)
    {
        try
        {
            var f = Path.Combine(dir, "partidas.txt");
            if (File.Exists(f))
                return De(File.ReadAllLines(f, Encoding.UTF8), DateTime.Now);
        }
        catch (IOException)
        {
        }
        return new Semana();
    }
    public string Frase()
    {
        if (Total == 0)
            return Idioma.T("Nada nos últimos 7 dias");
        var t = string.Format(Idioma.T("{0} nos últimos 7 dias"), Uteis0(Total));
        int d = Total - Antes;
        return Antes < 0 || Math.Abs(d) < 10
                   ? t
                   : t + "  ·  " +
                         string.Format(Idioma.T(d > 0 ? "{0} a mais que na semana anterior"
                                                      : "{0} a menos que na semana anterior"),
                                       Uteis0(Math.Abs(d)));
    }
    public static string Uteis0(int m)
    {
        return Ficha.Tempo(m);
    }

    public static IEnumerable<string> Testar()
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var agora = new DateTime(2027, 1, 3, 20, 0, 0);
        var s = De(new[] { "lixo", "\uFEFF03/01 19:00  Jogo A: 60 min, até 60 °C",
                           "03/01 00:30  Jogo: B: 1 h 30 min, até 60 °C",
                           "28/12 10:00  Jogo A: 14 min, até 60 °C", "27/12 23:00  Jogo A: 50 min, até 60 °C",
                           "18/12 10:00  Jogo A: 20 min, até 60 °C" },
                   agora);
        yield return r("semana: soma os dias, vira a meia-noite e vira o ano",
                       s.Dia[6] == 90 && s.Dia[5] == 60 && s.Dia[0] == 14 && s.Total == 164 && s.Antes == 50);
        yield return r("semana: jogo mais jogado primeiro",
                       s.Jogos.Count == 2 && s.Jogos[0].Key == "Jogo: B" && s.Jogos[0].Value == 90 &&
                           s.Jogos[1].Value == 74);
        var v = De(new[] { "03/01 19:00  Jogo A: 60 min, até 60 °C" }, agora);
        yield return r("semana: sem historico nao compara",
                       v.Antes == -1 && v.Total == 60 && De(new string[0], agora).Total == 0);
    }
}

partial class Inicio
{
    // ---- Painel "Sua semana"
    void VerSemana()
    {
        VerSemana(Semana.Ler(dir), DateTime.Now);
    }
    void VerSemana(Semana s, DateTime agora)
    {
        Toque.Tocar("abrir");
        Painel("semana", "Sua semana", s.Frase());
        if (s.Total == 0)
        {
            var v =
                Texto("Jogue por 3 minutos ou mais e a partida aparece aqui.", 20, FontWeights.Normal, CLARO);
            v.TextWrapping = TextWrapping.Wrap;
            painel.Children.Add(v);
            PeDoPainel();
            return;
        }
        var c = new CultureInfo(Idioma.Qual == "pt" ? "pt-BR" : Idioma.Qual);
        int maior = Math.Max(1, s.Dia.Max());
        var g = new Grid { Height = 216, Margin = new Thickness(0, 0, 0, 26) };
        for (int i = 0; i < 7; i++)
        {
            g.ColumnDefinitions.Add(new ColumnDefinition());
            var p = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom,
                                     Margin = new Thickness(6, 0, 6, 0) };
            Grid.SetColumn(p, i);
            bool hoje = i == 6;
            int m = s.Dia[i];
            var t = Texto(m == 0   ? ""
                          : m < 60 ? m + " min"
                                   : (m / 60.0).ToString(m % 60 == 0 || m >= 600 ? "0" : "0.0", c) + " h",
                          17, FontWeights.SemiBold, hoje ? Calor.CREME : CLARO);
            t.TextAlignment = TextAlignment.Center;
            t.Margin = new Thickness(-6, 0, -6, 8);
            p.Children.Add(t);
            double alt = m == 0 ? 4 : Math.Max(8, 140.0 * m / maior);
            var b = new Border { Height = alt, CornerRadius = new CornerRadius(Math.Min(8, alt / 2)),
                                 Background = hoje ? Calor.Creme : Branco(m == 0 ? 0.1 : 0.34),
                                 RenderTransformOrigin = new Point(0.5, 1) };
            var e = new ScaleTransform(1, Calmo ? 1 : 0);
            b.RenderTransform = e;
            Anima(e, ScaleTransform.ScaleYProperty, 1, 380 + i * 50);
            p.Children.Add(b);
            var d = Texto(c.DateTimeFormat.GetAbbreviatedDayName(agora.AddDays(i - 6).DayOfWeek).TrimEnd('.'),
                          18, hoje ? FontWeights.SemiBold : FontWeights.Normal, hoje ? Calor.CREME : CLARO);
            d.TextAlignment = TextAlignment.Center;
            d.Margin = new Thickness(-6, 10, -6, 0);
            p.Children.Add(d);
            g.Children.Add(p);
        }
        painel.Children.Add(g);
        foreach (var j in s.Jogos.Take(5))
        {
            int k = fichas.FindIndex(f => f.G.Titulo == j.Key);
            var fi = k < 0 ? null : fichas[k];
            Por(fi == null ? j.Key : NomeBonito(fi.G.Titulo),
                () =>
                {
                    Fechar();
                    if (k >= 0)
                    {
                        andar = 1;
                        Ir(k);
                        Andares();
                    }
                },
                "Controle", null, null, Semana.Uteis0(j.Value));
        }
        PeDoPainel(null, "Ver o jogo");
    }
}
