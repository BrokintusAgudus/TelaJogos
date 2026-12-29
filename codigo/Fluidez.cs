// Mede se a tela do modo console anda lisa: abre, passa pelos jogos e pelas paginas e conta o tempo de cada
// quadro.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using IOPath = System.IO.Path;

partial class Inicio
{
    // fraco: desenha sem a placa de video e com 2 nucleos, para imitar um PC simples.
    public static void Fluidez(string dir, Motor m, string pasta, bool fraco, bool soTrofeus = false)
    {
        Mapa.Teste = pasta;
        SetProcessDpiAwarenessContext(new IntPtr(-2));
        if (fraco)
        {
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
            using (var p = Process.GetCurrentProcess()) p.ProcessorAffinity = new IntPtr(3);
        }
        var app = new Application();
        var j = new Inicio(dir, Ficha.Todas(m, dir), true);
        if (Em4K)
            j.ShowActivated = false;
        j.preparo = new Dictionary<string, KeyValuePair<string, bool>> {
            { Preparo.FIM, new KeyValuePair<string, bool>("PC pronto", true) }
        };
        Toque.Ler(pasta);
        Toque.Escolher(false, "nao");
        j.fundoSom.Parar();
        var saida = new List<string> { "placa " + (RenderCapability.Tier >> 16) + (fraco ? ", fraco" : "") +
                                       (Em4K ? ", 4K" : "") };
        var dts = new List<double>();
        var ult = TimeSpan.Zero;
        string fase = "abertura";
        int passo = 0;
        var rel = Stopwatch.StartNew();
        var cpu0 = Process.GetCurrentProcess().TotalProcessorTime;
        Action fecha = () =>
        {
            var l = dts.OrderBy(x => x).ToList();
            if (l.Count > 5)
                saida.Add(fase + ": " + (1000 * l.Count / l.Sum()).ToString("0") + " por segundo, meio " +
                          l[l.Count / 2].ToString("0") + " ms, 5% piores " +
                          l[l.Count * 95 / 100].ToString("0") + " ms, pior " + l.Last().ToString("0") +
                          " ms, acima de 34 ms: " + l.Count(x => x > 34) + ", processador " +
                          (100 * (Process.GetCurrentProcess().TotalProcessorTime - cpu0).TotalSeconds /
                           rel.Elapsed.TotalSeconds)
                              .ToString("0") +
                          "% de um nucleo, memoria " +
                          Process.GetCurrentProcess().PrivateMemorySize64 / 1048576 + " MB (app " +
                          GC.GetTotalMemory(false) / 1048576 + ", imagens " + j.PesoDasImagens() + ")");
            dts.Clear();
            rel.Restart();
            cpu0 = Process.GetCurrentProcess().TotalProcessorTime;
        };
        CompositionTarget.Rendering += (s, e) =>
        {
            var t = ((RenderingEventArgs)e).RenderingTime;
            if (t == ult)
                return;
            if (ult != TimeSpan.Zero)
                dts.Add((t - ult).TotalMilliseconds);
            ult = t;
        };
        var roda =
            new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(150) };
        DateTime espera = DateTime.MinValue;
        roda.Tick += (s, e) =>
        {
            if (j.abertura != null)
                return;
            if (DateTime.Now < espera)
                return;
            passo++;
            if (soTrofeus && passo == 1)
                passo = 74;
            if (passo == 1)
            {
                fecha();
                fase = "parado";
                espera = DateTime.Now.AddSeconds(3);
                return;
            }
            if (passo == 2)
            {
                fecha();
                fase = "fila depressa";
            }
            if (passo < 42)
            {
                j.Receber(passo % 24 < 12 ? Tecla.Dir : Tecla.Esq);
                return;
            }
            if (passo == 42)
            {
                fecha();
                fase = "fila devagar";
            }
            if (passo < 54)
            {
                j.Receber(passo % 12 < 6 ? Tecla.Dir : Tecla.Esq);
                espera = DateTime.Now.AddMilliseconds(800);
                return;
            }
            if (passo == 54)
            {
                fecha();
                fase = "abas";
            }
            if (passo < 64)
            {
                var ta = Stopwatch.StartNew();
                j.Receber(passo < 59 ? Tecla.R1 : Tecla.L1);
                double t1 = ta.Elapsed.TotalMilliseconds;
                j.UpdateLayout();
                saida.Add("  aba " + (j.modo == "" ? "jogos" : j.modo) + ": montar " + t1.ToString("0") +
                          " ms, arrumar " + (ta.Elapsed.TotalMilliseconds - t1).ToString("0") + " ms");
                espera = DateTime.Now.AddMilliseconds(900);
                return;
            }
            if (passo == 64)
            {
                fecha();
                fase = "painel";
            }
            if (passo < 74)
            {
                j.Receber(passo % 2 == 0 ? Tecla.Opcoes : Tecla.Voltar);
                espera = DateTime.Now.AddMilliseconds(700);
                return;
            }
            if (passo == 74)
            {
                fecha();
                fase = "ate os trofeus";
            }
            if (passo < 78)
            {
                j.Receber(Tecla.R1);
                espera = DateTime.Now.AddMilliseconds(900);
                return;
            }
            if (passo == 78)
            {
                fecha();
                fase = "torres depressa";
            }
            if (passo < 108)
            {
                j.Receber(passo % 14 < 7 ? Tecla.Dir : Tecla.Esq);
                return;
            }
            if (passo == 108)
            {
                fecha();
                fase = "torres devagar";
            }
            if (passo < 116)
            {
                j.Receber(passo % 8 < 4 ? Tecla.Dir : Tecla.Esq);
                espera = DateTime.Now.AddMilliseconds(1100);
                return;
            }
            if (passo == 116)
            {
                fecha();
                fase = "um jogo";
                j.tSel = 0;
                j.Receber(Tecla.Ok);
                espera = DateTime.Now.AddMilliseconds(1300);
                return;
            }
            if (passo < 126)
            {
                j.Receber(Tecla.Baixo);
                espera = DateTime.Now.AddMilliseconds(300);
                return;
            }
            if (passo == 126)
            {
                fecha();
                fase = "com jogo na frente";
                j.EnxugarArtes();
                j.Hide();
                Memoria.Agora(true);
                espera = DateTime.Now.AddSeconds(3);
                return;
            }
            using (var eu = Process.GetCurrentProcess())
                saida.Add("com jogo na frente: memoria em uso " + eu.WorkingSet64 / 1048576 +
                          " MB, reservada " + eu.PrivateMemorySize64 / 1048576 + " MB");
            saida.Add("nivel leve " + Efeitos.Leve);
            {
                Janelas.RET q;
                Janelas.GetWindowRect(new WindowInteropHelper(j).Handle, out q);
                saida.Add("desenhou em " + (q.r - q.l) + " x " + (q.b - q.t) + ", memoria " +
                          Process.GetCurrentProcess().PrivateMemorySize64 / 1048576 + " MB");
            }
            File.WriteAllLines(IOPath.Combine(pasta, "fluidez.txt"), saida);
            roda.Stop();
            app.Shutdown();
        };
        roda.Start();
        var fim = new DispatcherTimer { Interval = TimeSpan.FromSeconds(120) };
        fim.Tick += (s, e) =>
        {
            fecha();
            saida.Add("parou no passo " + passo);
            File.WriteAllLines(IOPath.Combine(pasta, "fluidez.txt"), saida);
            app.Shutdown();
        };
        fim.Start();
        app.Run(j);
    }
}
