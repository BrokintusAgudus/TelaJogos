// "Caixa-preta": anota o que estava aberto, para saber o que rodava se o PC congelar. Tambem vigia erros de
// disco e de video.
using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

class Caixa
{
    const string F = "yyyy-MM-dd HH:mm:ss";
    readonly string sessao, quedas;
    readonly Action<string> log;
    public Caixa(string dir, Action<string> l)
    {
        sessao = Path.Combine(dir, "sessao.txt");
        quedas = Path.Combine(dir, "quedas.txt");
        log = l;
    }

    [DllImport("kernel32.dll")]
    static extern ulong GetTickCount64();
    public static DateTime Boot()
    {
        return DateTime.Now.AddMilliseconds(-(double)GetTickCount64());
    }

    public void Bater(string oque)
    {
        Gravar("ABERTO|" + DateTime.Now.ToString(F) + "|" +
               oque.Replace("|", "/").Replace("\r", " ").Replace("\n", " "));
    }
    public void Fim()
    {
        Gravar("FIM|" + DateTime.Now.ToString(F) + "|");
    }
    void Gravar(string s)
    {
        try
        {
            using (var f = new FileStream(sessao, FileMode.Create, FileAccess.Write))
            {
                var b = Encoding.UTF8.GetBytes(s);
                f.Write(b, 0, b.Length);
                f.Flush(true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    // Se a ultima anotacao e de antes deste boot e o Windows nao se despediu, o PC caiu ou congelou.
    public string Conferir(DateTime boot)
    {
        try
        {
            if (!File.Exists(sessao))
                return null;
            var p = File.ReadAllText(sessao, Encoding.UTF8).Split('|');
            DateTime h;
            if (p.Length < 3 || p[0] != "ABERTO" || !DateTime.TryParseExact(p[1], F, null, 0, out h) ||
                h >= boot)
                return null;
            var r = h.ToString("dd/MM") + " por volta de " + h.ToString("HH:mm") + " - " + p[2];
            File.AppendAllText(quedas, r + "\r\n", Encoding.UTF8);
            log("QUEDA: " + r);
            return r;
        }
        catch (IOException)
        {
            return null;
        }
    }
    public string Ultima()
    {
        try
        {
            return File.Exists(quedas)
                       ? File.ReadAllLines(quedas, Encoding.UTF8).LastOrDefault(l => l.Length > 0)
                       : null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    // Erros novos do Windows desde a ultima olhada. Roda em segundo plano.
    DateTime desde = DateTime.UtcNow;
    int olhando;
    public void Olhar(Action<int, int> achou)
    {
        if (Interlocked.Exchange(ref olhando, 1) == 1)
            return;
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                try
                {
                    var ate = DateTime.UtcNow;
                    int d, v;
                    Contar(desde, ate, out d, out v);
                    desde = ate;
                    if (d > 0 || v > 0)
                        achou(d, v);
                }
                catch (Exception e)
                {
                    log("AVISO: nao consegui ler os erros do Windows: " + e.Message);
                }
                finally
                {
                    Interlocked.Exchange(ref olhando, 0);
                }
            });
    }
    public static void Contar(DateTime de, DateTime ate, out int disco, out int video)
    {
        disco = video = 0;
        var q = "*[System[(Provider[@Name='disk' or @Name='storahci' or @Name='stornvme' or " +
                "@Name='nvlddmkm'] or (Provider[@Name='Ntfs' or @Name='Microsoft-Windows-Ntfs'] and " +
                "EventID=55)) and (Level=1 or Level=2 or Level=3) and TimeCreated[@SystemTime>'" +
                de.ToString("o") + "' and @SystemTime<='" + ate.ToString("o") + "']]]";
        using (var r = new EventLogReader(
                   new EventLogQuery("System", PathType.LogName, q))) for (var e = r.ReadEvent(); e != null;
                                                                           e = r.ReadEvent()) using (e)
        {
            if (e.ProviderName == "nvlddmkm")
                video++;
            else
                disco++;
        }
    }
}
