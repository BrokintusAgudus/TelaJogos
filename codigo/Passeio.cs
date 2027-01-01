// Passeio: abre cada tela do modo console num PC sem nenhum jogo e num PC com jogos de exemplo. Nao abre
// programa nenhum e serve para qualquer Windows.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using IOPath = System.IO.Path;

partial class Inicio
{
    static string Pintura(string pasta, string nome, int w, int h, Color a, Color b)
    {
        var d = new DrawingVisual();
        using (var c = d.RenderOpen())
        {
            c.DrawRectangle(new LinearGradientBrush(a, b, 60), null, new Rect(0, 0, w, h));
            c.DrawEllipse(new SolidColorBrush(Color.FromArgb(70, 255, 243, 226)), null,
                          new Point(w * 0.7, h * 0.35), h * 0.2, h * 0.2);
        }
        var r = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        r.Render(d);
        var e = new PngBitmapEncoder();
        e.Frames.Add(BitmapFrame.Create(r));
        var p = IOPath.Combine(pasta, nome + ".png");
        using (var s = File.Create(p)) e.Save(s);
        return p;
    }
    static List<Ficha> DeExemplo(string pasta)
    {
        var arte = IOPath.Combine(pasta, "exemplo");
        Directory.CreateDirectory(arte);
        var cores = new[] { Colors.SteelBlue, Colors.IndianRed, Colors.SeaGreen, Colors.Goldenrod,
                            Colors.SlateBlue, Colors.Teal,      Colors.Sienna,   Colors.DimGray };
        return cores
            .Select((c, i) => new Ficha {
                G = new Jogo("Exemplo" + i, "") { Titulo = "Jogo de exemplo " + (i + 1), Abrir = "x" },
                Id = "", Info = "", Ultima = "", Min = i * 130,
                Capa = i == 7 ? null : Pintura(arte, "capa" + i, 300, 450, c, Colors.Black),
                Fundo = i == 7 ? null : Pintura(arte, "fundo" + i, 1920, 1080, c, Colors.Black)
            })
            .ToList();
    }
    public static string[] Passear(string dir, string pasta)
    {
        Efeitos.Quieto = true;
        Mapa.Teste = pasta;
        Toque.Ler(pasta);
        Toque.Escolher(false, "nao");
        var o = new List<string>();
        string onde = "";
        Dispatcher.CurrentDispatcher.UnhandledException += (s, e) =>
        {
            o.Add("FALHOU  passeio: " + onde + ": " +
                  e.Exception.ToString().Replace("\r", "").Replace("\n", " "));
            e.Handled = true;
        };
        foreach (var vazio in new[] { true, false })
        {
            string pc = vazio ? "sem jogos" : "com jogos";
            onde = pc + ", abrir";
            Inicio j;
            UIElement v;
            HwndSource hs;
            try
            {
                j = new Inicio(dir, vazio ? new List<Ficha>() : DeExemplo(pasta), true);
                v = (UIElement)((Viewbox)j.Content).Child;
                ((Viewbox)j.Content).Child = null;
                hs = new HwndSource(new HwndSourceParameters(
                    "passeio", 1920, 1080) { WindowStyle = unchecked((int)0x80000000) }) { RootVisual =
                                                                                               (Visual)v };
                j.preparo = new Dictionary<string, KeyValuePair<string, bool>> {
                    { Preparo.FIM, new KeyValuePair<string, bool>("PC pronto", true) }
                };
                j.FimDaAbertura();
                j.ctl.Novas();
            }
            catch (Exception e)
            {
                o.Add("FALHOU  passeio: " + onde + ": " + e.ToString().Replace("\r", "").Replace("\n", " "));
                continue;
            }
            Action<int> espera = ms =>
            {
                var fim = DateTime.Now.AddMilliseconds(ms);
                while (DateTime.Now < fim)
                {
                    var q = new DispatcherFrame();
                    j.Dispatcher.BeginInvoke(DispatcherPriority.Background,
                                             (Action)(() => q.Continue = false));
                    Dispatcher.PushFrame(q);
                    Thread.Sleep(15);
                }
            };
            int n = 0;
            Action<string, Action> tela = (nome, abre) =>
            {
                onde = pc + ", " + nome;
                int antes = o.Count;
                try
                {
                    abre();
                    espera(700);
                    v.Measure(new Size(1920, 1080));
                    v.Arrange(new Rect(0, 0, 1920, 1080));
                    v.UpdateLayout();
                    var r = Folha(1920, 1080);
                    r.Render(v);
                    var e = new PngBitmapEncoder();
                    e.Frames.Add(BitmapFrame.Create(r));
                    using (var s = File.Create(
                               IOPath.Combine(pasta, (vazio ? "vazio_" : "jogos_") + (n++).ToString("00") +
                                                         "_" + nome.Replace(' ', '_') + ".png"))) e.Save(s);
                    foreach (var t in new[] { Tecla.Baixo, Tecla.Baixo, Tecla.Cima, Tecla.Voltar })
                    {
                        j.Usar(t);
                        espera(60);
                    }
                    for (int i = 0; i < 6 && j.modo != ""; i++)
                    {
                        j.Usar(Tecla.Voltar);
                        espera(60);
                    }
                    if (j.modo != "")
                    {
                        o.Add("FALHOU  passeio: " + onde + ": voltar nao sai da tela");
                        j.Fechar();
                    }
                }
                catch (Exception e)
                {
                    o.Add("FALHOU  passeio: " + onde + ": " +
                          e.ToString().Replace("\r", "").Replace("\n", " "));
                    try
                    {
                        j.Fechar();
                        j.modo = "";
                    }
                    catch (Exception)
                    {
                    }
                }
                if (o.Count == antes)
                    o.Add("PASSOU  passeio: " + onde);
            };
            tela("inicio", () =>
                           {});
            if (!vazio)
            {
                int anterior = j.pg.Fundo;
                try
                {
                    j.pg.Fundo = 0;
                    j.Ir(0, true);
                    var amostras = new List<string> { "troca,amostra,alpha_minimo" };
                    foreach (int k in new[] { 1, 2, 1, 0 })
                    {
                        j.Ir(k);
                        for (int q = 0; q < 12; q++)
                        {
                            espera(18);
                            v.UpdateLayout();
                            var d = new DrawingVisual();
                            using (var dc = d.RenderOpen())
                                dc.DrawRectangle(new VisualBrush(j.artesDaFila) {
                                    ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, 1920, 1080),
                                    Stretch = Stretch.Fill }, null, new Rect(0, 0, 64, 36));
                            var r = new RenderTargetBitmap(64, 36, 96, 96, PixelFormats.Pbgra32);
                            r.Render(d);
                            var pixels = new byte[64 * 36 * 4];
                            r.CopyPixels(pixels, 256, 0);
                            int menor = 255;
                            for (int y = 1; y < 35; y++)
                                for (int x = 1; x < 63; x++)
                                    menor = Math.Min(menor, pixels[(y * 64 + x) * 4 + 3]);
                            amostras.Add(k + "," + q + "," + menor);
                        }
                    }
                    File.WriteAllLines(IOPath.Combine(pasta, "transicoes.csv"), amostras);
                    if (amostras.Skip(1).Any(a => int.Parse(a.Split(',')[2]) < 248))
                        throw new Exception("fundo transparente no meio da troca");
                    o.Add("PASSOU  transições: 48 amostras do fundo sem perda de cobertura");
                    j.wpAtivo = new WallpaperEngine.Papel { Tipo = "image", Midia = j.fichas[0].Fundo };
                    foreach (int k in new[] { 1, 3, 2 }) { j.Ir(k); espera(40); }
                    espera(780);
                    if (j.titulo.Text != NomeBonito(j.fichas[2].G.Titulo) || j.bloco.Opacity < 0.95)
                        throw new Exception("informações antigas com papel de parede");
                    o.Add("PASSOU  troca rápida com papel de parede: último título visível");
                }
                catch (Exception erro) { o.Add("FALHOU  transições: " + erro.Message); }
                finally
                {
                    j.wpAtivo = null;
                    j.pg.Fundo = anterior;
                    j.Ir(0, true);
                }
            }
            tela("para os lados",
                 () =>
                 {
                     foreach (var t in new[] { Tecla.Dir, Tecla.Dir, Tecla.Esq, Tecla.Esq, Tecla.Esq })
                     {
                         j.Usar(t);
                         espera(120);
                     }
                 });
            tela("trocar de tela", () =>
                                   {
                                       if (vazio)
                                           j.Usar(Tecla.Triangulo);
                                   });
            if (vazio)
                tela("jogar sem jogo", () =>
                                       {
                                           if (j.andar == 1 || j.acoes.Count == 0)
                                               j.TrocarTela();
                                       });
            tela("energia", () => j.Usar(Tecla.Opcoes));
            tela("saude", () => j.Usar(Tecla.Quadrado));
            tela("biblioteca", () => j.VerBiblioteca());
            tela("aplicativos", () =>
            {
                j.VerApps();
                var bloco = j.blocos[j.bl][j.bc];
                j.PorFundo(bloco, 30);
                j.PorFundo(bloco, 30);
                espera(1550);
                var atual = j.fundoUsaA ? j.palcoA : j.palcoB;
                var anterior = j.fundoUsaA ? j.palcoB : j.palcoA;
                if (anterior.Children.Count != 0 || atual.Children.Count != 1 ||
                    atual.Children[0].CacheMode != null)
                    throw new Exception("Fundo anterior ou textura de transição retida");
            });
            for (int k = 0; k < ASSUNTOS.Length; k++)
            {
                int a = k;
                tela("config " + a, () =>
                                    {
                                        j.VerConfig();
                                        for (int i = 0; i < a; i++)
                                            j.Usar(Tecla.Baixo);
                                    });
            }
            for (int k = 0; k < Platina.FILTROS.Length; k++)
            {
                int a = k;
                tela("trofeus " + a, () =>
                                     {
                                         j.VerTrofeus();
                                         j.tFiltro = a;
                                         j.ArrumarTrofeus();
                                     });
            }
            tela("caminho", () =>
                            {
                                j.tFiltro = 0;
                                j.VerTrofeus();
                                j.AbrirTrofeu();
                            });
            tela("caminho feitas", () =>
                                   {
                                       j.VerTrofeus();
                                       j.AbrirTrofeu();
                                       j.TrocarCaminho(true);
                                   });
            tela("caminho platina", () =>
                                    {
                                        j.tFiltro = 1;
                                        j.VerTrofeus();
                                        j.AbrirTrofeu();
                                    });
            j.tFiltro = 0;
            tela("volume", () => j.VerVolume());
            tela("personalizar", () => j.VerPersonalizar());
            tela("o que aparece", () => j.VerAparece());
            tela("barra", () => j.VerBarra());
            tela("telas", () => j.VerTelas());
            tela("amigos", () => j.VerAmigos());
            tela("abertos", () => j.VerAbertos());
            tela("menu rapido", () =>
                                {
                                    j.Usar(Tecla.PS);
                                    if (j.modo != "abertos" || !j.central)
                                        throw new InvalidOperationException("PS nao abriu o menu");
                                });
            tela("menu rapido por cima",
                 () =>
                 {
                     j.VerConfig(2, 1);
                     j.Usar(Tecla.PS);
                     j.Usar(Tecla.PS);
                     if (j.modo != "config" || j.cfgQual != 2)
                         throw new InvalidOperationException("PS nao voltou para as configuracoes");
                 });
            tela("testador", () => j.VerTestador());
            tela("otimizar todos", () => j.VerTodos());
            tela("procurar jogos", () =>
                                   {
                                       j.VerVarrer();
                                       espera(2500);
                                   });
            tela("jogos achados",
                 () =>
                 {
                     j.achados = Enumerable.Range(1, 9)
                                     .Select(i => new Achado { Nome = "Jogo achado " + i, Exe = "x" + i,
                                                               Pasta = "D:\\Jogos\\Jogo achado " + i,
                                                               Entra = i != 2 })
                                     .ToList();
                     j.VerAchados();
                 });
            tela("nada achado", () =>
                                {
                                    j.achados = new List<Achado>();
                                    j.VerAchados();
                                });
            tela("recompilados", () => j.VerRecomp(j.Fechar));
            foreach (var es in new[] { "gaveta", "biblioteca", "fileira" })
            {
                var q = es;
                tela("estilo " + q, () => j.PorEstilo(q));
            }
            tela("descanso", () =>
                             {
                                 j.Dormir();
                                 espera(500);
                                 j.Acordar();
                             });
            if (!vazio)
            {
                tela("pagina do jogo", () => j.VerJogo(j.fichas[0]));
                var exemplo = j.fichas[2].G;
                var tituloAntes = exemplo.Titulo;
                exemplo.Titulo = "Alice: Madness Returns";
                Artista.Pasta = pasta;
                try
                {
                    if (Artista.Arquivo(exemplo.Titulo, "capa") != null)
                    {
                        j.fichas[2].Capa = j.fichas[2].Fundo = j.fichas[2].Logo = null;
                        j.ChegouCapa(exemplo.Titulo);
                        tela("Alice biblioteca", () => j.Ir(2, true));
                    }
                }
                finally { Artista.Pasta = null; }
                tela("Alice carga leve", () =>
                {
                    j.VerJogo(j.fichas[2]);
                    bool antes = Alice.Leve(j.dir);
                    if (j.jBotoes.Count != 4) throw new Exception("atalho de carga ausente");
                    j.jBotoes[1].F();
                    if (Alice.Leve(j.dir) == antes) throw new Exception("não trocou o perfil");
                    j.jBotoes[1].F();
                    if (Alice.Leve(j.dir) != antes) throw new Exception("não voltou ao perfil");
                });
                tela("Alice desinstalação com confirmação", () =>
                {
                    var f = j.fichas[2];
                    var id = f.Id;
                    var abrir = f.G.Abrir;
                    try
                    {
                        f.Id = "19680";
                        if (DestinoRemocao(f) != appsInstalados) throw new Exception("ID apenas de arte");
                        f.G.Abrir = "steam://rungameid/19680";
                        if (DestinoRemocao(f) != "steam://uninstall/19680") throw new Exception("destino");
                        j.VerMais(f);
                        j.opcoes.Last().F();
                        if (j.modo != "removerjogo" || j.opcao != 0 || j.opcoes.Count != 2)
                            throw new Exception("confirmação");
                        j.opcoes[0].F();
                        if (j.modo != "mais") throw new Exception("cancelamento");
                        f.Id = "19680/1";
                        if (DestinoRemocao(f) != appsInstalados) throw new Exception("ID inválido");
                    }
                    finally { f.Id = id; f.G.Abrir = abrir; }
                });
                tela("LED adaptativo e bateria", () =>
                {
                    if (CorLed("layout", Colors.Red, true, 50, false) != "#FF0000" ||
                        CorLed("layout", Colors.Blue, true, 5, true) != "#0000FF" ||
                        CorLed("layout", Colors.Blue, true, 20, false) != "#E62323" ||
                        CorLed("jogo", Colors.Blue, true, 5, false) != null ||
                        CorLed("#123456", Colors.Red, false, 5, false) != "#123456")
                        throw new Exception("cor inesperada");
                });
                exemplo.Titulo = tituloAntes;
                tela("pagina de outro jogo", () => j.VerJogo(j.fichas[2]));
                tela("mais", () => j.VerMais(j.fichas[0]));
                tela("otimizar", () => j.VerOtimo(j.fichas[1]));
                tela("controle", () => j.VerControle(j.fichas[2]));
                var pequena = j.Img(j.fichas[0].Capa, 3840);
                o.Add((pequena != null && pequena.PixelWidth == 300 ? "PASSOU  " : "FALHOU  ") +
                      "memória: não ampliar uma capa de 300 pixels para 4K");
                if (pequena != null)
                {
                    for (int i = 0; i < 160; i++) j.GuardarMini("mini-teste-" + i, pequena);
                    o.Add((j.bytesMini <= LimiteMiniaturas && j.minis.Count <= 128 &&
                           j.minis.ContainsKey("mini-teste-159") ? "PASSOU  " : "FALHOU  ") +
                          "memória: miniaturas limitadas por tamanho e quantidade");
                }
                lock (j.imagens)
                    o.Add((j.imagens.Values.Sum(b => BytesArte(b)) <= LimiteArtes &&
                           j.ordemImagens.Count == j.imagens.Count ? "PASSOU  " : "FALHOU  ") +
                          "memória: cache de artes até 32 MiB e sem chaves órfãs");
                o.Add((LarguraTextura(3840, 3840, 2160, 2160, "auto") == 2560 &&
                       LarguraTextura(3840, 3840, 2160, 2160, "leves") == 1600 &&
                       LarguraTextura(3840, 3840, 2160, 2160, "completos") == 3840 &&
                       LarguraTextura(300, 300, 450, 2160, "auto") == 300 ? "PASSOU  " : "FALHOU  ") +
                      "memória: texturas proporcionais ao modo visual");
                j.EnxugarArtes(true);
                o.Add((j.CacheVisual() == 0 && j.ordemImagens.Count == 0 && j.ordemMini.Count == 0 &&
                       j.Img(j.fichas[0].Capa, 300) != null ? "PASSOU  " : "FALHOU  ") +
                      "memória: liberar cache preserva a arte em disco");
                var filaAntes = j.naFila;
                var baixaAntes = j.baixando;
                j.naFila = new List<Baixa> { new Baixa { Nome = "Agendado", Quando = DateTime.Now.AddDays(1) } };
                j.baixando = null;
                j.MostrarTransferencia();
                bool oculto = j.chipBaixa.Visibility == Visibility.Collapsed && j.chipBaixa.ToolTip == null;
                j.baixando = new Download { Nome = "Alice", Feito = 42, Vel = 2097152 };
                j.MostrarTransferencia();
                o.Add((oculto && j.chipBaixa.Visibility == Visibility.Visible &&
                       j.chipBaixa.ToolTip.ToString().Contains("Alice") && j.NotaBaixa().Contains("42%")
                       ? "PASSOU  " : "FALHOU  ") + "downloads: só atividade real aparece no canto e mostra o jogo");
                j.naFila = filaAntes;
                j.baixando = baixaAntes;
                j.MostrarTransferencia();
                tela("sem arte", () => j.Ir(7));
                tela("capa que chega",
                     () =>
                     {
                         var g = IOPath.Combine(pasta, "artes", "loja", "jogodeexemplo8");
                         Directory.CreateDirectory(g);
                         File.Copy(Pintura(g, "a", 600, 900, Colors.OrangeRed, Colors.Indigo),
                                   IOPath.Combine(g, "capa.jpg"), true);
                         File.Copy(Pintura(g, "b", 1920, 620, Colors.OrangeRed, Colors.Indigo),
                                   IOPath.Combine(g, "fundo.jpg"), true);
                         Artista.Pasta = pasta;
                         j.Ir(7);
                         espera(900);
                         j.ChegouCapa("Jogo de exemplo 8");
                         Artista.Pasta = null;
                         if (j.fichas[7].Capa == null || j.fichas[7].Fundo == null || j.sel != 7)
                             throw new InvalidOperationException("a capa nao entrou");
                         espera(700);
                     });
            }
            tela("atalho PS sem Game Bar", () =>
            {
                j.VerConfig(3, 0);
                int tamanho = j.telaApps.Children.Count;
                for (int n0 = 0; n0 < 6; n0++) j.EncherConfig();
                espera(450);
                if (j.telaApps.Children.Count > tamanho) throw new Exception("painéis antigos acumulados");
                int i = j.ajustes.FindIndex(x => x.Nome == "Abrir Game Bar com PS/Xbox");
                if (i < 0 || Mapa.Teste == null || BarraXbox.Disponivel() || BarraXbox.Gravar())
                    throw new Exception("Game Bar não deveria ser chamada no teste");
                j.cfgLinha = i;
                j.MarcarConfig(false);
                if (j.ajustes.Any(a => Canvas.GetTop(a.B) + a.B.Height > 760))
                    throw new Exception("controle sobreposto ao rodapé");
            });
            tela("hub ajustes", () =>
            {
                j.VerConfig(3, 0);
                j.cfgLinha = j.ajustes.FindIndex(x => x.Nome.StartsWith("DS5Dongle"));
                if (j.cfgLinha < 0) throw new Exception("controle sem painel");
                j.UsarAjuste(1);
                if (j.modo != "ds5hub") throw new Exception("hub ausente");
                j.Usar(Tecla.Voltar);
                if (j.modo != "config" || j.cfgQual != 3) throw new Exception("retorno aos ajustes");
            });
            tela("hub nativo", () =>
            {
                j.VerApps();
                j.blocos.SelectMany(x => x).Single(x => x.Nome == "DS5Dongle").F();
                if (j.modo != "ds5hub") throw new Exception("painel ausente");
                j.Usar(Tecla.Voltar);
                if (j.modo != "apps") throw new Exception("retorno aos aplicativos");
                j.SairApps();
                var atalho = new Atalho { Nome = "DS5Dongle Hub", Alvo = @"X:\Teste\DS5DongleHub.exe" };
                if (!Atalho.HubDS5(atalho.Alvo) || Atalho.HubDS5("https://teste/DS5DongleHub.exe"))
                    throw new Exception("atalho antigo");
                j.AbrirAtalho(atalho);
                if (j.modo != "ds5hub") throw new Exception("atalho externo");
                j.opcoes[0].F();
                j.opcoes[1].F();
                if (!File.Exists(j.ArquivoDS5)) throw new Exception("preferencias");
            });
            if (!vazio)
                tela("perfis por jogo", () =>
                {
                    var f = j.fichas[2];
                    j.VerControle(f);
                    j.opcoes[0].F();
                    j.opcoes[4].F();
                    int vel = j.mapa.Vel;
                    j.VerBotoes(0);
                    j.MudarBotao(1);
                    string tecla = j.mapa.Bot[0];
                    j.VerControle(f);
                    j.opcoes[1].F();
                    if (j.mapa.Bot[0] == tecla) throw new Exception("perfis misturados");
                    j.opcoes[2].F();
                    if (Mapa.Todos(dir)[f.G.Nome].Ligado) throw new Exception("controle nativo");
                    j.opcoes[0].F();
                    if (j.mapa.Bot[0] != tecla || j.mapa.Vel != vel ||
                        Mapa.Todos(dir).ContainsKey(j.fichas[1].G.Nome)) throw new Exception("perfil perdido");
                });
            if (!vazio)
            {
                try { o.AddRange(Alice.Testar(pasta)); }
                catch (Exception erro) { o.Add("FALHOU  Alice: " + erro); }
                try { TelaInteira.Testar(); o.Add("PASSOU  tela cheia sem borda: 1080p, segundo monitor, 4K e ultrawide"); }
                catch (Exception erro) { o.Add("FALHOU  tela cheia: " + erro); }
                try { MenuJogo.TestarFocoPS(); o.Add("PASSOU  menu PS: controle sem ativação, teclado e reabertura"); }
                catch (Exception erro) { o.Add("FALHOU  menu PS: " + erro); }
                try { MenuJogo.TestarEntrada(pasta); o.Add("PASSOU  teclado no jogo: foco, abrir, digitar, apagar e voltar"); }
                catch (Exception erro) { o.Add("FALHOU  teclado no jogo: " + erro); }
            }
            hs.Dispose();
        }
        return o.ToArray();
    }
}
