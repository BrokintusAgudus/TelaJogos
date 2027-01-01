﻿using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

class Confirma : Form
{
    int s = 30; // a TV demora para mostrar a imagem
    public Confirma(string tela)
    {
        Text = "TelaJogos";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        TopMost = true;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(440, 150);
        BackColor = Janela.Fundo;
        ForeColor = Color.FromArgb(255, 243, 226);
        Font = new Font("Segoe UI", 11);
        var l = new Label { Bounds = new Rectangle(20, 12, 400, 72) };
        var ok = Janela.Botao("Manter esta tela", new Rectangle(20, 92, 190, 40), Janela.Acento);
        ok.DialogResult = DialogResult.OK;
        var no = Janela.Botao("Voltar", new Rectangle(230, 92, 190, 40), Janela.Cinza);
        no.DialogResult = DialogResult.Cancel;
        Controls.AddRange(new Control[] { l, ok, no });
        AcceptButton = ok;
        CancelButton = no;
        Action m = () => l.Text = "Agora na: " + tela + "\nSe você não confirmar, volto em " + s +
                                  " segundos.\nSe estiver certo, aperte Enter.";
        m();
        var t = new System.Windows.Forms.Timer { Interval = 1000 };
        t.Tick += (a, b) =>
        {
            if (--s <= 0)
            {
                t.Stop();
                DialogResult = DialogResult.Cancel;
            }
            else
                m();
        };
        Shown += (a, b) =>
        {
            t.Start();
            Activate();
        };
        FormClosed += (a, b) => t.Dispose();
    }
}

class NomesTelas : Form
{
    readonly TextBox g, r;
    public string Grande
    {
        get {
            return g.Text;
        }
    }
    public string Rapida
    {
        get {
            return r == null ? g.Text : r.Text;
        }
    }
    public NomesTelas()
    {
        bool uma = Tela.Uma;
        Text = Idioma.T("Nomes das telas");
        BackColor = Janela.Fundo;
        ForeColor = Color.FromArgb(255, 243, 226);
        Font = new Font("Segoe UI", 10.5f);
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowIcon = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(420, uma ? 156 : 236);
        g = Campo(Tela.Grande, 20);
        if (!uma)
            r = Campo(Tela.Rapida, 100);
        int y = ClientSize.Height - 58;
        var ok = Janela.Botao("Salvar", new Rectangle(20, y, 185, 40), Janela.Acento);
        ok.DialogResult = DialogResult.OK;
        var no = Janela.Botao("Cancelar", new Rectangle(215, y, 185, 40), Janela.Cinza);
        no.DialogResult = DialogResult.Cancel;
        Controls.Add(ok);
        Controls.Add(no);
        AcceptButton = ok;
        CancelButton = no;
    }
    TextBox Campo(Tela.Dados d, int y)
    {
        Controls.Add(new Label { Text = d.W + " x " + d.H + ", " + d.Hz + " Hz",
                                 Bounds = new Rectangle(18, y, 380, 22), ForeColor = Janela.Claro,
                                 Font = new Font("Segoe UI", 9.5f) });
        var c = new Cartao { Bounds = new Rectangle(20, y + 24, 380, 38), BackColor = Janela.Linha };
        var t = new TextBox { Text = d.Nome,
                              MaxLength = 20,
                              Bounds = new Rectangle(12, 9, 356, 22),
                              BorderStyle = BorderStyle.None,
                              BackColor = Janela.Linha,
                              ForeColor = Color.FromArgb(255, 243, 226),
                              AccessibleName = "Nome da tela" };
        c.Controls.Add(t);
        Controls.Add(c);
        return t;
    }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Janela.BarraEscura(Handle);
    }
}
partial class Janela : Form
{
    // Preto, branco e cinza. So a arte dos jogos traz cor. Base serve ao modo console, quando a arte nao tem
    // cor.
    public static readonly Color Base = Color.FromArgb(0, 124, 118), Acento = Color.FromArgb(255, 243, 225),
                                 Realce = Color.FromArgb(255, 243, 226);
    public static readonly Color Fundo = Color.FromArgb(21, 13, 11), Lateral = Color.FromArgb(25, 16, 14),
                                 Linha = Color.FromArgb(32, 22, 19), Cinza = Color.FromArgb(46, 32, 28),
                                 Fio = Color.FromArgb(45, 32, 28), Claro = Color.FromArgb(179, 165, 147);
    readonly Motor motor;
    readonly string dir;
    readonly Label aviso, placa, giro, queda;
    readonly Caixa caixa;
    DateTime avisoErro;
    readonly Bot bTV, bLG, bEn;
    readonly Button bPS;
    readonly Nav[] navs;
    readonly Panel[] pags;
    readonly PaginaPC pc;
    readonly PaginaBaixar baixar;
    readonly Panel grade;
    Escuta escuta;
    int tentouFps;
    class Espera
    {
        public Registro R;
        public int Rumo, Meta;
        public string Tela;
    }
    readonly Dictionary<Jogo, Espera> pedido = new Dictionary<Jogo, Espera>();
    readonly Dictionary<string, int> ultimoFps = new Dictionary<string, int>();
    readonly ToolTip dicaTela = new ToolTip();
    string lista0;
    bool convidou, redesenha;
    int aba, mostrar = 30;
    List<Titulo> conta;
    bool lendoConta;
    readonly Aba abaPC, abaBaixar;
    readonly TextBox procurar;
    readonly Dictionary<Titulo, Label> baixando = new Dictionary<Titulo, Label>();
    readonly HashSet<string> pedidos = new HashSet<string>();
    readonly System.Windows.Forms.Timer tp = new System.Windows.Forms.Timer { Interval = 300 };
    readonly Dictionary<Jogo, JogoUnreal> unreal = new Dictionary<Jogo, JogoUnreal>();
    readonly List<Opcao> opcoes = new List<Opcao>();
    bool direto, grafLigado = true;
    readonly string arqGraf;
    readonly Dictionary<Jogo, DateTime> aliviar = new Dictionary<Jogo, DateTime>();
    class Opcao
    {
        public string Id, Texto, Sub;
        public Func<bool> Valor;
        public Action Muda;
        public Chavinha C;
    }
    readonly Auto auto;
    readonly Dictionary<Jogo, Partida> partidas = new Dictionary<Jogo, Partida>();
    HashSet<string> ligadas = new HashSet<string>();
    int leitura;
    volatile bool discoRuim;
    readonly string arqAuto, arqTelas;
    bool ligado = true;
    Jogo daVez;
    readonly Dictionary<Jogo, CartaoJogo> cartoes = new Dictionary<Jogo, CartaoJogo>();
    readonly Dictionary<string, Ficha> fichas = new Dictionary<string, Ficha>();
    Jogo escolhido;
    readonly Palco palco;
    readonly Button bJogar, bRest;
    readonly Bot bCasaLG, bCasaTV;
    readonly Cartao casa;
    readonly NotifyIcon icone = new NotifyIcon();
    readonly ToolStripMenuItem pausa = new ToolStripMenuItem("Pausar") { CheckOnClick = true };
    readonly System.Windows.Forms.Timer tm = new System.Windows.Forms.Timer { Interval = 1000 };
    readonly Dictionary<string, Jogo> outros = new Dictionary<string, Jogo>();
    readonly Dictionary<string, string> telasOutros = new Dictionary<string, string>();
    string chave;
    readonly Folga folga;
    readonly Turbo turbo;
    readonly Controle ctl = new Controle { Espera = 2 };
    Process menuJogo;
    DateTime menuTentou;
    bool menuLigado = true, tresLigado = true, segLigado = true;
    readonly DesligaControle.Segura segura = new DesligaControle.Segura(),
                                    seguraTela = new DesligaControle.Segura(1.5);
    bool atalhoTela = true;
    readonly System.Windows.Forms.Timer tc = new System.Windows.Forms.Timer { Interval = 350 };
    int combo, semJogo;
    Jogo doConsole;
    bool consoleViu;
    Process console;
    DateTime consolePediu;
    readonly string arqTurbo, arqDireto;
    int quente;
    DateTime avisoQuente;
    bool turboLigado = true;
    readonly Som som;
    readonly TrocaFone trocaFone;
    readonly VigiaFone vigiaFone = new VigiaFone();
    readonly string arqSom;
    bool somLigado = true, avisaFone = true, foneXbox, alexaLigada = true;
    int tiqueFone;
    DateTime foneEspera;
    AlexaLocal alexa;
    string atual, cand;
    HashSet<string> procs = new HashSet<string>();
    HashSet<Jogo> abertosAntes;
    bool trocando, sair, avisouPlaca;
    int n;

    public static Button Botao(string t, Rectangle r, Color c)
    {
        return new Bot { Text = t, Bounds = r, BackColor = c, ForeColor = Color.FromArgb(255, 243, 226),
                         Cursor = Cursors.Hand };
    }

    static Bot Icone(string icone, string t, Rectangle r, Color c)
    {
        var b = (Bot)Botao(t, r, c);
        b.Icone = icone;
        return b;
    }
    // Seletor de dois lados: tela rapida e tela grande.
    static Cartao Seletor(Rectangle r, Color c, out Bot lg, out Bot tv)
    {
        var s = new Cartao { Bounds = r, BackColor = c, Visible = !Tela.Uma };
        int w = (r.Width - 8) / 2;
        lg = Icone("rapida", Tela.Rapida.Nome, new Rectangle(3, 3, w, r.Height - 6), c);
        tv = Icone("grande", Tela.Grande.Nome, new Rectangle(r.Width - 3 - w, 3, w, r.Height - 6), c);
        foreach (var b in new[] { lg, tv })
        {
            b.Leve = true;
            b.Font = new Font("Segoe UI Semibold", 9.25f);
            s.Controls.Add(b);
        }
        return s;
    }
    public static Action<string> Marca; // ao abrir: anota quanto cada parte demorou
    static void Parte(string n)
    {
        if (Marca != null)
            Marca(n);
    }
    public Janela(Motor m, string d)
    {
        motor = m;
        dir = d;
        turbo = new Turbo(m.Log, Path.Combine(d, "turbo_aberto.txt"));
        folga = new Folga(Path.Combine(d, "fechados.txt"),
                          () =>
                          {
                              var vendo = OutraTela.Agora();
                              return Espaco.Fechar(Espaco.Marcados(d).Where(x => !vendo.Contains(x)), 8000,
                                                   m.Log);
                          },
                          l => Espaco.Reabrir(l, m.Log),
                          a => ThreadPool.QueueUserWorkItem(
                              _ =>
                              {
                                  try
                                  {
                                      a();
                                  }
                                  catch (Exception x)
                                  {
                                      m.Log("ERRO no espaco para o jogo: " + x.Message);
                                  }
                              }));
        caixa = new Caixa(d, m.Log);
        Text = "TelaJogos";
        BackColor = Fundo;
        ForeColor = Color.FromArgb(255, 243, 226);
        Font = new Font("Segoe UI", 10);
        auto = new Auto(x => Troca.Ir(x, false) != null, x => Troca.Conectadas().Contains(x), m.Log);
        arqAuto = Path.Combine(d, "auto.txt");
        arqTelas = Path.Combine(d, "telas.txt");
        som = new Som(Audio.Ativas, Audio.Padrao, Audio.Usar, Troca.Monitor,
                      m.Log) { Arq = Path.Combine(d, "som_antes.txt") };
        trocaFone =
            new TrocaFone(f => new HashSet<string>(Audio.Pontos(f).Select(x => x.Id)), Audio.PadraoPapel,
                          Audio.UsarPapel, Audio.Escolher, m.Log) { Arq = Path.Combine(d, "fone_antes.txt") };
        arqSom = Path.Combine(d, "som.txt");
        arqTurbo = Path.Combine(d, "turbo.txt");
        arqDireto = Path.Combine(d, "direto.txt");
        arqGraf = Path.Combine(d, "graficos.txt");
        try
        {
            var am = Path.Combine(d, "menu.txt");
            if (File.Exists(am))
                menuLigado = File.ReadAllText(am).Trim() != "nao";
            var ap = Path.Combine(d, "ps3.txt");
            if (File.Exists(ap))
                tresLigado = File.ReadAllText(ap).Trim() != "nao";
            var acc = Path.Combine(d, "aviso_controle.txt");
            if (File.Exists(acc))
                avisaCtl = File.ReadAllText(acc).Trim() != "nao";
            var afo = Path.Combine(d, "aviso_fone.txt");
            if (File.Exists(afo))
                avisaFone = File.ReadAllText(afo).Trim() != "nao";
            var abx = Path.Combine(d, "aviso_baixar.txt");
            if (File.Exists(abx))
                avisaBx = File.ReadAllText(abx).Trim() != "nao";
            var att = Path.Combine(d, "troca_ctl.txt");
            if (File.Exists(att))
                atalhoTela = File.ReadAllText(att).Trim() != "nao";
            var asg = Path.Combine(d, "ps_desliga.txt");
            if (File.Exists(asg))
                segLigado = File.ReadAllText(asg).Trim() != "nao";
            var aal = Path.Combine(d, "alexa.txt");
            if (File.Exists(aal))
                alexaLigada = File.ReadAllText(aal).Trim() != "nao";
            if (File.Exists(arqGraf))
                grafLigado = File.ReadAllText(arqGraf).Trim() != "nao";
            direto = File.Exists(arqDireto) && File.ReadAllText(arqDireto).Trim() == "sim";
            if (File.Exists(arqTurbo))
                turboLigado = File.ReadAllText(arqTurbo).Trim() != "nao";
            if (File.Exists(arqSom))
                somLigado = File.ReadAllText(arqSom).Trim() != "nao";
            if (File.Exists(arqAuto))
                ligado = File.ReadAllText(arqAuto).Trim() != "nao";
            if (File.Exists(arqTelas))
                foreach (var p in File.ReadAllLines(arqTelas)
                             .Select(x => x.Split('\t'))
                             .Where(x => x.Length == 2 && (x[1] == Tela.TV || x[1] == Tela.LG)))
                {
                    var g = m.Jogos.FirstOrDefault(x => x.Nome == p[0]);
                    if (g != null)
                        g.Casa = p[1];
                    else
                        telasOutros[p[0]] = p[1];
                }
        }
        catch (IOException)
        {
        }
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        opcoes.Add(
            new Opcao { Id = "auto", Texto = "Ir para a tela do jogo ao abrir",
                        Sub = "Cada jogo abre na tela que você escolheu para ele, e tudo volta ao fechar.",
                        Valor = () => ligado, Muda = TrocarAuto });
        Troca.So = Quantas.Ler(d) == "uma";
        if (!Tela.Uma)
            opcoes.Add(
                new Opcao { Id = "uma", Texto = "Só uma tela ligada por vez",
                            Sub = "A outra apaga sozinha. Desligado, as duas ficam ligadas lado a lado.",
                            Valor = () => Quantas.Ler(dir) == "uma",
                            Muda = () => PorTelas(Quantas.Ler(dir) == "uma" ? "duas" : "uma") });
        if (!Tela.Uma)
            opcoes.Add(
                new Opcao { Id = "troca_ctl", Texto = "Trocar de tela pelo controle",
                            Sub = "Segure os dois analógicos apertados (L3 + R3) por 1 segundo e meio.",
                            Valor = () => atalhoTela,
                            Muda = () =>
                            {
                                atalhoTela = !atalhoTela;
                                Guardar(Path.Combine(dir, "troca_ctl.txt"), atalhoTela);
                                motor.Log("Trocar de tela pelo controle: " +
                                          (atalhoTela ? "ligado" : "desligado"));
                            } });
        opcoes.Add(new Opcao { Id = "som", Texto = "Som acompanha a tela",
                               Sub = "O som sai na mesma tela do jogo.", Valor = () => somLigado,
                               Muda = () =>
                               {
                                   somLigado = !somLigado;
                                   Guardar(arqSom, somLigado);
                                   motor.Log("Som acompanha a tela: " + (somLigado ? "ligado" : "desligado"));
                               } });
        opcoes.Add(new Opcao {
            Id = "aviso_fone", Texto = "Aviso de headset no controle",
            Sub = "Pergunta se quer passar o som e o microfone para o headset conectado ao controle.",
            Valor = () => avisaFone,
            Muda =
                () =>
            {
                avisaFone = !avisaFone;
                Guardar(Path.Combine(dir, "aviso_fone.txt"), avisaFone);
                motor.Log("Aviso de headset no controle: " + (avisaFone ? "ligado" : "desligado"));
            }
        });
        opcoes.Add(new Opcao { Id = "turbo", Texto = "Turbo durante o jogo e o modo imersão",
                               Sub = "Programas de fundo cedem a vez. Os pesados, como exportar vídeo, " +
                                     "ficam com 1/4 do processador.",
                               Valor = () => turboLigado,
                               Muda = () =>
                               {
                                   turboLigado = !turboLigado;
                                   Guardar(arqTurbo, turboLigado);
                               } });
        opcoes.Add(
            new Opcao { Id = "graficos", Texto = "Procurar os melhores gráficos de cada jogo",
                        Sub = "Depois da partida, sobe ou baixa um ajuste conforme o FPS e a folga da placa.",
                        Valor = () => grafLigado,
                        Muda = () =>
                        {
                            grafLigado = !grafLigado;
                            Guardar(arqGraf, grafLigado);
                        } });
        opcoes.Add(new Opcao {
            Id = "menu", Texto = "Menu por cima do jogo",
            Sub = "No jogo, segure Create + Options (View + Menu no Xbox) ou aperte Ctrl+Shift+F11.",
            Valor = () => menuLigado,
            Muda =
                () =>
            {
                menuLigado = !menuLigado;
                Guardar(Path.Combine(dir, "menu.txt"), menuLigado);
            }
        });
        opcoes.Add(new Opcao {
            Id = "conquistas", Texto = "Aviso de conquista no jogo",
            Sub = "Com som. No modo imersão, em Configurações, dá para pôr por cima do aviso da Steam.",
            Valor = () => Trofeus.Ligado(dir),
            Muda = () => Guardar(Path.Combine(dir, "conquistas.txt"), !Trofeus.Ligado(dir))
        });
        opcoes.Add(new Opcao { Id = "ps_desliga", Texto = "Segurar PS por 3 segundos desliga o controle",
                               Sub = "No controle de Xbox, o botão Xbox. Vale em qualquer tela.",
                               Valor = () => segLigado,
                               Muda = () =>
                               {
                                   segLigado = !segLigado;
                                   Guardar(Path.Combine(dir, "ps_desliga.txt"), segLigado);
                                   motor.Log("Segurar PS desliga o controle: " +
                                             (segLigado ? "ligado" : "desligado"));
                               } });
        opcoes.Add(new Opcao { Id = "aviso_controle", Texto = "Aviso de controle conectado",
                               Sub = "No canto da tela, com som, em qualquer lugar.", Valor = () => avisaCtl,
                               Muda = () =>
                               {
                                   avisaCtl = !avisaCtl;
                                   Guardar(Path.Combine(dir, "aviso_controle.txt"), avisaCtl);
                               } });
        opcoes.Add(new Opcao { Id = "aviso_baixar", Texto = "Aviso de download",
                               Sub = "O progresso no canto da tela. Some durante o jogo.",
                               Valor = () => avisaBx,
                               Muda = () =>
                               {
                                   avisaBx = !avisaBx;
                                   Guardar(Path.Combine(dir, "aviso_baixar.txt"), avisaBx);
                               } });
        opcoes.Add(
            new Opcao { Id = "ps3", Texto = "Botão PS 3 vezes abre o modo imersão",
                        Sub = "No controle de Xbox, o botão Xbox. Vale na área de trabalho, sem jogo aberto.",
                        Valor = () => tresLigado,
                        Muda = () =>
                        {
                            tresLigado = !tresLigado;
                            Guardar(Path.Combine(dir, "ps3.txt"), tresLigado);
                            motor.Log("Botao PS 3 vezes: " + (tresLigado ? "ligado" : "desligado"));
                        } });
        opcoes.Add(new Opcao {
            Texto = "Iniciar o modo imersão com o Windows",
            Sub = "O PC já liga na tela cheia. Vale também quando o controle acorda o PC da suspensão.",
            Valor = () => direto && ComWindows(), Muda = () => PorDireto(!(direto && ComWindows()))
        });
        try
        {
            var ac = Path.Combine(d, "completo.txt");
            if (File.Exists(ac))
                completo = File.ReadAllText(ac).Trim() != "nao";
        }
        catch (IOException)
        {
        }
        opcoes.Add(new Opcao {
            Id = "completo", Texto = "Modo imersão completo",
            Sub =
                "Esconde a área de trabalho. Os programas que abrem com o Windows esperam você sair do modo.",
            Valor = () => completo,
            Muda =
                () =>
            {
                completo = !completo;
                Guardar(Path.Combine(dir, "completo.txt"), completo);
                Espera0();
            }
        });
        opcoes.Add(new Opcao { Id = "windows", Texto = "Abrir junto com o Windows",
                               Sub = "Fica ao lado do relógio, sem atrapalhar.", Valor = ComWindows,
                               Muda = () =>
                               {
                                   if (MudarInicioWindows(false)) Espera0();
                               } });
        opcoes.Add(new Opcao { Id = "alexa", Texto = "Controle pela Alexa (rede local)",
                               Sub = "Grátis e sem nuvem. Diga \"Alexa, descubra dispositivos\" para " +
                                     "controlar Modo Imersão, TV, volume e energia.",
                               Valor = () => alexaLigada,
                               Muda = () =>
                               {
                                   alexaLigada = !alexaLigada;
                                   Guardar(Path.Combine(dir, "alexa.txt"), alexaLigada);
                                   LigarAlexa();
                               } });
        ClientSize = new Size(LARGURA, ALTURA);
        Parte("opcoes");
        var dica = new ToolTip();
        var peq = new Font("Segoe UI", 9);
        var titulo = new Font("Segoe UI Semibold", 18);
        // menu lateral
        var lado = new Panel { Bounds = new Rectangle(0, 0, FAIXA, ALTURA), BackColor = Lateral };
        Controls.Add(lado);
        lado.Controls.Add(new Panel { Bounds = new Rectangle(FAIXA - 1, 0, 1, ALTURA), BackColor = Fio });
        lado.Controls.Add(new Marca { Bounds = new Rectangle(28, 25, 22, 22) });
        lado.Controls.Add(Forma.Texto("TelaJogos", new Rectangle(57, 22, 92, 28),
                                      new Font("Segoe UI Semibold", 13), Color.FromArgb(255, 243, 226)));
        bAlto = Botao(Idioma.Qual == "de"   ? "Update"
                      : Idioma.Qual == "fr" ? "MÀJ"
                                            : "Atualizar",
                      new Rectangle(152, 23, 72, 27), Lateral);
        bAlto.Font = peq;
        bAlto.Click += (s, e) =>
        {
            Pagina(3);
            Aba3(2);
            if (!Atualiza.Ocupada)
                Atualizar();
        };
        lado.Controls.Add(bAlto);
        dica.SetToolTip(bAlto, "Procurar atualização");
        navs = new[] { new Nav("jogos", "Jogos"), new Nav("pc", "Meu PC"), new Nav("baixar", "Baixar"),
                       new Nav("ajustes", "Ajustes") };
        for (int i = 0; i < 4; i++)
        {
            int q = i;
            navs[i].Location = new Point(16, 78 + i * 46);
            navs[i].Click += (s, e) => Pagina(q);
            lado.Controls.Add(navs[i]);
        }
        aviso = Forma.Texto("Tela em uso", new Rectangle(17, 580, 200, 20), peq, Claro);
        aviso.Visible = !Tela.Uma;
        lado.Controls.Add(aviso);
        lado.Controls.Add(Seletor(new Rectangle(16, 604, 204, 38), Linha, out bLG, out bTV));
        foreach (var b in new[] { bLG, bTV })
        {
            b.Icone = null;
            dica.SetToolTip(b, "Usar esta tela agora");
        }
        bLG.Click += (s, e) => Trocar(Tela.LG);
        bTV.Click += (s, e) => Trocar(Tela.TV);
        var bCon = Icone("console", "Modo imersão", new Rectangle(16, 656, 204, 44), Acento);
        bCon.Font = new Font("Segoe UI Semibold", 10.5f);
        bCon.Click += (s, e) => { bCon.Text = Idioma.T("Abrindo..."); bCon.Refresh(); var tt = new System.Windows.Forms.Timer { Interval = 2500 }; tt.Tick += (o, ev) => { tt.Stop(); tt.Dispose(); bCon.Text = Idioma.T("Modo imersão"); }; tt.Start(); AbrirConsole(); };
        lado.Controls.Add(bCon);
        dica.SetToolTip(
            bCon, "Tela cheia para o controle. No controle: segure Create + Options, ou View + Menu no Xbox");
        placa = Forma.Texto("", new Rectangle(17, 710, 208, 18), peq, Claro);
        giro = Forma.Texto("", new Rectangle(17, 729, 208, 18), peq, Claro);
        lado.Controls.Add(placa);
        lado.Controls.Add(giro);
        dica.SetToolTip(placa, "Placa de vídeo: temperatura, uso e memória");
        bEn = Icone("sair", "Desligar / Suspender", new Rectangle(16, 412, 204, 38), Linha);
        bEn.Font = new Font("Segoe UI Semibold", 9.5f);
        lado.Controls.Add(bEn);
        dica.SetToolTip(bEn, "Suspender, desligar, reiniciar ou marcar timer para o PC");
        var mEn = new MenuEscuro();
        mEn.Items.Add("Suspender o PC", null, (s, e) => Forca.Suspender());
        mEn.Items.Add("Desligar o PC", null,
                      (s, e) => Encerrar("desligar", false, "Energia", "Desligar o PC"));
        mEn.Items.Add("Reiniciar o PC", null,
                      (s, e) => Encerrar("reiniciar", false, "Energia", "Reiniciar o PC"));
        mEn.Items.Add(new ToolStripSeparator());
        foreach (var m0 in Cronometro.Tempos)
        {
            var m1 = m0;
            mEn.Items.Add("Timer: desligar em " + Cronometro.Tempo(m1), null,
                          (s, e) => PorTimer("desligar", m1));
        }
        mEn.Items.Add(new ToolStripSeparator());
        var mEnCanc = new ToolStripMenuItem("Cancelar o timer", null, (s, e) => PorTimer("", 0));
        mEn.Items.Add(mEnCanc);
        mEn.Opening += (s, e) =>
        {
            mEnCanc.Enabled = timer.Ligada;
            mEnCanc.Text = timer.Ligada ? "Cancelar o timer" : "Nenhum timer ligado";
        };
        bEn.Click += (s, e) => mEn.Show(bEn, 0, bEn.Height + 4);
        cartaoBaixar = new CartaoBaixar { Bounds = new Rectangle(16, 462, 204, 98), Visible = true };
        lado.Controls.Add(cartaoBaixar);
        cartaoBaixar.Ver(null, 0, "");
        cartaoBaixar.MouseEnter += (s, e) =>
        {
            var ativo = rastreio == null ? null : rastreio.Agora;
            dica.SetToolTip(cartaoBaixar, ativo == null ? "Ver fila e opções de energia" : ativo.Resumo);
        };
        var mb = new MenuEscuro();
        EscolhasFim(mb.Items);
        mb.Items.Add(new ToolStripSeparator());
        mb.Items.Add("Apagar a tela agora", null,
                     (s, e) =>
                         standby.Comecar(Handle, standby.Fim == "desligar" ? "desligar" : "suspender", true));
        mb.Items.Add("Pausar ou retomar na Steam", null, (s, e) => Abrir("steam://nav/downloads"));
        mb.Opening += (s, e) => MarcarFim(mb.Items);
        cartaoBaixar.Click += (s, e) => mb.Show(cartaoBaixar, 0, cartaoBaixar.Height + 4);
        Parte("lado");
        // jogos: o escolhido em destaque, as capas embaixo
        var pj = new Panel { BackColor = Fundo };
        palco = new Palco { Location = new Point(X0, 78) };
        pj.Controls.Add(palco);
        abaPC = new Aba("Seus jogos") { Bounds = new Rectangle(X0, 24, 100, 38) };
        abaPC.Click += (s, e) => IrAba(0);
        abaBaixar = new Aba("Para baixar") { Bounds = new Rectangle(X0 + 122, 24, 180, 38) };
        abaBaixar.Click += (s, e) => IrAba(1);
        pj.Controls.Add(abaPC);
        pj.Controls.Add(abaBaixar);
        var cx = new Cartao { Bounds = new Rectangle(X0 + Palco.LARG - 260, 24, 260, 36), BackColor = Linha };
        cx.Paint += (s, e) => Traco.Desenhar(e.Graphics, "buscar", 11, 10, 16, Claro);
        procurar = new TextBox { Bounds = new Rectangle(37, 9, 212, 20),
                                 BorderStyle = BorderStyle.None,
                                 BackColor = Linha,
                                 ForeColor = Color.FromArgb(255, 243, 226),
                                 Font = new Font("Segoe UI", 10),
                                 AccessibleName = "Procurar jogo" };
        procurar.HandleCreated += (s, e) =>
            SendMessage(procurar.Handle, 0x1501, (IntPtr)1, Idioma.T("Procurar jogo"));
        procurar.TextChanged += (s, e) =>
        {
            tp.Stop();
            tp.Start();
        };
        tp.Tick += (s, e) =>
        {
            tp.Stop();
            mostrar = 30;
            Jogos();
            Mostra();
        };
        cx.Controls.Add(procurar);
        pj.Controls.Add(cx);
        bJogar = Icone("jogar", "Jogar", new Rectangle(30, 234, 124, 42), Acento);
        bJogar.Font = new Font("Segoe UI Semibold", 11);
        bJogar.Click += (s, e) =>
        {
            if (escolhido != null)
                Jogar(escolhido);
        };
        casa =
            Seletor(new Rectangle(166, 234, 284, 42), Color.FromArgb(35, 24, 21), out bCasaLG, out bCasaTV);
        bCasaLG.Click += (s, e) =>
        {
            if (escolhido != null && escolhido.Casa != Tela.LG)
                TrocarCasa(escolhido);
        };
        bCasaTV.Click += (s, e) =>
        {
            if (escolhido != null && escolhido.Casa != Tela.TV)
                TrocarCasa(escolhido);
        };
        var rest = Icone("desfazer", "Desfazer ajustes", new Rectangle(462, 234, 158, 42), Cinza);
        rest.Leve = true;
        bRest = rest;
        bRest.Click += (s, e) =>
        {
            if (escolhido != null)
                Restaurar(escolhido);
        };
        dica.SetToolTip(bRest, "Volta os gráficos deste jogo para como estavam antes do app");
        palco.Controls.AddRange(new Control[] { bJogar, casa, bRest });
        grade = new Panel { AutoScroll = true, BackColor = Fundo };
        pj.Controls.Add(grade);
        CartaoJogo.Pintou = () => adianta.Start();
        adianta.Tick += (s, e) => Adiantar();
        if (!SemPagina)
            Jogos();
        Parte("pagina");
        pc = new PaginaPC(d, m.Log);
        pc.Mudou += () => Mostra();
        baixar = new PaginaBaixar(m.Log, () =>
                                         {
                                             Jogos();
                                             Pagina(0);
                                             Mostra();
                                         });
        Parte("baixar");
        // ajustes: tres abas, cada uma com o que e dela
        var pa = new Panel { BackColor = Fundo };
        pa.Controls.Add(
            new Label { Text = "Ajustes", Bounds = new Rectangle(X0 - 4, 24, 400, 36), Font = titulo });
        var nomes = new[] { "Jogos", "Modo imersão", "Aplicativo", "Telas" };
        int xa = X0;
        abasAj = new Aba[4];
        folhas = new Panel[4];
        foreach (int i in new[] { 0, 3, 1, 2 })
        {
            int q = i;
            var ab = new Aba(Idioma.T(nomes[i])) { Location = new Point(xa, 72) };
            ab.Size = new Size(
                TextRenderer.MeasureText(ab.Text, ab.Font, Size.Empty, TextFormatFlags.NoPadding).Width + 4,
                38);
            xa += ab.Width + 34;
            ab.Click += (s, e) => Aba3(q);
            abasAj[i] = ab;
            pa.Controls.Add(ab);
            folhas[i] = new Panel { Bounds = new Rectangle(0, 126, LARGURA - FAIXA, ALTURA - 126),
                                    BackColor = Fundo, Visible = i == 0 };
            pa.Controls.Add(folhas[i]);
        }
        var onde = new[] { 0, 0, 0, 0 };
        foreach (var o in opcoes)
        {
            var x = o;
            int q = x.Id == "windows" || x.Id == "alexa" ? 2
                    : x.Id == "auto" || x.Id == "uma" || x.Id == "som" || x.Id == "aviso_fone" ||
                            x.Id == "troca_ctl"
                        ? 3
                    : x.Id == null || x.Id == "completo" || x.Id == "ps3" || x.Id == "aviso_controle" ||
                            x.Id == "aviso_baixar" || x.Id == "ps_desliga"
                        ? 1
                        : 0;
            int ya = onde[q];
            if (ya > 0)
                folhas[q].Controls.Add(Forma.Fio(X0, ya, Palco.LARG));
            x.C = new Chavinha { Text = x.Texto, Sub = x.Sub,
                                 Bounds = new Rectangle(X0 - 3, ya + 5, Palco.LARG + 3, 52),
                                 Font = new Font("Segoe UI Semibold", 11),
                                 ForeColor = Color.FromArgb(255, 243, 226) };
            x.C.Click += (s, e) =>
            {
                x.Muda();
                Mostra();
            };
            folhas[q].Controls.Add(x.C);
            onde[q] = ya + 62;
        }
        var letra = new Font("Segoe UI", 9.75f);
        Func<int, int, int, string, Action, Button> bt = (q, i, y, s0, f) =>
        {
            var b = Botao(s0, new Rectangle(X0 + i * 221, y, 209, 40), Cinza);
            b.Font = letra;
            b.Click += (s, e) => f();
            folhas[q].Controls.Add(b);
            return b;
        };
        int y1 = onde[1] + 10;
        bt(1, 0, y1, "Botões do controle",
           () =>
           { using (var f = new JanelaBotoes(dir, motor.Jogos)) f.ShowDialog(this); });
        bPS = bt(1, 1, y1, "", TrocarPS);
        bt(1, 2, y1, "Abrir Game Bar", GameBar);
        int yc = y1 + 48;
        folhas[1].Controls.Add(Forma.Secao("Atalhos", X0 - 3, yc));
        var at = new[] { "Trocar de tela\tCtrl + Shift + F9",
                         "Abrir esta janela\tCtrl + Shift + F10",
                         "Modo imersão ou menu do jogo\tCtrl + Shift + F11",
                         "O mesmo, no controle\tCreate + Options",
                         "Entrar e sair do modo imersão\tCtrl + Shift + F12",
                         "Programas abertos, no modo imersão\tBotão PS ou Xbox",
                         "Abaixar volume do Spotify\tCtrl + Shift + F7",
                         "Aumentar volume do Spotify\tCtrl + Shift + F8",
                         "Captura de tela (qualquer jogo)\tCtrl + Shift + F5",
                         "Gravar últimos 30 segundos\tCtrl + Shift + F6" };
        for (int i = 0; i < at.Length; i++)
        {
            var p = at[i].Split('\t');
            int x = X0 + i % 2 * 450, y = yc + 24 + i / 2 * 33;
            folhas[1].Controls.Add(
                Forma.Texto(p[0], new Rectangle(x - 3, y + 3, 270, 22), Font, Color.FromArgb(233, 219, 201)));
            var k = new Cartao { Bounds = new Rectangle(x + 292, y, 130, 28), BackColor = Cinza };
            var kl = Forma.Texto(p[1], new Rectangle(2, 0, 126, 26), peq, Color.FromArgb(255, 243, 226));
            kl.TextAlign = ContentAlignment.MiddleCenter;
            k.Controls.Add(kl);
            folhas[1].Controls.Add(k);
        }
        var mi0 = new MenuEscuro();
        foreach (var x in Idioma.Todos)
        {
            var y = x;
            mi0.Items.Add(new ToolStripMenuItem(y[1], null,
                                                (s, e) => TrocarIdioma(y)) { Checked = y[0] == Idioma.Qual });
        }
        int y2 = onde[2] + 16;
        bNova = bt(2, 0, y2, Atualiza.Frase(), Atualizar);
        Button bi = null;
        bi = bt(2, 1, y2, Idioma.T("Idioma") + ": " + Idioma.Nome, () => mi0.Show(bi, 0, bi.Height + 4));
        bt(2, 2, y2, "Contar um problema",
           () =>
           { using (var f = new JanelaProblema(dir)) f.ShowDialog(this); });
        bt(2, 3, y2, "Apoiar no Ko-fi", Apoio.Abrir);
        bt(2, 0, y2 + 52, "Como conectar a Alexa",
           () =>
           {
               using (var f = new JanelaAlexa(alexa != null && alexa.Ativo, alexa == null ? 0 : alexa.Porta))
                   f.ShowDialog(this);
           });
        bt(2, 1, y2 + 52, "Abrir logs", () => { var arq = Path.Combine(dir, "registro.txt"); try { Process.Start(new ProcessStartInfo(File.Exists(arq) ? arq : "explorer.exe", File.Exists(arq) ? "" : dir) { UseShellExecute = true }); } catch (Exception) { } });
        bt(2, 2, y2 + 52, "Desinstalar",
           () =>
           {
               var r = System.Windows.Forms.MessageBox.Show(
                   this,
                   "Quer desinstalar o TelaJogos?\n\nIsso remove o atalho da Área de Trabalho, a inicialização com o Windows e o executável do app.\nSeus jogos não são tocados.",
                   "Desinstalar TelaJogos", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                   MessageBoxDefaultButton.Button2);
               if (r != DialogResult.Yes)
                   return;
               var dados = System.Windows.Forms.MessageBox.Show(
                   this, "Também deseja apagar as configurações e logs do TelaJogos?",
                   "Desinstalar TelaJogos", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                   MessageBoxDefaultButton.Button2);
               Desinstalador.Executar(dir, dados == DialogResult.Yes);
           });
        int y3 = onde[3] + 16;
        if (!Tela.Uma)
        {
            folhas[3].Controls.Add(Forma.Secao("Onde abrir", X0 - 3, y3));
            Onde(folhas[3], "Modo imersão", "Ao sair dele, a imagem volta para onde estava.", y3 + 30, false);
            Onde(folhas[3], "Janela do TelaJogos", "Ao fechar a janela, a imagem volta para onde estava.",
                 y3 + 92, true);
            y3 += 172;
        }
        bt(3, 0, y3, "Mudar nomes das telas", Nomes);
        bt(3, 1, y3, "Reconhecer telas de novo", Reconhecer);
        folhas[2].Controls.Add(
            Forma.Texto(string.Format(Idioma.T("Você está na versão {0}."), Atualiza.Nome(Atualiza.VERSAO)),
                        new Rectangle(X0 - 3, y2 + 110, Palco.LARG, 22), Font, Claro));
        queda = Forma.Texto("", new Rectangle(X0 - 3, y2 + 136, Palco.LARG, 20), peq, Claro);
        folhas[2].Controls.Add(queda);
        Aba3(0);
        pags = new[] { pj, pc, baixar, pa };
        foreach (var p in pags)
        {
            p.Bounds = new Rectangle(FAIXA, 0, LARGURA - FAIXA, ALTURA);
            p.Visible = false;
            Controls.Add(p);
        }
        Pagina(0);
        foreach (var x in Historico.Ler(d))
            ultimoFps[x.Nome + "|" + x.Tela] = x.Fps;
        Icon = Desenho();
        FormClosing += (s, e) =>
        {
            if (sair) PonteXbox.Desligar(motor.Log);
            if (!sair &&
                (e.CloseReason == CloseReason.UserClosing || e.CloseReason == CloseReason.TaskManagerClosing))
            {
                e.Cancel = true;
                Hide();
            }
        };
    }

    readonly Aba[] abasAj;
    readonly Panel[] folhas;
    public void Aba3(int i)
    {
        for (int k = 0; k < folhas.Length; k++)
        {
            folhas[k].Visible = k == i;
            abasAj[k].Sel = k == i;
        }
    }
    // Uma linha para escolher em que tela algo abre: a em uso, ou sempre a mesma.
    readonly List<Action> verOnde = new List<Action>();
    void Onde(Panel p, string nome, string sub, int y, bool janela)
    {
        p.Controls.Add(Forma.Texto(nome, new Rectangle(X0 - 3, y, 330, 24), new Font("Segoe UI Semibold", 11),
                                   Color.FromArgb(255, 243, 226)));
        p.Controls.Add(
            Forma.Texto(sub, new Rectangle(X0 - 3, y + 24, 360, 20), new Font("Segoe UI", 9), Claro));
        var o = TelaConsole.Opcoes();
        int w = 156, larg = o.Length * w + 6;
        var s = new Cartao { Bounds = new Rectangle(X0 + Palco.LARG - larg, y, larg, 42),
                             BackColor = Color.FromArgb(35, 24, 21) };
        var bs = new List<Bot>();
        for (int i = 0; i < o.Length; i++)
        {
            var id = o[i];
            var b = Icone(id == ""        ? "console"
                          : id == Tela.TV ? "grande"
                                          : "rapida",
                          TelaConsole.Nome(id), new Rectangle(3 + i * w, 3, w, 36), s.BackColor);
            b.Leve = true;
            b.Font = new Font("Segoe UI Semibold", 9.25f);
            b.Click += (x, e) => PorOnde(id, janela);
            bs.Add(b);
            s.Controls.Add(b);
        }
        p.Controls.Add(s);
        Action ver = () =>
        {
            var v = TelaConsole.Ler(dir, janela);
            if (Tela.De(v) == null)
                v = "";
            for (int i = 0; i < o.Length; i++)
            {
                bs[i].Sel = o[i] == v;
                bs[i].Text = Idioma.T(TelaConsole.Nome(o[i]));
                bs[i].AccessibleName = Idioma.T(nome) + ": " + bs[i].Text;
            }
        };
        verOnde.Add(ver);
        ver();
    }
    void PorOnde(string id, bool janela)
    {
        if (TelaConsole.Gravar(dir, id, janela))
            motor.Log((janela ? "Tela da janela: " : "Tela do modo console: ") + TelaConsole.Nome(id));
        foreach (var v in verOnde)
            v();
    }
    const int FAIXA = 236, LARGURA = 1180, ALTURA = 760, X0 = 36;
    public void Pagina(int i)
    {
        for (int k = 0; k < pags.Length; k++)
        {
            pags[k].Visible = k == i;
            navs[k].Sel = k == i;
        }
        if (i == 2)
            baixar.Atualizar();
        if (i == 1 && !pc.Lido && Visible && Location.X > -4000)
            pc.Ler();
    }
    public void ExemploPC()
    {
        pc.Encher(Verifica.Ver(dir));
    }
    static bool ComWindows()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(RUN))
                return k != null && k.GetValue("TelaJogos") != null;
        }
        catch (System.Security.SecurityException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        catch (IOException) { return false; }
    }
    bool MudarInicioWindows(bool apenasLigar)
    {
        try
        {
            using (var k = Registry.CurrentUser.CreateSubKey(RUN))
            {
                if (k == null) throw new UnauthorizedAccessException();
                if (k.GetValue("TelaJogos") == null)
                    k.SetValue("TelaJogos", "\"" + Application.ExecutablePath + "\" --minimizado");
                else if (!apenasLigar) k.DeleteValue("TelaJogos", false);
            }
            return true;
        }
        catch (Exception e)
        {
            if (!(e is System.Security.SecurityException || e is UnauthorizedAccessException || e is IOException))
                throw;
            motor.Log("Inicialização com o Windows indisponível: " + e.Message);
            Avisar("TelaJogos", "O Windows não permitiu alterar a inicialização.", ToolTipIcon.Warning);
            return false;
        }
    }
    void Nomes()
    {
        using (var f = new NomesTelas())
        {
            if (f.ShowDialog(this) != DialogResult.OK)
                return;
            try
            {
                Telas.Renomear(dir, f.Grande, f.Rapida);
            }
            catch (IOException x)
            {
                motor.Log("ERRO ao mudar nomes: " + x.Message);
                return;
            }
        }
        foreach (var v in verOnde)
            v();
        bLG.Text = bCasaLG.Text = Tela.Rapida.Nome;
        bTV.Text = bCasaTV.Text = Tela.Grande.Nome;
        motor.Log("Nomes das telas: " + Tela.Grande.Nome + " e " + Tela.Rapida.Nome);
        Mostra();
    }
    void Reconhecer()
    {
        Telas.Esquecer(dir);
        Telas.Reconhecer(dir, motor.Log);
        MessageBox.Show(this,
                        "Tela grande: " + Tela.Grande.Nome + "\nTela rápida: " + Tela.Rapida.Nome +
                            "\n\nVou fechar e abrir o app para usar.",
                        "TelaJogos");
        Reabrir();
    }
    void Reabrir()
    {
        sair = true;
        icone.Visible = false;
        Process.Start("cmd.exe",
                      "/c timeout /t 2 /nobreak >nul & start \"\" \"" + Application.ExecutablePath + "\"");
        Application.Exit();
    }
    void TrocarIdioma(string[] x)
    {
        if (x[0] == Idioma.Qual ||
            MessageBox.Show(this, "Trocar de idioma para " + x[1] + "?\n\nVou fechar e abrir o app.",
                            "TelaJogos", MessageBoxButtons.OKCancel) != DialogResult.OK)
            return;
        Idioma.Escolher(x[0]);
        motor.Log("Idioma: " + x[1]);
        Reabrir();
    }
    void ChegouCapa(string t)
    {
        foreach (var g in cartoes.Keys.Where(x => x.Titulo == t).ToList())
        {
            var g0 = g;
            var v = cartoes[g];
            if (v.IsDisposed)
                continue;
            var p = new CartaoJogo(g) { Location = v.Location };
            p.Escolheu += () => Escolher(g0);
            p.Abriu += () =>
            {
                Escolher(g0);
                if (g0.Abrir != null)
                    Jogar(g0);
            };
            cartoes[g] = p;
            grade.Controls.Add(p);
            grade.Controls.Remove(v);
            v.Dispose();
            Ficha ficha;
            if (fichas.TryGetValue(g.Nome, out ficha))
            {
                ficha.Capa = ficha.Capa ?? Artista.Arquivo(t, "capa");
                ficha.Fundo = ficha.Fundo ?? Artista.Arquivo(t, "fundo");
                ficha.Logo = ficha.Logo ?? Artista.Arquivo(t, "logo");
            }
            if (escolhido == g)
            {
                redesenha = true;
                Escolher(g);
            }
        }
    }
    // Escondido ao lado do relogio, a pagina de jogos espera a janela ser aberta (Mostrar monta).
    public static bool SemPagina;
    readonly System.Windows.Forms.Timer adianta = new System.Windows.Forms.Timer { Interval = 30 };
    // Prepara as duas fileiras de baixo, uma capa por vez, para a rolagem nao engasgar.
    void Adiantar()
    {
        if (!Visible)
        {
            adianta.Stop();
            return;
        }
        int fim = grade.Height + 2 * (CartaoJogo.ALT + 14);
        var c = grade.Controls.OfType<CartaoJogo>().FirstOrDefault(x => !x.TemArte && x.Top < fim &&
                                                                        x.Bottom > 0);
        if (c == null)
            adianta.Stop();
        else
            c.Fazer();
    }
    // As capas, das jogadas ha pouco para as antigas. Clicar escolhe, dois cliques abrem.
    void Jogos()
    {
        bool meus = aba == 0;
        grade.SuspendLayout();
        grade.AutoScrollPosition = Point.Empty;
        foreach (Control c in grade.Controls.Cast<Control>().ToArray())
            c.Dispose();
        grade.Controls.Clear();
        cartoes.Clear();
        baixando.Clear();
        var ins = Programa.Instalados();
        lista0 = string.Join("|", ins.Select(x => x.Nome).ToArray());
        var busca = procurar.Text.Trim();
        Func<string, bool> bate = t =>
            busca == "" || System.Globalization.CultureInfo.InvariantCulture.CompareInfo.IndexOf(
                               t, busca,
                               System.Globalization.CompareOptions.IgnoreCase |
                                   System.Globalization.CompareOptions.IgnoreNonSpace) >= 0;
        redesenha = true;
        if (!meus)
            palco.Vazio();
        Topo(meus);
        if (!meus)
        {
            ParaBaixar(bate);
            grade.ResumeLayout();
            return;
        }
        var ordem = new List<string>();
        try
        {
            fichas.Clear();
            foreach (var f in Ficha.Todas(motor, dir).Where(x => x.App == null))
            {
                fichas[f.G.Nome] = f;
                if (f.Jogado > 0)
                    ordem.Add(f.G.Nome);
            }
            var gosto = Gosto.Ler(dir);
            ordem.InsertRange(0, gosto.Where(x => x.Value == "fav")
                                     .Select(x => x.Key)
                                     .OrderBy(x =>
                                              {
                                                  int k = ordem.IndexOf(x);
                                                  return k < 0 ? 9999 : k;
                                              })
                                     .ToList());
        }
        catch (Exception x)
        {
            motor.Log("AVISO: sem dados das partidas: " + x.Message);
        }
        var todos = motor.Jogos.Where(x => File.Exists(x.Arquivo))
                        .Concat(ins.Select(x => Outro(x.Nome)))
                        .OrderBy(x =>
                                 {
                                     int k = ordem.IndexOf(x.Nome);
                                     return k < 0 ? 9999 : k;
                                 })
                        .ToList();
        int i = 0;
        foreach (var x in todos.Where(x => bate(x.Titulo)))
        {
            var g = x;
            var p = new CartaoJogo(g) { Location = Lugar(i++) };
            p.Escolheu += () => Escolher(g);
            p.Abriu += () =>
            {
                Escolher(g);
                if (g.Abrir != null)
                    Jogar(g);
            };
            cartoes[g] = p;
            grade.Controls.Add(p);
        }
        Artista.Faltando(dir, todos.Select(x => fichas.ContainsKey(x.Nome) ? fichas[x.Nome] :
            new Ficha { G = x, Capa = Ficha.CapaDe(x), Fundo = Ficha.FundoDe(Ficha.Numero(x)) }),
                         t => NaJanela(() => ChegouCapa(t)));
        if (i == 0)
            Aviso(
                busca != ""
                    ? "Nenhum jogo com esse nome."
                    : "Nenhum jogo encontrado. Baixe um em Para baixar ou adicione o seu na página Baixar.");
        grade.ResumeLayout();
        if (todos.Count == 0)
        {
            escolhido = null;
            palco.Vazio();
            Topo(false);
            return;
        }
        Escolher(escolhido != null && todos.Contains(escolhido) ? escolhido : todos[0]);
    }
    void Topo(bool destaque)
    {
        int y = destaque ? 78 + Palco.ALT + 14 : 78;
        grade.Bounds = new Rectangle(X0 - CartaoJogo.M, y, 908, ALTURA - y);
    }
    static Point Lugar(int i, bool baixa = false)
    {
        return new Point(i % 5 * 178, i / 5 * ((baixa ? CartaoJogo.ALTB : CartaoJogo.ALT) + 14));
    }
    // Leva o jogo para o topo: arte, situacao e os botoes dele.
    void Escolher(Jogo g)
    {
        bool mudou = escolhido != g || redesenha;
        escolhido = g;
        redesenha = false;
        foreach (var c in cartoes)
            c.Value.Marcado = c.Key == g;
        if (!mudou)
            return;
        Ficha f;
        fichas.TryGetValue(g.Nome, out f);
        palco.Mostrar(f, g);
        bool abre = g.Abrir != null;
        bJogar.Text = abre ? "Jogar" : "Abra pela loja";
        bJogar.Enabled = abre;
        bJogar.BackColor = abre ? Acento : Cinza;
        bJogar.Width = abre ? 124 : 160;
        casa.Left = bJogar.Right + 12;
        casa.Visible = !Tela.Uma;
        bRest.Left = Tela.Uma ? casa.Left : casa.Right + 12;
        bRest.Visible = g.Arquivo != "";
        Mostra();
    }
    void IrAba(int i)
    {
        aba = i;
        mostrar = 30;
        abaPC.Sel = i == 0;
        abaBaixar.Sel = i == 1;
        if (i == 1)
            LerConta(false);
        Jogos();
        Mostra();
    }
    public static string TestarPreguica(Func<string, bool, string> ok)
    {
        var r = System.Diagnostics.Stopwatch.StartNew();
        var l = Enumerable.Range(0, 300)
                    .Select(i => new CartaoJogo(new Jogo("j" + i, "") { Titulo = "Jogo " + i }))
                    .ToList();
        long ms = r.ElapsedMilliseconds;
        bool nenhuma = l.All(x => !x.TemArte);
        using (var b = new Bitmap(CartaoJogo.LARG, CartaoJogo.ALT)) l[3].DrawToBitmap(
            b, new Rectangle(0, 0, b.Width, b.Height));
        var s = ok("janela: 300 jogos nao leem 300 capas de uma vez (" + ms + " ms)",
                   nenhuma && l.Count(x => x.TemArte) == 1 && l[3].TemArte);
        foreach (var x in l)
            x.Dispose();
        return s;
    }
    public bool ExemploSemArte()
    {
        IrAba(0);
        var c =
            cartoes.FirstOrDefault(x => !fichas.ContainsKey(x.Key.Nome) || fichas[x.Key.Nome].Fundo == null);
        if (c.Value == null)
            return true;
        c.Value.Clicar();
        return escolhido == c.Key && cartoes.Count(x => x.Value.Focused || x.Key == escolhido) >= 1;
    }
    public void ExemploCor(int i)
    {
        IrAba(0);
        if (i < cartoes.Count)
            cartoes.ElementAt(i).Value.Clicar();
    }
    public void ExemploBaixar()
    {
        conta = Contas.ParaBaixar();
        IrAba(1);
    }
    void Aviso(string t)
    {
        grade.Controls.Add(new Label { Text = t, Bounds = new Rectangle(3, 14, 850, 60), ForeColor = Claro,
                                       Font = new Font("Segoe UI", 10.5f) });
    }
    void LerConta(bool denovo)
    {
        if (lendoConta || conta != null && !denovo)
            return;
        lendoConta = true;
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                List<Titulo> l;
                try
                {
                    l = Contas.ParaBaixar();
                }
                catch (Exception x)
                {
                    motor.Log("ERRO ao ler a conta: " + x.Message);
                    l = new List<Titulo>();
                }
                try
                {
                    BeginInvoke((Action)(() =>
                                         {
                                             conta = l;
                                             lendoConta = false;
                                             if (aba == 1)
                                             {
                                                 Jogos();
                                                 Mostra();
                                             }
                                         }));
                }
                catch (InvalidOperationException)
                {
                }
            });
    }
    // Jogos que a pessoa tem na loja e nao estao no PC. A loja abre a janela dela e faz o download.
    void ParaBaixar(Func<string, bool> bate)
    {
        if (conta == null)
        {
            Aviso("Lendo os jogos da sua conta...");
            return;
        }
        abaBaixar.Text = "Para baixar (" + conta.Count + ")";
        if (conta.Count == 0)
        {
            Aviso("Não encontrei jogos para baixar. Entre na sua conta na Steam ou na Epic, abra a " +
                  "biblioteca e volte aqui.");
            return;
        }
        var l = conta.Where(x => bate(x.Nome)).OrderBy(x => pedidos.Contains(x.Id) ? 0 : 1).ToList();
        if (l.Count == 0)
        {
            Aviso("Nenhum jogo com esse nome.");
            return;
        }
        int i = 0;
        foreach (var t in l.Take(mostrar))
        {
            var x = t;
            var g = new Jogo("", "") { Titulo = x.Nome,
                                       Abrir = x.Loja == "Steam" ? "steam://rungameid/" + x.Id : null };
            var p = new CartaoJogo(g, true) { Location = Lugar(i++, true) };
            baixando[x] = p.Estado;
            var b = Botao("Baixar",
                          new Rectangle(CartaoJogo.M, CartaoJogo.M + CartaoJogo.CAPA + 52, CartaoJogo.LC, 32),
                          Cinza);
            b.Font = new Font("Segoe UI Semibold", 9.25f);
            b.Click += (o, e) =>
            {
                Abrir(x.Instalar);
                pedidos.Add(x.Id);
                motor.Log("Pedido de download na " + x.Loja + ": " + x.Nome);
                Mostra();
            };
            p.Controls.Add(b);
            grade.Controls.Add(p);
        }
        if (l.Count > mostrar)
        {
            var m = Botao("Mostrar mais (" + (l.Count - mostrar) + ")",
                          new Rectangle(CartaoJogo.M, Lugar(i + 4, true).Y, Palco.LARG, 42), Cinza);
            m.Click += (o, e) =>
            {
                int y = -grade.AutoScrollPosition.Y;
                mostrar += 30;
                Jogos();
                Mostra();
                grade.AutoScrollPosition = new Point(0, y);
            };
            grade.Controls.Add(m);
        }
    }
    void Andamento()
    {
        bool pronto = false;
        foreach (var k in baixando)
        {
            int a = k.Key.Loja == "Steam" ? Contas.Andamento(k.Key.Id) : -1;
            if (a >= 100)
                pronto = true;
            var vivo = rastreio == null ? null : rastreio.Agora;
            if (vivo != null && vivo.Id == k.Key.Id)
                a = Math.Max(0, vivo.Feito);
            Txt(k.Value, a >= 0                       ? "Baixando: " + a + "%"
                         : pedidos.Contains(k.Key.Id) ? "Confirme na " + k.Key.Loja
                         : k.Key.Min > 0 ? k.Key.Loja + "  ·  " + Ficha.Tempo(k.Key.Min) + " jogados"
                                         : k.Key.Loja);
            k.Value.ForeColor = a >= 0 ? Color.FromArgb(255, 243, 226) : Claro;
        }
        if (pronto)
            LerConta(true);
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern int RegisterApplicationRestart(
        string a, int f); // se um dia cair, o Windows abre de novo e o turbo e desfeito
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    static extern int SetWindowTheme(IntPtr h, string a, string b);
    public static void RolagemEscura(Control c)
    {
        SetWindowTheme(c.Handle, "DarkMode_Explorer", null);
    }
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);
    public static void BarraEscura(IntPtr h)
    {
        int um = 1;
        DwmSetWindowAttribute(h, 20, ref um, 4);
    }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        BarraEscura(Handle);
        RolagemEscura(grade);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, string l);
    // O app nao ve a escala da tela; em 4K o Windows esticaria o desenho de 16 pontos. Aqui ele recebe o
    // tamanho real.
    [DllImport("gdi32.dll")]
    static extern int GetDeviceCaps(IntPtr dc, int i);
    [DllImport("user32.dll")]
    static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")]
    static extern int ReleaseDC(IntPtr h, IntPtr dc);
    int ladoIcone;
    void IconeNitido()
    {
        int l = SystemInformation.SmallIconSize.Width;
        var dc = GetDC(IntPtr.Zero);
        try
        {
            int v = GetDeviceCaps(dc, 10), r = GetDeviceCaps(dc, 117);
            if (v > 0 && r > v)
                l = l * r / v;
        }
        finally
        {
            ReleaseDC(IntPtr.Zero, dc);
        }
        l = Math.Max(16, Math.Min(64, l));
        if (l == ladoIcone)
            return;
        ladoIcone = l;
        var velho = icone.Icon;
        icone.Icon = new Icon(Icon, l, l);
        if (velho != null)
            velho.Dispose();
    }
    // O Windows guarda a figura antiga do programa na barra e na area de trabalho. Uma vez por versao, pede
    // para ele olhar de novo.
    [DllImport("shell32.dll")]
    static extern void SHChangeNotify(int e, uint f, IntPtr a, IntPtr b);
    void FiguraNova()
    {
        var a = Path.Combine(dir, "icone.txt");
        var v = Atualiza.VERSAO + "." + Atualiza.PASSO;
        try
        {
            if (File.Exists(a) && File.ReadAllText(a) == v)
                return;
            File.WriteAllText(a, v);
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    static Icon Desenho()
    {
        using (var s = typeof(Janela).Assembly.GetManifestResourceStream("icone.ico")) return new Icon(s);
    }

    // Botao PS: a Game Bar obedece a este valor do Windows; a Steam tem a opcao dela.
    const string GB = @"Software\Microsoft\GameBar", NEXUS = "UseNexusForGameBarEnabled";
    public static bool PSnaGameBar()
    {
        if (Mapa.Teste != null) return false;
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(GB)) return k == null ||
                !0.Equals(k.GetValue(NEXUS, 1));
        }
        catch (Exception) { return false; }
    }
    public static bool PreferirGameBar(bool ligar)
    {
        if (Mapa.Teste != null || ligar && !BarraXbox.Disponivel()) return false;
        try
        {
            using (var k = Registry.CurrentUser.CreateSubKey(GB))
                k.SetValue(NEXUS, ligar ? 1 : 0, RegistryValueKind.DWord);
            return PSnaGameBar() == ligar;
        }
        catch (Exception) { return false; }
    }
    void TrocarPS()
    {
        bool paraGB = !PSnaGameBar();
        if (MessageBox.Show(this,
                            paraGB
                                ? "Fazer o botão PS abrir a Game Bar?\n\nPara a Steam não abrir junto, vou " +
                                  "abrir as configurações dela: em Controle, desligue a opção do botão " +
                                  "guia que traz a Steam para a frente."
                                : "Fazer o botão PS abrir só a Steam?\n\nA Game Bar continua abrindo com " +
                                  "Win + G. Se você desligou a opção do botão guia na Steam, ligue de novo.",
                            "TelaJogos", MessageBoxButtons.OKCancel) != DialogResult.OK)
            return;
        if (!PreferirGameBar(paraGB))
        {
            AvisoRecado.Mostrar("TelaJogos", "Não foi possível alterar o atalho da Game Bar.");
            return;
        }
        motor.Log("Botao PS: " + (paraGB ? "Game Bar" : "Steam"));
        if (paraGB)
            Abrir("steam://open/settings/controller");
        Mostra();
    }
    void Abrir(string u)
    {
        try
        {
            Process.Start(new ProcessStartInfo(u) { UseShellExecute = true });
        }
        catch (Exception x)
        {
            motor.Log("ERRO ao abrir " + u + ": " + x.Message);
        }
    }
    void GameBar()
    {
        if (!BarraXbox.Disponivel())
        {
            AvisoRecado.Mostrar("TelaJogos", BarraXbox.Falta);
            return;
        }
        Hide();
        Abrir("ms-gamebar:");
    }

    // Atalho global: mostra ou esconde a janela por cima do jogo (jogos em janela sem borda).
    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr h, int id);
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x312 && m.WParam.ToInt32() == 2)
            Alternar();
        else if (m.Msg == 0x312 && (m.WParam.ToInt32() == 5 || m.WParam.ToInt32() == 6))
        {
            int v = Audio.AjustarApp("Spotify", m.WParam.ToInt32() == 6 ? 10 : -10);
            if (v >= 0)
                AvisoRecado.Mostrar("Spotify", Idioma.T("Volume") + " " + v + "%", NoOutroCanto());
        }
        else if (m.Msg == 0x312 && m.WParam.ToInt32() == 7)
            TirarCapturaGlobal();
        else if (m.Msg == 0x312 && m.WParam.ToInt32() == 8)
        {
            AvisoRecado.Mostrar("TelaJogos", BarraXbox.Gravar() ? Idioma.T("Salvando os últimos 30 segundos...") :
                                BarraXbox.Falta, NoOutroCanto());
        }
        else if (m.Msg == 0x312 && m.WParam.ToInt32() == 3)
        {
            if (abertosAntes != null && abertosAntes.Count > 0)
                Inicio.Chamar(false);
            else
                AbrirConsole();
        }
        else if (m.Msg == 0x312 && m.WParam.ToInt32() == 4)
        {
            if (NoConsole())
            {
                try
                {
                    if (!console.CloseMainWindow())
                        motor.Log("AVISO: o modo console nao fechou pelo atalho");
                }
                catch (InvalidOperationException)
                {
                }
            }
            else if (sessao)
                IrAoWindows();
            else
                AbrirConsole();
        }
        else if (m.Msg == 0x312)
        {
            if (Visible)
                Hide();
            else
            {
                Mostrar();
                TopMost = true;
            }
        }
        base.WndProc(ref m);
    }

    const string RUN = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public void Ligar(EventWaitHandle mostrar, bool comWindows)
    {
        VigiarFrente();
        BotaoPS.Chamar = () =>
        {
            try
            {
                BeginInvoke((Action)TeclaWindows);
            }
            catch (InvalidOperationException)
            {
            }
        };
        var h = Handle; // cria a janela sem mostrar
        if (!RegisterHotKey(h, 1, 0x4000 | 2 | 4, 0x79))
            motor.Log("AVISO: atalho Ctrl+Shift+F10 ja usado por outro programa");
        if (!RegisterHotKey(h, 2, 0x4000 | 2 | 4, 0x78))
            motor.Log("AVISO: atalho Ctrl+Shift+F9 ja usado por outro programa");
        Application.ApplicationExit += (s, e) =>
        {
            UnregisterHotKey(h, 1);
            UnregisterHotKey(h, 2);
            UnregisterHotKey(h, 3);
            UnregisterHotKey(h, 4);
            UnregisterHotKey(h, 5);
            UnregisterHotKey(h, 6);
            UnregisterHotKey(h, 7);
            UnregisterHotKey(h, 8);
            mapeador.Parar();
            cortina.Passo(false);
        };
        RegisterHotKey(h, 5, 0x4000 | 2 | 4, 0x76);
        RegisterHotKey(h, 6, 0x4000 | 2 | 4, 0x77);
        RegisterHotKey(h, 7, 0x4000 | 2 | 4, 0x74);
        RegisterHotKey(h, 8, 0x4000 | 2 | 4, 0x75);
        if (!RegisterHotKey(h, 4, 0x4000 | 2 | 4, 0x7B))
            motor.Log("AVISO: atalho Ctrl+Shift+F12 ja usado por outro programa");
        Cortina.Socorro(dir);
        cortina = new Cortina(dir, motor.Log);
        mapeador = new Mapeador(motor.Log);
        if (!RegisterHotKey(h, 3, 0x4000 | 2 | 4, 0x7A))
            motor.Log("AVISO: atalho Ctrl+Shift+F11 ja usado por outro programa");
        var ped = Pedido.Iniciar();
        ThreadPool.RegisterWaitForSingleObject(ped,
                                               (o, t) =>
                                               {
                                                   try
                                                   {
                                                       BeginInvoke((Action)Atender);
                                                   }
                                                   catch (InvalidOperationException)
                                                   {
                                                   }
                                               },
                                               null, -1, false);
        standby = new Standby(motor.Log, Terminou);
        rastreio =
            new Rastreio(Programa.PastaSteam(), Path.Combine(dir, "baixando_inicio.txt"), Standby.NomeDe);
        var tb = new System.Windows.Forms.Timer { Interval = 1000 };
        timer = Cronometro.Ler(dir, DateTime.Now);
        if (!timer.Ligada)
            timer.Parar(dir);
        tb.Tick += (s, e) =>
        {
            try
            {
                Timer();
                Downloads();
                DevolverTela();
                VerNova();
            }
            catch (Exception x)
            {
                tb.Stop();
                motor.Log("ERRO nos downloads: " + x.Message);
            }
        };
        tb.Start();
        tc.Tick += (s, e) =>
        {
            Sessao();
            VoltaRapida();
            Segurou();
            Presencas();
            Headset();
            TresToques.Ouvir = PodeTres();
            if (standby.Ativo)
            {
                bool apagada = standby.Apagada;
                standby.Passo(apagada && ctl.EmUso(), jogando, rastreio.Agora);
                if (apagada)
                    return;
            }
            if (abertosAntes == null || abertosAntes.Count > 0 || NoConsole())
            {
                combo = 0;
                return;
            }
            combo = ctl.Combo() ? combo + 1 : 0;
            if (combo == 3)
                AbrirConsole();
        };
        tc.Start();
        TresToques.Iniciar(
            () =>
            {
                try
                {
                    BeginInvoke((Action)(() =>
                                         {
                                             if (!PodeTres())
                                                 return;
                                             motor.Log("Botao PS 3 vezes: modo console");
                                             AbrirConsole(true);
                                         }));
                }
                catch (InvalidOperationException)
                {
                }
            },
            motor.Log);
        Microsoft.Win32.SystemEvents.PowerModeChanged += (s, e) =>
        {
            if (e.Mode == Microsoft.Win32.PowerModes.Resume)
                acordou = DateTime.Now;
        };
        VisibleChanged += (s, e) =>
        {
            if (!Visible)
            {
                TopMost = false;
                enxugar = DateTime.Now.AddSeconds(20);
            }
        }; // fechou a janela: a memoria dela volta para o PC
        var menu = new MenuEscuro();
        menu.Items.Add("Abrir TelaJogos", null, (s, e) => Mostrar());
        menu.Items.Add("Modo imersão", null, (s, e) => AbrirConsole());
        if (!Tela.Uma)
            foreach (bool jan in new[] { false, true })
            {
                bool jn = jan;
                var mo = new ToolStripMenuItem(jn ? "Tela da janela do app" : "Tela do modo imersão");
                foreach (var q0 in TelaConsole.Opcoes())
                {
                    var tq = q0;
                    var mi0 = new ToolStripMenuItem(TelaConsole.Nome(tq));
                    mi0.Click += (s, e) => PorOnde(tq, jn);
                    menu.Opening += (s, e) => mi0.Checked = TelaConsole.Ler(dir, jn) == tq;
                    mo.DropDownItems.Add(mi0);
                }
                menu.Items.Add(mo);
            }
        var mf = new ToolStripMenuItem("Quando os downloads terminarem");
        EscolhasFim(mf.DropDownItems);
        menu.Opening += (s, e) => MarcarFim(mf.DropDownItems);
        menu.Items.Add(mf);
        var mt = new ToolStripMenuItem("Timer para desligar");
        foreach (var m0 in Cronometro.Tempos)
        {
            var m = m0;
            mt.DropDownItems.Add("Em " + Cronometro.Tempo(m), null, (s, e) => PorTimer("desligar", m));
        }
        mt.DropDownItems.Add(new ToolStripSeparator());
        var mq = new ToolStripMenuItem("", null, (s, e) => PorTimer("", 0));
        mt.DropDownItems.Add(mq);
        menu.Opening += (s, e) =>
        {
            mq.Enabled = timer.Ligada;
            mq.Text = timer.Ligada ? "Cancelar o timer" : "Nenhum timer ligado";
        };
        menu.Items.Add(mt);
        menu.Items.Add("Abrir Game Bar", null, (s, e) => GameBar());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(pausa);
        foreach (var o in opcoes)
        {
            var x = o;
            var mi = new ToolStripMenuItem(x.Texto);
            mi.Click += (s, e) =>
            {
                x.Muda();
                Mostra();
            };
            menu.Opening += (s, e) => mi.Checked = x.Valor();
            menu.Items.Add(mi);
        }
        if (!ensaioLocal) Espera0();
        var entrou = Entrada.Hora();
        bool chegou = !ensaioLocal && comWindows && Entrada.Agora(entrou, DateTime.Now) && Arranque.Primeira(dir, entrou);
        if (chegou && Arranque.Ligado(dir))
        {
            esperando = Arranque.Comandos(dir);
            emFila = Arranque.Comandos(dir, "", "depois");
            esperandoNomes = Arranque.Nomes(dir);
            emFilaNomes = Arranque.Nomes(dir, "", "depois");
            esperaDesde = DateTime.Now;
        }
        if (!ensaioLocal) LigarAlexa();
        if (direto && chegou)
        {
            var td = new System.Windows.Forms.Timer { Interval = 300 };
            td.Tick += (s, e) =>
            {
                td.Dispose();
                AbrirConsole();
                subindo = false;
                if (NoConsole())
                    Primeiro.Ate(console.Id);
                else
                    Primeiro.Sair();
            };
            td.Start();
            subindo = true;
            motor.Log("PC ligou: abrindo o modo console");
            cortina.Passo(completo);
        }
        else if (!ensaioLocal)
            Primeiro.Sair(); // so quando o PC acabou de ligar
        menu.Items.Add("Ver registro", null,
                       (s, e) =>
                           Process.Start("notepad.exe", "\"" + Path.Combine(dir, "registro.txt") + "\""));
        menu.Items.Add("Procurar atualização", null,
                       (s, e) =>
                       {
                           Mostrar();
                           Pagina(3);
                           Aba3(2);
                           if (!Atualiza.Ocupada)
                               Atualizar();
                       });
        menu.Items.Add("Sair", null,
                       (s, e) =>
                       {
                           sair = true;
                           icone.Visible = false;
                           Application.Exit();
                       });
        IconeNitido();
        FiguraNova();
        icone.Text = "TelaJogos";
        icone.ContextMenuStrip = menu;
        icone.Visible = true;
        icone.MouseClick += (s, e) =>
        {
            if (e.Button == MouseButtons.Left)
                Mostrar();
        };
        pausa.CheckedChanged += (s, e) => Mostra();
        ThreadPool.RegisterWaitForSingleObject(mostrar,
                                               (o, t) =>
                                               {
                                                   try
                                                   {
                                                       BeginInvoke((Action)Mostrar);
                                                   }
                                                   catch (InvalidOperationException)
                                                   {
                                                   }
                                               },
                                               null, -1, false);
        tm.Tick += (s, e) =>
        {
            try
            {
                Passo();
                Compasso();
            }
            catch (Exception x)
            {
                motor.Log("ERRO: " + x.Message);
            }
        };
        tm.Start();
        motor.Log("App iniciado (versao " + Atualiza.VERSAO + ")");
        try
        {
            RegisterApplicationRestart("--minimizado", 4 | 8);
        }
        catch (EntryPointNotFoundException)
        {
        }
        turbo.Retomar();
        folga.Retomar(Caixa.Boot(), DateTime.Now);
        var q = caixa.Conferir(Caixa.Boot());
        if (q != null)
            Avisar("O PC desligou sem encerrar", q, ToolTipIcon.Warning);
        Anotar();
        VerDiscos(true);
        SystemEvents.SessionEnding += (s, e) =>
        {
            tm.Stop();
            caixa.Fim();
        };
        Application.ApplicationExit += (s, e) =>
        {
            tm.Stop();
            if (alexa != null)
            {
                alexa.Dispose();
                alexa = null;
            }
            if (escuta != null)
            {
                escuta.Dispose();
                escuta = null;
            }
            turbo.Parar();
            caixa.Fim();
        };
    }
    // Na TV o Windows usa letras maiores e a janela pode nao caber: ai aparece a barra de rolagem.
    void Caber()
    {
        int cheia = ALTURA, borda = Height - ClientSize.Height,
            max = Screen.FromControl(this).WorkingArea.Height - borda;
        bool corta = cheia > max;
        AutoScroll = corta;
        ClientSize = new Size(corta ? LARGURA + SystemInformation.VerticalScrollBarWidth : LARGURA,
                              corta ? max : cheia);
        if (corta)
            Top = Screen.FromControl(this).WorkingArea.Top;
    }
    // Uma por vez ou as duas juntas. Vale na hora, menos no meio de um jogo.
    bool conferirTelas = true;
    string ligadas0;
    void PorTelas(string v)
    {
        if (v != "uma" && v != "duas" || !Quantas.Gravar(dir, v))
            return;
        Troca.So = v == "uma";
        conferirTelas = true;
        motor.Log("Telas: a pessoa escolheu " + (v == "uma" ? "uma por vez" : "as duas juntas"));
        Mostra();
    }
    void ConferirTelas(string t)
    {
        var l = string.Join(",", ligadas.OrderBy(x => x).ToArray());
        if (l != ligadas0)
        {
            ligadas0 = l;
            conferirTelas = true;
        } // ligou ou desligou uma tela: o Windows pode ter juntado as duas
        if (!conferirTelas || pausa.Checked || daVez != null && Aberto(daVez))
            return;
        conferirTelas = false;
        if (Quantas.Aplicar(Quantas.Ler(dir), t, motor.Log))
            cand = null;
    }
    void Perguntar()
    {
        if (!Quantas.Falta(dir))
            return;
        using (var f = new PerguntaTelas()) if (f.ShowDialog(this) == DialogResult.OK) PorTelas(f.Escolha);
    }
    void Guardar(string arq, bool sim)
    {
        try
        {
            File.WriteAllText(arq, sim ? "sim" : "nao");
        }
        catch (Exception x)
        {
            motor.Log("ERRO: " + x.Message);
        }
    }
    public void Mostrar()
    {
        if (lista0 != string.Join("|", Programa.Instalados().Select(x => x.Nome).ToArray()))
            Jogos();
        if (!convidou && !File.Exists(Path.Combine(dir, "verificado.txt")))
        {
            convidou = true;
            Atualiza.Viu(dir);
            bool sim;
            using (var b = new BoasVindas()) sim = b.ShowDialog() == DialogResult.OK;
            Aparecer();
            if (sim)
                Pagina(1);
            Perguntar();
            return;
        } // antes de tudo, conhecer o PC
        if (conta != null)
            LerConta(true);
        Aparecer();
        if (!convidou)
        {
            convidou = true;
            Perguntar();
        }
        MostrarNovas();
    }
    // A janela abre na tela escolhida. Com as duas ligadas ela so vai para la; com uma por vez, a imagem vai
    // junto e volta ao fechar.
    void LevarJanela()
    {
        if (Visible || trocando || pausa.Checked || jogando || NoConsole() || doConsole != null ||
            abertosAntes != null && abertosAntes.Count > 0)
            return;
        var id = TelaConsole.Ler(dir, true);
        if (id == "" || Tela.De(id) == null)
            return;
        var s = Tela.Saida(id);
        if (s == null || Troca.So)
        {
            var de = Tela.Atual();
            var d = TelaConsole.Destino(id, de, Troca.Conectadas());
            if (d != null)
            {
                bool ok = Troca.Ir(d, false) != null;
                motor.Log("Janela na tela escolhida: " + Tela.NomeDe(d) + (ok ? "" : " FALHOU"));
                if (!ok)
                    return;
                OutraTela.Mudou();
                if (telaAntes == null)
                    telaAntes = de;
                telaLevou = d;
                cand = null;
                auto.Esquecer();
                Thread.Sleep(700);
                Application.DoEvents();
            }
            s = Tela.Saida(id);
        }
        var t = Screen.AllScreens.FirstOrDefault(x => x.DeviceName == s);
        if (t == null)
            return;
        var a = t.WorkingArea;
        Location =
            new Point(a.X + Math.Max(0, (a.Width - Width) / 2), a.Y + Math.Max(0, (a.Height - Height) / 2));
    }
    bool levando; // no meio da mudanca a janela ainda nao aparece: sem isto a imagem voltava sozinha
    void Aparecer()
    {
        levando = true;
        try
        {
            LevarJanela();
            Show();
        }
        finally
        {
            levando = false;
        }
        WindowState = FormWindowState.Normal;
        Caber();
        Activate();
        Placa.Atualizar();
        Mostra();
    }
    void Avisar(string t, string x, ToolTipIcon i)
    {
        icone.ShowBalloonTip(5000, Idioma.T(t), Idioma.T(x), i);
    }
    bool Aberto(Jogo g)
    {
        return Programa.Aberto(g, procs);
    }

    // Tela para a qual o jogo deve estar pronto: a escolhida para ele, se ela estiver conectada.
    // Quando a pessoa usa dois monitores juntos (area estendida), respeita a tela ativa principal para nao
    // baixar a resolucao do jogo para um monitor secundario menor sem pedir.
    string Alvo(Jogo g)
    {
        if (!ligado || !ligadas.Contains(g.Casa))
            return atual;
        if (Quantas.Ler(dir) == "duas" && atual != null && g.Casa != atual)
        {
            var da = Tela.De(atual);
            var dc = Tela.De(g.Casa);
            if (da != null && dc != null && dc.W * dc.H < da.W * da.H && dc.Hz <= da.Hz)
                return atual;
        }
        return g.Casa;
    }
    string CasaOutro(string pasta)
    {
        string c;
        return telasOutros.TryGetValue(pasta, out c) ? c : atual ?? Tela.Atual() ?? Tela.TV;
    }
    readonly Lancador iniciador = new Lancador(Programa.PastaSteam());
    static string NumeroDe(Jogo g)
    {
        return System.Text.RegularExpressions.Regex.Match(g.Abrir ?? "", @"rungameid/(\d+)$").Groups[1].Value;
    }
    Jogo DoNumero(string id)
    {
        var g = motor.Jogos.FirstOrDefault(x => NumeroDe(x) == id);
        if (g != null)
            return g;
        var i = Programa.Instalados().FirstOrDefault(x => (x.Abrir ?? "").EndsWith("rungameid/" + id));
        return i == null ? null : Outro(i.Nome);
    }
    Jogo Outro(string pasta)
    {
        Jogo g;
        if (!outros.TryGetValue(pasta, out g))
            outros[pasta] = g = new Jogo(pasta, "") { Titulo = pasta, Casa = CasaOutro(pasta) };
        else if (!telasOutros.ContainsKey(pasta) && g != doConsole && g != daJanela)
            g.Casa = CasaOutro(pasta);
        if (g.Abrir == null)
        {
            var i = Programa.Instalados().FirstOrDefault(x => x.Nome == pasta);
            if (i != null)
            {
                g.Titulo = i.Titulo;
                g.Abrir = i.Abrir;
                g.Args = i.Args;
            }
        }
        return g;
    }
    void TrocarCasa(Jogo g)
    {
        g.Casa = g.Casa == Tela.TV ? Tela.LG : Tela.TV;
        if (!motor.Jogos.Contains(g))
            telasOutros[g.Nome] = g.Casa;
        try
        {
            File.WriteAllLines(arqTelas, motor.Jogos.Select(x => x.Nome + "\t" + x.Casa)
                                             .Concat(telasOutros.Select(x => x.Key + "\t" + x.Value))
                                             .ToArray());
        }
        catch (Exception x)
        {
            motor.Log("ERRO: " + x.Message);
        }
        motor.Log(g.Nome + " agora abre em: " + Tela.NomeDe(g.Casa));
        Mostra();
    }
    void TrocarAuto()
    {
        ligado = !ligado;
        try
        {
            File.WriteAllText(arqAuto, ligado ? "sim" : "nao");
        }
        catch (Exception x)
        {
            motor.Log("ERRO: " + x.Message);
        }
        motor.Log("Troca automatica de tela: " + (ligado ? "ligada" : "desligada"));
        Mostra();
    }
    // Ctrl+Shift+F9: vai para a outra tela na hora, sem perguntar (serve para sair de uma tela preta).
    void Alternar()
    {
        if (trocando || Tela.Uma)
            return;
        var d = Tela.Atual() == Tela.TV ? Tela.LG : Tela.TV;
        auto.Esquecer();
        telaAntes = null; // a pessoa escolheu: nada de devolver depois
        bool ok = Troca.Conectadas().Contains(d) && Troca.Ir(d, false) != null;
        motor.Log("Atalho: " + Tela.NomeDe(d) + (ok ? "" : " FALHOU"));
        cand = null;
        if (ok)
            OutraTela.Mudou();
        var tr = new System.Windows.Forms.Timer { Interval = ok ? 1500 : 50 };
        tr.Tick += (s, e) =>
        {
            tr.Dispose();
            if (Visible)
            {
                Caber();
                CenterToScreen();
            }
            RecadoTela.Mostrar(string.Format(
                Idioma.T(ok ? "Imagem em: {0}" : "{0}: tela desligada ou sem cabo"), Tela.NomeDe(d)));
        };
        tr.Start();
    }
    void VerDiscos(bool avisar)
    {
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                try
                {
                    var c = Saude.Corrompidos();
                    discoRuim = c.Count > 0;
                    var bons = Saude.Consertados(Path.Combine(dir, "discos.txt"), c);
                    if (bons.Count > 0)
                    {
                        motor.Log("DISCO CONSERTADO: " + string.Join(", ", bons.ToArray()));
                        BeginInvoke((Action)(() => Avisar("O disco " + string.Join(", ", bons.ToArray()) +
                                                              " foi consertado",
                                                          "O Windows verificou e não encontrou mais erros.",
                                                          ToolTipIcon.Info)));
                    }
                    if (c.Count == 0 || !avisar)
                        return;
                    motor.Log("DISCO COM ERROS: " + string.Join(", ", c.ToArray()));
                    BeginInvoke(
                        (Action)(() => Avisar(
                                     "O disco " + string.Join(", ", c.ToArray()) + " tem erros",
                                     "Copie o que for importante e reinicie o PC para o Windows consertar.",
                                     ToolTipIcon.Warning)));
                }
                catch (Exception e)
                {
                    motor.Log("AVISO: nao consegui ver os discos: " + e.Message);
                }
            });
    }
    // Fim da partida: espera o jogo terminar de gravar e guarda uma copia do progresso, em vez baixa.
    void CopiarSaves(Jogo g, DateTime de, bool so)
    {
        if (!Saves.Ligado(dir))
            return;
        var t = new Thread(() =>
                           {
                               Thread.Sleep(20000);
                               if (Programa.Aberto(g, Programa.Processos()))
                                   return;
                               try
                               {
                                   var ps = Saves.Pastas(g);
                                   if (so && !Saves.NoServidor(g.Titulo) &&
                                       Saves.Aprender(g.Titulo, Saves.PastaDo(g), ps, de).Count > 0)
                                   {
                                       motor.Log("Jogos salvos de " + g.Titulo + ": aprendi onde ficam");
                                       ps = Saves.Pastas(g);
                                   }
                                   var x = Saves.Copiar(g.Titulo, ps);
                                   if (x != "nada" && x != "igual")
                                       motor.Log("Jogos salvos de " + g.Titulo + ": " +
                                                 (x == "copiou"   ? "copia guardada"
                                                  : x == "grande" ? "passam do limite, nao copiei"
                                                                  : "disco quase cheio, nao copiei"));
                               }
                               catch (Exception e)
                               {
                                   motor.Log("AVISO: jogos salvos de " + g.Titulo + ": " + e.Message);
                               }
                           }) { IsBackground = true, Priority = ThreadPriority.Lowest };
        t.Start();
    }
    void Partidas(HashSet<Jogo> ab)
    {
        foreach (var g in ab)
            if (!partidas.ContainsKey(g))
                partidas[g] = new Partida(g.Titulo, DateTime.Now);
        Medir(ab);
        if (ab.Count > 0 && atual != null)
        {
            var tn = Tela.De(atual);
            if (tn != null)
                foreach (var g in ab)
                {
                    if (Alice.Eh(g)) continue;
                    var s = NivelConsole.Passo(dir, g.Nome, tn.Hz);
                    if (s != null)
                        motor.Log("Quadros criados em " + g.Nome + ": " + s);
                }
        }
        LigarAmd(ab);
        if (n % 15 == 0)
            foreach (var g in ab)
                if (!Alice.Eh(g) && g.Arquivo == "" && !unreal.ContainsKey(g))
                {
                    var u = Unreal.Aberto(Vigia.NomesDosOutros());
                    if (u != null)
                        unreal[g] = u;
                }
        if (leitura != Placa.Leitura)
        {
            leitura = Placa.Leitura;
            foreach (var p in partidas.Values)
                p.Ler(Placa.Temp, Placa.Uso, Placa.Mem, Placa.MemTotal, Placa.Larg);
            quente = ab.Count > 0 && (Placa.Termico || Placa.Temp >= 87) ? quente + 1 : 0;
            if (quente == 3 && (DateTime.Now - avisoQuente).TotalMinutes > 30)
            {
                avisoQuente = DateTime.Now;
                motor.Log("AVISO placa quente: " + Placa.Texto);
                Avisar("A placa de vídeo está quente",
                       Placa.Temp + (" °C. Ela diminui a velocidade para se proteger e o FPS cai. Confira " +
                                     "as ventoinhas e a poeira."),
                       ToolTipIcon.Warning);
            }
        }
        if (Placa.MemTotal > 0 && Placa.Mem >= Placa.MemTotal * 0.85)
            foreach (var p in partidas.Values.Where(x => x.Vilao == null).ToArray())
                AcharVilao(p);
        foreach (var g in partidas.Keys.Where(k => !ab.Contains(k)).ToArray())
        {
            var onde = naTela.ContainsKey(g) ? naTela[g] : atual;
            var td = onde == null ? null : Tela.De(onde);
            int meta = td == null ? 0 : Otimo.Meta(dir, g.Nome, onde, td.Hz), rumo = partidas[g].Rumo(meta);
            var md = partidas[g].Medido(DateTime.Now, g.Nome, onde ?? "");
            naTela.Remove(g);
            if (md != null)
            {
                motor.Log("FPS de " + g.Nome + ": " + md.Fps + ", piores " + md.Piores + ", travadas/min " +
                          md.Travadas.ToString("0.0") + " | quadros: jogo " + partidas[g].Q.Jogo.Quadros +
                          ", Windows " + partidas[g].Q.Sistema.Quadros);
                try
                {
                    if (!NivelConsole.Ligado(dir, g.Nome))
                        Historico.Guardar(dir, md);
                    ultimoFps[md.Nome + "|" + md.Tela] = md.Fps;
                }
                catch (IOException x)
                {
                    motor.Log("ERRO ao guardar o FPS: " + x.Message);
                }
            }
            if (rumo > 0 && motor.CriaQuadros(g))
                rumo = 0; // parte do FPS e quadro gerado: nao sobe
            if (grafLigado && !NivelConsole.Ligado(dir, g.Nome) &&
                (rumo != 0 || md != null && partidas[g].Longa) &&
                (g.Degraus.Count > 0 || unreal.ContainsKey(g)))
            {
                pedido[g] = new Espera { R = md, Rumo = rumo, Meta = meta, Tela = onde };
                aliviar[g] = DateTime.Now.AddSeconds(20);
            } // espera o jogo terminar de gravar
            var r = partidas[g].Fim(DateTime.Now, meta);
            var de = partidas[g].Desde;
            if (Alice.Eh(g)) alice.Depois(motor.Log);
            else DepoisDoNivel(g, de, td == null ? 60 : td.Hz);
            partidas.Remove(g);
            CopiarSaves(g, de, ab.Count == 0 && partidas.Count == 0);
            if (r == null)
                continue;
            try
            {
                File.AppendAllText(Path.Combine(dir, "partidas.txt"),
                                   DateTime.Now.ToString("dd/MM HH:mm") + "  " + r + "\r\n",
                                   System.Text.Encoding.UTF8);
            }
            catch (IOException)
            {
            }
            Avisar("Resumo da partida",
                   r.Contains("Atenção: ")
                       ? Idioma.T(r) + "\n" + Idioma.T("Veja o que fazer em Otimizar, no Raio-x do jogo.")
                       : r,
                   ToolTipIcon.Info);
        }
    }

    // Otimizacao maxima em todos os jogos: trabalha em segundo plano, so sem jogo aberto.
    volatile bool livreTodos;
    int fazendoTodos;
    bool todosAntes;
    DateTime voltaTodos = DateTime.MinValue;
    void PassoTodos(bool livre)
    {
        livreTodos = livre;
        if (n % 10 != 0)
            return;
        bool lig = Todos.Ligado(dir);
        if (lig && !todosAntes)
            voltaTodos = DateTime.MinValue;
        todosAntes = lig;
        if (!lig || !livre || DateTime.Now < voltaTodos || Interlocked.Exchange(ref fazendoTodos, 1) == 1)
            return;
        voltaTodos = DateTime.Now.AddMinutes(30);
        var th = new Thread(() =>
                            {
                                try
                                {
                                    var js = motor.Jogos
                                                 .Concat(Programa.Instalados().Select(
                                                     j => new Jogo(j.Nome, "") { Titulo = j.Titulo ?? j.Nome,
                                                                                 Abrir = j.Abrir }))
                                                 .GroupBy(x => x.Nome)
                                                 .Select(x => x.First())
                                                 .ToList();
                                    Todos.Passar(dir, js, () => livreTodos, NivelConsole.Olhar, motor.Log);
                                }
                                catch (Exception x)
                                {
                                    motor.Log("ERRO nivel console em todos: " + x.Message);
                                }
                                finally
                                {
                                    fazendoTodos = 0;
                                }
                            }) { IsBackground = true, Priority = ThreadPriority.Lowest };
        th.Start();
    }
    // O gerador da AMD vale para o PC inteiro: so fica ligado com o jogo certo aberto e nenhum outro junto.
    int amdQuer = -1, amdVez;
    void LigarAmd(HashSet<Jogo> ab)
    {
        int q = ab.Count > 0 && ab.All(g => !Alice.Eh(g) && NivelConsole.TipoDe(dir, g.Nome) == "video") ? 1 : 0;
        if (q == amdQuer ||
            Maquina.Atual.Placa.IndexOf("Radeon", StringComparison.OrdinalIgnoreCase) < 0 &&
                !System.Text.RegularExpressions.Regex.IsMatch(Maquina.Atual.Placa, @"\bRX *\d") ||
            Interlocked.Exchange(ref amdVez, 1) == 1)
            return;
        amdQuer = q;
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                try
                {
                    if (!(q == 1 ? NaPlaca.Amd.Comecou(dir) : NaPlaca.Amd.Acabou(dir)))
                        motor.Log("AVISO: a placa AMD nao aceitou " + (q == 1 ? "ligar" : "desligar") +
                                  " os quadros criados");
                    else if (q == 1)
                        motor.Log("Quadros criados pela placa AMD: ligados");
                }
                catch (Exception x)
                {
                    motor.Log("ERRO na placa AMD: " + x.Message);
                }
                finally
                {
                    amdVez = 0;
                }
            });
    }
    void DepoisDoNivel(Jogo g, DateTime de, int hz)
    {
        if (!NivelConsole.Ligado(dir, g.Nome))
            return;
        double reais = NivelConsole.Meio(g.Nome);
        var ate = DateTime.Now;
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                Thread.Sleep(20000);
                try
                {
                    if (Programa.Aberto(g, Programa.Processos()))
                        return;
                    var a = Todos.Fim(dir, g, de, ate, reais, hz);
                    if (a == null)
                        return;
                    motor.Log("Otimizacao maxima em " + g.Nome + ": " + Todos.Estado(dir, g.Nome));
                    BeginInvoke((Action)(() => Avisar(a[0], a[1], ToolTipIcon.Info)));
                }
                catch (Exception x)
                {
                    motor.Log("ERRO ao desfazer o nivel console: " + x.Message);
                }
            });
    }

    // Escuta os quadros so com jogo aberto, e so conta os do jogo que esta na frente.
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
    readonly Dictionary<Jogo, string> naTela = new Dictionary<Jogo, string>();
    void Medir(HashSet<Jogo> ab)
    {
        try
        {
            if (ab.Count == 0)
            {
                if (escuta != null)
                {
                    escuta.Dispose();
                    escuta = null;
                }
                tentouFps = 0;
                return;
            }
            if (escuta == null)
            {
                if (tentouFps == 1 || Permissao.Estado(dir) == "" || !Permissao.Vale)
                    return;
                tentouFps = 1;
                var e = new Escuta();
                int c = e.Ligar();
                if (c != 0)
                {
                    motor.Log("AVISO: nao consegui medir o FPS, codigo " + c);
                    return;
                }
                escuta = e;
            }
            uint pid;
            GetWindowThreadProcessId(GetForegroundWindow(), out pid);
            string exe;
            Jogo g = null;
            if (Vigia.Foto().TryGetValue(pid, out exe))
            {
                var so = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { exe };
                g = ab.FirstOrDefault(x => x.Arquivo != "" && Programa.Aberto(x, so)) ??
                    (Vigia.NomesDosOutros().Contains(exe) ? ab.FirstOrDefault(x => x.Arquivo == "") : null);
            }
            if (g == null)
            {
                escuta.Seguir(0, null);
                FpsAgora.Passo(null);
                return;
            }
            if (atual != null)
                naTela[g] = atual;
            escuta.Seguir(pid, partidas[g].Q);
            FpsAgora.Passo(partidas[g].Q);
        }
        catch (Exception x)
        {
            motor.Log("ERRO ao medir o FPS: " + x.Message);
            tentouFps = 1;
            if (escuta != null)
            {
                escuta.Dispose();
                escuta = null;
            }
        }
    }

    // A memoria da placa quase encheu: anota, uma vez por partida, quem mais ocupava alem do jogo.
    void AcharVilao(Partida p)
    {
        p.Vilao = "";
        var meus = Vigia.NomesDosOutros();
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                try
                {
                    p.Vilao =
                        Espaco.Vilao(
                            Espaco.Ver(),
                            x => meus.Contains(x) ||
                                 motor.Jogos.Any(
                                     j => Programa.Aberto(
                                         j, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { x })),
                            300) ??
                        "";
                }
                catch (Exception e)
                {
                    motor.Log("AVISO: nao vi quem ocupa a placa: " + e.Message);
                }
            });
    }

    // Ao abrir um jogo: algum outro programa esta ocupando muito o processador?
    void VerPesado(Jogo g)
    {
        var meus = Vigia.NomesDosOutros();
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                try
                {
                    var p = Vigia.MaisPesado(
                        5000, x => meus.Contains(x) ||
                                   motor.Jogos.Any(
                                       j => Programa.Aberto(
                                           j, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { x })));
                    if (p.Value < 25)
                        return;
                    motor.Log(p.Key + " usando " + p.Value + "% do processador com " + g.Titulo + " aberto");
                    BeginInvoke(
                        (Action)(() => Avisar(
                                     "Tem programa pesado aberto",
                                     p.Key + " está usando " + p.Value + "% do processador. " +
                                         (turboLigado && Turbo.Canto(Environment.ProcessorCount) != 0
                                              ? "Se der, o turbo deixa ele num canto para " + g.Titulo +
                                                    " rodar liso. Ele volta ao normal depois."
                                              : "O FPS de " + g.Titulo + " pode cair até ele terminar."),
                                     ToolTipIcon.Warning)));
                }
                catch (Exception e)
                {
                    motor.Log("AVISO: nao medi o processador: " + e.Message);
                }
            });
    }

    void Anotar()
    {
        var ab = (abertosAntes ?? new HashSet<Jogo>()).Select(g => g.Titulo).ToArray();
        caixa.Bater(ab.Length == 0 ? "nenhum jogo da lista aberto"
                                   : string.Join(", ", ab) + " aberto. " + Placa.Texto);
    }
    void Erros(int disco, int video)
    { // vem de outra linha de execucao
        VerDiscos(false);
        motor.Log("ERROS DO WINDOWS: disco " + disco + ", video " + video);
        try
        {
            BeginInvoke((
                Action)(() =>
                        {
                            if ((DateTime.Now - avisoErro).TotalMinutes < 60)
                                return;
                            avisoErro = DateTime.Now;
                            Avisar(
                                disco > 0 ? "O Windows registrou erro em um disco"
                                          : "O driver de vídeo registrou um erro",
                                disco > 0
                                    ? "Veja em Meu PC qual é. Confira se seus arquivos importantes têm cópia."
                                    : "Se o jogo travou agora, foi provavelmente por isso.",
                                ToolTipIcon.Warning);
                        }));
        }
        catch (InvalidOperationException)
        {
        }
    }

    // Sem jogo, sem console, sem a janela aberta e com a mesma janela na frente ha um minuto: a ronda passa
    // de 1 para 2 segundos. Qualquer troca de janela volta ao normal na hora.
    DateTime frenteMudou = DateTime.Now;
    public static int Ritmo(bool sossego, double parado)
    {
        return sossego && parado >= 60 ? 2000 : 1000;
    }
    public static int Conta(int n, int ritmo)
    {
        return ritmo == 1000 ? n + 1 : n + 2 - n % 2;
    } // sempre par, para as tarefas de 10, 30 e 300 segundos cairem na hora
    void Compasso()
    {
        bool s = !Visible && !trocando && !jogando && !NoConsole() && doConsole == null &&
                 abertosAntes != null && abertosAntes.Count == 0 && cand == atual && DateTime.Now > pressa &&
                 DateTime.Now > modoAte && !(standby != null && standby.Ativo);
        int r = Ritmo(s, (DateTime.Now - frenteMudou).TotalSeconds);
        if (tm.Interval != r)
            tm.Interval = r;
    }
    void Passo()
    {
        n = Conta(n, tm.Interval);
        if (n % 30 == 0)
            Anotar();
        if (n % 5 == 0)
        {
            int so = Janelas.SoltarPerdidos();
            if (so > 0)
                motor.Log("Soltei " + so + " janela que ficou presa por cima");
        }
        if (n % 300 == 0)
            caixa.Olhar(Erros);
        if (trocando)
            return;
        var t = Tela.Atual();
        if (t == null || t != cand)
        {
            cand = t;
            return;
        } // espera a tela estabilizar
        bool nova = t != atual;
        if (nova)
        {
            atual = t;
            motor.Log("Tela em uso: " + Tela.NomeDe(t));
            icone.Text = "TelaJogos - " + Tela.NomeDe(t);
            IconeNitido();
        }
        try
        {
            var avs = som.Passo(OutraTela.DoSom(t, som.Onde, Tela.TV, OutraTela.Agora().Count > 0),
                                somLigado && !pausa.Checked);
            if (avs != null)
                Avisar("Som n" + Tela.Frase(Tela.TV), avs, ToolTipIcon.Warning);
        }
        catch (Exception x)
        {
            motor.Log("ERRO som: " + x.Message);
        }
        if (nova || n % 10 == 0)
            ligadas = Troca.Conectadas();
        ConferirTelas(t);
        if (cand == null)
            return;
        {
            var foto = Vigia.Foto();
            if (rapida)
                foto = SemEncerrado(foto, pidJan);
            procs = new HashSet<string>(foto.Values, StringComparer.OrdinalIgnoreCase);
            BarraXbox.Vigiar(NoConsole() || doConsole != null || sessao, procs.Contains("OpenWith"));
            var ab = new HashSet<Jogo>(motor.Jogos.Where(Aberto));
            foreach (var p in Vigia.Outros(foto))
                if (p != "JogoTeste")
                    ab.Add(Outro(p));
            if (alice.Preparado && !procs.Contains("AliceMadnessReturns") && !ab.Any(Alice.Eh) &&
                DateTime.Now > aliceAte)
                alice.Depois(motor.Log);
            PassoCancelar(foto, ab);
            if (abertosAntes != null)
                foreach (var g in ab)
                    if (!abertosAntes.Contains(g))
                    {
                        VerPesado(g);
                        if (Tocador.PausaNoJogo(dir))
                            Tocador.PausarTudo(q => motor.Log("Jogo aberto: pausei " + q));
                        bool vivoDs;
                        if (ctl.Ligado && ctl.Sony && !ctl.FoneSony(out vivoDs))
                            Audio.GarantirHapticsDualSense(motor.Log);
                        break;
                    }
            daVez = Vez(daVez, ab, abertosAntes, doConsole ?? daJanela);
            auto.Destino = ligado && daVez != null ? Alvo(daVez) : null;
            auto.Ficar = doConsole != null || NoConsole();
            // O iniciador do jogo ja abriu: a tela e a resolucao mudam agora, antes de o jogo nascer.
            Jogo la = null;
            var idLa = iniciador.Passo(x => ab.Any(g => NumeroDe(g) == x));
            if (idLa != null && ab.Count == 0)
            {
                la = DoNumero(idLa);
                if (la != null)
                {
                    if (daVez != la)
                        motor.Log("Iniciador aberto: " + la.Titulo);
                    daVez = la;
                    auto.Destino = ligado ? Alvo(la) : null;
                }
            }
            if (ab.Count > 0 || la != null) modoAte = DateTime.Now.AddSeconds(3);
            var av = auto.Passo(t, ab.Count > 0 || la != null, pausa.Checked);
            if (av != null)
                Avisar("Troca de tela", av, ToolTipIcon.Warning);
            if (ab.Count > 0 && daVez != null && ab.Contains(daVez))
                Assentar(daVez);
            mapeador.Passo(dir, ab.Count > 0 ? daVez : null, !pausa.Checked);
            MenuDoJogo(ab);
            Partidas(ab);
            bool noConsole = doConsole != null || NoConsole();
            if (!NoConsole() || ab.Count > 0)
                usandoApp = false;
            bool querTurbo = !ensaioLocal && (ab.Count > 0 || noConsole && !usandoApp) && turboLigado && !pausa.Checked;
            if (querTurbo)
                turboFica = DateTime.Now.AddSeconds(4);
            turbo.Passo(querTurbo || (turboLigado && !pausa.Checked && DateTime.Now < turboFica), ab, foto);
            AtualizarPonteXbox(ab, foto);
            WallpaperEngine.AtualizarComJogo(ab.Count > 0, motor.Log);
            RitmoConsole.Atualizar(ab.Count > 0, motor.Log);
            VoltarAoConsole(ab);
            VoltarAJanela(ab);
            Pilha(ab);
            if (ab.Count > 0 && !jogando)
                enxugar = DateTime.Now.AddSeconds(20);
            if (DateTime.Now > enxugar && !Visible)
            {
                enxugar = DateTime.MaxValue;
                Memoria.Soltar(true);
            }
            jogando = ab.Count > 0;
            if ((!pausa.Checked || ab.Count == 0) && !usandoApp)
                folga.Passo(ab.Count > 0, noConsole, DateTime.Now);
            if (!pausa.Checked)
            {
                foreach (var g in ab)
                    if (abertosAntes != null && !abertosAntes.Contains(g) && motor.Pendente(g, Alvo(g)))
                    {
                        motor.Log(g.Nome + " abriu antes do ajuste");
                        Avisar(g.Titulo + " abriu antes do ajuste",
                               "Feche e abra de novo para usar os gráficos certos.", ToolTipIcon.Warning);
                    }
                foreach (var g in aliviar.Where(x => x.Value < DateTime.Now && !ab.Contains(x.Key))
                             .Select(x => x.Key)
                             .ToArray())
                {
                    aliviar.Remove(g);
                    Espera pd;
                    if (!pedido.TryGetValue(g, out pd))
                        continue;
                    pedido.Remove(g);
                    try
                    {
                        JogoUnreal u;
                        unreal.TryGetValue(g, out u);
                        if (u == null && pd.Tela != Alvo(g))
                        {
                            motor.Log(g.Nome + ": rodou em outra tela, nao ajustei");
                            continue;
                        }
                        var q = Ajustador.Passo(motor, dir, g, u, Alvo(g), pd.R, pd.Rumo, pd.Meta);
                        if (q != null)
                            Avisar(q[0], q[1], ToolTipIcon.Info);
                    }
                    catch (Exception x)
                    {
                        motor.Log("ERRO ao aliviar " + g.Nome + ": " + x.Message);
                    }
                }
                // so abre os arquivos quando algo mudou, ou a cada 30 s
                var agora = string.Join("|", motor.Jogos.Select(g => Alvo(g) + ab.Contains(g)).ToArray());
                var r = !ensaioLocal && (agora != chave || n % 30 == 0) ? motor.Rodada(Alvo, g => ab.Contains(g))
                                                      : new List<string>();
                chave = agora;
                if (r.Count > 0)
                    Avisar("Gráficos ajustados", string.Join(", ", r.ToArray()), ToolTipIcon.Info);
            }
            abertosAntes = ab;
            PassoTodos(ab.Count == 0 && la == null && doConsole == null && DateTime.Now > pressa);
        }
        if (Visible ? n % 3 == 0 : abertosAntes.Count > 0 && n % 10 == 0)
            Placa.Atualizar();
        if (Placa.Ruim && !avisouPlaca)
        {
            avisouPlaca = true;
            motor.Log("AVISO placa: " + Placa.Texto);
            Avisar("A conexão da placa de vídeo caiu",
                   "Ela está abaixo de x8 e o FPS vai cair. Pode ser mau contato de novo.",
                   ToolTipIcon.Warning);
        }
        else if (!Placa.Ruim)
            avisouPlaca = false;
        if (Visible && (nova || n % 3 == 0))
            Mostra();
    }

    static void Txt(Control c, string s)
    {
        if (c.Text != s)
            c.Text = s;
    }
    static string Linhas(string res)
    {
        int h;
        return int.TryParse(res.Split('x').Last(), out h) ? h == 2160 ? "4K" : h + "p" : res;
    }
    public void Mostra()
    {
        if (pags == null)
            return; // a janela ainda esta sendo montada
        Txt(aviso, pausa.Checked ? "Pausado: não estou ajustando" : "Tela em uso");
        bLG.Sel = atual == Tela.LG;
        bTV.Sel = atual == Tela.TV;
        foreach (var o in opcoes)
            if (o.C != null)
                o.C.Checked = o.Valor();
        navs[1].Conta = pc.Lido ? (pc.Mal > 0 ? pc.Mal + "" : "") : discoRuim ? "1" : "";
        if (aba == 1)
            Andamento();
        foreach (var k in cartoes)
            Txt(k.Value.Estado, Situacao(k.Key, false));
        if (escolhido != null && aba == 0)
        {
            Txt(palco.Estado, Situacao(escolhido, true));
            bCasaLG.Sel = escolhido.Casa == Tela.LG;
            bCasaTV.Sel = escolhido.Casa == Tela.TV;
            var dc = ligado ? "Tela em que este jogo abre" : "A troca automática está desligada em Ajustes";
            if (casa.AccessibleName != dc)
            {
                casa.AccessibleName = dc;
                dicaTela.SetToolTip(bCasaLG, dc);
                dicaTela.SetToolTip(bCasaTV, dc);
            }
        }
        Txt(bPS, "Botão PS abre: " + (PSnaGameBar() ? "Game Bar" : "só a Steam"));
        var q = caixa.Ultima();
        Txt(queda, q == null ? "Nenhum congelamento registrado pelo app até agora."
                             : "Último desligamento inesperado: " + q);
        Txt(placa,
            Placa.Leitura == 0
                ? ""
                : "Placa   " +
                      string.Join(
                          " · ",
                          new[] { Placa.Temp > 0 ? Placa.Temp + " °C" : "", Placa.Uso + "%",
                                  Placa.MemTotal > 0 ? string.Format("{0:0.0} GB", Placa.Mem / 1024.0) : "" }
                              .Where(x => x != "")
                              .ToArray()));
        Txt(giro, Placa.Ruim                 ? "Conexão fraca: veja Meu PC"
                  : Placa.Temp >= 85         ? "Placa quente: confira a poeira"
                  : turbo.Ativo              ? "Turbo ligado"
                  : Bateria.Agora.Nivel >= 0 ? "Controle   " + Bateria.Agora.Texto
                                             : "");
        giro.ForeColor = Placa.Ruim || Placa.Temp >= 85 ? Color.FromArgb(255, 243, 226) : Claro;
    }
    string Situacao(Jogo g, bool longa)
    {
        var alvo = Alvo(g);
        int fps;
        string medido = ultimoFps.TryGetValue(g.Nome + "|" + alvo, out fps) ? fps + " FPS" : null,
               na = longa ? "" : Tela.NomeDe(alvo) + "  ·  ";
        if (g.Arquivo == "")
            return abertosAntes != null && abertosAntes.Contains(g) ? "Aberto agora"
                   : medido != null ? (longa ? medido + " na última partida" : medido)
                   : longa          ? "Pronto para jogar"
                   : Tela.Uma       ? "Pronto"
                                    : Tela.NomeDe(g.Casa);
        string res = motor.Resolucao(g);
        if (res == null)
            return "Sem configuração";
        bool falta = motor.Pendente(g, alvo);
        if (Aberto(g))
            return falta ? "Aberto, ajusto ao fechar" : "Aberto  ·  " + Linhas(res);
        return falta   ? na + (longa ? "Ajusto os gráficos antes de abrir" : "a ajustar")
               : longa ? "Gráficos prontos em " + Linhas(res) +
                             (medido != null ? "  ·  " + medido + " na última partida" : "")
                       : na + (medido ?? Linhas(res));
    }
    public void Exemplo(string t)
    {
        atual = t;
        Mostra();
    }

    // Modo console: a tela de inicio e outro programa; aqui chegam os pedidos dela.
    // A sessao de console: area de trabalho escondida e programas do inicio esperando.
    Mapeador mapeador;
    Cortina cortina;
    bool completo = true, abriuConsole, avisouEspera, baixouPrio;
    List<string> esperando, emFila, esperandoNomes, emFilaNomes;
    DateTime esperaDesde, consoleAbriuEm;
    bool subindo, sessao, armou;
    int porAtras;
    DateTime firme;
    // O console abriu bem e a barra do Windows existe: a proxima ligada tambem comeca pelo TelaJogos.
    readonly bool ensaioLocal = Environment.GetEnvironmentVariable("TELAJOGOS_ENSAIO_LOCAL") == "1";
    void Armar(bool la)
    {
        if (ensaioLocal) return;
        if (armou || !direto || !completo || !ComWindows())
            return;
        if (!Casca.Barra())
        {
            firme = DateTime.MinValue;
            return;
        }
        if (firme == DateTime.MinValue)
            firme = DateTime.Now;
        if ((DateTime.Now - firme).TotalSeconds < 20)
            return;
        armou = true;
        try
        {
            Arranque.Aplicar(dir);
            bool ja = Casca.Armada();
            Casca.Armar(Application.ExecutablePath);
            if (!ja)
                motor.Log("Proxima ligada: o TelaJogos abre antes do Windows");
        }
        catch (Exception x)
        {
            motor.Log("AVISO: abrir antes do Windows: " + x.Message);
        }
    }
    void Desarmar()
    {
        armou = false;
        firme = DateTime.MinValue;
        if (direto && completo && ComWindows())
            return;
        try
        {
            Casca.Desarmar();
        }
        catch (Exception x)
        {
            motor.Log("AVISO: devolver o inicio do Windows: " + x.Message);
        }
    }
    void Espera0()
    {
        if (ensaioLocal) return;
        Desarmar();
        try
        {
            bool ja = direto && ComWindows();
            if (ja || Arranque.ComPressa(dir))
                Arranque.Apressar(dir, ja);
            if (direto && completo && ComWindows())
            {
                int n = Arranque.Aplicar(dir);
                motor.Log("Inicio do Windows: " + n + " programas esperam o modo console");
            }
            else if (Arranque.Ligado(dir))
            {
                Arranque.Desfazer(dir);
                motor.Log("Inicio do Windows: programas de volta ao normal");
            }
        }
        catch (Exception x)
        {
            motor.Log("AVISO: inicio do Windows: " + x.Message);
        }
    }
    void Sessao()
    {
        bool la = NoConsole();
        if (la)
        {
            sessao = true;
            if (!abriuConsole)
            {
                abriuConsole = true;
                consoleAbriuEm = DateTime.Now;
            }
        }
        else if (doConsole == null && !jogando)
            sessao = false;
        if (doConsole != null && la && (DateTime.Now - consolePediu).TotalMilliseconds > 500 &&
            porAtras++ < 3)
            try
            {
                console.Refresh();
                cortina.Atras(console.MainWindowHandle);
            }
            catch (InvalidOperationException)
            {
            }
        if (!baixouPrio &&
            (abriuConsole && (DateTime.Now - consoleAbriuEm).TotalSeconds >= 6 ||
             esperaDesde != DateTime.MinValue && (DateTime.Now - esperaDesde).TotalSeconds >= 25))
        {
            baixouPrio = true;
            try
            {
                Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.Normal;
            }
            catch (Exception)
            {
            }
        }
        if (!avisouEspera && abriuConsole && (DateTime.Now - consoleAbriuEm).TotalSeconds >= 3)
        {
            avisouEspera = true;
            var ns = (emFilaNomes ?? new List<string>())
                         .Concat(esperandoNomes ?? new List<string>())
                         .Distinct()
                         .ToList();
            if (ns.Count > 0)
                AvisoRecado.Mostrar("Apps em espera", string.Join(", ", ns.ToArray()), NoOutroCanto());
        }
        if (janJogo != IntPtr.Zero && !la && !Visivel(janJogo))
            Trocou(Janelas.GetForegroundWindow());
        BotaoPS.Console = sessao && completo && !pausa.Checked;
        if (emFila != null && (abriuConsole && (DateTime.Now - consoleAbriuEm).TotalSeconds >= 12 &&
                                   doConsole == null && !jogando ||
                               (DateTime.Now - esperaDesde).TotalSeconds >= 90 && !subindo))
        {
            var ef = emFila;
            var efn = emFilaNomes;
            emFila = null;
            emFilaNomes = null;
            if (ef.Count > 0)
            {
                int q = Arranque.Abrir(ef, motor.Log);
                motor.Log("Paineis de fone, mouse e teclado: " + q + " abertos com o console pronto");
                if (efn != null && efn.Count > 0)
                    AvisoRecado.Mostrar("Aberto em segundo plano", string.Join(", ", efn.ToArray()),
                                        NoOutroCanto());
            }
        }
        Armar(la);
        cortina.Passo(completo && !pausa.Checked &&
                      (subindo || Cortina.Quer(la, doConsole != null, jogando, sessao)));
        if (esperando == null || la || doConsole != null || jogando ||
            !abriuConsole && (DateTime.Now - esperaDesde).TotalSeconds < 90)
            return;
        var l = esperando;
        var ln = esperandoNomes;
        esperando = null;
        esperandoNomes = null;
        if (l.Count > 0)
        {
            int q = Arranque.Abrir(l, motor.Log);
            motor.Log("Area de trabalho: abrindo " + q + " programas que esperavam");
            if (ln != null && ln.Count > 0)
                AvisoRecado.Mostrar("Abrindo apps em espera", string.Join(", ", ln.ToArray()),
                                    NoOutroCanto());
        }
    }
    void LigarAlexa()
    {
        if (alexa != null)
        {
            alexa.Dispose();
            alexa = null;
        }
        if (!alexaLigada || Mapa.Teste != null)
            return;
        Action<string, Action> faz = (msg, a) =>
        {
            try
            {
                BeginInvoke((Action)(() =>
                                     {
                                         motor.Log("Alexa: " + msg);
                                         AvisoRecado.Mostrar("Alexa", msg, NoOutroCanto());
                                         a();
                                     }));
            }
            catch (InvalidOperationException)
            {
            }
        };
        bool en = Idioma.Qual == "en";
        var itens = new List<AlexaLocal.Item> {
      new AlexaLocal.Item { Id = "1", Nome = en ? "Game Console" : "Modo Imersao", Ligado = () => NoConsole(), Mudar = (on, n) => faz(on ? (en ? "Opening Immersive Mode" : "Abrindo Modo Imersão") : (en ? "Returning to Windows" : "Voltando para o Windows"), () => { if (on) AbrirConsole(); else if (NoConsole()) try { console.CloseMainWindow(); } catch (Exception) { } else if (sessao) IrAoWindows(); }) },
      new AlexaLocal.Item { Id = "2", Nome = en ? "Game Display" : "Tela do Jogo", Ligado = () => Tela.Atual() == Tela.TV, Mudar = (on, n) => { if (!Tela.Uma) faz(on ? (en ? "Switching to " : "Mudando para ") + Tela.Grande.Nome : (en ? "Switching to " : "Mudando para ") + Tela.Rapida.Nome, () => Trocar(on ? Tela.TV : Tela.LG)); } },
      new AlexaLocal.Item { Id = "3", Nome = en ? "PC Sound" : "Som do PC", Ligado = () => !Audio.Mudo(), Nivel = () => Math.Max(0, Audio.Volume()), Mudar = (on, n) => faz(n.HasValue ? (en ? "Volume " : "Volume em ") + n.Value + "%" : on ? (en ? "Sound on" : "Som ligado") : (en ? "Sound muted" : "Som silenciado"), () => { if (n.HasValue) { Audio.Mudo(false); Audio.Volume(n.Value); } else Audio.Mudo(!on); }) },
      new AlexaLocal.Item { Id = "4", Nome = en ? "Sleep PC" : "Suspender PC", Ligado = () => false, Mudar = (on, n) => { if (on) faz(en ? "Putting PC to sleep" : "Suspendendo o PC", () => Forca.Suspender()); } },
      new AlexaLocal.Item { Id = "5", Nome = en ? "Shutdown PC" : "Desligar PC", Ligado = () => false, Mudar = (on, n) => { if (on) faz(en ? "Shutting down PC" : "Desligando o PC", () => Encerrar("desligar", false, "Alexa", en ? "Shutdown PC" : "Desligar o PC")); } },
      new AlexaLocal.Item { Id = "6", Nome = en ? "Spotify Sound" : "Som do Spotify", Ligado = () => { var c = Audio.CanalDe("Spotify"); return c != null && !c.Mudo; }, Nivel = () => { var c = Audio.CanalDe("Spotify"); return c == null ? 0 : c.Volume; }, Mudar = (on, n) => faz(n.HasValue ? (en ? "Spotify " : "Spotify em ") + n.Value + "%" : on ? (en ? "Spotify unmuted" : "Spotify ligado") : (en ? "Spotify muted" : "Spotify silenciado"), () => { var c = Audio.CanalDe("Spotify"); if (c == null) return; if (n.HasValue) Audio.Por(c, n.Value); else Audio.Canal1("Spotify", c.Volume, !on); }) }
    };
        alexa = new AlexaLocal(itens, motor.Log);
        alexa.Iniciar(dir);
    }
    string ultimoJogoXbox = "";
    DateTime xboxAte = DateTime.MinValue;
    void AtualizarPonteXbox(HashSet<Jogo> ab, Dictionary<uint, string> foto)
    {
        var outros = foto != null ? Vigia.Outros(foto) : new HashSet<string>();
        outros.Remove("JogoTeste");
        foreach (var c in canceladas) outros.Remove(c.G.Nome);
        bool temJogo = (ab != null && ab.Count > 0) || outros.Count > 0;
        if (!temJogo)
        {
            // Launchers antigos podem demorar mais de 45 s para iniciar o executável.
            if (doConsole != null && NoConsole() && DateTime.Now < xboxAte.AddSeconds(135)) return;
            if (DateTime.Now > xboxAte)
            {
                ultimoJogoXbox = "";
                if (PonteXbox.Ativo)
                    PonteXbox.Desligar(motor.Log);
            }
            return;
        }
        // A própria ponte pode virar a fonte ativa. Conferir o controle físico também.
        if (!ctl.SonyAtivo || !PonteXbox.LigadoConfig(dir))
        {
            if (PonteXbox.Ativo)
                PonteXbox.Desligar(motor.Log);
            return;
        }
        string nomeJogo, titulo, pastaJogo = null;
        if (ab != null && ab.Count > 0)
        {
            var gj = ab.First();
            nomeJogo = gj.Nome;
            titulo = string.IsNullOrEmpty(gj.Titulo) ? gj.Nome : gj.Titulo;
            pastaJogo = gj.Onde != null ? gj.Onde() : null;
        }
        else
        {
            nomeJogo = outros.First();
            titulo = nomeJogo;
        }
        if (PonteXbox.SuportaPS5Nativo(titulo, pastaJogo))
        {
            if (PonteXbox.Ativo && DateTime.Now > xboxAte)
                PonteXbox.Desligar(motor.Log);
            return;
        }
        bool drv = PonteXbox.DriverInstalado();
        if (ultimoJogoXbox != nomeJogo)
        {
            ultimoJogoXbox = nomeJogo;
            motor.Log("Jogo sem suporte nativo a PS5 (" + titulo + "): " +
                      (drv ? "trocando para modo Xbox 360" : "driver ViGEmBus nao instalado"));
            if (DateTime.Now > xboxAte)
                PonteXbox.AvisarTrocaXbox(titulo, drv);
        }
        if (drv)
            PonteXbox.Ligar(motor.Log);
    }
    void TirarCapturaGlobal()
    {
        try
        {
            var antes = SetThreadDpiAwarenessContext(new IntPtr(-4));
            int w = GetSystemMetrics(0), a = GetSystemMetrics(1);
            var p1 =
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "TelaJogos");
            var p2 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Captures");
            var j = daVez != null ? daVez.Titulo : "TelaJogos";
            foreach (var c in Path.GetInvalidFileNameChars())
                j = j.Replace(c.ToString(), "");
            var arq = j.Trim() + " " + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss") + ".png";
            using (var b = FotoDaTela.Tirar(0, 0, w, a))
            {
                SetThreadDpiAwarenessContext(antes);
                Directory.CreateDirectory(p1);
                var f1 = Path.Combine(p1, arq);
                b.Save(f1, System.Drawing.Imaging.ImageFormat.Png);
                try
                {
                    Directory.CreateDirectory(p2);
                    File.Copy(f1, Path.Combine(p2, arq), true);
                }
                catch (IOException)
                {
                }
                try
                {
                    Clipboard.SetImage(b);
                }
                catch (Exception)
                {
                }
            }
            AvisoRecado.Mostrar("Captura", Idioma.T("Captura salva e copiada!"), NoOutroCanto());
        }
        catch (Exception x)
        {
            motor.Log("AVISO captura global: " + x.Message);
        }
    }
    // Controle que entrou ou saiu. Espera um instante pela carga, para o cartao ja sair com ela.
    readonly Presenca presenca = new Presenca();
    bool avisaCtl = true, chegouSony;
    DateTime chegou, desligando;
    bool NoOutroCanto()
    {
        return Trofeus.Ligado(dir) && LugarAviso.Ler(dir) == "cd";
    }
    void Presencas()
    {
        bool sony;
        int q = presenca.Passo(ctl.Presentes(), DateTime.Now, out sony);
        if (q > 0)
        {
            Bateria.Esquecer();
            chegou = DateTime.Now;
            chegouSony = sony;
            motor.Log("Controle conectado: " + (sony ? "PlayStation" : "Xbox"));
        }
        if (q < 0)
        {
            chegou = DateTime.MinValue;
            motor.Log("Controle desconectado: " + (sony ? "PlayStation" : "Xbox"));
            if (avisaCtl && (DateTime.Now - desligando).TotalSeconds > 15)
                AvisoControle.Mostrar(AvisoControle.Que.Saiu, sony, null, NoOutroCanto());
        }
        if (chegou == DateTime.MinValue)
            return;
        Bateria.Atualizar(ctl);
        if (Bateria.Agora.Nivel < 0 && (DateTime.Now - chegou).TotalSeconds < 1.2)
            return;
        chegou = DateTime.MinValue;
        if (!avisaCtl)
            return;
        if (Bateria.Agora.Baixa)
            avisouBat = true;
        AvisoControle.Mostrar(AvisoControle.Que.Entrou, chegouSony, Bateria.Agora, NoOutroCanto());
    }
    void Headset()
    {
        bool vivoPs, plugPs = ctl.FoneSony(out vivoPs);
        if (!vivoPs && ++tiqueFone % 4 == 0)
        {
            var sx = ctl.SlotsXbox();
            string s0, m0;
            foneXbox = sx.Count > 0 && Audio.DoControle(false, sx, out s0, out m0);
        }
        else if (vivoPs)
        {
            foneXbox = false;
            tiqueFone++;
        }
        bool plugado = vivoPs ? plugPs : foneXbox, sony = vivoPs || !foneXbox, eraSony;
        int q = vigiaFone.Passo(plugado, sony, DateTime.Now, out eraSony);
        if (q < 0)
        {
            foneEspera = DateTime.MinValue;
            AvisoFone.Fechar();
            trocaFone.Desfazer();
            return;
        }
        if (q == 0 && !plugado && tiqueFone == 16 && trocaFone.TemGuardado)
            trocaFone.Desfazer();
        if (q > 0)
        {
            motor.Log("Headset conectado no controle: " + (eraSony ? "PlayStation" : "Xbox"));
            if (avisaFone && !pausa.Checked)
                foneEspera = DateTime.Now;
        }
        if (foneEspera == DateTime.MinValue)
            return;
        if ((DateTime.Now - foneEspera).TotalSeconds > 15 || !plugado || !avisaFone || pausa.Checked)
        {
            foneEspera = DateTime.MinValue;
            return;
        }
        if (AvisoCanto.Exclusiva())
            return;
        foneEspera = DateTime.MinValue;
        string saida, mic;
        var slots = eraSony ? null : ctl.SlotsXbox();
        if (!Audio.DoControle(eraSony, slots, out saida, out mic) || trocaFone.JaEsta(saida, mic))
            return;
        AvisoFone.Perguntar(eraSony, NoOutroCanto(), ctl,
                            sim =>
                            {
                                if (sim)
                                {
                                    if (trocaFone.Aplicar(saida, mic))
                                        RecadoTela.Mostrar("Som e microfone no headset");
                                }
                                else
                                    motor.Log("Headset no controle: a pessoa manteve o som atual");
                            });
    }
    // Segurar o botao do meio desliga o controle, em qualquer lugar: no console, no jogo e na area de
    // trabalho.
    DateTime contandoDesliga = DateTime.MinValue;
    int ultimoFalta = -1;
    void Segurou()
    {
        if (seguraTela.Passo(atalhoTela && !Tela.Uma && ctl.Analogicos(), DateTime.Now))
        {
            motor.Log("Segurou L3 + R3: trocar de tela");
            Alternar();
        }
        if (!segLigado)
            return;
        if (contandoDesliga != DateTime.MinValue)
        {
            if (!ctl.Ligado)
            {
                contandoDesliga = DateTime.MinValue;
                RecadoTela.Mostrar("Controle desligado");
            }
            else if (!ctl.BotaoCasa())
                contandoDesliga = DateTime.MinValue;
            else
            {
                int falta = Math.Max(1, 10 - (int)(DateTime.Now - contandoDesliga).TotalSeconds);
                if (falta != ultimoFalta)
                {
                    ultimoFalta = falta;
                    RecadoTela.Mostrar(string.Format(Idioma.T("Continue segurando PS ({0}s)..."), falta));
                }
            }
        }
        if (!segura.Passo(ctl.BotaoCasa(), DateTime.Now))
            return;
        desligando = DateTime.Now;
        bool sony;
        int id;
        ctl.QuemCasa(out sony, out id);
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                DesligaControle.Fim f;
                try
                {
                    f = DesligaControle.Agora(true, sony, id);
                }
                catch (Exception x)
                {
                    motor.Log("ERRO ao desligar o controle: " + x.Message);
                    return;
                }
                motor.Log("Segurou o botao do meio: " + DesligaControle.Frase(f, true));
                try
                {
                    BeginInvoke((Action)(() =>
                                         {
                                             if (f == DesligaControle.Fim.SoSegurando)
                                             {
                                                 contandoDesliga = desligando.AddSeconds(-3);
                                                 ultimoFalta = -1;
                                             }
                                             RecadoTela.Mostrar(DesligaControle.Frase(f, true));
                                         }));
                }
                catch (InvalidOperationException)
                {
                }
            });
    }
    DateTime enxugar = DateTime.Now.AddSeconds(
        30); // memoria que so serviu para abrir volta para o PC, e de novo quando um jogo comeca
    bool PodeTres()
    {
        return tresLigado && abertosAntes != null && abertosAntes.Count == 0 && !NoConsole() &&
               !(standby != null && standby.Ativo);
    }
    bool NoConsole()
    {
        try
        {
            return console != null && !console.HasExited;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
    public static Process Adiantado; // o console que abriu no primeiro instante, com o PC ligando
    // Leva a imagem para a tela que a pessoa escolheu para o console, e devolve quando ele fecha.
    string telaAntes, telaLevou;
    void LevarTela()
    {
        if (trocando || pausa.Checked)
            return;
        var de = Tela.Atual();
        var d = TelaConsole.Destino(TelaConsole.Ler(dir), de, Troca.Conectadas());
        if (d == null)
            return;
        bool ok = Troca.Ir(d, false) != null;
        motor.Log("Modo console na tela escolhida: " + Tela.NomeDe(d) + (ok ? "" : " FALHOU"));
        if (!ok)
            return;
        OutraTela.Mudou();
        if (telaAntes == null)
            telaAntes = de;
        telaLevou = d;
        cand = null;
        auto.Esquecer();
    }
    void DevolverTela()
    {
        if (telaAntes == null || trocando || levando || Visible || NoConsole() || doConsole != null ||
            jogando)
            return;
        bool sim = TelaConsole.Devolve(telaAntes, telaLevou, Tela.Atual(), false, false);
        var a = telaAntes;
        telaAntes = null;
        if (!sim)
            return;
        motor.Log("Fechou: imagem de volta para " + Tela.NomeDe(a) +
                  (Troca.Ir(a, false) != null ? "" : " FALHOU"));
        cand = null;
        auto.Esquecer();
    }
    void AbrirConsole(bool volta = false, bool doJogo = false)
    {
        if (NoConsole() || abertosAntes != null && abertosAntes.Count > 0)
            return;
        Hide();
        conferirTelas = true;
        if (!doJogo && Adiantado == null)
            LevarTela();
        if (Adiantado == null)
            Preparo.Comecar(dir);
        try
        {
            if (Adiantado != null)
            {
                console = Adiantado;
                Adiantado = null;
                motor.Log("Modo console aberto antes do resto");
            }
            else if (volta && Pronto())
            {
                console = adianto;
                adianto = null;
                ordemVai.Set();
                motor.Log("Modo console ja estava carregado");
            }
            else
                console = Process.Start(new ProcessStartInfo(
                    Application.ExecutablePath,
                    volta ? "--console volta" : "--console") { UseShellExecute = false });
            motor.Log("Modo console aberto");
        }
        catch (Exception x)
        {
            motor.Log("ERRO modo console: " + x.Message);
            return;
        }
        PrepararPC();
    }
    // Deixa o PC pronto para qualquer jogo assim que o modo console abre. Tudo aqui tem volta, e cada etapa
    // anota o que aconteceu de verdade.
    void PrepararPC()
    {
        if (ensaioLocal)
        {
            Preparo.Por(dir, Preparo.FIM, "Teste de abertura");
            return;
        }
        if (pausa.Checked)
        {
            Preparo.Por(dir, Preparo.FIM, "O app está pausado", false);
            return;
        }
        try
        {
            if (turboLigado)
            {
                turbo.Passo(true, abertosAntes ?? new HashSet<Jogo>(), Vigia.Foto());
                Preparo.Por(dir, "fundo", Preparo.Vez(turbo.Quantos));
            }
            else
                Preparo.Por(dir, "fundo", "Turbo desligado por você", false);
            if (atual != null && !trocando)
                motor.Rodada(Alvo, Aberto);
            var com = motor.Jogos.Where(g => File.Exists(g.Arquivo)).ToList();
            int falta = com.Count(g => motor.Pendente(g, Alvo(g)));
            Preparo.Por(dir, "graficos", Preparo.Graficos(com.Count - falta, falta), falta == 0);
            folga.Preparar(DateTime.Now);
        }
        catch (Exception x)
        {
            motor.Log("ERRO no preparo: " + x.Message);
        }
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                try
                {
                    for (int i = 0; i < 40 && folga.Ocupada; i++)
                        Thread.Sleep(250);
                    int l0 = Placa.Leitura;
                    Placa.Atualizar();
                    for (int i = 0; i < 20 && Placa.Leitura == l0; i++)
                        Thread.Sleep(100);
                    bool leu = Placa.Leitura > 0;
                    Preparo.Por(dir, "espaco",
                                leu && Placa.MemTotal > 0 ? Espaco.Tam(Placa.MemTotal - Placa.Mem) +
                                                                " livres de " + Espaco.Tam(Placa.MemTotal)
                                                          : "Não consegui ler",
                                leu);
                    Preparo.Por(dir, "placa",
                                !leu             ? "Não consegui ler"
                                : Placa.Ruim     ? "Conexão fraca, veja Meu PC"
                                : Placa.Temp > 0 ? Placa.Temp + " °C" + (Placa.Temp < 60 ? ", fria" : "")
                                                 : "Respondendo",
                                leu && !Placa.Ruim);
                    var r = Preparo.Corrigir(dir, Verifica.Ver(dir), () => doConsole != null || pausa.Checked,
                                             motor.Log);
                    Preparo.Por(dir, "windows", Preparo.Windows(r), r[1] == 0);
                    motor.Log("PC preparado: " +
                              string.Join("; ", Preparo.Ler(dir).Select(x => x.Value.Key).ToArray()));
                }
                catch (Exception x)
                {
                    motor.Log("ERRO no preparo: " + x.Message);
                }
                Preparo.Por(dir, Preparo.FIM, "PC pronto");
            });
    }
    // Dois jogos abertos ao mesmo tempo: vale o que a pessoa pediu por ultimo, nao o que abriu primeiro.
    public static Jogo Vez(Jogo agora, HashSet<Jogo> ab, HashSet<Jogo> antes, Jogo pedido)
    {
        if (pedido != null && ab.Contains(pedido))
            return pedido;
        var novo = antes == null ? null : ab.FirstOrDefault(x => !antes.Contains(x));
        return novo ?? (agora != null && ab.Contains(agora) ? agora : ab.FirstOrDefault() ?? agora);
    }
    string menuDe; // o jogo para quem o menu nasceu
    // O menu fica pronto e escondido enquanto o jogo estiver aberto.
    string menuTela; // a tela ou a resolucao mudou: o menu recomeca, para medir tudo de novo
    void MenuDoJogo(HashSet<Jogo> ab)
    {
        bool vivo = false;
        try
        {
            vivo = menuJogo != null && !menuJogo.HasExited;
        }
        catch (InvalidOperationException)
        {
        }
        bool quer = ab.Count > 0 && menuLigado && daVez != null && daVez.Nome != "JogoTeste";
        if (!quer)
        {
            if (vivo)
            {
                Inicio.Chamar(true);
                menuJogo = null;
            }
            menuTentou = DateTime.MinValue;
            return;
        }
        if (vivo && (menuTela != atual || menuDe != daVez.Nome))
        {
            if (!Inicio.Chamar(true))
                return;
            if (menuDe != daVez.Nome)
                motor.Log("Menu do jogo: agora em " + daVez.Titulo);
            menuTela = atual;
            menuDe = daVez.Nome;
            menuTentou = DateTime.MinValue;
            return;
        }
        if (vivo || (DateTime.Now - menuTentou).TotalSeconds < 30)
            return;
        menuTentou = DateTime.Now;
        menuTela = atual;
        menuDe = daVez.Nome;
        Func<string, string> q = s => "\"" + (s ?? "").Replace("\"", "") + "\"";
        try
        {
            menuJogo = Process.Start(new ProcessStartInfo(
                Application.ExecutablePath,
                "--menu " + q(daVez.Nome) + " " + q(daVez.Titulo) + " " + q(Ficha.Numero(daVez)) + " " +
                    q(string.Join("|", daVez.Procs))) { UseShellExecute = false });
        }
        catch (Exception x)
        {
            motor.Log("ERRO menu do jogo: " + x.Message);
        }
    }
    // Fechou o jogo aberto pela janela: ela volta para a frente, depois da troca de tela.
    Jogo daJanela;
    bool janelaViu;
    int janelaSem;
    void VoltarAJanela(HashSet<Jogo> ab)
    {
        if (daJanela == null)
            return;
        if (ab.Count > 0)
        {
            if (ab.Contains(daJanela))
                janelaViu = true;
            janelaSem = 0;
        }
        else if (janelaViu && ++janelaSem >= 14)
        {
            daJanela = null;
            Mostrar();
        }
    }
    // Bateria do controle, e o modo console quando o controle acorda o PC da suspensao.
    bool jogando;
    int cargaDita = -1;
    bool avisouBat;
    DateTime acordou;
    void Pilha(HashSet<Jogo> ab)
    {
        Bateria.Atualizar(ctl);
        var c = Bateria.Agora;
        if (c.Nivel >= 0 && (cargaDita < 0 || Math.Abs(c.Nivel - cargaDita) >= 10))
        {
            cargaDita = c.Nivel;
            motor.Log("Bateria do controle: " + c.Texto);
        }
        if (c.Baixa && !avisouBat)
        {
            avisouBat = true;
            AvisoControle.Mostrar(AvisoControle.Que.Fraca, ctl.Sony, c, NoOutroCanto());
        }
        else if (c.Nivel > 25 || c.Carregando)
            avisouBat = false;
        if (acordou == DateTime.MinValue)
            return;
        if ((DateTime.Now - acordou).TotalSeconds > 90)
        {
            acordou = DateTime.MinValue;
            return;
        }
        if (direto && ab.Count == 0 && !NoConsole() && (c.Nivel >= 0 || ctl.Ligado && !ctl.Sony))
        {
            acordou = DateTime.MinValue;
            motor.Log("PC acordou com o controle: modo console");
            AbrirConsole();
        }
    }
    DateTime turboFica;
    Standby standby;
    Rastreio rastreio;
    CartaoBaixar cartaoBaixar;
    string gravado = "";
    int voltaBaixar;
    List<Baixa> naFila = new List<Baixa>();
    // Terminou tudo. Com a tela apagada faz na hora; com a pessoa usando, conta 60 segundos e deixa cancelar.
    // Para o modo console abrir com o Windows, o app tambem precisa abrir.
    void PorDireto(bool sim)
    {
        if (sim && !ComWindows() && !MudarInicioWindows(true)) return;
        direto = sim;
        Guardar(arqDireto, sim);
        motor.Log("Modo console com o Windows: " + (sim ? "ligado" : "desligado"));
        Espera0();
    }
    void Terminou(string fim, bool apagada)
    {
        Encerrar(fim, apagada, "Downloads", "Os downloads terminaram");
    }
    Cronometro timer = new Cronometro();
    bool encerrando;
    void Encerrar(string fim, bool apagada, string de, string titulo)
    {
        if (encerrando)
            return;
        encerrando = true;
        try
        {
            Encerra(fim, apagada, de, titulo);
        }
        finally
        {
            encerrando = false;
        }
    }
    void Timer()
    {
        int q = timer.Passo(DateTime.Now);
        if (q == 0 || encerrando)
            return;
        if (q == 1)
        {
            if (!NoConsole())
                Avisar("O timer está acabando",
                       timer.Fim == "desligar" ? "O PC desliga em 5 minutos." : "O PC suspende em 5 minutos.",
                       ToolTipIcon.Info);
            return;
        }
        var f = timer.Fim;
        timer.Parar(dir);
        if (q == 3)
        {
            motor.Log("Timer: passou da hora com o PC dormindo, cancelado");
            return;
        }
        Encerrar(f, false, "Timer", "O timer acabou");
    }
    void PorTimer(string f, int m)
    {
        if (timer.Comecar(dir, f, m, DateTime.Now))
            motor.Log("Timer: " + f + " em " + m + " min");
        else
        {
            if (timer.Ligada)
                motor.Log("Timer: cancelado");
            timer.Parar(dir);
        }
        VerBotaoEnergia();
    }
    void VerBotaoEnergia()
    {
        var t = timer.Ligada ? "Timer: " + Cronometro.Tempo(Math.Max(
                                               1, (int)Math.Ceiling((timer.Ate - DateTime.Now).TotalMinutes)))
                             : Idioma.T("Desligar / Suspender");
        if (bEn.Text != t)
            bEn.Text = t;
    }
    void Encerra(string fim, bool apagada, string de, string titulo)
    {
        if (!apagada)
            using (var f = new AvisoFim(fim,
                                        () =>
                                        {
                                            ctl.EmUso();
                                            return ctl.Novas().Count > 0;
                                        },
                                        titulo)) if (f.ShowDialog() != DialogResult.OK)
            {
                motor.Log(de + ": a pessoa cancelou");
                return;
            }
        motor.Log(de + ": " + fim + " o PC");
        if (fim == "desligar")
            Forca.Desligar("/s /t 0");
        else if (fim == "reiniciar")
            Forca.Desligar("/r /t 0");
        else
            Forca.Suspender();
    }
    void AoTerminar(string f)
    {
        if (f == "")
        {
            standby.Parar("fica ligado");
        }
        else
            standby.Comecar(Handle, f, false);
        Downloads();
    }
    // Uma vez por segundo: mede o download, mostra na janela e conta para o modo console.
    void Downloads()
    {
        var d = rastreio.Passo(Rastreio.SteamDesde(), DateTime.Now, Standby.Recebidos, Rastreio.Gravou,
                               Contas.Andamento);
        if (rastreio.Terminou != null)
        {
            motor.Log("Download terminado: " + rastreio.Terminou);
            if (avisaBx && !standby.Apagada)
                Toque.Tocar("pronto");
            else if (!jogando && !NoConsole() && !standby.Apagada)
                Avisar("Download terminado", rastreio.Terminou, ToolTipIcon.Info);
        }
        if (d != null || rastreio.Terminou != null || noCanto != AvisoBaixar.Jeito.Nada)
        {
            bool fim = rastreio.Terminou != null;
            var j = regraBaixar.Passo(d, fim, jogando, Janelas.TelaTomada(), NoConsole() && !usandoApp,
                                      DateTime.Now);
            if (!avisaBx || standby.Apagada)
                j = AvisoBaixar.Jeito.Nada;
            noCanto = j;
            AvisoBaixar.Ver(j, fim ? new Download { Nome = rastreio.Terminou, Feito = 100 } : d, fim,
                            NoOutroCanto());
        }
        var chave = (d == null ? "" : "sim") + standby.Fim;
        if (d != null || chave != gravado)
            Download.Gravar(dir, d, standby.Fim);
        gravado = chave;
        if (Visible)
        {
            if (voltaBaixar++ % 15 == 0)
                naFila = Standby.Pendentes();
            cartaoBaixar.Ver(d, naFila.Count, standby.Fim);
            VerBotaoEnergia();
        }
    }
    bool avisaBx = true;
    readonly AvisoBaixar.Regra regraBaixar = new AvisoBaixar.Regra();
    AvisoBaixar.Jeito noCanto;
    public void ExemploDownload()
    {
        cartaoBaixar.Ver(
            new Download { Id = "1", Nome = "Baldur's Gate 3", Feito = 64, Vel = 23 << 20, Falta = 1500 }, 2,
            "desligar");
    }
    void EscolhasFim(ToolStripItemCollection l)
    {
        foreach (var x in Depois.Todos)
        {
            var f = x;
            l.Add(new ToolStripMenuItem(Depois.Texto(f), null, (s, e) => AoTerminar(f)) { Tag = f });
        }
    }
    void MarcarFim(ToolStripItemCollection l)
    {
        foreach (var i in l.OfType<ToolStripMenuItem>())
            if (i.Tag is string)
                i.Checked = (string)i.Tag == standby.Fim;
    }
    bool usandoApp;
    // A pessoa pediu o Windows com o jogo aberto: a barra volta e o jogo recolhe, sem fechar.
    void IrAoWindows()
    {
        if (porCima && NoConsole())
        {
            irWindows = true;
            return;
        }
        var alvo = janJogo != IntPtr.Zero ? janJogo : vivoJan;
        vivoJan = IntPtr.Zero;
        sessao = false;
        doConsole = null;
        BotaoPS.Console = false;
        janJogo = IntPtr.Zero;
        if (alvo != IntPtr.Zero)
            Recolher(alvo, 0);
        motor.Log("O Windows voltou com o jogo aberto");
    }
    // Alguns jogos ignoram o primeiro pedido, ou voltam para a frente quando o menu fecha: confere e insiste,
    // ate mostrar a area de trabalho.
    [DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    void Recolher(IntPtr h, int vez)
    {
        if (sessao || !Visivel(h) || Janelas.IsIconic(h))
            return;
        if (vez == 0)
            Janelas.Esconder(h);
        else if (vez == 1)
            PostMessage(h, 0x112, new IntPtr(0xF020), IntPtr.Zero);
        else
        {
            motor.Log("O jogo nao recolheu sozinho; mostrando a area de trabalho");
            try
            {
                var s = Type.GetTypeFromProgID("Shell.Application");
                var o = Activator.CreateInstance(s);
                s.InvokeMember("MinimizeAll", System.Reflection.BindingFlags.InvokeMethod, null, o, null);
            }
            catch (Exception x)
            {
                motor.Log("AVISO: " + x.Message);
            }
            return;
        }
        var t = new System.Windows.Forms.Timer { Interval = 700 };
        t.Tick += (s, e) =>
        {
            t.Dispose();
            Recolher(h, vez + 1);
        };
        t.Start();
    }
    void Atender()
    {
        foreach (var p in Pedido.Preparar(Pedido.Ler()))
        {
            if (sair || IsDisposed) break;
            ExecutarPedido(p);
        }
    }
    void ExecutarPedido(string[] p)
    {
        if (p[0] == "windows")
            IrAoWindows();
        else if (p[0] == "console")
            AbrirConsole();
        else if (p[0] == "suspender")
            Forca.Suspender();
        else if (p[0] == "desligar")
            Encerrar("desligar", false, "Comando", "Desligar o PC");
        else if (p[0] == "reiniciar")
            Encerrar("reiniciar", false, "Comando", "Reiniciar o PC");
        else if (p[0] == "volume")
        {
            int vv;
            if (p.Length > 1 && int.TryParse(p[1], out vv))
            {
                Audio.Mudo(false);
                Audio.Volume(Math.Max(0, Math.Min(100, vv)));
            }
        }
        else if (p[0] == "mudo")
            Audio.Mudo(p.Length < 2 || p[1] != "nao");
        else if (p[0] == "porcima")
        {
            if (p.Length > 2)
                AbrirPorCima(p[1], p[2]);
        }
        else if (p[0] == "alternar")
            Alternar();
        else if (p[0] == "telas")
            PorTelas(p.Length > 1 ? p[1] : "");
        else if (p[0] == "app")
            usandoApp = p.Length > 1 &&
                        p[1] == "1"; // navegador ou Discord na tela: nada deles pode ficar lento ou fechar
        else if (p[0] == "xbox")
        {
            if (p.Length > 1 && p[1] == "1")
            {
                xboxAte = DateTime.Now.AddSeconds(45);
                PonteXbox.Ligar(motor.Log);
            }
            else
            {
                xboxAte = DateTime.MinValue;
                PonteXbox.Desligar(motor.Log);
            }
        }
        else if (p[0] == "standby")
            standby.Comecar(Handle, p.Length > 1 && p[1] == "desligar" ? "desligar" : "suspender", true);
        else if (p[0] == "opcao")
        {
            var oq = opcoes.FirstOrDefault(x => x.Id != null && p.Length > 2 && x.Id == p[1]);
            if (oq != null && oq.Valor() != (p[2] == "sim"))
            {
                oq.Muda();
                Mostra();
            }
        }
        else if (p[0] == "fim")
            AoTerminar(p.Length > 1 ? p[1] : "");
        else if (p[0] == "direto")
        {
            PorDireto(p.Length > 1 && p[1] == "sim");
            Mostra();
        }
        else if (p[0] == "timer")
        {
            int m;
            PorTimer(p.Length > 1 ? p[1] : "", p.Length > 2 && int.TryParse(p[2], out m) ? m : 0);
        }
        else if (p[0] == "cancelar")
            CancelarAbertura(p.Length > 1 ? p[1] : "");
        else if (p[0] == "atualizar")
            InstalarDoConsole();
        else if (p.Length > 1)
        {
            var g = motor.Jogos.FirstOrDefault(x => x.Nome == p[1]) ??
                    (Programa.Instalados().Any(x => x.Nome == p[1]) ? Outro(p[1]) : null);
            if (g == null)
            {
                motor.Log("Pedido desconhecido: " + p[1]);
                return;
            }
            if (p[0] == "casa")
                TrocarCasa(g);
            else if (p[0] == "jogar")
            {
                int id;
                if (g.Abrir == null && p.Length > 2 && int.TryParse(p[2], out id))
                    g.Abrir = "steam://rungameid/" + id;
                doConsole = g;
                porAtras = 0;
                janJogo = IntPtr.Zero;
                jaEstavam = new HashSet<IntPtr>(Janelas.Todas());
                try
                {
                    cortina.Arte(File.Exists(Cena.Arq(dir)) ? File.ReadAllText(Cena.Arq(dir)) : null);
                }
                catch (IOException)
                {
                }
                consolePediu = DateTime.Now;
                consoleViu = false;
                semJogo = 0;
                AntesDeAbrir(g);
                Jogar(g);
                daJanela = null;
            }
        }
    }
    // O jogo abriu atras de outro programa: vem para a frente uma vez, assim que a janela dele aparece. So a
    // janela; nenhuma tecla vai para o jogo.
    bool trouxe;
    DateTime viuJogo;
    [DllImport("user32.dll")]
    static extern void keybd_event(byte v, byte s, uint f, UIntPtr e);
    [DllImport("user32.dll", EntryPoint = "SetForegroundWindow")]
    static extern bool PorNaFrente(IntPtr h);
    void TrazerJogo(Jogo g)
    {
        if (trouxe || porCima)
            return;
        if ((DateTime.Now - viuJogo).TotalSeconds > 60)
        {
            trouxe = true;
            return;
        }
        foreach (var nome in g.Procs)
            foreach (var p in Process.GetProcessesByName(nome.TrimEnd('*')))
                using (p)
                {
                    IntPtr h;
                    try
                    {
                        h = p.MainWindowHandle;
                    }
                    catch (InvalidOperationException)
                    {
                        continue;
                    }
                    if (h == IntPtr.Zero || !Janelas.Grande(h))
                        continue;
                    trouxe = true;
                    if (Janelas.GetForegroundWindow() == h ||
                        Janelas.Dono(Janelas.GetForegroundWindow()) == nome)
                        return;
                    if (!PorNaFrente(h) || Janelas.GetForegroundWindow() != h)
                    {
                        if (!Mapa.Protegido(g.Titulo, null))
                        {
                            keybd_event(0xE8, 0, 0, UIntPtr.Zero);
                            keybd_event(0xE8, 0, 2, UIntPtr.Zero);
                            PorNaFrente(h);
                        }
                    }
                    motor.Log("Jogo na frente: " + g.Titulo +
                              (Janelas.GetForegroundWindow() == h ? "" : " (o Windows nao deixou)"));
                    return;
                }
    }
    // Depois disso, outra janela tomou a frente sozinha: o jogo volta. Se a pessoa mexeu no mouse ou no
    // teclado, a escolha foi dela.
    public static bool Devolve(double idade, double naFrente, double semTocar, int vezes)
    {
        return idade < 120 && naFrente >= 1 && semTocar > naFrente + 0.7 && vezes < 5;
    }
    int devolvi;
    void Devolver(Jogo g)
    {
        if (!trouxe || NoConsole())
            return;
        var fr = Janelas.GetForegroundWindow();
        if (fr == IntPtr.Zero ||
            !Devolve((DateTime.Now - viuJogo).TotalSeconds, (DateTime.Now - frenteMudou).TotalSeconds,
                     Standby.SemTocar(), devolvi))
            return;
        var dono = Janelas.Dono(fr);
        if (dono == "" || DoJogo(fr, dono, g) ||
            dono.StartsWith("TelaJogos", StringComparison.OrdinalIgnoreCase) ||
            (Janelas.GetWindowLong(fr, -20) & 8) != 0)
            return; // por cima de tudo = aberto pelo nosso menu
        foreach (var nome in g.Procs)
            foreach (var p in Process.GetProcessesByName(nome.TrimEnd('*')))
                using (p)
                {
                    IntPtr h;
                    try
                    {
                        h = p.MainWindowHandle;
                    }
                    catch (InvalidOperationException)
                    {
                        continue;
                    }
                    if (h == IntPtr.Zero || !Janelas.Grande(h))
                        continue;
                    devolvi++;
                    Janelas.Esconder(fr);
                    if (Janelas.IsIconic(h))
                        Janelas.Restaurar(h);
                    PorNaFrente(h);
                    motor.Log("Jogo de volta para a frente: " + g.Titulo +
                              (Janelas.GetForegroundWindow() == h ? "" : " (o Windows nao deixou)"));
                    return;
                }
    }
    // Jogo sem borda que nasceu antes de a tela mudar de resolucao fica pequeno no meio: a janela dele passa
    // a cobrir a tela. Anti-trapaca: nao mexe.
    [DllImport("user32.dll")]
    static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
    [DllImport("user32.dll")]
    static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll", EntryPoint = "GetWindowRect")]
    static extern bool Medir(IntPtr h, out QUADRO r);
    [DllImport("user32.dll")]
    static extern bool IsHungAppWindow(IntPtr h);
    struct QUADRO
    {
        public int l, t, r, b;
    }
    int assentou;
    public static bool Pequena(int w, int h, int telaW, int telaH, int estilo)
    {
        return (estilo & 0xC00000) != 0xC00000 && w >= 640 && h >= 360 && (w < telaW - 8 || h < telaH - 8) &&
               Math.Abs((double)w / h - (double)telaW / telaH) < 0.03;
    }
    void Assentar(Jogo g)
    {
        if (pausa.Checked || adaptado != g.Nome) return;
        // O UE3 do Alice reescreve a resolução ao receber WM_SIZE. Usar o modo nativo do INI.
        if (Alice.Eh(g)) return;
        var h = Janelas.GetForegroundWindow();
        if (!TelaInteira.Principal(h) || IsHungAppWindow(h)) return;
        var dono = Janelas.Dono(h);
        if (Cena.EhLauncher(dono) || Janelas.Classe(h) == "#32770" ||
            !DoJogo(h, dono, g)) return;
        var antes = SetThreadDpiAwarenessContext(new IntPtr(-4));
        try
        {
            QUADRO r;
            if (!Medir(h, out r) || r.r - r.l < 640 || r.b - r.t < 360) return;
            var tela = Screen.FromHandle(h).Bounds;
            int estilo = Janelas.GetWindowLong(h, -16);
            bool consoleAtivo = doConsole == g && (DateTime.Now - consolePediu).TotalSeconds < 90;
            if (!consoleAtivo && !Pequena(r.r - r.l, r.b - r.t, tela.Width, tela.Height, estilo)) return;
            if (janelaAdaptada != h || telaAdaptada != tela)
            {
                janelaAdaptada = h;
                telaAdaptada = tela;
                assentou = 0;
            }
            if (assentou >= 4 || TelaInteira.Ocupa(h)) return;
            assentou++;
            if (!TelaInteira.Ajustar(h, tela)) motor.Log("Não foi possível ajustar a janela de " + g.Nome);
        }
        finally { SetThreadDpiAwarenessContext(antes); }
    }
    // A janela do jogo sumiu: o console ja carrega, escondido, e aparece no instante em que o jogo termina de
    // fechar.
    Process adianto;
    EventWaitHandle ordemVai, ordemDesiste, ordemPrepara;
    IntPtr ultimaJan;
    uint pidJan;
    bool rapida;
    DateTime sumiuEm;
    bool Pronto()
    {
        try
        {
            return adianto != null && !adianto.HasExited;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
    void Desistir()
    {
        sumiuEm = DateTime.MinValue;
        if (adianto == null)
            return;
        if (Pronto())
            ordemDesiste.Set();
        adianto = null;
    }
    static bool Acabou(uint pid)
    {
        try
        {
            using (var p = Process.GetProcessById((int)pid)) return p.HasExited;
        }
        catch (ArgumentException)
        {
            return true;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
    // Só criar o processo da interface quando a janela do jogo já tiver fechado.
    void PrepararRetorno()
    {
        try
        {
            if (ordemVai == null)
            {
                ordemVai = new EventWaitHandle(false, EventResetMode.ManualReset, Inicio.VAI);
                ordemDesiste = new EventWaitHandle(false, EventResetMode.ManualReset, Inicio.DESISTE);
                ordemPrepara = new EventWaitHandle(false, EventResetMode.ManualReset, Inicio.PREPARA);
            }
            ordemPrepara.Reset();
            ordemVai.Reset();
            ordemDesiste.Reset();
            if (NoConsole())
                return;
            adianto = Process.Start(new ProcessStartInfo(Application.ExecutablePath,
                                                         "--console adianta") { UseShellExecute = false });
        }
        catch (Exception x)
        {
            motor.Log("AVISO: adiantar o console: " + x.Message);
        }
    }
    // Jogo pesado demora a sair da lista do Windows depois de encerrar: insiste por alguns segundos em vez de
    // desistir na primeira.
    DateTime tentou;
    public static bool Insiste(DateTime sumiu, DateTime agora)
    {
        return (agora - sumiu).TotalSeconds < 12;
    }
    public static Dictionary<uint, string> SemEncerrado(Dictionary<uint, string> foto, uint pid)
    {
        return pid == 0 || !foto.ContainsKey(pid)
                   ? foto
                   : foto.Where(x => x.Key != pid).ToDictionary(x => x.Key, x => x.Value);
    }
    void VoltaRapida()
    {
        PassoPorCima();
        if (doConsole == null || !consoleViu)
        {
            ultimaJan = IntPtr.Zero;
            Desistir();
            return;
        }
        if (janJogo != IntPtr.Zero && janJogo != ultimaJan && Janelas.IsWindow(janJogo))
        {
            ultimaJan = janJogo;
            Janelas.GetWindowThreadProcessId(janJogo, out pidJan);
        }
        if (ultimaJan == IntPtr.Zero)
        {
            sumiuEm = DateTime.MinValue;
            return;
        }
        double aberto = (DateTime.Now - viuJogo).TotalSeconds;
        if (Janelas.IsWindow(ultimaJan))
        {
            if (sumiuEm != DateTime.MinValue) Desistir();
            return;
        }
        if (aberto < (Acabou(pidJan) ? 15 : 60))
        {
            sumiuEm = DateTime.MinValue;
            return;
        } // jogo que acabou de abrir troca de janela sozinho; o que ja encerrou de vez, nao
        if (sumiuEm == DateTime.MinValue)
        {
            sumiuEm = DateTime.Now;
            motor.Log("A janela do jogo fechou");
            if (!Pronto())
                PrepararRetorno();
            if (Pronto())
                ordemPrepara.Set();
        }
        try
        {
            using (var p = Process.GetProcessById((int)pidJan)) if (!p.HasExited) return;
        }
        catch (ArgumentException)
        {
        }
        catch (InvalidOperationException)
        {
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return;
        }
        if ((DateTime.Now - tentou).TotalMilliseconds < 200)
            return;
        tentou = DateTime.Now;
        rapida = true;
        modoAte = DateTime.MinValue;
        try
        {
            Passo();
        }
        finally
        {
            rapida = false;
        }
        if (doConsole == null)
            motor.Log("De volta ao console " + (int)(DateTime.Now - sumiuEm).TotalMilliseconds +
                      " ms depois de a janela do jogo fechar");
        else if (!Insiste(sumiuEm, DateTime.Now))
        {
            motor.Log("Volta rapida: o jogo ainda aparece aberto, espero o normal");
            ultimaJan = IntPtr.Zero;
        }
    }
    // Fechou o jogo aberto pelo modo console: volta para a tela de inicio na mesma tela. So a pessoa muda de
    // tela.
    void VoltarAoConsole(HashSet<Jogo> ab)
    {
        if (doConsole == null)
            return;
        if (ab.Count > 0)
        {
            if (ab.Contains(doConsole))
            {
                if (!consoleViu)
                {
                    trouxe = false;
                    devolvi = 0;
                    viuJogo = DateTime.Now;
                }
                consoleViu = true;
                TrazerJogo(doConsole);
                Devolver(doConsole);
            }
            semJogo = 0;
            return;
        }
        if (!consoleViu && !NoConsole() && (DateTime.Now - consolePediu).TotalMinutes > 5)
        {
            doConsole = null;
            return;
        } // o jogo nunca abriu
        if (consoleViu && ++semJogo >= (rapida ? 1 : 3))
        {
            doConsole = null;
            abertosAntes = ab;
            AbrirConsole(true, true);
        }
    }

    // Quando a janela do jogo some, o Windows puxa para a frente o programa que estava atras. A arte do jogo
    // cobre na hora, ate o console voltar.
    delegate void NaFrente(IntPtr k, uint e, IntPtr h, int o, int c, uint t, uint m);
    [DllImport("user32.dll")]
    static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr d, NaFrente f, uint p, uint t, uint x);
    [DllImport("user32.dll", EntryPoint = "IsWindowVisible")]
    static extern bool Visivel(IntPtr h);
    NaFrente vigiaFrente;
    IntPtr janJogo;
    HashSet<IntPtr> jaEstavam =
        new HashSet<IntPtr>(); // o que a pessoa ja tinha aberto antes de apertar Jogar
    static bool DoJogo(IntPtr h, string dono, Jogo g)
    {
        if (g.Procs.Length > 0)
            return Cena.EhDoJogo(dono, g.Procs);
        uint p;
        GetWindowThreadProcessId(h, out p);
        var c = Vigia.Caminho(p);
        return c != null && Vigia.PastaDe(c) == g.Nome;
    }
    void VigiarFrente()
    {
        vigiaFrente = (k, e, h, o, c, t, m) =>
        {
            try
            {
                Trocou(h);
            }
            catch (Exception x)
            {
                motor.Log("AVISO: troca de janela: " + x.Message);
            }
        };
        SetWinEventHook(3, 3, IntPtr.Zero, vigiaFrente, 0, 0, 0);
    }
    // Tecla Windows no modo console: volta para o jogo ou para o console; com o jogo ja na frente, abre o
    // menu dele.
    void TeclaWindows()
    {
        if (!sessao)
            return;
        var h = Janelas.GetForegroundWindow();
        if (porCima && NoConsole())
        {
            if (!Janelas.Dono(h).StartsWith("TelaJogos", StringComparison.OrdinalIgnoreCase))
                PorNaFrente(console.MainWindowHandle);
            return;
        }
        if (janJogo != IntPtr.Zero && Visivel(janJogo))
        {
            if (h == janJogo && abertosAntes != null && abertosAntes.Count > 0)
                Inicio.Chamar(false);
            else
                PorNaFrente(janJogo);
            return;
        }
        if (NoConsole() && !usandoApp && doConsole == null &&
            !Janelas.Dono(h).StartsWith("TelaJogos", StringComparison.OrdinalIgnoreCase))
            PorNaFrente(console.MainWindowHandle);
    }
    DateTime fechouIniciar;
    static readonly HashSet<string> doIniciar =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "StartMenuExperienceHost", "SearchHost" };
    void Trocou(IntPtr h)
    {
        frenteMudou = DateTime.Now;
        if (tm.Interval != 1000)
            tm.Interval = 1000;
        if (BotaoPS.Console && h != IntPtr.Zero && doIniciar.Contains(Janelas.Dono(h)))
        {
            if ((DateTime.Now - fechouIniciar).TotalMilliseconds > 1500)
            {
                fechouIniciar = DateTime.Now;
                Casca.FecharIniciar();
            }
            return;
        } // o menu Iniciar escapou por outro caminho
        var g = doConsole;
        if (!sessao || g == null || h == IntPtr.Zero)
        {
            janJogo = IntPtr.Zero;
            return;
        }
        var dono = Janelas.Dono(h);
        if (DoJogo(h, dono, g))
        {
            janJogo = h;
            return;
        }
        if (janJogo != IntPtr.Zero && !Visivel(janJogo) &&
            (jaEstavam.Contains(h) ||
             Inicio.LerNossos(System.IO.Path.Combine(dir, "nossos.txt"), Janelas.Dono).Contains(h)) &&
            !dono.StartsWith("TelaJogos", StringComparison.OrdinalIgnoreCase))
            cortina.Cobrir();
    }

    DateTime pressa, modoAte;
    readonly Alice alice = new Alice();
    DateTime aliceAte;
    string adaptado;
    IntPtr janelaAdaptada;
    Rectangle telaAdaptada;
    void Jogar(Jogo g)
    {
        if (ctl.SonyAtivo && PonteXbox.LigadoConfig(dir) &&
            !PonteXbox.SuportaPS5Nativo(string.IsNullOrEmpty(g.Titulo) ? g.Nome : g.Titulo,
                                        g.Onde != null ? g.Onde() : null))
        {
            bool drv = PonteXbox.DriverInstalado();
            PonteXbox.AvisarTrocaXbox(string.IsNullOrEmpty(g.Titulo) ? g.Nome : g.Titulo, drv);
            if (drv)
            {
                xboxAte = DateTime.Now.AddSeconds(45);
                PonteXbox.Ligar(motor.Log);
            }
        }
        var t = Tela.Atual();
        procs = Programa.Processos();
        if (t != null && !pausa.Checked)
        {
            atual = cand = t;
            ligadas = Troca.Conectadas();
            var alvo = Alvo(g);
            daVez = g;
            auto.Destino = ligado ? alvo : null;
            folga.Mais(DateTime.Now);
            if (!ensaioLocal) motor.Rodada(Alvo, Aberto); // primeiro os graficos, depois a tela
            if (!Aberto(g))
            {
                var av = auto.Preparar(t);
                if (av != null)
                    Avisar("Troca de tela", av, ToolTipIcon.Warning);
                else if (alvo != t)
                {
                    cand = null;
                    Thread.Sleep(1500);
                }
                if (ligado)
                {
                    modoAte = DateTime.Now.AddSeconds(180);
                    pressa = DateTime.Now.AddSeconds(60);
                }
            }
        }
        if (!pausa.Checked && !Aberto(g) && (abertosAntes == null || !abertosAntes.Contains(g)) &&
            (!Alice.Eh(g) || !procs.Contains("AliceMadnessReturns")))
        {
            adaptado = null;
            assentou = 0;
            var antesDpi = SetThreadDpiAwarenessContext(new IntPtr(-4));
            try
            {
                int w = GetSystemMetrics(0), h = GetSystemMetrics(1);
                if (Alice.Eh(g))
                {
                    alice.Depois(motor.Log);
                    alice.Antes(dir, w, h, motor.Log);
                    aliceAte = DateTime.Now.AddMinutes(3);
                    adaptado = g.Nome;
                }
                else if (Modo.Preparar(motor, dir, g, w, h)) adaptado = g.Nome;
            }
            finally { SetThreadDpiAwarenessContext(antesDpi); }
        }
        daJanela = g;
        janelaViu = false;
        janelaSem = 0;
        try
        {
            var cd = Direto.Ligado(dir, g) ? Direto.Caso_(g) : null;
            if (cd != null)
            {
                Process.Start(new ProcessStartInfo(cd.Exe, cd.Args) { UseShellExecute = true,
                                                                      WorkingDirectory =
                                                                          Path.GetDirectoryName(cd.Exe) });
                motor.Log("Abrindo " + g.Nome + " direto, sem launcher");
                Mostra();
                return;
            }
        }
        catch (Exception x)
        {
            motor.Log("AVISO: abrir direto nao deu certo: " + x.Message);
        }
        var ps = Programa.PastaSteam();
        if (g.Onde == null && g.Abrir != null && g.Abrir.StartsWith("steam://") && ps != null &&
            File.Exists(Path.Combine(ps, "steam.exe")) && !procs.Contains("steam"))
            try
            {
                Process.Start(new ProcessStartInfo(Path.Combine(ps, "steam.exe"),
                                                   "-silent " + g.Abrir) { UseShellExecute = true,
                                                                           WorkingDirectory = ps });
                motor.Log("Abrindo " + g.Nome + " com a Steam calada");
                Mostra();
                return;
            }
            catch (Exception x)
            {
                motor.Log("AVISO: Steam calada: " + x.Message);
            }
        try
        {
            Process.Start(new ProcessStartInfo(g.Onde != null ? g.Onde() : g.Abrir, g.Args ?? "") {
                UseShellExecute = true,
                WorkingDirectory = File.Exists(g.Abrir) ? Path.GetDirectoryName(g.Abrir) : ""
            });
            motor.Log("Abrindo " + g.Nome);
        }
        catch (Exception x)
        {
            motor.Log("ERRO ao abrir " + g.Nome + ": " + x.Message);
            MessageBox.Show(this, "Não consegui abrir " + g.Titulo + ".\n" + x.Message, "TelaJogos");
        }
        Mostra();
    }

    void Restaurar(Jogo g)
    {
        procs = Programa.Processos();
        if (Aberto(g))
        {
            MessageBox.Show(this, "Feche " + g.Titulo + " primeiro.", "TelaJogos");
            return;
        }
        if (MessageBox.Show(this,
                            "Voltar os gráficos de " + g.Titulo +
                                (" para como estavam quando instalei o app?\n\nOs ajustes guardados deste " +
                                 "jogo, nas duas telas, serão substituídos."),
                            "TelaJogos", MessageBoxButtons.YesNo,
                            MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        try
        {
            motor.Restaurar(g, Alvo(g));
        }
        catch (Exception x)
        {
            motor.Log("ERRO " + g.Nome + ": " + x.Message);
            MessageBox.Show(this, x.Message, "TelaJogos");
        }
        Mostra();
    }

    void Trocar(string dest)
    {
        if (dest == Tela.Atual() || trocando)
            return;
        procs = Programa.Processos();
        var ab = motor.Jogos.Where(Aberto).Select(g => g.Titulo).ToArray();
        if (ab.Length > 0 &&
            MessageBox.Show(this, string.Join(", ", ab) + " está aberto. Trocar de tela mesmo assim?",
                            "TelaJogos", MessageBoxButtons.YesNo) != DialogResult.Yes)
            return;
        trocando = true;
        auto.Esquecer();
        try
        {
            var volta = Troca.Ir(dest, false);
            if (volta == null)
            {
                MessageBox.Show(this,
                                "Não consegui trocar. Veja se " + Tela.NomeDe(dest) +
                                    " está ligada e conectada, ou use Win + P.",
                                "TelaJogos");
                return;
            }
            motor.Log("Troca pedida: " + Tela.NomeDe(dest));
            telaAntes = null;
            using (var c = new Confirma(Tela.NomeDe(dest))) if (c.ShowDialog() != DialogResult.OK)
            {
                bool ok = volta();
                motor.Log("Troca desfeita: " + (ok ? "ok" : "FALHOU"));
            }
        }
        finally
        {
            trocando = false;
            cand = null;
        }
        CenterToScreen();
    }
}
