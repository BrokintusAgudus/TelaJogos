﻿ // Verificacao do PC: olha o que costuma tirar desempenho dos jogos, corrige o que e seguro e sabe desfazer.
    // So usa ajustes normais do Windows. Nao desliga protecao, nao apaga arquivos e nao pede administrador.
    using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

class Ponto
{
    public string Id, Nome, Texto, Link, Botao;
    public int Nivel;             // 0 = certo, 1 = da para melhorar, 2 = precisa de atencao
    public Func<string> Corrigir; // devolve o valor de antes, para poder desfazer; null = nao deu
}

static class Verifica
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct MODO
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string nome;
        public ushort v1, v2, tam, extra;
        public uint campos;
        public int x, y;
        public uint giro, fixo;
        public short c1, c2, c3, c4, c5;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string form;
        public ushort log;
        public uint bits, w, h, flags, hz, i1, i2, i3, i4, i5, i6, i7, i8;
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplaySettingsW(string d, int i, ref MODO m);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int ChangeDisplaySettingsExW(string d, ref MODO m, IntPtr h, uint f, IntPtr p);
    [DllImport("powrprof.dll")]
    static extern uint PowerGetActiveScheme(IntPtr r, out IntPtr g);
    [DllImport("powrprof.dll")]
    static extern uint PowerSetActiveScheme(IntPtr r, ref Guid g);
    [DllImport("kernel32.dll")]
    static extern IntPtr LocalFree(IntPtr p);
    static readonly Guid ALTO = new Guid("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c"),
                         EQUILIBRADO = new Guid("381b4222-f694-41f0-9685-ff5bb260df2e"),
                         ECONOMIA = new Guid("a1841308-3541-4fab-bc81-f71556f20b4a");
    const string GB = @"HKEY_CURRENT_USER\Software\Microsoft\GameBar",
                 DVR = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\GameDVR";

    public static string Tamanho(string d)
    {
        var m = Agora(d);
        return m.w + "x" + m.h + " " + m.hz + " Hz";
    }
    static MODO Agora(string d)
    {
        var m = new MODO();
        m.tam = (ushort)Marshal.SizeOf(typeof(MODO));
        EnumDisplaySettingsW(d, -1, ref m);
        return m;
    }
    static bool PorHz(string d, uint hz)
    {
        var m = Agora(d);
        if (m.w == 0)
            return false;
        m.hz = hz;
        m.campos = 0x400000;
        return ChangeDisplaySettingsExW(d, ref m, IntPtr.Zero, 2, IntPtr.Zero) == 0 &&
               ChangeDisplaySettingsExW(d, ref m, IntPtr.Zero, 1, IntPtr.Zero) == 0;
    } // primeiro so pergunta se da
    static Guid Plano()
    {
        IntPtr p;
        if (PowerGetActiveScheme(IntPtr.Zero, out p) != 0)
            return Guid.Empty;
        var g = (Guid)Marshal.PtrToStructure(p, typeof(Guid));
        LocalFree(p);
        return g;
    }
    public static string Energia()
    {
        var g = Plano();
        return g == ECONOMIA      ? "silencioso"
               : g == EQUILIBRADO ? "equilibrado"
               : g == Guid.Empty  ? ""
                                  : "maximo";
    }
    public static bool PorEnergia(string m)
    {
        return PorPlano(m == "silencioso" ? ECONOMIA : m == "equilibrado" ? EQUILIBRADO : ALTO);
    }
    static bool PorPlano(Guid g)
    {
        return PowerSetActiveScheme(IntPtr.Zero, ref g) == 0 && Plano() == g;
    }

    // Ajuste do Windows guardado como numero. ruim = valor que atrapalha; bom = valor que fica.
    public static Ponto Registro(string id, string nome, string chave, string valor, int ruim, int bom,
                                 string certo, string errado)
    {
        bool mal = ruim.Equals(Registry.GetValue(chave, valor, null));
        var p = new Ponto { Id = id, Nome = nome, Texto = mal ? errado : certo, Nivel = mal ? 1 : 0 };
        if (mal)
            p.Corrigir = () =>
            {
                Registry.SetValue(chave, valor, bom, RegistryValueKind.DWord);
                return bom.Equals(Registry.GetValue(chave, valor, null)) ? ruim.ToString() : null;
            };
        return p;
    }
    // Texto sobre a memoria. Velocidade de fabrica baixa com pente bom costuma ser perfil XMP/EXPO desligado
    // na BIOS.
    public static Ponto Memoria(int gb, int pentes, int tipo, int mhz, int nominal)
    {
        var d = new List<string>();
        if (gb < 16)
            d.Add("jogos novos pedem 16 GB");
        if (pentes == 1)
            d.Add("um pente só; dois iguais deixam o jogo mais liso");
        if (nominal > 0 && mhz < nominal * 0.93 || tipo == 26 && mhz > 0 && mhz <= 2666 ||
            tipo == 34 && mhz > 0 && mhz <= 4800)
            d.Add("pode estar abaixo da velocidade dela; confira XMP ou EXPO na BIOS");
        return new Ponto { Id = "ram", Nome = "Memória RAM", Nivel = d.Count == 0 ? 0 : 1,
                           Texto = gb + " GB" + (mhz > 0 ? " a " + mhz + " MHz" : "") +
                                   (d.Count == 0 ? "" : ": " + string.Join("; ", d.ToArray())) };
    }
    static IEnumerable<ManagementObject> Wmi(string q)
    {
        using (var s = new ManagementObjectSearcher(q)) foreach (ManagementObject o in s.Get()) using (o)
            yield return o;
    }
    static int Num(object v)
    {
        return v == null ? 0 : (int)Math.Min(int.MaxValue, Convert.ToDouble(v));
    }

    // Programas que abrem junto com o Windows e estao ligados.
    static List<string> Inicio()
    {
        var r = new List<string>();
        const string RUN = @"Software\Microsoft\Windows\CurrentVersion\Run",
                     AP = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        foreach (var raiz in new[] { Registry.CurrentUser, Registry.LocalMachine })
            using (var k = raiz.OpenSubKey(RUN)) using (
                var a = raiz.OpenSubKey(AP)) if (k != null) foreach (var n in k.GetValueNames())
            {
                var b = a == null ? null : a.GetValue(n) as byte[];
                if ((b == null || b.Length == 0 || (b[0] & 1) == 0) && n != "SecurityHealth" &&
                    n != "TelaJogos")
                    r.Add(Regex.Replace(n, "_[0-9A-F]{16,}$", ""));
            }
        return r;
    }

    static string[] Partes(string v)
    {
        return v.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
    }
    public static List<Ponto> Ver(string dir)
    {
        var l = new List<Ponto>();
        Action<string, Action> parte = (nome, f) =>
        {
            try
            {
                f();
            }
            catch (Exception)
            {
                l.Add(new Ponto { Id = "?", Nome = nome, Texto = "não consegui ler" });
            }
        };
        parte("Telas",
              () =>
              {
                  foreach (var s in Screen.AllScreens)
                  {
                      var d = s.DeviceName;
                      var m = Agora(d);
                      uint max = m.hz;
                      var x = new MODO();
                      x.tam = m.tam;
                      for (int i = 0; EnumDisplaySettingsW(d, i, ref x); i++)
                          if (x.w == m.w && x.h == m.h && x.bits == m.bits && x.hz > max)
                              max = x.hz;
                      bool mal = max >= m.hz + 5;
                      uint antes = m.hz;
                      var p = new Ponto {
                          Id = "hz:" + d,
                          Nome = Screen.AllScreens.Length > 1 ? "Tela " + d.Substring(d.Length - 1) : "Tela",
                          Nivel = mal ? 1 : 0,
                          Texto = m.w + " x " + m.h + " a " + m.hz + " Hz" +
                                  (mal ? ": ela aguenta " + max + " Hz" : ", o máximo dela")
                      };
                      if (mal)
                          p.Corrigir = () => PorHz(d, max) ? antes.ToString() : null;
                      l.Add(p);
                  }
              });
        parte("Energia",
              () =>
              {
                  var g = Plano();
                  bool bateria = SystemInformation.PowerStatus.BatteryChargeStatus !=
                                 BatteryChargeStatus.NoSystemBattery;
                  bool mal = Modos.Escolhido(dir) != "" && Modos.Escolhido(dir) == Energia()
                                 ? false
                                 : g == ECONOMIA || g == EQUILIBRADO && !bateria;
                  var p = new Ponto { Id = "energia", Nome = "Plano de energia", Nivel = mal ? 1 : 0,
                                      Texto = g == ALTO          ? "Alto desempenho"
                                              : g == ECONOMIA    ? "Economia: segura o processador"
                                              : g == EQUILIBRADO ? bateria ? "Equilibrado, bom para notebook"
                                                                           : "Equilibrado: demora a acelerar"
                                                                 : "Plano próprio deste PC" };
                  if (mal)
                      p.Corrigir = () => PorPlano(bateria ? EQUILIBRADO : ALTO) ? g.ToString() : null;
                  if (bateria && SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline)
                  {
                      p.Texto += ". Ligue na tomada para jogar";
                      p.Nivel = 1;
                  }
                  l.Add(p);
              });
        parte("Modo de Jogo",
              () => l.Add(Registro("modojogo", "Modo de Jogo", GB, "AutoGameModeEnabled", 0, 1, "Ligado",
                                   "Desligado: o Windows não dá prioridade ao jogo")));
        parte("Gravação",
              () => l.Add(Registro("gravacao", "Gravação escondida", DVR, "HistoricalCaptureEnabled", 1, 0,
                                   "Desligada", "O Windows grava o tempo todo enquanto você joga")));
        parte("Placa",
              () =>
              {
                  var v = Registry.GetValue(
                      @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode",
                      null);
                  if (v != null)
                  {
                      bool mal = 1.Equals(v);
                      l.Add(new Ponto { Id = "hags", Nome = "Agendamento da placa", Nivel = mal ? 1 : 0,
                                        Texto = mal ? "Desligado: ligar costuma diminuir o atraso" : "Ligado",
                                        Link = mal ? "ms-settings:display-advancedgraphics" : null,
                                        Botao = "Abrir" });
                  }
              });
        parte("Jogos",
              () =>
              {
                  var ins = Programa.Instalados();
                  var un = Unreal.Listar();
                  var eu = Maquina.Atual;
                  int teto = eu.TetoUnreal(Tela.Grande.H), tex = Math.Min(3, eu.Forca), hz = Tela.Grande.Hz;
                  var pes = un.Where(x => Unreal.Pesado(x, teto, tex, hz)).ToList();
                  var ab = Vigia.Foto().Values.ToList();
                  l.Add(new Ponto {
                      Id = "jogos", Nome = "Outros jogos",
                      Texto = ins.Count == 0
                                  ? "Nenhum além dos que já têm ajuste próprio"
                                  : ins.Count + " com turbo e tela certa" +
                                        (un.Count > 0 ? ", " + un.Count + " na Unreal com gráficos ajustáveis"
                                                      : "")
                  });
                  if (un.Count > 0)
                  {
                      var p = new Ponto {
                          Id = "unreal", Nome = "Gráficos dos jogos", Nivel = pes.Count > 0 ? 1 : 0,
                          Texto = pes.Count == 0
                                      ? "Dentro da meta deste PC"
                                      : "Acima da meta: " +
                                            string.Join(", ", pes.Take(4).Select(x => x.Nome).ToArray()) +
                                            (pes.Count > 4 ? "..." : "")
                      };
                      if (pes.Count > 0)
                          p.Corrigir = () =>
                          {
                              var f = new List<string>();
                              foreach (var j in pes)
                                  if (!ab.Any(x => x.StartsWith(j.Nome + "-Win",
                                                                StringComparison.OrdinalIgnoreCase)))
                                      try
                                      {
                                          if (Unreal.Ajustar(dir, j, teto, tex, hz))
                                              f.Add(j.Nome);
                                      }
                                      catch (IOException)
                                      {
                                      }
                                      catch (UnauthorizedAccessException)
                                      {
                                      }
                              return f.Count == 0 ? null : string.Join("|", f.ToArray());
                          };
                      l.Add(p);
                  }
                  if (eu.Placas > 1)
                  {
                      var fal =
                          PlacaForte.Faltam(PlacaForte.Programas(ins.Select(x => x.Pasta)), PlacaForte.CHAVE);
                      var p =
                          new Ponto { Id = "placaforte", Nome = "Placa dos jogos",
                                      Nivel = fal.Count > 0 ? 1 : 0,
                                      Texto = fal.Count == 0 ? "Jogos usam a placa mais forte"
                                                             : "O Windows pode abrir jogos na placa fraca" };
                      if (fal.Count > 0)
                          p.Corrigir = () =>
                          {
                              PlacaForte.Ligar(fal, PlacaForte.CHAVE);
                              return string.Join("|", fal.ToArray());
                          };
                      l.Add(p);
                  }
              });
        parte("Memória da placa",
              () =>
              {
                  var m = Espaco.Marcados(dir);
                  var g =
                      Espaco.Ver()
                          .Where(x => (x.Fecha || x.Dica != null) && !m.Contains(x.Nome) && x.VideoMB >= 100)
                          .ToList();
                  int s = g.Sum(x => x.VideoMB);
                  bool mal = s >= 1000 && Maquina.Atual.VideoGB < 13;
                  l.Add(new Ponto {
                      Id = "espaco", Nome = "Espaço para o jogo", Nivel = mal ? 1 : 0,
                      Texto = mal ? "Programas abertos reservam até " + Espaco.Tam(s) + " da placa: " +
                                        string.Join(", ", g.Take(3).Select(x => x.Titulo).ToArray())
                              : m.Count > 0
                                  ? m.Count + (m.Count == 1 ? " programa fecha" : " programas fecham") +
                                        " ao jogar"
                                  : "Nenhum programa pesando na placa",
                      Link = mal ? "app:espaco" : null, Botao = "Escolher"
                  });
              });
        parte("Medição",
              () =>
              {
                  bool pediu = Permissao.Estado(dir) != "", vale = Permissao.Vale;
                  l.Add(new Ponto { Id = "fps", Nome = "Medição de FPS", Nivel = pediu && vale ? 0 : 1,
                                    Texto = !pediu
                                                ? "Desligada: sem ela o app não prova se cada ajuste ajudou"
                                            : vale ? "Ligada"
                                                   : "Falta reiniciar o PC uma vez",
                                    Link = pediu ? null : "app:fps", Botao = "Ligar" });
              });
        parte("Memória RAM",
              () =>
              {
                  long b = 0;
                  int n = 0, t = 0, mhz = 0, nom = 0;
                  foreach (var o in Wmi("SELECT Capacity,Speed,ConfiguredClockSpeed,SMBIOSMemoryType FROM " +
                                        "Win32_PhysicalMemory"))
                  {
                      b += Convert.ToInt64(o["Capacity"]);
                      n++;
                      t = Num(o["SMBIOSMemoryType"]);
                      mhz = Num(o["ConfiguredClockSpeed"]);
                      nom = Num(o["Speed"]);
                  }
                  if (n > 0)
                      l.Add(Memoria((int)(b >> 30), n, t, mhz, nom));
              });
        parte("Placa de vídeo",
              () =>
              {
                  foreach (var o in Wmi("SELECT Name,DriverDate,PNPDeviceID FROM Win32_VideoController"))
                  {
                      var id = o["PNPDeviceID"] as string ?? "";
                      if (!id.StartsWith("PCI"))
                          continue;
                      var n =
                          Regex.Replace(o["Name"] as string ?? "Placa", @"\((R|TM)\)|NVIDIA |Graphics$", "")
                              .Trim();
                      var dt = o["DriverDate"] as string;
                      int dias =
                          dt == null
                              ? 0
                              : (int)(DateTime.Now - ManagementDateTimeConverter.ToDateTime(dt)).TotalDays;
                      bool mal = dias > 240;
                      l.Add(new Ponto {
                          Id = "driver", Nome = "Driver de vídeo", Nivel = mal ? 1 : 0,
                          Texto = n + ", " +
                                  (dias < 45 ? "driver recente" : "driver de " + dias / 30 + " meses atrás"),
                          Botao = "Atualizar",
                          Link = !mal                      ? null
                                 : id.Contains("VEN_10DE") ? "https://www.nvidia.com/drivers"
                                 : id.Contains("VEN_1002")
                                     ? "https://www.amd.com/support"
                                     : "https://www.intel.com/content/www/us/en/download-center/home.html"
                      });
                  }
              });
        parte("Início",
              () =>
              {
                  var i = Inicio();
                  bool mal = i.Count > 5;
                  l.Add(new Ponto { Id = "inicio", Nome = "Abrem com o Windows", Nivel = mal ? 1 : 0,
                                    Texto = i.Count == 0
                                                ? "Nenhum programa a mais"
                                                : i.Count + ": " + string.Join(", ", i.Take(4).ToArray()) +
                                                      (i.Count > 4 ? "..." : ""),
                                    Link = mal ? "ms-settings:startupapps" : null, Botao = "Escolher" });
              });
        parte("Programa pesado",
              () =>
              {
                  var p = Vigia.MaisPesado(1500, x => x == "Idle" || x == "TelaJogos");
                  bool mal = p.Value >= 20;
                  l.Add(new Ponto { Id = "pesado", Nome = "Em segundo plano", Nivel = mal ? 1 : 0,
                                    Texto = mal ? p.Key + " usa " + p.Value + "% do processador agora"
                                                : "Nada pesado agora" });
              });
        parte("Jogos no disco", () => l.Add(NoDisco.Conferir()));
        parte("Ligar o PC de longe", () => l.Add(Longe.Conferir()));
        parte("Saúde", () =>
                       {
                           foreach (var i in Saude.Ver())
                               if (i.Nome != "Memória RAM")
                                   l.Add(new Ponto { Id = "saude", Nome = i.Nome,
                                                     Texto = i.Texto.Replace("Placa de vídeo: ", ""),
                                                     Nivel = !i.Ruim                      ? 0
                                                             : i.Nome.StartsWith("Erros") ? 1
                                                                                          : 2,
                                                     Link = i.Ruim && i.Texto.Contains("quase cheio")
                                                                ? "ms-settings:storagesense"
                                                                : null,
                                                     Botao = "Liberar" });
                       });
        return l;
    }

    // Correcoes feitas: codigo e valor de antes.
    static string Arq(string dir)
    {
        return Path.Combine(dir, "correcoes.txt");
    }
    public static Dictionary<string, string> Feitas(string dir)
    {
        var r = new Dictionary<string, string>();
        try
        {
            if (File.Exists(Arq(dir)))
                foreach (var p in File.ReadAllLines(Arq(dir))
                             .Select(x => x.Split('\t'))
                             .Where(x => x.Length == 2))
                    r[p[0]] = p[1];
        }
        catch (IOException)
        {
        }
        return r;
    }
    static void Guardar(string dir, Dictionary<string, string> f)
    {
        File.WriteAllLines(Arq(dir), f.Select(x => x.Key + "\t" + x.Value).ToArray());
    }
    public static bool Corrigir(string dir, Ponto p, Action<string> log)
    {
        var f = Feitas(dir);
        var antes = p.Corrigir();
        log("Correcao " + p.Id + ": " + (antes == null ? "FALHOU" : "ok, antes era " + antes));
        if (antes == null)
            return false;
        if (!f.ContainsKey(p.Id))
            f[p.Id] = antes;
        else if (p.Id == "unreal" || p.Id == "placaforte")
            f[p.Id] = string.Join("|", Partes(f[p.Id]).Union(Partes(antes)).ToArray());
        Guardar(dir, f);
        Preparo.Recusar(dir, p.Id, false);
        return true;
    }
    public static bool Desfazer(string dir, string id, Action<string> log)
    {
        var f = Feitas(dir);
        string v;
        if (!f.TryGetValue(id, out v))
            return false;
        bool ok = false;
        Guid g;
        if (id.StartsWith("hz:"))
            ok = PorHz(id.Substring(3), uint.Parse(v));
        else if (id == "energia")
            ok = Guid.TryParse(v, out g) && PorPlano(g);
        else if (id == "unreal")
        {
            foreach (var j in Partes(v))
                Unreal.Voltar(dir, j);
            ok = true;
        }
        else if (id == "placaforte")
        {
            PlacaForte.Desligar(Partes(v), PlacaForte.CHAVE);
            ok = true;
        }
        else if (id == "modojogo")
        {
            Registry.SetValue(GB, "AutoGameModeEnabled", int.Parse(v), RegistryValueKind.DWord);
            ok = true;
        }
        else if (id == "gravacao")
        {
            Registry.SetValue(DVR, "HistoricalCaptureEnabled", int.Parse(v), RegistryValueKind.DWord);
            ok = true;
        }
        log("Desfazer " + id + ": " + (ok ? "ok" : "FALHOU"));
        if (ok)
        {
            f.Remove(id);
            Guardar(dir, f);
            Preparo.Recusar(dir, id, true);
        }
        return ok;
    }

    public static string[] Testar(string pasta)
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, b) => o.Add((b ? "PASSOU  " : "FALHOU  ") + n);
        const string K = @"HKEY_CURRENT_USER\Software\TelaJogosTeste";
        try
        {
            Registry.SetValue(K, "x", 0, RegistryValueKind.DWord);
            Func<Ponto> p = () => Registro("teste", "T", K, "x", 0, 1, "certo", "errado");
            var a = p();
            ok("verificar: acha o ajuste errado", a.Nivel == 1 && a.Corrigir != null && a.Texto == "errado");
            ok("verificar: corrige e guarda o valor de antes",
               Corrigir(pasta, a,
                        x =>
                        {}) &&
                   1.Equals(Registry.GetValue(K, "x", null)) && Feitas(pasta)["teste"] == "0");
            ok("verificar: depois aparece certo", p().Nivel == 0 && p().Corrigir == null);
            ok("verificar: valor que nao existe nao vira problema",
               Registro("t", "T", K, "nada", 0, 1, "c", "e").Nivel == 0);
            ok("verificar: desfazer desconhecido nao faz nada", !Desfazer(pasta, "nunca",
                                                                          x =>
                                                                          {}));
            const string T = @"Software\TelaJogosTeste\p";
            PlacaForte.Ligar(new[] { "a.exe" }, T);
            ok("placa forte: so mexe no que falta e desfaz",
               string.Join(",", PlacaForte.Faltam(new[] { "a.exe", "b.exe" }, T).ToArray()) == "b.exe");
            PlacaForte.Desligar(new[] { "a.exe" }, T);
            ok("placa forte: desfez", PlacaForte.Faltam(new[] { "a.exe" }, T).Count == 1);
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\TelaJogosTeste", false);
        }
        ok("memoria boa",
           Memoria(32, 2, 26, 3200, 3200).Nivel == 0 && Memoria(32, 2, 34, 6000, 6000).Nivel == 0);
        ok("memoria lenta, pouca ou sozinha", Memoria(16, 2, 26, 2133, 2133).Nivel == 1 &&
                                                  Memoria(8, 2, 26, 3200, 3200).Nivel == 1 &&
                                                  Memoria(16, 1, 26, 3200, 3200).Nivel == 1);
        var w = Stopwatch.StartNew();
        var l = Ver(pasta);
        ok("verificar: tudo lido neste PC", l.Count >= 12 && l.All(x => x.Id != "?"));
        foreach (var x in l)
            o.Add("[" + x.Nivel + (x.Corrigir != null ? "*" : "") + "] " + x.Nome + ": " + x.Texto);
        o.Add("tempo: " + w.ElapsedMilliseconds + " ms");
        return o.ToArray();
    }
}

class PaginaPC : Panel
{
    readonly string dir;
    readonly Action<string> log;
    readonly Panel lista = new Panel { AutoScroll = true, Bounds = new Rectangle(36, 226, 902, 534) };
    readonly Label titulo, sub, meta;
    readonly Label[] pecas = new Label[3], partes = new Label[3];
    readonly Button tudo, denovo, par, esp;
    List<Ponto> pontos = new List<Ponto>();
    public bool Lido;
    public int Mal;
    public event Action Mudou;
    public PaginaPC(string d, Action<string> l)
    {
        dir = d;
        log = l;
        BackColor = Janela.Fundo;
        Size = new Size(944, 760);
        titulo = new Label { Text = "Meu PC", Bounds = new Rectangle(32, 24, 380, 36),
                             Font = new Font("Segoe UI Semibold", 18) };
        sub = Forma.Texto("Verifique o PC para começar.", new Rectangle(34, 62, 376, 22),
                          new Font("Segoe UI", 10), Janela.Claro);
        Func<string, string, int, Action, Button> bt = (ic, s0, w, f) =>
        {
            var b = (Bot)Janela.Botao(s0, new Rectangle(0, 28, w, 38), Janela.Cinza);
            b.Icone = ic;
            b.Font = new Font("Segoe UI", 9.75f);
            b.Click += (s, e) => f();
            return b;
        };
        esp = bt("espaco", "Memória", 104, () => Abre("espaco"));
        par = bt("fps", "FPS e partidas", 140, () => Abre("fps"));
        denovo = bt("verificar", "Verificar", 104, Ler);
        tudo = Janela.Botao("Otimizar tudo", new Rectangle(0, 28, 124, 38), Janela.Acento);
        tudo.Font = new Font("Segoe UI Semibold", 9.75f);
        tudo.Click += (s, e) => Tudo();
        Alinhar(false);
        Controls.Add(Forma.Fio(36, 98, 872));
        Controls.Add(Forma.Fio(36, 212, 872));
        var n = new[] { "Placa de vídeo", "Processador", "Memória" };
        for (int i = 0; i < 3; i++)
        {
            int x = 33 + i * 296;
            Controls.Add(
                Forma.Texto(n[i], new Rectangle(x, 109, 280, 18), new Font("Segoe UI", 9), Janela.Claro));
            pecas[i] = Forma.Texto("-", new Rectangle(x, 127, 280, 26), new Font("Segoe UI Semibold", 12),
                                   Color.FromArgb(255, 243, 226));
            partes[i] =
                Forma.Texto("", new Rectangle(x, 153, 280, 20), new Font("Segoe UI", 9.75f), Janela.Claro);
            Controls.Add(pecas[i]);
            Controls.Add(partes[i]);
        }
        meta = Forma.Texto("", new Rectangle(33, 182, 872, 22), new Font("Segoe UI", 9.75f),
                           Color.FromArgb(233, 219, 201));
        Controls.AddRange(new Control[] { titulo, sub, meta, par, esp, denovo, tudo, lista });
    }
    void Alinhar(bool comTudo)
    {
        tudo.Visible = comTudo;
        int x = 908;
        foreach (var b in comTudo ? new[] { tudo, denovo, par, esp } : new[] { denovo, par, esp })
        {
            x -= b.Width;
            b.Left = x;
            x -= 8;
        }
    }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Janela.RolagemEscura(lista);
    }
    void Abre(string q)
    {
        using (var f = q == "fps"     ? (Form) new JanelaPartidas(dir, log)
                       : q == "disco" ? (Form) new JanelaDisco(log)
                       : q == "longe" ? (Form) new JanelaLonge(log)
                                      : (Form) new JanelaEspaco(dir, log)) f.ShowDialog(this);
        if (Lido)
            Ler();
    }
    public void Ler()
    {
        if (!denovo.Enabled)
            return;
        denovo.Enabled = tudo.Enabled = false;
        titulo.Text = "Verificando...";
        sub.Text = "Leva alguns segundos.";
        Placa.Atualizar();
        ThreadPool.QueueUserWorkItem(
            _ =>
            {
                var l = Verifica.Ver(dir);
                try
                {
                    BeginInvoke((Action)(() => Encher(l)));
                }
                catch (InvalidOperationException)
                {
                }
            });
    }
    public void Encher(List<Ponto> l)
    {
        Lido = true;
        pontos = l;
        denovo.Enabled = tudo.Enabled = true;
        int mal = l.Count(x => x.Nivel > 0), da = l.Count(x => x.Corrigir != null);
        var feitas = Verifica.Feitas(dir);
        var eu = Maquina.Atual;
        try
        {
            File.WriteAllText(Path.Combine(dir, "verificado.txt"), DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
        }
        catch (IOException)
        {
        }
        pecas[0].Text = eu.Placa;
        pecas[1].Text = eu.Processador;
        pecas[2].Text = eu.RamGB > 0 ? eu.RamGB + " GB" : "-";
        partes[0].Text = eu.VideoGB >= 1 ? Math.Round(eu.VideoGB) + " GB de memória de vídeo" : "";
        partes[1].Text = Environment.ProcessorCount + " tarefas ao mesmo tempo";
        partes[2].Text = "de RAM instalada";
        Mal = mal;
        meta.Text = "Meta n" + Tela.Frase(Tela.TV) + ": " + eu.Meta(Tela.Grande.H, Tela.Grande.Hz) + ".";
        titulo.Text = mal == 0   ? "Tudo certo com o PC"
                      : mal == 1 ? "1 ponto para olhar"
                                 : mal + " pontos para olhar";
        sub.Text = (l.Count - mal) + " de " + l.Count + " itens em ordem." +
                   (da > 0 ? " Posso ajustar " + da + " agora." : "");
        Alinhar(da > 0);
        lista.SuspendLayout();
        lista.AutoScrollPosition = Point.Empty;
        foreach (Control c in lista.Controls.Cast<Control>().ToArray())
            c.Dispose();
        lista.Controls.Clear();
        int y = 0;
        Func<Ponto, bool> quieto = x =>
            x.Nivel == 0 && x.Corrigir == null && x.Link == null && !feitas.ContainsKey(x.Id);
        var fonte = new Font("Segoe UI", 9.75f);
        var forte = new Font("Segoe UI Semibold", 10.75f);
        Func<Ponto, bool> pede = x => x.Nivel > 0 || x.Corrigir != null;
        bool primeiro = true, outros = false;
        foreach (var x in l.Where(x => !quieto(x))
                     .OrderByDescending(x => pede(x) ? x.Corrigir != null ? 4 : x.Nivel + 1 : 0))
        {
            if (primeiro || !outros && !pede(x))
            {
                if (!primeiro)
                    y += 16;
                outros = !pede(x);
                lista.Controls.Add(Forma.Secao(outros ? "Você pode mudar" : "Precisa de atenção", -3, y));
                y += 26;
            }
            else
                lista.Controls.Add(Forma.Fio(0, y, 872));
            primeiro = false;
            var p = x;
            bool volta = feitas.ContainsKey(p.Id) && p.Nivel == 0,
                 bot = p.Corrigir != null || p.Link != null || volta;
            int w = bot ? 724 : 840,
                ht = TextRenderer
                         .MeasureText(p.Texto, fonte, new Size(w - 6, 0),
                                      TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix)
                         .Height +
                     2;
            var c =
                new Cartao { Bounds = new Rectangle(0, y + 1, 872, 32 + ht + 10), BackColor = Janela.Fundo,
                             Ponto = p.Nivel == 0 && p.Corrigir == null ? Color.FromArgb(106, 91, 76)
                                                                        : Color.FromArgb(255, 243, 226) };
            y += c.Height + 2;
            c.Controls.Add(
                Forma.Texto(p.Nome, new Rectangle(23, 9, w, 22), forte, Color.FromArgb(255, 243, 226)));
            c.Controls.Add(new Label { Text = p.Texto, Bounds = new Rectangle(23, 32, w, ht),
                                       ForeColor = Janela.Claro, Font = fonte, UseMnemonic = false });
            if (bot)
            {
                var b = Janela.Botao(volta                ? "Desfazer"
                                     : p.Corrigir != null ? "Ajustar"
                                                          : p.Botao,
                                     new Rectangle(768, (c.Height - 34) / 2, 104, 34),
                                     p.Corrigir != null ? Janela.Acento : Janela.Cinza);
                b.Font = new Font("Segoe UI Semibold", 9.5f);
                b.Click += (s, e) =>
                {
                    if (volta)
                    {
                        Verifica.Desfazer(dir, p.Id, log);
                        Ler();
                    }
                    else if (p.Corrigir != null)
                    {
                        Um(p);
                        Ler();
                    }
                    else if (p.Link.StartsWith("app:"))
                        Abre(p.Link.Substring(4));
                    else
                        try
                        {
                            Process.Start(new ProcessStartInfo(p.Link) { UseShellExecute = true });
                        }
                        catch (Exception q)
                        {
                            log("ERRO: " + q.Message);
                        }
                };
                c.Controls.Add(b);
            }
            lista.Controls.Add(c);
        }
        var certos = l.Where(quieto).ToList();
        if (certos.Count > 0)
        {
            if (y > 0)
                y += 16;
            lista.Controls.Add(Forma.Secao("Tudo em ordem", -3, y));
            y += 28;
        }
        for (int i = 0; i < certos.Count; i++)
        { // duas colunas discretas: o que esta certo nao precisa chamar atencao
            var c = new Cartao { Bounds = new Rectangle(i % 2 * 444, y + i / 2 * 50, 428, 46),
                                 BackColor = Janela.Fundo, Sinal = "certo" };
            c.Controls.Add(Forma.Texto(certos[i].Nome, new Rectangle(23, 4, 404, 20),
                                       new Font("Segoe UI Semibold", 9.75f), Color.FromArgb(233, 219, 201)));
            c.Controls.Add(Forma.Texto(certos[i].Texto, new Rectangle(23, 24, 404, 19),
                                       new Font("Segoe UI", 9), Janela.Claro));
            lista.Controls.Add(c);
        }
        if (Mudou != null)
            Mudou();
        lista.ResumeLayout();
    }
    bool Um(Ponto p)
    {
        if (!Verifica.Corrigir(dir, p, log))
        {
            MessageBox.Show(this, "Não consegui ajustar: " + p.Nome + ".", "TelaJogos");
            return false;
        }
        if (p.Id.StartsWith("hz:"))
            using (var c = new Confirma(p.Nome + " com mais Hz")) if (c.ShowDialog(this) != DialogResult.OK)
            {
                Verifica.Desfazer(dir, p.Id, log);
                return false;
            } // imagem ruim: volta sozinho
        return true;
    }
    void Tudo()
    {
        foreach (var p in pontos.Where(x => x.Corrigir != null).ToArray())
            Um(p);
        Ler();
    }
}

// Primeira vez: pede para conhecer o PC antes de abrir o app.
class BoasVindas : Form
{
    public BoasVindas()
    {
        Text = "TelaJogos";
        BackColor = Janela.Fundo;
        ForeColor = Color.FromArgb(255, 243, 226);
        Font = new Font("Segoe UI", 10.5f);
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ShowIcon = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(620, 440);
        Controls.Add(new Label { Text = "Vamos conhecer o seu PC", Bounds = new Rectangle(36, 32, 550, 46),
                                 Font = new Font("Segoe UI Semibold", 22) });
        Controls.Add(new Label { Text = "O TelaJogos olha as peças, as telas e os jogos instalados e monta " +
                                        "os ajustes para esta máquina.",
                                 Bounds = new Rectangle(38, 82, 540, 46), ForeColor = Janela.Claro });
        int y = 142;
        foreach (var t in new[] { "Peças e telas\tPlaca de vídeo, processador, memória e Hz\tpc",
                                  "Windows\tO que costuma tirar FPS e deixar o jogo travando\tverificar",
                                  "Jogos\tSteam, Epic, GOG, Xbox e os que você adicionar\tjogos" })
        {
            var p = t.Split('\t');
            var c = new Cartao { Bounds = new Rectangle(38, y, 544, 56), BackColor = Janela.Linha,
                                 Glifo = p[2], SeloCor = Janela.Cinza };
            c.Controls.Add(new Label { Text = p[0], Bounds = new Rectangle(68, 2, 124, 52),
                                       Font = new Font("Segoe UI Semibold", 10.5f),
                                       TextAlign = ContentAlignment.MiddleLeft });
            c.Controls.Add(new Label { Text = p[1], Bounds = new Rectangle(194, 2, 340, 52),
                                       ForeColor = Janela.Claro, Font = new Font("Segoe UI", 9.5f),
                                       TextAlign = ContentAlignment.MiddleLeft });
            Controls.Add(c);
            y += 64;
        }
        Controls.Add(
            new Label { Text =
                            "Nada sai do seu PC. O Windows só muda quando você clicar, e dá para desfazer.",
                        Bounds = new Rectangle(38, 340, 540, 24), ForeColor = Janela.Claro,
                        Font = new Font("Segoe UI", 9.5f) });
        var ok = Janela.Botao("Verificar meu PC", new Rectangle(38, 372, 360, 46), Janela.Acento);
        ok.Font = new Font("Segoe UI Semibold", 11.5f);
        ok.DialogResult = DialogResult.OK;
        var no = Janela.Botao("Agora não", new Rectangle(410, 372, 172, 46), Janela.Cinza);
        no.DialogResult = DialogResult.Cancel;
        Controls.Add(ok);
        Controls.Add(no);
        AcceptButton = ok;
        CancelButton = no;
    }
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Janela.BarraEscura(Handle);
    }
}
