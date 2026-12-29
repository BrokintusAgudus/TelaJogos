// Uma tela por vez ou todas juntas: quem escolhe e a pessoa, e o app cumpre.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

// A janela do Windows e a bandeja deixam o Windows cuidar da escala. Sem isto, tocar no WPF mudava a escala
// no meio e a letra ficava gigante em tela 4K.
[assembly:System.Windows.Media.DisableDpiAwareness]

static class Quantas
{
    static string Arq(string dir)
    {
        return Path.Combine(Mapa.Teste ?? dir, "quantas_telas.txt");
    }
    // "uma", "duas" ou "" (ainda nao respondeu)
    public static string Ler(string dir)
    {
        try
        {
            var a = Arq(dir);
            var s = File.Exists(a) ? File.ReadAllText(a).Trim() : "";
            return s == "uma" || s == "duas" ? s : "";
        }
        catch (IOException)
        {
            return "";
        }
    }
    public static bool Gravar(string dir, string v)
    {
        try
        {
            File.WriteAllText(Arq(dir), v);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
    public static bool Falta(string dir)
    {
        return !Tela.Uma && Ler(dir) == "" && Troca.Conectadas().Count > 1;
    }
    // O que fazer com as telas de agora: "" = ja esta certo.
    public static string Fazer(string quer, int ligadas, int conectadas)
    {
        return quer == "uma" && ligadas > 1                       ? "apagar"
               : quer == "duas" && ligadas == 1 && conectadas > 1 ? "juntar"
                                                                  : "";
    }
    public static bool Aplicar(string quer, string fica, Action<string> log)
    {
        var f = Fazer(quer, Troca.Ligadas(), Troca.Conectadas().Count);
        if (f == "" || fica == null)
            return false;
        Troca.So = quer == "uma";
        bool ok = f == "apagar" ? Troca.Ir(fica, false) != null : Troca.Juntar(fica);
        log("Telas: " + (f == "apagar" ? "so " + Tela.NomeDe(fica) : "as duas juntas") +
            (ok ? "" : " FALHOU"));
        return ok;
    }
    public static IEnumerable<string> Testar()
    {
        yield return (Fazer("uma", 2, 2) == "apagar" && Fazer("uma", 1, 2) == "" &&
                              Fazer("duas", 1, 2) == "juntar" && Fazer("duas", 1, 1) == "" &&
                              Fazer("duas", 2, 2) == "" && Fazer("", 2, 2) == ""
                          ? "PASSOU  "
                          : "FALHOU  ") +
            "telas: uma por vez apaga a outra; juntas liga as duas; sem resposta nao mexe";
    }
}

class CartaoTela : Cartao
{
    readonly bool duas;
    bool sobre;
    public CartaoTela(bool d)
    {
        duas = d;
        Cursor = Cursors.Hand;
        BackColor = Janela.Linha;
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
    }
    protected override void OnMouseEnter(EventArgs e)
    {
        sobre = true;
        BackColor = Janela.Cinza;
        base.OnMouseEnter(e);
    }
    protected override void OnMouseLeave(EventArgs e)
    {
        sobre = false;
        BackColor = Focused ? Janela.Cinza : Janela.Linha;
        base.OnMouseLeave(e);
    }
    protected override void OnGotFocus(EventArgs e)
    {
        BackColor = Janela.Cinza;
        base.OnGotFocus(e);
    }
    protected override void OnLostFocus(EventArgs e)
    {
        if (!sobre)
            BackColor = Janela.Linha;
        base.OnLostFocus(e);
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            OnClick(EventArgs.Empty);
        base.OnKeyDown(e);
    }
    protected override bool IsInputKey(Keys k)
    {
        return k == Keys.Enter || base.IsInputKey(k);
    }
    static void Monitor(Graphics g, Rectangle r, bool acesa)
    {
        using (var p = Forma.Redondo(r, 7))
        {
            if (acesa)
                using (var b = new SolidBrush(Color.FromArgb(251, 237, 219))) g.FillPath(b, p);
            using (var l = new Pen(acesa ? Color.FromArgb(251, 237, 219) : Color.FromArgb(98, 83, 68), 2))
                g.DrawPath(l, p);
        }
        using (var l = new Pen(acesa ? Color.FromArgb(251, 237, 219) : Color.FromArgb(98, 83, 68),
                               2) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            int m = r.X + r.Width / 2;
            g.DrawLine(l, m, r.Bottom + 1, m, r.Bottom + 9);
            g.DrawLine(l, m - 14, r.Bottom + 10, m + 14, r.Bottom + 10);
        }
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Monitor(g, new Rectangle(Width / 2 - 92, 34, 100, 60), true);
        Monitor(g, new Rectangle(Width / 2 + 24, 50, 72, 44), duas);
        var f = TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;
        TextRenderer.DrawText(g, Idioma.T(duas ? "As duas juntas" : "Uma por vez"),
                              new Font("Segoe UI Semibold", 13), new Rectangle(12, 126, Width - 24, 30),
                              Color.FromArgb(255, 243, 226), f);
        TextRenderer.DrawText(g,
                              Idioma.T(duas ? "As duas ficam ligadas. O jogo abre na que você escolheu."
                                            : "Só a tela em uso fica ligada. A outra apaga sozinha."),
                              new Font("Segoe UI", 9.75f), new Rectangle(20, 160, Width - 40, 60),
                              Janela.Claro, f);
    }
}
class PerguntaTelas : Form
{
    public string Escolha = "";
    public PerguntaTelas()
    {
        Text = "TelaJogos";
        BackColor = Janela.Fundo;
        ForeColor = Color.FromArgb(255, 243, 226);
        Font = new Font("Segoe UI", 10.5f);
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowIcon = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(620, 372);
        Controls.Add(Forma.Texto("Como você quer usar as telas?", new Rectangle(27, 22, 566, 36),
                                 new Font("Segoe UI Semibold", 17), Color.FromArgb(255, 243, 226)));
        Controls.Add(Forma.Texto("Achei mais de uma tela neste PC. Dá para mudar depois em Ajustes.",
                                 new Rectangle(28, 60, 566, 24), Font, Janela.Claro));
        foreach (bool d in new[] { false, true })
        {
            bool x = d;
            var c = new CartaoTela(d) { Bounds = new Rectangle(d ? 316 : 30, 104, 274, 238),
                                        AccessibleName = d ? "As duas juntas" : "Uma por vez" };
            c.Click += (s, e) =>
            {
                Escolha = x ? "duas" : "uma";
                DialogResult = DialogResult.OK;
            };
            Controls.Add(c);
        }
    }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Janela.BarraEscura(Handle);
    }
}

// No modo console, a mesma pergunta com o controle.
partial class Inicio
{
    bool perguntou;
    volatile bool faltaTelas;
    void OlharTelas()
    {
        if (perguntou || !faltaTelas)
            return;
        perguntou = true;
        VerTelas();
    }
    void VerTelas()
    {
        Toque.Tocar("abrir");
        Painel("telas", "Como você quer usar as telas?",
               "Achei mais de uma tela neste PC. Dá para mudar depois em Ajustes.");
        Por("Uma por vez", () => PorTelas("uma"), "Tela",
            "Só a tela em uso fica ligada. A outra apaga sozinha.");
        Por("As duas juntas", () => PorTelas("duas"), "Telas",
            "As duas ficam ligadas. O jogo abre na que você escolheu.");
        PeDoPainel();
    }
    void PorTelas(string v)
    {
        if (!MandarTelas(v))
        {
            SemApp();
            return;
        }
        Fechar();
    }
    bool MandarTelas(string v)
    {
        if (Mapa.Teste == null && !Pedido.Mandar(dir, "telas", v))
            return false;
        Quantas.Gravar(dir, v);
        return true;
    }
}
