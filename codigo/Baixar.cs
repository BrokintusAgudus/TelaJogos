﻿ // Pagina Baixar: abre as lojas da pessoa e entrega links ao navegador ou ao programa de torrent dela.
    // O app nao procura jogos, nao indica sites, nao baixa por conta propria e nao mexe no antivirus.
    using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

class Loja
{
    public string Nome, Protocolo, Biblioteca, Site;
    public bool Tem
    {
        get {
            using (var k = Registry.ClassesRoot.OpenSubKey(Protocolo)) return k != null
                && k.GetValue("URL Protocol") != null;
        }
    }
    // Icone do proprio programa da loja, quando instalada.
    public Image Icone()
    {
        try
        {
            using (var k = Registry.ClassesRoot.OpenSubKey(Protocolo + @"\shell\open\command"))
            {
                var m = Regex.Match(k == null ? "" : k.GetValue(null) as string ?? "",
                                    "^\"([^\"]+)\"|^(.+?\\.exe)", RegexOptions.IgnoreCase);
                var f = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
                if (File.Exists(f))
                    using (var i = System.Drawing.Icon.ExtractAssociatedIcon(f)) return i.ToBitmap();
            }
        }
        catch (Exception)
        {
        }
        return null; // sem icone: fica a letra
    }
    public static readonly Loja[] Todas = {
        new Loja { Nome = "Steam", Protocolo = "steam", Biblioteca = "steam://open/games",
                   Site = "https://store.steampowered.com/about/" },
        new Loja { Nome = "Epic Games", Protocolo = "com.epicgames.launcher",
                   Biblioteca = "com.epicgames.launcher://store/library",
                   Site = "https://store.epicgames.com/download" },
        new Loja { Nome = "Xbox", Protocolo = "msxbox", Biblioteca = "msxbox://",
                   Site = "https://www.xbox.com/apps/xbox-app-for-pc" },
        new Loja { Nome = "GOG", Protocolo = "goggalaxy", Biblioteca = "goggalaxy://",
                   Site = "https://www.gog.com/galaxy" },
        new Loja { Nome = "Battle.net", Protocolo = "battlenet", Biblioteca = "battlenet://",
                   Site = "https://www.blizzard.com/apps/battle.net/desktop" },
        new Loja { Nome = "Riot Games", Protocolo = "riotclient", Biblioteca = "riotclient://",
                   Site = "https://www.riotgames.com" },
        new Loja { Nome = "Ubisoft", Protocolo = "uplay", Biblioteca = "uplay://",
                   Site = "https://www.ubisoft.com/ubisoft-connect" },
        new Loja { Nome = "EA", Protocolo = "origin2", Biblioteca = "origin2://library/open",
                   Site = "https://www.ea.com/ea-app" }
    };
}

static class Torrent
{
    public const string SITE = "https://www.qbittorrent.org/download";
    static string ExeDe(string comando)
    {
        var m = Regex.Match(comando ?? "", "^\"([^\"]+)\"|^(\\S+)");
        return m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value;
    }
    // Programa de torrent da pessoa. O Stremio tambem aceita magnet, mas serve para video.
    public static string Programa()
    {
        foreach (var p in new[] { @"qBittorrent\qbittorrent.exe", @"Transmission\transmission-qt.exe",
                                  @"Deluge\deluge.exe", @"BiglyBT\BiglyBT.exe" })
            foreach (var r in new[] { Environment.SpecialFolder.ProgramFiles,
                                      Environment.SpecialFolder.ProgramFilesX86 })
            {
                var f = Path.Combine(Environment.GetFolderPath(r), p);
                if (File.Exists(f))
                    return f;
            }
        using (var k = Registry.ClassesRoot.OpenSubKey(@"magnet\shell\open\command"))
        {
            var f = ExeDe(k == null ? null : k.GetValue(null) as string);
            return File.Exists(f) && f.IndexOf("stremio", StringComparison.OrdinalIgnoreCase) < 0 ? f : null;
        }
    }
    // "torrent", "site" ou null. So aceita magnet, pagina da internet e arquivo .torrent que exista.
    public static string Tipo(string s)
    {
        s = (s ?? "").Trim().Trim('"');
        if (Regex.IsMatch(s, @"^magnet:\?\S*xt=urn:bt[im]h:[A-Za-z0-9]{32,}\S*$", RegexOptions.IgnoreCase) &&
            s.IndexOf('"') < 0)
            return "torrent";
        if (s.EndsWith(".torrent", StringComparison.OrdinalIgnoreCase) && s.IndexOf("://") < 0)
            return File.Exists(s) ? "torrent" : null;
        Uri u;
        return Uri.TryCreate(s, UriKind.Absolute, out u) && (u.Scheme == "https" || u.Scheme == "http") &&
                       u.Host.Contains(".")
                   ? "site"
                   : null;
    }
    public static string[] Testar(string pasta)
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
        var f = Path.Combine(pasta, "a b.torrent");
        File.WriteAllText(f, "x");
        ok("link: magnet, arquivo e site",
           Tipo("magnet:?xt=urn:btih:0123456789abcdef0123456789abcdef01234567&dn=Linux") == "torrent" &&
               Tipo("\"" + f + "\"") == "torrent" && Tipo(" https://exemplo.com/jogo ") == "site");
        ok("link: recusa o resto",
           new[] { "", null, "oi", "C:\\Windows\\notepad.exe", "file:///C:/x.exe", "javascript:1",
                   "magnet:?dn=x", "C:\\nao\\existe.torrent",
                   "magnet:?xt=urn:btih:0123456789abcdef0123456789abcdef01234567\" --x" }
               .All(x => Tipo(x) == null));
        ok("lojas: a Steam deste PC aparece", Loja.Todas[0].Tem);
        o.Add("lojas: " + string.Join(", ", Loja.Todas.Where(x => x.Tem).Select(x => x.Nome).ToArray()) +
              " | torrent: " + (Programa() ?? "nenhum"));
        return o.ToArray();
    }
}

class PaginaBaixar : Panel
{
    readonly Action<string> log;
    readonly Action adicionou;
    readonly TextBox link;
    readonly Label aviso;
    readonly Panel lojas;
    readonly Button bTor;
    public PaginaBaixar(Action<string> l, Action a)
    {
        log = l;
        adicionou = a;
        BackColor = Janela.Fundo;
        Size = new Size(944, 760);
        var texto = new Font("Segoe UI", 10);
        Controls.Add(new Label { Text = "Baixar jogos", Bounds = new Rectangle(32, 24, 600, 36),
                                 Font = new Font("Segoe UI Semibold", 18) });
        Controls.Add(Forma.Texto("Os jogos que você já tem na Steam e na Epic estão em Jogos > Para " +
                                 "baixar. Aqui ficam as lojas e os links.",
                                 new Rectangle(34, 62, 872, 22), texto, Janela.Claro));
        Controls.Add(Forma.Secao("Colar um link", 33, 112));
        var cx = new Cartao { Bounds = new Rectangle(36, 138, 602, 42), BackColor = Janela.Linha };
        link = new TextBox { Bounds = new Rectangle(14, 11, 574, 22),
                             BorderStyle = BorderStyle.None,
                             BackColor = Janela.Linha,
                             ForeColor = Color.FromArgb(255, 243, 226),
                             Font = new Font("Segoe UI", 10.5f),
                             AccessibleName = "Link da página, magnet ou torrent" };
        link.HandleCreated += (s, e) =>
            SendMessage(link.Handle, 0x1501, (IntPtr)1, Idioma.T("Link da página, magnet ou torrent"));
        link.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Baixar(link.Text);
            }
        };
        cx.Controls.Add(link);
        Controls.Add(cx);
        var b = (Bot)Janela.Botao("Baixar", new Rectangle(648, 138, 112, 42), Janela.Acento);
        b.Icone = "baixar";
        b.Font = new Font("Segoe UI Semibold", 10);
        b.Click += (s, e) => Baixar(link.Text);
        Controls.Add(b);
        var t = (Bot)Janela.Botao("Abrir .torrent", new Rectangle(770, 138, 138, 42), Janela.Cinza);
        t.Icone = "torrent";
        t.Font = new Font("Segoe UI", 9.75f);
        t.Click += (s, e) =>
        {
            using (var d = new System.Windows.Forms.OpenFileDialog {
                Filter = "Torrent|*.torrent"
            }) if (d.ShowDialog(this) == DialogResult.OK) Baixar(d.FileName);
        };
        Controls.Add(t);
        aviso = Forma.Texto("", new Rectangle(33, 192, 680, 22), new Font("Segoe UI", 9.75f), Janela.Claro);
        Controls.Add(aviso);
        bTor = Janela.Botao("Baixar o qBittorrent", new Rectangle(748, 188, 160, 32), Janela.Cinza);
        bTor.Font = new Font("Segoe UI", 9.25f);
        bTor.Click += (s, e) => Abrir(Torrent.SITE, null);
        Controls.Add(bTor);
        Controls.Add(Forma.Secao("Suas lojas", 33, 250));
        lojas = new Panel { Bounds = new Rectangle(36, 278, 872, 144) };
        Controls.Add(lojas);
        Controls.Add(Forma.Fio(36, 450, 872));
        Controls.Add(Forma.Texto("Adicionar um jogo que já está no PC", new Rectangle(33, 468, 640, 24),
                                 new Font("Segoe UI Semibold", 10.75f), Color.FromArgb(255, 243, 226)));
        Controls.Add(Forma.Texto(
            "Escolha o programa dele. Ele entra na lista e ganha turbo, tela certa e resumo da partida.",
            new Rectangle(33, 492, 680, 22), new Font("Segoe UI", 9.75f), Janela.Claro));
        var ad = (Bot)Janela.Botao("Escolher arquivo", new Rectangle(748, 472, 160, 38), Janela.Cinza);
        ad.Icone = "mais";
        ad.Font = new Font("Segoe UI", 9.75f);
        ad.Click += (s, e) => Adicionar();
        Controls.Add(ad);
        Controls.Add(Forma.Fio(36, 536, 872));
        Controls.Add(Forma.Texto("Jogos recompilados", new Rectangle(33, 554, 640, 24),
                                 new Font("Segoe UI Semibold", 10.75f), Color.FromArgb(255, 243, 226)));
        Controls.Add(
            Forma.Texto("Versões para PC feitas por fãs. Você precisa ter o arquivo original do jogo.",
                        new Rectangle(33, 578, 700, 22), new Font("Segoe UI", 9.75f), Janela.Claro));
        var rc = (Bot)Janela.Botao("Ver a lista", new Rectangle(748, 558, 160, 38), Janela.Cinza);
        rc.Font = new Font("Segoe UI", 9.75f);
        rc.Click += (s, e) =>
        {
            using (var j = new JanelaRecomp(Path.GetDirectoryName(Lojas.Manual), log, adicionou))
                j.ShowDialog(this);
        };
        Controls.Add(rc);
        Controls.Add(Forma.Fio(36, 622, 872));
        Controls.Add(Forma.Texto("Procurar jogos neste PC", new Rectangle(33, 640, 640, 24),
                                 new Font("Segoe UI Semibold", 10.75f), Color.FromArgb(255, 243, 226)));
        Controls.Add(Forma.Texto("Varre os discos e mostra os jogos das suas contas da Steam, Epic e GOG.",
                                 new Rectangle(33, 664, 700, 22), new Font("Segoe UI", 9.75f), Janela.Claro));
        var vr = (Bot)Janela.Botao("Procurar", new Rectangle(748, 644, 160, 38), Janela.Cinza);
        vr.Font = new Font("Segoe UI", 9.75f);
        vr.Click += (s, e) =>
        { using (var j = new JanelaVarrer(log, adicionou)) j.ShowDialog(this); };
        Controls.Add(vr);
        Atualizar();
    }
    [System.Runtime.InteropServices.DllImport("user32.dll",
                                              CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, string l);
    public void Atualizar()
    {
        var p = Torrent.Programa();
        bTor.Visible = p == null;
        aviso.ForeColor = Janela.Claro;
        aviso.Text =
            p == null ? "Para torrent, instale um programa como o qBittorrent, que é grátis e sem anúncios."
                      : "Torrents abrem no " + Path.GetFileNameWithoutExtension(p) +
                            ". Páginas abrem no navegador.";
        foreach (Control c in lojas.Controls.Cast<Control>().ToArray())
            c.Dispose();
        lojas.Controls.Clear();
        int i = 0;
        foreach (var x in Loja.Todas.OrderBy(x => x.Tem ? 0 : 1))
        {
            var l = x;
            bool tem = l.Tem;
            var c = new Cartao { Bounds = new Rectangle(i % 4 * 221, i / 4 * 76, 209, 64),
                                 BackColor = Janela.Linha,
                                 SeloCor = Janela.Cinza,
                                 Letra = l.Nome.Substring(0, 1),
                                 Selo = tem ? l.Icone() : null,
                                 Cursor = Cursors.Hand,
                                 AccessibleName = (tem ? "Abrir " : "Baixar ") + l.Nome };
            i++;
            c.Controls.Add(Forma.Texto(l.Nome, new Rectangle(64, 12, 140, 22),
                                       new Font("Segoe UI Semibold", 10.5f),
                                       tem ? Color.FromArgb(255, 243, 226) : Janela.Claro));
            c.Controls.Add(Forma.Texto(tem ? "Abrir" : "Instalar", new Rectangle(64, 33, 140, 20),
                                       new Font("Segoe UI", 9f), Janela.Claro));
            Action luz = () =>
            {
                bool em = c.ClientRectangle.Contains(c.PointToClient(Cursor.Position));
                c.BackColor = em ? Forma.Claro(Janela.Linha, 16) : Janela.Linha;
            };
            foreach (var z in c.Controls.Cast<Control>().Concat(new Control[] { c }).ToArray())
            {
                z.Click += (s, e) => Abrir(tem ? l.Biblioteca : l.Site, null);
                z.MouseEnter += (s, e) => luz();
                z.MouseLeave += (s, e) => luz();
            }
            lojas.Controls.Add(c);
        }
    }
    bool Abrir(string alvo, string arg)
    {
        try
        {
            Process.Start(new ProcessStartInfo(alvo, arg ?? "") { UseShellExecute = true });
            return true;
        }
        catch (Exception x)
        {
            log("ERRO ao abrir download: " + x.Message);
            Diz("Não consegui abrir: " + x.Message);
            return false;
        }
    }
    void Diz(string s)
    {
        aviso.ForeColor = Color.FromArgb(255, 243, 226);
        aviso.Text = s;
    }
    void Baixar(string s)
    {
        s = (s ?? "").Trim().Trim('"');
        var t = Torrent.Tipo(s);
        if (t == null)
        {
            Diz("Cole um link que comece com https:// ou magnet:, ou escolha um arquivo .torrent.");
            return;
        }
        if (t == "site")
        {
            if (Abrir(new Uri(s).AbsoluteUri, null))
            {
                link.Clear();
                Atualizar();
            }
            return;
        }
        var p = Torrent.Programa();
        if (p == null)
        {
            Diz("Falta um programa de torrent. Instale o qBittorrent e tente de novo.");
            bTor.Visible = true;
            return;
        }
        if (Abrir(p, "\"" + s + "\""))
        {
            link.Clear();
            Atualizar();
        }
    }
    void Adicionar()
    {
        using (var d = new System.Windows.Forms.OpenFileDialog {
            Filter = Idioma.T("Programa do jogo") + "|*.exe",
            Title = Idioma.T("Escolha o programa do jogo")
        }) if (d.ShowDialog(this) == DialogResult.OK)
        try
        {
            Lojas.Adicionar(d.FileName);
            log("Jogo adicionado: " + Path.GetFileName(d.FileName));
            adicionou();
        }
        catch (Exception x)
        {
            log("ERRO ao adicionar: " + x.Message);
            Diz("Não consegui adicionar: " + x.Message);
        }
    }
}
