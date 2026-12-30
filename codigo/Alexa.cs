// Controle local gratuito pela Alexa (emulacao de ponte Philips Hue v1 via SSDP + HTTP na rede local).
// Zero nuvem, zero conta de desenvolvedor, zero pagamento e zero permissao de administrador.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

class AlexaLocal : IDisposable
{
    public class Item
    {
        public string Id, Nome;
        public Func<bool> Ligado;
        public Func<int> Nivel;
        public Action<bool, int?> Mudar;
    }
    readonly List<Item> itens;
    readonly Action<string> log;
    readonly string ponteId;
    TcpListener http;
    UdpClient ssdp;
    volatile bool vivo;
    int porta;
    string ipLocal = "127.0.0.1";
    public int Porta
    {
        get {
            return porta;
        }
    }
    public bool Ativo
    {
        get {
            return vivo;
        }
    }

    public AlexaLocal(List<Item> lista, Action<string> l)
    {
        itens = lista;
        log = l;
        int h = Math.Abs((Environment.MachineName ?? "TELAJOGOS").GetHashCode());
        ponteId = "001788FFFE" + (h & 0xFFFFFF).ToString("X6");
    }

    static string IpLocal()
    {
        try
        {
            using (var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0))
            {
                s.Connect("192.168.1.1", 65530);
                var ep = s.LocalEndPoint as IPEndPoint;
                if (ep != null)
                    return ep.Address.ToString();
            }
        }
        catch (Exception)
        {
        }
        try
        {
            foreach (var a in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
                if (a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a))
                    return a.ToString();
        }
        catch (Exception)
        {
        }
        return "127.0.0.1";
    }

    public bool Iniciar(string dirEstado = null)
    {
        if (vivo)
            return true;
        ipLocal = IpLocal();
        if (TentarAbrir())
        {
            GravarEstado(dirEstado, true);
            return true;
        }
        // Apos atualizacao/reinicio, a instancia anterior pode levar 1-2s para soltar a porta. Tenta de novo
        // em segundo plano.
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                for (int i = 0; i < 4 && !vivo; i++)
                {
                    Thread.Sleep(2000);
                    if (TentarAbrir())
                    {
                        GravarEstado(dirEstado, true);
                        return;
                    }
                }
                if (!vivo)
                {
                    log("Alexa local: nao consegui abrir porta HTTP");
                    GravarEstado(dirEstado, false);
                }
            });
        return false;
    }
    bool TentarAbrir()
    {
        foreach (int p in new[] { 80, 47315, 47316, 47317 })
        {
            try
            {
                http = new TcpListener(IPAddress.Any, p);
                http.Start();
                porta = p;
                break;
            }
            catch (Exception)
            {
                http = null;
            }
        }
        if (http == null)
            return false;
        vivo = true;
        new Thread(LoopHttp) { IsBackground = true, Name = "alexa_http" }.Start();
        new Thread(LoopSsdp) { IsBackground = true, Name = "alexa_ssdp" }.Start();
        log("Alexa local ligada em http://" + ipLocal + ":" + porta + " (" + itens.Count + " dispositivos)");
        return true;
    }
    string arqEstado;
    void GravarEstado(string d, bool ok)
    {
        if (string.IsNullOrEmpty(d))
            return;
        arqEstado = Path.Combine(d, "alexa_estado.txt");
        try
        {
            File.WriteAllText(arqEstado, ok ? "ativo|" + ipLocal + "|" + porta : "desligada");
        }
        catch (IOException)
        {
        }
    }
    public static string LerEstado(string d)
    {
        try
        {
            var f = Path.Combine(d, "alexa_estado.txt");
            return File.Exists(f) ? File.ReadAllText(f).Trim() : "";
        }
        catch (IOException)
        {
            return "";
        }
    }

    public void Parar()
    {
        if (!vivo)
            return;
        vivo = false;
        try
        {
            if (!string.IsNullOrEmpty(arqEstado))
                File.WriteAllText(arqEstado, "desligada");
        }
        catch (IOException)
        {
        }
        try
        {
            if (http != null)
                http.Stop();
        }
        catch (Exception)
        {
        }
        try
        {
            if (ssdp != null)
                ssdp.Close();
        }
        catch (Exception)
        {
        }
        http = null;
        ssdp = null;
    }
    public void Dispose()
    {
        Parar();
    }

    void LoopSsdp()
    {
        try
        {
            ssdp = new UdpClient();
            ssdp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            ssdp.Client.Bind(new IPEndPoint(IPAddress.Any, 1900));
            ssdp.JoinMulticastGroup(IPAddress.Parse("239.255.255.250"));
            var ep = new IPEndPoint(IPAddress.Any, 0);
            while (vivo)
            {
                byte[] buf;
                try
                {
                    buf = ssdp.Receive(ref ep);
                }
                catch (Exception)
                {
                    if (!vivo)
                        break;
                    continue;
                }
                var txt = Encoding.ASCII.GetString(buf);
                if (!txt.StartsWith("M-SEARCH", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (txt.IndexOf("ssdp:all", StringComparison.OrdinalIgnoreCase) < 0 &&
                    txt.IndexOf("upnp:rootdevice", StringComparison.OrdinalIgnoreCase) < 0 &&
                    txt.IndexOf("basic:1", StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                var resp = RespostaSsdp(ipLocal, porta, ponteId);
                var b = Encoding.ASCII.GetBytes(resp);
                try
                {
                    ssdp.Send(b, b.Length, ep);
                }
                catch (Exception)
                {
                }
            }
        }
        catch (Exception x)
        {
            if (vivo)
                log("AVISO Alexa SSDP: " + x.Message);
        }
    }

    public static string RespostaSsdp(string ip, int p, string id)
    {
        return "HTTP/1.1 200 OK\r\nCACHE-CONTROL: max-age=100\r\nEXT:\r\nLOCATION: http://" + ip + ":" + p +
               "/description.xml\r\nSERVER: Linux/3.14.0 UPnP/1.0 IpBridge/1.20.0\r\nhue-bridgeid: " + id +
               "\r\nST: urn:schemas-upnp-org:device:basic:1\r\nUSN: uuid:2f402f80-da50-11e1-9b23-" +
               id.Substring(Math.Max(0, id.Length - 12)) + "::upnp:rootdevice\r\n\r\n";
    }

    void LoopHttp()
    {
        while (vivo)
        {
            TcpClient cli;
            try
            {
                cli = http.AcceptTcpClient();
            }
            catch (Exception)
            {
                if (!vivo)
                    break;
                continue;
            }
            ThreadPool.QueueUserWorkItem(
                _ => AtenderHttp(cli));
        }
    }

    void AtenderHttp(TcpClient cli)
    {
        using (cli)
        try
        {
            cli.ReceiveTimeout = cli.SendTimeout = 3000;
            var ns = cli.GetStream();
            var buf = new byte[4096];
            int n = ns.Read(buf, 0, buf.Length);
            if (n <= 0)
                return;
            var req = Encoding.UTF8.GetString(buf, 0, n);
            var iFim = req.IndexOf("\r\n\r\n");
            var cab = iFim >= 0 ? req.Substring(0, iFim) : req;
            var corpo = iFim >= 0 ? req.Substring(iFim + 4) : "";
            var lin = cab.Split(new[] { "\r\n" }, StringSplitOptions.None) [0].Split(' ');
            if (lin.Length < 2)
                return;
            string ct;
            var body = Responder(lin[0], lin[1], corpo, out ct);
            var b = Encoding.UTF8.GetBytes(body);
            var h = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: " + ct +
                                            "\r\nContent-Length: " + b.Length +
                                            "\r\nConnection: close\r\n\r\n");
            ns.Write(h, 0, h.Length);
            ns.Write(b, 0, b.Length);
        }
        catch (Exception)
        {
        }
    }

    static string Esc(string s)
    {
        return (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
    string LuzJson(Item it)
    {
        bool on = it.Ligado != null && it.Ligado();
        int bri = it.Nivel != null ? Math.Max(1, Math.Min(254, (int)Math.Round(it.Nivel() * 254.0 / 100.0)))
                                   : (on ? 254 : 1);
        return "{\"state\":{\"on\":" + (on ? "true" : "false") + ",\"bri\":" + bri +
               (",\"alert\":\"none\",\"mode\":\"homeautomation\",\"reachable\":true},\"type\":\"Dimmable " +
                "light\",\"name\":\"") +
               Esc(it.Nome) +
               ("\",\"modelid\":\"LWB010\",\"manufacturername\":\"TelaJogos\",\"uniqueid\":\"00:17:88:01:" +
                "00:bd:c7:b") +
               it.Id + "-0b\",\"swversion\":\"1.0\"}";
    }

    public string Responder(string metodo, string caminho, string corpo, out string ct)
    {
        ct = "application/json";
        if (caminho == "/description.xml")
        {
            ct = "application/xml";
            var u = ponteId.Substring(Math.Max(0, ponteId.Length - 12));
            return "<?xml version=\"1.0\" encoding=\"UTF-8\"?><root " +
                   "xmlns=\"urn:schemas-upnp-org:device-1-0\"><specVersion><major>1</major><minor>0</" +
                   "minor></specVersion><URLBase>http://" +
                   ipLocal + ":" + porta +
                   ("/</URLBase><device><deviceType>urn:schemas-upnp-org:device:Basic:1</" +
                    "deviceType><friendlyName>TelaJogos (") +
                   ipLocal +
                   (")</friendlyName><manufacturer>Royal Philips " +
                    "Electronics</manufacturer><manufacturerURL>http://www.philips.com</" +
                    "manufacturerURL><modelDescription>Philips hue Personal Wireless " +
                    "Lighting</modelDescription><modelName>Philips hue bridge " +
                    "2012</modelName><modelNumber>929000226503</modelNumber><serialNumber>") +
                   u + "</serialNumber><UDN>uuid:2f402f80-da50-11e1-9b23-" + u + "</UDN></device></root>";
        }
        if (metodo == "POST" && (caminho == "/api" || caminho == "/api/"))
            return "[{\"success\":{\"username\":\"telajogos\"}}]";
        var mEstado = Regex.Match(caminho, @"^/api/[^/]+/lights/(\d+)/state$", RegexOptions.IgnoreCase);
        if (metodo == "PUT" && mEstado.Success)
        {
            var id = mEstado.Groups[1].Value;
            var it = itens.FirstOrDefault(x => x.Id == id);
            if (it == null)
                return "[]";
            var mOn = Regex.Match(corpo, "\"on\"\\s*:\\s*(true|false)", RegexOptions.IgnoreCase);
            var mBri = Regex.Match(corpo, "\"bri\"\\s*:\\s*(\\d+)", RegexOptions.IgnoreCase);
            bool on =
                mOn.Success ? mOn.Groups[1].Value.Equals("true", StringComparison.OrdinalIgnoreCase) : true;
            int? niv = mBri.Success
                           ? (int?)Math.Max(0, Math.Min(100, (int)Math.Round(int.Parse(mBri.Groups[1].Value) *
                                                                             100.0 / 254.0)))
                           : null;
            if (it.Mudar != null)
                it.Mudar(on, niv);
            var r = new List<string> { "{\"success\":{\"/lights/" + id +
                                       "/state/on\":" + (on ? "true" : "false") + "}}" };
            if (mBri.Success)
                r.Add("{\"success\":{\"/lights/" + id + "/state/bri\":" + mBri.Groups[1].Value + "}}");
            return "[" + string.Join(",", r.ToArray()) + "]";
        }
        var mUm = Regex.Match(caminho, @"^/api/[^/]+/lights/(\d+)$", RegexOptions.IgnoreCase);
        if (mUm.Success)
        {
            var it = itens.FirstOrDefault(x => x.Id == mUm.Groups[1].Value);
            return it == null ? "{}" : LuzJson(it);
        }
        if (Regex.IsMatch(caminho, @"^/api/[^/]+/lights/?$", RegexOptions.IgnoreCase))
            return "{" + string.Join(",", itens.Select(x => "\"" + x.Id + "\":" + LuzJson(x)).ToArray()) +
                   "}";
        if (Regex.IsMatch(caminho, @"^/api/[^/]+/?$", RegexOptions.IgnoreCase))
            return "{\"lights\":{" +
                   string.Join(",", itens.Select(x => "\"" + x.Id + "\":" + LuzJson(x)).ToArray()) + "}}";
        return "{}";
    }

    public static IEnumerable<string> Testar()
    {
        Func<string, bool, string> ok = (n, b) => (b ? "PASSOU  " : "FALHOU  ") + "alexa: " + n;
        int vol = 40;
        bool lig = true;
        var a = new AlexaLocal(new List<Item> { new Item { Id = "1", Nome = "Modo Imersao",
                                                           Ligado = () => lig, Mudar = (o, n) => lig = o },
                                                new Item { Id = "3", Nome = "Volume do PC",
                                                           Ligado = () => true, Nivel = () => vol,
                                                           Mudar =
                                                               (o, n) =>
                                                           {
                                                               if (n.HasValue)
                                                                   vol = n.Value;
                                                           } } },
                               s =>
                               {});
        string ct;
        var xml = a.Responder("GET", "/description.xml", "", out ct);
        yield return ok("descricao XML para descoberta na rede local",
                        ct == "application/xml" && xml.Contains("TelaJogos") &&
                            xml.Contains("Philips hue bridge"));
        var par = a.Responder("POST", "/api", "{\"devicetype\":\"alexa\"}", out ct);
        yield return ok("pareamento local devolve usuario", par.Contains("telajogos"));
        var lis = a.Responder("GET", "/api/telajogos/lights", "", out ct);
        yield return ok("lista os dispositivos virtuais",
                        lis.Contains("Modo Imersao") && lis.Contains("Volume do PC"));
        a.Responder("PUT", "/api/telajogos/lights/3/state", "{\"on\":true,\"bri\":127}", out ct);
        a.Responder("PUT", "/api/telajogos/lights/1/state", "{\"on\":false}", out ct);
        yield return ok("comandos de ligar/desligar e volume funcionam", vol == 50 && !lig);
    }
}

class JanelaAlexa : System.Windows.Forms.Form
{
    public JanelaAlexa(bool ativa, int porta)
    {
        bool en = Idioma.Qual == "en";
        Text = en ? "How to connect Alexa" : "Como conectar a Alexa";
        BackColor = Janela.Fundo;
        ForeColor = System.Drawing.Color.FromArgb(255, 243, 226);
        Font = new System.Drawing.Font("Segoe UI", 10);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
        FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowIcon = false;
        StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        ClientSize = new System.Drawing.Size(540, 430);
        Controls.Add(
            new System.Windows.Forms.Label { Text = en ? "Alexa Control (100% local & free)" : "Controle pela Alexa (100% local e grátis)",
                                             Bounds = new System.Drawing.Rectangle(24, 18, 492, 28),
                                             Font = new System.Drawing.Font("Segoe UI Semibold", 13),
                                             ForeColor = ForeColor });
        Controls.Add(new System.Windows.Forms.Label {
            Text = ativa ? (en ? "Active on local network (port " + porta + ")" : "Ativa na rede local (porta " + porta + ")")
                         : (en ? "Disabled in Settings" : "Desligada em Ajustes"),
            Bounds = new System.Drawing.Rectangle(24, 48, 492, 22),
            Font = new System.Drawing.Font("Segoe UI Semibold", 9.5f),
            ForeColor = ativa ? System.Drawing.Color.FromArgb(116, 206, 152)
                              : System.Drawing.Color.FromArgb(232, 162, 66)
        });
        var texto = en
            ? "1. Keep your PC and Echo on the same Wi-Fi (Private network) with \"Alexa Control\" turned on.\r\n\r\n" +
              "2. Say to your Echo: \"Alexa, discover devices\" and wait ~20 seconds.\r\n\r\n" +
              "3. 6 virtual devices will appear in Alexa:\r\n" +
              "   • Game Console  —  opens or closes Immersive Mode\r\n" +
              "   • Game Display  —  switches between TV and Monitor (no TV name conflict)\r\n" +
              "   • PC Sound  —  sets PC volume (0–100%) or mutes\r\n" +
              "   • Spotify Sound  —  sets Spotify volume only (0–100%)\r\n" +
              "   • Sleep PC  —  puts your computer to sleep\r\n" +
              "   • Shutdown PC  —  shuts down with a 60-second cancellable warning\r\n\r\n" +
              "4. You only pair once: after a PC restart, TelaJogos reconnects automatically. You can also create an Alexa Routine (e.g. \"Alexa, game time\") to turn on \"Game Display\" and \"Game Console\" together."
            : "1. Deixe o PC e a Echo na mesma rede Wi-Fi e mantenha a opção \"Controle pela Alexa\" ligada.\r\n\r\n" +
              "2. Diga na sua Echo: \"Alexa, descubra dispositivos\" e aguarde cerca de 20 segundos.\r\n\r\n" +
              "3. 6 dispositivos virtuais vão aparecer na Alexa:\r\n" +
              "   • Modo Imersao  —  abre ou fecha o Modo Imersão\r\n" +
              "   • Tela do Jogo  —  alterna entre a TV e o Monitor (sem confundir com a sua TV)\r\n" +
              "   • Som do PC  —  ajusta o volume do PC (0 a 100%) ou silencia\r\n" +
              "   • Som do Spotify  —  ajusta só o volume do Spotify (0 a 100%)\r\n" +
              "   • Suspender PC  —  suspende o computador\r\n" +
              "   • Desligar PC  —  desliga com aviso cancelável de 60 segundos\r\n\r\n" +
              "4. Só precisa parear uma vez: ao reiniciar o PC, o TelaJogos reconecta sozinho. No app da Alexa, você também pode criar uma Rotina (ex.: \"Alexa, hora de jogar\") para ligar \"Tela do Jogo\" e \"Modo Imersao\" juntos.";
        Controls.Add(new System.Windows.Forms.Label { Text = texto,
                                                      Bounds = new System.Drawing.Rectangle(24, 78, 492, 284),
                                                      Font = new System.Drawing.Font("Segoe UI", 9.75f),
                                                      ForeColor = Janela.Claro });
        var ok = Janela.Botao("Entendi", new System.Drawing.Rectangle(376, 374, 140, 38), Janela.Acento);
        ok.DialogResult = System.Windows.Forms.DialogResult.OK;
        Controls.Add(ok);
        AcceptButton = CancelButton = ok;
    }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Janela.BarraEscura(Handle);
    }
}
