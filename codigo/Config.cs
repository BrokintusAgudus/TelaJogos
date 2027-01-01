// Configuracoes dentro do modo console: assuntos a esquerda, escolhas a direita. Tudo pelo controle, e tudo
// vale na hora.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using IOPath = System.IO.Path;

partial class Inicio
{
    // Uma linha: chave liga/desliga, valor que se troca para os lados, ou algo que abre.
    class Ajuste
    {
        public string Nome;
        public Func<string> Sub, Valor;
        public Func<bool> Ligado;
        public Action<int> Muda;
        public Action Abre, Cala;
        public System.Windows.Media.Imaging.BitmapSource Figura;
        public Func<double> Barra;
        public Border B, Trilho, Bola;
        public TextBlock T, N, V;
        public Rectangle Cheio;
        public SolidColorBrush Chapa, Tinta;
        public TranslateTransform X;
    }
    static string[] ASSUNTOS
    {
        get {
            return Tela.Uma ? new[] { "Som", "Desempenho", "Jogos", "Controle", "Sistema", "Sobre" }
                            : new[] { "Som", "Desempenho", "Jogos", "Controle", "Sistema", "Telas", "Sobre" };
        }
    }
    static readonly Dictionary<string, string> ASDES = new Dictionary<string, string> {
        { "Som", "Som" },           { "Desempenho", "Medidor" }, { "Jogos", "Jogar" },
        { "Controle", "Controle" }, { "Sistema", "Ajustes" },    { "Telas", "Tela" },
        { "Sobre", "Sobre" }
    }; // com uma tela so, o assunto Telas nao aparece
    readonly List<Ajuste> ajustes = new List<Ajuste>();
    readonly List<Border> assuntos = new List<Border>();
    readonly List<SolidColorBrush[]> assuntoCor = new List<SolidColorBrush[]>();
    int cfgQual, cfgLinha = -1;
    bool daConfig;
    Canvas cfgLado;
    TextBlock cfgAviso;
    readonly Dictionary<string, bool> escolhi = new Dictionary<string, bool>();
    const double CX = X0 + 420, CL = 1920 - 2 * X0 - 420;

    // As escolhas do app moram na janela; aqui so se le o arquivo e se pede a troca.
    bool Opc(string id)
    {
        bool b;
        if (escolhi.TryGetValue(id, out b))
            return b;
        try
        {
            var a = IOPath.Combine(dir, id + ".txt");
            return !File.Exists(a) || File.ReadAllText(a).Trim() != "nao";
        }
        catch (IOException)
        {
            return true;
        }
    }
    void PorOpc(string id, bool v)
    {
        if (Mapa.Teste == null && !Pedido.Mandar(dir, "opcao", id, v ? "sim" : "nao"))
        {
            cfgAviso.Text = "O app ao lado do relógio não respondeu. Abra o TelaJogos e tente de novo.";
            return;
        }
        escolhi[id] = v;
    }
    Ajuste Chave(string nome, string sub, Func<bool> l, Action<bool> m)
    {
        return new Ajuste { Nome = nome, Sub = () => sub, Ligado = l, Muda = d => m(!l()) };
    }
    Ajuste ChaveApp(string id, string nome, string sub)
    {
        return Chave(nome, sub, () => Opc(id), v => PorOpc(id, v));
    }
    static int Roda(int i, int d, int n)
    {
        return n == 0 ? 0 : ((i + d) % n + n) % n;
    }

    void VerConfig(int qual = 0, int linha = -1)
    {
        bool nova = modo != "config";
        daConfig = false;
        if (nova)
        {
            Toque.Tocar("abrir");
            escolhi.Clear();
            LerSaidas();
        }
        cfgMesa = false;
        cfgQual = qual;
        cfgLinha = linha;
        modo = "config";
        opcoes.Clear();
        telaApps.RenderTransform = Transform.Identity;
        MontarConfig();
        Sumir(veu, 260);
        Surgir(telaApps, 380);
        Anima(frente, OpacityProperty, 0, 220);
        Anima(marca, OpacityProperty, 1, 260);
    }
    void MontarConfig()
    {
        telaApps.Children.Clear();
        assuntos.Clear();
        assuntoCor.Clear();
        telaApps.Children.Add(FundoLargo());
        var arte = fichas.Count > 0 ? Cinza(fichas[sel].Fundo) : null;
        if (arte != null)
        {
            var im = Arte();
            im.Source = arte;
            im.Opacity = 0.2;
            Encaixar(im);
            telaApps.Children.Add(im);
        }
        telaApps.Children.Add(
            Sombra(new Point(0, 0), new Point(0, 1), new[] { 0, 0.55, 1 }, new byte[] { 150, 210, 250 }));
        if (fichas.Count > 0)
        {
            var tom = TomDe(fichas[sel]);
            double mx = Math.Max(1.0, Math.Max((double)tom.R, Math.Max((double)tom.G, (double)tom.B)));
            Func<byte, Color> cl = al => Color.FromArgb(al, (byte)(120 * tom.R / mx),
                                                        (byte)(120 * tom.G / mx), (byte)(120 * tom.B / mx));
            var luz = new RadialGradientBrush { Center = new Point(0.86, 0.04),
                                                GradientOrigin = new Point(0.86, 0.04), RadiusX = 0.85,
                                                RadiusY = 0.95 };
            luz.GradientStops.Add(new GradientStop(cl(150), 0));
            luz.GradientStops.Add(new GradientStop(cl(62), 0.45));
            luz.GradientStops.Add(new GradientStop(cl(0), 1));
            telaApps.Children.Add(
                new Rectangle { Width = 1920, Height = 1080, Fill = luz, IsHitTestVisible = false });
        } // a luz da cor do jogo escolhido, como no resto do console
        var t = Texto("Configurações", 30, FontWeights.SemiBold, Calor.CREME);
        Por(t, X0 + 62, 62);
        telaApps.Children.Add(t);
        double y = 178;
        for (int i = 0; i < ASSUNTOS.Length; i++)
        {
            int k = i;
            var g = Lado();
            g.Margin = new Thickness(22, 0, 22, 2);
            g.VerticalAlignment = VerticalAlignment.Center;
            var ic = Desenho(ASDES[ASSUNTOS[i]], 28);
            ic.Margin = new Thickness(0, 1, 18, 0);
            g.Children.Add(ic);
            var x = Texto(ASSUNTOS[i], 24, FontWeights.SemiBold, Calor.CREME);
            g.Children.Add(x);
            var c = new[] { new SolidColorBrush(Colors.Transparent), new SolidColorBrush(Calor.CREME) };
            x.Foreground = c[1];
            Pintar(ic, c[1]);
            var b = new Border { Width = 360, Height = 68, CornerRadius = new CornerRadius(12),
                                 Background = c[0], Child = g };
            Por(b, X0, y);
            telaApps.Children.Add(b);
            assuntos.Add(b);
            assuntoCor.Add(c);
            b.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                cfgMesa = false;
                cfgQual = k;
                cfgLinha = -1;
                EncherConfig();
            };
            y += 76;
        }
        cfgAviso = Texto("", 19, FontWeights.Normal, CLARO);
        cfgAviso.Width = CL;
        Por(cfgAviso, CX, 948);
        telaApps.Children.Add(cfgAviso);
        cfgLado = null;
        EncherConfig();
        var pe = new Grid { Width = 1920 - 2 * X0 };
        cfgPe = Lado();
        cfgPe.HorizontalAlignment = HorizontalAlignment.Right;
        pe.Children.Add(cfgPe);
        Por(pe, X0, 996);
        telaApps.Children.Add(pe);
        MarcarConfig(true);
    }
    StackPanel cfgPe;
    void EncherConfig()
    {
        if (cfgLado != null)
        {
            var velho = cfgLado;
            Sumir(velho, 160, true);
        }
        cfgLado = new Canvas { Width = CL, Height = 740 };
        Por(cfgLado, CX, 178);
        telaApps.Children.Add(cfgLado);
        ajustes.Clear();
        ajustes.AddRange(DoAssunto(cfgQual));
        cfgLinha = Math.Min(cfgLinha, ajustes.Count - 1);
        double passoLinha = Math.Min(76, cfgLado.Height / Math.Max(1, ajustes.Count));
        double alturaLinha = passoLinha - (passoLinha < 70 ? 4 : 8);
        double y = 0;
        for (int i = 0; i < ajustes.Count; i++)
        {
            int k = i;
            var a = ajustes[i];
            a.Chapa = new SolidColorBrush(Color.FromArgb(15, 255, 243, 226));
            a.Tinta = new SolidColorBrush(Calor.CREME);
            var g = new DockPanel { Margin = new Thickness(28, 0, 28, 2) };
            if (a.Ligado != null)
            {
                a.X = new TranslateTransform();
                a.Bola = new Border { Width = 24,
                                      Height = 24,
                                      CornerRadius = new CornerRadius(12),
                                      HorizontalAlignment = HorizontalAlignment.Left,
                                      Margin = new Thickness(3, 0, 0, 0),
                                      RenderTransform = a.X };
                a.Trilho = new Border { Width = 58, Height = 30, CornerRadius = new CornerRadius(15),
                                        VerticalAlignment = VerticalAlignment.Center, Child = a.Bola };
                DockPanel.SetDock(a.Trilho, Dock.Right);
                g.Children.Add(a.Trilho);
            }
            else
            {
                var v = Lado();
                v.VerticalAlignment = VerticalAlignment.Center;
                if (a.Barra != null)
                {
                    var tr = new Grid { Width = 260, Height = 8, Margin = new Thickness(0, 3, 22, 0) };
                    tr.Children.Add(
                        new Rectangle { RadiusX = 4, RadiusY = 4, Fill = a.Tinta, Opacity = 0.2 });
                    a.Cheio = new Rectangle { RadiusX = 4, RadiusY = 4, Fill = a.Tinta,
                                              HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
                    tr.Children.Add(a.Cheio);
                    v.Children.Add(tr);
                }
                a.V = Texto("", 22, FontWeights.SemiBold, Calor.CREME);
                a.V.Foreground = a.Tinta;
                a.V.MaxWidth = 560;
                a.V.TextTrimming = TextTrimming.CharacterEllipsis;
                v.Children.Add(a.V);
                DockPanel.SetDock(v, Dock.Right);
                g.Children.Add(v);
            }
            if (a.Figura != null)
            {
                var im = new Image { Source = a.Figura, Width = 44, Height = 44,
                                     Margin = new Thickness(-4, 2, 20, 0),
                                     VerticalAlignment = VerticalAlignment.Center };
                DockPanel.SetDock(im, Dock.Left);
                g.Children.Add(im);
            }
            var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center,
                                     Margin = new Thickness(0, 0, 30, 0) };
            a.T = Texto(a.Nome, 24, FontWeights.SemiBold, Calor.CREME);
            a.T.Foreground = a.Tinta;
            a.T.TextTrimming = TextTrimming.CharacterEllipsis;
            p.Children.Add(a.T);
            a.N = Texto("", 18, FontWeights.Normal, Calor.CREME);
            a.N.Foreground = a.Tinta;
            a.N.Opacity = 0;
            a.N.Height = 0;
            a.N.TextTrimming = TextTrimming.CharacterEllipsis;
            p.Children.Add(a.N);
            g.Children.Add(p);
            a.B = new Border { Width = CL, Height = alturaLinha, CornerRadius = new CornerRadius(14),
                               Background = a.Chapa, Child = g };
            Por(a.B, 0, y);
            cfgLado.Children.Add(a.B);
            a.B.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                cfgLinha = k;
                MarcarConfig(false);
                UsarAjuste(1);
            };
            y += passoLinha;
            EscreverAjuste(a, true);
        }
        cfgAviso.Text = "";
        cfgLado.Opacity = 0;
        Surgir(cfgLado, 260);
        if (cfgPe != null)
            MarcarConfig(false);
    }
    void EscreverAjuste(Ajuste a, bool ja)
    {
        a.N.Text = a.Sub == null ? "" : a.Sub() ?? "";
        Explica(a.N, a.N.Text != "" && ajustes.IndexOf(a) == cfgLinha, ja);
        if (a.V != null)
            a.V.Text = a.Valor == null                     ? "\u203A"
                       : a.Muda != null && a.Barra == null ? "\u2039  " + Idioma.T(a.Valor()) + "  \u203A"
                                                           : a.Valor();
        if (a.Cheio != null)
            Anima(a.Cheio, FrameworkElement.WidthProperty, 260 * a.Barra(), ja ? 0 : 200);
        if (a.Ligado != null)
        {
            bool l = a.Ligado();
            a.Trilho.Background = a.Tinta.Clone();
            int k = ajustes.IndexOf(a);
            bool s = k == cfgLinha;
            var c = s ? CHAO : Calor.CREME;
            a.Trilho.Background = new SolidColorBrush(Color.FromArgb((byte)(l ? 255 : 60), c.R, c.G, c.B));
            a.Bola.Background = l ? s ? Calor.Creme : new SolidColorBrush(CHAO) : new SolidColorBrush(c);
            if (ja)
            {
                a.X.BeginAnimation(TranslateTransform.XProperty, null);
                a.X.X = l ? 28 : 0;
            }
            else
                Anima(a.X, TranslateTransform.XProperty, l ? 28 : 0, 200);
        }
    }
    void MarcarConfig(bool ja)
    {
        for (int i = 0; i < assuntos.Count; i++)
        {
            bool s = i == cfgQual, foco = s && cfgLinha < 0;
            Cobrir(assuntoCor[i][0], foco ? Calor.FOCO
                                     : s  ? Color.FromArgb(34, 255, 243, 226)
                                          : Color.FromArgb(0, 255, 243, 226));
            Cobrir(assuntoCor[i][1], foco ? CHAO : Calor.CREME);
            Anima(assuntos[i], OpacityProperty, s ? 1 : 0.62, 170);
        }
        for (int i = 0; i < ajustes.Count; i++)
        {
            bool s = i == cfgLinha;
            Cobrir(ajustes[i].Chapa, s ? Calor.FOCO : Color.FromArgb(15, 255, 243, 226));
            Cobrir(ajustes[i].Tinta, s ? CHAO : Calor.CREME);
            EscreverAjuste(ajustes[i], ja);
        }
        if (cfgPe == null)
            return;
        cfgPe.Children.Clear();
        if (cfgLinha >= 0)
        {
            var a = ajustes[cfgLinha];
            if (a.Muda != null && a.Ligado == null)
            {
                var x = Texto("\u2190  \u2192   Mudar", 20, FontWeights.Normal, Color.FromRgb(238, 224, 206));
                x.VerticalAlignment = VerticalAlignment.Center;
                x.Margin = new Thickness(0, 0, 30, 0);
                cfgPe.Children.Add(x);
                if (a.Cala != null)
                    Dica(cfgPe, Tecla.Ok, "Silenciar");
            }
            else
                Dica(cfgPe, Tecla.Ok, a.Ligado != null ? a.Ligado() ? "Desligar" : "Ligar" : "Abrir");
        }
        else
            Dica(cfgPe, Tecla.Ok, "Escolher");
        Dica(cfgPe, Tecla.Voltar, "Voltar", true);
    }
    void UsarAjuste(int d)
    {
        var a = ajustes[cfgLinha];
        cfgAviso.Text = "";
        if (a.Muda != null)
        {
            Toque.Tocar("trocar");
            a.Muda(d);
            MarcarConfig(false);
        }
        else if (a.Abre != null)
        {
            Toque.Tocar("escolher");
            daConfig = true;
            a.Abre();
        }
    }
    void NaConfig(Tecla t)
    {
        if (cfgMesa)
        {
            if (t == Tecla.Voltar)
            {
                Toque.Tocar("voltar");
                AbrirMesa(false);
                return;
            }
            if (t == Tecla.Ok && cfgLinha >= 0 && ajustes[cfgLinha].Cala != null)
            {
                Toque.Tocar("trocar");
                ajustes[cfgLinha].Cala();
                MarcarConfig(false);
                return;
            }
            if (t == Tecla.L1 || t == Tecla.R1)
                cfgMesa = false;
        }
        if (t == Tecla.Voltar)
        {
            Toque.Tocar("voltar");
            if (cfgLinha >= 0)
            {
                cfgLinha = -1;
                MarcarConfig(false);
            }
            else
                SairApps();
            return;
        }
        if (t == Tecla.L1 || t == Tecla.R1)
        {
            cfgQual = Roda(cfgQual, t == Tecla.R1 ? 1 : -1, ASSUNTOS.Length);
            cfgLinha = -1;
            Toque.Tocar("aba");
            EncherConfig();
            return;
        }
        if (cfgLinha < 0)
        {
            if (t == Tecla.Ok || t == Tecla.Dir)
            {
                cfgLinha = 0;
                Toque.Tocar("mover");
                MarcarConfig(false);
                return;
            }
            int n = cfgQual + (t == Tecla.Baixo ? 1 : t == Tecla.Cima ? -1 : 0);
            if (n == cfgQual || n < 0 || n >= ASSUNTOS.Length)
                return;
            cfgQual = n;
            Toque.Tocar("mover");
            EncherConfig();
            return;
        }
        if (t == Tecla.Cima || t == Tecla.Baixo)
        {
            int n = Math.Max(0, Math.Min(ajustes.Count - 1, cfgLinha + (t == Tecla.Baixo ? 1 : -1)));
            if (n != cfgLinha)
            {
                cfgLinha = n;
                Toque.Tocar("mover");
                MarcarConfig(false);
            }
            return;
        }
        var a = ajustes[cfgLinha];
        if (t == Tecla.Ok)
            UsarAjuste(1);
        else if ((t == Tecla.Esq || t == Tecla.Dir) && a.Muda != null && a.Ligado == null)
            UsarAjuste(t == Tecla.Dir ? 1 : -1);
        else if (t == Tecla.Esq)
        {
            cfgLinha = -1;
            Toque.Tocar("mover");
            MarcarConfig(false);
        }
    }

    // ---- Som: as saidasSom ligadas e o que a escolhida aceita, lidos fora da linha da tela
    List<KeyValuePair<string, string>> saidasSom = new List<KeyValuePair<string, string>>();
    string saida;
    List<Audio.Formato> aceitos = new List<Audio.Formato>();
    Audio.Formato emUso;
    int leuSom;
    void LerSaidas()
    {
        int vez = ++leuSom;
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                try
                {
                    var l = Audio.Ativas().OrderBy(x => x.Value).ToList();
                    var p = Audio.Padrao();
                    var f = Audio.EmUso(p);
                    var ac = Audio.Aceitos();
                    Dispatcher.BeginInvoke((Action)(() =>
                                                    {
                                                        if (vez != leuSom)
                                                            return;
                                                        saidasSom = l;
                                                        saida = p;
                                                        emUso = f;
                                                        aceitos = ac;
                                                        if (modo == "config" && cfgQual == 0)
                                                        {
                                                            if (!cfgMesa &&
                                                                ajustes.Count != DoAssunto(0).Count())
                                                                EncherConfig();
                                                            else
                                                                MarcarConfig(false);
                                                        }
                                                    }));
                }
                catch (Exception)
                {
                }
            });
    }
    static string NomeSaida(KeyValuePair<string, string> x, List<KeyValuePair<string, string>> todas)
    {
        if (todas.Count(y => y.Value == x.Value) < 2)
            return x.Value;
        var a = Audio.Aparelho(x.Key);
        return a == "" ? x.Value : x.Value + " (" + a + ")";
    }
    void PorFormato(Audio.Formato f)
    {
        if (f == null || f.Igual(emUso))
            return;
        if (Audio.Usar(saida, f))
            emUso = f;
        else
            cfgAviso.Text = "Esta saída não aceitou a troca. Ficou como estava.";
    }
    // Mudou as caixas: fica a qualidade mais parecida que a saida aceita.
    static Audio.Formato Perto(IEnumerable<Audio.Formato> l, Audio.Formato f)
    {
        return l.OrderBy(x => Math.Abs(x.Hz - f.Hz)).ThenBy(x => Math.Abs(x.Bits - f.Bits)).FirstOrDefault();
    }

    // Dentro de Som: uma barra para cada programa que faz som.
    bool cfgMesa;
    void AbrirMesa(bool sim)
    {
        cfgMesa = sim;
        cfgLinha = sim ? 0 : 1;
        EncherConfig();
        daConfig = false;
    }
    IEnumerable<Ajuste> DaMesa()
    {
        yield return new Ajuste { Nome = "Volume geral",
                                  Valor = () => Audio.Mudo() ? "Mudo" : Math.Max(0, volume) + "%",
                                  Barra = () => Audio.Mudo() ? 0 : Math.Max(0, volume) / 100.0,
                                  Muda =
                                      d =>
                                  {
                                      volume = Math.Max(0, Math.Min(100, volume + 5 * d));
                                      Audio.Volume(volume);
                                      if (d > 0 && Audio.Mudo())
                                          Audio.Mudo(false);
                                  },
                                  Cala = () => Audio.Mudo(!Audio.Mudo()) };
        foreach (var c0 in Audio.Mesa().Take(7))
        {
            var c = c0;
            yield return new Ajuste { Nome = c.Nome,
                                      Figura = Audio.Figura(c),
                                      Sub = () => c.Toca ? "Com som agora" : null,
                                      Valor = () => c.Mudo ? "Mudo" : c.Volume + "%",
                                      Barra = () => c.Mudo ? 0 : c.Volume / 100.0,
                                      Muda = d => Audio.Por(c, c.Volume + 5 * d),
                                      Cala = () => Audio.Calar(c) };
        }
    }
    IEnumerable<Ajuste> DoAssunto(int q)
    {
        if (q == 0 && cfgMesa)
        {
            foreach (var x in DaMesa())
                yield return x;
            yield break;
        }
        if (q == 0)
        {
            yield return new Ajuste { Nome = "Volume",
                                      Valor = () => Audio.Mudo() ? "Mudo" : Math.Max(0, volume) + "%",
                                      Barra = () => Audio.Mudo() ? 0 : Math.Max(0, volume) / 100.0,
                                      Muda = d =>
                                      {
                                          volume = Math.Max(0, Math.Min(100, volume + 5 * d));
                                          Audio.Volume(volume);
                                          if (d > 0 && Audio.Mudo())
                                              Audio.Mudo(false);
                                      } };
            yield return new Ajuste { Nome = "Volume de cada app",
                                      Sub = () => "Jogo, música, conversa e navegador, um por um",
                                      Abre = () => AbrirMesa(true) };
            yield return new Ajuste {
                Nome = "Onde o som sai", Sub = () => "TV, monitor, caixa ou fone",
                Valor = () => saidasSom.Any(x => x.Key == saida)
                                  ? NomeSaida(saidasSom.First(x => x.Key == saida), saidasSom)
                                  : "Lendo",
                Muda =
                    d =>
                {
                    if (saidasSom.Count < 2)
                        return;
                    var n = saidasSom[Roda(saidasSom.FindIndex(x => x.Key == saida), d, saidasSom.Count)];
                    if (Audio.Usar(n.Key))
                    {
                        saida = n.Key;
                        volume = Audio.Volume();
                        LerSaidas();
                    }
                }
            };
            var tipos = aceitos.Select(x => x.Canais).Distinct().ToList();
            if (emUso != null && tipos.Count > 0)
                yield return new Ajuste { Nome = "Tipo de som",
                                          Sub = () => tipos.Count > 1 ? "Quantas caixas o jogo usa"
                                                                      : "Esta saída só tem um tipo",
                                          Valor = () => emUso.Som,
                                          Muda = d =>
                                          {
                                              if (tipos.Count < 2)
                                                  return;
                                              int c =
                                                  tipos[Roda(tipos.IndexOf(emUso.Canais), d, tipos.Count)];
                                              PorFormato(Perto(aceitos.Where(x => x.Canais == c), emUso));
                                          } };
            var quais = emUso == null ? new List<Audio.Formato>()
                                      : aceitos.Where(x => x.Canais == emUso.Canais)
                                            .OrderBy(x => x.Hz)
                                            .ThenBy(x => x.Bits)
                                            .ToList();
            if (quais.Count > 0)
                yield return new Ajuste { Nome = "Qualidade", Sub = () => "Para jogos, 48 kHz é o natural",
                                          Valor = () => emUso.Nivel,
                                          Muda = d =>
                                          {
                                              var l = aceitos.Where(x => x.Canais == emUso.Canais)
                                                          .OrderBy(x => x.Hz)
                                                          .ThenBy(x => x.Bits)
                                                          .ToList();
                                              if (l.Count > 1)
                                                  PorFormato(
                                                      l[Roda(l.FindIndex(x => x.Igual(emUso)), d, l.Count)]);
                                          } };
            yield return new Ajuste { Nome = "Som espacial e efeitos",
                                      Sub = () => "Na tela do Windows, com o controle",
                                      Abre = () =>
                                      {
                                          daCasa = true;
                                          AbrirPrograma("Som", "ms-settings:sound-defaultoutputproperties",
                                                        null);
                                      } };
            yield return new Ajuste {
                Nome = "Sons do app", Sub = () => "O modo noturno deixa tudo bem baixinho",
                Valor = () => !Toque.Ligado         ? "Desligados"
                              : Toque.Modo == "sim" ? "Noturno"
                              : Toque.Modo == "nao" ? "Ligados"
                                                    : "Noturno das 22h às 7h",
                Muda =
                    d =>
                {
                    int i = Roda(
                        !Toque.Ligado ? 3 : Array.IndexOf(new[] { "nao", "auto", "sim" }, Toque.Modo), d, 4);
                    Toque.Escolher(i < 3, i < 3 ? new[] { "nao", "auto", "sim" }[i] : Toque.Modo);
                }
            };
            yield return Chave("Pausar a música ao abrir um jogo", "Dá para tocar de novo no menu do jogo",
                               () => Tocador.PausaNoJogo(dir), v => Tocador.PorPausa(dir, v));
            yield return ChaveApp("som", "Som acompanha a tela", "Jogo na TV, som na TV");
        }
        else if (q == 1)
        {
            yield return new Ajuste { Nome = "Modo",
                                      Sub =
                                          () =>
                                      {
                                          var m = ModoAgora();
                                          return m == "silencioso" ? "Menos calor e barulho. O FPS pode cair"
                                                 : m == "equilibrado"
                                                     ? "Força quando precisa, descanso quando dá"
                                                 : m == "maximo" ? "Tudo para o jogo. A ventoinha pode subir"
                                                                 : "Você misturou os ajustes";
                                      },
                                      Valor = () => Modos.Nome(ModoAgora()),
                                      Muda =
                                          d =>
                                      {
                                          int i = Array.IndexOf(Modos.TODOS, ModoAgora());
                                          PorModo(Modos.TODOS[i < 0 ? 2 : Roda(i, d, 3)]);
                                      } };
            yield return ChaveApp("turbo", "Turbo", "Programas de fundo cedem a vez durante o jogo");
            yield return ChaveApp("graficos", "Melhores gráficos sozinho",
                                  "Ajusta cada jogo pelo FPS e pela folga da placa");
            yield return new Ajuste { Nome = "Otimização máxima em todos os jogos",
                                      Sub = () => "Ajusta os jogos offline para as suas peças",
                                      Valor = () => Todos.Ligado(dir) ? "Ligado" : "Desligado",
                                      Abre = () =>
                                      {
                                          Sumir(telaApps, 260);
                                          Anima(frente, OpacityProperty, 1, 260);
                                          VerTodos();
                                      } };
            yield return new Ajuste {
                Nome = "Efeitos visuais",
                Sub = () => Efeitos.Modo == "completos" ? "Todas as animações, em qualquer PC"
                            : Efeitos.Modo == "leves"   ? "Menos animações, tela mais leve"
                            : Efeitos.Leve > 0          ? "O app viu a tela engasgar e deixou mais leve"
                                                        : "Se a tela engasgar, o app deixa mais leve",
                Valor = () => Efeitos.Modo == "auto"    ? "Automático"
                              : Efeitos.Modo == "leves" ? "Leves"
                                                        : "Completos",
                Muda =
                    d =>
                {
                    Efeitos.Escolher(dir,
                                     Efeitos.MODOS[Roda(Array.IndexOf(Efeitos.MODOS, Efeitos.Modo), d, 3)]);
                    PorEfeitos();
                }
            };
            yield return new Ajuste {
                Nome = Idioma.Qual == "en" ? "Clear image cache" : "Liberar cache de imagens",
                Sub = () => Idioma.Qual == "en" ? "Removes cached artwork from memory only" :
                    "Libera o cache da RAM. Capas e capturas ficam no disco.",
                Valor = () => (CacheVisual() / 1048576.0).ToString("0.0") + " MiB",
                Abre = () =>
                {
                    daConfig = false;
                    EnxugarArtes(true);
                    MarcarConfig(false);
                    cfgAviso.Text = Idioma.Qual == "en" ? "Image cache cleared" : "Cache de imagens liberado";
                    Memoria.Soltar(false);
                }
            };
            yield return new Ajuste { Nome = "Raio-x dos jogos",
                                      Sub = () => "Quais engasgaram na última partida e o que fazer",
                                      Abre = () =>
                                      {
                                          Sumir(telaApps, 260);
                                          Anima(frente, OpacityProperty, 1, 260);
                                          VerRaios();
                                      } };
            yield return new Ajuste { Nome = "Ver o PC agora", Sub = () => "Temperatura, uso e memória",
                                      Abre = () =>
                                      {
                                          Sumir(telaApps, 260);
                                          Anima(frente, OpacityProperty, 1, 260);
                                          VerSaude();
                                      } };
        }
        else if (q == 2)
        {
            yield return new Ajuste { Nome = "Personalizar a tela inicial",
                                      Sub = () => "Estilo, capas, fundo, botões e música de abertura",
                                      Abre = () =>
                                      {
                                          daConfig = false;
                                          SairApps();
                                          VerPersonalizar();
                                      } };
            yield return Chave("Abrir direto, sem launcher", "Pula a janela do launcher nos jogos que deixam",
                               () => Direto.Todos(dir),
                               v =>
                               {
                                   Direto.Escolher(dir, "*", v);
                                   MontarAcoes();
                               });
            yield return Chave("Copiar os jogos salvos",
                               "Guarda uma cópia do seu progresso depois de cada partida",
                               () => Saves.Ligado(dir), v => Saves.PorLigado(dir, v));
            yield return ChaveApp("menu", "Menu por cima do jogo",
                                  "Segure Create + Options, ou View + Menu no Xbox");
            yield return new Ajuste {
                Nome = "Aviso de conquista",
                Sub = () => !Opc("conquistas") ? "Só o da Steam aparece"
                            : LugarAviso.Ler(dir) == "centro"
                                ? "Com som, sem cobrir o da Steam"
                                : "Com som. Escolha o canto em que a Steam mostra o dela",
                Valor = () => Opc("conquistas") ? LugarAviso.Nome(LugarAviso.Ler(dir)) : "Desligado",
                Muda =
                    d =>
                {
                    int n = LugarAviso.TODOS.Length,
                        k = Roda(Opc("conquistas") ? Array.IndexOf(LugarAviso.TODOS, LugarAviso.Ler(dir)) : n,
                                 d, n + 1);
                    if (k < n && !LugarAviso.Por(dir, LugarAviso.TODOS[k]))
                    {
                        cfgAviso.Text = "Não consegui guardar a escolha.";
                        return;
                    }
                    if (Opc("conquistas") != k < n)
                        PorOpc("conquistas", k < n);
                }
            };
            yield return new Ajuste { Nome = "Ver um exemplo do aviso",
                                      Sub = () => "A sua última conquista, com o som",
                                      Abre = () =>
                                      {
                                          if (Mapa.Teste == null && !AvisoConquista.NaTela)
                                              AvisoConquista.Provar(dir);
                                      } };
        }
        else if (q == 3)
        {
            bots = Botoes.Ler(dir);
            yield return new Ajuste { Nome = "Testar o controle",
                                      Sub = () =>
                                          "Botões, analógicos e gatilhos na hora, e acerta a folga do seu",
                                      Abre = VerTestador };
            yield return new Ajuste { Nome = "Botões nos aplicativos",
                                      Sub = () => "Navegador, Discord, Spotify e os seus programas",
                                      Abre = () => VerBotoesApp(0) };
            yield return new Ajuste { Nome = Idioma.Qual == "en" ? "Game profiles" : "Perfis por jogo",
                                      Sub = () => Idioma.Qual == "en" ? "Action, mouse or native controls" : "Ação, mouse ou controle nativo",
                                      Abre = VerJogosControle };
            yield return Chave("Moldura nos aplicativos", "Anda de botão em botão, sem ponteiro",
                               () => bots.Moldura,
                               v =>
                               {
                                   bots.Moldura = v;
                                   bots.Guardar(dir);
                               });
            yield return Chave("Usar o mouse", "Mexa nele e ele aparece. O botão direito volta",
                               () => comRato, PorRato);
            yield return new Ajuste { Nome = "Velocidade do ponteiro",
                                      Valor = () =>
                                          char.ToUpper(VEL[bots.Vel - 1][0]) + VEL[bots.Vel - 1].Substring(1),
                                      Muda = d =>
                                      {
                                          bots.Vel = Math.Max(1, Math.Min(5, bots.Vel + d));
                                          bots.Guardar(dir);
                                      } };
            yield return Chave("Setas pulam de botão em botão", "Desligado, valem como as setas do teclado",
                               () => bots.Pula,
                               v =>
                               {
                                   bots.Pula = v;
                                   bots.Guardar(dir);
                               });
            yield return ChaveApp("ps_desliga", "Segurar PS desliga o controle",
                                  "3 segundos, em qualquer tela. No Xbox, o botão Xbox");
            yield return ChaveApp("aviso_controle", "Aviso de controle conectado",
                                  "No canto, com som, em qualquer tela");
            yield return ChaveApp("ps3", "Botão PS 3 vezes abre o modo imersão",
                                  "Na área de trabalho, com PS ou com o botão Xbox");
            yield return Chave("Abrir Game Bar com PS/Xbox",
                "Atalho do Windows. Desligue se aparecer o aviso ms-gamingoverlay. O menu PS continua ativo.",
                Janela.PSnaGameBar, v =>
                {
                    if (!Janela.PreferirGameBar(v))
                        cfgAviso.Text = v ? "Game Bar indisponível." : "Não foi possível alterar o atalho do Windows.";
                });
            yield return new Ajuste {
                    Nome = "DS5Dongle (DualSense)",
                    Sub = () => Idioma.Qual == "en"
                                    ? "DualSense · USB-C or DS5Dongle"
                                    : "DualSense · cabo USB-C ou DS5Dongle",
                    Abre = () => VerDS5Hub(0, null, false)
                };
        }
        else if (ASSUNTOS[q] == "Telas")
        {
            yield return Chave(
                "Só uma tela ligada por vez", "Desligado, as duas ficam ligadas lado a lado",
                () => Quantas.Ler(dir) == "uma",
                v =>
                {
                    if (!MandarTelas(v ? "uma" : "duas"))
                        cfgAviso.Text =
                            "O app ao lado do relógio não respondeu. Abra o TelaJogos e tente de novo.";
                });
            yield return ChaveApp("auto", "Ir para a tela do jogo",
                                  "Cada jogo abre na tela que você escolheu para ele");
            yield return new Ajuste { Nome = "Passar a imagem para a outra tela",
                                      Sub = () => "Só agora, sem mudar os jogos",
                                      Abre = () =>
                                      {
                                          daConfig = false;
                                          Pedido.Mandar(dir, "alternar");
                                      } };
            yield return new Ajuste {
                Nome = "Tela do modo imersão",
                Sub = () => "Vale na próxima vez que ele abrir. Ao sair, a imagem volta",
                Valor = () => TelaConsole.Nome(TelaConsole.Ler(dir)),
                Muda = d =>
                    TelaConsole.Gravar(dir, TelaConsole.Rodar(TelaConsole.Ler(dir), d, TelaConsole.Opcoes()))
            };
            yield return new Ajuste {
                Nome = "Tela da janela do app",
                Sub = () => "Vale na próxima vez que ela abrir. Ao fechar, a imagem volta",
                Valor = () => TelaConsole.Nome(TelaConsole.Ler(dir, true)),
                Muda = d => TelaConsole.Gravar(
                    dir, TelaConsole.Rodar(TelaConsole.Ler(dir, true), d, TelaConsole.Opcoes()), true)
            };
            yield return ChaveApp("troca_ctl", "Trocar de tela pelo controle",
                                  "Segure L3 + R3 por 1 segundo e meio, em qualquer lugar");
        }
        else if (ASSUNTOS[q] == "Sobre")
        {
            yield return DaNova();
            yield return Chave("Avisar de versão nova",
                               "Olha no GitHub uma vez por dia. Nunca instala sozinho",
                               () => Atualiza.Avisa(dir), v => Atualiza.PorAvisa(dir, v));
            yield return new Ajuste { Nome = "Apoiar o projeto",
                                      Sub = () => "O app é de graça. Quem quiser ajuda pelo Ko-fi",
                                      Abre = VerApoio };
            yield return ChaveApp("alexa", "Controle pela Alexa (rede local)",
                                  "Grátis e sem nuvem. Veja o passo a passo abaixo");
            yield return new Ajuste { Nome = "Como conectar a Alexa",
                                      Sub =
                                          () =>
                                      {
                                          var st = AlexaLocal.LerEstado(dir);
                                          return st.StartsWith("ativo|")
                                                     ? "Ativa em http://" + st.Split('|')[1] + ":" +
                                                           st.Split('|')[2]
                                                     : "Veja o passo a passo e os comandos de voz";
                                      },
                                      Abre = VerAlexa };
            yield return new Ajuste { Nome = "Desinstalar o TelaJogos",
                                      Sub = () => "Remove o app e atalhos sem mexer nos seus jogos",
                                      Abre = VerDesinstalar };
        }
        else
        {
            yield return new Ajuste { Nome = "Procurar jogos neste PC",
                                      Sub = () => "Varre os discos e olha as contas da Steam, Epic e GOG",
                                      Abre = () =>
                                      {
                                          Sumir(telaApps, 260);
                                          Anima(frente, OpacityProperty, 1, 260);
                                          VerVarrer();
                                      } };
            yield return Chave("Buscar capas na internet",
                               "Para jogos de outras lojas. Só o nome do jogo é enviado à loja da Steam",
                               () => Artista.Ligada(dir),
                               v =>
                               {
                                   Artista.PorLigada(dir, v);
                                   if (v)
                                       BuscarCapas();
                               });
            yield return ChaveApp("aviso_baixar", "Aviso de download",
                                  "O progresso no canto da tela. Some durante o jogo");
            yield return ChaveApp("aviso_fone", "Aviso de headset no controle",
                                  "Pergunta se quer passar o som e o microfone para ele");
            yield return Chave(
                "Iniciar com o Windows", "O PC já liga nesta tela", () => Junto.Ligado(dir),
                v =>
                {
                    if (Mapa.Teste != null || Pedido.Mandar(dir, "direto", v ? "sim" : "nao"))
                        Junto.Marca = v;
                    else
                        cfgAviso.Text =
                            "O app ao lado do relógio não respondeu. Abra o TelaJogos e tente de novo.";
                });
            yield return ChaveApp("completo", "Modo imersão completo",
                                  "Esconde a área de trabalho enquanto o modo está aberto");
            yield return new Ajuste { Nome = "Seus atalhos", Sub = () => "Programas e sites na tela inicial",
                                      Abre = () => VerAtalhos() };
            if (Mapa.Teste == null)
                yield return new Ajuste {
                    Nome = "Papel de parede (Wallpaper Engine)",
                    Sub = () =>
                    {
                        var esc = WallpaperEngine.LerEscolha(dir);
                        return esc != null
                                   ? "Em uso: " + esc.Titulo
                                   : WallpaperEngine.Instalado()
                                         ? "Use seus wallpapers animados do Wallpaper Engine no fundo do app"
                                         : "Personalize o fundo com vídeo, imagem ou Wallpaper Engine";
                    },
                    Abre = () => VerWallpaper(0, null)
                };
            yield return new Ajuste {
                Nome = "Aviso de pausa", Sub = () => "Um lembrete curto por cima do jogo",
                Valor = () => Pausa.Nome(Pausa.Ler(dir)),
                Muda = d =>
                    Pausa.Por(dir, Pausa.TEMPOS[Roda(Array.IndexOf(Pausa.TEMPOS, Pausa.Ler(dir)), d, 4)])
            };
        }
    }
    static readonly string[] DS5_CORES_NOME = { "Deixar o jogo escolher", "Âmbar", "Azul PS", "Vermelho", "Verde", "Roxo", "Branco", "Apagado", "Acompanhar o layout" };
    static readonly string[] DS5_CORES_EN = { "Let game decide", "Amber", "PS Blue", "Red", "Green", "Purple", "White", "Off", "Follow layout" };
    static readonly string[] DS5_CORES_HEX = { "jogo", "#FFB254", "#0070FF", "#F03232", "#32DC6E", "#AA46FF", "#F0F0F0", "#000000", "layout" };
    static readonly string[] DS5_GAT_NOME = { "Deixar o jogo escolher", "Normal", "Resistência", "Arma (Clique)", "Arco & Flecha" };
    static readonly string[] DS5_GAT_EN = { "Let game decide", "Normal", "Resistance", "Weapon (Click)", "Bow & Arrow" };
    static readonly string[] DS5_GAT_ID = { "jogo", "normal", "resistencia", "arma", "arco" };
    int ds5CorIdx = Array.IndexOf(DS5_CORES_HEX, "layout"), ds5GatIdx;
    string origemDS5;
    void SairDS5()
    {
        Toque.Tocar("voltar");
        Fechar();
        if (origemDS5 == "apps") VerApps();
        else if (origemDS5 == "config") VerConfig(cfgQual, cfgLinha);
    }
    void VerDS5Hub(int qual, string aviso, bool dosApps)
    {
        if (modo != "ds5hub") origemDS5 = dosApps ? "apps" : daConfig || modo == "config" ? "config" : "";
        bool en = Idioma.Qual == "en";
        if (ds5Timer == null) IniciarPainelDS5();
        Painel("ds5hub", "DS5Dongle · DualSense", " ");
        ds5Texto = (TextBlock)painel.Children[1];
        ds5Aviso = aviso;
        MostrarSinalDS5();
        var corNome = en ? DS5_CORES_EN[ds5CorIdx] : DS5_CORES_NOME[ds5CorIdx];
        var gatNome = en ? DS5_GAT_EN[ds5GatIdx] : DS5_GAT_NOME[ds5GatIdx];
        Por((en ? "LED Color: " : "Cor do LED: ") + corNome,
            () =>
            {
                ds5CorIdx = (ds5CorIdx + 1) % DS5_CORES_HEX.Length;
                bool ok = SalvarDS5();
                if (!ok) ds5CorIdx = (ds5CorIdx + DS5_CORES_HEX.Length - 1) % DS5_CORES_HEX.Length;
                else ReiniciarLuz();
                var cn = en ? DS5_CORES_EN[ds5CorIdx] : DS5_CORES_NOME[ds5CorIdx];
                VerDS5Hub(0,
                          ok ? (en ? "LED set to: " + cn : "Cor do LED: " + cn)
                             : (en ? "Could not apply or save." : "Não foi possível aplicar ou salvar."),
                          dosApps);
            },
            "Estrela", en ? "Press to cycle LED color (RAM only, never writes to flash)"
                          : "Aperte para alternar a cor da barra de luz (nunca grava na flash)");
        Por((en ? "L2/R2 Triggers: " : "Gatilhos L2/R2: ") + gatNome,
            () =>
            {
                ds5GatIdx = (ds5GatIdx + 1) % DS5_GAT_ID.Length;
                bool ok = DS5Dongle.Gatilho(DS5_GAT_ID[ds5GatIdx]);
                if (!ok) ds5GatIdx = (ds5GatIdx + DS5_GAT_ID.Length - 1) % DS5_GAT_ID.Length;
                else ok = SalvarDS5();
                var gn = en ? DS5_GAT_EN[ds5GatIdx] : DS5_GAT_NOME[ds5GatIdx];
                VerDS5Hub(1,
                          ok ? (en ? "Triggers L2/R2: " + gn : "Gatilhos L2/R2: " + gn)
                             : (en ? "Could not apply or save." : "Não foi possível aplicar ou salvar."),
                          dosApps);
            },
            "Controle", en ? "Choose 'Let game decide' for native DualSense games"
                           : "Use 'Deixar o jogo escolher' em jogos com suporte nativo");
        Por(en ? "Test vibration" : "Testar vibração",
            () =>
            {
                bool ok = DS5Dongle.Vibrar();
                VerDS5Hub(2,
                          ok ? (en ? "Vibration pulse sent!" : "Pulso de vibração enviado!")
                             : (en ? "Could not apply or save." : "Não foi possível aplicar ou salvar."),
                          dosApps);
            },
            "Turbo", en ? "Sends a quick rumble pulse to test motors" : "Envia um pulso rápido para conferir os motores");
        Por(en ? "Check L3/R3 stick drift" : "Checar drift dos analógicos (L3/R3)",
            () =>
            {
                var s2 = ds5Estado;
                VerDS5Hub(3,
                          s2.DriftL >= 0
                              ? (en ? "Stick drift now — L3: " + s2.DriftL + "% · R3: " + s2.DriftR + "%"
                                    : "Leitura agora — L3: " + s2.DriftL + "% · R3: " + s2.DriftR + "%")
                              : (en ? "No signal from DualSense." : "Sem sinal do DualSense agora."),
                          dosApps);
            },
            "Medidor", en ? "Release both sticks and press to measure center error"
                          : "Solte os dois analógicos e aperte para medir o desvio do centro");
        Por(en ? "Restore HD Haptics (100%)" : "Restaurar Vibração HD (100%)",
            () =>
            {
                bool mudou = Mapa.Teste == null && Audio.GarantirHapticsDualSense(null);
                VerDS5Hub(4, mudou ? (en ? "HD audio restored." : "Áudio HD restaurado.")
                                   : (en ? "No audio change." : "Nenhuma alteração no áudio."),
                          dosApps);
            },
            "Som", en ? "Unmutes DualSense audio channels 3-4 used for HD vibration"
                      : "Garante que os canais 3-4 de vibração HD não fiquem mudos");
        bool drvOk = PonteXbox.DriverInstalado();
        bool xLig = PonteXbox.LigadoConfig(dir);
        Por(en ? (drvOk ? "Xbox 360 Bridge (old games): " + (xLig ? "ON" : "OFF")
                        : "Install ViGEmBus driver (for old games)")
               : (drvOk ? "Adaptador Xbox 360 (jogos antigos): " + (xLig ? "LIGADO" : "DESLIGADO")
                        : "Instalar driver ViGEmBus (para jogos antigos)"),
            () =>
            {
                if (!drvOk)
                {
                    PonteXbox.InstalarDriver();
                    VerDS5Hub(5,
                              en ? "Opening ViGEmBus installer via winget. After installing, turn this ON."
                                 : "Abrindo instalador oficial do ViGEmBus pelo winget. Após instalar, ligue aqui.",
                              dosApps);
                    return;
                }
                PonteXbox.PorConfig(dir, !xLig);
                VerDS5Hub(5,
                          !xLig ? (en ? "Xbox 360 Bridge ON: older games now recognize your DualSense automatically!"
                                      : "Adaptador Xbox 360 LIGADO: jogos antigos agora reconhecem seu PS5 automaticamente!")
                                : (en ? "Xbox 360 Bridge OFF." : "Adaptador Xbox 360 DESLIGADO."),
                          dosApps);
            },
            "Controle",
            drvOk ? (en ? "Makes old XInput-only games work with PS5 DualSense using one unified input"
                        : "Faz jogos antigos (XInput) funcionarem no controle de PS5 com uma entrada universal")
                  : (en ? "Required once to emulate an Xbox 360 controller for older PC games"
                        : "Necessário uma vez para o controle de PS5 funcionar em todos os jogos antigos"));
        Por((en ? "Low battery LED" : "LED de bateria fraca") + " · " +
            (ds5Alerta ? (en ? "On" : "Ligado") : (en ? "Off" : "Desligado")), () =>
            {
                ds5Alerta = !ds5Alerta;
                bool ok = SalvarDS5();
                if (!ok) ds5Alerta = !ds5Alerta;
                VerDS5Hub(6, ok ? null : (en ? "Could not save." : "Erro ao salvar."), dosApps);
            }, "Estrela", en ? "Red at 20% or less with a custom color" : "Vermelho até 20% com cor personalizada");
        Por(en ? "Back" : "Voltar",
            SairDS5,
            "Desfazer");
        opcao = Math.Min(qual, opcoes.Count - 1);
        PeDoPainel();
        Marcar();
    }
    MediaElement fundoVideo;
    WallpaperEngine.Papel wpAtivo;
    int wpEstado; // 0 = descarregado (0 MB GPU/RAM), 1 = pausado (0% decode), 2 = tocando
    void PararWallpaper()
    {
        wpEstado = 0;
        try
        {
            if (fundoVideo != null)
            {
                fundoVideo.Stop();
                fundoVideo.Close();
                fundoVideo.Source = null;
                fundoVideo.Visibility = Visibility.Collapsed;
            }
            fundoWeImg.Source = null;
            fundoWeImg.Visibility = Visibility.Collapsed;
        }
        catch (Exception)
        {
        }
    }
    void AplicarWallpaper()
    {
        if (Mapa.Teste != null)
            return;
        var p = WallpaperEngine.LerEscolha(dir);
        PararWallpaper();
        wpAtivo = p != null && !string.IsNullOrEmpty(p.Midia) && File.Exists(p.Midia) ? p : null;
        if (wpAtivo == null)
        {
            if (fichas.Count > 0 && sel >= 0 && sel < fichas.Count)
                Assentar(fichas[sel], 0, true);
            return;
        }
        fundoA.Source = null;
        fundoB.Source = null;
        LargarZoom();
        try
        {
            if (wpAtivo.EhVideo && fundoVideo != null)
            {
                RitmoWallpaper(true);
            }
            else
            {
                int larg = Efeitos.Leve > 0 ? 1280 : Math.Min(1920, W0 > 0 ? W0 : 1280);
                fundoWeImg.Source = Img(wpAtivo.Midia, larg);
                fundoWeImg.Visibility = Visibility.Visible;
            }
        }
        catch (Exception)
        {
        }
    }
    // Controla o video de fundo para gastar ~0% GPU/RAM quando fora da tela, em jogos, apps ou parado.
    void RitmoWallpaper(bool forcar = false)
    {
        if (wpAtivo == null || !wpAtivo.EhVideo || fundoVideo == null)
            return;
        int alvo;
        if (dentro || abrindo != null || Visibility != Visibility.Visible)
            alvo = 0; // descarrega decodificador de video e VRAM durante jogos/apps
        else if (Efeitos.Leve > 0 || dormindo || !IsActive || abertura != null ||
                 (modo != "" && modo != "wallpaper") || (DateTime.Now - mexeu).TotalSeconds >= (Efeitos.Modo == "completos" ? 60 : 15))
            alvo = 1; // pausa instantanea sem gastar GPU
        else
            alvo = 2; // tela inicial ou preview ativo
        if (!forcar && alvo == wpEstado)
            return;
        int antes = wpEstado;
        wpEstado = alvo;
        try
        {
            if (alvo == 0)
            {
                fundoVideo.Stop();
                fundoVideo.Close();
                fundoVideo.Source = null;
                fundoVideo.Visibility = Visibility.Collapsed;
                if (antes > 0)
                    Memoria.Soltar(false);
            }
            else if (alvo == 1)
            {
                if (fundoVideo.Source == null)
                {
                    fundoVideo.Source = new Uri(wpAtivo.Midia);
                    fundoVideo.Visibility = Visibility.Visible;
                }
                fundoVideo.Pause();
            }
            else
            {
                if (fundoVideo.Source == null)
                {
                    fundoVideo.Source = new Uri(wpAtivo.Midia);
                    fundoVideo.Visibility = Visibility.Visible;
                }
                fundoVideo.Play();
            }
        }
        catch (Exception)
        {
        }
    }
    void VerWallpaper(int qual, string aviso)
    {
        bool en = Idioma.Qual == "en";
        bool temWE = WallpaperEngine.Instalado();
        var atual = WallpaperEngine.LerEscolha(dir);
        string sub = (aviso != null ? aviso + "\n" : "") +
                     (atual != null
                          ? (en ? "Active: " + atual.Titulo : "Em uso: " + atual.Titulo)
                          : (en ? "Using default game artwork" : "Usando a arte de cada jogo (padrão)")) +
                     " · " + (temWE ? "Wallpaper Engine OK" : (en ? "Wallpaper Engine not installed" : "Wallpaper Engine não instalado")) +
                     "\n" + (en ? "Eco mode: auto-pauses & frees GPU/VRAM in games, apps, or when idle."
                                : "Modo econômico: pausa e libera GPU/VRAM ao abrir jogos, apps ou ficar inativo.");
        Painel("wallpaper", en ? "Wallpaper Engine & Background" : "Papel de parede (Wallpaper Engine)", sub);
        Por(en ? "Default (game artwork)" : "Padrão (arte dos jogos)",
            () =>
            {
                WallpaperEngine.GuardarEscolha(dir, null);
                AplicarWallpaper();
                VerWallpaper(0, en ? "Back to default game artwork." : "Voltou para a arte dos jogos.");
            },
            "Tela", en ? "Changes background automatically for each selected game"
                       : "Muda o fundo automaticamente conforme o jogo escolhido",
            null, atual == null ? (en ? "Active" : "Em uso") : null);
        Por(en ? "Pick video or image from PC" : "Escolher vídeo ou imagem do PC",
            () =>
            {
                try
                {
                    using (var dlg = new System.Windows.Forms.OpenFileDialog {
                               Title = en ? "Choose background video or image" : "Escolha um vídeo ou imagem para o fundo",
                               Filter = "Mídia (*.mp4;*.webm;*.wmv;*.jpg;*.jpeg;*.png)|*.mp4;*.webm;*.wmv;*.jpg;*.jpeg;*.png"
                           })
                    {
                        Topmost = false;
                        var ok = dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK;
                        Topmost = true;
                        Activate();
                        if (ok && File.Exists(dlg.FileName))
                        {
                            var p = new WallpaperEngine.Papel {
                                Titulo = System.IO.Path.GetFileNameWithoutExtension(dlg.FileName),
                                Midia = dlg.FileName
                            };
                            WallpaperEngine.GuardarEscolha(dir, p);
                            AplicarWallpaper();
                            VerWallpaper(1, (en ? "Applied: " : "Aplicado: ") + p.Titulo);
                            return;
                        }
                    }
                }
                catch (Exception)
                {
                }
                VerWallpaper(1, null);
            },
            "Captura", en ? "Supports looping .mp4/.webm videos or .jpg/.png images"
                          : "Aceita vídeos em loop (.mp4/.webm) ou imagens (.jpg/.png)");
        if (temWE)
        {
            Por(en ? "Next Wallpaper Engine wallpaper" : "Próximo wallpaper no Wallpaper Engine",
                () =>
                {
                    WallpaperEngine.Proximo();
                    VerWallpaper(2, en ? "Switched desktop wallpaper!" : "Trocado para o próximo wallpaper!");
                },
                "Turbo", en ? "Randomizes your active Wallpaper Engine desktop"
                            : "Avança para o próximo papel de parede no Wallpaper Engine");
            Por(en ? "Pause / Resume Wallpaper Engine" : "Pausar Wallpaper Engine",
                () =>
                {
                    WallpaperEngine.Pausar();
                    VerWallpaper(3, en ? "Wallpaper Engine paused." : "Wallpaper Engine pausado.");
                },
                "Som", en ? "Frees GPU/VRAM when you want maximum performance"
                          : "Libera GPU/VRAM quando quiser desempenho máximo");
            var lista = WallpaperEngine.Listar(18);
            foreach (var item in lista)
            {
                var wp = item;
                int k = opcoes.Count;
                bool emUso = atual != null && string.Equals(atual.Midia, wp.Midia, StringComparison.OrdinalIgnoreCase);
                Por(wp.Titulo,
                    () =>
                    {
                        WallpaperEngine.GuardarEscolha(dir, wp);
                        WallpaperEngine.AbrirNoWE(wp.Projeto);
                        AplicarWallpaper();
                        VerWallpaper(k, (en ? "Wallpaper applied: " : "Wallpaper aplicado: ") + wp.Titulo);
                    },
                    wp.EhVideo ? "Gravar" : "Tela",
                    "Wallpaper Engine · " + (wp.EhVideo ? (en ? "Animated video" : "Vídeo animado") : wp.Tipo),
                    null, emUso ? (en ? "Active" : "Em uso") : null);
            }
        }
        else
        {
            Por(en ? "Get Wallpaper Engine on Steam" : "Abrir Wallpaper Engine na Steam",
                () =>
                {
                    WallpaperEngine.AbrirNavegadorWE();
                    VerWallpaper(2, en ? "Opened Steam page." : "Página aberta no navegador.");
                },
                "Loja", en ? "Install Wallpaper Engine to browse your Workshop wallpapers here"
                           : "Instale para listar seus wallpapers da Steam Workshop aqui");
        }
        Por(en ? "Back" : "Voltar", () => VerConfig(cfgQual, cfgLinha), "Desfazer");
        opcao = Math.Min(qual, opcoes.Count - 1);
        PeDoPainel();
        Marcar();
    }
    void VerDesinstalar()
    {
        Painel("desinstalar", "Desinstalar o TelaJogos?",
               "Remove o atalho da Área de Trabalho, a inicialização com o Windows e o executável.\nSeus jogos não são tocados.");
        Por("Cancelar", () => VerConfig(cfgQual, cfgLinha), "Desfazer");
        Por("Desinstalar (manter configurações)",
            () =>
            {
                if (Mapa.Teste == null)
                    Desinstalador.Executar(dir, false);
                else
                    VerConfig(cfgQual, cfgLinha);
            },
            "Fechar", "Você pode instalar de novo depois sem perder os ajustes");
        Por("Desinstalar tudo",
            () =>
            {
                if (Mapa.Teste == null)
                    Desinstalador.Executar(dir, true);
                else
                    VerConfig(cfgQual, cfgLinha);
            },
            "Fechar", "Remove também as configurações e logs do TelaJogos");
        PeDoPainel();
        Marcar();
    }
    string ModoAgora()
    {
        var e = Verifica.Energia();
        bool t = Opc("turbo"), g = Opc("graficos");
        return e == "silencioso" && t ? e : e == "equilibrado" && t ? e : e == "maximo" && t && g ? e : "";
    }
    void PorModo(string m)
    {
        if (!Verifica.PorEnergia(m))
        {
            cfgAviso.Text = "O Windows deste PC não tem o plano " + Modos.Nome(m) + ". Ficou como estava.";
            return;
        }
        if (Mapa.Teste == null)
            try
            {
                File.WriteAllText(Modos.Arq(dir), m);
            }
            catch (IOException)
            {
            }
        var falta = new List<string>();
        if (!Opc("turbo"))
            falta.Add("turbo");
        if (m == "maximo" && !Opc("graficos"))
            falta.Add("graficos");
        foreach (var x in falta)
        {
            PorOpc(x, true);
            if (falta.Count > 1 && Mapa.Teste == null)
                Thread.Sleep(120);
        } // um pedido por vez
    }
    // Voltar de um painel aberto pelas configuracoes cai nelas de novo.
    bool VoltarParaConfig(Tecla t)
    {
        if (!daConfig || t != Tecla.Voltar ||
            !new[] { "botoesapp", "jogosctl", "atalhos", "energia", "saude", "nova", "todos", "varrer",
                     "apoio", "alexa" }
                 .Contains(modo))
            return false;
        Toque.Tocar("voltar");
        int q = cfgQual, l = cfgLinha;
        Fechar();
        VerConfig(q, l);
        return true;
    }
    void VerAlexa()
    {
        Toque.Tocar("abrir");
        bool en = Idioma.Qual == "en";
        var st = AlexaLocal.LerEstado(dir);
        string status =
            st.StartsWith("ativo|")
                ? (en ? "Status: ACTIVE on local network (http://" : "Status: ATIVA na rede local (http://") +
                      st.Split('|')[1] + ":" + st.Split('|')[2] + ")"
                : (en ? "Status: off. Turn on 'Alexa Control' above and keep your PC on the same Wi-Fi as your Echo."
                      : "Status: desligada. Ligue 'Controle pela Alexa' acima e deixe o PC no mesmo Wi-Fi do Echo.");
        Painel("alexa", en ? "How to connect Alexa" : "Como conectar a Alexa",
               status +
                   (en ? "\n\n1. Keep your PC and Alexa on the same Wi-Fi (Private network in Windows).\n" +
                             "2. Say: \"Alexa, discover devices\" (only needed once; reconnects automatically after reboot).\n" +
                             "3. Ready-to-use commands (no TV conflict): \"Alexa, turn on Game Console\", \"Game Display\", \"Set PC Sound to 40%\", \"Set Spotify Sound to 30%\", \"Sleep PC\", and \"Shutdown PC\"."
                       : "\n\n1. Deixe o PC e a Alexa na mesma rede Wi-Fi (rede Privada no Windows).\n" +
                             "2. Diga: \"Alexa, descubra dispositivos\" (só precisa fazer uma vez; ao reiniciar o PC, reconecta sozinho).\n" +
                             "3. Comandos prontos (sem confundir com a sua TV): \"Alexa, ligar Modo Imersão\", \"Tela do Jogo\", \"Som do PC em 40%\", \"Som do Spotify em 30%\", \"Suspender PC\" e \"Desligar PC\"."));
        Por("Voltar",
            () =>
            {
                Toque.Tocar("voltar");
                int q = cfgQual, l = cfgLinha;
                Fechar();
                VerConfig(q, l);
            },
            "Desfazer");
        PeDoPainel();
        Marcar();
    }

    // ---- Launcher de cada jogo
    void VerLauncher(Ficha f)
    {
        Toque.Tocar("abrir");
        bool l = Direto.Ligado(dir, f.G);
        Painel("launcher", "Abrir direto",
               Direto.Sabe(f.G) ? "Este jogo sabe pular a janela do launcher. Você cai direto nele."
                                : "O app abre o programa do jogo, sem o launcher. Se a loja dele exigir, o " +
                                  "launcher aparece mesmo assim.");
        Por(l ? "Pular o launcher: ligado" : "Pular o launcher: desligado",
            () =>
            {
                Direto.Escolher(dir, f.G.Nome, !l);
                MontarAcoes();
                VerLauncher(f);
            },
            "Jogar", "Aperte para trocar");
        PeDoPainel();
        Marcar();
    }
}

static class Desinstalador
{
    public static void Executar(string dir, bool apagarDados)
    {
        try
        {
            using (var rk = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                       @"Software\Microsoft\Windows\CurrentVersion\Run", true))
                if (rk != null)
                    rk.DeleteValue("TelaJogos", false);
        }
        catch (Exception)
        {
        }
        foreach (var atalho in new[] {
                     System.IO.Path.Combine(
                         Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                         "TelaJogos.lnk"),
                     System.IO.Path.Combine(
                         Environment.GetFolderPath(Environment.SpecialFolder.Startup),
                         "TelaJogos.lnk"),
                     System.IO.Path.Combine(
                         Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                         "Programs", "TelaJogos.lnk")
                 })
        {
            try
            {
                if (File.Exists(atalho))
                    File.Delete(atalho);
            }
            catch (Exception)
            {
            }
        }
        var exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
        var exeDir = System.IO.Path.GetDirectoryName(exe) ?? dir;
        var ico = System.IO.Path.Combine(exeDir, "icone.ico");
        var appData = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TelaJogos");
        var cmds = new List<string> {
            "timeout /t 2 /nobreak >nul",
            "taskkill /F /IM TelaJogos.exe >nul 2>&1",
            "timeout /t 1 /nobreak >nul",
            "del /F /Q \"" + exe + "\" >nul 2>&1",
            "del /F /Q \"" + ico + "\" >nul 2>&1"
        };
        if (apagarDados && Directory.Exists(appData))
            cmds.Add("rmdir /S /Q \"" + appData + "\" >nul 2>&1");
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                "cmd.exe", "/C " + string.Join(" & ", cmds.ToArray())) {
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
            });
        }
        catch (Exception)
        {
        }
        Environment.Exit(0);
    }
}
