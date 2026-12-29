// O mapa de botoes na janela do Windows: nos aplicativos e em cada jogo que nao aceita controle.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

class JanelaBotoes : Form
{
    static readonly string[] nomes = { "X / A",       "Bolinha / B", "Quadrado / X",  "Triângulo / Y",
                                       "L1 / LB",     "R1 / RB",     "L2 / LT",       "R2 / RT",
                                       "L3",          "R3",          "Create / View", "Options / Menu",
                                       "Seta \u2191", "Seta \u2193", "Seta \u2190",   "Seta \u2192" };
    readonly string dir;
    readonly List<Jogo> jogos;
    readonly Botoes bots;
    Mapa mapa;
    readonly ComboBox onde, modo;
    readonly Label nota;
    readonly ComboBox[] cx = new ComboBox[16];
    readonly Label[] lb = new Label[16];
    bool enchendo;
    static ComboBox Caixa(int x, int y, int w)
    {
        var c = Crua(x, y, w);
        c.DrawMode = DrawMode.OwnerDrawFixed;
        c.ItemHeight = 22;
        c.DrawItem += (s, e) =>
        {
            bool na = (e.State & DrawItemState.Selected) != 0 && (e.State & DrawItemState.ComboBoxEdit) == 0;
            using (var b = new SolidBrush(na ? Color.FromArgb(255, 243, 226) : Color.FromArgb(57, 41, 36)))
                e.Graphics.FillRectangle(b, e.Bounds);
            if (e.Index >= 0)
                TextRenderer.DrawText(
                    e.Graphics, c.Items[e.Index].ToString(), c.Font,
                    new Rectangle(e.Bounds.X + 4, e.Bounds.Y, e.Bounds.Width - 4, e.Bounds.Height),
                    na ? Color.FromArgb(31, 21, 18) : Color.FromArgb(255, 243, 226),
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        };
        return c;
    }
    static ComboBox Crua(int x, int y, int w)
    {
        return new ComboBox { Bounds = new Rectangle(x, y, w, 28),
                              DropDownStyle = ComboBoxStyle.DropDownList,
                              FlatStyle = FlatStyle.Flat,
                              BackColor = Color.FromArgb(57, 41, 36),
                              ForeColor = Color.FromArgb(255, 243, 226),
                              Font = new Font("Segoe UI", 9.75f),
                              MaxDropDownItems = 14 };
    }
    public JanelaBotoes(string d, IEnumerable<Jogo> l)
    {
        dir = d;
        bots = Botoes.Ler(d);
        jogos = l.Where(g => g.Nome != "LeagueOfLegends" && !Mapa.Protegido(g.Titulo, null) &&
                             !Mapa.Protegido(g.Nome, null) &&
                             !Mapa.Protegido("", File.Exists(g.Abrir ?? "") ? Path.GetDirectoryName(g.Abrir)
                                                                            : null))
                    .OrderBy(g => g.Titulo)
                    .ToList();
        Text = Idioma.T("Botões do controle");
        BackColor = Color.FromArgb(31, 21, 18);
        ForeColor = Color.FromArgb(255, 243, 226);
        Font = new Font("Segoe UI", 9.75f);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(700, 520);
        onde = Caixa(24, 24, 316);
        onde.AccessibleName = Idioma.T("Onde os botões valem");
        onde.Items.Add(Idioma.T("Nos aplicativos"));
        foreach (var g in jogos)
            onde.Items.Add(g.Titulo);
        modo = Caixa(360, 24, 316);
        modo.AccessibleName = Idioma.T("Como o controle funciona");
        Controls.Add(onde);
        Controls.Add(modo);
        nota = Forma.Texto("", new Rectangle(22, 60, 654, 40), Font, Color.FromArgb(190, 176, 158));
        Controls.Add(nota);
        for (int i = 0; i < 16; i++)
        {
            int k = i, x = 24 + i / 8 * 336, y = 112 + i % 8 * 42;
            lb[i] = Forma.Texto(nomes[i], new Rectangle(x - 2, y + 3, 130, 24), Font,
                                Color.FromArgb(255, 243, 226));
            cx[i] = Caixa(x + 134, y, 182);
            cx[i].AccessibleName = Idioma.T(nomes[i]);
            cx[i].SelectedIndexChanged += (s, e) => Trocou(k);
            Controls.Add(lb[i]);
            Controls.Add(cx[i]);
        }
        var z = new Button { Text = Idioma.T("Voltar ao padrão"), Bounds = new Rectangle(24, 464, 200, 36),
                             FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(57, 41, 36),
                             ForeColor = Color.FromArgb(255, 243, 226) };
        z.FlatAppearance.BorderSize = 0;
        z.Click += (s, e) =>
        {
            if (mapa == null)
            {
                bots.Zerar();
                bots.Guardar(dir);
            }
            else
            {
                mapa.Bot = Mapa.Padrao(mapa.Modo);
                Mapa.Guardar(dir, Jogo.Nome, mapa);
            }
            Encher();
        };
        Controls.Add(z);
        var ok = new Button { Text = Idioma.T("Pronto"),
                              Bounds = new Rectangle(516, 464, 160, 36),
                              FlatStyle = FlatStyle.Flat,
                              BackColor = Color.FromArgb(255, 243, 226),
                              ForeColor = Color.FromArgb(31, 21, 18),
                              DialogResult = DialogResult.OK };
        ok.FlatAppearance.BorderSize = 0;
        Controls.Add(ok);
        AcceptButton = CancelButton = ok;
        onde.SelectedIndexChanged += (s, e) => Encher();
        modo.SelectedIndexChanged += (s, e) => TrocouModo();
        onde.SelectedIndex = 0;
    }
    Jogo Jogo
    {
        get {
            return jogos[onde.SelectedIndex - 1];
        }
    }
    void Encher()
    {
        enchendo = true;
        bool app = onde.SelectedIndex == 0;
        mapa = null;
        if (!app && !Mapa.Todos(dir).TryGetValue(Jogo.Nome, out mapa))
            mapa = new Mapa();
        modo.Items.Clear();
        modo.Items.AddRange((app ? new[] { "Setas: pulam de botão em botão", "Setas: como as do teclado" }
                                 : new[] { "Deixar como está", "Jogo de ação", "Jogo de mouse" })
                                .Select(x => (object)Idioma.T(x))
                                .ToArray());
        modo.SelectedIndex = app ? bots.Pula ? 0 : 1 : mapa.Modo == "acao" ? 1 : mapa.Modo == "mouse" ? 2 : 0;
        nota.Text = Idioma.T(
            app ? "Anterior e Próximo mudam o zoom no navegador, o canal no Discord e a música no Spotify."
            : mapa.Ligado ? "Cada botão vira uma tecla. Vale só com este jogo na frente."
                          : "O jogo cuida do controle. Escolha um modo acima para trocar os botões.");
        for (int i = 0; i < 16; i++)
        {
            bool tem = app ? i < Botoes.N && i != Botoes.SAIR : mapa.Ligado;
            cx[i].Visible = lb[i].Visible = tem;
            if (!tem)
                continue;
            var ops = app ? Botoes.ACOES : Mapa.TECLAS;
            cx[i].Items.Clear();
            cx[i].Items.AddRange(ops.Select(x => (object)Idioma.T(x)).ToArray());
            cx[i].SelectedIndex = Array.IndexOf(ops, app ? bots.Faz[i] : mapa.Bot[i]);
        }
        enchendo = false;
    }
    void Trocou(int k)
    {
        if (enchendo)
            return;
        int q = cx[k].SelectedIndex;
        if (mapa == null)
        {
            bots.Faz[k] = Botoes.ACOES[q];
            if (!bots.Faz.Contains("Clicar"))
            {
                bots.Faz[0] = "Clicar";
                bots.Guardar(dir);
                Encher();
                return;
            }
            bots.Guardar(dir);
        }
        else
        {
            mapa.Bot[k] = Mapa.TECLAS[q];
            Mapa.Guardar(dir, Jogo.Nome, mapa);
        }
    }
    void TrocouModo()
    {
        if (enchendo)
            return;
        if (mapa == null)
        {
            bots.Pula = modo.SelectedIndex == 0;
            bots.Guardar(dir);
            return;
        }
        mapa.Modo = new[] { "nao", "acao", "mouse" }[modo.SelectedIndex];
        if (mapa.Ligado)
            mapa.Bot = Mapa.Padrao(mapa.Modo);
        Mapa.Guardar(dir, Jogo.Nome, mapa);
        Encher();
    }
}
