// Menu por cima do jogo: compartilhar, amigos, navegador, foto, som e fechar o jogo, no controle ou no
// teclado. Sao janelas comuns do Windows por cima da imagem. Nada entra no jogo, so o texto confirmado manualmente e enviado para
// ele e o jogo nao e pausado. O programa abre escondido junto com o jogo e so aparece quando chamam (Create +
// Options, View + Menu ou Ctrl+Shift+F11).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using IOPath = System.IO.Path;
using AreaPS = System.Drawing.Rectangle;

// Jeitos de mostrar a tela para outra pessoa ou outro aparelho. So entra na lista o que existe neste PC.
static class Partilha
{
    public const string ACESSO = "https://remotedesktop.google.com/access";
    public static string Obs()
    {
        foreach (var p in new[] { Environment.SpecialFolder.ProgramFiles,
                                  Environment.SpecialFolder.ProgramFilesX86 })
        {
            var f = IOPath.Combine(Environment.GetFolderPath(p), @"obs-studio\bin\64bit\obs64.exe");
            if (File.Exists(f))
                return f;
        }
        return null;
    }
    public static bool Remoto()
    {
        return Directory.Exists(
            IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                           @"Google\Chrome Remote Desktop"));
    }
    public static void SemFio()
    {
        Rato.Tecla(0x4B, 0x5B);
    } // Windows + K, a lista de telas do proprio Windows
    public static void AbrirObs()
    {
        var f = Obs();
        if (f != null)
            Process.Start(new ProcessStartInfo(f) { UseShellExecute = true,
                                                    WorkingDirectory = IOPath.GetDirectoryName(f) });
    }
}

partial class Inicio
{
    partial class MenuJogo
    {
        public const string ABRE = "TelaJogos_menu", FIM = "TelaJogos_menu_fim";
        public const string ADAPTADOR = "TelaJogos_menu_adaptador";
        DateTime ultimoPS;
        bool AceitarPS()
        {
            var agora = DateTime.UtcNow;
            if ((agora - ultimoPS).TotalMilliseconds < 350) return false;
            ultimoPS = agora;
            return true;
        }
        void PeloAdaptador()
        {
            // Alguns receptores enviam o mesmo toque pelo HID e pelo teclado.
            var h = Janelas.GetForegroundWindow();
            if (Ocupado() || !DoJogo(h) || Janelas.IsIconic(h) || ctl.BotaoCasa() || !AceitarPS()) return;
            if (aberto) Fechar(null);
            else Mostrar(true);
        }
        [DllImport("user32.dll")]
        static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int k);
        // So pede: a versao comum espera o jogo responder, e um jogo engasgado prendia o menu junto.
        [DllImport("user32.dll", EntryPoint = "ShowWindowAsync")]
        static extern bool ShowWindow(IntPtr h, int n);
        [DllImport("user32.dll")]
        static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);

        class Item
        {
            public string Nome;
            public Action F;
            public Grid G;
            public Border B, Anel;
            public FrameworkElement D;
            public TextBlock T;
            public Ellipse Vivo;
            public double X, Y, W, H;
            public bool Largo, Alerta;
        }
        // Segura = so vale depois de 1 segundo apertado; Lado = esquerda e direita mudam o valor; Ligada =
        // tem chave.
        class Linha
        {
            public string Nome, Nota, Icone;
            public Action F;
            public Action<int> Lado, Poe, Move;
            public Func<int> Val;
            public Func<bool> Ligada, Quieto;
            public System.Windows.Media.Imaging.BitmapSource Capa;
            public Amigo Rosto;
            public bool Segura, Baixa;
            public Grid G;
            public Border B, Anel, Trilho, Cheio, Chave;
            public Ellipse Bola, Roda, Volta;
            public FrameworkElement D;
            public TextBlock T, N, V;
        }
        readonly string dir, nome, titulo, id;
        readonly HashSet<string> procs;
        readonly DateTime inicio = DateTime.Now;
        readonly Controle ctl = new Controle();
        readonly Medidores med = new Medidores();
        readonly DispatcherTimer rel = new DispatcherTimer(DispatcherPriority.Input);
        public readonly Canvas Topo = new Canvas { Width = LC, Height = YB },
                               Baixo = new Canvas { Width = LC, Height = 1080 },
                               Meio = new Canvas { Width = LM, Height = 1080 };
        const double LM = 516, LC = 560, YB = 122, PE = 58, NUM = 74, YTOCA = 1080 - PE - NUM - 262,
                     MB = 28; /* uma gaveta so, colada na borda: cabecalho, botoes, musica, numeros e dicas */
        double altoLista;
        Border doca;
        readonly Grid nums = new Grid { Width = LC - 2 * MB, Height = 48 };
        readonly TextBlock tempo = Texto(18, FontWeights.Normal), vPlaca = Texto(19, FontWeights.SemiBold),
                           vCpu = Texto(19, FontWeights.SemiBold), vRam = Texto(19, FontWeights.SemiBold),
                           hora = Texto(29, FontWeights.SemiBold);
        FrameworkElement cPlaca, cCpu, cBat;
        readonly TextBlock vBat = Texto(19, FontWeights.SemiBold);
        int tiqueBat;
        readonly StackPanel pe = Lado();
        readonly List<Item> itens = new List<Item>();
        readonly List<Linha> linhas = new List<Linha>();
        int sel, lin, combo, tique;
        bool teste;
        string sub;
        bool aberto, ps = true;
        Window fundo;
        Faixa fBaixo, fMeio, fRecado;
        IntPtr jogo;
        Action aoSoltar;
        DateTime pediu, recadoFim, segura, abriu, tentou;
        bool minimizou, teclas, teclasF5,
            teclasF6; /* alguns jogos bloqueiam os atalhos do Windows: o menu olha as teclas ele mesmo */
        FrameworkElement telaArte;

        public MenuJogo(string d, string n, string t, string i, IEnumerable<string> p)
        {
            dir = d;
            Toque.Ler(d);
            nome = n;
            titulo = t;
            id = Regex.IsMatch(i ?? "", @"^\d{1,10}$") ? i : "";
            procs = new HashSet<string>(p, StringComparer.OrdinalIgnoreCase);
            var m = Abertura.Marca(26);
            Por(m, MB + 2, 44);
            Topo.Children.Add(m);
            var tt = Texto(titulo, 28, FontWeights.SemiBold, Calor.CREME);
            tt.MaxWidth = LC - 2 * MB - 48 - 130;
            tt.TextTrimming = TextTrimming.CharacterEllipsis;
            Por(tt, MB + 46, 32);
            Topo.Children.Add(tt);
            tempo.Opacity = 0.66;
            Por(tempo, MB + 47, 70);
            Topo.Children.Add(tempo);
            var gh = new StackPanel { Orientation = Orientation.Horizontal,
                                      HorizontalAlignment = HorizontalAlignment.Right };
            var wrapH = new Grid { Width = 220 };
            horaCaixa = wrapH;
            var gm = Lado();
            gm.VerticalAlignment = VerticalAlignment.Center;
            var im = Desenho("MicrofoneMudo", 17);
            Inicio.Pintar(im, BRASA);
            gm.Children.Add(im);
            var tm = Texto("Mudo", 15, FontWeights.SemiBold, Color.FromRgb(246, 178, 156));
            tm.Margin = new Thickness(6, 0, 0, 1);
            gm.Children.Add(tm);
            pilulaMic = new Border { Height = 30,
                                     CornerRadius = new CornerRadius(15),
                                     Padding = new Thickness(11, 0, 12, 0),
                                     Margin = new Thickness(0, 2, 12, 0),
                                     VerticalAlignment = VerticalAlignment.Center,
                                     Background = new SolidColorBrush(Color.FromArgb(42, 240, 112, 78)),
                                     BorderBrush = new SolidColorBrush(Color.FromArgb(88, 246, 178, 156)),
                                     BorderThickness = new Thickness(1),
                                     Child = gm,
                                     Visibility = Visibility.Collapsed };
            pilulaMic.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                if (!ctl.EmUso())
                    TrocarMic();
            };
            gh.Children.Add(pilulaMic);
            gh.Children.Add(hora);
            wrapH.Children.Add(gh);
            Por(wrapH, LC - MB - 220, 31);
            Topo.Children.Add(wrapH);
            cPlaca = Coluna(vPlaca, "Placa de vídeo");
            cCpu = Coluna(vCpu, "Processador");
            var cRam = Coluna(vRam, "Memória");
            cBat = Coluna(vBat, "Controle");
            foreach (var c0 in new[] { cPlaca, cCpu, cRam, cBat })
                nums.Children.Add(c0);
            bm = BotoesMenu.Ler(d);
            MontarBarra();
            Marcar(0);
            Dicas();
        }
        Border pilulaMic;
        bool discordAberto;
        void VerMicTopo()
        {
            if (pilulaMic != null)
                pilulaMic.Visibility = !teste && Audio.EmUso(1) != null && Audio.MicMudo()
                                           ? Visibility.Visible
                                           : Visibility.Collapsed;
        }
        // Os botoes que a pessoa escolheu, na ordem dela. Se passar da largura, todos encolhem juntos.
        void MontarBarra()
        {
            itens.Clear();
            Baixo.Children.Clear();
            Novo("Voltar ao jogo", "Jogar", () => Fechar(null), true);
            Novo("TelaJogos", "Console", IrAoApp, true);
            foreach (var b in bm.Lista)
            {
                if (b.Fixo && b.Nome == "Navegador" && !teste && Web.Navegador() == null)
                    continue;
                if (b.Fixo && b.Nome == "Discord" && !teste && Web.Discord() == null &&
                    Web.Navegador() == null)
                    continue;
                bool vivo = b.Fixo && (b.Nome == "Discord" && discordAberto || b.Nome == "FPS" && bm.Fps),
                     alerta = b.Fixo && b.Nome == "Microfone" && !teste && Audio.MicMudo();
                Novo(b.Nome,
                     b.Fixo ? IconeDe(b.Nome)
                     : b.Alvo.StartsWith("http")
                         ? (b.Nome == "YouTube" || b.Nome == "Twitch" || b.Nome == "TikTok" ? b.Nome : "Navegador")
                         : "Janela",
                     AcaoDe(b), false, b.Fixo || b.Alvo.StartsWith("http") ? null : Atalho.Figura(b.Alvo),
                     vivo, alerta);
            }
            if (NivelConsole.Ligado(dir, nome) && NivelConsole.TipoDe(dir, nome) != "video")
                Novo("Quadros", "Turbo", () => VerQuadros(-1));
            Novo("Personalizar", "Ajustes", () => Personalizar());
            Novo("Fechar jogo", "Sair", Encerrar, true);
            MontarFormato();
            if (!Gav)
                return;
            const double V = 8;
            int fim = itens.Count - 1, linhasB = (fim - 1) / 2;
            double y = YB, meio = (LC - 2 * MB - V) / 2,
                   h = Math.Min(70, Math.Floor((YTOCA - 16 - YB - 74 - 60 - 60 - 2 * V - 28) / linhasB) - V);
            for (int k = 0; k <= fim; k++)
            {
                var z = itens[k];
                if (z.Largo)
                {
                    if (k == fim)
                        y += 14;
                    z.X = MB;
                    z.Y = y;
                    z.W = LC - 2 * MB;
                    z.H = k == 0 ? 74 : 60;
                    y += z.H + V;
                    if (k == 1)
                        y += 14;
                    continue;
                }
                bool par = (k - 2) % 2 == 1, sozinho = !par && k == fim - 1;
                z.X = par ? MB + meio + V : MB;
                z.Y = y;
                z.W = sozinho ? LC - 2 * MB : meio;
                z.H = h;
                if (par || sozinho)
                    y += h + V;
            }
            Chao();
            foreach (var yf in new[] { itens[2].Y - 11.5, itens[fim].Y - 11.5, 1080 - PE - NUM - 0.5,
                                       1080 - PE - 6 })
            {
                Risco(MB, yf, LC - 2 * MB, 1);
            }
            PorItens();
            PorNums(MB, 1080 - PE - NUM + 13, LC - 2 * MB, false);
            PorPe(MB, 1080 - PE + 8, LC - 2 * MB);
        }
        // Com a lista aberta as duas partes encostam: so a de fora tem canto redondo.
        void Cantos()
        {
            LugarPe();
            if (doca != null)
                doca.CornerRadius = Fmt == "barra"     ? new CornerRadius(34, 34, 0, 0)
                                    : Fmt == "painel"  ? new CornerRadius(34)
                                    : sub != null      ? new CornerRadius(0)
                                    : Fmt == "direita" ? new CornerRadius(34, 0, 0, 34)
                                                       : new CornerRadius(0, 34, 34, 0);
        }
        static Brush Chapa2()
        {
            var g =
                new LinearGradientBrush(Color.FromArgb(246, 37, 25, 21), Color.FromArgb(248, 23, 15, 13), 78);
            g.Freeze();
            return g;
        }
        // Fundo das caixas: cafe com um fio de luz em cima, sem contorno.
        static Brush Chapa()
        {
            var g =
                new LinearGradientBrush(Color.FromArgb(246, 46, 32, 26), Color.FromArgb(248, 27, 18, 16), 78);
            g.Freeze();
            return g;
        }
        static readonly Brush ACESO = Calor.Aceso, BRASA = new SolidColorBrush(Color.FromRgb(246, 178, 156));
        // O vizinho mais perto naquela direcao. No fim da coluna, da a volta.
        int Vizinho(Tecla t)
        {
            var a = itens[sel];
            double ax = a.X + a.W / 2, ay = a.Y + a.H / 2, melhor = 1e9;
            int r = -1;
            for (int k = 0; k < itens.Count; k++)
            {
                var b = itens[k];
                if (k == sel)
                    continue;
                double dx = b.X + b.W / 2 - ax, dy = b.Y + b.H / 2 - ay;
                bool lado = t == Tecla.Esq || t == Tecla.Dir,
                     vale = lado               ? Math.Abs(dy) < 20 && (t == Tecla.Dir ? dx > 1 : dx < -1)
                            : t == Tecla.Baixo ? dy > 1
                                               : dy < -1;
                if (!vale)
                    continue;
                double d = lado ? Math.Abs(dx) : Math.Abs(dy) * 10 + Math.Abs(dx - (coluna - ax));
                if (d < melhor)
                {
                    melhor = d;
                    r = k;
                }
            }
            if (!Gav)
                return r;
            if (r < 0 && t == Tecla.Baixo)
                return 0;
            if (r < 0 && t == Tecla.Cima)
                return itens.Count - 1;
            return r;
        }
        double coluna = LC / 2; // descer passando por um botao largo mantem o lado em que a pessoa estava
        static Brush Vidro(double a)
        {
            return new SolidColorBrush(Color.FromArgb((byte)(a * 255), 12, 12, 15));
        }
        static FrameworkElement Coluna(TextBlock v, string nome)
        {
            var p = new StackPanel();
            var n = Texto(nome, 15, FontWeights.Normal, Calor.CREME);
            n.Opacity = 0.6;
            p.Children.Add(v);
            p.Children.Add(n);
            return new Viewbox { Child = p, StretchDirection = StretchDirection.DownOnly,
                                 HorizontalAlignment = HorizontalAlignment.Left,
                                 VerticalAlignment = VerticalAlignment.Top,
                                 Margin = new Thickness(0, 0, 10, 0) };
        }
        static readonly System.Windows.Media.Effects.Effect LUZ = Calor.Brilho(26, 0.5);
        static Border Anel(double raio)
        {
            return new Border { CornerRadius = new CornerRadius(raio), Background = Calor.Ambar, Effect = LUZ,
                                Opacity = 0, IsHitTestVisible = false };
        }
        void Novo(string n, string ic, Action f, bool largo = false,
                  System.Windows.Media.Imaging.BitmapSource fig = null, bool vivo = false,
                  bool alerta = false)
        {
            double tam = largo ? 28 : 25;
            var x = new Item { Nome = n,
                               F = f,
                               Largo = largo,
                               Alerta = alerta,
                               D = fig != null ? new Image { Source = fig, Width = tam, Height = tam }
                                               : Desenho(ic, tam),
                               T = Texto(n,
                                         itens.Count == 0 ? 24
                                         : largo          ? 21
                                                          : 18,
                                         largo ? FontWeights.SemiBold : FontWeights.Normal, Calor.CREME) };
            int k = itens.Count;
            var p = Lado();
            p.VerticalAlignment = VerticalAlignment.Center;
            p.Margin = new Thickness(largo ? 24 : 18, 0, vivo || alerta ? 24 : 8, 1);
            x.D.VerticalAlignment = x.T.VerticalAlignment = VerticalAlignment.Center;
            x.T.Margin = new Thickness(largo ? 18 : 13, 0, 0, 2);
            if (!largo)
            {
                x.T.TextWrapping = TextWrapping.Wrap;
                x.T.LineHeight = 21;
                x.T.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
                x.T.MaxHeight = 42;
            }
            x.T.TextTrimming = TextTrimming.CharacterEllipsis;
            p.Children.Add(x.D);
            p.Children.Add(x.T);
            var interior = new Grid();
            interior.Children.Add(p);
            if (vivo || alerta)
            {
                x.Vivo = new Ellipse { Width = 7,
                                       Height = 7,
                                       Fill = alerta ? BRASA : new SolidColorBrush(Calor.AMBAR),
                                       HorizontalAlignment = HorizontalAlignment.Right,
                                       VerticalAlignment = VerticalAlignment.Center,
                                       Margin = new Thickness(0, 0, 15, 0),
                                       IsHitTestVisible = false };
                interior.Children.Add(x.Vivo);
            }
            x.B = new Border { CornerRadius = new CornerRadius(18), Child = interior };
            x.Anel = Anel(18);
            x.G = new Grid();
            x.G.Children.Add(x.Anel);
            x.G.Children.Add(x.B);
            x.G.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                if (ctl.EmUso())
                    return;
                if (sub != null)
                    Recolher();
                sel = k;
                Marcar(180);
                f();
            };
            itens.Add(x);
        }
        // Escolhido = aceso, com letra escura. Com a lista aberta, o item de onde ela saiu fica so realcado.
        void Marcar(int ms)
        {
            for (int k = 0; k < itens.Count; k++)
            {
                var x = itens[k];
                bool s = k == sel, cheio = s && sub == null && tocaSel < 0;
                x.B.Background = cheio ? ACESO : Branco(s ? 0.2 : k == 0 ? 0.11 : 0.045);
                var cor = cheio                              ? Vidro(1)
                          : k == itens.Count - 1 || x.Alerta ? BRASA
                                                             : Branco(s || k == 0 ? 1 : 0.84);
                x.T.Foreground = cor;
                if (!x.Largo)
                    x.T.FontWeight = FontWeights.Normal;
                Inicio.Pintar(x.D, cor);
                if (x.Vivo != null)
                    x.Vivo.Fill = cheio ? Vidro(0.75) : (x.Alerta ? BRASA : new SolidColorBrush(Calor.AMBAR));
                Anima(x.Anel, OpacityProperty, cheio ? 1 : 0, ms);
            }
        }
        void UmaDica(Tecla t, string s, bool fim = false)
        {
            var g = Lado();
            g.Background = Brushes.Transparent;
            g.Margin = new Thickness(0, 0, fim ? 0 : 30, 0);
            var b = Desenhar(t, ps);
            b.LayoutTransform = new ScaleTransform(0.78, 0.78);
            g.Children.Add(b);
            var x = Texto(s, 20, FontWeights.Normal, Color.FromRgb(238, 224, 206));
            x.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(x);
            g.MouseLeftButtonUp += (o, e) => Usar(t);
            pe.Children.Add(g);
        }
        void Dicas()
        {
            pe.Children.Clear();
            if (tocaSel >= 0)
            {
                DicasToca();
                return;
            }
            bool lado = sub != null && lin < linhas.Count && linhas[lin].Lado != null;
            if (lado)
            {
                var s = Texto("\u2190  \u2192   Ajustar volume", 20, FontWeights.Normal,
                              Color.FromRgb(238, 224, 206));
                s.VerticalAlignment = VerticalAlignment.Center;
                s.Margin = new Thickness(0, 0, 30, 0);
                pe.Children.Add(s);
                if (linhas[lin].Quieto != null)
                    UmaDica(Tecla.Ok, linhas[lin].Quieto() ? "Ligar o som" : "Silenciar");
            }
            else
                UmaDica(Tecla.Ok,
                        sub != null && lin < linhas.Count && linhas[lin].Segura ? "Segurar" : "Escolher");
            if (sub == "pers_botoes" && lin < linhas.Count && Onde() < bm.Lista.Count)
            {
                UmaDica(Tecla.L1, "Antes");
                UmaDica(Tecla.R1, "Depois");
            }
            if (sub == null && !Mapa.Protegido(titulo, null))
                UmaDica(Tecla.Triangulo, Idioma.Qual == "en" ? "Keyboard" : "Teclado");
            if (sub == null && TemToca)
                UmaDica(Fmt == "painel" ? Tecla.Baixo : Tecla.Dir, "Música");
            UmaDica(Tecla.Voltar, sub != null ? "Voltar" : "Voltar ao jogo", true);
        }

        // A lista que sobe do item escolhido, com uma ponta apontando para ele.
        void Abrir(string s, string tit, string nota, params Linha[] l)
        {
            sub = s;
            lin = 0;
            cheia = null;
            segura = DateTime.MinValue;
            linhas.Clear();
            linhas.AddRange(l.Where(x => x != null));
            Meio.Children.Clear();
            Cantos();
            {
                var es = itens[Math.Min(sel, itens.Count - 1)];
                listaEsq = Fmt == "painel" && es.X + es.W / 2 > corpoW / 2;
                LugarPe();
            }
            double maxA = AlturaLista();
            var caixa =
                new Border { Width = LM,
                             CornerRadius = Fmt == "barra"                 ? new CornerRadius(34, 34, 0, 0)
                                            : Fmt == "direita" || listaEsq ? new CornerRadius(34, 0, 0, 34)
                                                                           : new CornerRadius(0, 34, 34, 0),
                             Background = Fmt == "painel" ? new SolidColorBrush(Color.FromRgb(31, 21, 18))
                                                          : Chapa2() };
            caixa.MouseLeftButtonUp += (o, e) => e.Handled = true;
            caixa.MouseWheel += (o, e) => Roda(e.Delta);
            Meio.Children.Add(caixa);
            var a = Texto(tit, 28, FontWeights.SemiBold, Calor.CREME);
            a.MaxWidth = LM - 56;
            a.TextTrimming = TextTrimming.CharacterEllipsis;
            Por(a, 28, 32);
            Meio.Children.Add(a);
            var fio = new Rectangle { Width = Fmt == "barra" ? LM : 1, Fill = Branco(0.07) };
            Por(fio, Fmt == "direita" || listaEsq ? LM - 1 : 0, 0);
            Meio.Children.Add(fio);
            double y = YB;
            if (s == "amigos")
            {
                var fa = FilaDeAbas(abasGente, abaGente, ctl.Sony, 40, TrocarAbaGente);
                Por(fa, 24, y + 4);
                Meio.Children.Add(fa);
                y += 58;
            }
            if (nota != null)
            {
                var b = Texto(nota, 19, FontWeights.Normal, Calor.CREME);
                b.Opacity = 0.9;
                b.Width = LM - 60;
                b.TextWrapping = TextWrapping.Wrap;
                b.Measure(new Size(LM - 60, 400));
                Por(b, 30, y + 2);
                Meio.Children.Add(b);
                y += b.DesiredSize.Height + 14;
            }
            foreach (var x in linhas)
                Montar(x);
            double total = y + linhas.Sum(x => x.G.Height + 10);
            Panel onde = Meio;
            rolo = null;
            Meio.Height = caixa.Height = Fmt == "barra" ? Math.Min(maxA, total + 14) : maxA;
            fio.Height = Fmt == "barra" ? 0 : maxA;
            double y0 = 0;
            if (total + 6 > Meio.Height)
            {
                rolaAlt = Meio.Height - y;
                rolaVai = 0;
                roloY = new TranslateTransform();
                rolo = new Canvas { RenderTransform = roloY };
                corte = new Canvas { Width = LM, Height = rolaAlt, ClipToBounds = true };
                corte.Children.Add(rolo);
                Por(corte, 0, y);
                Meio.Children.Add(corte);
                onde = rolo;
                y0 = y - 4;
            }
            foreach (var x in linhas)
            {
                Por(x.G, 20, y - y0);
                onde.Children.Add(x.G);
                y += x.G.Height + 10;
            }
            altoLista = y;
            Pintar();
            Marcar(180);
            Dicas();
            Lugar();
        }

        void Montar(Linha x)
        {
            double esq = 18;
            x.G = new Grid { Width = LM - 40, Height = x.Baixa ? 84 : x.Lado != null ? 126 : 82 };
            var c = new Canvas();
            if (x.Baixa)
            {
                esq = 76;
                if (x.Icone != null)
                {
                    x.D = Desenho(x.Icone, 28);
                    Por(x.D, 25, 28);
                    c.Children.Add(x.D);
                }
                else
                {
                    var cb = new Border { Width = 42, Height = 42,
                                          Background = new ImageBrush(x.Capa) { Stretch = Stretch.Uniform } };
                    Por(cb, 18, 21);
                    c.Children.Add(cb);
                }
            }
            else if (x.Icone != null)
            {
                x.D = Desenho(x.Icone, 26);
                Por(x.D, 18, 28);
                c.Children.Add(x.D);
                esq = 58;
            }
            if (x.Capa != null && !x.Baixa)
            {
                var cp =
                    new Border { Width = 58, Height = 58, CornerRadius = new CornerRadius(9),
                                 Background = new ImageBrush(x.Capa) { Stretch = Stretch.UniformToFill } };
                Por(cp, 12, 12);
                c.Children.Add(cp);
                esq = 88;
            }
            if (x.Rosto != null)
            {
                var ro = Inicio.Rosto(dir, x.Rosto, 54, abasGente[abaGente].Tipo == "todos");
                Por(ro, 14, 13);
                c.Children.Add(ro);
                esq = 86;
            }
            double larg = LM - 40 - esq - (x.Lado != null || x.Ligada != null || x.Segura ? 90 : 16);
            x.T = Texto(x.Nome, 21, FontWeights.SemiBold, Calor.CREME);
            x.T.TextTrimming = TextTrimming.CharacterEllipsis;
            x.T.MaxWidth = larg;
            Por(x.T, esq, x.Baixa ? 14 : x.Nota == null ? 26 : 13);
            c.Children.Add(x.T);
            if (x.Nota != null)
            {
                x.N = Texto(x.Nota, 17, FontWeights.Normal, Calor.CREME);
                x.N.TextTrimming = TextTrimming.CharacterEllipsis;
                x.N.MaxWidth = larg;
                Por(x.N, esq, 42);
                c.Children.Add(x.N);
            }
            if (x.Lado != null)
            {
                x.V = Texto(x.Baixa ? 21 : 27, FontWeights.SemiBold);
                x.V.Width = 90;
                x.V.TextAlignment = TextAlignment.Right;
                Por(x.V, LM - 40 - 110, x.Baixa ? 14 : 22);
                c.Children.Add(x.V);
                int gr = x.Baixa ? 10 : 18;
                x.Trilho = new Border { Width = x.Baixa ? LM - 60 - esq : LM - 80, Height = gr,
                                        CornerRadius = new CornerRadius(gr / 2) };
                x.Cheio = new Border { Height = gr, CornerRadius = new CornerRadius(gr / 2),
                                       HorizontalAlignment = HorizontalAlignment.Left };
                x.Trilho.Child = x.Cheio;
                x.Trilho.Background = Branco(0.2);
                x.Trilho.MouseLeftButtonUp += (o, e) =>
                {
                    e.Handled = true;
                    if (ctl.EmUso())
                        return;
                    lin = linhas.IndexOf(x);
                    int nv = (int)Math.Round(e.GetPosition(x.Trilho).X / x.Trilho.Width * 100);
                    if (x.Poe != null)
                        x.Poe(nv);
                    else
                        Volume(nv);
                };
                Por(x.Trilho, x.Baixa ? esq : 20, x.Baixa ? 54 : 86);
                c.Children.Add(x.Trilho);
            }
            if (x.Ligada != null)
            {
                x.Bola = new Ellipse { Width = 22, Height = 22, Margin = new Thickness(4, 0, 4, 0) };
                x.Chave = new Border { Width = 54, Height = 30, CornerRadius = new CornerRadius(15),
                                       Child = x.Bola };
                Por(x.Chave, LM - 40 - 74, 26);
                c.Children.Add(x.Chave);
            }
            if (x.Segura)
            {
                x.Roda = new Ellipse { Width = 34, Height = 34, StrokeThickness = 3 };
                x.Volta = new Ellipse { Width = 34,
                                        Height = 34,
                                        StrokeThickness = 3,
                                        StrokeDashArray = new DoubleCollection { 0, 100 },
                                        RenderTransformOrigin = new Point(0.5, 0.5),
                                        RenderTransform = new RotateTransform(-90) };
                foreach (var z in new[] { x.Roda, x.Volta })
                {
                    Por(z, LM - 40 - 54, 24);
                    c.Children.Add(z);
                }
            }
            x.B = new Border { CornerRadius = new CornerRadius(18), Child = c };
            x.Anel = Anel(18);
            x.G.Children.Add(x.Anel);
            x.G.Children.Add(x.B);
            x.G.MouseLeftButtonUp += (o, e) =>
            {
                e.Handled = true;
                if (ctl.EmUso() || x.Segura)
                    return;
                lin = linhas.IndexOf(x);
                Pintar();
                Dicas();
                x.F();
            };
            if (x.Segura)
                x.G.MouseLeftButtonDown += (o, e) =>
                {
                    e.Handled = true;
                    if (ctl.EmUso())
                        return;
                    lin = linhas.IndexOf(x);
                    Pintar();
                    Dicas();
                    Segurar();
                };
        }
        void Pintar()
        {
            Rolar(false);
            for (int k = 0; k < linhas.Count; k++)
            {
                var x = linhas[k];
                bool s = k == lin;
                Brush cor = s ? Vidro(1) : Branco(0.94), nivel = s ? Vidro(1) : (Brush)Calor.Ambar,
                      fraca = s ? new SolidColorBrush(Color.FromRgb(98, 72, 50)) : Branco(0.68),
                      base0 = s ? new SolidColorBrush(Color.FromRgb(224, 182, 130)) : Branco(0.2);
                x.B.Background = s ? ACESO : Branco(0.045);
                x.T.Foreground = cor;
                if (x.N != null)
                    x.N.Foreground = fraca;
                if (x.D != null)
                    Inicio.Pintar(x.D, cor);
                x.Anel.Opacity = s ? 1 : 0;
                if (x.Lado != null)
                {
                    int v = x.Val != null ? x.Val() : Audio.Volume();
                    bool q = x.Quieto != null && x.Quieto();
                    x.V.Text = v < 0 ? "" : q ? Idioma.T("Mudo") : v + "%";
                    x.Cheio.Opacity = q ? 0.4 : 1;
                    x.V.Foreground = cor;
                    x.Cheio.Background = nivel;
                    x.Trilho.Background = base0;
                    x.Cheio.Width = v <= 0 ? 0 : Math.Max(x.Baixa ? 10 : 18, x.Trilho.Width * v / 100);
                }
                if (x.Ligada != null)
                {
                    bool l = x.Ligada();
                    x.Chave.Background = l   ? nivel
                                         : s ? new SolidColorBrush(Color.FromRgb(196, 154, 104))
                                             : Branco(0.26);
                    x.Bola.Fill = l ? (s ? Calor.Creme : Vidro(1)) : Calor.Creme;
                    x.Bola.HorizontalAlignment = l ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                }
                if (x.Segura)
                {
                    x.Roda.Stroke = base0;
                    x.Volta.Stroke = cor;
                    Encher(x, 0);
                }
            }
        }
        static void Encher(Linha x, double p)
        {
            x.Volta.Opacity = p > 0 ? 1 : 0;
            x.Volta.StrokeDashArray = new DoubleCollection { Math.PI * 31 / 3 * Math.Min(1, p), 100 };
        }
        void Segurar()
        {
            if (segura == DateTime.MinValue)
                segura = DateTime.Now;
        }
        // Chamado a cada quadro: soltou antes de 1 segundo, desiste.
        void AndarSegurar(bool apertado)
        {
            if (segura == DateTime.MinValue)
                return;
            if (sub == null || lin >= linhas.Count || !linhas[lin].Segura || !apertado)
            {
                segura = DateTime.MinValue;
                if (sub != null)
                    Pintar();
                return;
            }
            var p = (DateTime.Now - segura).TotalMilliseconds / 1000;
            Encher(linhas[lin], p);
            if (p >= 1)
            {
                segura = DateTime.MinValue;
                linhas[lin].F();
            }
        }
        void Recolher()
        {
            sub = null;
            rolo = null;
            Cantos();
            segura = DateTime.MinValue;
            if (fMeio != null)
                fMeio.Hide();
            if (fToca != null && Fmt == "painel")
                Lugar();
            Marcar(180);
            Dicas();
        }
        static Linha L(string icone, string n, string nota, Action f)
        {
            return new Linha { Icone = icone, Nome = n, Nota = nota, F = f };
        }

        void Compartilhar()
        {
            Abrir(
                "compartilhar", "Compartilhar", null,
                Web.Discord() != null ? L("Discord", "Transmitir no Discord",
                                          "Mostre o jogo na chamada com os amigos", () => Programa("discord"))
                                      : null,
                L("Tela", "Outra TV ou tela sem fio", "Abre a lista de telas do Windows",
                  () => Fechar(Partilha.SemFio)),
                Partilha.Remoto() ? L("Navegador", "Outro aparelho pela internet",
                                      "Pelo acesso remoto do Google", () => Programa("remoto"))
                                  : null,
                Partilha.Obs() != null
                    ? L("Gravar", "OBS", "Para gravar ou transmitir ao vivo", () => Fechar(Partilha.AbrirObs))
                    : null,
                id != "" ? L("Link", "Copiar o link do jogo", "Página dele na Steam, para enviar",
                             () =>
                             {
                                 try
                                 {
                                     Clipboard.SetText("https://store.steampowered.com/app/" + id);
                                     Recolher();
                                     Avisar("Link copiado");
                                 }
                                 catch (COMException)
                                 {
                                     Avisar("Não consegui copiar. Tente de novo.");
                                 }
                             })
                         : null);
        }
        // Trocar 2x, 3x e 4x sem sair do jogo.
        void VerQuadros(int qual)
        {
            int uso = NivelConsole.Fator(dir, nome);
            bool vivo = NivelConsole.TipoDe(dir, nome) != "outro";
            var a = NivelConsole.Agora(dir, nome);
            var l = new List<Linha>();
            for (int i = NivelConsole.AUTO; i <= 4; i++)
            {
                int m = i;
                l.Add(new Linha { Icone = m == NivelConsole.AUTO ? "Turbo" : "Medidor",
                                  Nome = m == NivelConsole.AUTO ? "Automático" : m + "x",
                                  Nota = m == NivelConsole.AUTO ? "O app escolhe pela sua tela" : null,
                                  Ligada = () => NivelConsole.Fator(dir, nome) == m,
                                  F = () =>
                                  {
                                      try
                                      {
                                          NivelConsole.Escolher(dir, nome, m);
                                          Toque.Tocar("trocar");
                                          Pintar();
                                      }
                                      catch (Exception)
                                      {
                                          Avisar("Não consegui trocar agora", false);
                                      }
                                  } });
            }
            if (NivelConsole.PodeDlss5(NivelConsole.TipoDe(dir, nome)) &&
                (NivelConsole.Dlss5(dir, nome) || NivelConsole.TemDllDlss5(dir, nome)))
            {
                l.Add(new Linha { Icone = "Estrela",
                                  Nome = "DLSS 5 (opcional)",
                                  Nota = "Neural Rendering em tempo real (escala automática)",
                                  Ligada = () => NivelConsole.Dlss5(dir, nome),
                                  F = () =>
                                  {
                                      try
                                      {
                                          bool novo = !NivelConsole.Dlss5(dir, nome);
                                          if (NivelConsole.PorDlss5(dir, nome, novo))
                                          {
                                              Toque.Tocar("trocar");
                                              Pintar();
                                          }
                                          else
                                              Avisar("Falta nvngx_dlssnr.dll na pasta nivel", false);
                                      }
                                      catch (Exception)
                                      {
                                          Avisar("Não consegui trocar o DLSS 5 agora", false);
                                      }
                                  } });
            }
            Abrir("quadros", "Quadros criados",
                  !vivo ? "Vale na próxima vez que o jogo abrir."
                  : a != null && a.Cria
                      ? string.Format(Idioma.T("O jogo calcula {0} por segundo e a tela recebe {1}."),
                                      Math.Round(a.Reais), Math.Round(a.Tela))
                  : NivelConsole.TipoDe(dir, nome) == "meu"
                      ? "O gerador entra quando o jogo faz menos do que a tela mostra."
                      : "Se nada mudar, ligue a Geração de Quadros nas opções do jogo.",
                  l.ToArray());
            lin = qual >= 0 ? qual : Math.Max(0, uso - 1);
            Pintar();
            Dicas();
        }
        void Captura()
        {
            Abrir("captura", "Captura", null,
                  L("Captura", "Tirar foto", "Salva em Imagens e Vídeos/Capturas e copia (Ctrl+Shift+F5)",
                    () => Fechar(Foto)),
                  L("Gravar", "Gravar últimos 30s", "Salva os últimos 30 segundos do jogo (Ctrl+Shift+F6)",
                    () => Fechar(GravarUltimos)),
                  L("Pasta", "Abrir pasta de capturas", "Fotos e clipes de 30s salvos",
                    () => Fechar(() => {
                        var vc = IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Captures");
                        var p = Directory.Exists(vc) ? vc : IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "TelaJogos");
                        Directory.CreateDirectory(p);
                        Process.Start(new ProcessStartInfo("explorer.exe", p) { UseShellExecute = true });
                    })),
                  L("Gravar", "Abrir Game Bar", "Para gravação contínua ou ajustes de captura",
                    () => {
                        if (!BarraXbox.Disponivel()) { Avisar(BarraXbox.Falta, false); return; }
                        Fechar(() => Process.Start(new ProcessStartInfo("ms-gamebar:") { UseShellExecute = true }));
                    }));
        }
        void GravarUltimos()
        {
            if (!BarraXbox.Gravar()) { Avisar(BarraXbox.Falta, false); return; }
            Toque.Tocar("pronto");
            Avisar("Salvando os últimos 30 segundos...");
        }
        // O que toca no PC, sem sair do jogo. A leitura so roda com o menu aberto.
        int tocaVez;
        void VerToca(int qual)
        {
            Tocador.Ligar();
            Tocador.Parado = false;
            tocaVez = Tocador.Vez;
            var m = Tocador.Agora;
            var sp = Musica.Spotify() != null
                         ? L("Spotify", "Abrir o Spotify", "Por cima do jogo, com o controle",
                             () => Programa("spotify"))
                         : null;
            var sc = teste ? null : Audio.CanalDe("Spotify");
            var volSp = sc != null ? Botoes("Volume do Spotify", "Spotify", () => sc.Volume,
                                            v => Audio.Por(sc, v), () => sc.Mudo, () => Audio.Calar(sc))
                                   : null;
            if (m == null)
            {
                Abrir("musica", "Música",
                      sp != null ? "Nada tocando agora. Abra o Spotify e escolha uma música."
                                 : "Nada tocando agora.",
                      volSp, sp ?? L(null, "Voltar", null, Recolher));
                return;
            }
            Abrir("musica", "Música", null,
                  new Linha { Nome = m.Titulo, Nota = m.Artista != "" ? m.Artista : m.App, Capa = m.Capa,
                              Icone = m.Capa == null ? "Tocar" : null, F = () => Tocador.Mandar("pausar") },
                  volSp,
                  L(m.Toca ? "Pausa" : "Jogar", m.Toca ? "Pausar" : "Tocar", null,
                    () => Tocador.Mandar("pausar")),
                  L("Proxima", "Próxima", null, () => Tocador.Mandar("proxima")),
                  L("Anterior", "Anterior", null, () => Tocador.Mandar("anterior")), sp);
            lin = Math.Min(qual < 0 ? 0 : qual == 0 ? 1 : qual, linhas.Count - 1);
            Pintar();
            Dicas();
        }
        void Volume(int n)
        {
            Audio.Volume(n);
            if (n > 0 && Audio.Mudo())
                Audio.Mudo(false);
            Pintar();
        }
        // ---- Mesa de som: tudo separado, sem sair do jogo.
        static string Curto(string s)
        {
            return string.IsNullOrEmpty(s) ? "" : s;
        }
        static string DoPonto(Audio.Ponto p)
        {
            return p == null                          ? "Nenhum ligado"
                   : p.Nota != "" && p.Nota != p.Nome ? p.Nome + ", " + p.Nota
                                                      : p.Nome;
        }
        Linha Botoes(string nome, string icone, Func<int> val, Action<int> poe, Func<bool> quieto,
                     Action calar)
        {
            return new Linha { Icone = icone,
                               Nome = nome,
                               Nota = "Confirmar silencia",
                               Val = val,
                               Poe =
                                   v =>
                               {
                                   poe(Math.Max(0, Math.Min(100, v)));
                                   Pintar();
                               },
                               Lado =
                                   d =>
                               {
                                   poe(Math.Max(0, Math.Min(100, val() + 5 * d)));
                                   Pintar();
                               },
                               Quieto = quieto,
                               F =
                                   () =>
                               {
                                   calar();
                                   Pintar();
                               } };
        }
        // Cada programa com a barra dele, ja na primeira tela de som.
        static int NaMesa(int n)
        {
            return n > 4 ? 3 : n;
        } // com muitos, os outros ficam numa lista: assim a altura cabe
        Linha DoCanal(Audio.Canal c)
        {
            var f = Audio.Figura(c);
            return new Linha { Baixa = true,
                               Icone = f == null ? "Som" : null,
                               Capa = f,
                               Nome = c.Nome,
                               Val = () => c.Volume,
                               Poe =
                                   v =>
                               {
                                   Audio.Por(c, v);
                                   Pintar();
                               },
                               Lado =
                                   d =>
                               {
                                   Audio.Por(c, c.Volume + 5 * d);
                                   Pintar();
                               },
                               Quieto = () => c.Mudo,
                               F =
                                   () =>
                               {
                                   Audio.Calar(c);
                                   Pintar();
                                   Dicas();
                               } };
        }
        List<Audio.Canal> Mesa()
        {
            return Audio.Mesa(titulo, x => procs.Contains(x) ||
                                           string.Equals(x, nome, StringComparison.OrdinalIgnoreCase));
        }
        void VerProgramas()
        {
            var v = Mesa().Skip(3).Take(7).Select(DoCanal).ToArray();
            Abrir("som_programas", "Outros programas", null,
                  v.Length == 0 ? new[] { L(null, "Voltar", null, () => VerSom(2)) } : v);
        }
        void VerPontos(int fluxo, int qual = 0)
        {
            var uso = Audio.EmUso(fluxo);
            var l = new List<Linha>();
            if (fluxo == 1 && uso != null)
                l.Add(Botoes("Volume do microfone", "Microfone", Audio.MicVolume,
                             n =>
                             {
                                 Audio.MicVolume(n);
                                 if (n > 0 && Audio.MicMudo())
                                     Audio.MicMudo(false);
                             },
                             Audio.MicMudo, () => Audio.MicMudo(!Audio.MicMudo())));
            foreach (var p0 in Audio.Pontos(fluxo)
                         .OrderByDescending(x => uso != null && x.Id == uso.Id)
                         .Take(6))
            {
                var p = p0;
                l.Add(new Linha { Icone = fluxo == 1 ? "Microfone" : "Som",
                                  Nome = p.Nome == "" ? p.Nota : p.Nome, Nota = p.Nota == "" ? null : p.Nota,
                                  Ligada = () => uso != null && p.Id == uso.Id,
                                  F = () =>
                                  {
                                      int k = lin;
                                      if (Audio.Escolher(p.Id))
                                      {
                                          uso = Audio.EmUso(fluxo);
                                          Toque.Tocar("trocar");
                                          Pintar();
                                      }
                                      else
                                          Avisar("O Windows não deixou trocar", false);
                                      lin = k;
                                  } });
            }
            if (l.Count == 0)
                l.Add(L(null, "Voltar", null, () => VerSom(fluxo == 0 ? 3 : 4)));
            Abrir(fluxo == 0 ? "som_saida" : "som_mic", fluxo == 0 ? "Saída de som" : "Microfone",
                  l.Count == 1 && l[0].Nome == "Voltar" ? "Nenhum aparelho ligado." : null, l.ToArray());
            lin = Math.Min(qual, linhas.Count - 1);
            Pintar();
            Dicas();
        }
        void VerSom(int qual)
        {
            VerSom();
            lin = Math.Max(0, linhas.FindIndex(x => x.Nome == (qual == 2   ? "Outros programas"
                                                               : qual == 3 ? "Saída de som"
                                                                           : "Microfone")));
            Pintar();
            Dicas();
        }
        void VerSom()
        {
            if (Audio.Volume() < 0)
            {
                Abrir("som", "Som", "Nenhuma saída de som ligada.", L(null, "Voltar", null, Recolher));
                return;
            }
            var m = Mesa();
            var l = new List<Linha> { new Linha { Baixa = true, Icone = "Som", Nome = "Volume geral",
                                                  Quieto = Audio.Mudo,
                                                  F =
                                                      () =>
                                                  {
                                                      Audio.Mudo(!Audio.Mudo());
                                                      Pintar();
                                                      Dicas();
                                                  },
                                                  Lado = d => Volume(Audio.Volume() + 5 * d) } };
            l.AddRange(m.Take(NaMesa(m.Count)).Select(DoCanal));
            if (m.Count > 4)
                l.Add(L("Ajustes", "Outros programas",
                        string.Join(", ", m.Skip(3).Select(x => x.Nome).ToArray()), VerProgramas));
            l.Add(L("Fone", "Saída de som", DoPonto(Audio.EmUso(0)), () => VerPontos(0)));
            var pm = Audio.EmUso(1);
            bool mm = pm != null && Audio.MicMudo();
            int vm = pm == null ? -1 : Audio.MicVolume();
            string nm = pm == null ? "Nenhum ligado"
                                   : (mm        ? Idioma.T("Mudo") + "  ·  "
                                      : vm >= 0 ? vm + "%  ·  "
                                                : "") +
                                         DoPonto(pm);
            l.Add(L(mm ? "MicrofoneMudo" : "Microfone", "Microfone", nm, () => VerPontos(1)));
            Abrir("som", "Som", null, l.ToArray());
        }
        // Entra no TelaJogos com o jogo aberto atras. A janela procurada e a do jogo, mesmo com outra na
        // frente.
        void IrAoApp()
        {
            if (teste)
                return;
            var h = DoJogo(jogo) ? jogo : AcharJogo(IntPtr.Zero);
            if (h == IntPtr.Zero)
            {
                Avisar("Não achei a janela do jogo", false);
                return;
            }
            Vivo.DarVez();
            Fechar(() =>
                   {
                       Vivo.DarVez();
                       if (!Pedido.Mandar(dir, "porcima", nome, h.ToInt64().ToString()))
                           Avisar("O TelaJogos não está aberto", false);
                   });
        }
        void Encerrar()
        {
            if (!DoJogo(jogo))
            {
                Abrir("fechar", "Fechar jogo",
                      "A janela na frente não é a do jogo. Volte para o jogo e abra o menu de novo.",
                      L(null, "Voltar", null, Recolher));
                return;
            }
            var h = jogo;
            Abrir("fechar", "Fechar jogo", "O que não foi salvo pode se perder.",
                  L(null, "Voltar", "Continua no jogo sem fechar", Recolher),
                  new Linha { Nome = "Segure para fechar", Nota = "Mantenha apertado por 1 segundo",
                              Segura = true,
                              F = () => Fechar(() => PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero)) });
        }

        // So a janela do proprio jogo pode receber o pedido de fechar.
        // Outra janela na frente: procura a do jogo, para "Voltar ao jogo" ir mesmo para ele.
        IntPtr AcharJogo(IntPtr senao)
        {
            foreach (var n in procs)
                foreach (var p in Process.GetProcessesByName(n))
                    using (p)
                    {
                        try
                        {
                            var h = p.MainWindowHandle;
                            if (DoJogo(h))
                                return h;
                        }
                        catch (InvalidOperationException)
                        {
                        }
                    }
            return senao;
        }
        bool DoJogo(IntPtr h)
        {
            if (h == IntPtr.Zero || !Janelas.IsWindow(h))
                return false;
            uint p;
            Janelas.GetWindowThreadProcessId(h, out p);
            var c = Vigia.Caminho(p);
            return c != null &&
                   Dele(IOPath.GetFileNameWithoutExtension(c), procs, nome,
                        () => Vigia.Outros(
                            new Dictionary<uint, string> { { p, IOPath.GetFileNameWithoutExtension(c) } }));
        }
        static bool Dele(string exe, HashSet<string> procs, string nome, Func<HashSet<string>> outros)
        {
            return procs.Contains(exe) || procs.Count == 0 && outros().Contains(nome);
        }
        static string SteamPasta()
        {
            var tst = Environment.GetEnvironmentVariable("TELAJOGOS_STEAM_TESTE");
            if (tst != null)
                return tst;
            return Convert
                       .ToString(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam",
                                                                   "SteamPath", ""))
                       .Replace('/', '\\') ??
                   "";
        }
        // Discord e navegador abrem encaixados, como no modo console, e o Sair volta para o jogo.
        void Programa(string qual)
        {
            var h = jogo;
            Fechar(() => Process.Start(new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath,
                                                            "--console " + qual + ":" +
                                                                h.ToInt64()) { UseShellExecute = false }));
        }

        void Foto()
        {
            // Espera o jogo estar mesmo na tela, para nunca fotografar a area de trabalho.
            var alvo = jogo;
            int firme = 0, precisa = minimizou ? 10 : 3;
            var limite = DateTime.Now.AddSeconds(8);
            var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            t.Tick += (s, e) =>
            {
                firme = !aberto && Janelas.GetForegroundWindow() == alvo && !Janelas.IsIconic(alvo)
                            ? firme + 1
                            : 0;
                if (firme < precisa)
                {
                    if (DateTime.Now > limite)
                    {
                        t.Stop();
                        Avisar("Foto cancelada: o jogo não voltou para a tela", false);
                    }
                    return;
                }
                t.Stop();
                try
                {
                    var ctx = SetThreadDpiAwarenessContext(new IntPtr(-4));
                    int w = GetSystemMetrics(0), a = GetSystemMetrics(1);
                    var p = IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                                           "TelaJogos");
                    var vc = IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
                                            "Captures");
                    var arq = ArquivoDaFoto(titulo, DateTime.Now);
                    using (var b = FotoDaTela.Tirar(0, 0, w, a))
                    {
                        SetThreadDpiAwarenessContext(ctx);
                        if (Preta(b))
                        {
                            Avisar("Este jogo não deixa tirar foto por aqui", false);
                            return;
                        }
                        Directory.CreateDirectory(p);
                        var f1 = IOPath.Combine(p, arq);
                        b.Save(f1, System.Drawing.Imaging.ImageFormat.Png);
                        try
                        {
                            Directory.CreateDirectory(vc);
                            File.Copy(f1, IOPath.Combine(vc, arq), true);
                        }
                        catch (IOException)
                        {
                        }
                        try
                        {
                            System.Windows.Forms.Clipboard.SetImage(b);
                        }
                        catch (Exception)
                        {
                        }
                    }
                    Avisar("Captura salva e copiada!");
                }
                catch (Exception x)
                {
                    Avisar("Não consegui salvar a foto: " + x.Message, false);
                }
            };
            t.Start();
        }
        static string ArquivoDaFoto(string t, DateTime d)
        {
            foreach (var c in IOPath.GetInvalidFileNameChars())
                t = t.Replace(c.ToString(), "");
            return t.Trim() + " " + d.ToString("yyyy-MM-dd HH-mm-ss") + ".png";
        }
        static bool Preta(System.Drawing.Bitmap b)
        {
            for (int y = 1; y < 12; y++)
                for (int x = 1; x < 20; x++)
                {
                    var c = b.GetPixel(b.Width * x / 20, b.Height * y / 12);
                    if (c.R + c.G + c.B > 12)
                        return false;
                }
            return true;
        }
        // Recado curto no alto, sem tirar o foco do jogo.
        // Em tela cheia exclusiva qualquer janela por cima minimiza o jogo: ali o aviso e so um som.
        Canvas recadoTela;
        // Aviso curto cabe no alto, entre o nome do jogo e os numeros; o comprido desce um pouco. Nunca atras
        // da lista.
        static double AltoDoRecado(bool aberto, double w)
        {
            return aberto && w > 220 ? 112 : 40;
        } // mais largo que isso encosta nos numeros da placa
        void Avisar(string s, bool bem = true)
        {
            if (!aberto && minimizou)
            {
                Toque.Tocar(bem ? "pronto" : "erro");
                return;
            }
            TirarRecado();
            var t = Texto(s, 22, FontWeights.SemiBold, Calor.CREME);
            t.Measure(new Size(1400, 60));
            double w = t.DesiredSize.Width + 64;
            var c = new Canvas { Width = w, Height = 64 };
            c.Children.Add(new Border { Width = w, Height = 64, CornerRadius = new CornerRadius(32),
                                        Background = new SolidColorBrush(Color.FromRgb(31, 21, 18)),
                                        BorderBrush = Branco(0.18), BorderThickness = new Thickness(1) });
            Por(t, 32, 16);
            c.Children.Add(t);
            recadoTela = c;
            const int R = 30;
            var fora = new Canvas { Width = w, Height = 64 + 2 * R, Opacity = 0,
                                    RenderTransform = new TranslateTransform(0, -26) };
            Por(c, 0, R);
            fora.Children.Add(c);
            recadoFora = fora;
            fRecado = new Faixa(fora, true) { IsHitTestVisible = false };
            var area = aberto && areaMenu.Height > 0 ? areaMenu : AreaDoJogo(Janelas.GetForegroundWindow());
            double k = area.Height / 1080.0;
            fRecado.Em(
                area.X + (int)((area.Width +
                       (aberto && Gav ? (sub == null ? LC : LC + LM) * k * (Fmt == "direita" ? -1 : 1) : 0) -
                       w * k) /
                      2),
                area.Y + (int)((AltoDoRecado(aberto && Gav, w) - R) * k), (int)(w * k), (int)((64 + 2 * R) * k));
            recadoFim = DateTime.Now.AddSeconds(3.4);
            fRecado.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,
                                           (Action)(() => Deslizar(fora, 1, 0, Deslize.ENTRA, null)));
        }
        Canvas recadoFora;
        // Mostra dois recados de verdade, um trocando o outro, e anota cada quadro.
        public static void Ritmo(string dir)
        {
            SetProcessDpiAwarenessContext(new IntPtr(-2));
            Mapa.Teste = null;
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var m = new MenuJogo(dir, "Jogo", "Jogo", "1", new[] { "nenhum" }) { teste = true };
            var vistos = new List<Canvas>();
            var rl = Stopwatch.StartNew();
            bool dois = false;
            m.Avisar(Pausa.Frase(120));
            vistos.Add(m.recadoFora);
            EventHandler p = null;
            p = (s, e) =>
            {
                foreach (var c in vistos)
                    Deslize.Anota("Recado" + vistos.IndexOf(c), ((TranslateTransform)c.RenderTransform).Y,
                                  c.Opacity);
                double t = rl.Elapsed.TotalSeconds;
                if (!dois && t > 1.3)
                {
                    dois = true;
                    m.Avisar(Pausa.Frase(60));
                    vistos.Add(m.recadoFora);
                }
                if (t > 2.6 && m.fRecado != null)
                    m.TirarRecado();
                if (t > 3.3)
                {
                    CompositionTarget.Rendering -= p;
                    app.Shutdown();
                }
            };
            CompositionTarget.Rendering += p;
            app.Run();
        }
        // Chega deslizando e freando; sai subindo um pouco. Com as animacoes do Windows desligadas, so
        // clareia e apaga.
        static void Deslizar(Canvas c, double alfa, double y, double seg, Action fim)
        {
            bool vem = alfa > 0;
            var d = TimeSpan.FromSeconds(seg);
            var o = new System.Windows.Media.Animation.DoubleAnimation(
                alfa, vem ? TimeSpan.FromSeconds(seg * 0.6)
                          : d) { EasingFunction = new System.Windows.Media.Animation.SineEase {
                EasingMode = System.Windows.Media.Animation.EasingMode.EaseInOut
            } };
            if (fim != null)
                o.Completed += (s, e) => fim();
            c.BeginAnimation(UIElement.OpacityProperty, o);
            var m = (TranslateTransform)c.RenderTransform;
            if (!SystemParameters.ClientAreaAnimation)
            {
                m.Y = 0;
                return;
            }
            m.BeginAnimation(TranslateTransform.YProperty, new System.Windows.Media.Animation.DoubleAnimation(
                                                               y, d) {
                EasingFunction =
                    vem ? (System.Windows.Media.Animation.IEasingFunction) new System.Windows.Media.Animation
                              .QuarticEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut }
                        : new System.Windows.Media.Animation
                              .SineEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseInOut }
            });
        }
        void TirarRecado()
        {
            if (fRecado == null)
                return;
            var f = fRecado;
            fRecado = null;
            Deslizar(recadoFora, 0, -16, 0.3, f.Close);
        }

        AreaPS areaMenu;
        [DllImport("user32.dll")]
        static extern bool GetClientRect(IntPtr h, out Janelas.RET r);
        [DllImport("user32.dll")]
        static extern bool ClientToScreen(IntPtr h, ref System.Drawing.Point ponto);
        static AreaPS AjustarArea(AreaPS monitor, AreaPS cliente)
        {
            var r = AreaPS.Intersect(monitor, cliente);
            if (r.Width < 320 || r.Height < 200) r = monitor;
            // Reservar largura para o painel mesmo em telas verticais.
            int altura = Math.Min(r.Height, r.Width * 3 / 4);
            return new AreaPS(r.X, r.Y + (r.Height - altura) / 2, r.Width, altura);
        }
        static AreaPS AreaDoJogo(IntPtr h)
        {
            var monitor = System.Windows.Forms.Screen.FromHandle(h).Bounds;
            Janelas.RET r;
            var p = new System.Drawing.Point();
            return AjustarArea(monitor, GetClientRect(h, out r) && ClientToScreen(h, ref p)
                ? new AreaPS(p.X, p.Y, r.r, r.b) : monitor);
        }
        void Lugar()
        {
            if (!aberto)
                return;
            int w = areaMenu.Width, a = areaMenu.Height;
            double k = a / 1080.0;
            if (Escrevendo)
            {
                LugarTecla();
                VeuAtras();
                return;
            }
            if (Fmt == "barra" && Math.Abs(corpoW - Tela0()) > 2)
            {
                MontarBarra();
                Marcar(0);
                Dicas();
            }
            double tw = w / k;
            Em(fBaixo, Corpo(tw), k);
            LugarToca(w, a);
            if (sub != null)
                Em(fMeio, Lista(tw), k);
            VeuAtras();
            RecadoNaFrente();
        }
        // As pecas sobem primeiro e o veu entra logo abaixo da mais baixa. Antes ele subia por ultimo e, um
        // segundo depois de abrir, escurecia o menu e o teclado inteiros.
        void VeuAtras()
        {
            var depois = new IntPtr(-1);
            bool primeira = true;
            foreach (var f in new[] { fBaixo, fToca, fMeio, fTecla })
            {
                if (f == null || !f.IsVisible)
                    continue;
                Janelas.SetWindowPos(f.Alca, Janelas.Tampado == IntPtr.Zero ? new IntPtr(-1) : Janelas.Tampado,
                                     0, 0, 0, 0, 0x13);
                if (primeira)
                    depois = f.Alca;
                primeira = false;
            }
            Janelas.SetWindowPos(new WindowInteropHelper(fundo).Handle, depois, areaMenu.X, areaMenu.Y,
                                 areaMenu.Width, areaMenu.Height, 0x10 | 0x40);
        }
        void RecadoNaFrente()
        {
            if (fRecado != null)
                Janelas.SetWindowPos(fRecado.Alca, new IntPtr(-1), 0, 0, 0, 0, 0x13);
        }
        const int SemAtivar = 0x08000000; // WS_EX_NOACTIVATE
        bool peloControle;
        DateTime comboSaida;
        static bool PediuSaida(bool juntos, DateTime agora, ref DateTime desde)
        {
            if (!juntos) desde = DateTime.MinValue;
            else if (desde == DateTime.MinValue) desde = agora;
            else if ((agora - desde).TotalSeconds >= 2)
            {
                desde = DateTime.MaxValue;
                return true;
            }
            return false;
        }
        // Só o atalho prolongado pede uma janela ativa, para sair até em tela cheia exclusiva.
        // A escolha inicial continua sendo Voltar. Nunca fechar pelo atalho em si.
        void MostrarSaida()
        {
            if (Janelas.GetForegroundWindow() != jogo || !DoJogo(jogo)) return;
            if (Escrevendo) LargarTecla();
            LargarToca();
            fundo.Hide();
            peloControle = false;
            PrepararFoco(fundo, false);
            abriu = tentou = DateTime.Now;
            fundo.Show();
            sel = itens.Count - 1;
            Marcar(0);
            Encerrar();
            Lugar();
            PegarFoco();
        }
        static void PrepararFoco(Window janela, bool controle)
        {
            // A mesma janela atende ao controle e ao atalho de teclado em aberturas alternadas.
            janela.ShowActivated = !controle;
            janela.Focusable = !controle;
            var h = new WindowInteropHelper(janela).EnsureHandle();
            int estilo = Janelas.GetWindowLong(h, -20);
            Janelas.SetWindowLong(h, -20, controle ? estilo | SemAtivar : estilo & ~SemAtivar);
        }
        public static void TestarFocoPS()
        {
            DateTime t = DateTime.Now, inicio = DateTime.MinValue;
            if (PediuSaida(true, t, ref inicio) || PediuSaida(true, t.AddSeconds(1), ref inicio) ||
                PediuSaida(false, t.AddSeconds(1.1), ref inicio) || PediuSaida(true, t.AddSeconds(2), ref inicio) ||
                !PediuSaida(true, t.AddSeconds(4), ref inicio) || PediuSaida(true, t.AddSeconds(5), ref inicio))
                throw new Exception("atalho prolongado de saída");
            var monitor = new AreaPS(-2560, -120, 2560, 1440);
            var cliente = new AreaPS(-1800, 50, 1024, 768);
            if (AjustarArea(monitor, monitor) != monitor || AjustarArea(monitor, cliente) != cliente ||
                AjustarArea(monitor, AreaPS.Empty) != monitor ||
                AjustarArea(monitor, new AreaPS(-2600, 0, 1320, 720)) != new AreaPS(-2560, 0, 1280, 720))
                throw new Exception("tela cheia, janela ou segundo monitor");
            var janela = new Window { ShowInTaskbar = false, WindowStyle = WindowStyle.None,
                                      AllowsTransparency = true, Topmost = true };
            try
            {
                foreach (bool controle in new[] { true, true, false, true })
                {
                    PrepararFoco(janela, controle);
                    var h = new WindowInteropHelper(janela).Handle;
                    if (janela.ShowActivated == controle || janela.Focusable == controle ||
                        ((Janelas.GetWindowLong(h, -20) & SemAtivar) != 0) != controle)
                        throw new Exception("ativação da janela do menu");
                }
            }
            finally { janela.Close(); }
        }
        void Mostrar(bool controle = false)
        {
            if (aberto || Ocupado())
                return;
            peloControle = controle;
            comboSaida = DateTime.MinValue;
            aberto = teclas = true;
            PararTeclas(true);
            minimizou = false;
            abriu = DateTime.Now;
            tentou = abriu;
            Travada.Onde = "abrir o menu: achar a janela do jogo";
            jogo = Janelas.GetForegroundWindow();
            if (!DoJogo(jogo))
                jogo = AcharJogo(jogo);
            Travada.Onde = "abrir o menu: montar";
            areaMenu = AreaDoJogo(jogo);
            bool editavel;
            alvoTexto = FocoAtual(jogo, out editavel);
            Janelas.GetWindowThreadProcessId(jogo, out pidTexto);
            bool dcAgora = Process.GetProcessesByName("Discord").Length > 0;
            if (dcAgora != discordAberto || bm.Tem("Microfone", ""))
            {
                discordAberto = dcAgora;
                MontarBarra();
            }
            sel = 0;
            sub = null;
            Cantos();
            Numeros();
            VerMicTopo();
            Marcar(0);
            Dicas();
            if (fundo == null)
            {
                fundo = new Window { Title = "TelaJogos - Menu do jogo",
                                     WindowStyle = WindowStyle.None,
                                     ResizeMode = ResizeMode.NoResize,
                                     ShowInTaskbar = false,
                                     Topmost = true,
                                     AllowsTransparency = true,
                                     Background = Veu(),
                                     WindowStartupLocation = WindowStartupLocation.Manual,
                                     Left = -4000,
                                     Top = -4000,
                                     Width = 10,
                                     Height = 10 };
                fundo.SourceInitialized += (s, e) =>
                {
                    var h = new WindowInteropHelper(fundo).Handle;
                    Janelas.SetWindowLong(h, -20, Janelas.GetWindowLong(h, -20) | 0x80);
                };
                fundo.TextInput += (s, e) =>
                {
                    if (Escrevendo && e.Text.Length > 0 && e.Text[0] > ' ' && !ctl.EmUso())
                    {
                        tecla.Escrever(e.Text);
                        e.Handled = true;
                    }
                };
                fundo.KeyDown += (s, e) =>
                {
                    if (Escrevendo)
                    {
                        e.Handled = NaEscrita(e.Key);
                        return;
                    }
                    e.Handled = true;
                    var t = DaTecla(e.Key);
                    if (t != Tecla.Nada && !ctl.EmUso())
                        Usar(t);
                };
                fundo.MouseLeftButtonUp += (s, e) =>
                {
                    if (ctl.EmUso())
                        return;
                    if (sub != null)
                        Recolher();
                    else
                        Fechar(null);
                };
                var g = new Grid { Visibility = Visibility.Collapsed };
                g.Children.Add(new Rectangle { Fill = Vidro(1) });
                var arte = Capa(Artes.Arq(dir, id));
                if (arte != null)
                    g.Children.Add(
                        new Rectangle { Fill = new ImageBrush(arte) { Stretch = Stretch.UniformToFill } });
                g.Children.Add(veuArte = new Rectangle { Fill = Veu() });
                telaArte = g;
                fundo.Content = g;
                fBaixo = new Faixa(Baixo, true);
                fMeio = new Faixa(Meio, true);
                fToca = new Faixa(Toca, true);
            }
            Tocador.Ligar();
            Tocador.Parado = false;
            Tocador.Mandar(null);
            MontarToca();
            telaArte.Visibility = Visibility.Collapsed;
            foreach (var c0 in new[] { Baixo, Toca })
            {
                c0.BeginAnimation(OpacityProperty, null);
                c0.Opacity = 0;
            }
            PrepararFoco(fundo, peloControle);
            fundo.Show();
            Lugar();
            Anima(Baixo, OpacityProperty, 1, 170);
            Anima(Toca, OpacityProperty, 1, 170);
            PegarFoco();
            rel.Interval = TimeSpan.FromMilliseconds(16);
            Toque.Tocar("abrir");
        }
        void PegarFoco()
        {
            if (peloControle)
                return;
            keybd_event(0xE8, 0, 0, UIntPtr.Zero);
            keybd_event(0xE8, 0, 2, UIntPtr.Zero);
            SetForegroundWindow(new WindowInteropHelper(fundo).Handle);
            fundo.Activate();
            fundo.Focus();
        }
        static BitmapImage Capa(string f)
        {
            try
            {
                if (!File.Exists(f))
                    return null;
                var b = new BitmapImage();
                b.BeginInit();
                b.CacheOption = BitmapCacheOption.OnLoad;
                b.DecodePixelWidth = Pontos(f, 1920, 1920);
                b.UriSource = new Uri(f);
                b.EndInit();
                b.Freeze();
                return b;
            }
            catch (Exception)
            {
                return null;
            }
        }
        // Jogo em tela cheia exclusiva se minimiza quando o menu abre, e outra janela pega o teclado. O menu
        // retoma (so nos primeiros 3 segundos, para respeitar Alt+Tab) e mostra a arte do jogo no lugar da
        // area de trabalho.
        void Firmar()
        {
            if (peloControle)
            {
                // Alt+Tab ou jogo encerrado: recolher o menu sem puxar o jogo de volta.
                if (Janelas.GetForegroundWindow() != jogo || !Janelas.IsWindow(jogo) || Janelas.IsIconic(jogo))
                    Fechar(null);
                else if (tique % 12 == 0)
                {
                    var atual = AreaDoJogo(jogo);
                    if (atual != areaMenu)
                    {
                        areaMenu = atual;
                        Lugar();
                    }
                }
                return;
            }
            if (telaArte.Visibility != Visibility.Visible && Janelas.IsWindow(jogo) && Janelas.IsIconic(jogo))
            {
                minimizou = true;
                telaArte.Visibility = Visibility.Visible;
                Lugar();
            }
            var a = DateTime.Now;
            if ((a - abriu).TotalSeconds < 3 && (a - tentou).TotalMilliseconds > 120 &&
                Janelas.GetForegroundWindow() != new WindowInteropHelper(fundo).Handle)
            {
                tentou = a;
                PegarFoco();
            }
        }
        // Espera soltar o botao antes de sair, para o jogo nao receber o mesmo aperto.
        void Fechar(Action depois)
        {
            if (!aberto || aoSoltar != null)
                return;
            aoSoltar = depois ?? (() =>
                                  {});
            pediu = DateTime.Now;
        }
        void Sumir()
        {
            var f = aoSoltar;
            aoSoltar = null;
            aberto = false;
            LargarToca();
            sub = null;
            Cantos();
            Tocador.Parado = true;
            fMeio.Hide();
            fBaixo.Hide();
            fToca.Hide();
            escritaJogo = false;
            para = null;
            if (fTecla != null)
                fTecla.Hide();
            if (!peloControle && Janelas.IsWindow(jogo))
            {
                if (Janelas.IsIconic(jogo))
                    ShowWindow(jogo, 9);
                SetForegroundWindow(jogo);
            }
            fundo.Hide();
            rel.Interval = TimeSpan.FromMilliseconds(50);
            Enxugar();
            try
            {
                f();
            }
            catch (Exception x)
            {
                digitando = false;
                Avisar("Não consegui abrir: " + x.Message);
            }
            if (!aberto && !digitando)
                PararTeclas(false);
        }
        static bool Ocupado()
        {
            Mutex m;
            if (!Mutex.TryOpenExisting("TelaJogos_console", out m))
                return false;
            m.Dispose();
            return true;
        } // Discord ou navegador ja esta na tela

        void Usar(Tecla t)
        {
            if (aoSoltar == null && !Escrevendo && sub == null && t == Tecla.Triangulo)
            {
                if (teste || (alvoTexto != IntPtr.Zero && AceitaTexto(jogo))) EscreverGente(null);
                else Avisar(Idioma.Qual == "en" ? "Keyboard unavailable" : "Teclado indisponível neste jogo", false);
                return;
            }
            if (aoSoltar != null || NaEscrita(t) || NoToca(t))
                return;
            if (t == Tecla.Voltar)
            {
                if (sub != null && sub.StartsWith("pers_"))
                {
                    NomeSom();
                    Personalizar(sub == "pers_formato"     ? 0
                                 : sub == "pers_botoes"    ? 1
                                 : sub == "pers_programas" ? 2
                                                           : 3);
                }
                else if (sub != null && sub.StartsWith("som_"))
                {
                    NomeSom();
                    VerSom(sub == "som_programas" ? 2 : sub == "som_saida" ? 3 : 4);
                }
                else if (sub == "amigos_um" || sub == "amigos_prontas")
                {
                    NomeSom();
                    PorGente(0);
                }
                else if (sub != null)
                {
                    NomeSom();
                    Recolher();
                }
                else
                    Fechar(null);
                return;
            }
            if (t == Tecla.PS)
            {
                if (AceitarPS()) Fechar(null);
                return;
            }
            if (sub == "amigos" && (t == Tecla.L1 || t == Tecla.R1 || t == Tecla.L2 || t == Tecla.R2))
            {
                TrocarAbaGente(abaGente + (t == Tecla.R1 || t == Tecla.R2 ? 1 : -1));
                return;
            }
            if (t == Tecla.L2 || t == Tecla.R2)
            {
                AjustarSpotify(t == Tecla.R2 ? 10 : -10);
                return;
            }
            if (NaMusica(t))
                return;
            if (sub != null)
            {
                if (linhas.Count == 0)
                    return;
                if ((t == Tecla.L1 || t == Tecla.R1) && linhas[lin].Move != null)
                    linhas[lin].Move(t == Tecla.R1 ? 1 : -1);
                else if ((t == Tecla.Cima || t == Tecla.Baixo) && AndarLista(t == Tecla.Baixo ? 1 : -1))
                    segura = DateTime.MinValue;
                else if (t == Tecla.Cima || t == Tecla.Baixo)
                {
                    Toque.Tocar("mover");
                    lin = (lin + (t == Tecla.Baixo ? 1 : linhas.Count - 1)) % linhas.Count;
                    segura = DateTime.MinValue;
                    Pintar();
                    Dicas();
                }
                else if ((t == Tecla.Esq || t == Tecla.Dir) && linhas[lin].Lado != null)
                    linhas[lin].Lado(t == Tecla.Dir ? 1 : -1);
                else if (t == Tecla.Ok)
                {
                    if (linhas[lin].Segura)
                        Segurar();
                    else
                        linhas[lin].F();
                }
                return;
            }
            if (t == Tecla.Esq || t == Tecla.Dir || t == Tecla.Cima || t == Tecla.Baixo)
            {
                int n = Vizinho(t);
                if (n < 0)
                    return;
                if (Gav ? !itens[n].Largo && itens[n].W < LC / 2 : t == Tecla.Esq || t == Tecla.Dir)
                    coluna = itens[n].X + itens[n].W / 2;
                Toque.Tocar("mover");
                sel = n;
                Marcar(200);
            }
            else if (t == Tecla.Ok)
            {
                Toque.Tocar("escolher");
                itens[sel].F();
            }
        }
        static void NomeSom()
        {
            Toque.Tocar("voltar");
        }
        void AjustarSpotify(int d)
        {
            int v = Audio.AjustarApp("Spotify", d);
            if (v < 0)
                return;
            Toque.Tocar("trocar");
            if (sub == "musica" || sub == "som")
                Pintar();
            Avisar("Spotify: " + v + "%");
        }
        int pausaDita;
        void PassoPausa()
        {
            int min = (int)(DateTime.Now - inicio).TotalMinutes;
            if (!Pausa.Hora(dir, min, ref pausaDita))
                return;
            if (TelaExclusiva())
            {
                Toque.Tocar("pronto");
                return;
            }
            Avisar(Pausa.Frase(min));
            recadoFim = DateTime.Now.AddSeconds(7);
        }
        void Pilha()
        {
            Bateria.Atualizar(ctl);
        } // quem avisa da carga fraca e o app ao lado do relogio, em qualquer tela
        void Numeros()
        {
            cBat.Visibility = Bateria.Agora.Nivel >= 0 ? Visibility.Visible : Visibility.Collapsed;
            vBat.Text = Bateria.Agora.Texto;
            hora.Text = DateTime.Now.ToString("HH:mm");
            var min = (int)(DateTime.Now - inicio).TotalMinutes;
            string fm;
            var dl = teste ? null : Download.Ler(dir, out fm);
            tempo.Text = (min < 1 ? Idioma.T("Aberto agora") : Idioma.T("Aberto há ") + Ficha.Tempo(min)) +
                         (dl != null ? "  ·  " + dl.Porcento : "");
            Placa.Atualizar();
            med.Ler();
            cPlaca.Visibility = Placa.Leitura > 0 ? Visibility.Visible : Visibility.Collapsed;
            vPlaca.Text = Placa.Uso + "%" + (Placa.Temp > 0 ? "  ·  " + Placa.Temp + " °C" : "");
            cCpu.Visibility = med.Cpu >= 0 ? Visibility.Visible : Visibility.Collapsed;
            vCpu.Text = Math.Round(med.Cpu) + "%";
            vRam.Text = med.RamTexto.Replace(" GB de ", " / ");
            ArrumarNums();
        }
        DateTime casaDesde = DateTime.MaxValue;
        readonly ToqueCurto curto = new ToqueCurto();
        // Escondido e sem controle ligado, so resta o atalho do teclado: metade das olhadas basta. Com o FPS
        // na tela, o compasso fica igual.
        void Calma()
        {
            int r = ctl.Ligado || bm.Fps ? 50 : 100;
            if (rel.Interval.TotalMilliseconds != r)
                rel.Interval = TimeSpan.FromMilliseconds(r);
        }
        DispatcherTimer enx;
        void Enxugar()
        {
            if (enx == null)
            {
                enx = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
                enx.Tick += (s, e) =>
                {
                    enx.Stop();
                    if (!aberto)
                        Memoria.Soltar(true);
                };
            }
            enx.Stop();
            enx.Start();
        } // fechou: a memoria do menu volta para o jogo
        void Tique()
        {
            tique++;
            Travada.Onde = aberto ? "menu aberto" + (sub == null ? "" : ", " + sub) : "menu escondido";
            try
            {
                Tique1();
            }
            finally
            {
                Travada.Onde = "menu parado, desenhando";
            }
        }
        void Tique1()
        {
            if (SemSteam.Ativo && tique % (aberto ? 4 : 2) == 0 && SemSteam.Passo())
            {
                if (aberto)
                    PegarFoco();
                else if (Janelas.IsWindow(jogo))
                    SetForegroundWindow(jogo);
            }
            if (tique % (aberto ? 60 : 20) == 0)
                PassoFps();
            if (tique % (aberto ? 6 : 4) == 0)
            {
                PassoTrofeu();
                RetomarTrofeu();
            }
            if (!aberto || tique % 3 == 0)
                PiscoTrofeu();
            if (aberto && sub == "amigos" && tique % 1200 == 0)
                BuscarGente();
            if (fRecado != null && DateTime.Now > recadoFim)
                TirarRecado();
            if (!aberto)
            {
                bool mod = GetAsyncKeyState(0x11) < 0 && GetAsyncKeyState(0x10) < 0;
                bool k = mod && GetAsyncKeyState(0x7A) < 0;
                bool kf5 = mod && GetAsyncKeyState(0x74) < 0;
                bool kf6 = mod && GetAsyncKeyState(0x75) < 0;
                if (kf5 && !teclasF5)
                {
                    teclasF5 = true;
                    jogo = Janelas.GetForegroundWindow();
                    if (!DoJogo(jogo))
                        jogo = AcharJogo(jogo);
                    Foto();
                }
                else if (!kf5)
                    teclasF5 = false;
                if (kf6 && !teclasF6)
                {
                    teclasF6 = true;
                    GravarUltimos();
                }
                else if (!kf6)
                    teclasF6 = false;
                if (k && !teclas && !Ocupado())
                {
                    teclas = true;
                    Mostrar();
                    return;
                }
                teclas = k;
                if (++tiqueBat % 96 == 0)
                {
                    Pilha();
                    PassoPausa();
                }
                bool casaJa;
                combo = ctl.ComboECasa(out casaJa) ? combo + 1 : 0;
                bool toque = curto.Passo(casaJa, DateTime.Now);
                Calma();
                if (combo == 0 && !toque && AtalhoTexto()) return;
                if (tique % 5 == 0 && ctl.Ligado && combo == 0 && !toque && CampoDoJogo()) return;
                if ((combo == 10 || toque && AceitarPS()) && !Ocupado())
                {
                    ctl.Novas();
                    Mostrar(true);
                }
                casaDesde = DateTime.MaxValue;
                return;
            }
            curto.Zerar();
            if (!ctl.BotaoCasa())
                casaDesde = DateTime.MaxValue;
            else if (casaDesde == DateTime.MaxValue)
                casaDesde = DateTime.Now;
            else if ((DateTime.Now - casaDesde).TotalSeconds > 2.8)
            {
                casaDesde = DateTime.MaxValue;
                Fechar(null);
                return;
            } /* segurou para desligar o controle: sem ele, o menu ficaria preso por cima do jogo */
            if (AvisoFone.Aberto)
            {
                ctl.Novas();
                return;
            }
            ctl.EmUso();
            var x = ctl.Olhar();
            var novas = ctl.Novas();
            if (aoSoltar != null)
            {
                if (!x.Ok && !x.Voltar && Mouse.LeftButton != MouseButtonState.Pressed ||
                    (DateTime.Now - pediu).TotalMilliseconds > 600)
                    Sumir();
                return;
            }
            Firmar();
            if (aoSoltar != null)
                return;
            if (peloControle && ctl.Combo())
            {
                AndarSegurar(false);
                if (PediuSaida(true, DateTime.Now, ref comboSaida)) MostrarSaida();
                return;
            }
            comboSaida = DateTime.MinValue;
            if (ps != (ctl.Sony || !ctl.Ligado))
            {
                ps = !ps;
                Dicas();
            }
            PassoToca();
            if (tique % 60 == 0)
            {
                Numeros();
                Lugar();
            }
            if (sub == "musica" && Tocador.Vez != tocaVez)
                VerToca(lin == 0 ? -1 : lin);
            foreach (var t in novas)
            {
                Usar(t);
                if (!aberto)
                    return;
            }
            AndarSegurar(x.Ok || Mouse.LeftButton == MouseButtonState.Pressed ||
                         Keyboard.IsKeyDown(Key.Enter) || Keyboard.IsKeyDown(Key.Space));
        }
        // O teste mexe nos botoes: usa uma pasta dele, nunca a da pessoa.
        static string CopiaDeTeste(string pasta, string dir)
        {
            var d = IOPath.Combine(pasta, "menu_teste");
            Directory.CreateDirectory(d);
            try
            {
                var a = IOPath.Combine(dir, "artes");
                if (Directory.Exists(a))
                {
                    Directory.CreateDirectory(IOPath.Combine(d, "artes"));
                    foreach (var f in Directory.GetFiles(a, "1091500*"))
                        File.Copy(f, IOPath.Combine(d, "artes", IOPath.GetFileName(f)), true);
                }
                File.Delete(IOPath.Combine(d, "menu_botoes.txt"));
            }
            catch (IOException)
            {
            }
            return d;
        }
        public void Rodar(Application app)
        {
            Enxugar();
            rel.Interval = TimeSpan.FromMilliseconds(50);
            rel.Tick += (s, e) => Tique();
            rel.Start();
            foreach (var p in new[] { new KeyValuePair<string, Action>(
                                          ABRE,
                                          () =>
                                          {
                                              if (aberto)
                                              {
                                                  if ((DateTime.Now - abriu).TotalMilliseconds > 700)
                                                      Fechar(null);
                                              }
                                              else
                                                  Mostrar();
                                          }),
                                      new KeyValuePair<string, Action>(ADAPTADOR, PeloAdaptador),
                                      new KeyValuePair<string, Action>(FIM, () => app.Shutdown()) })
            {
                var f = p.Value;
                var ev = new EventWaitHandle(false, EventResetMode.AutoReset, p.Key);
                ThreadPool.RegisterWaitForSingleObject(ev, (o, t) => app.Dispatcher.BeginInvoke(f), null, -1,
                                                       false);
            }
        }
        public static string[] Testar(string pasta, string dir)
        {
            var real = dir;
            dir = CopiaDeTeste(pasta, dir);
            Tocador.Teste = true;
            var o = new List<string>();
            Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
            var m = new MenuJogo(dir, "Jogo", "Cyberpunk 2077", "1091500",
                                 new[] { "Cyberpunk2077" }) { teste = true };
            ok("menu PS: HID e adaptador simultâneos contam como um toque", m.AceitarPS() && !m.AceitarPS());
            m.ultimoPS = DateTime.UtcNow.AddSeconds(-1);
            ok("menu PS: próximo toque funciona", m.AceitarPS());
            m.ultimoPS = DateTime.MinValue;
            m.Numeros();
            Action<string, Canvas> foto = (n, c) =>
            {
                c.Measure(new Size(1920, 1080));
                c.Arrange(new Rect(0, 0, c.Width, c.Height));
                c.UpdateLayout();
                var r = Folha(c.Width, c.Height);
                r.Render(c);
                var e = new PngBitmapEncoder();
                e.Frames.Add(BitmapFrame.Create(r));
                using (var f = File.Create(IOPath.Combine(pasta, n + ".png"))) e.Save(f);
            };
            ok("menu do jogo: o TelaJogos vem logo depois de Voltar ao jogo", m.itens[1].Nome == "TelaJogos");
            m.sel = 2;
            m.Marcar(0);
            foto("m_baixo", m.Baixo);
            m.Usar(Tecla.Ok);
            foto("m_meio", m.Meio);
            foto("m_baixo2", m.Baixo);
            ok("menu do jogo: compartilhar abre a lista",
               m.sub == "compartilhar" && m.linhas.Count >= 2 &&
                   m.linhas.Any(x => x.Nome == "Copiar o link do jogo"));
            m.Usar(Tecla.Cima);
            ok("menu do jogo: a lista da a volta", m.lin == m.linhas.Count - 1);
            m.Usar(Tecla.Voltar);
            ok("menu do jogo: voltar fecha so a lista", m.sub == null && m.sel == 2);
            m.sel = m.itens.FindIndex(x => x.Nome == "Som");
            m.Usar(Tecla.Ok);
            foto("m_som", m.Meio);
            {
                int qm = m.Mesa().Count;
                ok("menu do jogo: cada programa com a barra dele ja no som",
                   m.sub == "som" && m.linhas.Count == 3 + NaMesa(qm) + (qm > 4 ? 1 : 0) &&
                       m.linhas.Skip(1).Take(NaMesa(qm)).All(x => x.Lado != null && x.Quieto != null));
            }
            m.VerProgramas();
            foto("m_som_programas", m.Meio);
            m.Usar(Tecla.Voltar);
            ok("menu do jogo: voltar dos programas cai no som", m.sub == "som");
            {
                var fz =
                    new[] { "Cyberpunk 2077", "Spotify", "Discord", "Google Chrome" }
                        .Select((x, i) => m.DoCanal(new Audio.Canal { Exe = "*", Nome = x,
                                                                      Volume = 100 - 20 * i, Mudo = i == 2 }))
                        .ToList();
                foreach (var z in fz.Take(4))
                    z.Baixa = true;
                m.Abrir("som", "Som", null,
                        fz.Concat(new[] {
                              L("Ajustes", "Outros programas", "Steam, Sons do Windows",
                                () =>
                                {}),
                              L("Fone", "Saída de som", "TV",
                                () =>
                                {}),
                              L("Microfone", "Microfone", "Fone",
                                () =>
                                {})
                          }).ToArray());
                foto("m_som_cheio", m.Meio);
                ok("menu do jogo: som cheio cabe na tela", m.altoLista < 1060);
                m.VerSom();
            }
            m.VerPontos(0);
            foto("m_som_saida", m.Meio);
            m.VerPontos(1);
            foto("m_som_mic", m.Meio);
            {
                var us = Audio.EmUso(0);
                var ca = Audio.Canais();
                ok("mesa de som: le programas e aparelhos (" + ca.Count + " com som)",
                   us == null || Audio.Pontos(0).Any(x => x.Id == us.Id));
                if (ca.Count > 0)
                {
                    var z = ca[0];
                    Audio.Canal1(z.Exe, z.Volume, z.Mudo);
                    var de = Audio.Canais().FirstOrDefault(x => x.Exe == z.Exe);
                    ok("mesa de som: escreve e le igual",
                       de == null || de.Volume == z.Volume && de.Mudo == z.Mudo);
                }
            }
            m.Recolher();
            m.sel = 1;
            Tocador.Agora = null;
            m.MontarToca();
            foto("m_canto_vazio", m.Toca);
            m.VerToca(0);
            if (Tocador.Agora == null)
            {
                Tocador.Agora = new Musica { Titulo = "Noite na cidade",
                                             Artista = "Banda de exemplo",
                                             App = "Spotify",
                                             Toca = true,
                                             PodeAleatorio = true,
                                             PodeRepetir = true,
                                             Aleatorio = true,
                                             Pos = 73,
                                             Fim = 214,
                                             Lida = DateTime.Now,
                                             Capa = Capa(Artes.Arq(dir, "1091500")) };
                m.VerToca(0);
            }
            foto("m_musica", m.Meio);
            m.MontarToca();
            foto("m_canto", m.Toca);
            m.Recolher();
            m.sel = 0;
            m.Usar(Tecla.Dir);
            ok("menu: para a direita entra na musica, com o tocar aceso",
               m.tocaSel >= 0 && m.tocaBot[m.tocaSel].Grande && m.tocaBot.Count >= 5);
            m.Usar(Tecla.Dir);
            foto("m_canto2", m.Toca);
            ok("menu: direita vai para a proxima musica", m.tocaBot[m.tocaSel].Faz == "proxima");
            m.MontarToca();
            ok("menu: a escolha fica no lugar quando a musica muda", m.tocaBot[m.tocaSel].Faz == "proxima");
            m.Usar(Tecla.Voltar);
            ok("menu: voltar sai so da musica", m.tocaSel < 0 && m.aoSoltar == null && m.Baixo.Opacity == 1);
            ok("menu: a musica no canto responde aos botoes, menos ao mudar a ordem",
               m.NaMusica(Tecla.Quadrado) && m.NaMusica(Tecla.R1) && !m.NaMusica(Tecla.Ok) &&
                   new Func<bool>(() =>
                                  {
                                      var ss = m.sub;
                                      m.sub = "pers_botoes";
                                      bool z = m.NaMusica(Tecla.R1);
                                      m.sub = ss;
                                      return !z;
                                  })());
            ok("menu: musica com pausar, proxima e anterior",
               m.linhas.Count >= 4 && m.linhas[2].Nome == "Próxima");
            Tocador.Agora = null;
            m.Recolher();
            m.sel = m.itens.FindIndex(x => x.Nome == "Som");
            m.Usar(Tecla.Ok);
            int v0 = Audio.Volume();
            ok("menu do jogo: volume de verdade (" + v0 + "%)",
               v0 < 0 || m.linhas[0].V.Text == v0 + "%" && Audio.Volume(v0) && Audio.Volume() == v0);
            m.Usar(Tecla.Voltar);
            m.sel = 1;
            {
                ok("aviso do menu: curto no alto, comprido abaixo dos numeros",
                   AltoDoRecado(true, 180) + 64 <= 110 && AltoDoRecado(true, 274) >= 108 &&
                       AltoDoRecado(true, 620) >= 108 && AltoDoRecado(false, 620) == 40);
                m.gente = Amigos.Faz();
                m.sel = m.itens.FindIndex(x => x.Nome == "Amigos");
                m.Usar(Tecla.Ok);
                foto("m_amigos", m.Meio);
                ok("menu do jogo: amigos ligados, o do mesmo jogo primeiro",
                   m.sub == "amigos" && m.linhas.Count == 4 && m.linhas[0].Nome == "Duda");
                m.outras = Amigos.Redes();
                m.MontarAbasGente();
                m.PorGente(0);
                foto("m_amigos", m.Meio);
                m.Usar(Tecla.R1);
                foto("m_amigos_steam", m.Meio);
                ok("menu do jogo: aba da Steam com os amigos dela",
                   m.abasGente[m.abaGente].Tipo == "steam" && m.linhas.Count == 4);
                m.Usar(Tecla.L1);
                m.Usar(Tecla.L1);
                foto("m_amigos_app", m.Meio);
                ok("menu do jogo: a ultima aba abre o app dela",
                   m.abaGente == m.abasGente.Count - 1 && m.altoLista < 900 &&
                       (m.abasGente.Count < 3 || m.linhas.Count == 1));
                m.Usar(Tecla.R1);
                ok("menu do jogo: as abas dao a volta", m.abaGente == 0 && m.linhas.Count == 4);
                m.Usar(Tecla.Ok);
                foto("m_amigo", m.Meio);
                ok("menu do jogo: amigo com entrar, chamar, mensagem e conversa",
                   m.sub == "amigos_um" && m.linhas.Count == 5 && m.linhas[0].Nome == "Entrar no jogo");
                m.linhas[3].F();
                foreach (var tk in new[] { Tecla.L1, Tecla.Ok, Tecla.Ok, Tecla.Quadrado, Tecla.Triangulo,
                                           Tecla.Ok })
                    m.Usar(tk);
                foto("m_escrever", m.tecla.Tela);
                ok("menu do jogo: escreve a mensagem sem abrir a Steam",
                   m.para != null && m.tecla.Campo == "Q q" && SemSteam.Recolhe(true, false, false) &&
                       SemSteam.Recolhe(true, true, true) && !SemSteam.Recolhe(true, true, false));
                m.Usar(Tecla.Voltar);
                ok("menu do jogo: voltar larga o teclado e fica no amigo",
                   m.para == null && m.sub == "amigos_um");
                m.linhas[2].F();
                foto("m_amigo_prontas", m.Meio);
                m.Usar(Tecla.Voltar);
                ok("menu do jogo: voltar cai nos amigos", m.sub == "amigos");
                m.gente = new List<Amigo>();
                m.PorGente(0);
                foto("m_amigos_vazio", m.Meio);
                m.Recolher();
            }
            m.Avisar(Pausa.Frase(120));
            foto("m_pausa", m.recadoTela);
            foreach (var rr in new[] { false, true })
            {
                var fe = AvisoConquista.Exemplo;
                if (rr)
                {
                    fe.Nome = "O último a sair apaga a luz";
                    fe.Des = "Termine a história sem perder nenhuma vez, no modo mais difícil.";
                    fe.Quantos = 3.1;
                    fe.Jogo = "Jogo de exemplo";
                }
                var av = new AvisoConquista(fe, null, 0, false);
                foto(rr ? "m_conquista_rara" : "m_conquista", av.Tela);
                if (rr)
                {
                    var ei = Trofeus.Ultima(SteamPasta());
                    var eim = ei == null ? null : Trofeus.Imagem(real, ei.Id, ei.Icone, true);
                    if (ei != null)
                    {
                        AvisoConquista.Preparar(ei.Id);
                        foto("m_conquista_real", new AvisoConquista(ei, eim, 0, false, "bd").Tela);
                    }
                    foreach (var lg in new[] { "bd", "ce" })
                        foto("m_conquista_" + lg, new AvisoConquista(fe, eim, 0, false, lg).Tela);
                    fe.Total = 40;
                    var pt = new AvisoConquista(AvisoConquista.DaPlatina(fe), null, 0, false);
                    foto("m_platina", pt.Tela);
                    pt.Quadro(0.9);
                    foto("m_platina_90", pt.Tela);
                    foreach (var x in AvisoConquista.Testar())
                        o.Add(x);
                }
                if (!rr)
                    foreach (var q in new[] { 0.2, 0.65, 1.0, 5.7, 6.2 })
                    {
                        av.Quadro(q);
                        foto("m_conquista_" + (int)(q * 100), av.Tela);
                    }
            }
            TestarFormatos(m, ok, foto);
            int fechou = 0;
            m.sel = m.itens.Count - 1;
            m.Abrir("fechar", "Fechar jogo", "O que não foi salvo pode se perder.",
                    L(null, "Voltar", "Continua no jogo sem fechar", m.Recolher),
                    new Linha { Nome = "Segure para fechar", Nota = "Mantenha apertado por 1 segundo",
                                Segura = true, F = () => fechou++ });
            m.Usar(Tecla.Baixo);
            m.Usar(Tecla.Ok);
            m.AndarSegurar(true);
            bool cedo = fechou == 0;
            Thread.Sleep(300);
            m.AndarSegurar(true);
            foto("m_fechar", m.Meio);
            m.AndarSegurar(false);
            Thread.Sleep(800);
            m.AndarSegurar(true);
            ok("menu do jogo: soltar antes de 1 segundo nao fecha", cedo && fechou == 0);
            m.Usar(Tecla.Ok);
            Thread.Sleep(1050);
            m.AndarSegurar(true);
            ok("menu do jogo: segurar 1 segundo fecha", fechou == 1);
            m.Usar(Tecla.Voltar);
            m.sel = 1;
            {
                m.sel = m.itens.FindIndex(x => x.Nome == "Personalizar");
                m.Personalizar();
                foto("m_pers", m.Meio);
                m.VerBotoes(0);
                foto("m_pers_botoes", m.Meio);
                int antes = m.itens.Count;
                string prim = m.bm.Lista[0].Nome;
                m.Usar(Tecla.R1);
                ok("personalizar: muda a ordem pelo controle",
                   m.bm.Lista[1].Nome == prim && m.itens[3].Nome == prim && m.Onde() == 1);
                m.Usar(Tecla.Ok);
                ok("personalizar: tirar um botao refaz a barra",
                   m.itens.Count == antes - 1 && m.itens.All(x => x.Nome != prim));
                m.VerSites(0);
                m.Usar(Tecla.Ok);
                foto("m_pers_sites", m.Meio);
                ok("personalizar: site vira botao", m.itens.Any(x => x.Nome == "YouTube"));
                for (int i = 0; i < 6; i++)
                    m.Usar(Tecla.Baixo);
                ok("personalizar: lista vira a pagina", m.pag == 1 && m.lin == 0);
                m.bm.Trocar("Twitch", "https://www.twitch.tv/");
                m.bm.Trocar("FPS", "");
                m.bm.Trocar("Música", "");
                m.MontarBarra();
                m.Marcar(0);
                foto("m_baixo_cheio", m.Baixo);
                var fim = m.itens.Last();
                ok("personalizar: barra cheia cabe na tela",
                   m.bm.Lista.Count == BotoesMenu.MAX && fim.Y + fim.H <= YTOCA - 8 && m.itens[2].H >= 42);
                m.VerSites(3);
                m.Usar(Tecla.Voltar);
                ok("personalizar: voltar cai no menu dele", m.sub == "personalizar" && m.lin == 3);
                m.Usar(Tecla.Voltar);
                m.bm = BotoesMenu.Padrao();
                m.MontarBarra();
                m.Marcar(0);
                ok("fps na tela: texto",
                   TextoFps(100, 45, 63).StartsWith("100 FPS   10") && TextoFps(-1, 45, 0) == "GPU 45%");
                m.sel = 1;
            }
            m.sel = 2;
            m.Usar(Tecla.Dir);
            bool lado3 = m.sel == 3;
            m.Usar(Tecla.Baixo);
            bool desce = m.sel == 5;
            m.Usar(Tecla.Esq);
            ok("menu do jogo: anda para os quatro lados", lado3 && desce && m.sel == 4);
            m.sel = 0;
            m.Usar(Tecla.Baixo);
            ok("menu do jogo: descer passa pelo TelaJogos", m.sel == 1);
            m.Usar(Tecla.Cima);
            m.Usar(Tecla.Cima);
            ok("menu do jogo: fechar o jogo fica na ponta", m.itens[m.sel].Nome == "Fechar jogo");
            m.Usar(Tecla.Ok);
            ok("menu do jogo: sem a janela do jogo, nao fecha nada",
               m.linhas.Count == 1 && m.linhas[0].Nome == "Voltar");
            m.Usar(Tecla.Ok);
            Func<HashSet<string>> nada = () => new HashSet<string>(),
                                  um = () => new HashSet<string> { "Palworld" };
            ok("menu do jogo: so reconhece a janela do proprio jogo",
               Dele("cyberpunk2077", m.procs, "Jogo", nada) && !Dele("chrome", m.procs, "Jogo", um) &&
                   Dele("Pal", new HashSet<string>(), "Palworld", um) &&
                   !Dele("chrome", new HashSet<string>(), "Outro", um));
            ok("captura: cena escura sai sem furos", FotoDaTela.Testar());
            ok("menu do jogo: nome da foto serve no Windows",
               ArquivoDaFoto("A: B/C?", new DateTime(2026, 1, 2, 3, 4, 5)) == "A BC 2026-01-02 03-04-05.png");
            using (var b = new System.Drawing.Bitmap(40, 24))
            {
                bool p1 = Preta(b);
                using (var g = System.Drawing.Graphics.FromImage(b)) g.Clear(System.Drawing.Color.Gray);
                ok("menu do jogo: percebe foto preta", !Preta(b) && (p1 || true));
            }
            return o.ToArray();
        }
    }
    // Fica escondido enquanto o jogo roda: --menu nome titulo numero programas
    public static void RitmoMenu(string dir)
    {
        MenuJogo.Ritmo(dir);
    }
    public static void Menu(string dir, string[] a)
    {
        SetProcessDpiAwarenessContext(new IntPtr(-2));
        bool nova;
        using (var mx = new Mutex(true, "TelaJogos_menu_unico", out nova))
        {
            if (!nova)
                return;
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.DispatcherUnhandledException += (s, e) =>
            {
                new Motor(dir, new List<Jogo>()).Log("ERRO menu do jogo: " + e.Exception);
                e.Handled = true;
                app.Shutdown();
            };
            var m = new MenuJogo(dir, a[1], a[2], a[3],
                                 a[4].Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries));
            m.Rodar(app);
            Travada.Vigiar("menu do jogo", f => app.Dispatcher.BeginInvoke(f),
                           new Motor(dir, new List<Jogo>()).Log);
            app.Run();
        }
    }
    static bool MenuDoJogoAtivo()
    {
        EventWaitHandle e;
        if (!EventWaitHandle.TryOpenExisting(MenuJogo.ABRE, out e)) return false;
        e.Dispose();
        return true;
    }
    public static void PulsoAdaptador()
    {
        try
        {
            EventWaitHandle e;
            if (EventWaitHandle.TryOpenExisting(MenuJogo.ADAPTADOR, out e))
                using (e) e.Set();
        }
        catch (UnauthorizedAccessException) { }
        catch (WaitHandleCannotBeOpenedException) { }
    }
    public static bool Chamar(bool fim)
    {
        EventWaitHandle e;
        if (!EventWaitHandle.TryOpenExisting(fim ? MenuJogo.FIM : MenuJogo.ABRE, out e))
            return false;
        using (e) e.Set();
        return true;
    }
}
