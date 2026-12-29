// Percebe o iniciador do jogo (REDlauncher, PlayStation, EA...) antes de o jogo abrir, para a tela ja estar
// certa. So le o registro que a propria Steam escreve: "AppID 123 adding PID" e "Remove 123 from running
// list".
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

class Lancador
{
    readonly string arq;
    long pos = -1;
    string resto = "";
    readonly List<string> rodando = new List<string>();
    readonly HashSet<string> jogou = new HashSet<string>();
    public Lancador(string steam)
    {
        arq = steam == null ? null : Path.Combine(steam, @"logs\gameprocess_log.txt");
    }
    // Numero do jogo que esta no iniciador agora, ou null. abertos = numeros dos jogos que ja estao na tela.
    public string Passo(Func<string, bool> aberto)
    {
        Ler();
        foreach (var x in rodando)
            if (aberto(x))
                jogou.Add(x); // iniciador que continua aberto depois do jogo nao conta mais
        return rodando.LastOrDefault(x => !jogou.Contains(x));
    }
    void Ler()
    {
        try
        {
            if (arq == null || !File.Exists(arq))
                return;
            long tam = new FileInfo(arq).Length;
            if (pos < 0)
            {
                pos = tam;
                return;
            }
            if (tam == pos)
                return;
            if (tam < pos)
            {
                pos = 0;
                resto = "";
            }
            using (var f = new FileStream(arq, FileMode.Open, FileAccess.Read,
                                          FileShare.ReadWrite | FileShare.Delete))
            {
                f.Seek(pos, SeekOrigin.Begin);
                var b = new byte[Math.Min(1 << 20, f.Length - pos)];
                int n = f.Read(b, 0, b.Length);
                pos += n;
                Texto(Encoding.UTF8.GetString(b, 0, n));
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    void Texto(string s)
    {
        var l = (resto + s).Split('\n');
        resto = l[l.Length - 1];
        foreach (var x in l.Take(l.Length - 1))
        {
            var m = Regex.Match(x, @"\] AppID (\d+) adding PID");
            if (m.Success)
            {
                var i = m.Groups[1].Value;
                if (!rodando.Contains(i))
                    rodando.Add(i);
                continue;
            }
            m = Regex.Match(x, @"\] Remove (\d+) from running list");
            if (m.Success)
            {
                rodando.Remove(m.Groups[1].Value);
                jogou.Remove(m.Groups[1].Value);
            }
        }
    }
    public static IEnumerable<string> Testar(string pasta)
    {
        var d = Path.Combine(pasta, "logs");
        Directory.CreateDirectory(d);
        var f = Path.Combine(d, "gameprocess_log.txt");
        File.WriteAllText(f, "[a] AppID 9 adding PID 1 as\r\n");
        bool naTela = false;
        var z = new Lancador(pasta);
        Func<string> p = () => z.Passo(x => naTela && x == "10");
        bool velho = p() == null;
        File.AppendAllText(f, "[a] AppID 10 add");
        bool meio = p() == null;
        File.AppendAllText(f, "ing PID 5 as a tracked process\r\n");
        bool viu = p() == "10" && p() == "10";
        naTela = true;
        bool jogo = p() == null;
        naTela = false;
        bool sobra = p() == null;
        File.AppendAllText(f, "[a] Remove 10 from running list\r\n[a] AppID 10 adding PID 7\r\n");
        bool denovo = p() == "10";
        File.AppendAllText(f, "[a] Remove 10 from running list\r\n");
        bool fim = p() == null;
        yield return (velho && meio && viu && jogo && sobra && denovo && fim ? "PASSOU  " : "FALHOU  ") +
            "iniciador: percebe antes do jogo e nao confunde depois dele";
    }
}
