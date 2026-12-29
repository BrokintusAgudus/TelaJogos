// O unico lugar que suspende, desliga ou reinicia o PC. Nasce travado: so o app aberto de verdade pode; os
// testes e as fotos nunca.
using System.Diagnostics;
using System.Windows.Forms;

static class Forca
{
    public static bool Pode;
    public static int Barrados;
    public static bool Suspender()
    {
        if (!Pode)
        {
            Barrados++;
            return false;
        }
        Application.SetSuspendState(PowerState.Suspend, false, false);
        return true;
    }
    // a = "/s /t 0" desliga, "/r /t 0" reinicia
    public static bool Desligar(string a)
    {
        if (!Pode)
        {
            Barrados++;
            return false;
        }
        Process.Start(
            new ProcessStartInfo("shutdown.exe", a) { UseShellExecute = false, CreateNoWindow = true });
        return true;
    }
}
