// Cancelar a abertura: a pessoa clicou sem querer. O console volta na hora, e o jogo que ainda aparecer por
// causa daquele clique e fechado. O que ja estava aberto antes do clique nunca e tocado.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

static class Cancelar
{
    public const int ESPERA = 90, PACIENCIA = 8; // segundos: ate quando o jogo ainda pode nascer; quanto
                                                 // tempo ele tem para fechar sozinho
    // Sem alvos, dar tempo para a passagem do iniciador para o jogo.
    public static bool Acabou(bool visto, double semVer, double passou, double espera, bool noConsole)
    {
        return !noConsole || visto && semVer >= 10 || !visto && passou >= espera;
    }
    // Clique duplo no jogo caia em cima do botao Cancelar, que aparece no mesmo lugar.
    public static bool Cedo(double seg)
    {
        return seg < 1.2;
    }
    static bool Dele(KeyValuePair<uint, string> p, Jogo g)
    {
        return g.Procs.Length > 0 ? Cena.EhDoJogo(p.Value, g.Procs)
                                  : Vigia.DeQuem(Vigia.Caminho(p.Key)) == g.Nome;
    }
    public static List<uint> Alvos(Dictionary<uint, string> agora, HashSet<uint> antes, Jogo g)
    {
        return agora.Where(p => !antes.Contains(p.Key) && Dele(p, g)).Select(p => p.Key).ToList();
    }
    public static bool JaEstava(Dictionary<uint, string> foto, Jogo g)
    {
        return g.Procs.Length > 0 ? foto.Any(p => Dele(p, g)) : Vigia.Outros(foto).Contains(g.Nome);
    }

    // Quanto cada jogo costuma levar para abrir, medido neste PC.
    static string Arq(string dir)
    {
        return Path.Combine(dir, "aberturas.txt");
    }
    public static int Costuma(string dir, string jogo)
    {
        try
        {
            int s;
            if (File.Exists(Arq(dir)))
                foreach (var l in File.ReadAllLines(Arq(dir)).Select(x => x.Split('\t')))
                    if (l.Length == 2 && l[0] == jogo && int.TryParse(l[1], out s))
                        return s;
        }
        catch (IOException)
        {
        }
        return 0;
    }
    public static int Media(int antes, int agora)
    {
        return antes <= 0 ? agora : (antes * 2 + agora) / 3;
    }
    public static void Guardar(string dir, string jogo, double seg)
    {
        if (seg < 3 || seg > 300)
            return;
        try
        {
            var l = (File.Exists(Arq(dir)) ? File.ReadAllLines(Arq(dir)) : new string[0])
                        .Where(x => !x.StartsWith(jogo + "\t"))
                        .ToList();
            l.Add(jogo + "\t" + Media(Costuma(dir, jogo), (int)Math.Round(seg)));
            File.WriteAllLines(Arq(dir), l.ToArray());
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}

partial class Janela
{
    // Cada abertura cancelada tem a sua conta. Com a Steam ainda ligando, os pedidos ficam na fila dela e os
    // jogos podem nascer todos juntos, bem depois.
    class Cancelada
    {
        public Jogo G;
        public HashSet<uint> Antes;
        public DateTime Em = DateTime.Now, Visto;
        public readonly Dictionary<uint, DateTime> Desde = new Dictionary<uint, DateTime>();
    }
    readonly List<Cancelada> canceladas = new List<Cancelada>();
    bool jaAberto;
    HashSet<uint> antesDoClique = new HashSet<uint>();
    void AntesDeAbrir(Jogo g)
    {
        canceladas.RemoveAll(c => c.G.Nome == g.Nome);
        var f = Vigia.Foto();
        antesDoClique = new HashSet<uint>(f.Keys);
        jaAberto = Cancelar.JaEstava(f, g);
    }
    void CancelarAbertura(string nome)
    {
        var g = doConsole;
        if (g == null || g.Nome != nome)
            return;
        doConsole = null;
        pressa = modoAte = DateTime.MinValue;
        if (jaAberto)
        {
            motor.Log("Abertura cancelada: " + g.Titulo + " ja estava aberto, ficou como estava");
            return;
        }
        var c = new Cancelada { G = g, Antes = antesDoClique };
        xboxAte = DateTime.MinValue;
        foreach (var pid in Cancelar.Alvos(Vigia.Foto(), c.Antes, g))
            c.Desde[pid] = c.Em;
        canceladas.Add(c);
        motor.Log("Abertura cancelada: " + g.Titulo);
    }
    // Uma vez por segundo. Enquanto fecha, o resto do app nem fica sabendo do jogo.
    void PassoCancelar(Dictionary<uint, string> foto, HashSet<Jogo> ab)
    {
        if (canceladas.Count == 0)
            return;
        var agora = DateTime.Now;
        List<IntPtr> js = null;
        bool noConsole = NoConsole();
        foreach (var c in canceladas.ToList())
        {
            var l = Cancelar.Alvos(foto, c.Antes, c.G);
            bool visto = c.Visto != DateTime.MinValue;
            if (l.Count == 0 && visto)
                ConsoleNaFrente(c.G);
            // Ao sair do console, concluir apenas os fechamentos já iniciados.
            if (!noConsole) l.RemoveAll(pid => !c.Desde.ContainsKey(pid));
            if (l.Count == 0 &&
                Cancelar.Acabou(visto, visto ? (agora - c.Visto).TotalSeconds : 0,
                                (agora - c.Em).TotalSeconds, Cancelar.ESPERA, noConsole))
            {
                canceladas.Remove(c);
                continue;
            }
            if (l.Count == 0)
                continue;
            ab.RemoveWhere(g => g.Nome == c.G.Nome);
            c.Visto = agora;
            if (js == null)
                js = Janelas.Todas();
            foreach (var pid in l)
            {
                DateTime d;
                if (!c.Desde.TryGetValue(pid, out d))
                    c.Desde[pid] = d = agora;
                foreach (var h in js)
                {
                    uint p;
                    GetWindowThreadProcessId(h, out p);
                    if (p == pid && Visivel(h))
                        Janelas.Fechar(h);
                }
                if ((agora - d).TotalSeconds < Cancelar.PACIENCIA)
                    continue;
                try
                {
                    using (var p = Process.GetProcessById((int)pid))
                    {
                        if (p.StartTime > d || !string.Equals(p.ProcessName, foto[pid], StringComparison.OrdinalIgnoreCase))
                            continue;
                        p.Kill();
                    }
                    motor.Log("Jogo cancelado fechado: " + c.G.Titulo);
                }
                catch (ArgumentException)
                {
                }
                catch (InvalidOperationException)
                {
                }
                catch (System.ComponentModel.Win32Exception)
                {
                    motor.Log("AVISO: o Windows nao deixou fechar " + c.G.Titulo);
                    canceladas.Remove(c);
                    break;
                }
            }
            ConsoleNaFrente(c.G);
        }
    }
    void ConsoleNaFrente(Jogo g)
    {
        if (!NoConsole() || doConsole != null ||
            Janelas.Dono(Janelas.GetForegroundWindow())
                .StartsWith("TelaJogos", StringComparison.OrdinalIgnoreCase))
            return;
        IntPtr h;
        try
        {
            console.Refresh();
            h = console.MainWindowHandle;
        }
        catch (InvalidOperationException)
        {
            return;
        }
        if (h == IntPtr.Zero)
            return; // com outro jogo abrindo, a vez e dele
        if (!Mapa.Protegido(g.Titulo, null) && !Mapa.Protegido(g.Nome, null))
        {
            keybd_event(0xE8, 0, 0, UIntPtr.Zero);
            keybd_event(0xE8, 0, 2, UIntPtr.Zero);
        }
        PorNaFrente(h);
    }
}

partial class Inicio
{
    System.Windows.Controls.Grid palcoCancela;
    DateTime cliquei;
    int costuma;
    // O botao fica no meio da tela de abertura, logo abaixo da linha.
    void BotaoCancelar()
    {
        var p = Lado();
        Dica(p, Tecla.Voltar, "Cancelar", true);
        var b = new System.Windows.Controls.Border {
            Background = B(34, 255), CornerRadius = new System.Windows.CornerRadius(30),
            Padding = new System.Windows.Thickness(24, 12, 28, 12),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center, Child = p
        };
        bool desceu = false;
        b.MouseLeftButtonDown += (s, e) =>
        { desceu = true; };
        b.MouseLeave += (s, e) =>
        { desceu = false; };
        b.MouseLeftButtonUp += (s, e) =>
        {
            e.Handled = true;
            if (desceu)
                Usar(Tecla.Voltar);
            desceu = false;
        };
        palcoCancela = new System.Windows.Controls.Grid { Width = 1920 };
        palcoCancela.Children.Add(b);
        Por(palcoCancela, 0, 772);
        lanc.Children.Add(palcoCancela);
    }
    void CancelarJogo()
    {
        if (abrindo == null || Mapa.Teste == null && Cancelar.Cedo((DateTime.Now - cliquei).TotalSeconds))
            return;
        if (!Pedido.Mandar(dir, "cancelar", abrindo.G.Nome))
        {
            recado.Text = "Não consegui cancelar. Tente de novo.";
            VerCancelar(true);
            return;
        }
        if (lancador != IntPtr.Zero)
        {
            var l = lancador;
            LargarLancador();
            if (!Janelas.Dono(l).StartsWith("steam", StringComparison.OrdinalIgnoreCase))
                Janelas.Fechar(l);
            Frente();
        }
        Fechar();
    }
}
