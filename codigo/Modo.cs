// Resolucao da tela durante o jogo. Jogo em 1440p numa TV 4K: a tela fica em 1440p ate o jogo fechar.
// Assim ele ocupa a tela toda sem borda, e o menu abre por cima sem o jogo minimizar.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

static class Modo
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DM
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string nome;
        public ushort v1, v2, tam, extra;
        public uint campos;
        public int x, y;
        public uint o, fo;
        public short c1, c2, c3, c4, c5;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string forma;
        public ushort lp;
        public uint bpp, w, h, fl, hz, i1, i2, i3, i4, i5, i6, i7, i8;
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplaySettingsW(string d, int i, ref DM m);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int ChangeDisplaySettingsW(ref DM m, uint f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "ChangeDisplaySettingsW")]
    static extern int Limpar(IntPtr m, uint f);
    const uint TEMPORARIO = 4; // se o app fechar ou cair, o proprio Windows devolve a resolucao normal
    static int repos;
    static string posto, falhou;
    public static string Posto
    {
        get {
            return posto ?? "";
        }
    }

    // Resolucao em que a tela deve ficar, ou null para a normal. So quando o jogo e menor, tem o mesmo
    // formato e pelo menos 1080 linhas.
    public static int[] Alvo(string res, int w, int h)
    {
        var m = Regex.Match(res ?? "", @"^(\d{3,5})x(\d{3,5})$");
        if (!m.Success)
            return null;
        int a = int.Parse(m.Groups[1].Value), b = int.Parse(m.Groups[2].Value);
        return a < w && b < h && b >= 1080 && (long)a * h == (long)w * b ? new[] { a, b } : null;
    }
    public static void Ajustar(string res, string tela, Action<string> log)
    {
        var d = Tela.De(tela);
        var a = d == null ? null : Alvo(res, d.W, d.H);
        if (a == null)
        {
            Voltar(log);
            return;
        }
        var quer = tela + " " + a[0] + "x" + a[1];
        if (falhou == quer)
            return;
        if (posto == quer)
        {
            var ag = Novo();
            if (!EnumDisplaySettingsW(null, -1, ref ag) || ag.w == a[0] && ag.h == a[1])
            {
                repos = 0;
                return;
            }
            if (++repos > 3)
                return;
            log("Resolucao: o Windows voltou para " + ag.w + "x" + ag.h + "; ponho de novo");
        } // ligar outra tela ou trocar de tela desfaz a resolucao
        var m = Novo();
        uint hz = 0;
        for (int i = 0; EnumDisplaySettingsW(null, i, ref m); i++)
            if (m.w == a[0] && m.h == a[1] && m.hz <= d.Hz && m.hz > hz)
                hz = m.hz;
        m = Novo();
        int r = -99;
        if (hz > 0 && EnumDisplaySettingsW(null, -1, ref m))
        {
            m.w = (uint)a[0];
            m.h = (uint)a[1];
            m.hz = hz;
            m.campos = 0x80000 | 0x100000 | 0x400000;
            r = ChangeDisplaySettingsW(ref m, TEMPORARIO);
        }
        if (r == 0)
        {
            posto = quer;
            falhou = null;
            log("Resolucao: " + Tela.NomeDe(tela) + " em " + a[0] + "x" + a[1] + " " + hz +
                " Hz, igual ao jogo");
        }
        else
        {
            falhou = quer;
            log("AVISO: nao mudei a resolucao para " + a[0] + "x" + a[1] + " (" + r + ")");
        }
    }
    public static void Voltar(Action<string> log)
    {
        falhou = null;
        repos = 0;
        if (posto == null)
            return;
        posto = null;
        int r = Limpar(IntPtr.Zero, 0);
        log("Resolucao: de volta ao normal" + (r == 0 ? "" : " FALHOU (" + r + ")"));
    }
    static DM Novo()
    {
        return new DM { tam = (ushort)Marshal.SizeOf(typeof(DM)) };
    }

    public static IEnumerable<string> Testar()
    {
        Func<string, string> t = r =>
        {
            var a = Alvo(r, 3840, 2160);
            return a == null ? "-" : a[0] + "x" + a[1];
        };
        bool ok = t("2560x1440") == "2560x1440" && t("1920x1080") == "1920x1080" && t("3840x2160") == "-" &&
                  t("1280x720") == "-" && t("2560x1600") == "-" && t("ocupado") == "-" && t(null) == "-" &&
                  Alvo("2560x1440", 1920, 1080) == null && Marshal.SizeOf(typeof(DM)) == 220;
        yield return (Janela.Pequena(1707, 960, 2560, 1440, unchecked((int)0x96000000)) &&
                              !Janela.Pequena(2560, 1440, 2560, 1440, unchecked((int)0x96000000)) &&
                              !Janela.Pequena(1280, 720, 2560, 1440, 0x16CF0000) &&
                              !Janela.Pequena(300, 200, 2560, 1440, unchecked((int)0x96000000))
                          ? "PASSOU  "
                          : "FALHOU  ") +
            "resolucao: janela sem borda menor que a tela cresce; com borda, nao";
        yield return (ok ? "PASSOU  " : "FALHOU  ") +
            "resolucao: a tela acompanha o jogo so quando faz sentido";
    }
}
