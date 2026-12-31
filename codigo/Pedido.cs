using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Text;
using System.Threading;

// A bandeja mantém a fila viva. Encerrar a sessão descarta comandos pendentes.
// O sinal pode agrupar vários cliques, por isso o leitor retira o lote inteiro.
static class Pedido
{
    const int Capacidade = 65536;
    static readonly string Nome = "TelaJogos_pedidos_v2" +
        (Mapa.Teste == null ? "" : "_teste_" + Process.GetCurrentProcess().Id);
    static readonly Mutex trava = new Mutex(false, Nome + "_trava");
    static MemoryMappedFile fila;
    static EventWaitHandle sinal;

    public static EventWaitHandle Iniciar()
    {
        if (fila == null)
        {
            fila = MemoryMappedFile.CreateOrOpen(Nome, Capacidade);
            Ler();
            sinal = new EventWaitHandle(false, EventResetMode.AutoReset, Nome + "_sinal");
        }
        return sinal;
    }

    static bool Entrar()
    {
        try { return trava.WaitOne(250); }
        catch (AbandonedMutexException) { return true; }
    }

    public static bool Mandar(string dir, params string[] p)
    {
        if (p.Length == 0 || string.IsNullOrEmpty(p[0]) ||
            p.Any(x => x != null && x.IndexOfAny(new[] { '\n', '\t', '\r', '\0' }) >= 0)) return false;
        byte[] dados = Encoding.UTF8.GetBytes(string.Join("\t", p) + "\n");
        if (dados.Length > Capacidade - 4) return false;
        try
        {
            if (Mapa.Teste != null) Iniciar();
            EventWaitHandle aviso;
            if (!EventWaitHandle.TryOpenExisting(Nome + "_sinal", out aviso)) return false;
            using (aviso)
            using (var f = MemoryMappedFile.OpenExisting(Nome))
            using (var v = f.CreateViewAccessor(0, Capacidade))
            {
                if (!Entrar()) return false;
                try
                {
                    int n = v.ReadInt32(0);
                    if (n < 0 || n > Capacidade - 4 - dados.Length) return false;
                    v.WriteArray(4 + n, dados, 0, dados.Length);
                    v.Write(0, n + dados.Length);
                    return aviso.Set();
                }
                finally { trava.ReleaseMutex(); }
            }
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    public static string[][] Ler()
    {
        var vazio = new string[0][];
        if (fila == null) return vazio;
        if (!Entrar())
        {
            if (sinal != null) sinal.Set();
            return vazio;
        }
        byte[] b;
        try
        {
            using (var v = fila.CreateViewAccessor(0, Capacidade))
            {
                int n = v.ReadInt32(0);
                if (n == 0) return vazio;
                v.Write(0, 0);
                if (n < 0 || n > Capacidade - 4) return vazio;
                b = new byte[n];
                v.ReadArray(4, b, 0, n);
            }
        }
        finally { trava.ReleaseMutex(); }
        return Encoding.UTF8.GetString(b).Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Split('\t')).ToArray();
    }

    public static List<string[]> Preparar(string[][] lote)
    {
        var r = new List<string[]>();
        foreach (var p in lote)
        {
            // Se a bandeja nem chamou a loja ainda, cancelar sem iniciar o jogo.
            if (p[0] == "cancelar" && p.Length > 1)
                r.RemoveAll(x => x.Length > 1 && x[0] == "jogar" && x[1] == p[1]);
            if (p[0] == "jogar" && r.Count > 0 && r[r.Count - 1].SequenceEqual(p)) continue;
            if (p[0] == "volume" && r.Count > 0 && r[r.Count - 1][0] == "volume")
                r.RemoveAt(r.Count - 1);
            r.Add(p);
        }
        return r;
    }

    public static void Testar(Action<string, bool> ok)
    {
        if (Mapa.Teste == null) throw new InvalidOperationException();
        Iniciar();
        bool enviou = Mandar("", "jogar", "Ação", "1") && Mandar("", "app", "0") &&
            Mandar("", "cancelar", "Ação") && Mandar("", "jogar", "Outro", "2");
        var l = Ler();
        ok("fila: comandos rápidos chegam na ordem e uma vez", enviou && l.Length == 4 &&
           l[0][1] == "Ação" && l[2][0] == "cancelar" && Ler().Length == 0);
        var r = Preparar(l);
        ok("fila: cancelar antes da loja preserva o próximo jogo", r.Count == 3 &&
           r[0][0] == "app" && r[1][0] == "cancelar" && r[2][1] == "Outro");
        Mandar("", "jogar", "Uma vez");
        Mandar("", "jogar", "Uma vez");
        ok("fila: dois toques seguidos iniciam o mesmo jogo uma só vez", Preparar(Ler()).Count == 1);
        Mandar("", "volume", "10");
        Mandar("", "volume", "22");
        Mandar("", "timer", "", "0");
        ok("fila: rejeita campo inválido e excesso sem perder o lote",
           !Mandar("", "app", "0\nwindows") && !Mandar("", "app", new string('a', Capacidade)));
        r = Preparar(Ler());
        ok("fila: volume final e parâmetro vazio preservados", r.Count == 2 && r[0][1] == "22" &&
           r[1].Length == 3 && r[1][1] == "");
        System.Threading.Tasks.Parallel.For(0, 64, i => { Mandar("", "teste", i.ToString()); });
        l = Ler();
        ok("fila: 64 pedidos concorrentes sem perda ou duplicação", l.Length == 64 &&
           l.Select(x => x[1]).Distinct().Count() == 64);
    }
}
