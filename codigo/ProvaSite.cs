// Prova de um site aberto por dentro do app: quanto o navegador demora para responder e quanto processador
// gasta, com e sem a moldura.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media;
using System.Windows.Threading;

partial class Inicio
{
    public static string[] ProvaSite;
    string[] prova0;
    [DllImport("user32.dll")]
    static extern IntPtr SendMessageTimeoutW(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint t,
                                             out IntPtr r);
    static double Gasto(string nome)
    {
        double t = 0;
        foreach (var p in Process.GetProcessesByName(nome))
            using (p)
            try
            {
                t += p.TotalProcessorTime.TotalMilliseconds;
            }
            catch (Exception)
            {
            }
        return t;
    }
    static string Conta(List<double> l)
    {
        lock (l)
        {
            if (l.Count == 0)
                return "nada";
            var o = l.OrderBy(x => x).ToList();
            return string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "tipico {0:0.0} ms, 1% pior {1:0.0}, pior {2:0.0}, acima de 33 ms: {3} de {4}",
                o[o.Count / 2], o[(int)(o.Count * 0.99)], o[o.Count - 1], o.Count(x => x > 33), o.Count);
        }
    }
    void ProvarSite()
    {
        prova0 = ProvaSite;
        Toque.Calar();
        var sai = new List<string>();
        var resp = new List<double>();
        var quad = new List<double>();
        bool fim = false, conta = false;
        medePasso = quad;
        new Thread(() =>
                   {
                       while (!fim)
                       {
                           var h = daFrente;
                           if (conta && h != IntPtr.Zero)
                           {
                               IntPtr r;
                               var w = Stopwatch.StartNew();
                               SendMessageTimeoutW(h, 0, IntPtr.Zero, IntPtr.Zero, 2, 3000, out r);
                               lock (resp) resp.Add(w.Elapsed.TotalMilliseconds);
                           }
                           Thread.Sleep(8);
                       }
                   }) { IsBackground = true }
            .Start();
        var fases =
            new List<KeyValuePair<string, double>> { new KeyValuePair<string, double>("espera", 3),
                                                     new KeyValuePair<string, double>("abre", 9),
                                                     new KeyValuePair<string, double>("andando", 9),
                                                     new KeyValuePair<string, double>("parando", 13),
                                                     new KeyValuePair<string, double>("parado", 9),
                                                     new KeyValuePair<string, double>("sem moldura", 9) };
        int f = 0, passo = 0, leu = 0;
        double c0 = 0, a0 = 0;
        var rl = Stopwatch.StartNew();
        double desde = 0;
        var tm = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        tm.Tick += (s, e) =>
        {
            double seg = rl.Elapsed.TotalSeconds - desde;
            if (fases[f].Key == "andando" && foco != null)
                foco.Mover(new[] {
                    Tecla.Dir, Tecla.Baixo, Tecla.Dir, Tecla.Baixo, Tecla.Esq, Tecla.Cima
                }[passo++ % 6]);
            if (seg < fases[f].Value)
                return;
            if (conta)
            {
                sai.Add(fases[f].Key + "\tnavegador responde: " + Conta(resp) +
                        "\tprocessador do navegador " + ((Gasto(exeApp) - c0) / seg / 10).ToString("0") +
                        "% de 1 nucleo, do app " +
                        ((Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds - a0) / seg / 10)
                            .ToString("0") +
                        "%\tleituras " + (foco == null ? 0 : foco.Vezes - leu) + ", a ultima " +
                        (foco == null ? 0 : foco.Tempo) + " ms, " + (foco == null ? 0 : foco.Quantos) +
                        " itens\tpassos do controle: " + Conta(quad));
            }
            f++;
            desde = rl.Elapsed.TotalSeconds;
            if (f == fases.Count)
            {
                fim = true;
                tm.Stop();
                File.WriteAllLines(prova0[1], sai);
                SairDoApp();
                Close();
                return;
            }
            var n = fases[f].Key;
            if (n == "abre")
            {
                AbrirSite(prova0[0]);
                return;
            }
            if (n == "sem moldura")
                PararFoco();
            lock (resp) resp.Clear();
            lock (quad) quad.Clear();
            conta = true;
            c0 = Gasto(exeApp);
            a0 = Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds;
            leu = foco == null ? 0 : foco.Vezes;
        };
        tm.Start();
    }
}
