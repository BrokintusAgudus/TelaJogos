// Compile com csc TesteCamadas.cs e rode TesteCamadas.exe caminho_do_TelaJogos.exe.
// As janelas ficam em um desktop privado até o fim do processo, sem trocar a tela do usuário.
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Reflection;
class TesteCamadas
{
    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr devmode, int flags, int access, IntPtr sa);
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SetThreadDesktop(IntPtr d);
    [DllImport("user32.dll", SetLastError = true)]
    static extern IntPtr GetWindow(IntPtr h, int cmd);
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int l, uint flags);
    static bool falha;
    static void Teste(string nome, bool ok)
    {
        falha |= !ok;
        Console.WriteLine((ok ? "PASSOU  " : "FALHOU  ") + nome);
    }
    static bool Acima(IntPtr a, IntPtr b)
    {
        for (int i = 0; i < 32 && b != IntPtr.Zero; i++)
        {
            b = GetWindow(b, 3);
            if (a == b)
                return true;
        }
        return false;
    }
    static int Main(string[] args)
    {
        try
        {
            var z = IntPtr.Zero;
            var desktop = CreateDesktop("TesteCamadas" + Guid.NewGuid().ToString("N"), z, z, 0, 0x1ff, z);
            if (desktop == z || !SetThreadDesktop(desktop))
            {
                Console.WriteLine(desktop + " erro " + Marshal.GetLastWin32Error());
                return 2;
            }
            var j = Assembly.LoadFrom(args[0]).GetType("Janelas");
            var ordem = j.GetMethod("OrdenarBarra");
            var tela = j.GetMethod("VideoInteiro");
            using (var app =
                       new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual,
                                  ShowInTaskbar = true }) using (var barra = new Form {
                FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, ShowInTaskbar = true
            })
            {
                var r = Screen.PrimaryScreen.Bounds;
                var normal = new Rectangle(r.Left, r.Top + 64, r.Width, r.Height - 64);
                app.Bounds = normal;
                barra.Bounds = new Rectangle(r.Left, r.Top, r.Width, 64);
                barra.Show();
                app.Show();
                IntPtr a = app.Handle, b = barra.Handle;
                Func<bool> cheia = () => (bool)tela.Invoke(null, new object[] { a });
                Action<IntPtr> subir = h => SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x13);
                Action<IntPtr> ordenar = h => ordem.Invoke(null, new object[] { a, b, h });
                Teste("janela com faixa reservada", !cheia());
                subir(b);
                subir(a);
                SetWindowPos(b, a, 0, 0, 0, 0, 0x13);
                Teste("reproduz janela acima da faixa", Acima(a, b));
                ordenar(z);
                Teste("sem foco nao disputa a frente", Acima(a, b));
                ordenar(a);
                Teste("recupera a faixa sem mover o app", Acima(b, a) && app.Bounds == normal);
                barra.Hide();
                app.Bounds = r;
                Teste("detecta tela cheia nativa", cheia());
                j.GetMethod("Encaixar").Invoke(null, new object[] { a, r.Width, r.Height, 64, 0, 0 });
                Teste("mantem video em tela cheia", app.Bounds == r);
                bool ok = true;
                for (int i = 0; i < 30; i++)
                {
                    app.Bounds = normal;
                    barra.Show();
                    subir(a);
                    SetWindowPos(b, a, 0, 0, 0, 0, 0x13);
                    ok &= Acima(a, b);
                    ordenar(a);
                    ok &= !cheia() && Acima(b, a) && app.Bounds == normal;
                    barra.Hide();
                    app.Bounds = r;
                    ok &= cheia();
                }
                Teste("30 ciclos de tela cheia e retorno", ok);
            }
            return falha ? 1 : 0;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return 1;
        }
    }
}
