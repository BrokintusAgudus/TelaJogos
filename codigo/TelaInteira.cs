using System;
using System.Drawing;
using System.Runtime.InteropServices;

// Só a janela do jogo muda. Bounds inclui a faixa ocupada pela barra de tarefas.
static class TelaInteira
{
    const int Moldura = 0x00C40000, Bordas = 0x00020301;
    [DllImport("user32.dll")]
    static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")]
    static extern IntPtr GetMenu(IntPtr h);
    [DllImport("user32.dll")]
    static extern bool GetClientRect(IntPtr h, out Janelas.RET r);
    [DllImport("user32.dll")]
    static extern bool ClientToScreen(IntPtr h, ref Point p);
    [DllImport("user32.dll")]
    static extern IntPtr SetThreadDpiAwarenessContext(IntPtr contexto);

    public static bool Principal(IntPtr h)
    {
        return h != IntPtr.Zero && Janelas.IsWindow(h) && !Janelas.IsIconic(h) &&
            GetWindow(h, 4) == IntPtr.Zero && GetMenu(h) == IntPtr.Zero &&
            (Janelas.GetWindowLong(h, -16) & 0x40000000) == 0 &&
            (Janelas.GetWindowLong(h, -20) & 0x08000080) == 0 && Janelas.Classe(h) != "#32770";
    }
    public static bool Ocupa(IntPtr h)
    {
        var antes = SetThreadDpiAwarenessContext(new IntPtr(-4));
        try { return Ocupa(h, System.Windows.Forms.Screen.FromHandle(h).Bounds); }
        finally { SetThreadDpiAwarenessContext(antes); }
    }
    static bool Ocupa(IntPtr h, Rectangle tela)
    {
        Janelas.RET r;
        Point p = new Point();
        return !Janelas.IsIconic(h) && (Janelas.GetWindowLong(h, -16) & Moldura) == 0 &&
            GetClientRect(h, out r) && ClientToScreen(h, ref p) &&
            p.X == tela.X && p.Y == tela.Y && r.r == tela.Width && r.b == tela.Height;
    }
    public static bool Ajustar(IntPtr h, Rectangle tela)
    {
        if (tela.Width < 640 || tela.Height < 360 || !Principal(h) || Ocupa(h, tela)) return false;
        int estilo = Janelas.GetWindowLong(h, -16), extra = Janelas.GetWindowLong(h, -20);
        int novo = (estilo & ~Moldura) | unchecked((int)0x80000000);
        // Não ativar nem usar TOPMOST: o menu PS e a arte de abertura ficam acima.
        if (novo != estilo) Janelas.SetWindowLong(h, -16, novo);
        if ((extra & Bordas) != 0) Janelas.SetWindowLong(h, -20, extra & ~Bordas);
        if (Janelas.SetWindowPos(h, IntPtr.Zero, tela.X, tela.Y, tela.Width, tela.Height,
                                 0x4 | 0x10 | 0x20 | 0x4000)) return true;
        Janelas.SetWindowLong(h, -16, estilo);
        Janelas.SetWindowLong(h, -20, extra);
        Janelas.SetWindowPos(h, IntPtr.Zero, 0, 0, 0, 0, 0x37);
        return false;
    }
    public static void Testar()
    {
        // HWND real e invisível do próprio teste. Nunca procurar jogos ou mudar o monitor.
        using (var f = new System.Windows.Forms.Form())
        {
            f.Bounds = new Rectangle(30, 20, 810, 540);
            var h = f.Handle;
            foreach (var r in new[] { new Rectangle(0, 0, 1920, 1080), new Rectangle(-2560, -100, 2560, 1440),
                                      new Rectangle(0, 0, 3840, 2160), new Rectangle(1920, 0, 3440, 1440) })
            {
                if (!Ajustar(h, r) || !Ocupa(h, r) || Ajustar(h, r) || f.Visible)
                    throw new Exception("janela de teste não ocupou " + r);
            }
        }
    }
}
