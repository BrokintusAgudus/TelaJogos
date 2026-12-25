// Pagina Baixar: abre as lojas da pessoa e entrega links ao navegador ou ao programa de torrent dela.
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

class Loja {
  public string Nome, Protocolo, Biblioteca, Site; public Color Cor;
  public bool Tem { get { using (var k = Registry.ClassesRoot.OpenSubKey(Protocolo)) return k != null && k.GetValue("URL Protocol") != null; } }
  // Icone do proprio programa da loja, quando instalada.
  public Image Icone() {
    try { using (var k = Registry.ClassesRoot.OpenSubKey(Protocolo + @"\shell\open\command")) { var m = Regex.Match(k == null ? "" : k.GetValue(null) as string ?? "", "^\"([^\"]+)\"|^(.+?\\.exe)", RegexOptions.IgnoreCase); var f = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value; if (File.Exists(f)) using (var i = System.Drawing.Icon.ExtractAssociatedIcon(f)) return i.ToBitmap(); } } catch (Exception) { } return null; // sem icone: fica a letra
  }
  public static readonly Loja[] Todas = {
    new Loja { Nome = "Steam", Protocolo = "steam", Biblioteca = "steam://open/games", Site = "https://store.steampowered.com/about/", Cor = Color.FromArgb(38, 92, 140) },
    new Loja { Nome = "Epic Games", Protocolo = "com.epicgames.launcher", Biblioteca = "com.epicgames.launcher://store/library", Site = "https://store.epicgames.com/download", Cor = Color.FromArgb(86, 86, 96) },
    new Loja { Nome = "Xbox", Protocolo = "msxbox", Biblioteca = "msxbox://", Site = "https://www.xbox.com/apps/xbox-app-for-pc", Cor = Color.FromArgb(24, 112, 48) },
    new Loja { Nome = "GOG", Protocolo = "goggalaxy", Biblioteca = "goggalaxy://", Site = "https://www.gog.com/galaxy", Cor = Color.FromArgb(112, 52, 150) },
    new Loja { Nome = "Battle.net", Protocolo = "battlenet", Biblioteca = "battlenet://", Site = "https://www.blizzard.com/apps/battle.net/desktop", Cor = Color.FromArgb(20, 92, 176) },
    new Loja { Nome = "Riot Games", Protocolo = "riotclient", Biblioteca = "riotclient://", Site = "https://www.riotgames.com", Cor = Color.FromArgb(176, 36, 44) },
    new Loja { Nome = "Ubisoft", Protocolo = "uplay", Biblioteca = "uplay://", Site = "https://www.ubisoft.com/ubisoft-connect", Cor = Color.FromArgb(40, 76, 190) },
    new Loja { Nome = "EA", Protocolo = "origin2", Biblioteca = "origin2://library/open", Site = "https://www.ea.com/ea-app", Cor = Color.FromArgb(196, 66, 52) } };
}

static class Torrent {
  public const string SITE = "https://www.qbittorrent.org/download";
  static string ExeDe(string comando) { var m = Regex.Match(comando ?? "", "^\"([^\"]+)\"|^(\\S+)"); return m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value; }
  // Programa de torrent da pessoa. O Stremio tambem aceita magnet, mas serve para video.
  public static string Programa() {
    foreach (var p in new[] { @"qBittorrent\qbittorrent.exe", @"Transmission\transmission-qt.exe", @"Deluge\deluge.exe", @"BiglyBT\BiglyBT.exe" }) foreach (var r in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }) { var f = Path.Combine(Environment.GetFolderPath(r), p); if (File.Exists(f)) return f; }
    using (var k = Registry.ClassesRoot.OpenSubKey(@"magnet\shell\open\command")) { var f = ExeDe(k == null ? null : k.GetValue(null) as string); return File.Exists(f) && f.IndexOf("stremio", StringComparison.OrdinalIgnoreCase) < 0 ? f : null; }
  }
  // "torrent", "site" ou null. So aceita magnet, pagina da internet e arquivo .torrent que exista.
  public static string Tipo(string s) {
    s = (s ?? "").Trim().Trim('"'); if (Regex.IsMatch(s, @"^magnet:\?\S*xt=urn:bt[im]h:[A-Za-z0-9]{32,}\S*$", RegexOptions.IgnoreCase) && s.IndexOf('"') < 0) return "torrent";
    if (s.EndsWith(".torrent", StringComparison.OrdinalIgnoreCase) && s.IndexOf("://") < 0) return File.Exists(s) ? "torrent" : null;
    Uri u; return Uri.TryCreate(s, UriKind.Absolute, out u) && (u.Scheme == "https" || u.Scheme == "http") && u.Host.Contains(".") ? "site" : null;
  }
  public static string[] Testar(string pasta) {
    var o = new List<string>(); Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n); var f = Path.Combine(pasta, "a b.torrent"); File.WriteAllText(f, "x");
    ok("link: magnet, arquivo e site", Tipo("magnet:?xt=urn:btih:0123456789abcdef0123456789abcdef01234567&dn=Linux") == "torrent" && Tipo("\"" + f + "\"") == "torrent" && Tipo(" https://exemplo.com/jogo ") == "site");
    ok("link: recusa o resto", new[] { "", null, "oi", "C:\\Windows\\notepad.exe", "file:///C:/x.exe", "javascript:1", "magnet:?dn=x", "C:\\nao\\existe.torrent", "magnet:?xt=urn:btih:0123456789abcdef0123456789abcdef01234567\" --x" }.All(x => Tipo(x) == null));
    ok("lojas: a Steam deste PC aparece", Loja.Todas[0].Tem); o.Add("lojas: " + string.Join(", ", Loja.Todas.Where(x => x.Tem).Select(x => x.Nome).ToArray()) + " | torrent: " + (Programa() ?? "nenhum")); return o.ToArray();
  }
}

class PaginaBaixar : Panel {
  readonly Action<string> log; readonly Action adicionou; readonly TextBox link; readonly Label aviso; readonly Panel lojas; readonly Button bTor;
  public PaginaBaixar(Action<string> l, Action a) {
    log = l; adicionou = a; BackColor = Janela.Fundo; Size = new Size(1092, 760);
    Controls.Add(new Label { Text = "Baixar jogos", Bounds = new Rectangle(30, 22, 600, 44), Font = new Font("Segoe UI Semibold", 22) });
    Controls.Add(new Label { Text = "Os jogos que você já tem na Steam e na Epic estão em Jogos > Para baixar. Aqui ficam as lojas e os links.", Bounds = new Rectangle(32, 68, 900, 22), ForeColor = Janela.Claro });
    var c = new Cartao { Bounds = new Rectangle(32, 110, 1028, 132), BackColor = Janela.Linha }; c.Controls.Add(new Label { Text = "Link ou torrent", Bounds = new Rectangle(18, 14, 400, 24), Font = new Font("Segoe UI Semibold", 11.5f) });
    var cx = new Cartao { Bounds = new Rectangle(18, 46, 720, 40), BackColor = Janela.Fundo }; link = new TextBox { Bounds = new Rectangle(12, 10, 696, 24), BorderStyle = BorderStyle.None, BackColor = Janela.Fundo, ForeColor = Color.White, Font = new Font("Segoe UI", 11) }; link.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Baixar(link.Text); } }; cx.Controls.Add(link); c.Controls.Add(cx);
    var b = Janela.Botao("Baixar", new Rectangle(750, 46, 120, 40), Janela.Acento); b.Click += (s, e) => Baixar(link.Text); c.Controls.Add(b);
    var t = Janela.Botao("Abrir .torrent", new Rectangle(880, 46, 130, 40), Janela.Cinza); t.Click += (s, e) => { using (var d = new System.Windows.Forms.OpenFileDialog { Filter = "Torrent|*.torrent" }) if (d.ShowDialog(this) == DialogResult.OK) Baixar(d.FileName); }; c.Controls.Add(t);
    aviso = new Label { Bounds = new Rectangle(18, 96, 600, 24), ForeColor = Janela.Claro, Font = new Font("Segoe UI", 9.5f), AutoEllipsis = true }; c.Controls.Add(aviso); bTor = Janela.Botao("Baixar o qBittorrent", new Rectangle(850, 94, 160, 30), Janela.Cinza); bTor.Font = new Font("Segoe UI", 9f); bTor.Click += (s, e) => Abrir(Torrent.SITE, null); c.Controls.Add(bTor); Controls.Add(c);
    Controls.Add(new Label { Text = "Suas lojas", Bounds = new Rectangle(32, 262, 400, 26), Font = new Font("Segoe UI Semibold", 12.5f) }); lojas = new Panel { Bounds = new Rectangle(32, 300, 1028, 150) }; Controls.Add(lojas);
    var j = new Cartao { Bounds = new Rectangle(32, 482, 1028, 84), BackColor = Janela.Linha }; j.Controls.Add(new Label { Text = "Já tem o jogo no PC?", Bounds = new Rectangle(18, 14, 560, 24), Font = new Font("Segoe UI Semibold", 11.5f) }); j.Controls.Add(new Label { Text = "Escolha o programa dele. Ele entra na lista e ganha turbo, tela certa e resumo da partida.", Bounds = new Rectangle(18, 42, 620, 24), ForeColor = Janela.Claro, Font = new Font("Segoe UI", 9.5f) });
    var ad = Janela.Botao("Adicionar jogo", new Rectangle(860, 22, 150, 40), Janela.Acento); ad.Click += (s, e) => Adicionar(); j.Controls.Add(ad); Controls.Add(j); Atualizar();
  }
  public void Atualizar() {
    var p = Torrent.Programa(); bTor.Visible = p == null; aviso.ForeColor = Janela.Claro; aviso.Text = p == null ? "Para torrent, instale um programa como o qBittorrent, que é grátis e sem anúncios." : "Torrents abrem no " + Path.GetFileNameWithoutExtension(p) + ". Páginas abrem no navegador.";
    foreach (Control c in lojas.Controls.Cast<Control>().ToArray()) c.Dispose(); lojas.Controls.Clear(); int i = 0;
    foreach (var x in Loja.Todas.OrderBy(x => x.Tem ? 0 : 1)) {
      var l = x; bool tem = l.Tem; var c = new Cartao { Bounds = new Rectangle(i % 4 * 261, i / 4 * 80, 245, 68), BackColor = Janela.Linha, SeloCor = tem ? l.Cor : Janela.Cinza, Letra = l.Nome.Substring(0, 1), Selo = tem ? l.Icone() : null, Cursor = Cursors.Hand, AccessibleName = (tem ? "Abrir " : "Baixar ") + l.Nome }; i++;
      c.Controls.Add(Forma.Texto(l.Nome, new Rectangle(66, 13, 170, 22), new Font("Segoe UI Semibold", 10.5f), tem ? Color.White : Janela.Claro)); c.Controls.Add(Forma.Texto(tem ? "Abrir" : "Instalar", new Rectangle(66, 35, 170, 20), new Font("Segoe UI", 9f), Janela.Claro));
      Action luz = () => { bool em = c.ClientRectangle.Contains(c.PointToClient(Cursor.Position)); c.BackColor = em ? Forma.Claro(Janela.Linha, 16) : Janela.Linha; }; foreach (var z in c.Controls.Cast<Control>().Concat(new Control[] { c }).ToArray()) { z.Click += (s, e) => Abrir(tem ? l.Biblioteca : l.Site, null); z.MouseEnter += (s, e) => luz(); z.MouseLeave += (s, e) => luz(); } lojas.Controls.Add(c);
    }
  }
  bool Abrir(string alvo, string arg) { try { Process.Start(new ProcessStartInfo(alvo, arg ?? "") { UseShellExecute = true }); return true; } catch (Exception x) { log("ERRO ao abrir download: " + x.Message); Diz("Não consegui abrir: " + x.Message); return false; } }
  void Diz(string s) { aviso.ForeColor = Color.FromArgb(255, 178, 84); aviso.Text = s; }
  void Baixar(string s) {
    s = (s ?? "").Trim().Trim('"'); var t = Torrent.Tipo(s); if (t == null) { Diz("Cole um link que comece com https:// ou magnet:, ou escolha um arquivo .torrent."); return; }
    if (t == "site") { if (Abrir(new Uri(s).AbsoluteUri, null)) { link.Clear(); Atualizar(); } return; }
    var p = Torrent.Programa(); if (p == null) { Diz("Falta um programa de torrent. Instale o qBittorrent e tente de novo."); bTor.Visible = true; return; } if (Abrir(p, "\"" + s + "\"")) { link.Clear(); Atualizar(); }
  }
  void Adicionar() {
    using (var d = new System.Windows.Forms.OpenFileDialog { Filter = "Programa do jogo|*.exe", Title = "Escolha o programa do jogo" }) if (d.ShowDialog(this) == DialogResult.OK) try { Lojas.Adicionar(d.FileName); log("Jogo adicionado: " + Path.GetFileName(d.FileName)); adicionou(); } catch (Exception x) { log("ERRO ao adicionar: " + x.Message); Diz("Não consegui adicionar: " + x.Message); }
  }
}
