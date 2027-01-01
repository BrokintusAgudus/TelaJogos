// Atualizar o app por dentro dele. Ve a versao nova na pagina publica do GitHub, baixa, confere a assinatura
// do arquivo e troca. Nunca troca sozinho: quem aperta e a pessoa. Se a versao nova nao abrir, a de antes
// volta.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

static class Atualiza
{
    public const int VERSAO = 108, PASSO = 0; // PASSO: melhorias em cima da VERSAO antes de
                                             // publicar, 1.8.0.1, 1.8.0.2...; volta a 0 na versao nova
    // VERSAO cresce de um em um; a pessoa ve 64 como 1.0, 65 como 1.1. A 77 foi uma correcao, 1.12.1.0, e a
    // 78 e a 1.13
    public static string Nome(int v)
    {
        int p = v == VERSAO ? PASSO : 0;
        return v < 64    ? v.ToString()
               : v == 77 ? "1.12.1." + p
                         : "1." + (v - (v > 77 ? 65 : 64)) + (p > 0 ? ".0." + p : "");
    }
    static int Conta(string s)
    {
        int v, p = 0;
        var q = s.Trim().Split('.');
        return int.TryParse(q[0], out v) && (q.Length < 2 || int.TryParse(q[1], out p)) ? v * 1000 + p
                                                                                        : int.MaxValue;
    }
    // O resumo vai junto com cada versao e nao tem limite de consultas. A outra pagina aceita so 60 por hora
    // em cada internet: fica de reserva.
    const string RESUMO = "https://github.com/BrokintusAgudus/TelaJogos/releases/latest/download/versao.json",
                 ONDE = "https://api.github.com/repos/BrokintusAgudus/TelaJogos/releases/latest",
                 DAQUI = "https://github.com/BrokintusAgudus/TelaJogos/releases/download/",
                 ANTIGO = "TelaJogos_antigo.exe";
    // O que mudou nesta versao, para mostrar uma vez depois de atualizar. Trocar junto com o numero.
    public static readonly string[] DESTA = {
        "O app analisa cada jogo e mostra o ano, o DirectX e o motor. Jogo antigo ganha um preparo próprio em Otimizar.",
        "O gerador de quadros usa primeiro o que já está no PC, até de outro jogo, e só baixa o que faltar.",
        "Raio-x do jogo, em Otimizar: recomendações pelo que o app mediu, como memória de vídeo cheia ou disco lento.",
        "Raio-x dos jogos, em Configurações, Desempenho: mostra quais engasgaram na última partida e o que fazer.",
        "Resposta rápida e Imagem bonita seguem o ritmo da sua tela, sem teto para monitores de 360 Hz ou mais.",
        "O Raio-x também mostra cada arquivo e cada ajuste que o app fez no jogo.",
        "Em jogos que usam o controle como teclado, aperte L3 + R3 para abrir o teclado e escrever dentro do jogo.",
        "Os botões do controle não digitam mais letras no jogo enquanto o menu ou o teclado está aberto.",
        "O menu do jogo não escurece mais sozinho um segundo depois de abrir.",
        "O menu não espera mais por um jogo engasgado, e uma travada do app agora fica anotada no registro.",
        "O resumo da partida avisa quando há algo a melhorar e mostra onde resolver."
    };
    static string Visto(string dir)
    {
        return Path.Combine(Mapa.Teste ?? dir, "visto.txt");
    }
    public static void Viu(string dir)
    {
        try
        {
            File.WriteAllText(Visto(dir), VERSAO + (PASSO > 0 ? "." + PASSO : ""));
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    // Quem acabou de instalar nao tem novidade: tudo e novo. So vale para quem ja usava o app.
    public static bool TemNovidade(string dir)
    {
        try
        {
            if (File.Exists(Visto(dir)))
                return Conta(File.ReadAllText(Visto(dir))) < VERSAO * 1000 + PASSO;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        if (File.Exists(Path.Combine(Mapa.Teste ?? dir, "verificado.txt")))
            return true;
        Viu(dir);
        return false;
    }
    public static bool Voltando(string dir)
    {
        return File.Exists(Path.Combine(dir, ANTIGO)) && TemNovidade(dir);
    }
    public class Nova
    {
        public int Versao;
        public string Link, Soma, Titulo;
        public long Tam;
        public string[] Notas = new string[0];
    }
    // "" = ainda nao olhou; olhando, igual, nova, baixando, pronta, trocando, erro
    public static volatile string Fase = "";
    public static volatile string Erro;
    public static volatile int Pct;
    public static volatile Nova Achada;

    public static Nova Ler(string json)
    {
        var o = new JavaScriptSerializer { MaxJsonLength = 4000000 }.DeserializeObject(json)
                    as Dictionary<string, object>;
        if (o == null)
            return null;
        Func<Dictionary<string, object>, string, string> s = (d, k) =>
        {
            object v;
            return d.TryGetValue(k, out v) && v != null ? v.ToString() : "";
        };
        int n;
        if (!int.TryParse(s(o, "tag_name").TrimStart('v', 'V'), out n))
            return null;
        object l;
        if (!o.TryGetValue("assets", out l) || !(l is object[]))
            return null;
        var a = ((object[])l)
                    .OfType<Dictionary<string, object>>()
                    .FirstOrDefault(x => s(x, "name") == "TelaJogos.exe");
        if (a == null)
            return null;
        var soma = s(a, "digest");
        long t;
        long.TryParse(s(a, "size"), out t);
        var nome = s(o, "name").Replace("TelaJogos", "").Trim();
        var r = new Nova { Versao = n,
                           Titulo = nome.Length > 0 && nome.Length < 12 &&
                                            nome.All(x => x == '.' || x >= '0' && x <= '9')
                                        ? nome
                                        : Nome(n),
                           Link = s(a, "browser_download_url"),
                           Soma = soma.StartsWith("sha256:") ? soma.Substring(7).ToLowerInvariant() : "",
                           Tam = t,
                           Notas = DasNotas(s(o, "body"), Idioma.Qual == "pt") };
        return Serve(r) ? r : null;
    }
    // So o arquivo da pagina oficial, com assinatura e tamanho de programa.
    public static bool Serve(Nova n)
    {
        return n.Link.StartsWith(DAQUI, StringComparison.Ordinal) && n.Link.EndsWith("/TelaJogos.exe") &&
               n.Link.IndexOf("..") < 0 && n.Soma.Length == 64 && n.Soma.All(c => Uri.IsHexDigit(c)) &&
               n.Tam > 100000 && n.Tam < 80000000;
    }
    // As novidades vem em dois blocos, **Portugues** e **English**.
    public static string[] DasNotas(string corpo, bool pt)
    {
        var ls = corpo.Replace("\r", "").Split('\n').Select(x => x.Trim()).ToList();
        int i = ls.FindIndex(x => x.StartsWith("**") && x.StartsWith("**Portug") == pt);
        if (i < 0)
            i = -1;
        return ls.Skip(i + 1)
            .TakeWhile(x => !x.StartsWith("**") && !x.StartsWith("SHA"))
            .Where(x => x.StartsWith("- "))
            .Select(x => x.Substring(2))
            .ToArray();
    }
    public static HttpWebRequest Pedir(string u)
    {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
        var p = (HttpWebRequest)WebRequest.Create(u);
        p.UserAgent = "TelaJogos";
        p.Timeout = p.ReadWriteTimeout = 15000;
        return p;
    }
    public static string Texto(string u)
    {
        using (var r = Pedir(u).GetResponse()) using (
            var l = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) return l.ReadToEnd();
    }
    // Respondeu que nao, ou nem respondeu: so no segundo caso a internet e suspeita.
    public static string Porque(bool respondeu)
    {
        return respondeu ? "O GitHub está ocupado. Tente daqui a pouco."
                         : "Sem resposta do GitHub. Confira a internet.";
    }
    static readonly object trava = new object();
    static void Fazer(Action f, Action fim)
    {
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                lock (trava)
                {
                    try
                    {
                        f();
                    }
                    catch (WebException e)
                    {
                        Fase = "erro";
                        Erro = Porque(e.Response != null);
                    }
                    catch (UnauthorizedAccessException)
                    {
                        Fase = "erro";
                        Erro = "Não consegui gravar na pasta do app.";
                    }
                    catch (IOException)
                    {
                        Fase = "erro";
                        Erro = "Não consegui gravar na pasta do app.";
                    }
                    catch (Exception)
                    {
                        Fase = "erro";
                        Erro = "Não consegui atualizar. Ficou como estava.";
                    }
                }
                if (fim != null)
                    fim();
            });
    }
    public static bool Ocupada
    {
        get {
            return Fase == "olhando" || Fase == "baixando" || Fase == "trocando";
        }
    }
    public static void Olhar(Action fim)
    {
        if (Ocupada)
            return;
        Fase = "olhando";
        Fazer(
            () =>
            {
                Nova n = null;
                try
                {
                    n = Ler(Texto(RESUMO));
                }
                catch (WebException)
                {
                }
                if (n == null)
                    n = Ler(Texto(ONDE));
                if (n == null)
                {
                    Fase = "erro";
                    Erro = "Não entendi a resposta do GitHub.";
                    return;
                }
                Achada = n;
                Fase = n.Versao > VERSAO ? "nova" : "igual";
            },
            fim);
    }
    public static string Novo(string dir)
    {
        return Path.Combine(dir, "TelaJogos_novo.exe");
    }
    public static void Baixar(string dir, Action anda, Action fim)
    {
        var n = Achada;
        if (n == null || Ocupada)
            return;
        Pct = 0;
        Fase = "baixando";
        Fazer(
            () =>
            {
                var tmp = Path.Combine(dir, "TelaJogos_baixando.tmp");
                try
                {
                    using (var r = Pedir(n.Link).GetResponse())
                    {
                        if (r.ResponseUri.Scheme != "https")
                            throw new InvalidDataException();
                        using (var e = r.GetResponseStream()) using (var s = File.Create(tmp))
                        {
                            var b = new byte[65536];
                            long t = 0;
                            int q;
                            while ((q = e.Read(b, 0, b.Length)) > 0)
                            {
                                t += q;
                                if (t > n.Tam)
                                    throw new InvalidDataException();
                                s.Write(b, 0, q);
                                int p = (int)(100 * t / n.Tam);
                                if (p != Pct)
                                {
                                    Pct = p;
                                    if (anda != null)
                                        anda();
                                }
                            }
                        }
                    }
                    if (!Confere(tmp, n))
                    {
                        Fase = "erro";
                        Erro = "O arquivo chegou diferente do original. Não instalei.";
                        return;
                    }
                    File.Delete(Novo(dir));
                    File.Move(tmp, Novo(dir));
                    Fase = "pronta";
                }
                finally
                {
                    try
                    {
                        File.Delete(tmp);
                    }
                    catch (IOException)
                    {
                    }
                }
            },
            fim);
    }
    public static bool Confere(string arq, Nova n)
    {
        var i = new FileInfo(arq);
        if (!i.Exists || i.Length != n.Tam)
            return false;
        using (var f = File.OpenRead(arq))
        {
            if (f.ReadByte() != 'M' || f.ReadByte() != 'Z')
                return false;
            f.Position = 0;
            using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(f))
                    .Replace("-", "")
                    .ToLowerInvariant() == n.Soma;
        }
    }

    // O programa aberto nao pode ser apagado, mas pode mudar de nome: ele vira o antigo e fica de ajudante
    // ate o novo abrir.
    public static bool Trocar(string dir, string exe, bool console)
    {
        var velho = Path.Combine(dir, ANTIGO);
        var n = Achada;
        if (n == null || !Confere(Novo(dir), n))
        {
            Fase = "erro";
            Erro = "O arquivo chegou diferente do original. Não instalei.";
            return false;
        }
        try
        {
            Fase = "trocando";
            File.Delete(velho);
            File.Move(exe, velho);
            try
            {
                File.Move(Novo(dir), exe);
            }
            catch (Exception)
            {
                File.Move(velho, exe);
                throw;
            }
            try
            {
                Process.Start(new ProcessStartInfo(
                    velho, "--trocar " + Process.GetCurrentProcess().Id + " \"" + exe + "\"" +
                               (console ? " console" : "")) { UseShellExecute = false });
            }
            catch (Exception)
            {
                File.Move(exe, Novo(dir));
                File.Move(velho, exe);
                throw;
            }
            return true;
        }
        catch (Exception)
        {
            Fase = "erro";
            Erro = "Não consegui gravar na pasta do app.";
            return false;
        }
    }
    static bool Vivo()
    {
        Mutex m;
        if (!Mutex.TryOpenExisting("TelaJogos_unico", out m))
            return false;
        m.Dispose();
        return true;
    }
    // O ajudante: espera o app sair, abre o novo e confere. Nao abriu, desfaz.
    public static int Ajudar(string[] a, Action<string> log)
    {
        int pid;
        if (a.Length < 3 || !int.TryParse(a[1], out pid))
            return 1;
        var exe = a[2];
        var eu = Application.ExecutablePath;
        try
        {
            using (var p = Process.GetProcessById(pid)) if (!p.WaitForExit(10000)) p.Kill();
        }
        catch (ArgumentException)
        {
        }
        catch (InvalidOperationException)
        {
        }
        for (int i = 0; i < 20 && Vivo(); i++)
            Thread.Sleep(200);
        var nome = Path.GetFileNameWithoutExtension(exe);
        foreach (var p in Process.GetProcessesByName(nome))
            using (p)
            try
            {
                if (!p.WaitForExit(1500))
                    p.Kill();
            }
            catch (Exception)
            {
            } // o console e o menu usam o arquivo de antes
        var arg = "--minimizado" + (a.Length > 3 && a[3] == "console" ? " --volta-console" : "");
        if (Abriu(exe, arg) || Vivo())
        {
            log("App atualizado");
            return 0;
        }
        log("ERRO: a versao nova nao abriu, voltei para a de antes");
        try
        {
            var ruim = exe + ".ruim";
            File.Delete(ruim);
            File.Move(exe, ruim);
            File.Copy(eu, exe);
            File.Delete(ruim);
        }
        catch (Exception e)
        {
            log("ERRO ao voltar a versao: " + e.Message);
        }
        Abriu(exe, arg);
        return 2;
    }
    static bool Abriu(string exe, string arg)
    {
        try
        {
            using (var p = Process.Start(new ProcessStartInfo(
                       exe, arg) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) }))
            {
                for (int i = 0; i < 60; i++)
                {
                    if (p.WaitForExit(250))
                        return Vivo();
                    if (i >= 16 && Vivo())
                        return true;
                }
                return Vivo();
            }
        }
        catch (Exception)
        {
            return false;
        }
    } // aberto por 4 segundos ou mais
    public static void Limpar(string dir)
    {
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                var v = Path.Combine(dir, ANTIGO);
                for (int i = 0; i < 6 && File.Exists(v); i++)
                {
                    Thread.Sleep(10000);
                    try
                    {
                        File.Delete(v);
                    }
                    catch (IOException)
                    {
                    }
                    catch (UnauthorizedAccessException)
                    {
                    }
                }
            });
    }

    // Uma olhada por dia, so para avisar. Desligada, o app nao fala com o GitHub sozinho.
    static string Arq(string dir)
    {
        return Path.Combine(Mapa.Teste ?? dir, "atualizar.txt");
    }
    static string[] Lido(string dir)
    {
        try
        {
            if (File.Exists(Arq(dir)))
            {
                var p = File.ReadAllText(Arq(dir)).Split('\t');
                if (p.Length == 3)
                    return p;
            }
        }
        catch (IOException)
        {
        }
        return new[] { "sim", "", "0" };
    }
    static void Por(string dir, string[] p)
    {
        try
        {
            File.WriteAllText(Arq(dir), string.Join("\t", p));
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    public static bool Avisa(string dir)
    {
        return Lido(dir)[0] != "nao";
    }
    public static void PorAvisa(string dir, bool v)
    {
        var p = Lido(dir);
        p[0] = v ? "sim" : "nao";
        Por(dir, p);
    }
    public static bool Hora(string dir, DateTime agora)
    {
        var p = Lido(dir);
        return p[0] != "nao" && p[1] != agora.ToString("yyyy-MM-dd");
    }
    public static void Olhou(string dir, DateTime agora)
    {
        var p = Lido(dir);
        p[1] = agora.ToString("yyyy-MM-dd");
        Por(dir, p);
    }
    public static bool Sabida(string dir)
    {
        int v;
        var p = Lido(dir);
        return p[0] != "nao" && int.TryParse(p[2], out v) && v > VERSAO;
    }
    public static bool PrimeiraVez(string dir, int versao)
    {
        var p = Lido(dir);
        if (p[2] == versao.ToString())
            return false;
        p[2] = versao.ToString();
        Por(dir, p);
        return true;
    }

    public static string Frase()
    {
        switch (Fase)
        {
        case "olhando":
            return Idioma.T("Procurando...");
        case "igual":
            return Idioma.T("Você já tem a versão mais nova");
        case "nova":
            return string.Format(Idioma.T("Atualizar para a versão {0}"), Achada.Titulo);
        case "baixando":
            return string.Format(Idioma.T("Baixando: {0}%"), Pct);
        case "pronta":
            return Idioma.T("Pronta. Aperte para instalar");
        case "trocando":
            return Idioma.T("Instalando...");
        case "erro":
            return Idioma.T(Erro ?? "");
        }
        return Idioma.T("Procurar atualização");
    }

    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> r = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + n;
        var soma = new string('a', 64);
        Func<string, string, string, string> js = (tag, link, dig) =>
            "{\"tag_name\":\"" + tag +
            ("\",\"body\":\"**Português**\\n- Um\\n- Dois\\n\\n**English**\\n- One\\n\\nSHA-256: " +
             "x\",\"assets\":[{\"name\":\"outro.zip\",\"size\":1},{\"name\":\"TelaJogos.exe\",\"size\":" +
             "1383936,\"digest\":\"") +
            dig + "\",\"browser_download_url\":\"" + link + "\"}]}";
        var bom = Ler(js("v99", DAQUI + "v99/TelaJogos.exe", "sha256:" + soma));
        yield return r("atualizar: le versao, tamanho e assinatura",
                       bom != null && bom.Versao == 99 && bom.Tam == 1383936 && bom.Soma == soma);
        yield return r("atualizar: recusa outro endereco, sem assinatura ou resposta estranha",
                       Ler(js("v99", "https://github.com/outro/TelaJogos/releases/download/v99/TelaJogos.exe",
                              "sha256:" + soma)) == null &&
                           Ler(js("v99", DAQUI + "../../x/TelaJogos.exe", "sha256:" + soma)) == null &&
                           Ler(js("v99", DAQUI + "v99/TelaJogos.exe", "")) == null &&
                           Ler(js("beta", DAQUI + "v99/TelaJogos.exe", "sha256:" + soma)) == null &&
                           Ler("[]") == null);
        var c = "**Português**\r\n- Um\r\n- Dois\r\n\r\n**English**\r\n- One\r\n\r\nSHA-256: x";
        yield return r("atualizar: novidades no idioma certo",
                       string.Join("|", DasNotas(c, true)) == "Um|Dois" &&
                           string.Join("|", DasNotas(c, false)) == "One");
        var a = Path.Combine(pasta, "atualiza_teste.exe");
        File.WriteAllBytes(a, Encoding.ASCII.GetBytes("MZabc"));
        string h;
        using (var s = SHA256.Create()) h =
            BitConverter.ToString(s.ComputeHash(File.ReadAllBytes(a))).Replace("-", "").ToLowerInvariant();
        bool ok = Confere(a, new Nova { Tam = 5, Soma = h }),
             mal =
                 Confere(a, new Nova { Tam = 5, Soma = soma }) || Confere(a, new Nova { Tam = 6, Soma = h });
        File.Delete(a);
        yield return r("atualizar: arquivo trocado no caminho nao instala", ok && !mal);
        yield return r(
            "atualizar: a pessoa ve 1.0, 1.1 e 1.10",
            Nome(63) == "63" && Nome(64) == "1.0" && Nome(65) == "1.1" && Nome(74) == "1.10" &&
                Nome(76) == "1.12" && Nome(77).StartsWith("1.12.1.") && Nome(78).StartsWith("1.13") &&
                bom.Titulo == Nome(99) &&
                Ler(js("v99\",\"name\":\"TelaJogos 1.40.2.0", DAQUI + "v99/TelaJogos.exe", "sha256:" + soma))
                        .Titulo == "1.40.2.0");
        yield return r("atualizar: GitHub ocupado nao culpa a internet",
                       Porque(true).IndexOf("internet") < 0 && Porque(false).IndexOf("internet") > 0);
        var t = Mapa.Teste;
        Mapa.Teste = pasta;
        File.Delete(Arq(pasta));
        var d = new DateTime(2026, 1, 2);
        bool v0 = Hora(pasta, d);
        Olhou(pasta, d);
        bool v1 = Hora(pasta, d), v2 = Hora(pasta, d.AddDays(1)), v3 = PrimeiraVez(pasta, 99),
             v4 = PrimeiraVez(pasta, 99);
        PorAvisa(pasta, false);
        bool v5 = Hora(pasta, d.AddDays(2));
        File.Delete(Arq(pasta));
        Mapa.Teste = t;
        yield return r("atualizar: olha uma vez por dia, avisa uma vez por versao e da para desligar",
                       v0 && !v1 && v2 && v3 && !v4 && !v5);
    }
}

// As novidades de uma versao: antes de atualizar (com a pergunta) e na primeira vez que a nova abre.
class JanelaNovas : Form
{
    public JanelaNovas(int versao, string[] notas, bool pergunta)
    {
        Text = "TelaJogos";
        BackColor = Janela.Fundo;
        ForeColor = System.Drawing.Color.White;
        Font = new System.Drawing.Font("Segoe UI", 10.5f);
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowIcon = false;
        StartPosition = FormStartPosition.CenterParent;
        int y = 66;
        Controls.Add(
            new Label { Text = string.Format(Idioma.T("Novidades da versão {0}"), Atualiza.Nome(versao)),
                        Bounds = new System.Drawing.Rectangle(20, 18, 440, 36),
                        Font = new System.Drawing.Font("Segoe UI Semibold", 15) });
        foreach (var n in notas.Take(10))
        {
            var t = "\u2022  " + Idioma.T(n);
            int h =
                TextRenderer.MeasureText(t, Font, new System.Drawing.Size(415, 0), TextFormatFlags.WordBreak)
                    .Height +
                4;
            Controls.Add(new Label { Text = t, Bounds = new System.Drawing.Rectangle(21, y, 440, h),
                                     ForeColor = System.Drawing.Color.FromArgb(225, 211, 193),
                                     UseMnemonic = false });
            y += h + 7;
        }
        y += 10;
        var ok = Janela.Botao(pergunta ? "Atualizar agora" : "Continuar",
                              new System.Drawing.Rectangle(20, y, 215, 40), Janela.Acento);
        ok.DialogResult = DialogResult.OK;
        Controls.Add(ok);
        AcceptButton = CancelButton = ok;
        if (pergunta)
        {
            var no = Janela.Botao("Agora não", new System.Drawing.Rectangle(245, y, 215, 40), Janela.Cinza);
            no.DialogResult = DialogResult.Cancel;
            Controls.Add(no);
            CancelButton = no;
        }
        ClientSize = new System.Drawing.Size(480, y + 60);
    }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Janela.BarraEscura(Handle);
    }
}

partial class Janela
{
    void MostrarNovas()
    {
        if (!Atualiza.TemNovidade(dir))
            return;
        Atualiza.Viu(dir);
        using (var q = new JanelaNovas(Atualiza.VERSAO, Atualiza.DESTA, false)) q.ShowDialog(this);
    }
    // ---- Botao em Ajustes e no icone ao lado do relogio
    Button bNova;
    Button bAlto;
    void MostraNova()
    {
        if (bAlto != null)
        {
            bool tem = Atualiza.Fase == "nova" || Atualiza.Fase == "pronta";
            bAlto.BackColor = tem ? Acento : Lateral;
            bAlto.Enabled = !Atualiza.Ocupada;
        }
        if (bNova == null)
            return;
        bNova.Text = Atualiza.Frase();
        bNova.Enabled = !Atualiza.Ocupada;
    }
    void NaJanela(Action f)
    {
        try
        {
            BeginInvoke(f);
        }
        catch (InvalidOperationException)
        {
        }
    }
    void Atualizar()
    {
        if (Atualiza.Fase == "nova")
        {
            using (var q = new JanelaNovas(Atualiza.Achada.Versao, Atualiza.Achada.Notas,
                                           true)) if (q.ShowDialog(this) != DialogResult.OK) return;
        }
        if (Atualiza.Fase == "nova")
            Atualiza.Baixar(dir, () => NaJanela(MostraNova),
                            () => NaJanela(() =>
                                           {
                                               MostraNova();
                                               if (Atualiza.Fase == "pronta")
                                                   Instalar(false);
                                           }));
        else if (Atualiza.Fase == "pronta")
            Instalar(false);
        else
            Atualiza.Olhar(() => NaJanela(MostraNova));
        MostraNova();
    }
    // Com jogo aberto, espera: a troca fecha o app.
    void Instalar(bool console)
    {
        if (jogando)
        {
            Avisar("Atualização pronta", "Feche o jogo para instalar.", ToolTipIcon.Info);
            return;
        }
        if (!Atualiza.Trocar(dir, Application.ExecutablePath, console))
        {
            motor.Log("ERRO ao atualizar: " + Atualiza.Erro);
            MostraNova();
            return;
        }
        motor.Log("Atualizando para a versao " + Atualiza.Achada.Versao);
        if (NoConsole())
            try
            {
                this.console.CloseMainWindow();
            }
            catch (InvalidOperationException)
            {
            }
        sair = true;
        icone.Visible = false;
        Application.Exit();
    }
    DateTime olhouNova = DateTime.Now; // um minuto depois de abrir, e de hora em hora ve se ja e outro dia
    void VerNova()
    {
        if ((DateTime.Now - olhouNova).TotalMinutes < 1)
            return;
        olhouNova = DateTime.Now.AddHours(1);
        if (jogando || Atualiza.Ocupada || !Atualiza.Hora(dir, DateTime.Now))
            return;
        Atualiza.Olhou(dir, DateTime.Now);
        Atualiza.Olhar(() => NaJanela(() =>
                                      {
                                          MostraNova();
                                          if (Atualiza.Fase == "nova" &&
                                              Atualiza.PrimeiraVez(dir, Atualiza.Achada.Versao))
                                          {
                                              motor.Log("Versao nova no GitHub: " + Atualiza.Achada.Versao);
                                              if (!NoConsole())
                                                  Avisar("Saiu uma versão nova do TelaJogos",
                                                         "Abra Ajustes para atualizar.", ToolTipIcon.Info);
                                          }
                                          if (Atualiza.Fase == "erro")
                                              Atualiza.Fase = "";
                                      }));
    }
    // Pedido do modo console: ele ja baixou e conferiu; aqui baixa de novo so se faltar.
    void InstalarDoConsole()
    {
        Atualiza.Olhar(() =>
                       {
                           if (Atualiza.Fase != "nova")
                           {
                               NaJanela(MostraNova);
                               return;
                           }
                           if (File.Exists(Atualiza.Novo(dir)) &&
                               Atualiza.Confere(Atualiza.Novo(dir), Atualiza.Achada))
                           {
                               NaJanela(() => Instalar(true));
                               return;
                           }
                           Atualiza.Baixar(dir, null,
                                           () => NaJanela(() =>
                                                          {
                                                              MostraNova();
                                                              if (Atualiza.Fase == "pronta")
                                                                  Instalar(true);
                                                          }));
                       });
    }
    public void VoltaConsole()
    {
        var t = new System.Windows.Forms.Timer { Interval = 1500 };
        t.Tick += (s, e) =>
        {
            if (abertosAntes == null)
                return;
            t.Dispose();
            AbrirConsole();
        };
        t.Start();
    }
}

partial class Inicio
{
    // ---- Configuracoes > Sistema
    Ajuste DaNova()
    {
        Ajuste a;
        a = new Ajuste { Nome = "Atualizar o app",
                         Sub = () =>
                             Atualiza.Fase == "" || Atualiza.Fase == "erro"
                                 ? string.Format(Idioma.T("Versão {0}. Aperte para procurar uma nova"),
                                                 Atualiza.Nome(Atualiza.VERSAO))
                                 : Atualiza.Frase(),
                         Abre = () =>
                         {
                             SairApps();
                             VerNova();
                         } };
        return a;
    }
    void Mandar(Action v)
    {
        Atualiza.Fase = "trocando";
        if (!Pedido.Mandar(dir, "atualizar"))
        {
            Atualiza.Fase = "erro";
            Atualiza.Erro = "O app ao lado do relógio não respondeu. Abra o TelaJogos e tente de novo.";
        }
        v();
    }
}
