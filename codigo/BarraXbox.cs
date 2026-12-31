using System;
using System.Threading;
using Windows.Foundation;
using Windows.System;
using System.Diagnostics;
using System.IO;
using System.Windows.Automation;
using System.Text.RegularExpressions;

static class BarraXbox
{
    // Só o seletor do Windows e só o aviso deste protocolo. Nunca escolher um aplicativo.
    public static bool Aviso(string texto)
    {
        return texto != null && Regex.IsMatch(texto,
            @"(?:^|[\s'""‘“])ms-gamingoverlay:?(?:$|[\s'""’”])", RegexOptions.IgnoreCase);
    }
    public static bool DoWindows(Process p, IntPtr h)
    {
        if (h == IntPtr.Zero || p.HasExited ||
            !string.Equals(p.MainModule.FileName, Path.Combine(Environment.SystemDirectory, "OpenWith.exe"),
                           StringComparison.OrdinalIgnoreCase)) return false;
        var janela = AutomationElement.FromHandle(h);
        if (janela.Current.ProcessId != p.Id) return false;
        foreach (AutomationElement e in janela.FindAll(TreeScope.Descendants,
                     new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text)))
            if (Aviso(e.Current.Name)) return true;
        return false;
    }
    static long inicio;
    static int verificando;
    public static void Vigiar(bool imersao, bool seletorAberto)
    {
        if (!imersao || Mapa.Teste != null)
        {
            Interlocked.Exchange(ref inicio, 0);
            return;
        }
        Interlocked.CompareExchange(ref inicio, DateTime.UtcNow.Ticks, 0);
        if (!seletorAberto || Interlocked.Exchange(ref verificando, 1) != 0) return;
        long sessao = Interlocked.Read(ref inicio);
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                foreach (var p in Process.GetProcessesByName("OpenWith"))
                using (p)
                {
                    if (p.StartTime.ToUniversalTime().Ticks < sessao) continue;
                    var h = p.MainWindowHandle;
                    if (!DoWindows(p, h) || Associado("ms-gamingoverlay:")) continue;
                    p.Refresh();
                    if (sessao == Interlocked.Read(ref inicio) && !p.HasExited && p.MainWindowHandle == h &&
                        DoWindows(p, h)) Janelas.Fechar(h);
                }
            }
            catch (Exception) { } // O seletor pode desaparecer durante a leitura.
            finally { Interlocked.Exchange(ref verificando, 0); }
        });
    }
    public const string Falta = "Game Bar indisponível. O menu PS e as fotos continuam funcionando.";
    static bool Associado(string protocolo)
    {
        try
        {
            var op = Launcher.QueryUriSupportAsync(new Uri(protocolo), LaunchQuerySupportType.Uri);
            for (int i = 0; i < 40 && op.Status == AsyncStatus.Started; i++) Thread.Sleep(5);
            return op.Status == AsyncStatus.Completed && op.GetResults() == LaunchQuerySupportStatus.Available;
        }
        catch (Exception) { return false; }
    }
    public static bool Disponivel()
    {
        return Mapa.Teste == null && Associado("ms-gamingoverlay:") && Associado("ms-gamebar:");
    }
    public static bool Gravar()
    {
        if (!Disponivel()) return false;
        Rato.Tecla(0x47, 0x5B, 0x12);
        return true;
    }
}
