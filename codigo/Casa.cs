// Tela inicial do modo console: botoes do jogo escolhido em cima, jogos no meio, atalhos embaixo, e a galeria
// de capturas.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using IOPath = System.IO.Path;

// Uma captura guardada no PC, feita aqui ou pela Steam.
class Foto
{
    public string Arq, Jogo, Id = "";
    public DateTime Quando;
    public bool Video;
    static readonly Regex nossa = new Regex(@"^(.+) (\d{4}-\d{2}-\d{2} \d{2}-\d{2}-\d{2})$"),
                          dela = new Regex(@"^(\d{14})_\d+$");
    public static string Pasta()
    {
        return IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "TelaJogos");
    }
    public static Foto Ler(string f, string jogoSteam)
    {
        var n = IOPath.GetFileNameWithoutExtension(f);
        DateTime d;
        var m = (jogoSteam == null ? nossa : dela).Match(n);
        if (!m.Success)
            return null;
        if (!DateTime.TryParseExact(m.Groups[jogoSteam == null ? 2 : 1].Value,
                                    jogoSteam == null ? "yyyy-MM-dd HH-mm-ss" : "yyyyMMddHHmmss",
                                    CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
            return null;
        return new Foto { Arq = f, Jogo = jogoSteam ?? m.Groups[1].Value, Quando = d };
    }
    // nomes = numero na Steam -> nome do jogo; captura de jogo que nao esta mais no PC tambem entra.
    public static List<Foto> Todas(string pasta, string steam, Dictionary<string, string> nomes)
    {
        var r = new List<Foto>();
        try
        {
            if (Directory.Exists(pasta))
                r.AddRange(
                    Directory.GetFiles(pasta, "*.png").Select(f => Ler(f, null)).Where(x => x != null));
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        try
        {
            var vc =
                IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Captures");
            if (Directory.Exists(vc))
            {
                foreach (var f in Directory.GetFiles(vc, "*.png").Concat(Directory.GetFiles(vc, "*.jpg")))
                {
                    var x = Ler(f, null);
                    if (x != null && r.All(q => Math.Abs((q.Quando - x.Quando).TotalSeconds) > 2))
                        r.Add(x);
                }
                foreach (var f in Directory.GetFiles(vc, "*.mp4"))
                {
                    var nm = IOPath.GetFileNameWithoutExtension(f);
                    var limpo = Regex.Replace(nm, @"\s+\d{4}-\d{2}-\d{2}.*$", "").Trim();
                    r.Add(new Foto { Arq = f, Jogo = (limpo == "" ? nm : limpo) + " (Clipe)", Quando = File.GetLastWriteTime(f), Video = true });
                }
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        try
        {
            var u = IOPath.Combine(steam, "userdata");
            if (Directory.Exists(u))
                foreach (var c in Directory.GetDirectories(u))
                {
                    var o = IOPath.Combine(c, @"760\remote");
                    if (!Directory.Exists(o))
                        continue;
                    foreach (var j in Directory.GetDirectories(o))
                    {
                        var p = IOPath.Combine(j, "screenshots");
                        if (!Directory.Exists(p))
                            continue;
                        var id = IOPath.GetFileName(j);
                        string n;
                        if (!nomes.TryGetValue(id, out n))
                            n = "Captura da Steam";
                        foreach (var f in Directory.GetFiles(p, "*.jpg"))
                        {
                            var x = Ler(f, n);
                            if (x != null)
                            {
                                x.Id = id;
                                r.Add(x);
                            }
                        }
                    }
                }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return r.OrderByDescending(x => x.Quando).ToList();
    }
    // "hoje", "ontem", "há 5 dias" ou a data.
    public static string Faz(DateTime d, DateTime agora)
    {
        int n = (agora.Date - d.Date).Days;
        return n <= 0   ? "hoje"
               : n == 1 ? "ontem"
               : n < 30 ? "há " + n + " dias"
                        : d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    }
}

partial class Inicio
{
    class Alvo
    {
        public string Nome, Nota, Des;
        public Action F;
        public Border B;
        public TextBlock T, N;
        public FrameworkElement I, Aperte;
        public FrameworkElement Fala;
        public Brush Fundo;
        public bool Forte, Aberto;
        public ImageSource Figura;
        public double AlvoW = -1, AlvoOp = -1;
    }
    readonly Canvas telaAcoes = new Canvas(), telaAtalhos = new Canvas();
    readonly List<Alvo> acoes = new List<Alvo>(), atalhos = new List<Alvo>();
    int andar = 1, iAcao, iAtalho;
    bool daCasa;
    List<Foto> fotos = new List<Foto>();
    int volume = -1;
    const double YACOES = 520, YATALHOS = 948, BOLA = 60;

    // Abas no alto, iguais em todas as telas. L1 e R1 passam de uma para outra.
    void Abas(Canvas onde, int qual)
    {
        var p = Lado();
        if (sobre == null)
            p.Children.Add(Lateral(Tecla.L1));
        var nomes = new[] { "Jogos", "Biblioteca", "Aplicativos", "Capturas", "Troféus" };
        for (int i = 0; i < nomes.Length; i++)
        {
            if (sobre != null && i != 2)
                continue;
            int k = i;
            var t = Texto(nomes[i], 23, i == qual ? FontWeights.SemiBold : FontWeights.Normal, Calor.CREME);
            t.Opacity = i == qual ? 1 : 0.55;
            var c = new StackPanel { Background = Brushes.Transparent,
                                     Margin = new Thickness(i == 0 || sobre != null ? 6 : 17, 0, 17, 0) };
            c.Children.Add(t);
            c.Children.Add(new Rectangle { Height = 3, RadiusX = 1.5, RadiusY = 1.5,
                                           Fill = i == qual ? Calor.Creme : Brushes.Transparent,
                                           Margin = new Thickness(0, 7, 0, 0) });
            c.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                if (k != qual)
                    Aba(k);
            };
            p.Children.Add(c);
        }
        if (sobre == null)
            p.Children.Add(Lateral(Tecla.R1));
        Por(p, X0 + 62, 68);
        onde.Children.Add(p);
    }
    FrameworkElement Lateral(Tecla t)
    {
        var b = Botao(t);
        b.LayoutTransform = new ScaleTransform(0.72, 0.72);
        b.Opacity = 0.7;
        b.VerticalAlignment = VerticalAlignment.Top;
        b.Margin = new Thickness(0, 1, 10, 0);
        return b;
    }
    void Aba(int k)
    {
        pagina = volta = null;
        k = (k + 5) % 5;
        if (k == 0)
        {
            Toque.Tocar("aba");
            SairApps();
        }
        else if (k == 1)
            VerBiblioteca();
        else if (k == 2)
            VerApps();
        else if (k == 3)
            VerFotos();
        else
            VerTrofeus();
    }
    Canvas abasCasa;
    void AbasDaCasa()
    {
        if (abasCasa != null)
            frente.Children.Remove(abasCasa);
        abasCasa = new Canvas();
        Abas(abasCasa, 0);
        frente.Children.Add(abasCasa);
        MontarGruposCasa();
    }
    StackPanel barraGrupos;
    void MontarGruposCasa()
    {
        if (abasCasa == null)
            return;
        if (barraGrupos != null)
        {
            abasCasa.Children.Remove(barraGrupos);
            barraGrupos = null;
        }
        if (Mapa.Teste != null || sobre != null || colecoes.Count == 0)
            return;
        var gs = Grupos();
        var mostrar = new List<string>();
        foreach (var g in gs)
        {
            if (mostrar.Count < 7 || string.Equals(g, pg.Grupo, StringComparison.OrdinalIgnoreCase))
            {
                if (!mostrar.Contains(g))
                    mostrar.Add(g);
            }
        }
        if (mostrar.Count > 7)
            mostrar = mostrar.Take(6).Concat(new[] { pg.Grupo }).Distinct().ToList();
        var p = Lado();
        foreach (var g in mostrar)
        {
            var x = g;
            bool ativo = string.Equals(x, pg.Grupo, StringComparison.OrdinalIgnoreCase);
            var tx = Texto(16, ativo ? FontWeights.SemiBold : FontWeights.Normal);
            tx.Text = x == "" ? "Todos" : x == "*" ? "Favoritos" : x;
            tx.Foreground = new SolidColorBrush(ativo ? CHAO : Calor.CREME);
            tx.Opacity = ativo ? 1 : 0.78;
            tx.VerticalAlignment = VerticalAlignment.Center;
            var b = new Border { Height = 32,
                                 CornerRadius = new CornerRadius(16),
                                 Padding = new Thickness(14, 0, 14, 1),
                                 Margin = new Thickness(0, 0, 8, 0),
                                 Background = ativo ? Calor.Aceso : Branco(0.08),
                                 Child = tx };
            b.MouseLeftButtonUp += (o, e) =>
            {
                e.Handled = true;
                Toque.Tocar("aba");
                PorGrupo(x);
            };
            p.Children.Add(b);
        }
        var d = Texto(14, FontWeights.Normal);
        d.Text = ctl.Sony ? "△ categoria" : "Y categoria";
        d.Foreground = Branco(0.45);
        d.VerticalAlignment = VerticalAlignment.Center;
        d.Margin = new Thickness(6, 0, 0, 0);
        p.Children.Add(d);
        Por(p, X0, 122);
        abasCasa.Children.Add(p);
        barraGrupos = p;
    }

    Alvo Botao(Canvas onde, Alvo a, double x, double alt)
    {
        a.I = Desenho(a.Des, 24);
        a.T = Texto(a.Nome, 21, FontWeights.SemiBold, Calor.CREME);
        a.T.VerticalAlignment = VerticalAlignment.Center;
        var g = Lado();
        g.VerticalAlignment = VerticalAlignment.Center;
        if (a.Des == "Jogar")
        {
            a.I.HorizontalAlignment = HorizontalAlignment.Center;
            a.Aperte = Disco();
            a.Aperte.Opacity = 0;
            var ds = new Grid { Margin = new Thickness(-6, 1, 10, 0) };
            ds.Children.Add(a.I);
            ds.Children.Add(a.Aperte);
            g.Children.Add(ds);
        }
        else
        {
            a.I.Margin = new Thickness(0, 1, 12, 0);
            g.Children.Add(a.I);
        }
        g.Children.Add(a.T);
        a.B = new Border { Height = alt, CornerRadius = new CornerRadius(alt / 2),
                           BorderThickness = new Thickness(1), Padding = new Thickness(24, 0, 26, 2),
                           Child = g };
        a.B.Measure(new Size(900, alt));
        a.B.Width = Math.Ceiling(a.B.DesiredSize.Width);
        Por(a.B, x, 0);
        onde.Children.Add(a.B);
        Clicar(a, acoes);
        return a;
    }
    void Clicar(Alvo a, List<Alvo> l)
    {
        int k = l.Count;
        l.Add(a);
        a.B.MouseLeftButtonUp += (s, e) =>
        {
            if (modo != "")
                return;
            e.Handled = true;
            andar = l == acoes ? 0 : 2;
            if (l == acoes)
                iAcao = k;
            else
                iAtalho = k;
            Andares();
            a.F();
        };
    }
    // Atalho: um circulo com o desenho. O escolhido abre e mostra o nome.
    void Bola(Panel onde, Alvo a)
    {
        a.I = a.Figura != null ? (FrameworkElement) new Image { Source = a.Figura, Width = 30, Height = 30 }
                               : Desenho(a.Des, 26);
        a.I.Margin = new Thickness(a.Figura != null ? 14 : 16, 0, 0, 0);
        a.I.VerticalAlignment = VerticalAlignment.Center;
        a.T = Texto(a.Nome, 20, FontWeights.SemiBold, Calor.CREME);
        a.N = Texto(a.Nota, 16, FontWeights.Normal, Calor.CREME);
        var d = new StackPanel { Margin = new Thickness(10, 0, a.Aberto ? 14 : 22, 2),
                                 VerticalAlignment = VerticalAlignment.Center, Opacity = a.Aberto ? 1 : 0 };
        d.Children.Add(a.T);
        if (a.Nota != null)
            d.Children.Add(a.N);
        a.Fala = d;
        double w0 = a.Aberto ? Aberta(a) : BOLA;
        a.AlvoW = w0;
        a.AlvoOp = a.Aberto ? 1 : 0;
        var g = Lado();
        g.Children.Add(a.I);
        g.Children.Add(d);
        a.B = new Border { Width = w0,
                           Height = BOLA,
                           CornerRadius = new CornerRadius(BOLA / 2),
                           BorderThickness = new Thickness(1),
                           Margin = new Thickness(0, 0, 4, 0),
                           ClipToBounds = true,
                           Child = g };
        onde.Children.Add(a.B);
        Clicar(a, atalhos);
    }
    static double Aberta(Alvo a)
    {
        a.Fala.Measure(new Size(double.PositiveInfinity, BOLA));
        return Math.Ceiling(44 + a.Fala.DesiredSize.Width);
    }
    // Botoes do jogo escolhido: so entra o que funciona para ele.
    void MontarAcoes()
    {
        telaAcoes.Children.Clear();
        acoes.Clear();
        if (fichas.Count == 0)
        {
            Botao(telaAcoes,
                  new Alvo { Nome = "Procurar jogos", Des = "Grade", F = () => VerVarrer(), Forte = true }, 0,
                  56);
            iAcao = 0;
            Andares();
            return;
        }
        var f = fichas[sel];
        double x = 0;
        Action<string, string, Action> por = (n, d, a) =>
        {
            var b = Botao(telaAcoes, new Alvo { Nome = n, Des = d, F = a, Forte = d == "Jogar" }, x, 56);
            x += b.B.Width + 12;
        };
        por(EhVivo(f) ? "Voltar ao jogo" : "Jogar", "Jogar", () => Jogar(f));
        if (f.App == null)
            por("Otimizar", "Medidor", () => VerOtimo(f));
        por("Mais", "Mais", () => VerMais(f));
        PorMusica(x);
        iAcao = Math.Min(iAcao, acoes.Count - 1);
        Andares();
    }
    // Tudo que o jogo tem, num painel so, para a tela inicial ficar limpa.
    void VerMais(Ficha f)
    {
        Toque.Tocar("abrir");
        Painel("mais", f.G.Titulo, null);
        var id = Ficha.Numero(f.G);
        if (f.Total > 0)
            Por("Conquistas", () => VerConquistas(f), "Trofeu", null, null,
                f.Feitas >= f.Total ? "Platinado" : "Faltam " + (f.Total - f.Feitas) + " para platinar");
        int q = fotos.Count(z => DoJogo(z, f));
        if (q > 0)
            Por("Capturas", () => VerFotos(f), "Captura", null, null, q == 1 ? "1 foto" : q + " fotos");
        if (PedeControle(f))
            Por(Idioma.Qual == "en" ? "Game profile" : "Perfil de controle", () => VerControle(f), "Controle", "O que cada botão faz");
        if (!Tela.Uma && f.App == null)
            Por("Tela: " + Tela.NomeDe(f.G.Casa),
                () =>
                {
                    TrocarTela();
                    VerMais(f);
                },
                "Tela", "Aperte para trocar");
        if (Direto.Tem(f.G))
            Por(Direto.Ligado(dir, f.G) ? "Pular o launcher: ligado" : "Pular o launcher: desligado",
                () => VerLauncher(f), "Janela");
        if (Regex.IsMatch(id ?? "", @"^\d+$") && Web.Navegador() != null)
        {
            Por("Guias",
                () =>
                {
                    Fechar();
                    daCasa = true;
                    AbrirSite("https://steamcommunity.com/app/" + id + "/guides/");
                },
                "Guias", "Dicas de outros jogadores");
            Por("Página na loja",
                () =>
                {
                    Fechar();
                    daCasa = true;
                    AbrirSite("https://store.steampowered.com/app/" + id + "/");
                },
                "Loja");
        }
        if (f.App == null)
        {
            var cs = Saves.Copias(f.G.Titulo);
            Por("Jogos salvos", () => VerSaves(f), "Baixar",
                cs.Count == 0
                    ? "Guarde uma cópia do seu progresso"
                    : Idioma.T("Última cópia") + ": " + Saves.Dia(Saves.Quando(cs[0]), DateTime.Now));
        }
        if (f.App == null)
            Por("Organizar", () => VerGosto(f), "Estrela",
                f.Fav ? "Está nos favoritos" : "Favoritos, coleções e esconder");
        if (f.App == null)
            Por(Idioma.Qual == "en" ? "Uninstall game" : "Desinstalar jogo",
                () => VerRemocao(f), "Janela", DestinoRemocao(f) == appsInstalados ? "Windows" : "Steam");
        if (opcoes.Count == 0)
            Por("Voltar", Fechar);
        PeDoPainel();
        Marcar();
    }
    const string appsInstalados = "ms-settings:appsfeatures";
    static string DestinoRemocao(Ficha f)
    {
        // Numero() também resolve IDs de arte para outras lojas. Só usar a instalação real.
        uint id;
        if (f.App != null || !uint.TryParse(f.Id, out id) || id == 0 ||
            f.Id != id.ToString(CultureInfo.InvariantCulture) || f.G.Abrir != "steam://rungameid/" + f.Id)
            return appsInstalados;
        return "steam://uninstall/" + f.Id;
    }
    void VerRemocao(Ficha f, string erro = null)
    {
        bool en = Idioma.Qual == "en";
        string destino = DestinoRemocao(f);
        bool steam = destino != appsInstalados;
        bool ocupado = EhVivo(f) || abrindo != null || sobre != null ||
            (Mapa.Teste == null && Rodando(f.G, null));
        Painel("removerjogo", f.G.Titulo, erro ?? (ocupado ?
            (en ? "Close the game first." : "Feche o jogo antes de desinstalar.") : steam ?
            (en ? "Confirm removal in Steam." : "A Steam vai pedir a confirmação da desinstalação.") :
            (en ? "Find the game in Installed apps or use its store." :
                  "Procure o jogo nos aplicativos instalados do Windows. Se não aparecer, use a loja de origem.")));
        Por(en ? "Cancel" : "Cancelar", () => VerMais(f), "Desfazer");
        if (!ocupado && erro == null)
            Por(steam ? (en ? "Continue in Steam" : "Continuar na Steam") :
                        (en ? "Open installed apps" : "Abrir aplicativos instalados"), () =>
            {
                if (Mapa.Teste != null) return;
                if (EhVivo(f) || abrindo != null || sobre != null || Rodando(f.G, null) ||
                    destino != DestinoRemocao(f)) { VerRemocao(f); return; }
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(destino)
                        { UseShellExecute = true });
                    Close();
                }
                catch (Exception) { VerRemocao(f, en ? "Could not open the uninstaller." :
                                                       "Não foi possível abrir o desinstalador."); }
            }, "Janela");
        opcao = 0;
        PeDoPainel();
        Marcar();
    }
    // Copias do progresso: guardar agora ou voltar a uma antiga.
    void VerSaves(Ficha f, string feito = null)
    {
        Toque.Tocar("abrir");
        var cs = Saves.Copias(f.G.Titulo);
        Painel("saves", "Jogos salvos",
               feito ?? (Saves.Ligado(dir)
                             ? "O app guarda uma cópia do seu progresso depois de cada partida. Ficam as 5 " +
                               "mais novas."
                             : "A cópia automática está desligada. Ligue em Configurações, Jogos e telas."));
        Por("Copiar agora",
            () => FazerSave(f, "Copiando",
                            () =>
                            {
                                var x = Saves.Copiar(f.G.Titulo, Saves.Pastas(f.G));
                                return x == "copiou"  ? "Cópia guardada."
                                       : x == "igual" ? "Nada mudou desde a última cópia."
                                       : x == "nada"
                                           ? Saves.NoServidor(f.G.Titulo)
                                                 ? "Este jogo guarda o progresso no servidor dele."
                                                 : "Ainda não sei onde este jogo guarda o progresso. Jogue " +
                                                   "e salve uma vez: o app aprende sozinho."
                                       : x == "grande"
                                           ? "Os arquivos deste jogo são grandes demais para copiar sozinho."
                                           : "O disco está quase cheio. Libere espaço primeiro.";
                            }),
            "Baixar");
        foreach (var c0 in cs.Take(Saves.QUANTAS + 1))
        {
            var c = c0;
            Por(Saves.Dia(Saves.Quando(c), DateTime.Now), () => VoltarSave(f, c), "Desfazer",
                c.Length < 1 << 20 ? Math.Max(1, c.Length >> 10) + " KB" : (c.Length >> 20) + " MB");
        }
        PeDoPainel();
        Marcar();
    }
    void VoltarSave(Ficha f, System.IO.FileInfo c)
    {
        Painel("saves", "Voltar a esta cópia?",
               "O progresso de agora vira outra cópia antes, então dá para desfazer. Se a Steam perguntar, " +
               "escolha os arquivos deste PC.");
        Por("Não mexer", () => VerSaves(f), "Desfazer");
        Por(Idioma.T("Voltar para") + " " + Saves.Dia(Saves.Quando(c), DateTime.Now),
            () =>
            {
                if (Rodando(f.G, null))
                {
                    VerSaves(f, "Feche o jogo primeiro.");
                    return;
                }
                FazerSave(f, "Devolvendo",
                          () =>
                          {
                              Saves.Restaurar(f.G.Titulo, c.FullName, Saves.Pastas(f.G));
                              return "Pronto. O jogo abre com o progresso dessa cópia.";
                          });
            },
            "Baixar");
        PeDoPainel();
        Marcar();
    }
    bool salvando;
    void FazerSave(Ficha f, string nome, Func<string> faz)
    {
        if (salvando)
            return;
        salvando = true;
        Painel("saves", nome, "Um instante.");
        Marcar();
        new Thread(() =>
                   {
                       string s;
                       try
                       {
                           s = faz();
                       }
                       catch (Exception x)
                       {
                           s = Idioma.T("Não deu certo") + ": " + x.Message;
                       }
                       Dispatcher.BeginInvoke((Action)(() =>
                                                       {
                                                           salvando = false;
                                                           if (modo == "saves")
                                                               VerSaves(f, s);
                                                       }));
                   }) { IsBackground = true }
            .Start();
    }
    static bool Rodando(Jogo g, JogoUnreal u)
    {
        var h = Programa.Processos();
        return Programa.Aberto(g, h) ||
               u != null && h.Any(x => x.StartsWith(u.Nome + "-Win", StringComparison.OrdinalIgnoreCase));
    }
    // Otimizar para este PC: mostra o que leu, a meta de cada jeito e o que vai fazer.
    bool doisLados;
    int usoOtimo;
    // Um dos dois jeitos, com o tempo de cada quadro em letra grande.
    void DoisJeitos(Panel onde, string des, string nome, Plano p, bool uso, Action f)
    {
        var tinta = new SolidColorBrush(Calor.CREME);
        var chapa = new SolidColorBrush(Color.FromArgb(15, 255, 243, 226));
        var s = new StackPanel { Margin = new Thickness(26, 24, 20, 0) };
        var topo = Lado();
        var ic = Desenho(des, 28);
        Pintar(ic, tinta);
        topo.Children.Add(ic);
        if (uso)
        {
            var c = Texto("Em uso", 16, FontWeights.SemiBold, Calor.CREME);
            c.Foreground = tinta;
            topo.Children.Add(new Border { BorderThickness = new Thickness(1.5), BorderBrush = tinta,
                                           CornerRadius = new CornerRadius(13),
                                           Padding = new Thickness(12, 2, 12, 4),
                                           Margin = new Thickness(16, 0, 0, 0), Child = c });
        }
        topo.Height = 32;
        s.Children.Add(topo);
        Action<string, double, FontWeight, double, Thickness> l = (x, tam, peso, op, m) =>
        {
            var a = Texto(x, tam, peso, Calor.CREME);
            a.Foreground = tinta;
            a.Opacity = op;
            a.Margin = m;
            a.TextTrimming = TextTrimming.CharacterEllipsis;
            s.Children.Add(a);
        };
        l(nome, 25, FontWeights.SemiBold, 1, new Thickness(0, 16, 0, 0));
        l(Otimo.Milis(p.Ms), 56, FontWeights.SemiBold, 1, new Thickness(-2, 2, 0, 0));
        l("por imagem", 18, FontWeights.Normal, 0.62, new Thickness(0, -4, 0, 12));
        l(p.Meta, 20, FontWeights.SemiBold, 0.86, new Thickness(0));
        var b = new Border { Width = (LP - 16) / 2,
                             Height = 264,
                             CornerRadius = new CornerRadius(16),
                             Margin = new Thickness(opcoes.Count == 0 ? 0 : 16, 0, 0, 0),
                             Background = chapa,
                             Child = s };
        Linha(b);
        Opcoes(onde, b, f,
               e =>
               {
                   Cobrir(chapa, e ? Calor.CREME : Color.FromArgb(15, 255, 243, 226));
                   Cobrir(tinta, e ? CHAO : Calor.CREME);
               });
    }
    void VerOtimo(Ficha f, int qual = 0, string feito = null)
    {
        doisLados = false;
        otimoDe = f;
        otimoFeito = feito;
        Toque.Tocar("abrir");
        var g = f.G;
        var tela = Tela.Atual() ?? (Troca.Conectadas().Contains(g.Casa) ? g.Casa : g.Casa);
        var u = string.IsNullOrEmpty(g.Arquivo) ? Otimo.DaUnreal(PastaDe(f)) : null;
        var esc = Otimo.Escolhido(dir, g.Nome, tela);
        var d = Tela.De(tela) ?? Tela.Grande;
        var r = Otimo.Planejar(dir, g, u, tela, "rapido");
        var b = Otimo.Planejar(dir, g, u, tela, "imagem");
        var sx = Otimo.Planejar(dir, g, u, tela, "console");
        string pc = Maquina.Atual.Resumo + "\n" + d.Nome + ", " + d.W + "x" + d.H + ", " + d.Hz + " Hz" +
                    (r.Medido > 0 ? "\n" + Idioma.T("Última partida") + ": " + r.Medido + " FPS, " +
                                        Otimo.Milis(1000.0 / r.Medido)
                                  : "");
        Painel("otimo", Idioma.T("Otimizar") + " " + g.Titulo, pc);
        if (feito != null)
        {
            var a = Texto(feito, 21, FontWeights.SemiBold, Calor.CREME);
            a.TextWrapping = TextWrapping.Wrap;
            a.Margin = new Thickness(0, -8, 0, 24);
            painel.Children.Add(a);
        }
        var ex = Antigo.Guardado(g.Nome);
        if (ex == null)
            Examinar(f);
        else if (ex.Texto != "")
            Frase((ex.Velho ? Idioma.T("Jogo antigo") + "  ·  " : "") + ex.Texto, 18, FontWeights.Normal, 0.62, 20);
        if (!r.Mexe)
        {
            var a = Texto("Este jogo não deixa mudar os gráficos por fora. Dentro dele, use:", 21,
                          FontWeights.Normal, CLARO);
            a.TextWrapping = TextWrapping.Wrap;
            a.Margin = new Thickness(0, -8, 0, 8);
            painel.Children.Add(a);
            var c = Texto(Maquina.Atual.Meta(d.H, d.Hz), 23, FontWeights.SemiBold, Calor.CREME);
            c.TextWrapping = TextWrapping.Wrap;
            c.Margin = new Thickness(0, 0, 0, 24);
            painel.Children.Add(c);
            PorNivel(f);
            PorAntigo(f, ex);
            PorMudou(f, u);
            Por("Entendi", Fechar, "Jogar", "O app já libera memória, processador e placa ao abrir o jogo");
            PeDoPainel();
            Marcar();
            return;
        }
        Action<string> usar = m =>
        {
            if (Rodando(g, u))
            {
                VerOtimo(f, qual, "Feche o jogo primeiro. Ele grava os ajustes ao sair.");
                return;
            }
            try
            {
                if (NivelConsole.Ligado(dir, g.Nome))
                    NivelConsole.Tirar(dir, g.Nome);
                Todos.Largar(dir, g.Nome);
                var s = Otimo.Aplicar(dir, g, u, tela, m);
                if (Antigo.Preparar(dir, g.Nome, ex))
                    s = (s == "" ? "" : s + " · ") + Idioma.T("menus no tamanho certo");
                bool gpuOk = GpuWindows.ForcarDedicada(dir, g.Nome, PastaDe(f));
                if (gpuOk)
                    s = (s == "" ? "" : s + " · ") + "GPU dedicada ativada";
                VerOtimo(f, 3,
                         s == "" ? "Este jogo já está no melhor ponto para esta tela."
                                 : Idioma.T("Pronto") + ": " + s);
            }
            catch (Exception x)
            {
                VerOtimo(f, 0, "Não consegui gravar: " + x.Message);
            }
        };
        doisLados = true;
        usoOtimo = esc == "imagem" ? 1 : 0;
        var par = Lado();
        par.Margin = new Thickness(0, 0, 0, 16);
        painel.Children.Add(par);
        DoisJeitos(par, "Medidor", "Resposta rápida", r, esc == "rapido", () => usar("rapido"));
        DoisJeitos(par, "Tela", "Imagem bonita", b, esc == "imagem", () => usar("imagem"));
        Por("Fidelidade Inteligente (" + sx.Fps + " FPS cravados)", () => usar("console"), "Estrela",
            sx.Meta + " · Nitidez e texturas no alto + reconstrução (DLSS/FSR/XeSS) e frametime sem engasgos",
            null, esc == "console" ? "Em uso" : null);
        PorNivel(f);
        if (esc != "")
        {
            Por("Jogar agora",
                () =>
                {
                    Fechar();
                    Jogar(f);
                },
                "Jogar");
            Por("Voltar como estava",
                () =>
                {
                    if (Rodando(g, u))
                    {
                        VerOtimo(f, 3, "Feche o jogo primeiro. Ele grava os ajustes ao sair.");
                        return;
                    }
                    try
                    {
                        NivelConsole.Desfazer(dir, g, u, tela);
                        GpuWindows.Voltar(dir, g.Nome);
                        Antigo.Voltar(dir, g.Nome);
                        Todos.Largar(dir, g.Nome);
                        VerOtimo(f, 0, "Os seus ajustes voltaram.");
                    }
                    catch (Exception x)
                    {
                        VerOtimo(f, 3, "Não consegui gravar: " + x.Message);
                    }
                },
                "Desfazer");
        }
        PorAntigo(f, ex);
        PorMudou(f, u);
        if (!(Permissao.Vale && Permissao.Estado(dir) != ""))
            Por(Permissao.Estado(dir) != "" ? "Medição de FPS: falta reiniciar o PC"
                                            : "Medir o FPS de verdade",
                () =>
                {
                    if (Permissao.Estado(dir) != "")
                        return;
                    int q = opcao;
                    new Thread(
                        () =>
                        {
                            bool sim = Permissao.Pedir(dir, true);
                            Dispatcher.BeginInvoke(
                                (Action)(() =>
                                         {
                                             Topmost = true;
                                             Activate();
                                             if (modo == "otimo")
                                                 VerOtimo(
                                                     f, q,
                                                     sim ? "Medição ligada. Vale depois de reiniciar o PC."
                                                         : "A medição continua desligada.");
                                         }));
                        }) { IsBackground = true }
                        .Start();
                    Topmost = false;
                },
                "Ajustes",
                Permissao.Estado(dir) != "" ? null : "Põe você no grupo do Windows que lê medições");
        if (d.Hz < 90)
        {
            var a = Texto(
                string.Format(Idioma.T("Esta tela mostra {0} imagens por segundo. Na resposta rápida o " +
                                       "jogo calcula mais do que ela mostra, e o controle responde antes."),
                              d.Hz),
                18, FontWeights.Normal, CLARO);
            a.TextWrapping = TextWrapping.Wrap;
            a.Opacity = 0.75;
            a.Margin = new Thickness(0, 12, 0, 0);
            painel.Children.Add(a);
        }
        opcao = Math.Min(qual, opcoes.Count - 1);
        PeDoPainel();
        Marcar();
    }
    // Nivel console: ajustes para as pecas mais o multi frame gen, tudo por aqui.
    static string NomeFator(int m)
    {
        return m == NivelConsole.AUTO ? Idioma.T("Automático") : m + "x";
    }
    // A analise le a pasta do jogo, que pode estar num disco lento: fora da linha da tela.
    void Examinar(Ficha f)
    {
        if (Mapa.Teste != null)
            return;
        new Thread(() =>
                   {
                       try
                       {
                           Antigo.Olhar(f.G, PastaDe(f));
                       }
                       catch (Exception)
                       {
                           return;
                       }
                       Dispatcher.BeginInvoke((Action)(() =>
                                                       {
                                                           var e = Antigo.Guardado(f.G.Nome);
                                                           if (modo == "otimo" && otimoDe == f && e != null &&
                                                               e.Texto != "")
                                                               VerOtimo(f, opcao, otimoFeito);
                                                       }));
                   }) { IsBackground = true }
            .Start();
    }
    Ficha otimoDe;
    string otimoFeito;
    void PorAntigo(Ficha f, Exame e)
    {
        if (e == null || !e.Velho || e.Tipo == "online" || e.Exe == "")
            return;
        var g = f.G;
        bool meu = Antigo.Meu(dir, g.Nome), ok = Antigo.Pronto(e);
        if (ok && !meu)
            return; // a pessoa ja tinha escolhido isto no Windows
        int q = opcoes.Count;
        Por(ok ? "Jogo antigo preparado" : "Preparar jogo antigo",
            () =>
            {
                try
                {
                    if (ok)
                        Antigo.Voltar(dir, g.Nome);
                    else
                        Antigo.Preparar(dir, g.Nome, e);
                    VerOtimo(f, q, ok ? "Voltou como era." : "Pronto. Vale na próxima vez que o jogo abrir.");
                }
                catch (Exception x)
                {
                    VerOtimo(f, q, "Não consegui gravar: " + x.Message);
                }
            },
            "Turbo", "Menus nítidos e no tamanho certo em qualquer tela. Nenhum arquivo do jogo muda", null,
            ok ? "Ligado" : null);
    }
    void PorMudou(Ficha f, JogoUnreal u)
    {
        int q = opcoes.Count;
        Por("Raio-x do jogo", () => VerMudou(f, u, q), "Medidor",
            "Recomendações para este jogo e tudo o que o app mudou nele");
    }
    // Ler a pasta e o registro do Windows pode levar uns segundos num HD: fora da linha da tela.
    void VerMudou(Ficha f, JogoUnreal u, int qual)
    {
        Toque.Tocar("abrir");
        Painel("mudou", "Raio-x do jogo", "Olhando o jogo, o disco e a última partida...");
        Por("Voltar", () => VerOtimo(f, qual), "Desfazer");
        Marcar();
        var hz = (Tela.De(Tela.Atual() ?? f.G.Casa) ?? Tela.Grande).Hz;
        if (Mapa.Teste != null)
            return;
        new Thread(() =>
                   {
                       List<string> dicas;
                       try
                       {
                           var p = PastaDe(f);
                           dicas = Raiox.Pensar(Raiox.Juntar(dir, f.G, p, hz, Antigo.Olhar(f.G, p)));
                       }
                       catch (Exception)
                       {
                           dicas = new List<string>();
                       }
                       Dispatcher.BeginInvoke((Action)(() =>
                                                       {
                                                           if (modo == "mudou")
                                                               MostrarRaiox(f, u, qual, dicas);
                                                       }));
                   }) { IsBackground = true }
            .Start();
    }
    // Todos os jogos ja medidos, do que mais engasga para o que menos engasga.
    class Medido
    {
        public Ficha F;
        public Raiox.Dados D;
    }
    void VerRaios()
    {
        Toque.Tocar("abrir");
        Painel("raios", "Raio-x dos jogos", "Lendo as últimas partidas...");
        Por("Voltar", Fechar, "Desfazer");
        Marcar();
        if (Mapa.Teste != null)
            return;
        var todos = fichas.Where(x => x.App == null).ToList();
        new Thread(() =>
                   {
                       var l = new List<Medido>();
                       foreach (var f in todos)
                           try
                           {
                               l.Add(new Medido { F = f, D = Raiox.Juntar(dir, f.G, PastaDe(f), 0, null, true) });
                           }
                           catch (Exception)
                           {
                           }
                       Dispatcher.BeginInvoke((Action)(() =>
                                                       {
                                                           if (modo == "raios")
                                                               MostrarRaios(l);
                                                       }));
                   }) { IsBackground = true }
            .Start();
    }
    void MostrarRaios(List<Medido> todos)
    {
        var l = todos.Where(x => Raiox.Curto(x.D) != "").OrderByDescending(x => Raiox.Peso(x.D)).Take(6).ToList();
        Painel("raios", "Raio-x dos jogos",
               l.Count > 0 ? "Estes engasgaram na última partida. Escolha um para ver o que fazer."
                           : "Nenhum jogo medido engasgou na última partida. Jogue um pouco e volte aqui.");
        foreach (var x in l)
        {
            var f = x.F;
            Por(f.G.Titulo,
                () => VerMudou(f, string.IsNullOrEmpty(f.G.Arquivo) ? Otimo.DaUnreal(PastaDe(f)) : null, 0),
                "Medidor", Raiox.Curto(x.D));
        }
        Por("Voltar", Fechar, "Desfazer");
        PeDoPainel();
        Marcar();
    }
    void MostrarRaiox(Ficha f, JogoUnreal u, int qual, List<string> dicas)
    {
        Painel("mudou", "Raio-x do jogo", f.G.Titulo);
        Frase("Recomendações", 21, FontWeights.SemiBold, 1, 10);
        foreach (var s in dicas.Take(4))
            Frase(s, 18, FontWeights.Normal, 0.85, 12);
        if (dicas.Count == 0)
            Frase("Nada a mudar pelo que o app mediu até agora.", 18, FontWeights.Normal, 0.85, 12);
        var l = Antigo.Mudou(dir, f.G.Nome, u);
        Frase("O que o app mudou", 21, FontWeights.SemiBold, 1, 10);
        foreach (var s in l)
            Frase(s, 16, FontWeights.Normal, 0.75, 6);
        Frase(l.Count == 0 ? "Nenhum arquivo colocado ou trocado neste jogo."
                           : "Voltar como estava devolve os originais.",
              16, FontWeights.Normal, 0.62, 16);
        Por("Voltar", () => VerOtimo(f, qual), "Desfazer");
        PeDoPainel();
        Marcar();
    }
    void PorNivel(Ficha f)
    {
        int m = NivelConsole.Fator(dir, f.G.Nome);
        Por("Otimização máxima", () => VerNivel(f), "Turbo",
            "Ajusta o jogo para as suas peças e cria até 4x mais imagens", null,
            m == 0                                          ? null
            : NivelConsole.TipoDe(dir, f.G.Nome) == "video" ? "Ligado"
                                                            : NomeFator(m));
    }
    NivelConsole.Caso casoTeste;
    void VerNivel(Ficha f, int qual = 0, string feito = null)
    {
        Toque.Tocar("abrir");
        if (casoTeste != null)
        {
            MostrarNivel(f, casoTeste, qual, feito);
            return;
        }
        Painel("nivel", "Otimização máxima", "Olhando o jogo e as suas peças...");
        Marcar();
        new Thread(() =>
                   {
                       NivelConsole.Caso c;
                       try
                       {
                           c = NivelConsole.Olhar(f.G, NivelConsole.PastaDo(f.G));
                       }
                       catch (Exception)
                       {
                           c = new NivelConsole.Caso { Tipo = "sempasta" };
                       }
                       Dispatcher.BeginInvoke((Action)(() =>
                                                       {
                                                           if (modo == "nivel")
                                                               MostrarNivel(f, c, qual, feito);
                                                       }));
                   }) { IsBackground = true }
            .Start();
    }
    void Frase(string s, double tam, FontWeight peso, double op, double pe)
    {
        var a = Texto(s, tam, peso, Calor.CREME);
        a.TextWrapping = TextWrapping.Wrap;
        a.Opacity = op;
        a.Margin = new Thickness(0, 0, 0, pe);
        painel.Children.Add(a);
    }
    void MostrarNivel(Ficha f, NivelConsole.Caso c, int qual, string feito)
    {
        var g = f.G;
        bool lig = NivelConsole.Ligado(dir, g.Nome);
        int uso = NivelConsole.Fator(dir, g.Nome);
        var tipo = lig ? NivelConsole.TipoDe(dir, g.Nome) : c.Tipo;
        var tela = Tela.Atual() ?? (Troca.Conectadas().Contains(g.Casa) ? g.Casa : g.Casa);
        var d = Tela.De(tela) ?? Tela.Grande;
        bool cria = lig || c.Serve || c.Meu;
        Painel("nivel", Idioma.T("Otimização máxima") + ": " + g.Titulo,
               Maquina.Atual.Resumo + "\n" + d.Nome + ", " + d.W + "x" + d.H + ", " + d.Hz + " Hz");
        if (lig && feito == null && NivelConsole.Falta(dir, g.Nome))
            feito = "Falta um arquivo na pasta do jogo. Volte como estava e ligue de novo.";
        if (feito != null)
            Frase(feito, 21, FontWeights.SemiBold, 1, 20);
        if (!cria)
        {
            Frase(NivelConsole.Porque(c), 21, FontWeights.Normal, 0.8, 24);
            Por("Otimizar só os gráficos", () => VerOtimo(f), "Medidor");
            PeDoPainel();
            Marcar();
            return;
        }
        bool meu = lig && tipo == "meu";
        Action botaoMeu = () =>
            Por("Usar o gerador do TelaJogos", () => FazerNivel(f, c.ComMeu(), NivelConsole.AUTO), "Turbo",
                "Em teste. Serve em qualquer placa e nada é baixado");
        const string RISCO = "Pode dar falha na imagem, atrasar um pouco o controle ou fechar o jogo. " +
                             "Nunca use em jogo online.";
        if (!lig && !c.Serve)
        {
            Frase("O app escolhe os gráficos para as suas peças e o gerador do TelaJogos cria as imagens " +
                  "que faltam para a sua tela.",
                  21, FontWeights.Normal, 0.85, 14);
            Frase(RISCO, 18, FontWeights.Normal, 0.62, 22);
            botaoMeu();
            Por("Otimizar só os gráficos", () => VerOtimo(f), "Medidor");
            PeDoPainel();
            Marcar();
            return;
        }
        if (meu)
        {
            Frase("Ligado com o gerador do TelaJogos, em teste. Ele entra quando o jogo faz menos do que a " +
                  "tela mostra e sai quando sobra.",
                  21, FontWeights.Normal, 0.85, 14);
            Frase("Se nada mudar, use o jogo em janela sem borda.", 18, FontWeights.Normal, 0.62, 22);
        }
        else if (tipo == "video")
            Frase(lig ? "Ligado. A própria placa de vídeo cria os quadros neste jogo, até o dobro."
                      : "O app escolhe os gráficos para as suas peças e manda a própria placa de vídeo " +
                        "criar quadros, até o dobro.",
                  21, FontWeights.Normal, 0.85, 14);
        if (meu)
        {
        }
        else if (tipo == "video")
        {
            Frase(lig ? "Se nada mudar, use o jogo em tela cheia e desligue o V-Sync dentro dele."
                      : "Nenhum arquivo do jogo é tocado e nada é baixado. Pode atrasar um pouco o controle.",
                  18, FontWeights.Normal, 0.62, 22);
        }
        else if (!lig)
        {
            Frase("O app escolhe os gráficos para as suas peças e coloca um gerador de quadros no jogo. O " +
                  "jogo calcula parte das imagens e a placa cria o resto.",
                  21, FontWeights.Normal, 0.85, 14);
            if (tipo != "outro")
                Frase(
                    "Pode dar falha na imagem, atrasar um pouco o controle ou fechar o jogo. Nunca use em " +
                    "jogo online. " +
                    (NivelConsole.Completo(dir, c)
                         ? "O gerador é o MFG-Unlocker, de dashdogy. Ele já está neste PC, nada será baixado."
                         : "O gerador é o MFG-Unlocker, de dashdogy. O app procura no PC e só baixa da página " +
                           "oficial o que faltar."),
                    18, FontWeights.Normal, 0.62, 22);
        }
        else if (!NivelConsole.LigaSozinho(g, tipo))
            Frase("Falta uma coisa: dentro do jogo, em Gráficos, ligue a Geração de Quadros (Frame " +
                  "Generation). Só na primeira vez.",
                  20, FontWeights.SemiBold, 0.95, 20);
        if (!lig)
        {
            Por("Ligar a otimização máxima", () => FazerNivel(f, c, NivelConsole.AUTO), "Turbo",
                tipo == "video" ? null
                                : string.Format(Idioma.T("Cria só o que faltar para {0} por segundo"), d.Hz));
            if (c.Meu)
                botaoMeu();
            if (!Todos.Ligado(dir))
                Por("Ligar em todos os jogos", () => VerTodos(), "Grade",
                    "Os que você tem e os que instalar depois");
            Por("Agora não", () => VerOtimo(f), "Desfazer");
        }
        else
        {
            if (tipo != "video")
                for (int i = NivelConsole.AUTO; i <= 4; i++)
                {
                    int m = i;
                    if (meu && m > 2 && d.Hz / m < 30)
                        continue; /* menos de 30 de verdade fica ruim de jogar */
                    Por(NomeFator(m),
                        () =>
                        {
                            try
                            {
                                NivelConsole.Escolher(dir, g.Nome, m);
                                MostrarNivel(f, c, m - 1, null);
                            }
                            catch (Exception x)
                            {
                                MostrarNivel(f, c, m - 1, NivelConsole.Erro(x));
                            }
                        },
                        m == NivelConsole.AUTO ? "Turbo" : "Medidor",
                        m == NivelConsole.AUTO
                            ? string.Format(Idioma.T("Cria só o que faltar para {0} por segundo"), d.Hz)
                            : string.Format(Idioma.T("Nesta tela, bom para jogo que roda a {0} por segundo"),
                                            (int)Math.Ceiling(d.Hz / (double)m)),
                        null, uso == m ? "Em uso" : null);
                }
            if (NivelConsole.PodeDlss5(tipo))
            {
                bool d5 = NivelConsole.Dlss5(dir, g.Nome);
                bool temDll = NivelConsole.AcharDllDlss5(dir, c.Pasta) != null;
                int kD5 = opcoes.Count;
                Por("DLSS 5 (opcional)",
                    () =>
                    {
                        if (!d5 && !temDll)
                        {
                            try
                            {
                                System.Diagnostics.Process.Start("explorer.exe",
                                                                 NivelConsole.PastaNivel(dir));
                            }
                            catch (Exception)
                            {
                            }
                            MostrarNivel(
                                f, c, kD5,
                                "Coloque a nvngx_dlssnr.dll compatível com sua RTX na pasta aberta (nivel) e aperte aqui de novo.");
                            return;
                        }
                        try
                        {
                            NivelConsole.PorDlss5(dir, g.Nome, !d5);
                            MostrarNivel(f, c, kD5,
                                         !d5 ? "DLSS 5 ligado (Neural Rendering com escala automática)."
                                             : "DLSS 5 desligado.");
                        }
                        catch (Exception x)
                        {
                            MostrarNivel(f, c, kD5, NivelConsole.Erro(x));
                        }
                    },
                    "Estrela",
                    d5 ? "Neural Rendering ativo (escala automática). Aperte para desligar."
                    : temDll ? "Neural Rendering opcional para RTX. Desligado por padrão."
                             : "Opcional: coloque nvngx_dlssnr.dll na pasta nivel do app ou na pasta do jogo",
                    null, d5 ? "Ligado" : temDll ? "Desligado" : "Abrir pasta");
            }
            Por("Jogar agora",
                () =>
                {
                    Fechar();
                    Jogar(f);
                },
                "Jogar");
            Por("Voltar como estava", () => FazerNivel(f, c, 0), "Desfazer",
                "Tira tudo do jogo e devolve os seus ajustes");
        }
        opcao = Math.Min(qual, opcoes.Count - 1);
        PeDoPainel();
        Marcar();
    }
    bool fazNivel;
    void FazerNivel(Ficha f, NivelConsole.Caso c, int fator)
    {
        var g = f.G;
        if (fazNivel)
            return;
        var tela = Tela.Atual() ?? (Troca.Conectadas().Contains(g.Casa) ? g.Casa : g.Casa);
        var u = string.IsNullOrEmpty(g.Arquivo) ? Otimo.DaUnreal(PastaDe(f)) : null;
        if (Rodando(g, u))
        {
            MostrarNivel(f, c, 0, "Feche o jogo primeiro.");
            return;
        }
        fazNivel = true;
        Action<string> diz = s => Dispatcher.BeginInvoke((Action)(() =>
                                                                  {
                                                                      if (fazNivel && modo == "nivel")
                                                                      {
                                                                          Painel("nivel", s, "Um instante.");
                                                                          Marcar();
                                                                      }
                                                                  }));
        diz(fator == 0 ? "Devolvendo" : "Ajustando os gráficos");
        new Thread(() =>
                   {
                       string r;
                       try
                       {
                           if (fator == 0)
                           {
                               NivelConsole.Desfazer(dir, g, u, tela);
                               Todos.Largar(dir, g.Nome);
                               r = "O jogo voltou a ser como era.";
                           }
                           else
                           {
                               NivelConsole.Fazer(dir, g, u, tela, c, fator, diz);
                               r = "Pronto. O jogo já abre com a otimização máxima.";
                           }
                       }
                       catch (Exception x)
                       {
                           r = NivelConsole.Erro(x);
                           motor0("ERRO nivel console em " + g.Nome + ": " + x.Message);
                       }
                       Dispatcher.BeginInvoke((Action)(() =>
                                                       {
                                                           fazNivel = false;
                                                           if (modo == "nivel")
                                                               VerNivel(f, 0, r);
                                                       }));
                   }) { IsBackground = true }
            .Start();
    }
    void motor0(string s)
    {
        try
        {
            new Motor(dir, new List<Jogo>()).Log(s);
        }
        catch (System.IO.IOException)
        {
        }
    }
    static bool DoJogo(Foto z, Ficha f)
    {
        return z.Id != ""
                   ? z.Id == f.Id
                   : z.Jogo ==
                         Regex
                             .Replace(f.G.Titulo,
                                      "[" + Regex.Escape(new string(IOPath.GetInvalidFileNameChars())) + "]",
                                      "")
                             .Trim();
    }
    // Icone de um atalho para as telas prontas: se ainda nao chegou, o lugar fica vazio e as telas sao
    // refeitas quando todos chegarem.
    int figurasFora;
    System.Windows.Media.Imaging.BitmapSource FiguraDe(string alvo)
    {
        if (Mapa.Teste != null)
            return Atalho.Figura(alvo);
        var b = Atalho.Ja(alvo);
        if (b != Atalho.Vazia)
            return b;
        figurasFora++;
        Atalho.Depois(alvo, Dispatcher,
                      x =>
                      {
                          if (--figurasFora > 0)
                              return;
                          if (telaApps.Visibility == Visibility.Visible && modo == "apps")
                              MontarApps();
                          MontarAtalhos();
                      });
        return b;
    }
    void MontarAtalhos()
    {
        telaAtalhos.Children.Clear();
        atalhos.Clear();
        var l = new List<Alvo>();
        Action<string, string, string, Action> por = (n, no, d, a) =>
            l.Add(new Alvo { Nome = n, Nota = no, Des = d, F = a });
        if (Web.Discord() != null)
            por("Discord", Janelas.De("Discord").Count > 0 ? "Aberto" : "Conversas", "Discord",
                () =>
                {
                    daCasa = true;
                    AbrirDiscord();
                });
        if (Web.Navegador() != null)
            por("Navegador", "Internet", "Navegador",
                () =>
                {
                    daCasa = true;
                    AbrirNavegador();
                });
        if (Musica.Spotify() != null)
            por("Spotify", "Música", "Spotify", AbrirSpotify);
        foreach (var s in Atalho.Ler(dir))
        {
            var y = s;
            l.Add(new Alvo { Nome = y.Nome, Nota = y.Site ? "Site" : "Programa",
                             Des = y.Site ? "Link" : "Janela", F = () => AbrirAtalho(y),
                             Figura = y.Site ? null : FiguraDe(y.Alvo) });
        }
        por("Amigos", Amigos.Resumo(amigos), "Amigos", () => VerAmigos());
        por("Downloads", NotaBaixa(), "Baixar", VerStandby);
        l[l.Count - 1].Aberto = true;
        if (volume >= 0)
            por("Som", NotaSom(), "Som", VerVolume);
        por("Compartilhar", "Mostrar a tela", "Compartilhar",
            () =>
            {
                daCasa = true;
                Partilhar();
            });
        por("Abertos", NotaAbertos(), "Janela", () => VerAbertos());
        por("Desempenho", NotaPlaca(), "Medidor", VerSaude);
        {
            int ms = Semana.Ler(dir).Total;
            por("Sua semana", ms == 0 ? "O que você jogou" : Semana.Uteis0(ms), "Semana", VerSemana);
        }
        por("Configurações", "Som e controle", "Ajustes", () => VerConfig());
        por("Personalizar", "Esta tela do seu jeito", "Pincel", () => VerPersonalizar());
        por("Energia", null, "Sair", Energia);
        l[l.Count - 1].Aberto = true;
        por("Mais", "Desempenho e mais", "Grade", () => VerMais());
        por("Voltar para o Windows", null, "Janela", Close);
        l[l.Count - 1].Aberto = true;
        bool fabrica = pg.Barra.Count == 0;
        l = Arrumar(l);
        var fila = Lado();
        var doca = new Border { CornerRadius = new CornerRadius(BOLA / 2 + 9),
                                Background = new SolidColorBrush(Color.FromArgb(214, 29, 19, 17)),
                                BorderBrush = Branco(0.13),
                                BorderThickness = new Thickness(1),
                                Padding = new Thickness(8),
                                Child = fila };
        Por(doca, -9, -9);
        telaAtalhos.Children.Add(doca);
        foreach (var a in l)
        {
            if (fabrica && (a.Nome == "Amigos" && fila.Children.Count > 0 || a.Nome == "Configurações") ||
                (a.Nome == "Voltar para o Windows" || a.Nome == "Energia") && fila.Children.Count > 0)
                fila.Children.Add(new Rectangle { Width = 1, Height = 28, Fill = Branco(0.2),
                                                  Margin = new Thickness(6, 0, 8, 0),
                                                  VerticalAlignment = VerticalAlignment.Center });
            Bola(fila, a);
        }
        if (atalhos.Count > 0)
            atalhos[atalhos.Count - 1].B.Margin = new Thickness(0);
        iAtalho = Math.Min(iAtalho, atalhos.Count - 1);
        Andares();
        Dicas();
    }
    static string NotaAbertos()
    {
        int n = ProgramaAberto.Todos().Count;
        return n == 0 ? "Nenhum programa" : n == 1 ? "1 programa" : n + " programas";
    }
    // Programas abertos: ir para um, com o controle virando mouse, ou fechar.
    List<ProgramaAberto> abertos = new List<ProgramaAberto>();
    void VerAbertos(List<ProgramaAberto> l = null)
    {
        central = false;
        Listar(l);
    }
    // O botao PS, em qualquer tela: voltar para onde a pessoa estava, trocar de programa, musica, som,
    // controle e energia.
    bool central;
    string deOnde = "";
    int iSom = -1;
    TextBlock valorPor;
    void VerCentral()
    {
        if (pagina != null)
            SairDaPagina();
        volta = null;
        deOnde = modo == "caminho" || modo == "foto" ? modo == "foto" ? "capturas" : "trofeus"
                 : new[] { "config", "biblioteca", "apps", "trofeus", "capturas" }.Contains(modo) ? modo
                                                                                                  : "";
        central = true;
        Listar(null);
    }
    void SairCentral()
    {
        var d = deOnde;
        deOnde = "";
        central = false;
        Fechar();
        if (d == "config")
            VerConfig(cfgQual, cfgLinha);
        else if (d == "biblioteca")
            VerBiblioteca();
        else if (d == "apps")
            VerApps();
        else if (d == "trofeus")
            VerTrofeus();
        else if (d == "capturas")
            VerFotos(soDele);
    }
    void Atalhinhos()
    {
        if (veio != IntPtr.Zero || deOnde != "")
            Por("Página inicial",
                () =>
                {
                    deOnde = "";
                    Fechar();
                },
                "Grade");
        var exe = veio == IntPtr.Zero ? "" : Janelas.Dono(veio);
        bool nav = string.Equals(exe, IOPath.GetFileNameWithoutExtension(Web.Navegador() ?? "?"),
                                 StringComparison.OrdinalIgnoreCase);
        if (Proprio.Pode(exe, nav))
        {
            bool p = Proprio.Escolha(dir, exe) ?? eraProprio;
            Por("Quem usa o controle",
                () =>
                {
                    Proprio.Guardar(dir, exe, !p);
                    int q = opcao;
                    Listar(null);
                    opcao = Math.Min(q, opcoes.Count - 1);
                    Marcar();
                },
                "Controle",
                p ? "O programa entende o controle sozinho" : "O TelaJogos anda pelos botões do programa",
                null, p ? "O programa" : "O TelaJogos");
        }
        var m = Tocador.Agora;
        if (m != null && m.Titulo != "")
            Por(m.Titulo,
                () =>
                {
                    bool era = m.Toca;
                    Tocador.Mandar("trocar");
                    if (valorPor != null && opcao < opcoes.Count)
                        valorMusica.Text = Idioma.T(era ? "Pausada" : "Tocando");
                    m.Toca = !era;
                },
                m.Capa != null ? null
                : m.Toca       ? "Pausa"
                               : "Jogar",
                m.Artista == "" ? null : m.Artista, m.Capa, m.Toca ? "Tocando" : "Pausada");
        valorMusica = valorPor;
        volume = Audio.Volume();
        iSom = opcoes.Count;
        Por("Som", VerVolume, "Som", "Esquerda e direita mudam o volume", null,
            Audio.Mudo() ? "Mudo" : Math.Max(0, volume) + "%");
        valorSom = valorPor;
        TrilhoDoSom();
        var ba = Bateria.Agora;
        Por("Controle", VerTestador, "Controle", "Testar botões, analógicos e gatilhos", null,
            !ctl.Ligado     ? "Desligado"
            : ba.Nivel >= 0 ? ba.Texto
            : ctl.Sony      ? "PlayStation"
                            : "Xbox");
        Por("Energia", Energia, "Sair", "Suspender, desligar e o controle");
    }
    // O volume aparece como barra na propria linha.
    Border cheioSom;
    const double TRILHO = 190;
    void TrilhoDoSom()
    {
        valorSom.Width = 74;
        valorSom.TextAlignment = TextAlignment.Right;
        valorSom.Margin = new Thickness(6, 0, 0, 0);
        var g = new Grid { Width = TRILHO, Height = 6, VerticalAlignment = VerticalAlignment.Center };
        g.Children.Add(new Border { CornerRadius = new CornerRadius(3), Background = valorSom.Foreground,
                                    Opacity = 0.2 });
        g.Children.Add(cheioSom =
                           new Border { CornerRadius = new CornerRadius(3), Background = valorSom.Foreground,
                                        HorizontalAlignment = HorizontalAlignment.Left,
                                        Width = TRILHO *Math.Max(0, volume) / 100.0 });
        DockPanel.SetDock(g, Dock.Right);
        var d = (DockPanel)valorSom.Parent;
        d.Children.Insert(d.Children.IndexOf(valorSom) + 1, g);
    }
    TextBlock valorSom, valorMusica;
    bool eraProprio;
    void Listar(List<ProgramaAberto> l)
    {
        Toque.Tocar("abrir");
        Sumir(telaApps, 260);
        iSom = -1;
        abertos = Primeiro(l ?? ProgramaAberto.Todos(), veio).ToList();
        if (central)
            abertos = abertos.GroupBy(x => x.Exe ?? x.Nome, StringComparer.OrdinalIgnoreCase)
                          .Select(x => x.First())
                          .ToList(); /* um por programa; Abertos mostra todas as janelas */
        abertos = abertos.Take(central ? 3 : 7).ToList();
        Painel("abertos", central ? "Menu rápido" : "Abertos",
               !central && abertos.Count == 0 ? "Nenhum programa aberto agora." : null);
        foreach (var a in abertos)
        {
            var x = a;
            var ic = Icone(new Ficha { Icone = x.Exe });
            Por(x.Nome,
                () =>
                {
                    if (x.H != veio || !Retomar())
                        IrPara(x);
                },
                ic == null ? "Janela" : null, x.Titulo == x.Nome ? null : x.Titulo, ic);
        }
        if (central)
            Atalhinhos();
        else if (veio != IntPtr.Zero)
            Por("Página inicial", Fechar, "Janela");
        var p = Lado();
        p.Margin = new Thickness(0, 24, 0, 0);
        if (abertos.Count > 0 || central)
        {
            Dica(p, Tecla.Ok, central ? "Escolher" : "Ir para");
        }
        if (abertos.Count > 0)
        {
            Dica(p, Tecla.Quadrado, "Fechar programa");
        }
        Dica(p, Tecla.Voltar, "Voltar", true);
        AoPe(p);
    }
    // De onde a pessoa veio, quando a lista abriu por cima de um video ou programa. Voltar leva para la, e a
    // lista nunca fica presa se o controle apagar.
    IntPtr veio;
    bool veioLigado, veioInteira;
    DateTime veioCasa;
    static IEnumerable<ProgramaAberto> Primeiro(List<ProgramaAberto> l, IntPtr h)
    {
        return l.OrderBy(a => h != IntPtr.Zero && a.H == h ? 0 : 1);
    }
    void AbertosDoApp()
    {
        var h = solta ? IntPtr.Zero : daFrente;
        veioInteira = cheia;
        eraProprio = proprio;
        SairDoApp();
        if (sobre != null)
            return;
        veio = Janelas.IsWindow(h) ? h : IntPtr.Zero;
        veioLigado = ctl.Ligado;
        veioCasa = DateTime.MaxValue;
        VerCentral();
        deOnde = "";
    }
    bool Retomar()
    {
        var h = veio;
        if (modo != "abertos" || h == IntPtr.Zero)
            return false;
        veio = IntPtr.Zero;
        if (!Janelas.IsWindow(h))
            return false;
        voltaInteira = veioInteira;
        IrPara(abertos.FirstOrDefault(a => a.H == h) ?? new ProgramaAberto { H = h });
        return true;
    }
    // Controle apagou, esta sendo segurado para apagar, ou ninguem mexe: o video volta sozinho.
    public static bool Sobrou(bool tinha, bool tem, double segura, double parado)
    {
        return tinha && !tem || segura >= 2.8 || parado >= 30;
    }
    bool VoltaSozinho()
    {
        if (modo != "abertos" || veio == IntPtr.Zero)
            return false;
        var t = DateTime.Now;
        if (!ctl.BotaoCasa())
            veioCasa = DateTime.MaxValue;
        else if (veioCasa == DateTime.MaxValue)
            veioCasa = t;
        return Sobrou(veioLigado, ctl.Ligado, veioCasa == DateTime.MaxValue ? 0 : (t - veioCasa).TotalSeconds,
                      (t - mexeu).TotalSeconds) &&
               Retomar();
    }
    void IrPara(ProgramaAberto a)
    {
        if (!Janelas.IsWindow(a.H))
        {
            VerAbertos();
            return;
        }
        daCasa = true;
        exeApp = Janelas.Dono(a.H);
        if (Intocavel(a.H))
        {
            Fechar();
            Topmost = false;
            Focar(a.H);
            Esperar(() => Janelas.Aparece(a.H) && !Janelas.IsIconic(a.H), false);
            return;
        }
        noDiscord = exeApp == "Discord";
        outro =
            !noDiscord && !string.Equals(exeApp, IOPath.GetFileNameWithoutExtension(Web.Navegador() ?? "?"),
                                         StringComparison.OrdinalIgnoreCase);
        antesApp = new HashSet<IntPtr> { a.H };
        Fechar();
        Entrar(a.H);
    }
    // Pede para fechar, como no X. Se o programa perguntar algo, ele continua na lista.
    void FecharAberto()
    {
        if (opcao >= abertos.Count)
            return;
        Toque.Tocar("voltar");
        Janelas.Fechar(abertos[opcao].H);
        int q = opcao;
        var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
        t.Tick += (s, e) =>
        {
            t.Stop();
            if (modo != "abertos")
                return;
            Listar(null);
            opcao = Math.Max(0, Math.Min(q, opcoes.Count - 1));
            Marcar();
        };
        t.Start();
    }
    static string NotaPlaca()
    {
        return Placa.Leitura > 0 && Placa.Temp > 0 ? "Placa a " + Placa.Temp + " °C" : "Uso do PC";
    }
    string NotaSom()
    {
        return Audio.Mudo() ? "Sem som" : "Volume " + volume + "%";
    }
    void Notas()
    {
        bool mudou = false;
        Action<string, string> nota = (n, s) =>
        {
            var a = atalhos.FirstOrDefault(x => x.Nome == n);
            if (a != null && a.N != null && a.N.Text != s)
            {
                a.N.Text = s;
                mudou = true;
            }
        };
        int v = Audio.Volume();
        if (v >= 0 != volume >= 0)
        {
            volume = v;
            MontarAtalhos();
            return;
        }
        volume = v;
        if (v >= 0)
            nota("Som", NotaSom());
        nota("Desempenho", NotaPlaca());
        nota("Abertos", NotaAbertos());
        if (mudou && andar == 2)
            Andares();
    }

    // O andar escolhido fica claro; os outros descansam.
    void Andares()
    {
        Action<List<Alvo>, int, bool> pinta = (l, i, sim) =>
        {
            for (int k = 0; k < l.Count; k++)
            {
                var a = l[k];
                bool s = sim && k == i,
                     cheio = s ||
                             a.Forte && (andar == 1 && fichas.Count == 0 ||
                                         l == altos); /* um aceso por vez: na fileira, quem acende e a capa */
                Brush cor = cheio ? new SolidColorBrush(CHAO) : Calor.Creme;
                bool naDoca = l == atalhos;
                a.B.Background = cheio    ? Calor.Aceso
                                 : naDoca ? Brushes.Transparent
                                          : a.Fundo ?? new SolidColorBrush(Color.FromArgb(150, 40, 28, 24));
                a.B.BorderBrush = cheio ? Calor.Aceso : naDoca ? Brushes.Transparent : Branco(0.14);
                Brush icCor = cheio ? cor
                              : naDoca && a.Nome == "Energia"
                                  ? new SolidColorBrush(Color.FromRgb(255, 168, 152))
                              : naDoca && a.Nome == "Downloads" && baixando != null
                                  ? new SolidColorBrush(Color.FromRgb(255, 206, 134))
                                  : cor;
                a.T.Foreground = cor;
                if (a.N != null)
                {
                    a.N.Foreground = cor;
                    a.N.Opacity = 0.65;
                }
                Pintar(a.I, icCor);
                if (a.Aperte != null)
                {
                    Anima(a.Aperte, OpacityProperty, s ? 1 : 0, 160);
                    Anima(a.I, OpacityProperty, s ? 0 : 1, 160);
                }
                if (a.Fala == null)
                {
                    Focar(a.B, s);
                    continue;
                }
                double nw = s || a.Aberto ? Aberta(a) : BOLA, no = s || a.Aberto ? 1 : 0;
                if (Math.Abs(a.AlvoW - nw) > 0.5)
                {
                    a.AlvoW = nw;
                    Anima(a.B, FrameworkElement.WidthProperty, nw, 300);
                }
                if (Math.Abs(a.AlvoOp - no) > 0.01)
                {
                    a.AlvoOp = no;
                    Anima(a.Fala, OpacityProperty, no, s ? 320 : 120);
                }
            }
        };
        pinta(acoes, iAcao, andar == 0);
        pinta(atalhos, iAtalho, andar == 2);
        pinta(altos, 0, andar == 3);
        NotaNova();
        Anima(moldura, OpacityProperty, andar == 1 ? 1 : 0, 160);
        Puxar();
        Dicas();
    }
    bool Mudar(int k)
    {
        if (k == -1 && altos.Count > 0)
            k = 3;
        else if (andar == 3)
            k = k == 4 ? acoes.Count > 0 ? 0 : 1 : -1;
        else if (k == 3)
            return false;
        if (k < 0 || k > 3 || k == 0 && acoes.Count == 0 || k == 2 && atalhos.Count == 0 ||
            k == 1 && fichas.Count == 0)
            return false;
        if (k == 0)
            iAcao = 0;
        andar = k;
        Toque.Tocar("mover");
        Andares();
        return true;
    }
    // Devolve true quando a tecla era dos botoes de cima ou dos atalhos.
    bool NaCasa(Tecla t)
    {
        if (t == Tecla.Triangulo && andar == 1)
        {
            var gs = Grupos();
            if (gs.Count > 1)
            {
                Toque.Tocar("aba");
                int k = (gs.FindIndex(g => string.Equals(g, pg.Grupo, StringComparison.OrdinalIgnoreCase)) + 1) % gs.Count;
                PorGrupo(gs[k]);
                return true;
            }
        }
        if (t == Tecla.Cima || t == Tecla.Baixo)
        {
            Mudar(andar + (t == Tecla.Baixo ? 1 : -1));
            return true;
        }
        if (t == Tecla.Voltar && andar == 1 && estilo == "gaveta" && acoes.Count > 0)
        {
            Toque.Tocar("voltar");
            Mudar(0);
            return true;
        }
        if (andar == 1 && fichas.Count > 0)
            return false;
        if (andar == 1)
            andar = 2;
        var l = andar == 0 ? acoes : andar == 3 ? altos : atalhos;
        int i = andar == 0 ? iAcao : andar == 3 ? 0 : iAtalho;
        if (l.Count == 0)
            return false;
        if (t == Tecla.Voltar && fichas.Count > 0)
        {
            Mudar(1);
            return true;
        }
        if (t == Tecla.Ok)
        {
            if (andar == 0 && i == 0 && (DateTime.Now - escolheu).TotalMilliseconds < 350)
                return true; /* toque duplo na capa */
            Tocar(l[i].B);
            l[i].F();
            return true;
        }
        if (t != Tecla.Esq && t != Tecla.Dir)
            return false;
        int n = Math.Max(0, Math.Min(l.Count - 1, i + (t == Tecla.Dir ? 1 : -1)));
        if (n != i)
        {
            Toque.Tocar("mover");
            if (andar == 0)
                iAcao = n;
            else
                iAtalho = n;
            Andares();
        }
        return true;
    }
    void TrocarTela()
    {
        if (fichas.Count == 0 || Tela.Uma)
            return;
        var g = fichas[sel].G;
        if (Pedido.Mandar(dir, "casa", g.Nome))
        {
            Toque.Tocar("abrir");
            g.Casa = g.Casa == Tela.TV ? Tela.LG : Tela.TV;
            Detalhe();
        }
        else
            SemApp();
    }
    void LerFotos()
    {
        var nomes = fichas.Where(x => x.Id != "")
                        .GroupBy(x => x.Id)
                        .ToDictionary(x => x.Key, x => x.First().G.Titulo);
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                var l = Foto.Todas(Foto.Pasta(), Programa.PastaSteam(), nomes);
                Dispatcher.BeginInvoke((Action)(() =>
                                                {
                                                    fotos = l;
                                                    MontarAcoes();
                                                    Notas();
                                                }));
            });
    }
    // Fechou o que foi aberto pela tela inicial: volta para ela, e nao para a lista de aplicativos.
    void VoltarDosApps()
    {
        if (pagina != null && sobre == null)
        {
            daCasa = false;
            VerJogo(pagina, false);
            return;
        }
        if (daCam && sobre == null)
        {
            daCam = false;
            if (cam != null)
            {
                VerCaminho(cam, camCasa);
                if (!camCasa)
                {
                    Surgir(telaApps, 380);
                    Anima(frente, OpacityProperty, 0, 220);
                }
                return;
            }
        }
        if (daConfig && sobre == null)
        {
            daCasa = false;
            VerConfig(cfgQual, cfgLinha);
            return;
        }
        if (daBib && sobre == null)
        {
            daBib = false;
            VerBiblioteca();
            return;
        }
        if (daCasa && sobre == null)
        {
            daCasa = false;
            SairApps();
        }
        else
            VerApps();
    }

    // ---- Volume
    Rectangle nivel;
    TextBlock nivelTexto;
    double nivelAntes;
    void VerVolume()
    {
        volume = Audio.Volume();
        Toque.Tocar("abrir");
        Painel("volume", "Volume", null);
        nivelTexto = Texto(96, FontWeights.SemiBold);
        nivelTexto.Margin = new Thickness(-4, -26, 0, 14);
        painel.Children.Add(nivelTexto);
        var g = new Grid { Width = LP, Height = 10, Margin = new Thickness(0, 0, 0, 34) };
        g.Children.Add(new Rectangle { Fill = Branco(0.2), RadiusX = 5, RadiusY = 5 });
        nivel = new Rectangle { Fill = Calor.Creme, RadiusX = 5, RadiusY = 5,
                                HorizontalAlignment = HorizontalAlignment.Left };
        nivel.Width = nivelAntes;
        g.Children.Add(nivel);
        painel.Children.Add(g);
        Por(Audio.Mudo() ? "Ligar o som" : "Silenciar",
            () =>
            {
                Audio.Mudo(!Audio.Mudo());
                VerVolume();
            },
            Audio.Mudo() ? "Som" : "Mudo");
        Por(Toque.Ligado ? "Sons do app: ligados" : "Sons do app: desligados",
            () =>
            {
                Toque.Escolher(!Toque.Ligado, Toque.Modo);
                VerVolume();
                opcao = 1;
                Marcar();
            },
            "Som", "O som do jogo não muda");
        Por(Toque.Texto,
            () =>
            {
                Toque.Escolher(Toque.Ligado, Toque.NOITES[(Array.IndexOf(Toque.NOITES, Toque.Modo) + 1) % 3]);
                VerVolume();
                opcao = 2;
                Marcar();
            },
            "Lua", "Sons do app bem baixinhos");
        Por("Volume de cada app",
            () =>
            {
                Fechar();
                VerConfig(0, 1);
                AbrirMesa(true);
            },
            "Ajustes");
        Nivel();
        var p = Lado();
        p.Margin = new Thickness(0, 24, 0, 0);
        var s = Texto("\u2190  \u2192   Ajustar", 20, FontWeights.Normal, Color.FromRgb(238, 224, 206));
        s.VerticalAlignment = VerticalAlignment.Center;
        s.Margin = new Thickness(0, 0, 30, 0);
        p.Children.Add(s);
        Dica(p, Tecla.Ok, "Escolher");
        Dica(p, Tecla.Voltar, "Voltar", true);
        AoPe(p);
    }
    void Nivel()
    {
        nivelAntes = LP * Math.Max(0, volume) / 100;
        Anima(nivel, FrameworkElement.WidthProperty, nivelAntes, 220);
        nivelTexto.Text = Math.Max(0, volume) + "%";
        nivelTexto.Opacity = nivel.Opacity = Audio.Mudo() ? 0.35 : 1;
    }
    void AjustarVolume(int d)
    {
        volume = Math.Max(0, Math.Min(100, volume + d));
        Audio.Volume(volume);
        if (d > 0 && Audio.Mudo())
        {
            Audio.Mudo(false);
            VerVolume();
            return;
        }
        Nivel();
        Toque.Tocar("trocar");
    }

    // ---- Capturas
    List<Foto> vistas = new List<Foto>();
    int foto;
    Ficha soDele;
    readonly List<Border> quadros = new List<Border>();
    readonly Dictionary<string, BitmapSource> minis = new Dictionary<string, BitmapSource>();
    const long LimiteMiniaturas = 12L * 1024 * 1024;
    readonly Queue<string> ordemMini = new Queue<string>();
    long bytesMini;
    void GuardarMini(string chave, BitmapSource b)
    {
        long tamanho = BytesArte(b);
        if (tamanho > LimiteMiniaturas) return;
        lock (minis)
        {
            if (minis.ContainsKey(chave)) return;
            while (ordemMini.Count > 0 && (bytesMini + tamanho > LimiteMiniaturas || minis.Count >= 128))
            {
                var primeira = ordemMini.Dequeue();
                bytesMini -= BytesArte(minis[primeira]);
                minis.Remove(primeira);
            }
            minis.Add(chave, b);
            ordemMini.Enqueue(chave);
            bytesMini += tamanho;
        }
    }
    Image inteira;
    TextBlock legenda;
    const int COL = 8, PAG = 8;
    Image galA, galB;
    TextBlock galConta, galNome, galQuando, galMais;
    static BitmapSource Abre(string f, int larg)
    {
        try
        {
            var b = new BitmapImage();
            b.BeginInit();
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.DecodePixelWidth = larg;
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
    void VerFotos(Ficha f = null)
    {
        if (f != null)
            Deixar();
        else
            volta = null;
        Toque.Tocar("aba");
        soDele = f;
        vistas = f == null ? fotos : fotos.Where(x => DoJogo(x, f)).ToList();
        foto = 0;
        int antes = Onde;
        if (antes == 1 || antes == 2 || antes == 4)
            Largar(antes == 4 ? 60 : -60, 0);
        MontarFotos();
        if (modo != "foto")
            Chegar(3, antes);
        modo = "capturas";
        opcoes.Clear();
        Surgir(telaApps, 380);
        Anima(frente, OpacityProperty, 0, 220);
    }
    void Carregar(Image im, string arq, int larg, Func<bool> vale)
    {
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                BitmapSource b;
                lock (minis) minis.TryGetValue(arq + "|" + larg, out b);
                if (b == null)
                {
                    b = Abre(arq, larg);
                    if (b != null && larg < 900)
                        GuardarMini(arq + "|" + larg, b);
                }
                Dispatcher.BeginInvoke((Action)(() =>
                                                {
                                                    if (!vale())
                                                        return;
                                                    im.Source = b;
                                                    im.BeginAnimation(
                                                        OpacityProperty,
                                                        new System.Windows.Media.Animation.DoubleAnimation(
                                                            0, 1, TimeSpan.FromMilliseconds(220)));
                                                }));
            });
    }
    int montagem;
    void MontarFotos()
    {
        int vez = ++montagem;
        telaApps.Children.Clear();
        blocos.Clear();
        quadros.Clear();
        inteira = null;
        telaApps.Children.Add(FundoLargo());
        PorClima();
        if (vistas.Count == 0)
            Clima(null);
        Abas(telaApps, 3);
        var hr = Texto(27, FontWeights.SemiBold);
        hr.Text = DateTime.Now.ToString("HH:mm");
        hr.Width = 200;
        hr.TextAlignment = TextAlignment.Right;
        Por(hr, 1920 - X0 - 200, 68);
        telaApps.Children.Add(hr);
        horaApps = hr;
        var g = new Grid { Width = 1920 - 2 * X0 };
        var d = Lado();
        d.HorizontalAlignment = HorizontalAlignment.Right;
        if (vistas.Count == 0)
        {
            var p = new StackPanel { Width = 1920 };
            var ic = Desenho("Captura", 84);
            ic.Opacity = 0.5;
            ic.HorizontalAlignment = HorizontalAlignment.Center;
            p.Children.Add(ic);
            var a = Texto("Nenhuma captura ainda", 40, FontWeights.SemiBold, Calor.CREME);
            a.HorizontalAlignment = HorizontalAlignment.Center;
            a.Margin = new Thickness(0, 26, 0, 8);
            p.Children.Add(a);
            var b = Texto("Durante o jogo, abra o menu e escolha Captura.", 24, FontWeights.Normal, CLARO);
            b.HorizontalAlignment = HorizontalAlignment.Center;
            p.Children.Add(b);
            Por(p, 0, 400);
            telaApps.Children.Add(p);
        }
        else
        {
            // Galeria: a escolhida grande, o que ela e ao lado, e a fita embaixo.
            int pag = foto / PAG, pags = (vistas.Count + PAG - 1) / PAG;
            const double GW = 1088, GH = 612, GY = 150;
            var quadro = new Grid { Width = GW, Height = GH, Background = Branco(0.06),
                                    Clip = new RectangleGeometry(new Rect(0, 0, GW, GH), 16, 16) };
            galA = new Image { Stretch = Stretch.UniformToFill, Opacity = 0,
                               HorizontalAlignment = HorizontalAlignment.Center,
                               VerticalAlignment = VerticalAlignment.Center };
            galB = new Image { Stretch = Stretch.UniformToFill, Opacity = 0,
                               HorizontalAlignment = HorizontalAlignment.Center,
                               VerticalAlignment = VerticalAlignment.Center };
            quadro.Children.Add(galA);
            quadro.Children.Add(galB);
            quadro.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                AbrirFoto();
            };
            Por(quadro, X0, GY);
            telaApps.Children.Add(quadro);
            var lado = new StackPanel { Width = 1920 - 2 * X0 - GW - 64 };
            galConta = Texto("", 20, FontWeights.SemiBold, CLARO);
            lado.Children.Add(galConta);
            galNome = Texto("", 50, FontWeights.SemiBold, Calor.CREME);
            galNome.TextWrapping = TextWrapping.Wrap;
            galNome.Margin = new Thickness(0, 10, 0, 14);
            galNome.MaxHeight = 260;
            lado.Children.Add(galNome);
            galQuando = Texto("", 24, FontWeights.Normal, Calor.CREME);
            lado.Children.Add(galQuando);
            galMais = Texto("", 20, FontWeights.Normal, CLARO);
            galMais.Margin = new Thickness(0, 8, 0, 0);
            lado.Children.Add(galMais);
            Por(lado, X0 + GW + 64, GY + 24);
            telaApps.Children.Add(lado);
            double vao = 18, w = (1920 - 2 * X0 - vao * (COL - 1)) / COL, h = Math.Round(w * 9 / 16);
            if (vistas.Count > 1)
                for (int i = pag * PAG; i < Math.Min(vistas.Count, pag * PAG + PAG); i++)
                {
                    int k = i, c = i % PAG;
                    var z = vistas[i];
                    double x = X0 + c * (w + vao), y = 804;
                    var im = new Image { Stretch = Stretch.UniformToFill,
                                         HorizontalAlignment = HorizontalAlignment.Center,
                                         VerticalAlignment = VerticalAlignment.Center, Opacity = 0 };
                    var q = new Grid { Width = w, Height = h, Background = Branco(0.06),
                                       Clip = new RectangleGeometry(new Rect(0, 0, w, h), 9, 9) };
                    q.Children.Add(im);
                    Por(q, x, y);
                    telaApps.Children.Add(q);
                    q.MouseLeftButtonUp += (s, e) =>
                    {
                        e.Handled = true;
                        if (foto == k)
                        {
                            AbrirFoto();
                            return;
                        }
                        foto = k;
                        MarcarFotos();
                    };
                    var an = new Border { Width = w + 12,
                                          Height = h + 12,
                                          CornerRadius = new CornerRadius(14),
                                          BorderThickness = new Thickness(2),
                                          BorderBrush = Calor.Creme,
                                          IsHitTestVisible = false };
                    Por(an, x - 6, y - 6);
                    telaApps.Children.Add(an);
                    quadros.Add(an);
                    Carregar(im, z.Arq, Pontos(z.Arq, 320, (int)w), () => vez == montagem);
                }
            Dica(d, Tecla.Ok, "Ver");
            MarcarFotos();
        }
        Dica(d, Tecla.Voltar, "Jogos", true);
        g.Children.Add(d);
        Por(g, X0, 996);
        telaApps.Children.Add(g);
        Segurar();
    }
    void MarcarFotos()
    {
        for (int i = 0; i < quadros.Count; i++)
            Anima(quadros[i], OpacityProperty, i == foto % PAG ? 1 : 0, 200);
        if (foto < vistas.Count && galA != null)
            MostrarFoto();
    }
    // A grande troca com uma passagem suave; quem anda depressa so ve a ultima.
    void MostrarFoto()
    {
        var z = vistas[foto];
        int k = foto, vez = montagem;
        galConta.Text = (foto + 1) + " de " + vistas.Count;
        galNome.Text = z.Jogo;
        galQuando.Text = Foto.Faz(z.Quando, DateTime.Now) + ", " + z.Quando.ToString("HH:mm");
        int n = vistas.Count(v => v.Jogo == z.Jogo);
        galMais.Text = n > 1 ? n + " capturas deste jogo" : "Única captura deste jogo";
        Clima(z.Arq);
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                Thread.Sleep(Calmo ? 0 : 70);
                if (k != foto)
                    return;
                BitmapSource b;
                b = Abre(z.Arq, Pontos(z.Arq, 1090, 1088));
                if (b == null)
                    return;
                Dispatcher.BeginInvoke((Action)(() =>
                                                {
                                                    if (vez != montagem || k != foto)
                                                        return;
                                                    var x = galA;
                                                    galA = galB;
                                                    galB = x;
                                                    Panel.SetZIndex(galA, 1);
                                                    Panel.SetZIndex(galB, 0);
                                                    galA.BeginAnimation(OpacityProperty, null);
                                                    galA.Opacity = 0;
                                                    galA.Source = b;
                                                    Anima(galA, OpacityProperty, 1, 320);
                                                    Anima(galB, OpacityProperty, 0, 460);
                                                }));
            });
    }
    void AbrirFoto()
    {
        if (foto >= 0 && foto < vistas.Count && vistas[foto].Video)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(vistas[foto].Arq) { UseShellExecute = true });
            }
            catch (Exception)
            {
            }
            return;
        }
        modo = "foto";
        montagem++;
        Largar(0, 0);
        telaApps.Children.Clear();
        telaApps.Children.Add(new Rectangle { Width = 1920, Height = 1080, Fill = Brushes.Black });
        inteira = new Image { Width = 1920, Height = 1080, Stretch = Stretch.Uniform };
        telaApps.Children.Add(inteira);
        telaApps.Children.Add(
            Sombra(new Point(0, 0), new Point(0, 1), new[] { 0.8, 1 }, new byte[] { 0, 225 }));
        var g = new Grid { Width = 1920 - 2 * X0 };
        legenda = Texto(22, FontWeights.SemiBold);
        legenda.VerticalAlignment = VerticalAlignment.Center;
        g.Children.Add(legenda);
        var d = Lado();
        d.HorizontalAlignment = HorizontalAlignment.Right;
        Dica(d, Tecla.Quadrado, "Copiar");
        Dica(d, Tecla.Triangulo, "Pasta");
        Dica(d, Tecla.Voltar, "Capturas", true);
        g.Children.Add(d);
        Por(g, X0, 996);
        telaApps.Children.Add(g);
        PorFoto();
    }
    void PorFoto()
    {
        var z = vistas[foto];
        int k = foto, vez = montagem;
        legenda.Text = z.Jogo + "  ·  " + Foto.Faz(z.Quando, DateTime.Now) + "  ·  " + (foto + 1) + " de " +
                       vistas.Count;
        Carregar(inteira, z.Arq, Pontos(z.Arq, 1920, 1920), () => vez == montagem && foto == k);
    }
    void NasFotos(Tecla t)
    {
        if (modo == "foto")
        {
            if (t == Tecla.Voltar || t == Tecla.Ok)
            {
                Toque.Tocar("voltar");
                modo = "capturas";
                Largar(0, 0);
                MontarFotos();
            }
            else if (t == Tecla.Quadrado && foto >= 0 && foto < vistas.Count)
            {
                try
                {
                    using (var bm = new System.Drawing.Bitmap(vistas[foto].Arq))
                        System.Windows.Forms.Clipboard.SetImage(bm);
                    Toque.Tocar("pronto");
                    if (legenda != null)
                        legenda.Text = Idioma.T("Captura copiada! Cole no Discord com Ctrl+V");
                }
                catch (Exception)
                {
                    Toque.Tocar("erro");
                }
            }
            else if (t == Tecla.Triangulo && foto >= 0 && foto < vistas.Count)
            {
                try
                {
                    System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + vistas[foto].Arq + "\"");
                    Toque.Tocar("escolher");
                }
                catch (Exception)
                {
                    Toque.Tocar("erro");
                }
            }
            else if (t == Tecla.Esq && foto > 0 || t == Tecla.Dir && foto < vistas.Count - 1)
            {
                Toque.Tocar("mover");
                foto += t == Tecla.Dir ? 1 : -1;
                PorFoto();
            }
            return;
        }
        if (t == Tecla.Voltar)
        {
            Toque.Tocar("voltar");
            SairApps();
            return;
        }
        if (t == Tecla.L1 || t == Tecla.R1)
        {
            Aba(t == Tecla.L1 ? 2 : 4);
            return;
        }
        if (vistas.Count == 0)
            return;
        if (t == Tecla.Ok)
        {
            Toque.Tocar("escolher");
            AbrirFoto();
            return;
        }
        int n = foto + (t == Tecla.Esq     ? -1
                        : t == Tecla.Dir   ? 1
                        : t == Tecla.Cima  ? -COL
                        : t == Tecla.Baixo ? COL
                                           : 0);
        if (t == Tecla.Baixo && n >= vistas.Count && foto / COL < (vistas.Count - 1) / COL)
            n = vistas.Count - 1;
        if (n < 0 || n >= vistas.Count || n == foto)
            return;
        Toque.Tocar("mover");
        int vira = n / PAG - foto / PAG;
        foto = n;
        if (vira != 0)
        {
            Largar(0, vira > 0 ? -70 : 70);
            MontarFotos();
            Virar(vira);
        }
        else
            MarcarFotos();
    }
    static IEnumerable<string> TestarCasa(string pasta)
    {
        Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var a = Foto.Ler(@"C:\x\Meu Jogo 2 2026-12-25 18-24-53.png", null);
        yield return ok("capturas: le o jogo e a data do nome",
                        a != null && a.Jogo == "Meu Jogo 2" &&
                            a.Quando == new DateTime(2026, 12, 25, 18, 24, 53) &&
                            Foto.Ler(@"C:\x\ferias.png", null) == null);
        var p = IOPath.Combine(pasta, "fotos_teste");
        var s = IOPath.Combine(p, @"steam\userdata\1\760\remote\10\screenshots");
        Directory.CreateDirectory(s);
        File.WriteAllText(IOPath.Combine(s, "20261201101112_1.jpg"), "");
        File.WriteAllText(IOPath.Combine(p, "Abc 2026-12-02 10-00-00.png"), "");
        File.WriteAllText(IOPath.Combine(p, "outra.png"), "");
        var l = Foto.Todas(p, IOPath.Combine(p, "steam"), new Dictionary<string, string> { { "10", "Dez" } });
        yield return ok("capturas: junta as do app e as da Steam, a mais nova primeiro",
                        l.Count == 2 && l[0].Jogo == "Abc" && l[1].Jogo == "Dez" && l[1].Id == "10");
        var h = new DateTime(2026, 12, 25, 1, 0, 0);
        yield return ok("capturas: data por extenso", Foto.Faz(h.AddHours(-3), h) == "ontem" &&
                                                          Foto.Faz(h, h) == "hoje" &&
                                                          Foto.Faz(h.AddDays(-5), h) == "há 5 dias" &&
                                                          Foto.Faz(h.AddDays(-60), h) == "26/10/2026");
    }
}
