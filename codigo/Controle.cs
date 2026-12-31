// Le o controle direto do Windows (DualSense, DualShock e Xbox), sem instalar nada.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

enum Tecla
{
    Nada,
    Cima,
    Baixo,
    Esq,
    Dir,
    Ok,
    Voltar,
    Quadrado,
    Triangulo,
    L1,
    R1,
    Criar,
    Opcoes,
    PS,
    L3,
    L2,
    R2
}

// O botao PS serve para duas coisas: um toque abre a lista ou o menu, segurar desliga o controle. So da para
// saber qual foi quando ele solta.
class ToqueCurto
{
    public const int MAX = 800;
    DateTime desde;
    bool antes = true; // botao que ja estava apertado nao conta
    public void Zerar()
    {
        antes = true;
        desde = DateTime.MinValue;
    }
    public bool Passo(bool casa, DateTime t)
    {
        bool desceu = casa && !antes, subiu = !casa && antes;
        antes = casa;
        if (desceu)
            desde = t;
        if (!subiu)
            return false;
        bool foi = desde != DateTime.MinValue && (t - desde).TotalMilliseconds < MAX;
        desde = DateTime.MinValue;
        return foi;
    }
}

class Controle
{
    [StructLayout(LayoutKind.Sequential)]
    struct INFO
    {
        public int tam, flags, x, y, z, r, u, v, botoes, num, pov, r1, r2;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct XBOX
    {
        public uint pacote;
        public ushort b;
        public byte lt, rt;
        public short lx, ly, rx, ry;
        public uint sobra;
    } // esta entrada do Windows escreve 4 bytes a mais que a comum
    [DllImport("xinput1_4.dll", EntryPoint = "#100")]
    static extern int XInputGetState(int i, out XBOX s); // a mesma leitura, com o botao do meio

    // Todos os controles ligados ficam de ouvido aberto; vale o ultimo que a pessoa usou.
    class Fonte
    {
        public int Id;
        public Ouvido E;
        public bool X, Sony, Usando, Fone;
        public INFO I;
        public DateTime Usado;
    }
    List<Fonte> fontes = new List<Fonte>();
    Fonte atual;
    DateTime procurar;
    Tecla presa;
    DateTime repetir;
    int antes;
    bool primeira = true;
    readonly ToqueCurto casa = new ToqueCurto();
    public int Espera = 3;
    public bool Sony = true;
    // O receptor USB continua enumerado mesmo com o controle desligado.
    public bool SonyAtivo
    {
        get
        {
            bool vivo;
            FoneSony(out vivo);
            return vivo;
        }
    }
    public bool Ligado
    {
        get {
            return atual != null;
        }
    }
    public int Numero
    {
        get {
            return atual == null ? 0 : atual.Id;
        }
    }
    public string Nome
    {
        get {
            return atual == null ? "Nenhum controle" : Sony ? "Controle PlayStation" : "Controle Xbox";
        }
    }
    public string Todos
    {
        get {
            return string.Join(
                " + ",
                fontes.ConvertAll(f => (f.Sony ? "PlayStation" : "Xbox") + (f == atual ? " (em uso)" : ""))
                    .ToArray());
        }
    }

    // Os numeros do Xbox no mesmo formato do outro caminho, para o resto do app nao precisar saber qual
    // controle e.
    static INFO DoXbox(int bot, int lt, int rt, int lx, int ly, int rx, int ry)
    {
        int b = 0;
        int[] de = { 0x1000, 0x2000, 0x4000, 0x8000, 0x100, 0x200, 0x20, 0x10, 0x40, 0x80, 0x400 };
        for (int k = 0; k < de.Length; k++)
            if ((bot & de[k]) != 0)
                b |= 1 << k;
        if (lt > 100)
            b |= 1 << 11;
        if (rt > 100)
            b |= 1 << 12; // os gatilhos tambem valem como botao
        int v = ((bot & 2) != 0 ? 1 : 0) - ((bot & 1) != 0 ? 1 : 0),
            h = ((bot & 8) != 0 ? 1 : 0) - ((bot & 4) != 0 ? 1 : 0);
        int pov = v == 0 && h == 0 ? 65535
                  : v < 0          ? (h < 0 ? 31500 : h * 4500)
                  : v > 0          ? 18000 - h * 4500
                  : h > 0          ? 9000
                                   : 27000;
        return new INFO {
            botoes = b,     pov = pov,      x = lx + 32768,  y = 32767 - ly, z = 32768 + (lt - rt) * 128,
            u = rx + 32768, r = 32767 - ry, v = lt | rt << 8
        };
    }
    static bool Reler(Fonte f)
    {
        if (f.X)
            return Pegar(f.Id, out f.I);
        Ouvido.Estado e;
        bool vivo = f.E == null || f.E.Ler(out e) && Passar(f, e);
        return vivo;
    }
    static bool Passar(Fonte f, Ouvido.Estado e)
    {
        f.Fone = f.Sony && e.Fone;
        f.I = new INFO { botoes = e.Bot, pov = e.Pov, x = e.X, y = e.Y,
                         z = e.Z,        r = e.R,     u = e.U, v = f.Sony ? e.V : -1 };
        return true;
    }
    // Abre, le e fecha o controle sem parar em varias linhas, como no pior caso de verdade. Se a memoria
    // corromper, o processo cai e a prova nao termina.
    public static int Martelar(int seg)
    {
        var fim = DateTime.Now.AddSeconds(seg);
        int n = 0;
        var ts = new List<System.Threading.Thread>();
        for (int q = 0; q < 4; q++)
        {
            var t = new System.Threading.Thread(() =>
                                                {
                                                    while (DateTime.Now < fim)
                                                    {
                                                        var fs = Achar(new List<Fonte>(), true);
                                                        for (int k = 0; k < 20; k++)
                                                            foreach (var f in fs)
                                                                Reler(f);
                                                        foreach (var f in fs)
                                                            Soltar(f);
                                                        System.Threading.Interlocked.Increment(ref n);
                                                    }
                                                });
            t.Start();
            ts.Add(t);
        }
        foreach (var t in ts)
            t.Join();
        return n;
    }
    static bool Pegar(int k, out INFO i)
    {
        XBOX s;
        i = new INFO();
        try
        {
            if (XInputGetState(k, out s) != 0)
                return false;
        }
        catch (DllNotFoundException)
        {
            return false;
        }
        i = DoXbox(s.b, s.lt, s.rt, s.lx, s.ly, s.rx, s.ry);
        return true;
    }
    static void Soltar(Fonte f)
    {
        if (f.E != null)
            f.E.Fechar();
    }
    // Perguntar por controle que nao existe demora uns 90 ms no Windows. So a primeira vez espera; as outras
    // rodam por fora, para a tela nunca engasgar. Com um controle ja na mao, so procura de novo se algum
    // aparelho foi ligado ou desligado (e, por garantia, a cada 30 segundos): a procura segura a leitura dos
    // botoes.
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern int GetRawInputDeviceList([Out] IntPtr[] l, ref uint n, uint tam);
    static long Aparelhos()
    {
        uint n = 0, t = (uint)(2 * IntPtr.Size);
        GetRawInputDeviceList(null, ref n, t);
        if (n == 0)
            return 0;
        var l = new IntPtr[n * 2];
        int q = GetRawInputDeviceList(l, ref n, t);
        long s = q;
        for (int k = 0; k < q; k++)
            s = s * 31 + l[k * 2].ToInt64();
        return s;
    }
    // A procura completa so acontece quando um aparelho entra ou sai (e, sem nenhum controle, a cada 10
    // minutos). A do Xbox e leve e segue a cada 30 segundos.
    static bool Completa(bool tem, bool mudou, double passou)
    {
        return mudou || !tem && passou >= 600;
    }
    static bool Vale(bool mudou, double passou)
    {
        return mudou || passou >= 30;
    }
    long aparelhos;
    int depois;
    DateTime ultima, ultimaToda;
    List<Fonte> achadas;
    int procurando;
    bool procurou;
    void TalvezProcurar(DateTime t)
    {
        long a = Aparelhos();
        if (a != aparelhos)
        {
            aparelhos = a;
            depois = 3;
        }
        bool m = depois > 0;
        if (m)
            depois--;
        if (procurou && !Vale(m, (t - ultima).TotalSeconds))
            return;
        bool toda = !procurou || Completa(fontes.Count > 0, m, (t - ultimaToda).TotalSeconds);
        if (!procurou)
            depois = 0;
        ultima = t;
        if (toda)
            ultimaToda = t;
        Procurar(toda);
    }
    void Procurar(bool toda)
    {
        if (!procurou)
        {
            procurou = true;
            fontes = Achar(fontes, true);
            return;
        }
        if (System.Threading.Interlocked.Exchange(ref procurando, 1) == 1)
            return;
        var antigas = new List<Fonte>(fontes);
        System.Threading.ThreadPool.QueueUserWorkItem(
            _ =>
            {
                try
                {
                    System.Threading.Interlocked.Exchange(ref achadas, Achar(antigas, toda));
                }
                finally
                {
                    System.Threading.Interlocked.Exchange(ref procurando, 0);
                }
            });
    }
    static List<Fonte> Achar(List<Fonte> fontes, bool toda)
    {
        var n = new List<Fonte>();
        INFO i;
        for (int k = 0; k < 4; k++)
            if (Pegar(k, out i))
            {
                int q = k;
                n.Add(fontes.Find(f => f.X && f.Id == q) ??
                      new Fonte { X = true, Id = k, Usando = true, I = i });
            }
        if (!toda)
        {
            n.AddRange(fontes.FindAll(f => !f.X));
            return n;
        }
        foreach (var c in Bateria.Caminhos())
        {
            var velha = fontes.Find(f => f.E != null && !f.E.Morto &&
                                         string.Equals(f.E.Nome, c, StringComparison.OrdinalIgnoreCase));
            if (velha != null)
            {
                n.Add(velha);
                continue;
            }
            var e = Ouvido.Abrir(c);
            if (e == null)
                continue;
            var x = new Fonte { Id = 100 + n.Count, Sony = e.Sony, Usando = true, E = e };
            if (Reler(x))
                n.Add(x);
        }
        return n;
    }
    // Troca de dono so quando alguem comeca a mexer no outro. A Steam copia o PlayStation como um Xbox de
    // mentira; por isso o Xbox nao entra enquanto o PlayStation esta na mao.
    static Fonte Dono(List<Fonte> fs, Fonte a, DateTime t)
    {
        Fonte novo = null;
        bool ps = false;
        foreach (var f in fs)
        {
            bool m = Mexido(f.I.botoes, f.I.pov, f.I.x, f.I.y), comecou = m && !f.Usando;
            f.Usando = m;
            if (comecou || m && f == a)
                f.Usado = t;
            if (comecou && f != a && (novo == null || f.Sony))
                novo = f;
        }
        foreach (var f in fs)
            if (f.Sony && f != novo && (t - f.Usado).TotalMilliseconds < 300)
                ps = true;
        if (a == null || !fs.Contains(a))
        {
            foreach (var f in fs)
                if (novo == null && f.Usando)
                    novo = f;
            return novo ?? (fs.Count > 0 ? fs[fs.Count - 1] : null);
        }
        return novo != null && (novo.Sony || !ps) ? novo : a;
    }
    // So nos testes: um arquivo faz o papel do controle. Sem a variavel no ambiente, nada disto roda.
    static readonly string finge = Environment.GetEnvironmentVariable("TELAJOGOS_CONTROLE_TESTE");
    static readonly Fonte falsa =
        new Fonte { Id = 99, Sony = true, Usando = true,
                    I = new INFO { pov = 65535, x = 32768, y = 32768, z = 32768, r = 32768 } };
    bool Fingir(out INFO i)
    {
        try
        {
            var p = System.IO.File.ReadAllText(finge).Trim().Split(' ');
            if (p.Length == 2)
            {
                falsa.I.botoes = int.Parse(p[0]);
                falsa.I.pov = int.Parse(p[1]);
            }
        }
        catch (Exception)
        {
        }
        if (atual != falsa)
        {
            atual = falsa;
            Sony = true;
            primeira = false;
        }
        i = falsa.I;
        return true;
    }
    bool Ler(out INFO i)
    {
        if (finge != null)
            return Fingir(out i);
        var t = DateTime.Now;
        if (t >= procurar)
        {
            procurar = t.AddSeconds(Espera);
            TalvezProcurar(t);
        }
        var ac = System.Threading.Interlocked.Exchange(ref achadas, null);
        if (ac != null)
        {
            foreach (var f in fontes)
                if (!ac.Contains(f))
                    Soltar(f);
            fontes = ac;
        }
        if (fontes.RemoveAll(f => !Reler(f)) > 0)
            depois = Math.Max(depois, 2);
        Assumir(Dono(fontes, atual, t));
        i = atual != null ? atual.I : new INFO();
        return atual != null;
    }
    void Assumir(Fonte d)
    {
        if (d == atual)
            return;
        bool troca = atual != null && d != null && fontes.Contains(atual);
        atual = d;
        if (d == null)
            return;
        Sony = d.Sony;
        primeira = !troca;
        if (troca)
        {
            casa.Zerar();
            casa.Passo(false, DateTime.MinValue);
            antes = 0;
            presa = Tecla.Nada;
        }
    } // na troca, o botao que chamou ja vale

    // Botoes que acabaram de ser apertados. Direcao segurada repete.
    public List<Tecla> Novas()
    {
        INFO i;
        return Ler(out i) ? Interpretar(i.botoes, i.pov, i.x, i.y, DateTime.Now) : new List<Tecla>();
    }
    // Verdade se o controle esta sendo usado agora. A Steam repete o controle como teclado e mouse no
    // Windows; isso evita contar duas vezes.
    DateTime usado;
    public bool EmUso()
    {
        INFO i;
        if (Ler(out i) && Mexido(i.botoes, i.pov, i.x, i.y))
            usado = DateTime.Now;
        return (DateTime.Now - usado).TotalMilliseconds < 300;
    }
    static bool Mexido(int b, int pov, int x, int y)
    {
        return b != 0 || pov >= 0 && pov < 36000 ||
               Math.Max(Math.Abs(x - 32768), Math.Abs(y - 32768)) > 12000;
    }
    // Os dois analogicos apertados ao mesmo tempo: segurar passa a imagem para a outra tela.
    public bool Analogicos()
    {
        INFO i;
        bool leu = Ler(out i);
        if (finge != null)
            return leu && (i.botoes & 0xC00) == 0xC00;
        foreach (var f in fontes)
        {
            int m = f.Sony ? 0xC00 : 0x300;
            if ((f.I.botoes & m) == m)
                return true;
        }
        return false;
    }
    // Create + Options juntos (View + Menu no Xbox).
    public bool Combo()
    {
        INFO i;
        bool leu = Ler(out i);
        if (finge != null)
            return leu && (i.botoes & 0x300) == 0x300;
        foreach (var f in fontes)
        {
            int m = f.Sony ? 0x300 : 0xC0;
            if ((f.I.botoes & m) == m)
                return true;
        }
        return false;
    }

    // Botao PS ou Xbox apertado agora, em qualquer controle ligado.
    public bool BotaoCasa()
    {
        INFO i;
        bool leu = Ler(out i);
        if (finge != null)
            return leu && (i.botoes & 0x1000) != 0;
        foreach (var f in fontes)
            if ((f.I.botoes & (f.Sony ? 0x1000 : 0x400)) != 0)
                return true;
        return false;
    }
    // As duas perguntas acima com uma leitura so: e o que o menu escondido faz o jogo inteiro.
    public bool ComboECasa(out bool casa)
    {
        bool c = Combo();
        casa = finge != null ? atual != null && (atual.I.botoes & 0x1000) != 0 : false;
        if (finge == null)
            foreach (var f in fontes)
                if ((f.I.botoes & (f.Sony ? 0x1000 : 0x400)) != 0)
                    casa = true;
        return c;
    }
    // Os controles ligados de verdade neste instante.
    public List<Presenca.Visto> Presentes()
    {
        INFO i;
        Ler(out i);
        var l = new List<Presenca.Visto>();
        if (finge == null)
            foreach (var f in fontes)
                if (f.X || f.E != null && f.E.Vivo)
                    l.Add(new Presenca.Visto { Chave = f.X ? "x" + f.Id : f.E.Nome, Sony = f.Sony });
        return l;
    }
    public bool FoneSony(out bool vivo)
    {
        INFO i;
        Ler(out i);
        vivo = false;
        bool fone = false;
        if (finge == null)
            foreach (var f in fontes)
                if (f.Sony && f.E != null && f.E.Vivo)
                {
                    vivo = true;
                    if (f.Fone)
                        fone = true;
                }
        return fone;
    }
    public List<int> SlotsXbox()
    {
        var l = new List<int>();
        if (finge == null)
            foreach (var f in fontes)
                if (f.X)
                    l.Add(f.Id);
        return l;
    }
    // De quem e o botao do meio apertado agora: PlayStation ou nao, e o numero no Windows.
    public bool QuemCasa(out bool sony, out int id)
    {
        sony = Sony;
        id = Numero;
        foreach (var f in fontes)
            if ((f.I.botoes & (f.Sony ? 0x1000 : 0x400)) != 0)
            {
                sony = f.Sony;
                id = f.Id;
                return true;
            }
        return false;
    }
    // Controle como mouse: alavancas de -1 a 1, com folga no meio, e botoes segurados.
    public struct Agora
    {
        public bool Tem, Mexeu, Ok, Voltar, L2, R2;
        public int Bot;
        public double Lx, Ly, Rx, Ry;
    }
    public bool SoSetas; // a alavanca esquerda move o ponteiro, entao so as setas contam como direcao
    public Agora Olhar()
    {
        INFO i;
        return Ler(out i) ? Traduzir(Sony, i.botoes, i.pov, i.x, i.y, i.z, i.r, i.u) : new Agora();
    }
    public static Agora Traduzir(bool sony, int b, int pov, int x, int y, int z, int r, int u)
    {
        var a = new Agora { Tem = true, Ok = (b & (sony ? 2 : 1)) != 0, Voltar = (b & (sony ? 4 : 2)) != 0,
                            L2 = sony ? (b & 64) != 0 : z > 45000, R2 = sony ? (b & 128) != 0 : z < 20000 };
        Alavanca(x, y, out a.Lx, out a.Ly);
        Alavanca(sony ? z : u, r, out a.Rx, out a.Ry);
        a.Mexeu = b != 0 || pov >= 0 && pov < 36000 || a.Lx != 0 || a.Ly != 0 || a.Rx != 0 || a.Ry != 0;
        a.Bot = Todos16(sony, b, pov, a.L2, a.R2);
        return a;
    }
    // Todos os botoes numa ordem so, a de Mapa.BOT.
    static int Todos16(bool sony, int b, int pov, bool l2, bool r2)
    {
        var de = sony ? new[] { 1, 2, 0, 3, 4, 5, -1, -1, 10, 11, 8, 9 }
                      : new[] { 0, 1, 2, 3, 4, 5, -1, -1, 8, 9, 6, 7 };
        int r = (l2 ? 64 : 0) | (r2 ? 128 : 0);
        for (int k = 0; k < 12; k++)
            if (de[k] >= 0 && (b & 1 << de[k]) != 0)
                r |= 1 << k;
        if (pov >= 0 && pov < 36000)
        {
            if (pov >= 29250 || pov <= 6750)
                r |= 1 << 12;
            if (pov >= 11250 && pov <= 24750)
                r |= 1 << 13;
            if (pov >= 20250 && pov <= 33750)
                r |= 1 << 14;
            if (pov >= 2250 && pov <= 15750)
                r |= 1 << 15;
        }
        return r;
    }
    static void Alavanca(int x, int y, out double ox, out double oy)
    {
        double a = (x - 32768) / 32768.0, b = (y - 32768) / 32768.0, f = Math.Sqrt(a * a + b * b);
        double q = folga;
        if (f < q)
        {
            ox = oy = 0;
            return;
        }
        double g = Math.Min(1, (f - q) / (0.96 - q)) / f;
        ox = a * g;
        oy = b * g;
    }

    // Quanto do centro do analogico nao conta. O testador mede e acerta para o controle da pessoa.
    static double folga = 0.14;
    static string ArqFolga(string dir)
    {
        return System.IO.Path.Combine(Mapa.Teste ?? dir, "folga.txt");
    }
    public static double LerFolga(string dir)
    {
        double v;
        try
        {
            var a = ArqFolga(dir);
            folga = System.IO.File.Exists(a) &&
                            double.TryParse(System.IO.File.ReadAllText(a).Trim(),
                                            System.Globalization.NumberStyles.Any,
                                            System.Globalization.CultureInfo.InvariantCulture, out v) &&
                            v >= 0.05 && v <= 0.4
                        ? v
                        : 0.14;
        }
        catch (System.IO.IOException)
        {
        }
        return folga;
    }
    public static void PorFolga(string dir, bool sony, double v)
    {
        folga = v;
        try
        {
            System.IO.File.WriteAllText(ArqFolga(dir),
                                        v.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        catch (System.IO.IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    // Tudo como sai do controle, sem folga: e o que o testador mostra. Bot segue a ordem de Mapa.BOT.
    public struct Cru
    {
        public bool Tem, Sony, Casa, Toque;
        public int Bot;
        public double Lx, Ly, Rx, Ry, L2, R2;
    }
    public Cru Bruto()
    {
        INFO i;
        return Ler(out i) ? DeInfo(Sony, i) : new Cru { Sony = Sony };
    }
    static Cru DeInfo(bool sony, INFO i)
    {
        Func<int, double> e = v => Math.Max(-1, Math.Min(1, (v - 32768) / 32767.0));
        int b = i.botoes;
        bool l = (b & (sony ? 64 : 1 << 11)) != 0, r = (b & (sony ? 128 : 1 << 12)) != 0;
        double a = sony      ? i.u / 65535.0
                   : i.v < 0 ? 0
                             : (i.v & 255) / 255.0,
               d = sony      ? i.v / 65535.0
                   : i.v < 0 ? 0
                             : (i.v >> 8 & 255) / 255.0;
        return new Cru { Tem = true,
                         Sony = sony,
                         Casa = (b & (sony ? 0x1000 : 0x400)) != 0,
                         Toque = sony && (b & 0x2000) != 0,
                         Bot = Todos16(sony, b, i.pov, l, r),
                         Lx = e(i.x),
                         Ly = e(i.y),
                         Rx = e(sony ? i.z : i.u),
                         Ry = e(i.r),
                         L2 = l && a < 0.05 ? 1 : a,
                         R2 = r && d < 0.05 ? 1 : d };
    }

    public List<Tecla> Interpretar(int b, int pov, int x, int y, DateTime t)
    {
        var r = new List<Tecla>();
        var dir = Tecla.Nada;
        bool meio = (b & (Sony ? 0x1000 : 0x400)) != 0;
        if (pov >= 0 && pov < 36000)
            dir = pov >= 31500 || pov < 4500 ? Tecla.Cima
                  : pov < 13500              ? Tecla.Dir
                  : pov < 22500              ? Tecla.Baixo
                                             : Tecla.Esq;
        else if (!SoSetas)
        {
            int dx = x - 32768, dy = y - 32768;
            if (Math.Max(Math.Abs(dx), Math.Abs(dy)) > 19000)
                dir = Math.Abs(dx) > Math.Abs(dy) ? (dx > 0 ? Tecla.Dir : Tecla.Esq)
                                                  : (dy > 0 ? Tecla.Baixo : Tecla.Cima);
        }
        var ordem = Sony ? new[] { Tecla.Quadrado, Tecla.Ok,   Tecla.Voltar, Tecla.Triangulo, Tecla.L1,
                                   Tecla.R1,       Tecla.L2,   Tecla.R2,     Tecla.Criar,     Tecla.Opcoes,
                                   Tecla.Nada,     Tecla.Nada, Tecla.PS }
                         : new[] { Tecla.Ok,   Tecla.Voltar, Tecla.Quadrado, Tecla.Triangulo, Tecla.L1,
                                   Tecla.R1,   Tecla.Criar,  Tecla.Opcoes,   Tecla.Nada,      Tecla.Nada,
                                   Tecla.Nada, Tecla.L2,     Tecla.R2,       Tecla.PS };
        if (primeira)
        {
            primeira = false;
            casa.Zerar();
            casa.Passo(meio, t);
            antes = b;
            presa = dir;
            repetir = t.AddMilliseconds(420);
            return r;
        } // botao que ja estava apertado ao abrir nao conta
        if (casa.Passo(meio, t))
            r.Add(Tecla.PS);
        for (int k = 0; k < ordem.Length - 1; k++)
            if (ordem[k] != Tecla.Nada && (b & ~antes & (1 << k)) != 0)
                r.Add(ordem[k]);
        antes = b;
        if (dir != presa)
        {
            presa = dir;
            repetir = t.AddMilliseconds(420);
            if (dir != Tecla.Nada)
                r.Add(dir);
        }
        else if (dir != Tecla.Nada && t >= repetir)
        {
            repetir = t.AddMilliseconds(130);
            r.Add(dir);
        }
        return r;
    }

    public static string[] Testar()
    {
        var o = new List<string>();
        Action<string, bool> ok = (n, v) => o.Add((v ? "PASSOU  " : "FALHOU  ") + n);
        var t = new DateTime(2026, 1, 1);
        const int M = 32768, P = 65535;
        var c = new Controle();
        Func<int, int, int, int, int, string> f = (b, pov, x, y, ms) =>
            string.Join(",", c.Interpretar(b, pov, x, y, t.AddMilliseconds(ms)));
        ok("controle: botao ja apertado ao abrir nao conta",
           f(2, P, M, M, 0) == "" && f(0, P, M, M, 50) == "");
        ok("controle: X, bolinha, triangulo e quadrado",
           f(2, P, M, M, 100) == "Ok" && f(2, P, M, M, 150) == "" && f(4, P, M, M, 200) == "Voltar" &&
               f(8, P, M, M, 250) == "Triangulo" && f(1, P, M, M, 300) == "Quadrado" &&
               f(0, P, M, M, 350) == "");
        var gx = new Controle { Sony = false };
        gx.Interpretar(0, P, M, M, t);
        int xc = DoXbox(0x400, 0, 0, 0, 0, 0, 0).botoes;
        ok("controle: um toque no botao PS e no botao Xbox",
           f(4096, P, M, M, 360) == "" && f(0, P, M, M, 370) == "PS" && f(0, P, M, M, 375) == "" &&
               gx.Interpretar(xc, P, M, M, t.AddMilliseconds(50)).Count == 0 &&
               string.Join(",", gx.Interpretar(0, P, M, M, t.AddMilliseconds(200))) == "PS");
        {
            var h = new Controle();
            int q = 0;
            h.Interpretar(0, P, M, M, t);
            for (int ms = 50; ms < 11000; ms += 50)
                q += h.Interpretar(4096, P, M, M, t.AddMilliseconds(ms)).Count;
            q += h.Interpretar(0, P, M, M, t.AddMilliseconds(11000)).Count;
            ok("controle: segurar o PS para desligar nao abre nada",
               q == 0 && h.Interpretar(4096, P, M, M, t.AddMilliseconds(12000)).Count == 0 &&
                   h.Interpretar(0, P, M, M, t.AddMilliseconds(12100)).Count == 1);
            var l = new Controle();
            l.Interpretar(4096, P, M, M, t);
            ok("controle: PS que ligou o controle nao conta",
               l.Interpretar(0, P, M, M, t.AddMilliseconds(100)).Count == 0);
        }
        {
            var g = new Controle { Sony = true };
            var h = new Controle { Sony = false };
            g.Interpretar(0, P, M, M, t);
            h.Interpretar(0, P, M, M, t);
            var x1 = DoXbox(0, 255, 0, 0, 0, 0, 0);
            var x2 = DoXbox(0, 0, 255, 0, 0, 0, 0);
            ok("controle: gatilhos trocam a fileira, no PlayStation e no Xbox",
               string.Join(",", g.Interpretar(64, P, M, M, t.AddMilliseconds(50))) == "L2" &&
                   string.Join(",", g.Interpretar(128, P, M, M, t.AddMilliseconds(100))) == "R2" &&
                   string.Join(",", h.Interpretar(x1.botoes, P, M, M, t.AddMilliseconds(50))) == "L2" &&
                   string.Join(",", h.Interpretar(x2.botoes, P, M, M, t.AddMilliseconds(100))) == "R2");
            var c1 = DeInfo(false, DoXbox(0x1000, 128, 255, 32767, 0, 0, 0));
            Ouvido.Estado eo;
            var fo = new Fonte { Sony = true };
            bool leu =
                Ouvido.DaSony("0CE6", false,
                              new byte[] { 1, 0, 128, 128, 255, 200, 0, 9, 0x28, 0, 2, 0, 0, 0 }, 14, out eo);
            Passar(fo, eo);
            var c2 = DeInfo(true, fo.I);
            ok("testador: le alavancas e gatilhos nos dois tipos",
               c1.Bot == (1 | 128 | 64) && Math.Abs(c1.L2 - 0.5) < 0.01 && c1.R2 == 1 && c1.Lx > 0.99 &&
                   leu && c2.Lx < -0.99 && c2.Ry > 0.99 && Math.Abs(c2.L2 - 200 / 255.0) < 0.01 &&
                   c2.R2 == 0 && c2.Toque && (c2.Bot & 1) != 0);
        }
        ok("controle: setas", f(0, 9000, M, M, 400) == "Dir" && f(0, 27000, M, M, 450) == "Esq" &&
                                  f(0, 0, M, M, 500) == "Cima" && f(0, 18000, M, M, 550) == "Baixo" &&
                                  f(0, P, M, M, 600) == "");
        ok("controle: analogico, com folga no meio",
           f(0, P, 65000, M, 700) == "Dir" && f(0, P, 40000, M, 750) == "" &&
               f(0, P, M, 500, 800) == "Cima" && f(0, P, M, M, 850) == "");
        ok("controle: segurar a direcao repete sem disparar",
           f(0, 9000, M, M, 1000) == "Dir" && f(0, 9000, M, M, 1200) == "" &&
               f(0, 9000, M, M, 1430) == "Dir" && f(0, 9000, M, M, 1480) == "" &&
               f(0, 9000, M, M, 1570) == "Dir");
        ok("controle: so procura quando precisa",
           Vale(true, 3) && !Vale(false, 3) && Vale(false, 31) && Completa(true, true, 3) &&
               !Completa(true, false, 99999) && !Completa(false, false, 59) && Completa(false, false, 601) &&
               Aparelhos() == Aparelhos());
        {
            var leve = new List<Fonte> { new Fonte { Id = 2, Sony = true } };
            ok("controle: a procura leve nao perde o PlayStation", Achar(leve, false).Contains(leve[0]));
        }
        ok("controle: sabe quando esta em uso", Mexido(2, P, M, M) && Mexido(0, 0, M, M) &&
                                                    Mexido(0, P, 65000, M) &&
                                                    !Mexido(0, P, M + 900, M - 900));
        var e1 = Traduzir(true, 2 | 128, P, 65535, M, M, 0, M);
        var e2 = Traduzir(false, 1, P, M + 2000, M, 60000, M, 65535);
        ok("controle: vira mouse no PlayStation e no Xbox",
           e1.Ok && e1.R2 && !e1.L2 && e1.Lx > 0.99 && e1.Ry < -0.99 && e1.Rx == 0 && e2.Ok && e2.L2 &&
               !e2.R2 && e2.Lx == 0 && e2.Rx > 0.99 && !Traduzir(true, 0, P, M, M, M, M, M).Mexeu);
        ok("controle: todos os botoes na mesma ordem",
           Traduzir(true, 2 | 1 | 1024 | 512, 4500, M, M, M, M, M).Bot ==
                   (1 | 4 | 256 | 2048 | 1 << 12 | 1 << 15) &&
               Traduzir(false, DoXbox(0x1000 | 0x4000 | 0x40 | 0x10 | 2 | 4, 0, 0, 0, 0, 0, 0).botoes, 22500,
                        M, M, M, M, M)
                       .Bot == (1 | 4 | 256 | 2048 | 1 << 13 | 1 << 14));
        c = new Controle { SoSetas = true };
        f(0, P, M, M, 0);
        ok("controle: com ponteiro, so as setas contam",
           f(0, P, 65000, M, 50) == "" && f(0, 9000, M, M, 100) == "Dir");
        var xa = DoXbox(0x1000 | 0x20 | 1 | 8, 0, 255, 32767, 32767, 0, -32768);
        var xt = Traduzir(false, xa.botoes, xa.pov, xa.x, xa.y, xa.z, xa.r, xa.u);
        ok("controle: Xbox lido certo",
           xa.botoes == (1 | 64 | 1 << 12) && xa.pov == 4500 && xt.Ok && xt.R2 && !xt.L2 && xt.Lx > 0.5 &&
               xt.Ly < -0.5 && xt.Rx == 0 && xt.Ry > 0.99 && DoXbox(0, 0, 0, 0, 0, 0, 0).pov == 65535 &&
               DoXbox(4, 0, 0, 0, 0, 0, 0).pov == 27000 && DoXbox(2, 0, 0, 0, 0, 0, 0).pov == 18000 &&
               !Mexido(0, 65535, xa.u, 32767));
        INFO parado = DoXbox(0, 0, 0, 0, 0, 0, 0), aperta = DoXbox(0x1000, 0, 0, 0, 0, 0, 0);
        var fp = new Fonte { Sony = true, I = parado };
        var fx = new Fonte { X = true, I = parado };
        var fs = new List<Fonte> { fx, fp };
        var d = Dono(fs, null, t);
        bool a1 = d == fp;
        fx.I = aperta;
        d = Dono(fs, d, t.AddSeconds(1));
        bool a2 = d == fx;
        fx.I = parado;
        d = Dono(fs, d, t.AddSeconds(2));
        bool a3 = d == fx;
        fp.I = aperta;
        d = Dono(fs, d, t.AddSeconds(3));
        bool a4 = d == fp;
        fx.I = aperta;
        d = Dono(fs, d, t.AddSeconds(3.02));
        bool a5 = d == fp;
        ok("controle: dois ligados, vale o que esta na mao", a1 && a2 && a3 && a4);
        ok("controle: copia da Steam nao toma o lugar", a5);
        fs.Remove(fp);
        ok("controle: um desligou, segue no outro", Dono(fs, d, t.AddSeconds(9)) == fx);
        fp.I = new INFO { botoes = 0, pov = 65535, x = 0, y = 0 };
        fp.Usando = true;
        fx.I = parado;
        fx.Usando = false;
        fs.Add(fp);
        d = Dono(fs, fp, t.AddSeconds(20));
        fx.I = aperta;
        fp.Sony = false;
        ok("controle: um travado nao prende o outro", Dono(fs, d, t.AddSeconds(21)) == fx);
        var nc = new Controle { fontes = new List<Fonte> { fx, fp }, atual = fp };
        nc.Assumir(fx);
        ok("controle: o botao que chamou o outro controle ja vale",
           string.Join(",", nc.Interpretar(1, 65535, M, M, t)) == "Ok" && !nc.Sony);
        var z = new Controle();
        z.Novas();
        o.Add("controle agora: " + z.Nome +
              (z.Ligado ? " | ligados: " + z.Todos : " (desligado ou dormindo)"));
        return o.ToArray();
    }
}
