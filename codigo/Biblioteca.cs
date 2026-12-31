// Aba Biblioteca do modo console: todos os jogos da pessoa, no PC ou so na conta, com filtro, busca e
// download pelo controle.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using IOPath = System.IO.Path;

class Livro
{
    public string Nome, Id = "", Loja = "Steam", Instalar, Capa;
    public int Min;
    public Ficha F;
    public bool Olhou; // F = esta no PC
    public static readonly string[] FILTROS = { "Todos",         "No PC",     "Para baixar",
                                                "Nunca jogados", "Favoritos", "Escondidos" };
    // Minusculas e sem acento, para a busca achar "pokemon" em "Pokémon".
    public static string Simples(string s)
    {
        var b = new StringBuilder();
        foreach (var c in (s ?? "").Normalize(NormalizationForm.FormD))
            if (char.IsLetterOrDigit(c))
                b.Append(char.ToLowerInvariant(c));
        return b.ToString();
    }
    // Os do PC primeiro, na ordem da tela de inicio; depois os da conta. Jogo ainda baixando conta como fora
    // do PC.
    public static List<Livro> Juntar(IEnumerable<Ficha> pc, IEnumerable<Titulo> conta)
    {
        var fora = conta.ToList();
        var ids = new HashSet<string>(fora.Select(x => x.Id));
        return pc.Where(f => f.App == null && (f.Id == "" || !ids.Contains(f.Id)))
            .Select(f => new Livro { Nome = f.G.Titulo, Id = f.Id, Min = f.Min, F = f, Capa = f.Capa,
                                     Olhou = true })
            .Concat(fora.Select(t => new Livro { Nome = t.Nome, Id = t.Id, Loja = t.Loja,
                                                 Instalar = t.Instalar, Min = t.Min }))
            .ToList();
    }
    public static List<Livro> Ver(List<Livro> l, int filtro, string busca, List<Colecao> cs = null)
    {
        var q = Simples(busca);
        return l
            .Where(x => (filtro == 0 || filtro == 1 && x.F != null || filtro == 2 && x.F == null ||
                         filtro == 3 && x.Min == 0 && (x.F == null || x.F.Jogado == 0) ||
                         filtro == 4 && x.F != null && x.F.Fav || filtro == 5 && x.F != null && x.F.Fora ||
                         filtro >= FILTROS.Length && cs != null && filtro - FILTROS.Length < cs.Count &&
                             cs[filtro - FILTROS.Length].Jogos.Contains(x.Nome)) &&
                        (q == "" || Simples(x.Nome).Contains(q)))
            .ToList();
    }
    public static IEnumerable<string> Testar()
    {
        Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var pc = new[] { new Ficha { G = new Jogo("a", "") { Titulo = "Pokémon Um" }, Id = "1", Min = 5 },
                         new Ficha { G = new Jogo("b", "") { Titulo = "Baixando" }, Id = "2" },
                         new Ficha { G = new Jogo("app:x", "") { Titulo = "App" }, Id = "", App = "x" } };
        var l = Juntar(pc, new[] { new Titulo { Nome = "Baixando", Id = "2", Loja = "Steam",
                                                Instalar = "steam://install/2" },
                                   new Titulo { Nome = "The Três", Id = "3", Loja = "Steam", Min = 9 } });
        yield return ok("biblioteca: junta PC e conta sem repetir",
                        l.Count == 3 && l[0].F != null && l[1].F == null && l[1].Id == "2");
        yield return ok("biblioteca: filtros", Ver(l, 1, "").Count == 1 && Ver(l, 2, "").Count == 2 &&
                                                   Ver(l, 3, "").Single().Id == "2");
        yield return ok("biblioteca: busca sem acento e sem espaco",
                        Ver(l, 0, "pokemon u").Count == 1 && Ver(l, 0, "TRES").Count == 1 &&
                            Ver(l, 1, "tres").Count == 0 && Ver(l, 0, " ").Count == 3);
    }
}

partial class Inicio
{
    const int BCOL = 8, BPAG = 16;
    List<Livro> livros, estante = new List<Livro>();
    int livro, filtro;
    string procura = "";
    bool lendoLivros, daBib, solta;
    DateTime leuLivros;
    readonly List<Point> cantosL = new List<Point>();
    Border anelL;
    readonly TranslateTransform lugarL = new TranslateTransform();
    readonly List<Grid> lombadas = new List<Grid>();
    TextBlock livroNome, livroInfo;
    readonly Random dado = new Random();
    Action<string> busca;
    // Em qual aba esta: para as telas chegarem do lado certo.
    int Onde
    {
        get {
            return modo == "biblioteca"                     ? 1
                   : modo == "apps"                         ? 2
                   : modo == "capturas" || modo == "foto"   ? 3
                   : modo == "trofeus" || modo == "caminho" ? 4
                                                            : 0;
        }
    }

    void VerBiblioteca()
    {
        Toque.Tocar("aba");
        int antes = Onde;
        LerLivros();
        if (antes > 1)
            Largar(60, 0);
        Arrumar();
        if (antes != 1)
            Chegar(1, antes);
        modo = "biblioteca";
        opcoes.Clear();
        Surgir(telaApps, 380);
        Anima(frente, OpacityProperty, 0, 220);
    }
    void LerLivros()
    {
        if (lendoLivros || livros != null && (DateTime.Now - leuLivros).TotalSeconds < 30)
            return;
        lendoLivros = true;
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                List<Titulo> t;
                try
                {
                    t = Contas.ParaBaixar();
                }
                catch (Exception)
                {
                    t = new List<Titulo>();
                }
                Dispatcher.BeginInvoke(
                    (Action)(() =>
                             {
                                 lendoLivros = false;
                                 leuLivros = DateTime.Now;
                                 if (Mapa.Teste == null)
                                     RecarregarNovosJogos();
                                 var era = livro < estante.Count ? estante[livro].Nome : null;
                                 bool igual = livros != null && livros.Count(x => x.F == null) == t.Count &&
                                              livros.Count(x => x.F != null) == todas.Count;
                                 if (igual)
                                     return;
                                 livros = Livro.Juntar(todas.Concat(programasTV), t);
                                 AutoClassificar(livros);
                                 if (modo == "biblioteca")
                                 {
                                     Arrumar();
                                     if (era != null)
                                     {
                                         int k = estante.FindIndex(x => x.Nome == era);
                                         if (k > 0)
                                         {
                                             livro = k;
                                             MontarLivros();
                                         }
                                     }
                                 }
                             }));
            });
    }
    void Arrumar()
    {
        estante = livros == null ? new List<Livro>() : Livro.Ver(livros, filtro, procura, colecoes);
        livro = Math.Max(0, Math.Min(livro, estante.Count - 1));
        MontarLivros();
    }

    void MontarLivros()
    {
        int vez = ++montagem;
        telaApps.Children.Clear();
        blocos.Clear();
        quadros.Clear();
        cantosL.Clear();
        lombadas.Clear();
        livroNome = livroInfo = null;
        telaApps.Children.Add(FundoLargo());
        PorClima();
        Abas(telaApps, 1);
        var hr = Texto(27, FontWeights.SemiBold);
        hr.Text = DateTime.Now.ToString("HH:mm");
        hr.Width = 200;
        hr.TextAlignment = TextAlignment.Right;
        Por(hr, 1920 - X0 - 200, 68);
        telaApps.Children.Add(hr);
        horaApps = hr;
        var fi = Lado();
        fi.ClipToBounds = false;
        for (int i = 0; i < Filtros; i++)
        {
            int k = i;
            bool s = i == filtro;
            var t = Texto(19, FontWeights.SemiBold);
            t.Text = NomeFiltro(i);
            t.Foreground = new SolidColorBrush(s ? CHAO : Calor.CREME);
            t.VerticalAlignment = VerticalAlignment.Center;
            var b = new Border { Height = 42,
                                 CornerRadius = new CornerRadius(21),
                                 Padding = new Thickness(20, 0, 20, 2),
                                 Margin = new Thickness(0, 0, 10, 0),
                                 Background = s ? Calor.Aceso : Branco(0.08),
                                 Child = t };
            b.MouseLeftButtonUp += (o, e) =>
            {
                e.Handled = true;
                Filtrar(k);
            };
            fi.Children.Add(b);
        }
        if (procura != "")
        {
            var c = Lado();
            var ic = Desenho("Lupa", 20);
            ic.Margin = new Thickness(0, 2, 10, 0);
            c.Children.Add(ic);
            var t = Texto(20, FontWeights.SemiBold);
            t.Text = procura;
            t.MaxWidth = 420;
            t.TextTrimming = TextTrimming.CharacterEllipsis;
            t.VerticalAlignment = VerticalAlignment.Center;
            c.Children.Add(t);
            fi.Children.Add(new Border { Height = 42, CornerRadius = new CornerRadius(21),
                                         BorderThickness = new Thickness(1), BorderBrush = Branco(0.35),
                                         Padding = new Thickness(18, 0, 20, 2),
                                         Margin = new Thickness(12, 0, 0, 0), Child = c });
        }
        CaberFiltros(fi, procura != "" ? 1 : 0);
        var fg = ComGatilhos(fi);
        Por(fg, X0, 138);
        telaApps.Children.Add(fg);
        int pag = livro / BPAG, pags = Math.Max(1, (estante.Count + BPAG - 1) / BPAG);
        if (estante.Count > 0)
        {
            var n = Texto(estante.Count == 1 ? "1 jogo" : estante.Count + " jogos", 20, FontWeights.Normal,
                          CLARO);
            n.Width = 400;
            n.TextAlignment = TextAlignment.Right;
            Por(n, 1920 - X0 - 400, 146);
            telaApps.Children.Add(n);
        }
        else
        {
            var v = Texto(livros == null ? "Lendo os jogos da sua conta" : "Nenhum jogo aqui", 34,
                          FontWeights.SemiBold, Calor.CREME);
            v.Width = 1920;
            v.TextAlignment = TextAlignment.Center;
            v.Opacity = 0.7;
            Por(v, 0, 380);
            telaApps.Children.Add(v);
        }
        double vao = 20, w = (1920 - 2 * X0 - vao * (BCOL - 1)) / BCOL, h = Math.Round(w * 1.5);
        for (int i = pag * BPAG; i < Math.Min(estante.Count, pag * BPAG + BPAG); i++)
        {
            int k = i, c = i % BPAG % BCOL, l = i % BPAG / BCOL;
            var z = estante[i];
            double x = X0 + c * (w + vao), y = 206 + l * (h + 24);
            var q = new Grid { Width = w,
                               Height = h,
                               Background = FundoSemCapa(z.Nome),
                               Clip = new RectangleGeometry(new Rect(0, 0, w, h), 9, 9),
                               RenderTransformOrigin = new Point(0.5, 0.5),
                               RenderTransform = new ScaleTransform(1, 1) };
            var nome = Texto(22, FontWeights.SemiBold);
            nome.Text = z.Nome;
            nome.TextWrapping = TextWrapping.Wrap;
            nome.TextAlignment = TextAlignment.Center;
            nome.VerticalAlignment = VerticalAlignment.Center;
            nome.Margin = new Thickness(14);
            nome.MaxHeight = h - 40;
            nome.TextTrimming = TextTrimming.CharacterEllipsis;
            nome.Opacity = 0;
            q.Children.Add(nome);
            var im =
                new Image { Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center, Opacity = 0 };
            q.Children.Add(im);
            if (z.F == null && filtro != 2)
            {
                var e = Desenho("Baixar", 19);
                e.HorizontalAlignment = HorizontalAlignment.Center;
                e.VerticalAlignment = VerticalAlignment.Center;
                q.Children.Add(new Border { Width = 36, Height = 36,
                                            Background = new SolidColorBrush(Color.FromArgb(200, 28, 18, 16)),
                                            CornerRadius = new CornerRadius(18), Margin = new Thickness(10),
                                            HorizontalAlignment = HorizontalAlignment.Right,
                                            VerticalAlignment = VerticalAlignment.Bottom, Child = e });
            }
            if (z.F != null && (z.F.Fav || z.F.Fora))
                q.Children.Add(Selo(z.F.Fav ? "Estrela" : "Escondido", 36));
            Por(q, x, y);
            telaApps.Children.Add(q);
            lombadas.Add(q);
            q.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                livro = k;
                MarcarLivros();
                AbrirLivro();
            };
            cantosL.Add(new Point(x - w * 0.025 - 6, y - h * 0.025 - 6));
            CapaDoLivro(z, b =>
                           {
                               if (vez != montagem)
                                   return;
                               if (k == livro)
                                   Clima(z.Capa);
                               if (b == null)
                               {
                                   SemCapa(q, nome, z);
                                   return;
                               }
                               im.Source = b;
                               im.BeginAnimation(OpacityProperty,
                                                 new System.Windows.Media.Animation.DoubleAnimation(
                                                     0, 1, TimeSpan.FromMilliseconds(200)));
                           });
        }
        if (lombadas.Count > 0)
        {
            anelL = new Border { Width = w * 1.05 + 12,
                                 Height = h * 1.05 + 12,
                                 CornerRadius = new CornerRadius(14),
                                 BorderThickness = new Thickness(2),
                                 BorderBrush = Calor.Creme,
                                 IsHitTestVisible = false,
                                 RenderTransform = lugarL };
            telaApps.Children.Add(anelL);
            mAnelX.Por = v => lugarL.X = v;
            mAnelY.Por = v => lugarL.Y = v;
            anelJa = true;
        }
        foreach (var z in estante.Skip(pag * BPAG + BPAG).Take(BPAG))
            CapaDoLivro(z, b =>
                           {}); // a proxima pagina ja fica pronta
        if (estante.Count > 0)
        {
            livroNome = Texto(32, FontWeights.SemiBold);
            livroNome.MaxWidth = 1300;
            livroNome.TextTrimming = TextTrimming.CharacterEllipsis;
            Por(livroNome, X0, 858);
            telaApps.Children.Add(livroNome);
            livroInfo = Texto("", 21, FontWeights.Normal, CLARO);
            Por(livroInfo, X0, 902);
            telaApps.Children.Add(livroInfo);
        }
        if (pags > 1)
        {
            var n = Texto((pag + 1) + " de " + pags, 20, FontWeights.Normal, CLARO);
            n.Width = 200;
            n.TextAlignment = TextAlignment.Right;
            Por(n, 1920 - X0 - 200, 868);
            telaApps.Children.Add(n);
        }
        var g = new Grid { Width = 1920 - 2 * X0 };
        var d = Lado();
        d.HorizontalAlignment = HorizontalAlignment.Right;
        if (estante.Count > 0)
            Dica(d, Tecla.Ok, "Abrir");
        Dica(d, Tecla.Triangulo, "Buscar");
        if (estante.Count > 1)
            Dica(d, Tecla.Opcoes, "Sortear");
        Dica(d, Tecla.Voltar, procura != "" ? "Limpar busca" : "Jogos", true);
        g.Children.Add(d);
        Por(g, X0, 996);
        telaApps.Children.Add(g);
        Segurar();
        MarcarLivros();
    }
    // Sem capa: a cor e o icone do proprio jogo, ou a letra dele, como na pagina inicial.
    void SemCapa(Grid q, TextBlock nome, Livro z)
    {
        if (z.F != null)
        {
            Olhar(z.F);
            if (z.F.Tinta != null)
                q.Background = new LinearGradientBrush(Cor(z.F), Color.FromRgb(35, 24, 21), 75);
        }
        var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Opacity = 0 };
        q.Children.Remove(nome);
        nome.Text = NomeBonito(z.Nome);
        nome.Opacity = 0.9;
        nome.Margin = new Thickness(14, 0, 14, 0);
        nome.MaxHeight = 96;
        if (z.F != null && z.F.Nitida)
            p.Children.Add(new Image { Source = z.F.Figura, Width = 84, Height = 84,
                                       Margin = new Thickness(0, 0, 0, 16) });
        else
        {
            var l = Texto(92, FontWeights.Bold);
            l.Text = Inicial(z.Nome);
            l.TextAlignment = TextAlignment.Center;
            l.Margin = new Thickness(0, -16, 0, 0);
            p.Children.Add(l);
        }
        p.Children.Add(nome);
        q.Children.Insert(0, p);
        Anima(p, OpacityProperty, 1, 200);
    }
    // A capa vem da pasta da Steam deste PC, fora da linha da tela.
    void CapaDoLivro(Livro z, Action<ImageSource> pronto)
    {
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                if (!z.Olhou)
                {
                    if (z.Loja == "Steam" && z.Id != "")
                        z.Capa = Ficha.CapaDe(
                            new Jogo("", "") { Titulo = z.Nome, Abrir = "steam://rungameid/" + z.Id });
                    else if (z.Capa == null)
                        z.Capa = Artista.Arquivo(z.Nome, "capa");
                    z.Olhou = true;
                }
                if (z.Capa == null)
                    Artista.Querer(dir, z.Nome,
                                   () =>
                                   {
                                       z.Capa = Artista.Arquivo(z.Nome, "capa");
                                       if (z.Capa != null)
                                           CapaDoLivro(z, pronto);
                                   }, z.Loja == "Steam" ? z.Id : null);
                System.Windows.Media.Imaging.BitmapSource b = null;
                if (z.Capa != null)
                {
                    var k = z.Capa + "|200";
                    lock (minis) minis.TryGetValue(k, out b);
                    if (b == null)
                    {
                        b = Abre(z.Capa, Pontos(z.Capa, 200, 210));
                        if (b != null)
                            lock (minis)
                            {
                                if (minis.Count > 200)
                                    minis.Clear();
                                minis[k] = b;
                            }
                    }
                }
                Dispatcher.BeginInvoke((Action)(() => pronto(b)));
            });
    }
    // Uma moldura so, que desliza de uma capa para a outra.
    bool anelJa;
    void MarcarLivros()
    {
        int q = livro % BPAG;
        if (q < cantosL.Count)
        {
            Levar(mAnelX, cantosL[q].X, anelJa);
            Levar(mAnelY, cantosL[q].Y, anelJa);
        }
        for (int i = 0; i < lombadas.Count; i++)
            Anima(lombadas[i], OpacityProperty, i == q ? 1 : 0.72, anelJa ? 0 : 220);
        for (int i = 0; i < lombadas.Count; i++)
        {
            var e = (ScaleTransform)lombadas[i].RenderTransform;
            double v = i == q ? 1.05 : 1;
            if (anelJa || e.ScaleX != v)
            {
                Anima(e, ScaleTransform.ScaleXProperty, v, anelJa ? 0 : 220);
                Anima(e, ScaleTransform.ScaleYProperty, v, anelJa ? 0 : 220);
            }
        }
        if (livro < estante.Count && estante[livro].Olhou)
            Clima(estante[livro].Capa);
        anelJa = false;
        DizerLivro();
    }
    void DizerLivro()
    {
        if (livroNome == null || livro >= estante.Count)
            return;
        var z = estante[livro];
        livroNome.Text = z.Nome;
        livroInfo.Text = string.Join("  ·  ", Sobre(z));
    }
    List<string> Sobre(Livro z)
    {
        var l = new List<string>();
        int a = z.F != null || z.Loja != "Steam"          ? -1
                : baixando != null && baixando.Id == z.Id ? Math.Max(0, baixando.Feito)
                                                          : Contas.Andamento(z.Id);
        l.Add(z.F != null ? "Instalado" : a >= 0 && a < 100 ? "Baixando: " + a + "%" : "Fora do PC");
        if (z.Loja != "Steam")
            l.Add(z.Loja);
        l.Add(z.Min > 0                       ? Ficha.Tempo(z.Min) + " jogados"
              : z.F != null && z.F.Jogado > 0 ? "Já jogado"
                                              : "Nunca jogado");
        var s = z.Id != "" && z.Loja == "Steam" ? Contas.Suporte(z.Id) : null;
        if (s != null)
            l.Add(s == "full"      ? "Feito para controle"
                  : s == "partial" ? "Aceita controle em parte"
                                   : "Controle não indicado");
        return l;
    }
    // Muitas colecoes: some o que esta longe do filtro escolhido, para nao passar por cima da contagem.
    void CaberFiltros(StackPanel fi, int busca)
    {
        Func<UIElement, double> larg = e =>
        {
            e.Measure(new Size(double.PositiveInfinity, 60));
            return e.DesiredSize.Width;
        };
        int n = fi.Children.Count - busca;
        double soma = 0;
        for (int i = 0; i < fi.Children.Count; i++)
            soma += larg(fi.Children[i]);
        int de = 0, ate = n - 1;
        const double MAXF = 1210;
        while (soma > MAXF && (de < filtro || ate > filtro))
        {
            int k = ate - filtro >= filtro - de ? ate-- : de++;
            soma -= larg(fi.Children[k]);
        }
        for (int i = 0; i < n; i++)
            if (i < de || i > ate)
                fi.Children[i].Visibility = Visibility.Collapsed;
    }
    void Filtrar(int k)
    {
        filtro = (k + Filtros) % Filtros;
        livro = 0;
        Toque.Tocar("trocar");
        Largar(0, 0);
        Arrumar();
    }
    // Virou a pagina: a nova vem de baixo ou de cima.
    void Virar(int lado)
    {
        Deslizar(0, lado > 0 ? 70 : -70, 420);
    }

    void NosLivros(Tecla t)
    {
        if (t == Tecla.Voltar)
        {
            Toque.Tocar("voltar");
            if (procura != "")
            {
                procura = "";
                livro = 0;
                Arrumar();
            }
            else
                SairApps();
            return;
        }
        if (t == Tecla.L1 || t == Tecla.R1)
        {
            Aba(t == Tecla.L1 ? 0 : 2);
            return;
        }
        if (t == Tecla.Quadrado || t == Tecla.R2 || t == Tecla.L2)
        {
            Filtrar(filtro + (t == Tecla.L2 ? Filtros - 1 : 1));
            return;
        }
        if (t == Tecla.Triangulo)
        {
            AbrirTeclado(procura, s =>
                                  {
                                      procura = s.Trim();
                                      livro = 0;
                                      Arrumar();
                                  });
            return;
        }
        if (estante.Count == 0)
            return;
        if (t == Tecla.Ok)
        {
            Toque.Tocar("escolher");
            AbrirLivro();
            return;
        }
        int n = livro;
        if (t == Tecla.Opcoes)
        {
            if (estante.Count > 1)
                while (n == livro)
                    n = dado.Next(estante.Count);
            Toque.Tocar("sortear");
        }
        else
        {
            n = Passo(livro, t, estante.Count);
            if (n == livro)
                return;
            Toque.Tocar("mover");
        }
        int vira = n / BPAG - livro / BPAG;
        livro = n;
        if (vira != 0)
        {
            Largar(0, vira > 0 ? -70 : 70);
            MontarLivros();
            Virar(vira);
        }
        else
            MarcarLivros();
    }
    // Para os lados anda na fila; para baixo da ultima linha, vira a pagina na mesma coluna.
    static int Passo(int i, Tecla t, int total)
    {
        int n = i + (t == Tecla.Esq     ? -1
                     : t == Tecla.Dir   ? 1
                     : t == Tecla.Cima  ? -BCOL
                     : t == Tecla.Baixo ? BCOL
                                        : 0);
        if (t == Tecla.Baixo && n >= total && i / BCOL < (total - 1) / BCOL)
            n = total - 1;
        return n < 0 || n >= total ? i : n;
    }
    void AbrirLivro()
    {
        var z = estante[livro];
        if (z.F != null)
        {
            int k = fichas.IndexOf(z.F);
            if (k < 0)
            {
                if (z.F.Fora)
                    VerEscondido(z.F);
                else
                    VerForaDoGrupo(z.F);
                return;
            }
            andar = 1;
            SairApps();
            Ir(k);
            return;
        }
        montagem++;
        Largar(0, 0);
        telaApps.Children.Clear();
        telaApps.Children.Add(FundoLargo()); // atras do painel, a arte do jogo escolhido
        var arte = Img((z.Loja == "Steam" ? Ficha.FundoDe(z.Id) : null) ?? Artista.Arquivo(z.Nome, "fundo"), 1920);
        var im = Arte();
        im.Opacity = 1;
        im.Source = arte;
        Encaixar(im);
        telaApps.Children.Add(im);
        if (arte == null)
        {
            int versao = montagem;
            Artista.Querer(dir, z.Nome, () => Dispatcher.BeginInvoke((Action)(() =>
            {
                if (montagem == versao && modo == "livro")
                {
                    im.Source = Img(Artista.Arquivo(z.Nome, "fundo"), 1920);
                    Encaixar(im);
                }
            })), z.Loja == "Steam" ? z.Id : null, true);
        }
        telaApps.Children.Add(
            Sombra(new Point(0, 0), new Point(0, 1), new[] { 0, 1.0 }, new byte[] { 40, 200 }));
        Painel("livro", z.Nome, string.Join("  ·  ", Sobre(z)));
        if (baixando != null && baixando.Id == z.Id)
            Por("Ver o download",
                () =>
                {
                    SairApps();
                    VerStandby();
                },
                "Baixar", baixando.Porcento);
        else
            Por("Baixar", () => Instalar(z), "Baixar",
                z.Loja == "Steam" ? "Confirme na janela da Steam, com o controle"
                                  : "Continua na janela da " + z.Loja);
        if (z.Loja == "Steam" && Web.Navegador() != null)
            Por("Ver na loja",
                () =>
                {
                    daBib = true;
                    AbrirSite("https://store.steampowered.com/app/" + z.Id + "/");
                },
                "Loja", "Vídeos, nota e tamanho do jogo");
        Por("Coleções",
            () => VerColecoes(z.Nome,
                              () =>
                              {
                                  Largar(0, 0);
                                  Fechar();
                                  modo = "biblioteca";
                                  VerBiblioteca();
                              }),
            "Estrela");
        PeDoPainel();
    }
    void Instalar(Livro z)
    {
        if (vivo != IntPtr.Zero && Janelas.IsWindow(vivo))
        {
            Painel("livro", "Fechar o jogo antes de baixar?",
                   "Fechar " + VivoTitulo + " libera a internet e o disco para o download ir mais rápido.");
            Por("Fechar " + VivoTitulo + " e baixar",
                () =>
                {
                    var h = vivo;
                    Fechar();
                    if (Janelas.IsWindow(h))
                        Janelas.Fechar(h);
                    var t =
                        new System.Windows.Threading.DispatcherTimer { Interval =
                                                                           TimeSpan.FromMilliseconds(450) };
                    t.Tick += (o, e) =>
                    {
                        t.Stop();
                        IniciarInstalacao(z);
                    };
                    t.Start();
                },
                "Sair");
            Por("Baixar sem fechar",
                () =>
                {
                    Fechar();
                    IniciarInstalacao(z);
                },
                "Baixar");
            Por("Voltar", AbrirLivro, "Desfazer");
            PeDoPainel();
            return;
        }
        IniciarInstalacao(z);
    }
    void IniciarInstalacao(Livro z)
    {
        if (z.Loja != "Steam")
        {
            try
            {
                Process.Start(z.Instalar);
            }
            catch (Exception x)
            {
                Falhou(x.Message);
                return;
            }
            Close();
            return;
        }
        var exe = IOPath.Combine(Programa.PastaSteam(), "steam.exe");
        bool tem = File.Exists(exe), viva = Process.GetProcessesByName("steam").Length > 0;
        var ja = new HashSet<IntPtr>(Janelas.DaSteam());
        antesApp = ja;
        exeApp = "steamwebhelper";
        noDiscord = false;
        nomeApp = "Steam";
        outro = true;
        solta = true;
        daBib = true;
        instalandoId = z.Id;
        instalandoDesde = DateTime.Now;
        bool concha = viva || !tem;
        if (viva)
        {
            // Steam ja esta aberta: restaura se estiver minimizada, solta Topmost e chama steam.exe direto
            // para garantir que a janela de confirmacao de download apareca imediatamente.
            Topmost = false;
            Pedido.Mandar(dir, "app", "1");
            Janelas.MostrarSteam();
            try
            {
                if (tem)
                    Process.Start(new ProcessStartInfo(exe, "steam://install/" + z.Id) {
                        UseShellExecute = false
                    });
                else
                    Process.Start(new ProcessStartInfo("steam://install/" + z.Id) {
                        UseShellExecute = true
                    });
            }
            catch (Exception x)
            {
                Falhou(x.Message);
                return;
            }
            achar = () =>
            {
                var h = Janelas.Pergunta(ja, (DateTime.Now - instalandoDesde).TotalSeconds > 1.2);
                if (h != IntPtr.Zero)
                    return h;
                if ((DateTime.Now - instalandoDesde).TotalSeconds > 1.5 &&
                    (Contas.Andamento(z.Id) >= 0 || (baixando != null && baixando.Id == z.Id)))
                {
                    achar = null;
                    Fechar();
                    VerStandby();
                }
                return IntPtr.Zero;
            };
            limite = DateTime.Now.AddSeconds(45);
            Painel("abrindoapp", "Abrindo download na Steam", null);
            PeDoPainel();
            return;
        }
        Abrindo("Chamando a Steam", concha ? "steam://install/" + z.Id : exe,
                concha ? "" : "steam://install/" + z.Id,
                () => Janelas.Pergunta(ja, (DateTime.Now - instalandoDesde).TotalSeconds > 4), 60, concha);
    }
}
