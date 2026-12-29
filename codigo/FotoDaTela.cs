// Copia da tela ponto por ponto. O caminho comum do .NET (CopyFromScreen) usa o tom (13, 11, 12) como marca e
// o devolve furado: numa cena escura a foto sairia com buracos.
using System;
using System.Drawing;
using System.Runtime.InteropServices;

static class FotoDaTela
{
    [DllImport("user32.dll")]
    static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")]
    static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")]
    static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")]
    static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int w, int h);
    [DllImport("gdi32.dll")]
    static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")]
    static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")]
    static extern uint SetPixel(IntPtr dc, int x, int y, uint c);
    [DllImport("gdi32.dll", SetLastError = true)]
    static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr o, int ox, int oy, uint m);
    public static Bitmap Tirar(int x, int y, int w, int h)
    {
        var t = GetDC(IntPtr.Zero);
        try
        {
            return De(t, x, y, w, h);
        }
        finally
        {
            ReleaseDC(IntPtr.Zero, t);
        }
    }
    static Bitmap De(IntPtr de, int x, int y, int w, int h)
    {
        IntPtr dc = CreateCompatibleDC(de), b = CreateCompatibleBitmap(de, w, h);
        if (dc == IntPtr.Zero || b == IntPtr.Zero)
        {
            if (b != IntPtr.Zero)
                DeleteObject(b);
            if (dc != IntPtr.Zero)
                DeleteDC(dc);
            throw new InvalidOperationException("sem memoria para a foto");
        }
        var velho = SelectObject(dc, b);
        try
        {
            bool foi = BitBlt(dc, 0, 0, w, h, de, x, y, 0x40CC0020);
            SelectObject(dc, velho);
            if (!foi)
                throw new System.ComponentModel.Win32Exception();
            return Image.FromHbitmap(b);
        }
        finally
        {
            DeleteObject(b);
            DeleteDC(dc);
        }
    }
    public static bool Testar()
    {
        var t = GetDC(IntPtr.Zero);
        IntPtr dc = CreateCompatibleDC(t), b = CreateCompatibleBitmap(t, 4, 2), velho = SelectObject(dc, b);
        try
        {
            SetPixel(dc, 0, 0, 0x0C0B0D);
            SetPixel(dc, 1, 0, 0x0000FF);
            using (var f = De(dc, 0, 0, 4, 2))
            {
                var c = f.GetPixel(0, 0);
                var d = f.GetPixel(1, 0);
                return c.A == 255 && c.R == 13 && c.G == 11 && c.B == 12 && d.R == 255 && d.G == 0;
            }
        }
        finally
        {
            SelectObject(dc, velho);
            DeleteObject(b);
            DeleteDC(dc);
            ReleaseDC(IntPtr.Zero, t);
        }
    }
}
