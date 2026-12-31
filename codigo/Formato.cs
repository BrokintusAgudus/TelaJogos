// Formatos da sobreposicao: a pessoa escolhe onde ela fica. As pecas sao as mesmas (nome do jogo, botoes,
// musica, numeros e dicas); muda so o lugar de cada uma.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

partial class Inicio
{
    partial class MenuJogo
    {
        // guardado, nome na tela, explicacao
        static readonly string[][] FORMATOS = {
            new[] { "esquerda", "Gaveta à esquerda", "Botões, música e números na lateral" },
            new[] { "direita", "Gaveta à direita", "A mesma gaveta, do outro lado" },
            new[] { "barra", "Barra embaixo", "Deixa o alto da tela livre" },
            new[] { "painel", "Painel no centro", "Tudo junto no meio da tela" }
        };
        string Fmt
        {
            get {
                return FORMATOS.Any(x => x[0] == bm.Formato) ? bm.Formato : "esquerda";
            }
        }
        bool Gav
        {
            get {
                return Fmt == "esquerda" || Fmt == "direita";
            }
        }
        const double FAIXA = 98, LP0 = 558; // alto da barra e do painel, com o nome do jogo
        double corpoW = LC, corpoH = 1080, tocaX, tocaY;
        bool comToca, listaEsq;
        Rectangle veuArte;
        Canvas rolo;
        TranslateTransform roloY;
        double rolaAlt;
        FrameworkElement horaCaixa;
        // Largura da tela quando a altura vale 1080: 1920 na TV comum, menos em tela mais quadrada, mais em
        // ultralarga.
        double Tela0()
        {
            if (teste) return 1920;
            return areaMenu.Height > 0 ? 1080.0 * areaMenu.Width / areaMenu.Height
                                      : 1080.0 * GetSystemMetrics(0) / Math.Max(1, GetSystemMetrics(1));
        }
        Rect Corpo(double w)
        {
            return Fmt == "esquerda"  ? new Rect(0, 0, corpoW, corpoH)
                   : Fmt == "direita" ? new Rect(w - corpoW, 0, corpoW, corpoH)
                   : Fmt == "barra"   ? new Rect(0, 1080 - corpoH, corpoW, corpoH)
                                      : new Rect((w - corpoW) / 2, (1080 - corpoH) / 2, corpoW, corpoH);
        }
        // A lista encosta sempre no corpo: ao lado da gaveta, em cima da barra ou na metade livre do painel.
        Rect Lista(double w)
        {
            var c = Corpo(w);
            double a = Meio.Height;
            if (Fmt == "esquerda")
                return new Rect(c.Right, 0, LM, a);
            if (Fmt == "direita")
                return new Rect(c.X - LM, 0, LM, a);
            if (Fmt == "painel")
                return new Rect(listaEsq ? c.X : c.Right - LP0, c.Y, LP0, corpoH);
            var z = itens[Math.Min(sel, itens.Count - 1)];
            return new Rect(Math.Max(48, Math.Min(w - 48 - LM, z.X + z.W / 2 - LM / 2)), c.Y - a, LM, a);
        }
        double AlturaLista()
        {
            return Gav ? 1080 : Fmt == "barra" ? 1080 - corpoH - 24 : corpoH * LM / LP0;
        }
        void Em(Faixa f, Rect r, double k)
        {
            f.Em(areaMenu.X + (int)(r.X * k), areaMenu.Y + (int)(r.Y * k), (int)(r.Width * k), (int)(r.Height * k));
        }

        void Risco(double x, double y, double w, double h)
        {
            var f = new Rectangle { Width = w, Height = h, Fill = Branco(0.09) };
            Por(f, x, y);
            Baixo.Children.Add(f);
        }
        static void Solta(FrameworkElement e)
        {
            var p = e.Parent as Panel;
            if (p != null)
                p.Children.Remove(e);
        }
        void Chao()
        {
            Baixo.Width = corpoW;
            Baixo.Height = corpoH;
            doca = new Border { Width = corpoW, Height = corpoH, Background = Chapa() };
            Cantos();
            doca.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                if (sub != null && !ctl.EmUso())
                    Recolher();
            };
            Baixo.Children.Add(doca);
            Solta(Topo);
            Baixo.Children.Add(Topo);
        }
        // No painel, a lista tapa uma metade: as dicas ficam na outra.
        Viewbox peCaixa;
        double peX, peL;
        void LugarPe()
        {
            if (peCaixa == null)
                return;
            bool m = Fmt == "painel" && sub != null;
            Canvas.SetLeft(peCaixa, m && listaEsq ? LP0 + 24 : peX);
            peCaixa.MaxWidth = m ? corpoW - LP0 - 40 : peL;
        }
        void PorPe(double x, double y, double larg)
        {
            if (pe.Parent != null)
                ((Viewbox)pe.Parent).Child = null;
            var gp = new Viewbox { Child = pe, MaxWidth = larg, Height = 36,
                                   StretchDirection = StretchDirection.DownOnly,
                                   HorizontalAlignment = HorizontalAlignment.Left };
            peCaixa = gp;
            peX = x - 3;
            peL = larg;
            Por(gp, peX, y);
            Baixo.Children.Add(gp);
        }
        void PorNums(double x, double y, double larg, bool dois)
        {
            Solta(nums);
            nums.Width = larg;
            nums.Height = dois ? 200 : 48;
            ArrumarNums();
            Por(nums, x, y);
            Baixo.Children.Add(nums);
        }
        // Numero que nao existe neste PC (bateria, por exemplo) nao deixa buraco. No painel ficam dois por
        // linha.
        void ArrumarNums()
        {
            bool dois = Fmt == "painel" && comToca;
            var v = nums.Children.Cast<FrameworkElement>()
                        .Where(x => x.Visibility == Visibility.Visible)
                        .ToList();
            int col = dois ? 2 : Math.Max(1, v.Count), lins = dois ? 2 : 1;
            if (nums.ColumnDefinitions.Count != col)
            {
                nums.ColumnDefinitions.Clear();
                for (int i = 0; i < col; i++)
                    nums.ColumnDefinitions.Add(new ColumnDefinition());
            }
            if (nums.RowDefinitions.Count != lins)
            {
                nums.RowDefinitions.Clear();
                for (int i = 0; i < lins; i++)
                    nums.RowDefinitions.Add(new RowDefinition());
            }
            for (int i = 0; i < v.Count; i++)
            {
                Grid.SetColumn(v[i], i % col);
                Grid.SetRow(v[i], i / col);
            }
            foreach (FrameworkElement c in nums.Children)
                c.LayoutTransform = dois ? new ScaleTransform(1.35, 1.35) : Transform.Identity;
        }

        void MontarFormato()
        {
            comToca = TemToca;
            if (Gav)
            {
                corpoW = LC;
                corpoH = 1080;
                tocaX = 0;
                Por(Topo, 0, 0);
                Por(horaCaixa, LC - MB - 220, 31);
                return;
            }
            if (Fmt == "barra")
                MontarDeitada();
            else
                MontarPainel();
            coluna = itens[0].X + itens[0].W / 2;
        }
        // Barra embaixo: duas fileiras de botoes, com o desenho em cima do nome, e a musica no fim da mesma
        // peca.
        void MontarDeitada()
        {
            const double M = 48, V = 8;
            double y = FAIXA + (comToca ? 20 : 16), h = comToca ? 112 : 92;
            corpoW = Tela0();
            corpoH = y + 2 * h + V + 16 + PE;
            tocaX = corpoW - LTC - 20;
            tocaY = FAIXA;
            Chao();
            Por(Topo, M - MB, -5);
            Por(horaCaixa, corpoW - M - 220 - (M - MB), 31);
            PorNums(M + 560, 25, Math.Min(760, corpoW - 2 * M - 560 - 240), false);
            Risco(M, FAIXA, corpoW - 2 * M, 1);
            Risco(M, corpoH - PE - 4, corpoW - 2 * M, 1);
            if (comToca)
                Risco(tocaX + 8, FAIXA + 20, 1, corpoH - PE - FAIXA - 40);
            int n = itens.Count, cols = (n + 1) / 2;
            double w = (comToca ? tocaX - 12 : corpoW - M) - M, l = (w - V * (cols - 1)) / cols;
            for (int k = 0; k < n; k++)
            {
                var z = itens[k];
                int c = k % cols;
                z.X = M + c * (l + V);
                z.Y = y + (k / cols) * (h + V);
                z.W = k == n - 1 && n % 2 == 1 ? 2 * l + V : l;
                z.H = h;
                DePe(z);
            }
            PorItens();
            PorPe(M, corpoH - PE + 9, corpoW - 2 * M);
        }
        void DePe(Item z)
        {
            var p = (StackPanel)((Grid)z.B.Child).Children[0];
            p.Orientation = Orientation.Vertical;
            p.Margin = new Thickness(18, 0, 12, 0);
            z.D.HorizontalAlignment = z.T.HorizontalAlignment = HorizontalAlignment.Left;
            z.T.Margin = new Thickness(0, 9, 0, 0);
            z.T.FontSize = 19;
            z.T.TextWrapping = TextWrapping.Wrap;
            z.T.LineHeight = 22;
            z.T.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            z.T.MaxHeight = 44;
            z.T.MaxWidth = z.W - 30;
            if (z.Vivo != null)
            {
                z.Vivo.VerticalAlignment = VerticalAlignment.Top;
                z.Vivo.Margin = new Thickness(0, 15, 15, 0);
            }
        }
        // Painel: nome em cima, botoes em quatro colunas, musica e numeros lado a lado embaixo.
        void MontarPainel()
        {
            const double M = 36, V = 8;
            corpoW = 1120;
            double w = corpoW - 2 * M, l = (w - 3 * V) / 4, y = FAIXA + (comToca ? 20 : 14);
            int n = itens.Count, peq = n - 3, lins = (peq + 1 + 3) / 4;
            double h0 = comToca ? 74 : 60, h = comToca ? 64 : 50;
            for (int k = 0; k < n; k++)
            {
                var z = itens[k];
                if (k < 2)
                {
                    z.X = M + k * 2 * (l + V);
                    z.Y = y;
                    z.W = 2 * l + V;
                    z.H = h0;
                    continue;
                }
                int c = (k - 2) % 4;
                z.X = M + c * (l + V);
                z.Y = y + h0 + V + (k - 2) / 4 * (h + V);
                z.H = h;
                z.W = k == n - 1 ? M + w - z.X : l;
            }
            double fim = y + h0 + V + lins * (h + V) - V + (comToca ? 20 : 12);
            tocaX = M - MB;
            tocaY = fim;
            corpoH = fim + (comToca ? 262 : 0) + PE;
            Chao();
            Por(Topo, M - MB, -5);
            Por(horaCaixa, corpoW - M - 220 - (M - MB), 31);
            Risco(M, FAIXA, w, 1);
            Risco(M, corpoH - PE - 2, w, 1);
            if (comToca)
            {
                Risco(M, fim, w, 1);
                Risco(M + 548, fim + 24, 1, 214);
                PorNums(M + 588, fim + 36, w - 588, true);
            }
            else
                PorNums(M + 500, 25, w - 500 - 220, false);
            foreach (var z in itens.Where(x => x.Largo))
                z.T.FontSize = z == itens[0] ? 24 : 20;
            PorItens();
            PorPe(M, corpoH - PE + 10, w);
        }
        void PorItens()
        {
            foreach (var z in itens)
            {
                z.G.Width = z.W;
                z.G.Height = z.H;
                if (Fmt != "barra")
                    z.T.MaxWidth = z.W - (z.Largo ? 100 : 68);
                Por(z.G, z.X, z.Y);
                Baixo.Children.Add(z.G);
            }
        }

        // Sombra do lado em que a sobreposicao esta. O resto do jogo continua a vista.
        Brush Veu()
        {
            var f = Fmt;
            if (f == "painel")
            {
                var c = new SolidColorBrush(Color.FromArgb(135, 20, 12, 9));
                c.Freeze();
                return c;
            }
            var g = new LinearGradientBrush { StartPoint = f == "direita" ? new Point(1, 0)
                                                           : f == "barra" ? new Point(0, 1)
                                                                          : new Point(0, 0),
                                              EndPoint = f == "direita" ? new Point(0, 0)
                                                         : f == "barra" ? new Point(0, 0)
                                                                        : new Point(1, 0) };
            foreach (var p in new[] { new[] { 0, 190 }, new[] { 29, 175 }, new[] { 58, 105 },
                                      new[] { 100, 70 } })
                g.GradientStops.Add(new GradientStop(Color.FromArgb((byte)p[1], 20, 12, 9), p[0] / 100.0));
            g.Freeze();
            return g;
        }
        void PorVeu()
        {
            if (fundo != null)
                fundo.Background = Veu();
            if (veuArte != null)
                veuArte.Fill = Veu();
        }

        // Lista maior que o espaco: anda junto com a escolha.
        void Rolar(bool ja)
        {
            if (rolo == null || lin >= linhas.Count)
                return;
            double t = Canvas.GetTop(linhas[lin].G), b = t + linhas[lin].G.Height,
                   fim = Math.Max(0, linhas.Max(x => Canvas.GetTop(x.G) + x.G.Height) + 16 - rolaAlt),
                   v = rolaVai;
            if (t - 16 < v)
                v = t - 16;
            if (b + 40 > v + rolaAlt)
                v = b + 40 - rolaAlt;
            v = Math.Max(0, Math.Min(fim, v));
            if (lin == 0)
                v = 0;
            rolaVai = v;
            Beirada(v > 1, v < fim - 1);
            if (ja || teste)
            {
                roloY.BeginAnimation(TranslateTransform.YProperty, null);
                roloY.Y = -v;
            }
            else
                Anima(roloY, TranslateTransform.YProperty, -v, 180);
        }
        double rolaVai;
        Canvas corte;
        // Onde ainda ha itens escondidos a lista some aos poucos, em vez de cortar o texto.
        void Beirada(bool cima, bool baixo)
        {
            byte a = (byte)(cima ? 0 : 255), b = (byte)(baixo ? 0 : 255);
            var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            double p = 26 / rolaAlt;
            g.GradientStops.Add(new GradientStop(Color.FromArgb(a, 0, 0, 0), 0));
            g.GradientStops.Add(new GradientStop(Colors.Black, p));
            g.GradientStops.Add(new GradientStop(Colors.Black, 1 - p));
            g.GradientStops.Add(new GradientStop(Color.FromArgb(b, 0, 0, 0), 1));
            g.Freeze();
            corte.OpacityMask = g;
        }
        void Roda(int d)
        {
            if (rolo == null || ctl.EmUso())
                return;
            int n = Math.Max(0, Math.Min(linhas.Count - 1, lin + (d < 0 ? 1 : -1)));
            if (n == lin)
                return;
            lin = n;
            Pintar();
            Dicas();
        }

        void VerFormatos(int qual = -1)
        {
            Abrir("pers_formato", "Formato", null,
                  FORMATOS
                      .Select(f => new Linha { Nome = f[1], Nota = f[2], Ligada = () => Fmt == f[0],
                                               F =
                                                   () =>
                                               {
                                                   bm.Formato = f[0];
                                                   Toque.Tocar("trocar");
                                                   Refazer();
                                                   PorVeu();
                                                   MontarToca();
                                                   VerFormatos(Array.IndexOf(FORMATOS, f));
                                               } })
                      .ToArray());
            lin = qual >= 0 ? qual : Array.FindIndex(FORMATOS, f => f[0] == Fmt);
            Pintar();
            Dicas();
        }
        static void TestarFormatos(MenuJogo m, Action<string, bool> ok, Action<string, Canvas> foto)
        {
            var guarda = Tocador.Agora;
            var toca = guarda ?? new Musica { Titulo = "Noite na cidade",
                                              Artista = "Banda de exemplo",
                                              App = "Spotify",
                                              Toca = true,
                                              Pos = 73,
                                              Fim = 214,
                                              Lida = DateTime.Now };
            foreach (var f in FORMATOS)
                foreach (var cheio in new[] { false, true })
                {
                    Tocador.Agora = toca;
                    m.Recolher();
                    m.bm = BotoesMenu.Padrao();
                    m.bm.Formato = f[0];
                    if (cheio)
                        foreach (var s in BotoesMenu.SITES.Take(3))
                            m.bm.Trocar(s.Nome, s.Alvo);
                    m.MontarBarra();
                    m.MontarToca();
                    m.Numeros();
                    m.sel = 0;
                    m.Marcar(0);
                    var n = "f_" + f[0] + (cheio ? "_cheio" : "");
                    foto(n, m.Baixo);
                    foto(n + "_toca", m.Toca);
                    var tela = new Rect(0, 0, 1920, 1080);
                    var c = m.Corpo(1920);
                    var dentro = new Rect(0, 0, m.corpoW, m.corpoH);
                    var q = m.itens.Select(x => new Rect(x.X, x.Y, x.W, x.H)).ToList();
                    var tq = new Rect(m.tocaX, m.Gav ? YTOCA : m.tocaY, LTC, m.Toca.Height);
                    bool livre = true;
                    for (int i = 0; i < q.Count; i++)
                    {
                        livre &= dentro.Contains(q[i]) && !q[i].IntersectsWith(tq);
                        for (int k = i + 1; k < q.Count; k++)
                            livre &= !q[i].IntersectsWith(q[k]);
                    }
                    ok("formato " + n + ": cabe na tela e nada encosta",
                       tela.Contains(c) && dentro.Contains(tq) && livre);
                    var viu = new HashSet<int> { 0 };
                    var fila = new Queue<int>(viu);
                    while (fila.Count > 0)
                    {
                        int de = fila.Dequeue();
                        foreach (var t in new[] { Tecla.Cima, Tecla.Baixo, Tecla.Esq, Tecla.Dir })
                        {
                            m.sel = de;
                            m.coluna = m.itens[de].X + m.itens[de].W / 2;
                            int v = m.Vizinho(t);
                            if (v >= 0 && viu.Add(v))
                                fila.Enqueue(v);
                        }
                    }
                    ok("formato " + n + ": o controle chega em todos os botoes", viu.Count == m.itens.Count);
                    m.sel = m.itens.Count - 1;
                    if (f[0] == "painel")
                        m.Usar(Tecla.Baixo);
                    else
                    {
                        while (m.Vizinho(Tecla.Dir) >= 0)
                            m.sel = m.Vizinho(Tecla.Dir);
                        m.Usar(Tecla.Dir);
                    }
                    ok("formato " + n + ": o controle entra na musica e volta", m.tocaSel >= 0);
                    m.Usar(Tecla.Voltar);
                    ok("formato " + n + ": sai da musica", m.tocaSel < 0);
                    m.sel = m.itens.FindIndex(x => x.Nome == "Som");
                    m.Abrir(
                        "som", "Som", null,
                        Enumerable.Range(1, 9)
                            .Select(i => new Linha { Icone = "Som", Nome = "Programa " + i, Nota = "Teste",
                                                     F = () =>
                                                     {} })
                            .ToArray());
                    var li = m.Lista(1920);
                    bool vista = true;
                    for (int i = 0; i < 9; i++)
                    {
                        m.lin = i;
                        m.Pintar();
                        if (m.rolo != null)
                        {
                            double tp = Canvas.GetTop(m.linhas[i].G) + m.roloY.Y;
                            vista &= tp >= 0 && tp + m.linhas[i].G.Height <= m.rolaAlt;
                        }
                        if (i == 6)
                            foto(n + "_lista", m.Meio);
                    }
                    ok("formato " + n + ": lista comprida sempre mostra a escolha",
                       vista && tela.Contains(li) && (m.rolo != null || m.altoLista <= m.Meio.Height));
                    m.Recolher();
                }
            foreach (var f in new[] { "barra", "painel" })
            {
                Tocador.Agora = null;
                m.bm = BotoesMenu.Padrao();
                m.bm.Formato = f;
                m.MontarBarra();
                m.Marcar(0);
                if (!m.TemToca)
                    ok("formato " + f + ": sem musica nao deixa buraco", !m.comToca && m.corpoH < 420);
            }
            m.bm = BotoesMenu.Padrao();
            m.MontarBarra();
            m.sel = m.itens.FindIndex(x => x.Nome == "Personalizar");
            m.VerFormatos();
            foto("m_formatos", m.Meio);
            ok("formato: comeca na gaveta da esquerda", m.lin == 0 && m.linhas[0].Ligada());
            m.Usar(Tecla.Baixo);
            m.Usar(Tecla.Baixo);
            m.Usar(Tecla.Ok);
            ok("formato: troca na hora e fica guardado", m.Fmt == "barra" && m.corpoH < 500 &&
                                                             m.sub == "pers_formato" && m.lin == 2 &&
                                                             BotoesMenu.Ler(m.dir).Formato == "barra");
            m.Usar(Tecla.Voltar);
            ok("formato: voltar cai no Personalizar", m.sub == "personalizar" && m.lin == 0);
            Tocador.Agora = guarda;
            m.Recolher();
            m.bm = BotoesMenu.Padrao();
            m.bm.Guardar(m.dir);
            m.MontarBarra();
            m.MontarToca();
            m.Marcar(0);
            m.sel = 1;
        }
    }
}
