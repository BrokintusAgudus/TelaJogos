// Saude do PC e resumo de cada partida. So le informacoes, nao conserta nada.
using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

class Item
{
    public string Nome, Texto;
    public bool Ruim;
    public Item(string n, string t, bool r)
    {
        Nome = n;
        Texto = t;
        Ruim = r;
    }
}

static class Saude
{
    [StructLayout(LayoutKind.Sequential)]
    struct MEM
    {
        public uint tam, uso;
        public ulong total, livre, a, b, c, d, e;
    }
    [DllImport("kernel32.dll")]
    static extern bool GlobalMemoryStatusEx(ref MEM m);

    // Letra -> precisa de conserto. Vale o aviso mais novo do Windows: 55 = corrupcao, 98 = resultado da
    // checagem.
    public static Dictionary<string, bool> Volumes()
    {
        var h = new Dictionary<string, bool>();
        int n = 0;
        var q = new EventLogQuery("System", PathType.LogName,
                                  "*[System[Provider[@Name='Ntfs' or @Name='Microsoft-Windows-Ntfs'] and " +
                                  "(EventID=55 or EventID=98)]]") { ReverseDirection = true };
        using (var r = new EventLogReader(q)) for (var e = r.ReadEvent(); e != null && n++ < 500;
                                                   e = r.ReadEvent()) using (e)
        {
            var m = Regex.Match(e.ToXml(), "Name=.DriveName.>([A-Z]:)");
            if (!m.Success || h.ContainsKey(m.Groups[1].Value))
                continue;
            h[m.Groups[1].Value] =
                e.Id == 55 || (e.Level.HasValue && e.Level.Value >= 1 && e.Level.Value <= 3);
        }
        return h;
    }
    public static List<string> Corrompidos()
    {
        return Volumes()
            .Where(v => v.Value && Directory.Exists(v.Key + "\\"))
            .Select(v => v.Key)
            .OrderBy(x => x)
            .ToList();
    }

    // Discos que estavam com erro na ultima olhada e agora estao bons. Guarda a lista atual para a proxima.
    public static List<string> Consertados(string arq, List<string> ruins)
    {
        var antes =
            File.Exists(arq) ? File.ReadAllLines(arq).Where(x => x.Length > 0).ToList() : new List<string>();
        if (!antes.SequenceEqual(ruins))
            File.WriteAllLines(arq, ruins.ToArray());
        return antes.Where(x => !ruins.Contains(x) && Directory.Exists(x + "\\")).ToList();
    }

    public static List<Item> Ver()
    {
        var l = new List<Item>();
        Dictionary<string, bool> vol = null;
        try
        {
            vol = Volumes();
        }
        catch (Exception)
        {
        }
        foreach (var d in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady))
        {
            string n = d.Name.Substring(0, 2);
            bool mal;
            double pc = 100.0 * d.AvailableFreeSpace / d.TotalSize;
            bool sabe = vol != null && vol.TryGetValue(n, out mal);
            mal = sabe && vol[n];
            l.Add(new Item("Disco " + n,
                           string.Format("{0:0} de {1:0} GB livres{2}", d.AvailableFreeSpace / 1073741824.0,
                                         d.TotalSize / 1073741824.0,
                                         mal       ? " - tem erros, reinicie o PC para consertar"
                                         : pc < 12 ? " - quase cheio"
                                         : !sabe   ? " - sem registro de erro"
                                                   : " - sem corrupção registrada"),
                           mal || pc < 12));
        }
        try
        {
            int a, v;
            Caixa.Contar(DateTime.UtcNow.AddDays(-7), DateTime.UtcNow, out a, out v);
            l.Add(new Item("Erros em 7 dias", a + " de disco, " + v + " de vídeo", a + v > 0));
        }
        catch (Exception)
        {
            l.Add(new Item("Erros em 7 dias", "não consegui ler", false));
        }
        var m = new MEM();
        m.tam = (uint)Marshal.SizeOf(typeof(MEM));
        if (GlobalMemoryStatusEx(ref m))
            l.Add(new Item(
                "Memória RAM",
                string.Format("{0:0.0} de {1:0.0} GB livres", m.livre / 1073741824.0, m.total / 1073741824.0),
                m.uso >= 90));
        l.Add(new Item("Placa de vídeo", Placa.Texto.Replace("Placa: ", "").Replace("   |   ", ", "),
                       Placa.Ruim || Placa.Temp >= 85));
        var t = DateTime.Now - Caixa.Boot();
        l.Add(new Item("Ligado há",
                       (t.Days > 0 ? t.Days + " dia(s) e " : "") + t.Hours + " h " + t.Minutes + " min",
                       t.TotalDays >= 7));
        return l;
    }
}

// Junta as leituras da placa durante um jogo e resume quando ele fecha.
class Partida
{
    public volatile string Vilao;
    readonly string titulo;
    readonly DateTime ini;
    int n, soma, quente, magro, cheio;
    double mem, tot = 1;
    public DateTime Desde
    {
        get {
            return ini;
        }
    }
    public Partida(string t, DateTime i)
    {
        titulo = t;
        ini = i;
    }
    public bool NoLimite
    {
        get {
            return n >= 30 && cheio * 2 >= n;
        }
    } // 5 minutos ou mais, e na metade do tempo a placa estava no maximo
    readonly List<int> usos = new List<int>();
    public bool Folga
    {
        get {
            return n >= 60 && mem > 0 && mem / tot < 0.85 && usos.OrderBy(x => x).ElementAt(n * 9 / 10) < 70;
        }
    } // 10 minutos ou mais, e em 90% do tempo sobrou placa
    public readonly Medida Q = new Medida();
    int Alto
    {
        get {
            return usos.Count == 0 ? 0 : usos.OrderBy(x => x).ElementAt(n * 9 / 10);
        }
    }
    // 1 = sobe os graficos, -1 = baixa, 0 = deixa. Com FPS medido vale o FPS; sem ele, o uso da placa.
    public bool Longa
    {
        get {
            return n >= 48 && Q.Boa.Segundos >= 300;
        }
    } // 8 minutos: abrir, ver o menu e sair nao diz como o jogo roda
    public int Rumo(int meta)
    {
        return Q.Serve && meta > 0
                   ? !Longa ? 0 : Medida.Decidir(Q.Boa.Fps, Q.Boa.Piores, meta, soma / n, Alto, mem / tot)
               : Folga    ? 1
               : NoLimite ? -1
                          : 0;
    }
    public Registro Medido(DateTime f, string nome, string tela)
    {
        return !Q.Serve ? null
                        : new Registro { Quando = f,
                                         Nome = nome,
                                         Titulo = titulo,
                                         Tela = tela,
                                         Min = (int)(f - ini).TotalMinutes,
                                         Fps = (int)Math.Round(Q.Boa.Fps),
                                         Piores = (int)Math.Round(Q.Boa.Piores),
                                         Travadas = Q.PorMinuto,
                                         Uso = n == 0 ? 0 : soma / n };
    }
    public void Ler(int temp, int uso, int memMB, int totMB, int larg)
    {
        n++;
        usos.Add(uso);
        soma += uso;
        if (uso >= 95)
            cheio++;
        quente = Math.Max(quente, temp);
        if (memMB > mem)
            mem = memMB;
        if (totMB > 0)
            tot = totMB;
        if (larg > 0 && uso >= 30 && larg < 8)
            magro++;
    }
    public string Fim(DateTime f, int meta = 0)
    {
        int min = (int)(f - ini).TotalMinutes;
        if (min < 3 || n < 3)
            return null; // abriu e fechou: nao conta
        int uso = soma / n;
        var d = new List<string>();
        if (magro >= 3)
            d.Add("a conexão da placa caiu");
        if (quente >= 85)
            d.Add("a placa esquentou muito");
        if (mem / tot >= 0.95)
            d.Add("memória de vídeo cheia, baixe as texturas");
        if (mem / tot >= 0.85 && !string.IsNullOrEmpty(Vilao))
            d.Add("sobrou pouca memória na placa e " + Vilao);
        if (uso >= 92 && !(Q.Serve && meta > 0 && Q.Boa.Fps >= meta * 0.97))
            d.Add("placa no limite, baixar gráficos aumenta o FPS");
        return string.Format(
            "{0}: {1} min, {6}{2}uso médio {3}%, memória {4:0.0} GB. {5}", titulo, min,
            quente > 0 ? "até " + quente + " °C, " : "", uso, mem / 1024,
            d.Count == 0 ? "Tudo normal." : "Atenção: " + string.Join("; ", d.ToArray()) + ".",
            Q.Serve ? string.Format("{0:0} FPS ({1:0} nos piores momentos), {2:0.#} travadas por minuto, ",
                                    Q.Boa.Fps, Q.Boa.Piores, Q.PorMinuto)
                    : "");
    }
}
