// Personalizar o menu por cima do jogo: quais botoes aparecem, em que ordem, programas e sites da pessoa, e o
// FPS num canto da tela.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

class BotoesMenu
{
    public const int MAX = 10;
    public static readonly string[] FIXOS = { "Compartilhar",
                                              "Amigos",
                                              "Discord",
                                              "Navegador",
                                              "Captura",
                                              "Som",
                                              "Música",
                                              "Microfone",
                                              "FPS",
                                              "Desligar controle",
                                              "Voltar para o Windows" };
    public static readonly Atalho[] SITES = { S("YouTube", "https://www.youtube.com/"),
                                              S("TikTok", "https://www.tiktok.com/"),
                                              S("Twitch", "https://www.twitch.tv/"),
                                              S("WhatsApp", "https://web.whatsapp.com/"),
                                              S("Netflix", "https://www.netflix.com/"),
                                              S("Prime Video", "https://www.primevideo.com/"),
                                              S("Instagram", "https://www.instagram.com/"),
                                              S("X", "https://x.com/"),
                                              S("Reddit", "https://www.reddit.com/"),
                                              S("Gmail", "https://mail.google.com/"),
                                              S("Google", "https://www.google.com/") };
    static Atalho S(string n, string a)
    {
        return new Atalho { Nome = n, Alvo = a };
    }
    public class Botao
    {
        public string Nome, Alvo = "";
        public bool Fixo
        {
            get {
                return Alvo == "";
            }
        }
    }
    public List<Botao> Lista = new List<Botao>();
    public bool Fps;
    public string Formato = "esquerda";
    public int Canto = 1; // cantos: 0 alto esquerdo, 1 alto direito, 2 baixo esquerdo, 3 baixo direito
    static string Arq(string dir)
    {
        return Path.Combine(dir, "menu_botoes.txt");
    }
    public static BotoesMenu Padrao()
    {
        return new BotoesMenu { Lista = FIXOS
                                            .Where(x => x != "FPS" && x != "Música" && x != "Microfone" &&
                                                        x != "Desligar controle")
                                            .Select(x => new Botao { Nome = x })
                                            .ToList() };
    }
    public static BotoesMenu Ler(string dir)
    {
        var b = new BotoesMenu();
        int ver = 1;
        try
        {
            if (!File.Exists(Arq(dir)))
                return Padrao();
            foreach (var p in File.ReadAllLines(Arq(dir), Encoding.UTF8)
                         .Select(x => x.Split('\t'))
                         .Where(x => x.Length == 3))
            {
                int c;
                if (p[0] == "fps")
                {
                    b.Fps = p[1] == "sim";
                    if (int.TryParse(p[2], out c) && c >= 0 && c < 4)
                        b.Canto = c;
                }
                else if (p[0] == "formato")
                    b.Formato = p[1];
                else if (p[0] == "versao")
                    int.TryParse(p[1], out ver);
                else if (p[0] == "botao" && p[1] != "" && (p[2] != "" || FIXOS.Contains(p[1])) &&
                         b.Lista.Count < MAX && !b.Tem(p[1], p[2]))
                    b.Lista.Add(new Botao { Nome = p[1], Alvo = p[2] });
            }
            if (ver < 2 && !b.Tem("Discord", "") && b.Lista.Count >= 4 && b.Lista.Count < MAX &&
                b.Tem("Amigos", ""))
            {
                int ia = b.Lista.FindIndex(x => x.Fixo && x.Nome == "Amigos");
                b.Lista.Insert(ia + 1, new Botao { Nome = "Discord" });
            }
        }
        catch (IOException)
        {
            return Padrao();
        }
        catch (UnauthorizedAccessException)
        {
            return Padrao();
        }
        return b;
    }
    public void Guardar(string dir)
    {
        var l = new List<string> { "versao\t2\t", "fps\t" + (Fps ? "sim" : "nao") + "\t" + Canto,
                                   "formato\t" + Formato + "\t" };
        l.AddRange(Lista.Select(x => "botao\t" + x.Nome.Replace("\t", " ") + "\t" + x.Alvo));
        Motor.Gravar(Arq(dir), Encoding.UTF8.GetBytes(string.Join("\r\n", l.ToArray()) + "\r\n"));
    }
    public bool Tem(string nome, string alvo)
    {
        return Lista.Any(x => alvo == "" ? x.Fixo && x.Nome == nome : x.Alvo == alvo);
    }
    // false = ja tem o maximo de botoes.
    public bool Trocar(string nome, string alvo)
    {
        if (Tem(nome, alvo))
        {
            Lista.RemoveAll(x => alvo == "" ? x.Fixo && x.Nome == nome : x.Alvo == alvo);
            return true;
        }
        if (Lista.Count >= MAX)
            return false;
        Lista.Add(new Botao { Nome = nome, Alvo = alvo });
        return true;
    }
    public int Mover(int k, int p)
    {
        int n = k + p;
        if (k < 0 || k >= Lista.Count || n < 0 || n >= Lista.Count)
            return k;
        var x = Lista[k];
        Lista.RemoveAt(k);
        Lista.Insert(n, x);
        return n;
    }
    public static string[] Testar(string pasta)
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, v) => o.Add((v ? "PASSOU  " : "FALHOU  ") + n);
        var d = Path.Combine(pasta, "menubotoes");
        Directory.CreateDirectory(d);
        File.Delete(Arq(d));
        var b = Ler(d);
        ok("personalizar: comeca com os botoes de sempre",
           b.Lista.Count == 7 && b.Tem("Discord", "") && !b.Fps);
        b.Trocar("Amigos", "");
        b.Trocar("YouTube", "https://www.youtube.com/");
        b.Fps = true;
        b.Canto = 3;
        b.Formato = "barra";
        int k = b.Mover(b.Lista.Count - 1, -1);
        b.Guardar(d);
        var c = Ler(d);
        ok("personalizar: guarda botoes, ordem e FPS", c.Lista.Count == 7 && !c.Tem("Amigos", "") &&
                                                           c.Lista[k].Nome == "YouTube" && c.Fps &&
                                                           c.Canto == 3 && c.Formato == "barra");
        File.WriteAllText(Arq(d), "fps\tnao\t1\r\nbotao\tCompartilhar\t\r\nbotao\tAmigos\t\r\nbotao\tNavega" +
                                  "dor\t\r\nbotao\tCaptura\t\r\nbotao\tSom\t\r\n");
        var mig = Ler(d);
        ok("personalizar: barra antiga ganha o atalho do Discord",
           mig.Tem("Discord", "") && mig.Lista[2].Nome == "Discord");
        for (int i = 0; i < 9; i++)
            c.Trocar("p" + i, "x" + i);
        ok("personalizar: tem limite", c.Lista.Count == MAX && !c.Trocar("z", "z") && c.Mover(0, -1) == 0);
        File.WriteAllText(Arq(d),
                          "lixo\r\nbotao\tInventado\t\r\nbotao\tSom\t\r\nbotao\tSom\t\r\nfps\tsim\t99\r\n");
        var e = Ler(d);
        ok("personalizar: arquivo estragado nao quebra", e.Lista.Count == 1 && e.Canto == 1 && e.Fps);
        ok("fps na tela: conta quadros por segundo", FpsAgora.Conta(1000, 1100, 1.0) == 100 &&
                                                         FpsAgora.Conta(1100, 1000, 1.0) == -1 &&
                                                         FpsAgora.Conta(0, 60, 0) == -1);
        FpsAgora.Dizer(98.4);
        double f = FpsAgora.Ouvir();
        FpsAgora.Dizer(-1);
        ok("fps na tela: passa de um programa para o outro",
           Math.Abs(f - 98.4) < 0.01 && FpsAgora.Ouvir() < 0);
        return o.ToArray();
    }
}

// O FPS medido pelo programa da bandeja, para o menu do jogo mostrar. Fica so na memoria, nada no disco.
static class FpsAgora
{
    const string NOME = "TelaJogos_fps_agora";
    static MemoryMappedFile dono;
    static int quadros;
    static DateTime quando;
    public static double Conta(int antes, int agora, double seg)
    {
        return seg <= 0.2 || agora < antes ? -1 : (agora - antes) / seg;
    }
    public static void Passo(Medida m)
    {
        var t = DateTime.UtcNow;
        int q = m == null ? 0 : m.Boa.Quadros;
        double f =
            m == null || quando == DateTime.MinValue ? -1 : Conta(quadros, q, (t - quando).TotalSeconds);
        quadros = q;
        quando = m == null ? DateTime.MinValue : t;
        if (f > 0 || m == null)
            Dizer(f);
    }
    public static void Dizer(double f)
    {
        try
        {
            if (dono == null)
                dono = MemoryMappedFile.CreateOrOpen(NOME, 16);
            using (var v = dono.CreateViewAccessor())
            {
                v.Write(0, f);
                v.Write(8, DateTime.UtcNow.Ticks);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    public static double Ouvir()
    {
        try
        {
            using (var a = MemoryMappedFile.OpenExisting(NOME)) using (
                var v = a.CreateViewAccessor()) return (DateTime.UtcNow -
                                                        new DateTime(v.ReadInt64(8), DateTimeKind.Utc))
                        .TotalSeconds > 4
                ? -1
                : v.ReadDouble(0);
        }
        catch (FileNotFoundException)
        {
            return -1;
        }
        catch (IOException)
        {
            return -1;
        }
        catch (UnauthorizedAccessException)
        {
            return -1;
        }
    }
}

partial class Inicio
{
    partial class MenuJogo
    {
        BotoesMenu bm;
        Faixa fFps;
        readonly Canvas cFps = new Canvas { Height = 46 };
        readonly TextBlock tFps = Texto(21, FontWeights.SemiBold);
        bool fpsCalou;
        DateTime fpsAbriu;
        [DllImport("shell32.dll")]
        static extern int SHQueryUserNotificationState(out int e);
        static bool TelaExclusiva()
        {
            int e;
            return SHQueryUserNotificationState(out e) == 0 && e == 3;
        } // o jogo e dono da tela: qualquer janela por cima o minimiza
        static readonly string[] cantos = { "Alto, à esquerda", "Alto, à direita", "Embaixo, à esquerda",
                                            "Embaixo, à direita" };

        void DesligarCtl()
        {
            if (teste)
                return;
            bool l = ctl.Ligado, so = ctl.Sony;
            int n = ctl.Numero;
            ThreadPool.QueueUserWorkItem(
                _ =>
                {
                    var f = DesligaControle.Agora(l, so, n);
                    rel.Dispatcher.BeginInvoke((Action)(() =>
                                                        {
                                                            bool foi = f == DesligaControle.Fim.Foi;
                                                            Toque.Tocar(foi ? "pronto" : "erro");
                                                            if (foi)
                                                                Fechar(null);
                                                            Avisar(DesligaControle.Frase(f, false), foi);
                                                        }));
                });
        }
        void TrocarMic()
        {
            if (Audio.EmUso(1) == null)
            {
                Avisar("Nenhum microfone ligado", false);
                return;
            }
            bool m = !Audio.MicMudo();
            Audio.MicMudo(m);
            Toque.Tocar("trocar");
            int s = sel;
            MontarBarra();
            sel = Math.Min(s, itens.Count - 1);
            Marcar(0);
            VerMicTopo();
            Avisar(m ? "Microfone silenciado" : "Microfone ligado");
        }
        Action AcaoDe(BotoesMenu.Botao b)
        {
            switch (b.Alvo == "" ? b.Nome : "")
            {
            case "Compartilhar":
                return Compartilhar;
            case "Amigos":
                return Amigos0;
            case "Discord":
                return () => Programa("discord");
            case "Navegador":
                return () => Programa("apps");
            case "Captura":
                return Captura;
            case "Som":
                return VerSom;
            case "Música":
                return () => VerToca(0);
            case "Microfone":
                return TrocarMic;
            case "FPS":
                return TrocarFps;
            case "Desligar controle":
                return DesligarCtl;
            case "Voltar para o Windows":
                return () => Fechar(() => Pedido.Mandar(dir, "windows"));
            }
            var alvo = b;
            return () => AbrirDoMenu(alvo);
        }
        // Site e programa abrem encaixados por cima do jogo, com o controle; o Sair volta para ele.
        void AbrirDoMenu(BotoesMenu.Botao b)
        {
            try
            {
                File.WriteAllText(System.IO.Path.Combine(dir, "menu_abrir.txt"), b.Nome + "\t" + b.Alvo,
                                  Encoding.UTF8);
            }
            catch (IOException)
            {
                Avisar("Não consegui abrir", false);
                return;
            }
            Programa("escolhido");
        }
        static string IconeDe(string n)
        {
            return n == "Compartilhar"            ? "Enviar"
                   : n == "Música"                ? (Musica.Spotify() != null ? "Spotify" : "Tocar")
                   : n == "Microfone"             ? (Audio.MicMudo() ? "MicrofoneMudo" : "Microfone")
                   : n == "FPS"                   ? "Medidor"
                   : n == "Desligar controle"     ? "Controle"
                   : n == "Voltar para o Windows" ? "Janela"
                                                  : n;
        }

        void Personalizar(int qual = 0)
        {
            Abrir("personalizar", "Personalizar", null,
                  L("Tela", "Formato", FORMATOS.First(x => x[0] == Fmt)[1], () => VerFormatos()),
                  L("Ajustes", "Escolher e ordenar botões",
                    bm.Lista.Count + " de " + BotoesMenu.MAX + " na barra", () => VerBotoes(0)),
                  L("Mais", "Adicionar um programa", "Qualquer um instalado neste PC",
                    () => VerProgramasDoPC(0)),
                  L("Navegador", "Adicionar um site", "Abre por cima do jogo", () => VerSites(0)),
                  new Linha { Icone = "Medidor", Nome = "FPS na tela", Nota = "Um número pequeno no canto",
                              Ligada = () => bm.Fps, F = TrocarFps },
                  L("Tela", "Canto do FPS", cantos[bm.Canto],
                    () =>
                    {
                        bm.Canto = (bm.Canto + 1) % 4;
                        Gravar();
                        Personalizar(5);
                    }),
                  L("Desfazer", "Voltar ao original", "Os botões de fábrica",
                    () =>
                    {
                        bool f = bm.Fps;
                        int c = bm.Canto;
                        var fo = bm.Formato;
                        bm = BotoesMenu.Padrao();
                        bm.Fps = f;
                        bm.Canto = c;
                        bm.Formato = fo;
                        Refazer();
                        Personalizar(6);
                    }));
            lin = Math.Min(qual, linhas.Count - 1);
            Pintar();
            Dicas();
        }
        void Gravar()
        {
            try
            {
                bm.Guardar(dir);
            }
            catch (Exception x)
            {
                Avisar("Não consegui guardar: " + x.Message, false);
            }
        }
        void Refazer()
        {
            Gravar();
            MontarBarra();
            sel = itens.FindIndex(x => x.Nome == "Personalizar");
        }
        Linha Chaveado(string nome, string alvo, string icone, string nota,
                       System.Windows.Media.Imaging.BitmapSource fig, Action<int> de)
        {
            return new Linha { Nome = nome,
                               Nota = nota,
                               Icone = fig == null ? icone : null,
                               Capa = fig,
                               Ligada = () => bm.Tem(nome, alvo),
                               F =
                                   () =>
                               {
                                   if (!bm.Trocar(nome, alvo))
                                   {
                                       Avisar("A barra já está cheia. Tire um botão antes.", false);
                                       return;
                                   }
                                   int onde = Onde();
                                   Refazer();
                                   de(onde);
                               },
                               Move =
                                   p =>
                               {
                                   int k = bm.Lista.FindIndex(x => alvo == "" ? x.Fixo && x.Nome == nome
                                                                              : x.Alvo == alvo);
                                   int n = bm.Mover(k, p);
                                   if (n == k)
                                       return;
                                   Toque.Tocar("mover");
                                   Refazer();
                                   de(n);
                               } };
        }
        // Primeiro os que estao na barra, na ordem dela; depois os que ficaram de fora.
        void VerBotoes(int qual)
        {
            var l =
                bm.Lista
                    .Select(x => Chaveado(x.Nome, x.Alvo,
                                          x.Fixo                      ? IconeDe(x.Nome)
                                          : x.Alvo.StartsWith("http") ? "Navegador"
                                                                      : "Janela",
                                          x.Fixo                      ? null
                                          : x.Alvo.StartsWith("http") ? "Site"
                                                                      : "Programa",
                                          x.Fixo || x.Alvo.StartsWith("http") ? null : Atalho.Figura(x.Alvo),
                                          VerBotoes))
                    .ToList();
            l.AddRange(BotoesMenu.FIXOS.Where(x => !bm.Tem(x, ""))
                           .Select(x => Chaveado(x, "", IconeDe(x), "Fora da barra", null, VerBotoes)));
            AbrirLista("pers_botoes", "Botões da barra", l, qual);
        }
        void VerSites(int qual)
        {
            AbrirLista(
                "pers_sites", "Adicionar um site",
                Atalho.Ler(dir)
                    .Where(x => x.Site)
                    .Concat(BotoesMenu.SITES)
                    .GroupBy(x => x.Alvo)
                    .Select(g => g.First())
                    .Select(x => Chaveado(x.Nome, x.Alvo,
                                          x.Nome == "YouTube" || x.Nome == "Twitch" ? x.Nome : "Navegador",
                                          null, null, VerSites))
                    .ToList(),
                qual);
        }
        List<Atalho> pc;
        bool lendoPC;
        void VerProgramasDoPC(int qual)
        {
            if (pc == null)
            {
                Abrir("pers_programas", "Adicionar um programa", "Lendo os programas deste PC…");
                if (lendoPC)
                    return;
                lendoPC = true;
                var t = new Thread(() =>
                                   {
                                       List<Atalho> l;
                                       try
                                       {
                                           l = Atalho.DoPC();
                                       }
                                       catch (Exception)
                                       {
                                           l = new List<Atalho>();
                                       }
                                       fundo.Dispatcher.BeginInvoke((Action)(() =>
                                                                             {
                                                                                 pc = l;
                                                                                 lendoPC = false;
                                                                                 if (sub == "pers_programas")
                                                                                     VerProgramasDoPC(0);
                                                                             }));
                                   }) { IsBackground = true };
                t.SetApartmentState(ApartmentState.STA);
                t.Start();
                return;
            }
            AbrirLista(
                "pers_programas", "Adicionar um programa",
                pc.Select(x => Chaveado(x.Nome, x.Alvo, "Janela", null, null, VerProgramasDoPC)).ToList(),
                qual);
        }

        // Lista comprida: seis por vez, e a pagina vira sozinha ao passar da ponta.
        const int POR = 6;
        List<Linha> cheia;
        int pag;
        int Onde()
        {
            return cheia == null ? lin : pag * POR + lin;
        }
        void AbrirLista(string s, string tit, List<Linha> l, int qual)
        {
            if (l.Count == 0)
            {
                Abrir(s, tit, "Nada para mostrar aqui.", L(null, "Voltar", null, () => Personalizar()));
                return;
            }
            qual = Math.Max(0, Math.Min(qual, l.Count - 1));
            pag = qual / POR;
            int n = (l.Count + POR - 1) / POR;
            Abrir(s, Idioma.T(tit) + (n > 1 ? "   " + (pag + 1) + " / " + n : ""), null,
                  l.Skip(pag * POR).Take(POR).ToArray());
            cheia = l;
            titLista = tit;
            lin = qual - pag * POR;
            Pintar();
            Dicas();
        }
        string titLista;
        bool AndarLista(int p)
        {
            if (cheia == null || cheia.Count <= POR)
                return false;
            int k = (Onde() + p + cheia.Count) % cheia.Count;
            Toque.Tocar("mover");
            if (k / POR == pag)
            {
                lin = k - pag * POR;
                Pintar();
                Dicas();
            }
            else
                AbrirLista(sub, titLista, cheia, k);
            return true;
        }

        // ---- FPS num canto. Janela comum, que nao recebe clique nem foco. Some em tela cheia exclusiva para
        // nao minimizar o jogo.
        void TrocarFps()
        {
            bm.Fps = !bm.Fps;
            fpsCalou = false;
            Gravar();
            if (sub != null)
                Pintar();
            if (!bm.Fps && fFps != null)
                fFps.Hide();
            Avisar(!bm.Fps ? "FPS na tela desligado"
                   : Permissao.Vale && Permissao.Estado(dir) != ""
                       ? "FPS na tela ligado"
                       : "Mostrando a placa. Para o FPS, ligue a medição no TelaJogos, em Meu PC",
                   true);
        }
        void PassoFps()
        {
            if (!bm.Fps || fpsCalou || aberto || Ocupado())
            {
                if (fFps != null && fFps.IsVisible)
                    fFps.Hide();
                return;
            }
            var naFrente = Janelas.GetForegroundWindow();
            if (Janelas.IsIconic(naFrente) || !(naFrente == jogoVisto || DoJogo(naFrente)))
            {
                if (fFps != null)
                    fFps.Hide();
                return;
            }
            jogoVisto = naFrente;
            if (TelaExclusiva())
            {
                if (fFps != null)
                    fFps.Hide();
                return;
            }
            if (fFps == null)
            {
                cFps.Background = new SolidColorBrush(Color.FromArgb(178, 22, 14, 12));
                tFps.Foreground = Calor.Creme;
                Por(tFps, 14, 8);
                cFps.Children.Add(tFps);
                fFps = new Faixa(cFps, true) { IsHitTestVisible = false };
                fpsAbriu = DateTime.Now;
            }
            if ((DateTime.Now - fpsAbriu).TotalSeconds < 4 && Janelas.IsWindow(jogoVisto) &&
                Janelas.IsIconic(jogoVisto))
            {
                fpsCalou = true;
                fFps.Hide();
                return;
            }
            Placa.Atualizar();
            tFps.Text = TextoFps(FpsAgora.Ouvir(), Placa.Leitura > 0 ? Placa.Uso : -1, Placa.Temp);
            tFps.Measure(new Size(900, 60));
            cFps.Width = Math.Ceiling(tFps.DesiredSize.Width) + 28;
            int w = GetSystemMetrics(0), a = GetSystemMetrics(1);
            double k = a / 1080.0;
            int l = (int)(cFps.Width * k), h = (int)(46 * k), m = (int)(18 * k);
            fFps.Em(bm.Canto % 2 == 0 ? m : w - l - m, bm.Canto < 2 ? m : a - h - m, l, h);
        }
        IntPtr jogoVisto;
        public static string TextoFps(double f, int uso, int temp)
        {
            var p = new List<string>();
            if (f > 0)
            {
                p.Add(Math.Round(f) + " FPS");
                p.Add((1000 / f).ToString("0.0", Idioma.Cultura) + " ms");
            }
            if (uso >= 0)
                p.Add("GPU " + uso + "%");
            if (temp > 0)
                p.Add(temp + " °C");
            return string.Join("   ", p.ToArray());
        }
    }
}
