// Vigia de travada: se a parte que desenha a tela ficar mais de 4 segundos sem responder, anota no registro
// em que passo ela estava, o que o disco fazia e quando voltou. Antes o Windows fechava o app e nao sobrava pista.
using System;
using System.Diagnostics;
using System.Threading;

static class Travada
{
    public const int LIMITE = 4000, COMPASSO = 2000;
    // Qual passo esta correndo agora. So guarda o texto: nao custa nada.
    public static volatile string Onde = "parado";

    // A conta, separada para o teste. 1 = acabou de travar, -1 = voltou.
    public class Conta
    {
        long pediu = -1;
        bool dita;
        public long Presa;
        public bool Livre { get { return pediu < 0; } }
        public void Pedir(long ms) { pediu = ms; }
        public int Passo(bool respondeu, long ms)
        {
            if (pediu < 0)
                return 0;
            Presa = ms - pediu;
            if (respondeu)
            {
                pediu = -1;
                bool volta = dita;
                dita = false;
                return volta ? -1 : 0;
            }
            if (dita || Presa < LIMITE)
                return 0;
            dita = true;
            return 1;
        }
    }
    // mandar: entrega um recado para a parte que desenha a tela.
    public static void Vigiar(string quem, Action<Action> mandar, Action<string> log)
    {
        var fio = new Thread(() =>
        {
            var c = new Conta();
            var rel = Stopwatch.StartNew();
            int ok = 0;
            string onde = "";
            while (true)
            {
                Thread.Sleep(COMPASSO);
                try
                {
                    int r = c.Passo(Interlocked.Exchange(ref ok, 0) == 1, rel.ElapsedMilliseconds);
                    if (r > 0)
                    {
                        onde = Onde;
                        log("TRAVOU " + quem + ": sem resposta ha " + c.Presa / 1000 + " s, no passo: " + onde);
                    }
                    else if (r < 0)
                        log("VOLTOU " + quem + " depois de " + c.Presa / 1000 + " s, no passo: " + onde);
                    if (c.Livre)
                    {
                        c.Pedir(rel.ElapsedMilliseconds);
                        mandar(() => Interlocked.Exchange(ref ok, 1));
                    }
                }
                catch (Exception)
                {
                    return; // o app esta saindo
                }
            }
        }) { IsBackground = true, Name = "vigia de travada" };
        fio.Start();
    }
    public static string[] Testar()
    {
        var c = new Conta();
        c.Pedir(0);
        bool boa = c.Passo(true, 2000) == 0 && c.Livre;
        c.Pedir(2000);
        bool lenta = c.Passo(false, 4000) == 0 && c.Passo(false, 6000) == 1 && c.Passo(false, 8000) == 0 && !c.Livre;
        bool volta = c.Passo(true, 10000) == -1 && c.Livre && c.Presa == 8000;
        return new[] { (boa && lenta && volta ? "PASSOU  " : "FALHOU  ") +
                       "travada: anota uma vez quando para e uma quando volta" };
    }
}
