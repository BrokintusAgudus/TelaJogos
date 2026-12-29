// Botao PS ou Xbox tres vezes seguidas, na area de trabalho: abre o modo console.
// So le o controle, sem escutar teclado nem simular nada, e fica parado com jogo ou console aberto.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

class TresToques
{
    public const int ENTRE = 700; // milissegundos, no maximo, entre um toque e o seguinte
    bool antes = true;
    int n;
    DateTime ultimo; // botao que ja estava apertado nao conta
    public void Zerar()
    {
        antes = true;
        n = 0;
    }
    public bool Passo(bool casa, DateTime t)
    {
        bool novo = casa && !antes;
        antes = casa;
        if (!novo)
            return false;
        double passou = (t - ultimo).TotalMilliseconds;
        n = n > 0 && passou >= 0 && passou <= ENTRE ? n + 1 : 1;
        ultimo = t;
        if (n < 3)
            return false;
        n = 0;
        return true;
    }

    // Um toque dura uns 80 ms ou mais: 60 basta para ver o primeiro, e dali em diante olha mais de perto.
    public static int Pausa(bool ligado, double desdeToque)
    {
        return !ligado ? 500 : desdeToque < 3 ? 30 : 60;
    }
    public static volatile bool Ouvir;
    // Linha propria: toque rapido nao se perde quando a janela esta ocupada.
    public static void Iniciar(Action abrir, Action<string> log)
    {
        var th = new Thread(() =>
                            {
                                var c = new Controle { Espera = 5 };
                                var q = new TresToques();
                                bool erro = false;
                                while (true)
                                {
                                    try
                                    {
                                        if (!Ouvir)
                                        {
                                            q.Zerar();
                                            Thread.Sleep(250);
                                            continue;
                                        }
                                        if (q.Passo(c.BotaoCasa(), DateTime.Now) && Ouvir)
                                            abrir();
                                    }
                                    catch (Exception x)
                                    {
                                        if (!erro)
                                        {
                                            erro = true;
                                            log("ERRO nos toques do botao PS: " + x.Message);
                                        }
                                        Thread.Sleep(2000);
                                    }
                                    Thread.Sleep(Pausa(c.Ligado, (DateTime.Now - q.ultimo).TotalSeconds));
                                }
                            });
        th.IsBackground = true;
        th.Start();
    }

    public static List<string> Testar()
    {
        var o = new List<string>();
        Action<string, bool> ok = (x, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + x);
        var t = new DateTime(2026, 1, 1);
        // Cada numero e o instante, em ms, em que o botao desce; ele fica 80 ms apertado e a leitura e a cada
        // 30 ms.
        Func<int[], int> vezes = d =>
        {
            var q = new TresToques();
            int v = 0;
            for (int m = 0; m < 6000; m += 30)
            {
                bool casa = false;
                foreach (var i in d)
                    if (m >= i && m < i + 80)
                        casa = true;
                if (q.Passo(casa, t.AddMilliseconds(m)))
                    v++;
            }
            return v;
        };
        ok("PS 3 vezes: abre uma vez so",
           vezes(new[] { 300, 600, 900 }) == 1 && vezes(new[] { 300, 480, 660 }) == 1);
        ok("PS 1 ou 2 vezes: nada", vezes(new[] { 300 }) == 0 && vezes(new[] { 300, 600 }) == 0);
        ok("PS 3 vezes devagar: nada",
           vezes(new[] { 300, 1300, 2300 }) == 0 && vezes(new[] { 300, 600, 2600 }) == 0);
        ok("PS 4 ou 5 vezes: abre uma vez so", vezes(new[] { 300, 600, 900, 1200, 1500 }) == 1);
        Func<int, bool> pega = c0 =>
        {
            var q = new TresToques();
            int m = 0;
            bool foi = false;
            var ds = new[] { 5000 + c0, 5300 + c0, 5600 + c0 };
            while (m < 8000)
            {
                bool casa = ds.Any(i => m >= i && m < i + 80);
                if (q.Passo(casa, t.AddMilliseconds(m)))
                    foi = true;
                m += Pausa(true, (t.AddMilliseconds(m) - q.ultimo).TotalSeconds);
            }
            return foi;
        };
        ok("PS 3 vezes: com a leitura calma tambem pega, em qualquer instante",
           Enumerable.Range(0, 60).All(pega) && Pausa(false, 0) == 500);
        var s = new TresToques();
        int k = 0;
        for (int m = 0; m < 5000; m += 30)
            if (s.Passo(true, t.AddMilliseconds(m)))
                k++;
        ok("PS segurado: nada", k == 0);
        s.Zerar();
        s.Passo(true, t);
        s.Passo(false, t.AddMilliseconds(30));
        s.Passo(true, t.AddMilliseconds(200));
        s.Passo(false, t.AddMilliseconds(230));
        ok("PS que ja estava apertado nao conta", !s.Passo(true, t.AddMilliseconds(400)) &&
                                                      !s.Passo(false, t.AddMilliseconds(430)) &&
                                                      s.Passo(true, t.AddMilliseconds(600)));
        return o;
    }
}
