// Quando algo da errado: anota o erro, volta sozinho e ajuda a pessoa a contar o problema no GitHub.
// Nada e enviado: a pessoa ve o texto inteiro, copia e publica se quiser. Nomes de usuario, pastas e redes
// saem do texto.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

static class Problema
{
    const string PAGINA = "https://github.com/BrokintusAgudus/TelaJogos/issues/new";
    const int TETO = 60000;
    static string Arq(string dir)
    {
        return Path.Combine(dir, "erros.txt");
    }
    public static void Anotar(string dir, string onde, string erro)
    {
        try
        {
            var f = Arq(dir);
            var t = File.Exists(f) ? File.ReadAllText(f) : "";
            if (t.Length > TETO)
                t = t.Substring(t.Length - TETO / 2);
            File.WriteAllText(f,
                              t + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\t" + onde + "\t" +
                                  Regex.Replace(erro ?? "", @"\s*\r?\n\s*", " | ") + "\r\n",
                              Encoding.UTF8);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    // Volta sozinho so uma vez a cada 10 minutos: se cair logo ao abrir, nao fica abrindo e caindo.
    public static bool PodeVoltar(string[] linhas, DateTime agora)
    {
        return !linhas.Any(l =>
                           {
                               var p = l.Split('\t');
                               DateTime d;
                               return p.Length > 2 && p[1] == "caiu" &&
                                      DateTime.TryParseExact(
                                          p[0], "yyyy-MM-dd HH:mm:ss",
                                          System.Globalization.CultureInfo.InvariantCulture,
                                          System.Globalization.DateTimeStyles.None, out d) &&
                                      agora - d < TimeSpan.FromMinutes(10) && agora >= d;
                           });
    }
    public static void Vigiar(string dir)
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (s, e) =>
            Anotar(dir, "janela", e.Exception.ToString()); // um botao que falha nao derruba o resto
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            bool volta = false;
            try
            {
                volta = PodeVoltar(File.Exists(Arq(dir)) ? File.ReadAllLines(Arq(dir)) : new string[0],
                                   DateTime.Now);
            }
            catch (IOException)
            {
            }
            Anotar(dir, "caiu", e.ExceptionObject + "");
            if (volta)
                try
                {
                    Process.Start(new ProcessStartInfo(
                        "cmd.exe",
                        "/c timeout /t 3 /nobreak >nul & start \"\" \"" + Application.ExecutablePath +
                            "\" --minimizado --volta-console") { CreateNoWindow = true,
                                                                   UseShellExecute = false,
                                                                   WindowStyle = ProcessWindowStyle.Hidden });
                }
                catch (Exception)
                {
                }
            Environment.Exit(1);
        };
    }

    // Tira do texto o que e da pessoa.
    public static string Limpar(string t, string usuario, string pc)
    {
        t = Regex.Replace(Regex.Replace(t ?? "", @"\bhttps?://\S+", "…"), @"(?<![\w:\\])\\\\[^\s|]+", "…");
        t = Regex.Replace(t, @"(?i)[a-z]:\\(?:[^\\/:*?""<>|\r\n\t]+\\)*", @"…\"); // so o nome do arquivo fica
        t = Regex.Replace(t, @"[\w.+-]+@[\w-]+\.[\w.-]+", "…");
        t = Regex.Replace(t, @"\b(?:\d{1,3}\.){3}\d{1,3}\b", "…");
        t = Regex.Replace(t, @"\b7656\d{13}\b", "…");
        foreach (var n in new[] { usuario, pc })
            if ((n ?? "").Length > 2)
                t = Regex.Replace(t, @"(?<!\w)" + Regex.Escape(n) + @"(?!\w)", "…", RegexOptions.IgnoreCase);
        return t;
    }
    static string Janelas()
    {
        using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
        {
            if (k == null)
                return "?";
            int b;
            int.TryParse(k.GetValue("CurrentBuildNumber") + "", out b);
            return (b >= 22000 ? "Windows 11 " : "Windows 10 ") + k.GetValue("DisplayVersion") + " (" + b +
                   "." + k.GetValue("UBR") + ")";
        }
    }
    static string Driver()
    {
        try
        {
            using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e" +
                                                            @"968-e325-11ce-bfc1-08002be10318}")) return k ==
                    null
                ? ""
                : string.Join("; ", k.GetSubKeyNames()
                                        .Where(x => Regex.IsMatch(x, @"^\d{4}$"))
                                        .Select(x =>
                                                {
                                                    try
                                                    {
                                                        using (var p = k.OpenSubKey(x)) return p.GetValue(
                                                            "DriverDesc") +
                                                            " " + p.GetValue("DriverVersion");
                                                    }
                                                    catch (System.Security.SecurityException)
                                                    {
                                                        return "";
                                                    }
                                                })
                                        .Where(x => x.Trim() != "")
                                        .Distinct());
        }
        catch (System.Security.SecurityException)
        {
            return "";
        }
    }
    public static string Juntar(string dir)
    {
        var s = new StringBuilder();
        var m = Maquina.Atual;
        s.AppendLine(Janelas());
        s.AppendLine(m.Processador + " · " + m.RamGB + " GB RAM · " + m.VideoGB.ToString("0.#") + " GB VRAM");
        s.AppendLine(Driver());
        s.AppendLine(
            "Telas: " +
            string.Join(", ", Screen.AllScreens.Select(x => Verifica.Tamanho(x.DeviceName)).ToArray()));
        try
        {
            var f = Path.Combine(dir, "efeitos.txt");
            s.AppendLine("Efeitos: " +
                         (File.Exists(f) ? File.ReadAllText(f).Trim().Replace("\t", " ") : "auto"));
        }
        catch (IOException)
        {
        }
        var l = new List<string>();
        try
        {
            if (File.Exists(Arq(dir)))
                l.AddRange(
                    File.ReadAllLines(Arq(dir)).Reverse().Take(4).Reverse().Select(x => Corta(x, 900)));
            var r = Path.Combine(dir, "registro.txt");
            if (File.Exists(r))
                l.AddRange(
                    Juntas(File.ReadLines(r)
                               .Where(x => Regex.IsMatch(x, @"\b(ERRO|AVISO|Efeitos leves|Tempos \(ms\))"))
                               .Reverse(),
                           12)
                        .Select(x => Corta(x, 400)));
        }
        catch (IOException)
        {
        }
        if (l.Count > 0)
        {
            s.AppendLine();
            foreach (var x in l)
                s.AppendLine(x);
        }
        return "TelaJogos " + Atualiza.Nome(Atualiza.VERSAO) + " · " + Idioma.Qual + "\r\n" +
               Limpar(s.ToString(), Environment.UserName, Environment.MachineName)
                   .Trim(); // a versao fica fora da limpeza: 1.8.0.1 parece um endereco de internet
    }
    // A mesma mensagem repetida vira uma linha so, com a contagem. Recebe da mais nova para a mais velha.
    public static List<string> Juntas(IEnumerable<string> l, int n)
    {
        return l.Take(4000)
            .GroupBy(x => Regex.Replace(x, @"^\S+ \S+ ", ""))
            .Take(n)
            .Reverse()
            .Select(g => g.First() + (g.Count() > 1 ? " (" + g.Count() + "x)" : ""))
            .ToList();
    }
    static string Corta(string s, int n)
    {
        return s.Length > n ? s.Substring(0, n) + "…" : s;
    }
    public static void Abrir()
    {
        try
        {
            Process.Start(new ProcessStartInfo(PAGINA) { UseShellExecute = true });
        }
        catch (Exception)
        {
        }
    }

    public static List<string> Testar(Func<string, bool, string> ok, string pasta)
    {
        var r = new List<string>();
        var t = Limpar(@"ERRO em C:\Users\Fulano\AppData\x y\jogo.exe por fulano@mail.com 192.168.0.12 no " +
                       @"PC-SALA 76561198000000001 \\servidor\pasta https://a.b/c?d Fulano fim",
                       "Fulano", "PC-SALA");
        r.Add(ok("problema: nada da pessoa sai no texto",
                 !Regex.IsMatch(t, "(?i)fulano|users|appdata|mail|192|sala|7656|servidor|a\\.b") &&
                     t.Contains("ERRO em …") && t.EndsWith("fim")));
        var a = DateTime.Now;
        Func<double, string, string> l = (min, q) =>
            a.AddMinutes(-min).ToString("yyyy-MM-dd HH:mm:ss") + "\t" + q + "\terro";
        r.Add(ok("problema: volta sozinho uma vez, sem ficar caindo",
                 PodeVoltar(new string[0], a) &&
                     PodeVoltar(new[] { l(30, "caiu"), l(1, "janela"), "lixo" }, a) &&
                     !PodeVoltar(new[] { l(2, "caiu") }, a)));
        for (int i = 0; i < 90; i++)
            Anotar(pasta, "janela", new string('x', 1000) + "\r\n  fim " + i);
        var f = new FileInfo(Arq(pasta));
        r.Add(ok("problema: o arquivo de erros nao cresce sem fim",
                 f.Length < TETO + 4000 && File.ReadAllLines(f.FullName).Last().EndsWith("| fim 89")));
        f.Delete();
        r.Add(ok("problema: mensagem repetida vira uma linha",
                 string.Join("|", Juntas(new[] { "27/12 10:03:00 ERRO b", "27/12 10:02:00 ERRO a",
                                                 "27/12 10:01:00 ERRO b" },
                                         12)) == "27/12 10:02:00 ERRO a|27/12 10:03:00 ERRO b (2x)"));
        var j = Juntar(pasta);
        r.Add(ok("problema: junta os dados do PC",
                 j.StartsWith("TelaJogos 1.") && j.Contains("Windows 1") &&
                     j.IndexOf(Environment.UserName, StringComparison.OrdinalIgnoreCase) < 0));
        return r;
    }
}

class JanelaProblema : Form
{
    public JanelaProblema(string dir)
    {
        Text = "TelaJogos";
        BackColor = Janela.Fundo;
        ForeColor = Color.FromArgb(255, 243, 226);
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowIcon = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(620, 470);
        Controls.Add(new Label { Text = Idioma.T("Contar um problema"),
                                 Bounds = new Rectangle(20, 18, 580, 34),
                                 Font = new Font("Segoe UI Semibold", 15) });
        Controls.Add(new Label {
            Text = Idioma.T(
                "Estes dados ajudam a achar a causa. Não têm o seu nome nem as suas pastas. Copie, cole na " +
                "página que abrir e conte o que aconteceu. A página pede uma conta do GitHub."),
            Bounds = new Rectangle(21, 56, 578, 62), ForeColor = Color.FromArgb(190, 176, 158)
        });
        var c = new Panel { Bounds = new Rectangle(23, 124, 574, 270), BackColor = Janela.Linha,
                            Padding = new Padding(12, 10, 4, 10) };
        var t = new TextBox { Multiline = true,
                              ReadOnly = true,
                              Dock = DockStyle.Fill,
                              BorderStyle = BorderStyle.None,
                              BackColor = Janela.Linha,
                              ForeColor = Color.FromArgb(225, 211, 193),
                              Font = new Font("Consolas", 9.5f),
                              Text = Problema.Juntar(dir),
                              TabStop = false,
                              AccessibleName = "Dados do problema" };
        if (TextRenderer
                .MeasureText(t.Text, t.Font, new Size(540, 0),
                             TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl)
                .Height > 246)
            t.ScrollBars = ScrollBars.Vertical;
        c.Controls.Add(t);
        Controls.Add(c);
        var ok = Janela.Botao("Copiar e abrir a página", new Rectangle(23, 412, 280, 40), Janela.Acento);
        ok.Click += (s, e) =>
        {
            try
            {
                Clipboard.SetText(t.Text);
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                return;
            }
            Problema.Abrir();
            Close();
        };
        var no = Janela.Botao("Fechar", new Rectangle(317, 412, 280, 40), Janela.Cinza);
        no.DialogResult = DialogResult.Cancel;
        Controls.Add(ok);
        Controls.Add(no);
        CancelButton = no;
        Shown += (s, e) =>
        {
            t.Select(0, 0);
            ok.Focus();
        };
    }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Janela.BarraEscura(Handle);
    }
}
