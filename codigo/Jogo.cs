// A pagina de um jogo: jogar, como ele roda neste PC, a proxima conquista, as capturas e o progresso
// guardado. So dados reais, lidos na hora.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

partial class Inicio
{
    class Cartao
    {
        public string Id;
        public Action F;
        public UIElement E;
    }
    // pagina = jogo aberto na pagina dele; volta = para qual pagina voltar depois das conquistas ou das
    // capturas.
    Ficha pagina, volta;
    int jLinha, jCol;
    bool jNova;
    Caminho jCam;
    Ficha jCamDe;
    readonly List<Alvo> jBotoes = new List<Alvo>();
    readonly List<Cartao> jCartoes = new List<Cartao>();
    const double JY = 662, JH = 238, JV = 20;

    void VerJogo(Ficha f, bool som = true)
    {
        if (som)
            Toque.Tocar("abrir");
        pagina = f;
        volta = null;
        jLinha = jCol = 0;
        jNova = true;
        modo = "jogo";
        opcoes.Clear();
        Largar(0, 0);
        telaApps.RenderTransform = Transform.Identity; /* a pagina anterior pode ter saido de lado */
        MontarJogo();
        Surgir(telaApps, 380);
        Anima(frente, OpacityProperty, 0, 220);
        LerJogo(f);
    }
    // Foi para as conquistas ou capturas deste jogo: a volta e para ca.
    void Deixar()
    {
        if (pagina == null)
            return;
        volta = pagina;
        pagina = null;
    }
    // As conquistas saem do disco fora da linha da tela.
    void LerJogo(Ficha f)
    {
        if (f.Total == 0)
            return;
        if (Mapa.Teste != null)
        {
            LerPlatina();
            jCam = caminhos.FirstOrDefault(c => !c.Completo);
            jCamDe = f;
            MontarJogo();
            return;
        }
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                Caminho c = null;
                try
                {
                    var p = Conquista.Pasta(Programa.PastaSteam());
                    c = Platina.Um(Programa.PastaSteam(), p, f.Id, Conquista.Progresso(p));
                }
                catch (Exception)
                {
                }
                if (c == null || c.Total == 0)
                    return;
                Dispatcher.BeginInvoke((Action)(() =>
                                                {
                                                    jCam = c;
                                                    jCamDe = f;
                                                    if (modo == "jogo" && pagina == f)
                                                        MontarJogo();
                                                }));
            });
    }
    void MontarJogo()
    {
        var f = pagina;
        LimparTela(-1);
        int vez = montagem;
        jBotoes.Clear();
        jCartoes.Clear();
        var arte = Arte();
        arte.Source = Fundo(f);
        if (arte.Source != null)
        {
            Encaixar(arte);
            arte.Opacity = 1;
            telaApps.Children.Insert(1, arte);
        }
        else
            Clima(null);
        telaApps.Children.Insert(
            arte.Source != null ? 2 : 1,
            Sombra(new Point(0, 0), new Point(1, 0), new[] { 0, 0.45, 1.0 }, new byte[] { 225, 120, 20 }));
        telaApps.Children.Insert(arte.Source != null ? 3 : 2,
                                 Sombra(new Point(0, 0), new Point(0, 1), new[] { 0, 0.4, 0.68, 1.0 },
                                        new byte[] { 90, 30, 205, 245 }));
        var topo = new Grid { Width = 1000, Height = 210 };
        var lg = Logo(f.Logo);
        if (lg != null)
            topo.Children.Add(new Image { Source = lg, MaxWidth = 460, MaxHeight = 190,
                                          HorizontalAlignment = HorizontalAlignment.Left,
                                          VerticalAlignment = VerticalAlignment.Bottom });
        else
        {
            var t = Texto(64, FontWeights.SemiBold);
            t.Text = NomeBonito(f.G.Titulo);
            t.TextWrapping = TextWrapping.Wrap;
            t.LineHeight = 70;
            t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            t.VerticalAlignment = VerticalAlignment.Bottom;
            topo.Children.Add(t);
        }
        Por(topo, X0, 170);
        telaApps.Children.Add(topo);
        var n = Lado();
        Numeros(f, n, false);
        if (n.Children.Count == 0)
            n.Children.Add(Texto("Pronto para jogar", 24, FontWeights.Normal, CLARO));
        Por(n, X0, 416);
        telaApps.Children.Add(n);
        double x = X0;
        Action<string, string, Action> bot = (nome, des, a) =>
        {
            var b = Pilula(nome, des);
            int k = jBotoes.Count;
            b.F = a;
            b.B.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                jLinha = 0;
                jCol = k;
                MarcarJogo();
                a();
            };
            Por(b.B, x, 522);
            telaApps.Children.Add(b.B);
            x += b.B.Width + 12;
            jBotoes.Add(b);
        };
        bot(EhVivo(f) ? "Voltar ao jogo" : "Jogar", "Jogar",
            () =>
            {
                SairDaPagina();
                Jogar(f);
            });
        if (Alice.Eh(f.G) && !EhVivo(f))
            bot(Alice.Leve(dir) ? (Idioma.Qual == "en" ? "Light loading" : "Carga leve")
                                : (Idioma.Qual == "en" ? "Original effects" : "Efeitos originais"), "Medidor",
                () =>
                {
                    try { Alice.Alternar(dir); MontarJogo(); }
                    catch (Exception e) { AvisoRecado.Mostrar("Alice", e.Message, false); }
                });
        bot(f.Fav ? "Tirar dos favoritos" : "Pôr nos favoritos", "Estrela",
            () =>
            {
                Gostar(f, f.Fav ? null : "fav");
                MontarJogo();
            });
        bot("Mais", "Mais", () => VerMais(f));
        var am = amigos == null
                     ? null
                     : amigos.Where(a => a.Jogo != 0 && a.Jogo.ToString() == Ficha.Numero(f.G)).ToList();
        if (am != null && am.Count > 0)
        {
            var l = Lado();
            var ic = Desenho("Amigos", 24);
            Pintar(ic, Calor.Creme);
            ic.Margin = new Thickness(0, 2, 10, 0);
            l.Children.Add(ic);
            l.Children.Add(Texto(am.Count == 1
                                     ? string.Format(Idioma.T("{0} está jogando agora"), am[0].Nome)
                                     : string.Format(Idioma.T("{0} amigos jogando agora"), am.Count),
                                 21, FontWeights.SemiBold, Calor.CREME));
            Por(l, x + 20, 535);
            telaApps.Children.Add(l);
        }
        Cartoes(f, vez);
        double w = (1920 - 2 * X0 - JV * (jCartoes.Count - 1)) / jCartoes.Count;
        for (int i = 0; i < jCartoes.Count; i++)
        {
            int k = i;
            var c = jCartoes[i];
            var p = NovaPlaca(X0 + i * (w + JV), JY, w, JH, c.E,
                              () =>
                              {
                                  jLinha = 1;
                                  jCol = k;
                                  MarcarJogo();
                                  c.F();
                              });
            if (jNova && !Calmo)
                Entra(p.B, OpacityProperty, 0, 1, 90 + i * 55, 360);
        }
        var g = new Grid { Width = 1920 - 2 * X0 };
        var d = Lado();
        d.HorizontalAlignment = HorizontalAlignment.Right;
        jPe = d;
        g.Children.Add(d);
        Por(g, X0, 978);
        telaApps.Children.Add(g);
        jNova = false;
        jLinha = Math.Min(jLinha, jCartoes.Count > 0 ? 1 : 0);
        jCol = Math.Min(jCol, (jLinha == 0 ? jBotoes.Count : jCartoes.Count) - 1);
        MarcarJogo();
    }
    StackPanel jPe;
    Alvo Pilula(string nome, string des)
    {
        var a = new Alvo { Nome = nome, Des = des, I = Desenho(des, 24),
                           T = Texto(nome, 22, FontWeights.SemiBold, Calor.CREME) };
        a.T.VerticalAlignment = VerticalAlignment.Center;
        var g = Lado();
        g.VerticalAlignment = VerticalAlignment.Center;
        var ds = new Grid { Margin = new Thickness(-4, 1, 11, 0) };
        a.I.HorizontalAlignment = HorizontalAlignment.Center;
        ds.Children.Add(a.I);
        if (des == "Jogar")
        {
            a.Aperte = Disco();
            a.Aperte.Opacity = 0;
            ds.Children.Add(a.Aperte);
        }
        g.Children.Add(ds);
        g.Children.Add(a.T);
        a.B =
            new Border { Height = 60, CornerRadius = new CornerRadius(30), BorderThickness = new Thickness(1),
                         Padding = new Thickness(24, 0, 28, 2), Child = g };
        a.B.Measure(new Size(900, 60));
        a.B.Width = Math.Ceiling(a.B.DesiredSize.Width);
        return a;
    }
    void MarcarJogo()
    {
        for (int i = 0; i < jBotoes.Count; i++)
        {
            var a = jBotoes[i];
            bool s = jLinha == 0 && i == jCol;
            Brush cor = s ? new SolidColorBrush(CHAO) : Calor.Creme;
            a.B.Background = s ? Calor.Aceso : new SolidColorBrush(Color.FromArgb(165, 40, 28, 24));
            a.B.BorderBrush = s ? Calor.Aceso : Branco(0.14);
            a.T.Foreground = cor;
            Pintar(a.I, cor);
            if (a.Aperte != null)
            {
                a.Aperte.Opacity = s ? 1 : 0;
                a.I.Opacity = s ? 0 : 1;
            }
        }
        MarcarPlacas(jLinha == 1 ? jCol : -1);
        jPe.Children.Clear();
        Dica(jPe, Tecla.Ok, jLinha == 1 ? "Abrir" : jCol == 0 ? jBotoes[0].Nome : "Escolher");
        if (fichas.Count > 1)
        {
            var l = Lateral(Tecla.L1);
            l.VerticalAlignment = VerticalAlignment.Center;
            l.Margin = new Thickness(0, 0, 8, 0);
            jPe.Children.Add(l);
            Dica(jPe, Tecla.R1, "Outro jogo");
        }
        Dica(jPe, Tecla.Voltar, "Voltar", true);
    }
    // Um cartao: o assunto em cima, o que importa em letra grande e o resto embaixo.
    UIElement Miolo(string des, string nome, UIElement figura, string grande, string linha, string pe,
                    double parte)
    {
        var g = new Grid { Margin = new Thickness(24, 20, 22, 20) };
        var s = new StackPanel();
        var t = Lado();
        var ic = Desenho(des, 23);
        Pintar(ic, new SolidColorBrush(CLARO));
        ic.Margin = new Thickness(0, 1, 11, 0);
        t.Children.Add(ic);
        t.Children.Add(Texto(nome, 19, FontWeights.SemiBold, CLARO));
        s.Children.Add(t);
        var m = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
        if (figura != null)
        {
            DockPanel.SetDock(figura, Dock.Left);
            m.Children.Add(figura);
        }
        var b = Texto(29, FontWeights.SemiBold);
        b.Text = grande;
        b.TextWrapping = TextWrapping.Wrap;
        b.LineHeight = 33;
        b.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        b.MaxHeight = 66;
        b.TextTrimming = TextTrimming.CharacterEllipsis;
        b.VerticalAlignment = VerticalAlignment.Center;
        m.Children.Add(b);
        s.Children.Add(m);
        if (!string.IsNullOrEmpty(linha))
        {
            var l = Texto(19, FontWeights.Normal);
            l.Text = linha;
            l.Foreground = new SolidColorBrush(CLARO);
            l.TextWrapping = TextWrapping.Wrap;
            l.LineHeight = 25;
            l.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            l.MaxHeight = parte >= 0 ? 25 : 50; /* com a barra embaixo so cabe uma linha */
            l.TextTrimming = TextTrimming.CharacterEllipsis;
            l.Margin = new Thickness(0, 7, 0, 0);
            s.Children.Add(l);
        }
        g.Children.Add(s);
        var q = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom };
        if (pe != null)
        {
            var p = Texto(18, FontWeights.SemiBold);
            p.Text = pe;
            p.TextTrimming = TextTrimming.CharacterEllipsis;
            q.Children.Add(p);
        }
        if (parte >= 0)
        {
            var r = Barra(330, 5, parte);
            r.Margin = new Thickness(0, 9, 0, 0);
            q.Children.Add(r);
        }
        g.Children.Add(q);
        return g;
    }
    void Cartoes(Ficha f, int vez)
    {
        Action<string, UIElement, Action> por = (id, e, a) =>
            jCartoes.Add(new Cartao { Id = id, E = e, F = a });
        var num = Ficha.Numero(f.G) ?? "";
        bool steam = Regex.IsMatch(num, @"^\d+$");
        // Como ele roda aqui.
        var me = medidas.LastOrDefault(z => z.Nome == f.G.Nome);
        var tela = Troca.Conectadas().Contains(f.G.Casa) ? f.G.Casa : Tela.Atual() ?? f.G.Casa;
        var dt = Tela.De(tela) ?? Tela.Grande;
        var esc = Otimo.Escolhido(dir, f.G.Nome, tela);
        bool nivel = NivelConsole.Fator(dir, f.G.Nome) != 0;
        por("otimo",
            Miolo("Medidor", "Neste PC", null,
                  me != null ? me.Fps + " FPS" : Idioma.T("Deixe do jeito do seu PC"),
                  me != null ? string.Format(Idioma.T("{0} nos piores momentos da última partida"), me.Piores)
                             : Alice.Eh(f.G) ? (Idioma.Qual == "en" ? "Display resolution · Game FPS limit" :
                                                 "Resolução da tela · Limite de FPS do jogo")
                                             : Maquina.Atual.Meta(dt.H, dt.Hz),
                  Idioma.T(nivel             ? "Otimização máxima ligada"
                           : esc == "rapido" ? "Em uso: Resposta rápida"
                           : esc == "imagem" ? "Em uso: Imagem bonita"
                                             : "Otimizar"),
                  -1),
            () => VerOtimo(f));
        // A conquista mais facil que ainda falta.
        if (f.Total > 0)
        {
            var c = jCamDe == f ? jCam : null;
            var fe = c == null ? null : c.AsQueFaltam().FirstOrDefault();
            bool tudo = f.Total > 1 && f.Feitas >= f.Total, sec = fe != null && fe.Oculta;
            UIElement fig = null;
            ImageBrush br = null;
            if (fe != null && !sec && !tudo)
            {
                br = new ImageBrush { Stretch = Stretch.UniformToFill };
                RenderOptions.SetBitmapScalingMode(br, BitmapScalingMode.HighQuality);
                var gi = new Grid { Width = 58, Height = 58, Margin = new Thickness(0, 0, 16, 0),
                                    VerticalAlignment = VerticalAlignment.Top };
                gi.Children.Add(new Rectangle { RadiusX = 12, RadiusY = 12, Fill = Branco(0.12) });
                var ta = Taca(0, 32, false);
                ta.HorizontalAlignment = HorizontalAlignment.Center;
                ta.VerticalAlignment = VerticalAlignment.Center;
                ta.Opacity = 0.5;
                gi.Children.Add(ta);
                gi.Children.Add(new Rectangle { RadiusX = 12, RadiusY = 12, Fill = br });
                fig = gi;
            }
            por("conquistas",
                Miolo("Trofeu", tudo ? "Conquistas" : "Próxima conquista", fig,
                      tudo         ? Idioma.T("Jogo platinado")
                      : fe == null ? string.Format(Idioma.T("{0} de {1}"), f.Feitas, f.Total)
                      : sec        ? Idioma.T("Conquista secreta")
                                   : fe.Nome,
                      tudo                ? null
                      : fe == null || sec ? null
                                          : fe.Des,
                      string.Format(Idioma.T("{0} de {1} conquistas"), f.Feitas, f.Total),
                      (double)f.Feitas / f.Total),
                () => VerConquistas(f));
            if (br != null && Mapa.Teste == null)
                ThreadPool.QueueUserWorkItem(
                    _ =>
                    {
                        var b = Trofeus.Imagem(dir, c.Id, fe.Icone);
                        if (b != null)
                            Dispatcher.BeginInvoke((Action)(() =>
                                                            {
                                                                if (vez == montagem)
                                                                    br.ImageSource = b;
                                                            }));
                    });
        }
        // A captura mais nova, de corpo inteiro.
        var fs = fotos.Where(z => DoJogo(z, f)).ToList();
        if (fs.Count > 0)
        {
            var im =
                new Image { Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center, Opacity = 0 };
            Carregar(im, fs[0].Arq, Pontos(fs[0].Arq, 640, 440), () => vez == montagem);
            var g = new Grid();
            g.SizeChanged += (s, e) => g.Clip = new RectangleGeometry(new Rect(e.NewSize), 14, 14);
            g.Children.Add(im);
            g.Children.Add(new Rectangle {
                Fill = new LinearGradientBrush(
                    new GradientStopCollection { new GradientStop(Color.FromArgb(170, 15, 8, 7), 0),
                                                 new GradientStop(Color.FromArgb(40, 15, 8, 7), 0.45),
                                                 new GradientStop(Color.FromArgb(215, 15, 8, 7), 1) },
                    90)
            });
            g.Children.Add(
                Miolo("Captura", "Capturas", null, "", null,
                      (fs.Count == 1 ? Idioma.T("1 foto") : string.Format(Idioma.T("{0} fotos"), fs.Count)) +
                          "  ·  " + Idioma.T(Foto.Faz(fs[0].Quando, DateTime.Now)),
                      -1));
            por("capturas", g, () => VerFotos(f));
        }
        // O progresso guardado.
        var cs = Saves.Copias(f.G.Titulo);
        por("saves",
            Miolo("Baixar", "Jogos salvos", null,
                  cs.Count == 0 ? Idioma.T("Guarde o seu progresso")
                                : Saves.Dia(Saves.Quando(cs[0]), DateTime.Now),
                  Idioma.T(cs.Count == 0 ? "Uma cópia para voltar se algo der errado"
                                         : "Última cópia do seu progresso"),
                  cs.Count == 0   ? null
                  : cs.Count == 1 ? Idioma.T("1 cópia guardada")
                                  : string.Format(Idioma.T("{0} cópias guardadas"), cs.Count),
                  -1),
            () => VerSaves(f));
        if (jCartoes.Count < 4 && steam && Web.Navegador() != null)
            por("guias",
                Miolo("Guias", "Guias", null, Idioma.T("Travou em alguma parte?"),
                      Idioma.T("Dicas de outros jogadores"), null, -1),
                () => AbrirSite("https://steamcommunity.com/app/" + num + "/guides/"));
    }
    void SairDaPagina()
    {
        volta = null;
        SairApps();
    }
    void OutroJogo(int d)
    {
        if (fichas.Count < 2)
        {
            Toque.Tocar("limite");
            return;
        }
        int k = (fichas.IndexOf(pagina) + d + fichas.Count) % fichas.Count;
        Toque.Tocar("aba");
        Ir(k, true);
        VerJogo(fichas[k], false);
    }
    void NoJogo(Tecla t)
    {
        if (t == Tecla.Voltar)
        {
            Toque.Tocar("voltar");
            andar = 1;
            SairDaPagina();
            Andares();
            return;
        }
        if (t == Tecla.L1 || t == Tecla.L2)
        {
            OutroJogo(-1);
            return;
        }
        if (t == Tecla.R1 || t == Tecla.R2)
        {
            OutroJogo(1);
            return;
        }
        if (t == Tecla.Opcoes)
        {
            Energia();
            return;
        }
        if (t == Tecla.Ok)
        {
            if (jLinha == 0 && jCol == 0 && (DateTime.Now - escolheu).TotalMilliseconds < 350)
                return; /* toque duplo na capa */
            Toque.Tocar("escolher");
            if (jLinha == 0)
                jBotoes[jCol].F();
            else
                jCartoes[jCol].F();
            return;
        }
        int l = jLinha, c = jCol;
        if (t == Tecla.Baixo && jCartoes.Count > 0)
        {
            if (l == 0)
            {
                l = 1;
                c = Math.Min(c, jCartoes.Count - 1);
            }
        }
        else if (t == Tecla.Cima)
        {
            if (l == 1)
            {
                l = 0;
                c = 0;
            }
        }
        else if (t == Tecla.Esq)
            c--;
        else if (t == Tecla.Dir)
            c++;
        else
            return;
        if (c < 0 || c >= (l == 0 ? jBotoes.Count : jCartoes.Count) || l == jLinha && c == jCol)
        {
            Toque.Tocar("limite");
            return;
        }
        Toque.Tocar("mover");
        jLinha = l;
        jCol = c;
        MarcarJogo();
    }
}
