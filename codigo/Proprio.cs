// Programas que ja entendem o controle sozinhos, como o Xbox. Se o TelaJogos tambem mexesse, cada toque
// valeria duas vezes: aqui ele larga o controle e so o botao PS continua dele.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using IOPath = System.IO.Path;

static class Proprio
{
    static readonly string[] NUNCA = { "discord", "spotify", "explorer", "steamwebhelper",
                                       "steam",   "claude" }; // tem a leitura do controle por outros motivos
    static readonly Regex NUVEM = new Regex(
        @"xbox cloud gaming|xbox\.com/play|geforce now|amazon luna|boosteroid", RegexOptions.IgnoreCase);
    static string Arq(string dir)
    {
        return IOPath.Combine(Mapa.Teste ?? dir, "controle_proprio.txt");
    }
    // O que a pessoa escolheu para este programa. null = nao escolheu.
    public static bool? Escolha(string dir, string exe)
    {
        try
        {
            if (File.Exists(Arq(dir)))
                foreach (var p in File.ReadAllLines(Arq(dir)).Select(x => x.Split('\t')))
                    if (p.Length == 2 && string.Equals(p[0], exe, StringComparison.OrdinalIgnoreCase))
                        return p[1] == "sim";
        }
        catch (IOException)
        {
        }
        return null;
    }
    public static void Guardar(string dir, string exe, bool sim)
    {
        if (string.IsNullOrEmpty(exe))
            return;
        try
        {
            var l = (File.Exists(Arq(dir)) ? File.ReadAllLines(Arq(dir)) : new string[0])
                        .Where(x => !x.StartsWith(exe + "\t", StringComparison.OrdinalIgnoreCase))
                        .ToList();
            l.Add(exe + "\t" + (sim ? "sim" : "nao"));
            File.WriteAllLines(Arq(dir), l.ToArray());
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    // Ja se sabe so de olhar a janela.
    public static bool Conhecido(string classe, string titulo, bool site)
    {
        return classe == "XboxAppDashboardWindow" || site && NUVEM.IsMatch(titulo ?? "");
    }
    public static bool Pode(string exe, bool site)
    {
        return !site && !string.IsNullOrEmpty(exe) && !NUNCA.Contains(exe.ToLowerInvariant());
    }
    public static bool Leitor(IEnumerable<string> partes)
    {
        return partes.Any(x =>
                          {
                              var n = x.ToLowerInvariant();
                              return n == "windows.gaming.input.dll" || n.StartsWith("xinput") ||
                                     n.StartsWith("gameinput");
                          });
    }
    // O programa, ou a pagina que mora dentro dele, carregou a leitura de controle do Windows? So olha a
    // lista de partes; nada e mexido. Fora da linha da tela.
    public static bool Le(uint pid)
    {
        var ver = new List<uint> { pid };
        var foto = Vigia.Foto();
        var pais = Vigia.Pais();
        foreach (var p in foto)
        {
            uint q;
            if (p.Value.Equals("msedgewebview2", StringComparison.OrdinalIgnoreCase) &&
                pais.TryGetValue(p.Key, out q) && q == pid)
                ver.Add(p.Key);
        }
        foreach (var i in ver)
            try
            {
                using (var x = Process.GetProcessById((int)i)) if (Leitor(x.Modules.Cast<ProcessModule>()
                                                                              .Select(m => m.ModuleName)
                                                                              .ToList())) return true;
            }
            catch (Exception)
            {
            }
        return false;
    }
    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        yield return ok("controle do programa: reconhece o Xbox e os jogos na nuvem",
                        Conhecido("XboxAppDashboardWindow", "XBOX", false) &&
                            Conhecido("Chrome_WidgetWin_1", "Play | GeForce NOW", true) &&
                            !Conhecido("Chrome_WidgetWin_1", "YouTube", true) &&
                            !Conhecido("Chrome_WidgetWin_1", "GeForce NOW", false));
        yield return ok("controle do programa: percebe quem le o controle",
                        Leitor(new[] { "a.dll", "XInput1_4.dll" }) &&
                            Leitor(new[] { "Windows.Gaming.Input.dll" }) &&
                            !Leitor(new[] { "user32.dll", "Microsoft.UI.Input.dll" }) &&
                            Pode("Jogo", false) && !Pode("Discord", false) && !Pode("msedge", true));
        bool antes = Escolha(pasta, "Loja") == null;
        Guardar(pasta, "Loja", true);
        bool sim = Escolha(pasta, "loja") == true;
        Guardar(pasta, "Loja", false);
        yield return ok("controle do programa: a escolha da pessoa fica guardada",
                        antes && sim && Escolha(pasta, "Loja") == false && Escolha(pasta, "Outra") == null);
    }
}

partial class Inicio
{
    // Dentro de um programa que usa o controle por conta propria.
    bool proprio;
    int vezProprio;
    DateTime dicaAte;
    bool SabeProprio(IntPtr h)
    {
        return Proprio.Conhecido(Janelas.Classe(h), Janelas.Titulo(h), !outro && !noDiscord);
    }
    void OlharProprio(IntPtr h)
    {
        int vez = ++vezProprio;
        proprio = false;
        if (solta)
            return;
        var exe = Janelas.Dono(h);
        var e = outro ? Proprio.Escolha(dir, exe) : null;
        if (e != null)
        {
            PorProprio(e.Value);
            return;
        }
        if (SabeProprio(h))
        {
            PorProprio(true);
            return;
        }
        if (!Proprio.Pode(exe, !outro) || noDiscord || Mapa.Teste != null)
            return;
        uint pid;
        Janelas.GetWindowThreadProcessId(h, out pid);
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                foreach (var ms in new[] { 500, 1500, 4000, 8000 })
                {
                    Thread.Sleep(ms);
                    if (vez != vezProprio)
                        return;
                    bool le;
                    try
                    {
                        le = Proprio.Le(pid);
                    }
                    catch (Exception)
                    {
                        return;
                    }
                    if (le)
                    {
                        Dispatcher.BeginInvoke((Action)(() =>
                                                        {
                                                            if (vez == vezProprio && dentro)
                                                                PorProprio(true);
                                                        }));
                        return;
                    }
                }
            }); // a pagina de dentro demora a carregar
    }
    void PorProprio(bool v)
    {
        proprio = v;
        if (!v)
        {
            LigarFoco();
            DicasDaBarra();
            return;
        }
        FecharTeclado();
        PararFoco();
        Largou();
        vx = vy = vr = 0;
        if (clicando)
        {
            clicando = false;
            Rato.Botao(false);
        }
        if (direito)
        {
            direito = false;
            Rato.Botao(false, true);
        }
        voltando = false;
        soltar = true;
        dicaAte = DateTime.Now.AddSeconds(5);
        if (Janelas.Classe(daFrente) == "XboxAppDashboardWindow")
        {
            Lugar();
            Janelas.Inteira(daFrente, W0, H0);
            cheia = true;
        }
        Rato.SetCursorPos(W0 - 1, H0 - 1);
        DicasDaBarra();
        if (barra != null && !Coberto)
            barra.Em(XA, 0, LA, AltBarra);
    }
}
