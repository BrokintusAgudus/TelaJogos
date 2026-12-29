// Sons do modo console, feitos por conta na hora: notas curtas do mesmo acorde da abertura.
// Modo noturno: tudo mais baixo, mais curto e sem brilho. Nunca mexe no volume do jogo.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Media;

static class Toque
{
    // hz, inicio, duracao, volume
    static readonly Dictionary<string, double[][]> notas = new Dictionary<string, double[][]> {
        { "mover", new[] { new[] { 587.33, 0, 0.07, 0.1 } } },
        { "digitar", new[] { new[] { 739.99, 0, 0.045, 0.08 } } },
        { "limite", new[] { new[] { 110.0, 0, 0.13, 0.2 }, new[] { 146.83, 0, 0.09, 0.08 } } },
        { "abrir", new[] { new[] { 440.0, 0, 0.16, 0.1 }, new[] { 587.33, 0.055, 0.24, 0.12 } } },
        { "voltar", new[] { new[] { 587.33, 0, 0.12, 0.09 }, new[] { 440.0, 0.055, 0.22, 0.11 } } },
        { "aba", new[] { new[] { 293.66, 0, 0.2, 0.11 }, new[] { 659.25, 0.02, 0.16, 0.07 } } },
        { "escolher", new[] { new[] { 587.33, 0, 0.2, 0.1 }, new[] { 880.0, 0.03, 0.28, 0.09 } } },
        { "trocar", new[] { new[] { 493.88, 0, 0.11, 0.1 } } },
        { "erro", new[] { new[] { 233.08, 0, 0.2, 0.15 }, new[] { 174.61, 0.11, 0.32, 0.17 } } },
        // Madeira quente: duas notas que sobem quando o controle chega e descem quando ele sai.
        { "controle", new[] { new[] { 392.0, 0, 0.5, 0.13 }, new[] { 587.33, 0.12, 0.8, 0.13 },
                              new[] { 196.0, 0, 0.5, 0.06 } } },
        { "controlesai", new[] { new[] { 493.88, 0, 0.4, 0.09 }, new[] { 329.63, 0.13, 0.6, 0.1 } } },
        { "controlefraco", new[] { new[] { 392.0, 0, 0.3, 0.1 }, new[] { 392.0, 0.22, 0.5, 0.1 } } },
        { "sortear", new[] { 440.0, 587.33, 739.99, 587.33, 880 }
                         .Select((f, i) => new[] { f, i * 0.05, i == 4 ? 0.4 : 0.09, 0.09 })
                         .ToArray() },
        { "jogar", new[] { new[] { 73.42, 0, 1.5, 0.24 }, new[] { 146.83, 0, 1.4, 0.12 },
                           new[] { 293.66, 0.05, 1.2, 0.08 }, new[] { 440.0, 0.13, 1.2, 0.08 },
                           new[] { 587.33, 0.21, 1.2, 0.08 }, new[] { 739.99, 0.29, 1.2, 0.07 },
                           new[] { 880.0, 0.37, 1.1, 0.06 } } },
        { "conquista", new[] { new[] { 146.83, 0, 1.2, 0.13 }, new[] { 587.33, 0, 0.9, 0.12 },
                               new[] { 880.0, 0.11, 1.0, 0.12 }, new[] { 1174.66, 0.22, 1.9, 0.14 },
                               new[] { 1479.98, 0.24, 1.6, 0.05 } } },
        { "conquistarara",
          new[] { new[] { 73.42, 0, 2.2, 0.16 }, new[] { 146.83, 0, 2.0, 0.1 }, new[] { 587.33, 0, 0.9, 0.1 },
                  new[] { 739.99, 0.1, 0.9, 0.1 }, new[] { 880.0, 0.2, 1.0, 0.1 },
                  new[] { 1174.66, 0.3, 1.2, 0.11 }, new[] { 1479.98, 0.42, 2.4, 0.12 },
                  new[] { 1760.0, 0.46, 2.2, 0.06 }, new[] { 2349.32, 0.74, 1.8, 0.035 } } },
        { "platina", new[] { new[] { 73.42, 0, 1.1, 0.17 },      new[] { 293.66, 0, 1.0, 0.09 },
                             new[] { 369.99, 0, 1.0, 0.08 },     new[] { 440.0, 0, 1.0, 0.08 },
                             new[] { 587.33, 0, 0.8, 0.09 },     new[] { 739.99, 0.12, 0.8, 0.09 },
                             new[] { 880.0, 0.24, 0.8, 0.09 },   new[] { 98.0, 0.62, 1.1, 0.16 },
                             new[] { 392.0, 0.62, 1.0, 0.09 },   new[] { 493.88, 0.62, 1.0, 0.08 },
                             new[] { 987.77, 0.62, 0.9, 0.1 },   new[] { 1174.66, 0.74, 0.9, 0.09 },
                             new[] { 73.42, 1.24, 3.2, 0.2 },    new[] { 146.83, 1.24, 3.0, 0.12 },
                             new[] { 440.0, 1.24, 2.8, 0.09 },   new[] { 587.33, 1.24, 2.8, 0.1 },
                             new[] { 739.99, 1.24, 2.8, 0.09 },  new[] { 1174.66, 1.24, 2.8, 0.13 },
                             new[] { 1479.98, 1.36, 2.6, 0.08 }, new[] { 1760.0, 1.48, 2.4, 0.07 },
                             new[] { 2349.32, 1.62, 2.4, 0.06 }, new[] { 2959.96, 1.8, 2.0, 0.025 } } },
        { "pronto", new[] { new[] { 587.33, 0, 0.7, 0.1 }, new[] { 739.99, 0.13, 0.7, 0.1 },
                            new[] { 880.0, 0.26, 1.1, 0.11 } } }
    };
    public static readonly string[] NOITES = { "auto", "sim", "nao" };
    static string dir;
    static bool ligado = true;
    static string noite = "auto";
    static readonly Dictionary<string, SoundPlayer> prontos = new Dictionary<string, SoundPlayer>();
    static string Arq
    {
        get {
            return Path.Combine(dir, "sons.txt");
        }
    }
    public static bool Ligado
    {
        get {
            return ligado;
        }
    }
    public static string Modo
    {
        get {
            return noite;
        }
    }
    public static void Ler(string d)
    {
        dir = d;
        ligado = true;
        noite = "auto";
        try
        {
            if (!File.Exists(Arq))
                return;
            var p = File.ReadAllText(Arq).Trim().Split('\t');
            ligado = p[0] != "nao";
            if (p.Length > 1 && NOITES.Contains(p[1]))
                noite = p[1];
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    public static void Escolher(bool l, string n)
    {
        ligado = l;
        noite = n;
        try
        {
            if (dir != null)
                File.WriteAllText(Arq, (l ? "sim" : "nao") + "\t" + n);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    // Sozinho, vale das 22h as 7h.
    public static bool Noite(string modo, DateTime t)
    {
        return modo == "sim" || modo == "auto" && (t.Hour >= 22 || t.Hour < 7);
    }
    public static bool DeNoite
    {
        get {
            return Noite(noite, DateTime.Now);
        }
    }
    public static string Texto
    {
        get {
            return noite == "sim"   ? "Modo noturno: ligado"
                   : noite == "nao" ? "Modo noturno: desligado"
                                    : "Modo noturno: das 22h às 7h";
        }
    }
    // Quanto a musica da abertura toca: 0 = nada.
    public static float Ganho
    {
        get {
            return !ligado ? 0 : DeNoite ? 0.25f : 1;
        }
    }

    // Conquistas: sino com corpo, duas vozes quase iguais para dar largura, e o eco de uma sala. O tamanho
    // final e sempre o mesmo.
    static float[] Sino(double[][] n, bool noite)
    {
        const int HZ = 44100;
        double corta = noite ? 0.75 : 1, cauda = noite ? 0.35 : 0.9,
               fim = n.Max(x => x[1] + x[2] * corta) + cauda;
        int tam = (int)(fim * HZ);
        var v = new double[tam];
        foreach (var x in n)
        {
            int a = (int)(x[1] * HZ), q = Math.Min(tam - a, (int)(x[2] * corta * HZ));
            double w = 2 * Math.PI * x[0] / HZ;
            bool grave = x[0] < 200;
            for (int i = 0; i < q; i++)
            {
                double p = (double)i / q, s = (double)i / HZ,
                       e = Math.Min(1, i / (grave ? 420.0 : 90.0)) * Math.Exp(-4.6 * p) *
                           Math.Min(1, (1 - p) * 8),
                       y;
                if (grave)
                    y = Math.Sin(w * i) + 0.35 * Math.Sin(2 * w * i) * Math.Exp(-5 * p);
                else
                {
                    double m = (noite ? 0.35 : 1.1) * Math.Exp(-s * 7);
                    y = 0.62 * Math.Sin(w * i + m * Math.Sin(3.01 * w * i)) +
                        0.38 * Math.Sin(w * 1.0022 * i + 0.4) +
                        (noite ? 0.02 : 0.1) * Math.Sin(5.42 * w * i) * Math.Exp(-s * 22);
                }
                v[a + i] += x[3] * e * y;
            }
        }
        var eco = new double[tam];
        foreach (var d in new[] { 1557, 1617, 1491, 1422, 1277 })
        {
            var b = new double[d];
            double baixa = 0;
            for (int i = 0, k = 0; i < tam; i++, k = (k + 1) % d)
            {
                double s = b[k];
                baixa = s * 0.62 + baixa * 0.38;
                b[k] = v[i] + baixa * 0.8;
                eco[i] += s;
            }
        }
        foreach (var d in new[] { 556, 441 })
        {
            var b = new double[d];
            for (int i = 0, k = 0; i < tam; i++, k = (k + 1) % d)
            {
                double s = b[k], y = s - 0.5 * eco[i];
                b[k] = eco[i] + 0.5 * y;
                eco[i] = y;
            }
        }
        double molha = noite ? 0.05 : 0.085, pico = 0;
        for (int i = 0; i < tam; i++)
        {
            double some = Math.Min(1, (tam - i) / (0.35 * HZ));
            v[i] = (v[i] + molha * eco[i]) * some * some;
            pico = Math.Max(pico, Math.Abs(v[i]));
        }
        double alvo = noite ? 0.11 : 0.42;
        return v.Select(x => (float)(x / pico * alvo)).ToArray();
    }
    public static float[] Onda(string nome, bool noite)
    {
        if (nome.StartsWith("conquista") || nome == "platina")
            return Sino(notas[nome], noite);
        const int HZ = 44100;
        var n = notas[nome];
        double corta = noite ? 0.7 : 1, fim = n.Max(x => x[1] + x[2] * corta) + 0.01;
        var v = new float[(int)(fim * HZ)];
        foreach (var x in n)
        {
            int a = (int)(x[1] * HZ), q = Math.Min(v.Length - a, (int)(x[2] * corta * HZ));
            double w = 2 * Math.PI * x[0] / HZ, vol = x[3] * (noite ? 0.25 : 1), brilho = noite ? 0.05 : 0.22;
            for (int i = 0; i < q; i++)
            {
                double p = (double)i / q, e = Math.Min(1, i / (noite ? 500.0 : 180.0)) * Math.Exp(-4.2 * p) *
                                              Math.Min(1, (1 - p) * 8);
                v[a + i] += (float)(vol * e *
                                    (Math.Sin(w * i) + brilho * Math.Sin(2 * w * i) * (1 - p) +
                                     brilho * 0.5 * Math.Sin(4 * w * i) * Math.Exp(-14 * p)));
            }
        }
        return v;
    }
    static SoundPlayer Fazer(string nome, bool noite)
    {
        lock (prontos)
        {
            SoundPlayer p;
            var k = nome + noite;
            if (prontos.TryGetValue(k, out p))
                return p;
            var v = Onda(nome, noite);
            var s = new MemoryStream();
            var w = new BinaryWriter(s);
            w.Write("RIFF".ToCharArray());
            w.Write(36 + v.Length * 2);
            w.Write("WAVEfmt ".ToCharArray());
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(44100);
            w.Write(88200);
            w.Write((short)2);
            w.Write((short)16);
            w.Write("data".ToCharArray());
            w.Write(v.Length * 2);
            foreach (var x in v)
                w.Write((short)(Math.Max(-1, Math.Min(1, x)) * 32000));
            s.Position = 0;
            prontos[k] = p = new SoundPlayer(s);
            p.Load();
            return p;
        }
    }
    public static void Aquecer()
    {
        try
        {
            foreach (var n in notas.Keys)
                Fazer(n, DeNoite);
        }
        catch (Exception)
        {
        }
    }
    public static void Calar()
    {
        ligado = false;
    } // testes
    public static void Tocar(string nome)
    {
        if (!ligado)
            return;
        try
        {
            Fazer(nome, DeNoite).Play();
        }
        catch (Exception)
        {
        }
    } // sem saida de som: segue mudo
    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        Func<float[], double> pico = v => v.Max(x => Math.Abs(x));
        yield return ok("sons: todos tocam sem estourar",
                        notas.Keys.All(n =>
                                       {
                                           var v = Onda(n, false);
                                           return pico(v) > 0.03 && pico(v) < 0.7 &&
                                                  Math.Abs(v[v.Length - 1]) < 0.002;
                                       }));
        yield return ok("sons: de noite ficam bem mais baixos",
                        notas.Keys.All(n => pico(Onda(n, true)) < pico(Onda(n, false)) * 0.4));
        var d = new DateTime(2026, 12, 25);
        yield return ok("sons: noturno sozinho das 22h as 7h",
                        Noite("auto", d.AddHours(22)) && Noite("auto", d.AddHours(6.9)) &&
                            !Noite("auto", d.AddHours(7)) && !Noite("auto", d.AddHours(21.9)) &&
                            Noite("sim", d.AddHours(12)) && !Noite("nao", d.AddHours(23)));
        var antes = dir;
        var p = Path.Combine(pasta, "sons_teste");
        Directory.CreateDirectory(p);
        Ler(p);
        bool novo = ligado && noite == "auto";
        Escolher(false, "sim");
        Ler(p);
        yield return ok("sons: guarda a escolha", novo && !ligado && noite == "sim" && Ganho == 0);
        if (antes != null)
            Ler(antes);
        else
        {
            dir = null;
            ligado = true;
            noite = "auto";
        }
    }
}
