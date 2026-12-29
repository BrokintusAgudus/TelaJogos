// Timer para suspender ou desligar, jogos parados que ocupam disco e a conferencia de "ligar de longe".
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

// O timer fica num arquivo: a janela conta, o modo console so mostra.
class Cronometro
{
    public static readonly int[] Tempos = { 30, 60, 90, 120, 180 };
    public string Fim = "";
    public DateTime Ate;
    bool avisou;
    public bool Ligada
    {
        get {
            return Fim != "";
        }
    }
    static string Arq(string dir)
    {
        return Path.Combine(dir, "timer.txt");
    }
    public static int Proximo(int m, int passo = 1)
    {
        int i = Math.Max(0, Array.IndexOf(Tempos, m));
        return Tempos[(i + passo + Tempos.Length) % Tempos.Length];
    }
    public static string Tempo(int m)
    {
        return m < 60 ? m + " min" : m % 60 == 0 ? m / 60 + " h" : m / 60 + " h " + m % 60 + " min";
    }
    public string Falta(DateTime agora)
    {
        return "Faltam " + Tempo(Math.Max(1, (int)Math.Ceiling((Ate - agora).TotalMinutes)));
    }
    public string Frase(DateTime agora)
    {
        return (Fim == "desligar" ? "Desliga às " : "Suspende às ") + Ate.ToString("HH:mm") + "  ·  " +
               Falta(agora);
    }
    // Pedido de fora do combinado nao liga timer nenhum.
    public bool Comecar(string dir, string fim, int minutos, DateTime agora)
    {
        if (fim != "desligar" && fim != "suspender" || minutos < 1 || minutos > 720)
            return false;
        Fim = fim;
        Ate = agora.AddMinutes(minutos);
        avisou = minutos <= 6;
        Gravar(dir);
        return true;
    }
    public void Parar(string dir)
    {
        Fim = "";
        Gravar(dir);
    }
    void Gravar(string dir)
    {
        try
        {
            if (Fim == "")
                File.Delete(Arq(dir));
            else
                File.WriteAllText(Arq(dir), Fim + "\t" + Ate.ToString("o", CultureInfo.InvariantCulture));
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    public static Cronometro Ler(string dir, DateTime agora)
    {
        var c = new Cronometro();
        try
        {
            if (!File.Exists(Arq(dir)))
                return c;
            var p = File.ReadAllText(Arq(dir)).Split('\t');
            DateTime d;
            if (p.Length == 2 && (p[0] == "desligar" || p[0] == "suspender") &&
                DateTime.TryParse(p[1], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out d) &&
                d > agora)
            {
                c.Fim = p[0];
                c.Ate = d;
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return c;
    }
    // 0 = nada, 1 = faltam 5 minutos, 2 = acabou, 3 = passou da hora com o PC dormindo: esquece, para nao
    // desligar na cara de quem acabou de voltar.
    public int Passo(DateTime agora)
    {
        if (!Ligada)
            return 0;
        var f = Ate - agora;
        if (f.TotalMinutes < -2)
            return 3;
        if (f.TotalSeconds <= 0)
            return 2;
        if (!avisou && f.TotalMinutes <= 5)
        {
            avisou = true;
            return 1;
        }
        return 0;
    }

    public static IEnumerable<string> Testar(string pasta)
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
        var t = new DateTime(2026, 12, 25, 23, 30, 0);
        var c = new Cronometro();
        ok("timer: recusa pedido estranho", !c.Comecar(pasta, "formatar", 30, t) &&
                                                !c.Comecar(pasta, "desligar", 0, t) &&
                                                !c.Comecar(pasta, "desligar", 9999, t) && !c.Ligada);
        ok("timer: comeca e fica guardado", c.Comecar(pasta, "desligar", 90, t) &&
                                                Ler(pasta, t).Fim == "desligar" &&
                                                Ler(pasta, t).Ate == t.AddMinutes(90));
        ok("timer: passa da meia-noite", c.Frase(t) == "Desliga às 01:00  ·  Faltam 1 h 30 min");
        ok("timer: avisa uma vez, 5 minutos antes", c.Passo(t.AddMinutes(84)) == 0 &&
                                                        c.Passo(t.AddMinutes(85)) == 1 &&
                                                        c.Passo(t.AddMinutes(86)) == 0);
        ok("timer: acaba na hora", c.Passo(t.AddMinutes(90)) == 2);
        ok("timer: PC dormiu e passou da hora, esquece",
           c.Passo(t.AddMinutes(95)) == 3 && !Ler(pasta, t.AddMinutes(95)).Ligada);
        c.Parar(pasta);
        ok("timer: cancelar apaga", !c.Ligada && c.Passo(t.AddMinutes(90)) == 0 && !Ler(pasta, t).Ligada);
        File.WriteAllText(Arq(pasta), "desligar\tlixo");
        ok("timer: arquivo estragado nao desliga nada", !Ler(pasta, t).Ligada);
        File.Delete(Arq(pasta));
        ok("timer: tempos em volta", Proximo(30) == 60 && Proximo(180) == 30 && Proximo(30, -1) == 180 &&
                                         Tempo(120) == "2 h" && Tempo(45) == "45 min");
        return o;
    }
}

// Um jogo da Steam no disco. As datas sao as da propria Steam.
class NoDisco
{
    public const int DIAS = 90;
    public string Id, Nome, Disco;
    public long Bytes;
    public DateTime Jogado, Mexido; // MinValue = nunca
    public bool Parado(DateTime agora)
    {
        var u = Jogado > Mexido || Jogado != DateTime.MinValue ? Jogado : Mexido;
        return (agora - u).TotalDays >= DIAS && (Jogado != DateTime.MinValue || Mexido != DateTime.MinValue);
    }
    public static string Tam(long b)
    {
        double g = b / 1073741824.0;
        return g >= 10 ? g.ToString("0") + " GB" : g >= 1 ? g.ToString("0.0") + " GB" : b / 1048576 + " MB";
    }
    public string Quando(DateTime agora)
    {
        if (Jogado == DateTime.MinValue)
            return "Nunca aberto pela Steam";
        int d = (int)(agora.Date - Jogado.Date).TotalDays;
        return d <= 0    ? "Aberto hoje"
               : d == 1  ? "Aberto ontem"
               : d < 60  ? "Aberto há " + d + " dias"
               : d < 730 ? "Aberto há " + d / 30 + " meses"
                         : "Aberto há " + d / 365 + " anos";
    }
    public static NoDisco Ler(string t, string disco)
    {
        Func<string, string> v = k =>
            Regex.Match(t, "\"" + k + "\"\\s+\"([^\"]*)\"", RegexOptions.IgnoreCase).Groups[1].Value;
        Func<string, DateTime> q = k =>
        {
            long s;
            return long.TryParse(v(k), out s) && s > 0
                       ? new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(s).ToLocalTime()
                       : DateTime.MinValue;
        };
        long b;
        int f;
        long.TryParse(v("SizeOnDisk"), out b);
        int.TryParse(v("StateFlags"), out f);
        if (!Regex.IsMatch(v("appid"), @"^\d+$") || v("name") == "" || v("appid") == "228980" ||
            (f & 4) == 0 || b <= 0)
            return null; // 228980 = pecas comuns da Steam
        return new NoDisco { Id = v("appid"), Nome = v("name"),         Disco = disco,
                             Bytes = b,       Jogado = q("LastPlayed"), Mexido = q("LastUpdated") };
    }
    public static List<NoDisco> Todos()
    {
        var r = new List<NoDisco>();
        foreach (var p in Programa.Bibliotecas())
            try
            {
                foreach (var f in Directory.GetFiles(p, "appmanifest_*.acf"))
                {
                    var j = Ler(File.ReadAllText(f), Path.GetPathRoot(Path.GetFullPath(p)).TrimEnd('\\'));
                    if (j != null && !r.Any(x => x.Id == j.Id))
                        r.Add(j);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        return r.OrderByDescending(x => x.Bytes).ToList();
    }
    static double Livre(string disco)
    {
        try
        {
            var d = new DriveInfo(disco);
            return (double)d.AvailableFreeSpace / d.TotalSize;
        }
        catch (Exception)
        {
            return 1;
        }
    }
    public static Ponto Conferir(List<NoDisco> l, DateTime agora, Func<string, double> livre)
    {
        var p = l.Where(x => x.Parado(agora)).ToList();
        long s = p.Sum(x => x.Bytes);
        bool mal = p.GroupBy(x => x.Disco).Any(g => livre(g.Key) < 0.12 && g.Sum(x => x.Bytes) > 10L << 30);
        return new Ponto { Id = "parados",
                           Nome = "Jogos no disco",
                           Nivel = mal ? 1 : 0,
                           Texto = l.Count == 0   ? "Nenhum jogo da Steam instalado"
                                   : p.Count == 0 ? Tam(l.Sum(x => x.Bytes)) + " em " + l.Count +
                                                        " jogos da Steam, nenhum parado"
                                                  : Tam(s) + " em " + p.Count +
                                                        (p.Count == 1 ? " jogo sem abrir há 3 meses"
                                                                      : " jogos sem abrir há 3 meses"),
                           Link = l.Count == 0 ? null : "app:disco",
                           Botao = "Ver" };
    }
    public static Ponto Conferir()
    {
        return Conferir(Todos(), DateTime.Now, Livre);
    }

    public static IEnumerable<string> Testar()
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
        var t = new DateTime(2026, 12, 25);
        Func<string, long, DateTime, int, string> acf = (n, b, d, f) =>
            "\"AppState\"\n{\n\"appid\"\t\"" + (n == "Pecas" ? "228980" : "42") + "\"\n\"name\"\t\"" + n +
            "\"\n\"StateFlags\"\t\"" + f + "\"\n\"LastUpdated\"\t\"1700000000\"\n\"LastPlayed\"\t\"" +
            (d == DateTime.MinValue ? 0
                                    : (long)(d.ToUniversalTime() - new DateTime(1970, 1, 1)).TotalSeconds) +
            "\"\n\"SizeOnDisk\"\t\"" + b + "\"\n}";
        var velho = Ler(acf("Velho", 50L << 30, t.AddDays(-200), 4), "D:");
        var novo = Ler(acf("Novo", 20L << 30, t.AddDays(-3), 4), "D:");
        var nunca = Ler(acf("Nunca", 5L << 30, DateTime.MinValue, 4), "C:");
        ok("disco: le tamanho e data da Steam", velho != null && velho.Bytes == 50L << 30 &&
                                                    velho.Jogado.Date == t.AddDays(-200) &&
                                                    Tam(velho.Bytes) == "50 GB");
        ok("disco: separa os parados", velho.Parado(t) && !novo.Parado(t) && nunca.Parado(t));
        ok("disco: datas por extenso", velho.Quando(t) == "Aberto há 6 meses" &&
                                           novo.Quando(t) == "Aberto há 3 dias" &&
                                           nunca.Quando(t) == "Nunca aberto pela Steam");
        ok("disco: ignora pecas da Steam e jogo pela metade",
           Ler(acf("Pecas", 9, t, 4), "C:") == null && Ler(acf("Meio", 9L << 30, t, 1026), "C:") == null);
        var l = new List<NoDisco> { velho, novo, nunca };
        var p = Conferir(l, t, x => 0.5);
        ok("disco: com espaco sobrando so informa",
           p.Nivel == 0 && p.Texto == "55 GB em 2 jogos sem abrir há 3 meses");
        ok("disco: quase cheio pede atencao", Conferir(l, t, x => x == "D:" ? 0.05 : 0.5).Nivel == 1 &&
                                                  Conferir(l, t, x => x == "C:" ? 0.05 : 0.5).Nivel == 0);
        ok("disco: sem jogos nao abre nada", Conferir(new List<NoDisco>(), t, x => 1).Link == null);
        return o;
    }
}

// So le. Nada aqui muda o Windows nem grava no adaptador do controle.
class Longe
{
    [DllImport("powrprof.dll")]
    static extern bool GetPwrCapabilities(byte[] b);
    public class Linha
    {
        public int Estado;
        public string Nome, Texto, Botao, Abrir;
    } // 0 = certo, 1 = falta, 2 = so informa
    public bool S3, Achou, Magico, Armada, Rapida, Xbox, XboxArmado, Sony, Dongle, DongleCerto, JaAcordou;
    public bool? Desligado;
    public string Placa = "", Mac = "", Difusao = "", Marca = "";
    static string Rodar(string arq, string args)
    {
        using (var p = Process.Start(new ProcessStartInfo(arq, args) { UseShellExecute = false,
                                                                       CreateNoWindow = true,
                                                                       RedirectStandardOutput = true }))
        {
            var s = p.StandardOutput.ReadToEnd();
            p.WaitForExit(4000);
            return s;
        }
    }
    // A Inicializacao Rapida so vale com o arquivo de hibernacao no lugar: sem ele a chave do Windows
    // continua em 1, mas nao faz nada.
    static bool Vale(object chave, bool hibernacao)
    {
        return 1.Equals(chave) && hibernacao;
    }
    static string Todos(IPAddress ip, IPAddress mascara)
    {
        byte[] a = ip.GetAddressBytes(), m = mascara.GetAddressBytes();
        return new IPAddress(a.Select((x, i) => (byte)(x | ~m[i])).ToArray()).ToString();
    } // endereco que fala com a rede toda
    // O Windows anota quem acordou o PC da suspensao. Olha as ultimas vezes.
    static bool PelaRede(string placa)
    {
        try
        {
            var q = new EventLogQuery(
                "System", PathType.LogName,
                "*[System[Provider[@Name='Microsoft-Windows-Power-Troubleshooter'] and EventID=1]]") {
                ReverseDirection = true
            };
            using (var l = new EventLogReader(q)) for (int i = 0; i < 20; i++) using (var e = l.ReadEvent())
            {
                if (e == null)
                    return false;
                if (FoiARede(e.ToXml(), placa))
                    return true;
            }
        }
        catch (Exception)
        {
        }
        return false;
    }
    static bool FoiARede(string xml, string placa)
    {
        var m = Regex.Match(xml, "<Data Name='WakeSourceText'>([^<]*)</Data>");
        return placa != "" && m.Success &&
               WebUtility.HtmlDecode(m.Groups[1].Value).IndexOf(placa, StringComparison.OrdinalIgnoreCase) >=
                   0;
    }
    // Cada marca de placa-mae da um nome para as mesmas opcoes.
    static string Bios(string marca)
    {
        marca = marca.ToUpperInvariant();
        if (marca.Contains("ASROCK"))
            return "O app não consegue ver. Ligue \"PCIE Devices Power On\" e desligue \"Deep Sleep\"";
        if (marca.Contains("ASUS"))
            return "O app não consegue ver. Ligue \"Power On By PCI-E\" e desligue \"ErP Ready\"";
        if (marca.Contains("MICRO-STAR") || marca.Contains("MSI"))
            return "O app não consegue ver. Ligue \"Resume By PCI-E Device\" e desligue \"ErP Ready\"";
        if (marca.Contains("GIGABYTE"))
            return "O app não consegue ver. Ligue \"Wake on LAN\" e desligue \"ErP\"";
        return "O app não consegue ver. Procure \"Wake on LAN\" ou \"PCI-E Power On\" e desligue \"ErP\"";
    }
    public static Longe Ver()
    {
        var r = new Longe();
        var b = new byte[256];
        try
        {
            r.S3 = GetPwrCapabilities(b) && b[5] != 0;
        }
        catch (Exception)
        {
        }
        string acordam = "";
        try
        {
            acordam = Rodar("powercfg.exe", "/devicequery wake_armed");
        }
        catch (Exception)
        {
        }
        r.Rapida = Vale(
            Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Power",
                              "HiberbootEnabled", 0),
            b[8] != 0);
        r.Marca = Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\BIOS",
                                    "BaseBoardManufacturer", "") as string ??
                  "";
        try
        {
            using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e" +
                                                            @"972-e325-11ce-bfc1-08002be10318}")) foreach (
                var n in NetworkInterface.GetAllNetworkInterfaces().Where(
                    x => x.NetworkInterfaceType == NetworkInterfaceType.Ethernet &&
                         x.OperationalStatus ==
                             OperationalStatus
                                 .Up)) foreach (var s in k.GetSubKeyNames()
                                                    .Where(x => Regex.IsMatch(
                                                               x, @"^\d{4}$"))) using (var c =
                                                                                           k.OpenSubKey(s))
            {
                if (r.Achou ||
                    !string.Equals(c.GetValue("NetCfgInstanceId") as string, n.Id,
                                   StringComparison.OrdinalIgnoreCase) ||
                    (Convert.ToInt32(c.GetValue("Characteristics") ?? 0) & 4) == 0 ||
                    n.Description.Contains("Xbox"))
                    continue; // 4 = placa de verdade
                r.Achou = true;
                r.Placa = n.Description;
                r.Mac = string.Join(
                    "-", n.GetPhysicalAddress().GetAddressBytes().Select(x => x.ToString("X2")).ToArray());
                r.Magico = (c.GetValue("*WakeOnMagicPacket") as string) == "1";
                var s5 = c.GetValue("S5WakeOnLan") as string;
                r.Desligado = s5 == null ? (bool?)null : s5 == "1";
                r.Armada = acordam.IndexOf(n.Description, StringComparison.OrdinalIgnoreCase) >= 0;
                foreach (var u in n.GetIPProperties()
                             .UnicastAddresses
                             .Where(x => x.Address.AddressFamily == AddressFamily.InterNetwork &&
                                         x.IPv4Mask != null)
                             .Take(1))
                    r.Difusao = Todos(u.Address, u.IPv4Mask);
                r.JaAcordou = PelaRede(r.Placa);
            }
        }
        catch (Exception)
        {
        }
        try
        {
            using (var q = new ManagementObjectSearcher(
                       "SELECT Name,DeviceID FROM Win32_PnPEntity WHERE DeviceID LIKE 'USB%VID_054C%' OR " +
                       "DeviceID LIKE 'USB%VID_045E%'")) foreach (ManagementObject o in q.Get()) using (o)
            {
                string id = (o["DeviceID"] as string ?? "").ToUpperInvariant(),
                       nome = o["Name"] as string ?? "";
                if (Regex.IsMatch(id, "PID_(02E6|02FE|02F9|091E)"))
                {
                    r.Xbox = true;
                    r.XboxArmado |=
                        nome != "" && acordam.IndexOf(nome, StringComparison.OrdinalIgnoreCase) >= 0;
                }
                if (Regex.IsMatch(id, "PID_(0CE6|0DF2)"))
                {
                    r.Sony = true;
                    if (id.Contains("&MI_05"))
                        r.Dongle = true;
                }
            }
        }
        catch (Exception)
        {
        }
        if (r.Dongle)
            foreach (var pid in new[] { "0CE6", "0DF2" })
                try
                {
                    using (
                        var k = Registry.LocalMachine.OpenSubKey(
                            @"SYSTEM\CurrentControlSet\Enum\USB\VID_054C&PID_" + pid +
                            "&MI_00")) if (k !=
                                             null) foreach (var s in k
                                                                .GetSubKeyNames()) using (var c =
                                                                                              k.OpenSubKey(
                                                                                                  s +
                                                                                                  (@"\Devic" +
                                                                                                   @"e " +
                                                                                                   @"Parame" +
                                                                                                   @"ter" +
                                                                                                   @"s"))) if (c !=
                                                                                                                   null &&
                                                                                                               1.Equals(
                                                                                                                   c.GetValue(
                                                                                                                       "SelectiveSuspendEnabled")))
                        r.DongleCerto = true;
                }
                catch (Exception)
                {
                }
        return r;
    }
    public List<Linha> Controle()
    {
        var l = new List<Linha>();
        l.Add(new Linha {
            Nome = "Suspensão do PC", Estado = S3 ? 0 : 1,
            Texto = S3 ? "Tem a suspensão que acorda pelo USB (S3)"
                       : "Este PC só tem a suspensão moderna (S0): a DS5Dongle não consegue acordá-lo"
        });
        l.Add(new Linha { Nome = "Adaptador sem fio Xbox",
                          Estado = !Xbox        ? 2
                                   : XboxArmado ? 0
                                                : 1,
                          Texto = !Xbox ? "Não encontrado. Serve para controles Xbox One e Series"
                                  : XboxArmado
                                      ? "Pode acordar o PC"
                                      : "No Gerenciador de Dispositivos, deixe ele acordar o computador",
                          Botao = Xbox && !XboxArmado ? "Abrir" : null, Abrir = "devmgmt.msc" });
        l.Add(new Linha {
            Nome = "DS5Dongle para o DualSense",
            Estado = !Dongle       ? Sony ? 1 : 2
                     : DongleCerto ? 0
                                   : 2,
            Texto =
                Dongle ? DongleCerto
                             ? "Pronta para acordar o PC"
                             : "Encontrada. Se o botão PS não acordar, falta o ajuste SelectiveSuspendEnabled"
                : Sony ? "Se for a DS5Dongle, ligue \"Wake PC from sleep on PS button\" na página dela"
                       : "Não encontrada. É uma plaquinha Pico 2 W, vendida também no AliExpress",
            Botao = DongleCerto ? null : "Como fazer",
            Abrir = "https://github.com/awalol/DS5Dongle#wake-on-ps-optional"
        });
        return l;
    }
    public List<Linha> Rede()
    {
        var l = new List<Linha>();
        l.Add(new Linha {
            Nome = "Cabo de rede", Estado = Achou ? 0 : 1,
            Texto = Achou ? Placa : "Ligue o PC ao roteador por cabo. Pelo Wi-Fi não costuma funcionar"
        });
        if (Achou)
        {
            bool ok = Magico && Desligado != false && Armada;
            l.Add(new Linha { Nome = "Placa de rede", Estado = ok ? 0 : 1,
                              Texto =
                                  ok ? "Aceita o sinal para ligar o PC"
                                     : "Ligue \"Wake on Magic Packet\" e deixe a placa acordar o computador",
                              Botao = ok ? null : "Abrir", Abrir = "devmgmt.msc" });
        }
        l.Add(new Linha { Nome = "Inicialização Rápida", Estado = Rapida ? 1 : 0,
                          Texto = Rapida ? "Ligada: costuma impedir o PC de ligar pela rede"
                                         : "Desligada, como precisa",
                          Botao = Rapida ? "Abrir" : null, Abrir = "energia" });
        l.Add(new Linha { Nome = "BIOS", Estado = 2, Texto = Bios(Marca) });
        if (JaAcordou)
            l.Add(new Linha { Nome = "Prova", Texto = "O PC já acordou pela rede. O sinal funciona" });
        if (Achou)
            l.Add(new Linha { Nome = "Endereço para o app do celular", Estado = 2, Texto = Mac,
                              Botao = "Copiar", Abrir = "copiar" });
        if (Difusao != "")
            l.Add(new Linha { Nome = "Endereço da rede, com a porta 9", Estado = 2, Texto = Difusao,
                              Botao = "Copiar", Abrir = "copiar" });
        return l;
    }
    public static Ponto Conferir()
    {
        var r = Ver();
        int f = r.Controle().Concat(r.Rede()).Count(x => x.Estado == 1);
        return new Ponto { Id = "longe", Nome = "Ligar o PC de longe",
                           Texto = f == 0   ? "Pelo controle ou pelo celular. Falta só testar"
                                   : f == 1 ? "Pelo controle ou pelo celular. Falta 1 passo"
                                            : "Pelo controle ou pelo celular. Faltam " + f + " passos",
                           Link = "app:longe", Botao = "Ver" };
    }

    public static IEnumerable<string> Testar()
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
        var bom = new Longe { S3 = true,        Achou = true,       Magico = true,     Armada = true,
                              Desligado = true, Xbox = true,        XboxArmado = true, Sony = true,
                              Dongle = true,    DongleCerto = true, Placa = "P",       Mac = "00-11" };
        Func<Longe, int> falta = x => x.Controle().Concat(x.Rede()).Count(y => y.Estado == 1);
        ok("longe: tudo pronto", falta(bom) == 0);
        ok("longe: PC sem nada nao quebra",
           falta(new Longe()) == 2 && new Longe().Rede().All(x => x.Nome != "Placa de rede"));
        bom.Rapida = true;
        bom.Desligado = false;
        bom.XboxArmado = false;
        ok("longe: aponta o que falta", falta(bom) == 3);
        bom.Desligado = null;
        ok("longe: placa sem a opcao de desligado nao e erro", falta(bom) == 2);
        ok("longe: inicio rapido so conta com hibernacao",
           Vale(1, true) && !Vale(1, false) && !Vale(0, true) && !Vale(null, true));
        ok("longe: endereco da rede",
           Todos(IPAddress.Parse("10.0.0.5"), IPAddress.Parse("255.255.255.0")) == "10.0.0.255" &&
               Todos(IPAddress.Parse("10.0.5.9"), IPAddress.Parse("255.255.252.0")) == "10.0.7.255");
        ok("longe: sabe se foi a rede que acordou",
           FoiARede("<Data Name='WakeSourceText'>Placa (R) A&amp;B</Data>", "placa (r) a&b") &&
               !FoiARede("<Data Name='WakeSourceText'>USB Composite Device</Data>", "Placa") &&
               !FoiARede("<Data Name='WakeSourceText'></Data>", "") && !FoiARede("", "Placa"));
        ok("longe: BIOS com o nome de cada marca",
           Bios("ASRock").Contains("Deep Sleep") && Bios("ASUSTeK COMPUTER INC.").Contains("By PCI-E") &&
               Bios("Micro-Star International Co., Ltd.").Contains("Resume") &&
               Bios("Gigabyte Technology Co., Ltd.").Contains("Wake on LAN") && Bios("").Contains("Procure"));
        var r = Ver();
        ok("longe: leu este PC", r.S3 && r.Achou && Regex.IsMatch(r.Mac, "^([0-9A-F]{2}-){5}[0-9A-F]{2}$"));
        foreach (var x in r.Controle().Concat(r.Rede()).Where(x => x.Abrir != "copiar"))
            o.Add("[" + x.Estado + "] " + x.Nome + ": " + x.Texto);
        return o;
    }
}

// Janela simples de lista, no mesmo desenho das outras.
abstract class JanelaLista : Form
{
    protected readonly Panel lista;
    protected readonly Label sub;
    protected readonly Action<string> log;
    protected int y;
    protected JanelaLista(string titulo, Action<string> l)
    {
        log = l;
        Text = Idioma.T(titulo);
        BackColor = Janela.Fundo;
        ForeColor = Color.FromArgb(255, 243, 226);
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowIcon = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(720, 620);
        Controls.Add(new Label { Text = titulo, Bounds = new Rectangle(22, 16, 520, 38),
                                 Font = new Font("Segoe UI Semibold", 18) });
        sub = Forma.Texto("Lendo...", new Rectangle(24, 56, 672, 22), new Font("Segoe UI", 9.75f),
                          Janela.Claro);
        Controls.Add(sub);
        lista = new Panel { Bounds = new Rectangle(24, 92, 690, 516), AutoScroll = true };
        Controls.Add(lista);
    }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Janela.BarraEscura(Handle);
        Janela.RolagemEscura(lista);
    }
    protected void Limpar()
    {
        lista.SuspendLayout();
        lista.AutoScrollPosition = Point.Empty;
        foreach (Control c in lista.Controls.Cast<Control>().ToArray())
            c.Dispose();
        lista.Controls.Clear();
        y = 0;
    }
    protected void Secao(string s)
    {
        if (y > 0)
            y += 16;
        lista.Controls.Add(Forma.Secao(s, -3, y));
        y += 28;
    }
    protected Button Item(string nome, string texto, int estado, string botao, Action f)
    {
        var c = new Cartao { Bounds = new Rectangle(0, y, 664, 56), BackColor = Janela.Fundo,
                             Sinal = estado == 0 ? "certo" : null,
                             Ponto = estado == 0   ? Color.Empty
                                     : estado == 1 ? Color.FromArgb(255, 243, 226)
                                                   : Color.FromArgb(106, 91, 76) };
        int w = botao == null ? 630 : 510;
        c.Controls.Add(Forma.Texto(nome, new Rectangle(26, 8, w, 21), new Font("Segoe UI Semibold", 10.5f),
                                   Color.FromArgb(255, 243, 226)));
        c.Controls.Add(
            Forma.Texto(texto, new Rectangle(26, 30, w, 20), new Font("Segoe UI", 9.5f), Janela.Claro));
        Button b = null;
        if (botao != null)
        {
            b = Janela.Botao(botao, new Rectangle(546, 11, 118, 34), Janela.Cinza);
            b.Font = new Font("Segoe UI Semibold", 9.5f);
            b.Click += (s, e) => f();
            c.Controls.Add(b);
        }
        lista.Controls.Add(c);
        y += 57;
        lista.Controls.Add(Forma.Fio(0, y - 1, 664));
        return b;
    }
    protected void Abrir(string arq, string args = "")
    {
        try
        {
            Process.Start(new ProcessStartInfo(arq, args) { UseShellExecute = true });
        }
        catch (Exception x)
        {
            log("ERRO: " + x.Message);
        }
    }
    protected void Fundo<T>(Func<T> ler, Action<T> mostrar)
    {
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                T r;
                try
                {
                    r = ler();
                }
                catch (Exception x)
                {
                    log("ERRO ao ler: " + x.Message);
                    return;
                }
                try
                {
                    BeginInvoke((Action)(() => mostrar(r)));
                }
                catch (InvalidOperationException)
                {
                }
            });
    }
}

class JanelaDisco : JanelaLista
{
    public JanelaDisco(Action<string> l) : base("Jogos no disco", l)
    {
    }
    void Ler()
    {
        Fundo<List<NoDisco>>(NoDisco.Todos, x => Encher(x, DateTime.Now));
    }
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (Location.X > -4000)
            Ler();
    }
    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        if (saiu)
        {
            saiu = false;
            Ler();
        }
    }
    bool saiu; // voltou da Steam: le de novo
    public void Encher(List<NoDisco> l, DateTime agora)
    {
        Limpar();
        sub.Text = NoDisco.Tam(l.Sum(x => x.Bytes)) + " em " + l.Count +
                   " jogos da Steam. Desinstalar abre a pergunta da própria Steam.";
        var p = l.Where(x => x.Parado(agora)).ToList();
        if (p.Count > 0)
        {
            Secao("Sem abrir há 3 meses");
            foreach (var x in p)
                Um(x, agora);
        }
        var o = l.Except(p).ToList();
        if (o.Count > 0)
        {
            Secao(p.Count > 0 ? "Os outros" : "Do maior para o menor");
            foreach (var x in o)
                Um(x, agora);
        }
        lista.ResumeLayout();
    }
    void Um(NoDisco j, DateTime agora)
    {
        Item(j.Nome, NoDisco.Tam(j.Bytes) + "  ·  " + j.Disco + "  ·  " + j.Quando(agora), 2, "Desinstalar",
             () =>
             {
                 log("Jogos no disco: pediu para a Steam desinstalar " + j.Nome);
                 saiu = true;
                 Abrir("steam://uninstall/" + j.Id);
             });
    }
}

class JanelaLonge : JanelaLista
{
    public JanelaLonge(Action<string> l) : base("Ligar o PC de longe", l)
    {
        var b = Janela.Botao("Olhar de novo", new Rectangle(572, 18, 124, 36), Janela.Cinza);
        b.Click += (s, e) => Ler();
        Controls.Add(b);
    }
    void Ler()
    {
        Fundo<Longe>(Longe.Ver, Encher);
    }
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (Location.X > -4000)
        {
            SystemEvents.PowerModeChanged += Voltou;
            Ler();
        }
    }
    void Voltou(object o, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume)
            Fundo<Longe>(
                () =>
                {
                    Thread.Sleep(6000);
                    return Longe.Ver();
                },
                Encher);
    } // o Windows demora um pouco para anotar quem acordou
    protected override void Dispose(bool d)
    {
        SystemEvents.PowerModeChanged -= Voltou;
        base.Dispose(d);
    }
    public void Encher(Longe r)
    {
        Limpar();
        sub.Text = "O controle acorda o PC suspenso. Desligado de vez, só a rede liga.";
        Secao("PC suspenso: pelo controle");
        foreach (var x in r.Controle())
            Por(x);
        Item("Testar", "O PC suspende agora. Depois aperte o botão PS ou Xbox", 2, "Suspender",
             () =>
             {
                 log("Ligar de longe: suspendeu para testar");
                 Forca.Suspender();
             });
        Secao("PC desligado: pelo celular ou pela Alexa");
        foreach (var x in r.Rede())
            Por(x);
        if (r.S3 && r.Achou)
            Item("Testar pela rede",
                 "O PC suspende. Mande o sinal pelo celular e o app confere se foi a rede", 2, "Suspender",
                 () =>
                 {
                     log("Ligar de longe: suspendeu para testar a rede");
                     Forca.Suspender();
                 });
        lista.ResumeLayout();
    }
    void Por(Longe.Linha x)
    {
        Button b = null;
        b = Item(x.Nome, x.Texto, x.Estado, x.Botao,
                 () =>
                 {
                     if (x.Abrir == "copiar")
                     {
                         try
                         {
                             Clipboard.SetText(x.Texto);
                             b.Text = "Copiado";
                         }
                         catch (ExternalException)
                         {
                         }
                     }
                     else if (x.Abrir == "energia")
                         Abrir("control.exe", "/name Microsoft.PowerOptions /page pageGlobalSettings");
                     else
                         Abrir(x.Abrir);
                 });
    }
}
