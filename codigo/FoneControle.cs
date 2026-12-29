// Headset na entrada do controle: percebe quando o cabo e conectado, pergunta se quer passar o som e o
// microfone para ele (inclusive chamadas de voz como o Discord) e devolve ao tirar.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

static partial class Audio
{
    [DllImport("xinput1_4.dll", CharSet = CharSet.Unicode)]
    static extern uint XInputGetAudioDeviceIds(uint i, StringBuilder r, ref uint nr, StringBuilder c,
                                               ref uint nc);

    public static string PadraoPapel(int fluxo, int papel)
    {
        IEnumerador e = null;
        IAparelho a = null;
        try
        {
            e = (IEnumerador) new Enumerador();
            return e.GetDefaultAudioEndpoint(fluxo, papel, out a) == 0 ? Id(a) : null;
        }
        catch (COMException)
        {
            return null;
        }
        finally
        {
            if (a != null)
                Marshal.ReleaseComObject(a);
            if (e != null)
                Marshal.ReleaseComObject(e);
        }
    }
    public static bool UsarPapel(string id, int papel)
    {
        if (string.IsNullOrEmpty(id))
            return false;
        IPolitica p = null;
        try
        {
            p = (IPolitica) new Politica();
            return p.SetDefaultEndpoint(id, papel) == 0;
        }
        catch (COMException)
        {
            return false;
        }
        finally
        {
            if (p != null)
                Marshal.ReleaseComObject(p);
        }
    }
    public static string Pnp(string id, int fluxo)
    {
        return Prop(id, fluxo, "{b3f8fa53-0004-438e-9003-51a46e139bfc},2");
    }
    public static bool EhFoneControle(string pnp, string nota, bool sony)
    {
        string p = pnp ?? "", n = nota ?? "";
        if (sony)
            return Regex.IsMatch(p, @"vid(?:&0002|_)054c", RegexOptions.IgnoreCase) ||
                   Regex.IsMatch(n, @"\b(DualSense|DUALSHOCK|Wireless Controller)\b",
                                 RegexOptions.IgnoreCase);
        return Regex.IsMatch(p, @"vid(?:&0002|_)045e", RegexOptions.IgnoreCase) ||
               (Regex.IsMatch(n, @"\bXbox\b", RegexOptions.IgnoreCase) &&
                Regex.IsMatch(n, @"Controller|Controle|Headset|Adapter", RegexOptions.IgnoreCase));
    }
    static string CasarId(List<Ponto> l, string bus)
    {
        if (string.IsNullOrEmpty(bus))
            return null;
        var p = l.FirstOrDefault(x => string.Equals(x.Id, bus, StringComparison.OrdinalIgnoreCase) ||
                                      x.Id.EndsWith(bus, StringComparison.OrdinalIgnoreCase));
        return p == null ? null : p.Id;
    }
    public static bool DoControle(bool sony, IEnumerable<int> slotsXbox, out string saida, out string mic)
    {
        saida = mic = null;
        var sa = Pontos(0);
        var en = Pontos(1);
        if (!sony && slotsXbox != null)
        {
            foreach (int i in slotsXbox)
            {
                if (i < 0 || i > 3)
                    continue;
                uint nr = 256, nc = 256;
                var sr = new StringBuilder(256);
                var sc = new StringBuilder(256);
                try
                {
                    if (XInputGetAudioDeviceIds((uint)i, sr, ref nr, sc, ref nc) == 0)
                    {
                        if (saida == null)
                            saida = CasarId(sa, sr.ToString());
                        if (mic == null)
                            mic = CasarId(en, sc.ToString());
                    }
                }
                catch (DllNotFoundException)
                {
                }
                catch (EntryPointNotFoundException)
                {
                }
            }
        }
        if (saida == null)
        {
            var p = sa.FirstOrDefault(x => EhFoneControle(Pnp(x.Id, 0), x.Nota, sony));
            if (p != null)
                saida = p.Id;
        }
        if (mic == null)
        {
            var p = en.FirstOrDefault(x => EhFoneControle(Pnp(x.Id, 1), x.Nota, sony));
            if (p != null)
                mic = p.Id;
        }
        return saida != null || mic != null;
    }
    // No DualSense por USB/adaptador, a vibracao HD passa pelos canais 3 e 4 do alto-falante do controle: em
    // 0% ou mudo, os jogos ficam sem vibracao.
    public static bool GarantirHapticsDualSense(Action<string> log)
    {
        IEnumerador e = null;
        IColecao c = null;
        try
        {
            e = (IEnumerador) new Enumerador();
            string defId = Padrao();
            uint n;
            if (e.EnumAudioEndpoints(0, 1, out c) != 0 || c.GetCount(out n) != 0)
                return false;
            for (uint i = 0; i < n; i++)
            {
                IAparelho a;
                if (c.Item(i, out a) != 0)
                    continue;
                object o = null;
                try
                {
                    var id = Id(a);
                    if (string.IsNullOrEmpty(id) ||
                        string.Equals(id, defId, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (!EhFoneControle(Pnp(id, 0), Aparelho(id), true))
                        continue;
                    var g = typeof(IVolume).GUID;
                    IntPtr p;
                    if (a.Activate(ref g, 23, IntPtr.Zero, out p) != 0)
                        continue;
                    o = Marshal.GetObjectForIUnknown(p);
                    Marshal.Release(p);
                    var v = (IVolume)o;
                    float nv;
                    bool mu;
                    if (v.GetNivel(out nv) == 0 && v.GetMudo(out mu) == 0 && (nv < 0.02f || mu))
                    {
                        var ctx = Guid.Empty;
                        v.SetMudo(false, ref ctx);
                        v.SetNivel(1.0f, ref ctx);
                        if (log != null)
                            log("DualSense: volume da vibracao restaurado para 100%");
                        return true;
                    }
                }
                finally
                {
                    if (o != null)
                        Marshal.ReleaseComObject(o);
                    Marshal.ReleaseComObject(a);
                }
            }
        }
        catch (COMException)
        {
        }
        finally
        {
            if (c != null)
                Marshal.ReleaseComObject(c);
            if (e != null)
                Marshal.ReleaseComObject(e);
        }
        return false;
    }
}

// Filtra mau contato do conector P2 e nao incomoda com headset que ja estava plugado antes do app abrir.
class VigiaFone
{
    const double CALADO = 3.0, FIRME = 0.45, SUMIU = 1.8;
    DateTime comeco, desde, ultima;
    bool visto, sonyAtual;
    // +1 = acabou de conectar, -1 = desconectou, 0 = sem mudanca.
    public int Passo(bool plugado, bool sony, DateTime t, out bool eraSony)
    {
        if (comeco == DateTime.MinValue)
            comeco = t;
        bool quieto = (t - comeco).TotalSeconds < CALADO;
        if (plugado)
        {
            if (desde == DateTime.MinValue)
                desde = t;
            ultima = t;
            sonyAtual = sony;
            eraSony = sony;
            if (visto)
                return 0;
            if (quieto)
            {
                visto = true;
                return 0;
            }
            if ((t - desde).TotalSeconds < FIRME)
                return 0;
            visto = true;
            return 1;
        }
        eraSony = sonyAtual;
        if (!visto)
        {
            desde = DateTime.MinValue;
            return 0;
        }
        if ((t - ultima).TotalSeconds < SUMIU)
            return 0;
        visto = false;
        desde = DateTime.MinValue;
        return -1;
    }
}

// Troca os 3 papeis do Windows (jogos, midia e chamadas de voz como Discord) para o headset e devolve cada um
// ao tirar.
class TrocaFone
{
    readonly Func<int, HashSet<string>> ativas;
    readonly Func<int, int, string> padrao;
    readonly Func<string, int, bool> usarPapel;
    readonly Func<string, bool> escolher;
    readonly Action<string> log;
    public string Arq;
    string foneSaida, foneMic;
    string[] antes;
    public TrocaFone(Func<int, HashSet<string>> a, Func<int, int, string> p, Func<string, int, bool> up,
                     Func<string, bool> esc, Action<string> l)
    {
        ativas = a;
        padrao = p;
        usarPapel = up;
        escolher = esc;
        log = l;
    }
    void Guardar()
    {
        if (Arq == null)
            return;
        try
        {
            if (antes == null)
                File.Delete(Arq);
            else
                File.WriteAllText(Arq, (foneSaida ?? "") + "\t" + (foneMic ?? "") + "\t" +
                                           string.Join("\t", antes));
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    bool Carregar()
    {
        if (antes != null)
            return true;
        if (Arq == null || !File.Exists(Arq))
            return false;
        try
        {
            var p = File.ReadAllText(Arq).TrimEnd('\r', '\n').Split('\t');
            if (p.Length != 8)
                return false;
            foneSaida = p[0] == "" ? null : p[0];
            foneMic = p[1] == "" ? null : p[1];
            antes = p.Skip(2).ToArray();
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
    public bool TemGuardado
    {
        get {
            return Carregar();
        }
    }
    public bool JaEsta(string saida, string mic)
    {
        if (saida == null && mic == null)
            return true;
        for (int r = 0; r < 3; r++)
        {
            if (saida != null && padrao(0, r) != saida)
                return false;
            if (mic != null && padrao(1, r) != mic)
                return false;
        }
        return true;
    }
    public bool Aplicar(string saida, string mic)
    {
        if (saida == null && mic == null)
            return false;
        Carregar();
        var novo = new string[6];
        for (int f = 0; f < 2; f++)
        {
            string alvo = f == 0 ? saida : mic;
            for (int r = 0; r < 3; r++)
            {
                string p = padrao(f, r) ?? "";
                novo[f * 3 + r] = p != "" && p != alvo ? p : (antes != null ? antes[f * 3 + r] : "");
            }
        }
        bool okS = saida == null || escolher(saida), okM = mic == null || escolher(mic);
        if (!okS && !okM)
        {
            log("Headset no controle: o Windows nao aceitou a troca");
            return false;
        }
        foneSaida = saida;
        foneMic = mic;
        antes = novo;
        Guardar();
        log("Headset no controle: " + (saida != null && mic != null ? "som e microfone trocados"
                                       : saida != null              ? "som trocado"
                                                                    : "microfone trocado"));
        return true;
    }
    public void Desfazer()
    {
        if (!Carregar())
            return;
        bool mexeu = false;
        for (int f = 0; f < 2; f++)
        {
            string alvo = f == 0 ? foneSaida : foneMic;
            var disp = ativas(f);
            for (int r = 0; r < 3; r++)
            {
                string ant = antes[f * 3 + r];
                if (string.IsNullOrEmpty(ant) || ant == alvo || !disp.Contains(ant))
                    continue;
                string agr = padrao(f, r);
                if (agr == alvo || string.IsNullOrEmpty(agr) || !disp.Contains(agr))
                    if (usarPapel(ant, r))
                        mexeu = true;
            }
        }
        antes = null;
        foneSaida = foneMic = null;
        Guardar();
        if (mexeu)
            log("Headset desconectado: som e microfone de volta");
    }
}

class AvisoFone : AvisoCanto
{
    public const int LARG = 446, ALT = 114;
    public const double DURA = 12.0;
    const string SINAL = "TelaJogos_aviso_fone";
    static AvisoFone atual;
    readonly bool sony;
    readonly Controle ctl;
    readonly Action<bool> resposta;
    Mutex trava;
    Bitmap foto;
    int sel, selFeito = -1;
    double restoFeito = -1, fim = DURA, topo = LADO;
    bool respondeu, saindo;

    public static bool Aberto
    {
        get {
            Mutex m;
            if (!Mutex.TryOpenExisting(SINAL, out m))
                return false;
            m.Dispose();
            return true;
        }
    }
    protected override bool Clicavel
    {
        get {
            return true;
        }
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0021)
        {
            m.Result = new IntPtr(3);
            return;
        } // clique sem roubar o foco do jogo
        base.WndProc(ref m);
    }

    AvisoFone(bool ps, bool esq, Controle c, Action<bool> r)
    {
        sony = ps;
        Esquerda = esq;
        ctl = c;
        resposta = r;
        Cursor = Cursors.Default;
        K = Screen.PrimaryScreen.Bounds.Height / 1080f;
        topo = Application.OpenForms.OfType<AvisoControle>().Any() ? 92 : LADO;
        try
        {
            bool n;
            trava = new Mutex(true, SINAL, out n);
        }
        catch (Exception)
        {
        }
        if (ctl != null)
            ctl.Novas(); // limpa botoes anteriores
        FormClosed += (o, e) =>
        {
            if (foto != null)
                foto.Dispose();
            if (trava != null)
            {
                try
                {
                    trava.ReleaseMutex();
                }
                catch (ApplicationException)
                {
                }
                trava.Dispose();
                trava = null;
            }
            if (atual == this)
                atual = null;
        };
    }

    static RectangleF BotaoRect(int i)
    {
        return new RectangleF(62 + i * 134, 68, 124, 32);
    }
    int OndeRato(int px, int py)
    {
        float cx = px / K - FOLGA, cy = py / K - FOLGA;
        for (int i = 0; i < 2; i++)
            if (BotaoRect(i).Contains(cx, cy))
                return i;
        return -1;
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (saindo)
            return;
        int i = OndeRato(e.X, e.Y);
        Cursor = i >= 0 ? Cursors.Hand : Cursors.Default;
        if (i >= 0 && i != sel)
        {
            sel = i;
            Redesenhar();
        }
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (saindo || e.Button != MouseButtons.Left)
            return;
        int i = OndeRato(e.X, e.Y);
        if (i >= 0)
            Responder(i == 0);
    }

    void Responder(bool sim)
    {
        if (saindo)
            return;
        saindo = true;
        respondeu = true;
        if (trava != null)
        {
            try
            {
                trava.ReleaseMutex();
            }
            catch (ApplicationException)
            {
            }
            trava.Dispose();
            trava = null;
        }
        Toque.Tocar(sim ? "escolher" : "voltar");
        double t = Rel.Elapsed.TotalSeconds;
        fim = Math.Max(0, t) + Deslize.SAI;
        Bate.Start();
        if (resposta != null)
            resposta(sim);
    }
    public static void Fechar()
    {
        if (atual != null && !atual.saindo)
        {
            atual.saindo = true;
            double t = atual.Rel.Elapsed.TotalSeconds;
            atual.fim = Math.Max(0, t) + Deslize.SAI;
            atual.Bate.Start();
        }
    }

    void Redesenhar()
    {
        selFeito = -1;
        if (!Bate.Enabled)
            Bate.Start();
    }
    protected override void Quadro()
    {
        double t = Rel.Elapsed.TotalSeconds;
        if (t >= fim)
        {
            if (!respondeu && resposta != null)
                resposta(false);
            Close();
            return;
        }
        if (!saindo && ctl != null)
        {
            var novas = ctl.Novas();
            if (t >= 0.45)
            {
                if (novas.Contains(Tecla.Esq) && sel != 0)
                {
                    sel = 0;
                    Toque.Tocar("mover");
                }
                else if (novas.Contains(Tecla.Dir) && sel != 1)
                {
                    sel = 1;
                    Toque.Tocar("mover");
                }
                else if (novas.Contains(Tecla.Ok))
                {
                    Responder(sel == 0);
                    return;
                }
                else if (novas.Contains(Tecla.Voltar))
                {
                    sel = 1;
                    Responder(false);
                    return;
                }
            }
        }
        double alvoTopo = Application.OpenForms.OfType<AvisoControle>().Any() ? 92 : LADO;
        topo += (alvoTopo - topo) * 0.22;
        double fora, alfa;
        Deslize.Em(t, fim, out fora, out alfa);
        double resto = saindo ? 0 : Math.Max(0, Math.Min(1, (DURA - t) / DURA));
        double rQuant = Math.Round(resto * 40) / 40;
        if (foto == null || sel != selFeito || rQuant != restoFeito)
        {
            selFeito = sel;
            restoFeito = rQuant;
            if (foto != null)
                foto.Dispose();
            foto = Desenhar(sony, sel, rQuant, K);
        }
        Por(foto, LARG, topo, 44 * fora, alfa);
    }

    public static string Pergunta
    {
        get {
            return "Você deseja trocar o som e microfone para seu headset?";
        }
    }
    static void DesenharIcone(Graphics g)
    {
        using (var l = new Pen(CREME, 2.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawArc(l, 21, 18, 24, 22, 180, 180);
        using (var f = new SolidBrush(CREME))
        {
            using (var e1 = Canto(new RectangleF(18.5f, 27.5f, 6.5f, 13.5f), 5)) g.FillPath(f, e1);
            using (var e2 = Canto(new RectangleF(41f, 27.5f, 6.5f, 13.5f), 5)) g.FillPath(f, e2);
        }
        using (var l = new Pen(CREME, 1.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawArc(l, 21.5f, 35.5f, 14, 12, 90, 95);
        using (var f = new SolidBrush(AMBAR)) using (var m = Canto(new RectangleF(29.5f, 45f, 6f, 4f), 3))
            g.FillPath(f, m);
    }
    static void DesenharBotao(Graphics g, RectangleF r, string texto, bool ativo, bool ps, bool ok)
    {
        Color fundo = ativo ? AMBAR : Color.FromArgb(30, CREME),
              tinta = ativo ? Color.FromArgb(255, 23, 16, 14) : CREME;
        using (var p = Canto(r, 16))
        {
            using (var f = new SolidBrush(fundo)) g.FillPath(f, p);
            if (!ativo)
                using (var l = new Pen(Color.FromArgb(55, CREME), 1.1f)) g.DrawPath(l, p);
        }
        float bx = r.X + 12, by = r.Y + 7;
        using (var l = new Pen(Color.FromArgb(ativo ? 65 : 75, tinta), 1.3f))
            g.DrawEllipse(l, bx, by, 18, 18);
        if (ps)
        {
            using (var l = new Pen(tinta, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                if (ok)
                {
                    g.DrawLine(l, bx + 5.5f, by + 5.5f, bx + 12.5f, by + 12.5f);
                    g.DrawLine(l, bx + 12.5f, by + 5.5f, bx + 5.5f, by + 12.5f);
                }
                else
                    g.DrawEllipse(l, bx + 5.2f, by + 5.2f, 7.6f, 7.6f);
            }
        }
        else
        {
            using (var fb = Letra(12.5f, true)) using (var t = new SolidBrush(tinta)) using (
                var sf = new StringFormat { Alignment = StringAlignment.Center,
                                            LineAlignment = StringAlignment.Center })
                g.DrawString(ok ? "A" : "B", fb, t, new RectangleF(bx, by + 0.3f, 18, 18), sf);
        }
        using (var ft = Letra(15.5f, true))
        {
            string s = Idioma.T(texto);
            float w = Mede(s, ft);
            Escreve(g, s, ft, tinta, r.X + 32 + (r.Width - 40 - w) / 2f, r.Y + r.Height / 2f);
        }
    }
    public static Bitmap Desenhar(bool ps, int sel, double resto, float k)
    {
        return Cartao(
            LARG, ALT, k,
            g =>
            {
                DesenharIcone(g);
                using (var f = Letra(16.5f, true)) using (var t = new SolidBrush(CREME))
                    g.DrawString(Idioma.T(Pergunta), f, t, new RectangleF(62, 15, LARG - 82, 48));
                DesenharBotao(g, BotaoRect(0), "Sim", sel == 0, ps, true);
                DesenharBotao(g, BotaoRect(1), "Não", sel == 1, ps, false);
                if (resto > 0.01)
                    using (var f = new SolidBrush(Color.FromArgb(95, AMBAR))) using (
                        var p = Canto(new RectangleF(24, ALT - 4.5f, (float)((LARG - 48) * resto), 2.2f), 2))
                        g.FillPath(f, p);
            });
    }
    public static void Perguntar(bool ps, bool esquerda, Controle ctl, Action<bool> resposta)
    {
        if (Exclusiva())
            return;
        if (Deslize.Medida == null)
            Toque.Tocar("controle");
        if (atual != null)
        {
            atual.respondeu = true;
            atual.Close();
        }
        atual = new AvisoFone(ps, esquerda, ctl, resposta);
        atual.Show();
    }
    public static void Fotos(string pasta)
    {
        using (var b = Desenhar(true, 0, 0.75, 2))
            b.Save(Path.Combine(pasta, "f_headset_ps.png"), ImageFormat.Png);
        using (var b = Desenhar(false, 1, 0.4, 2))
            b.Save(Path.Combine(pasta, "f_headset_xbox.png"), ImageFormat.Png);
    }

    public static IEnumerable<string> Testar(string pasta)
    {
        Func<string, bool, string> ok = (n, v) => (v ? "PASSOU  " : "FALHOU  ") + n;
        var t = new DateTime(2026, 1, 1);
        Func<double, DateTime> q = s => t.AddSeconds(s);
        bool ps;
        var v0 = new VigiaFone();
        yield return ok("headset no controle: ja conectado ao abrir o app nao incomoda",
                        v0.Passo(true, true, q(0), out ps) == 0 && v0.Passo(true, true, q(4), out ps) == 0);
        bool saiu =
            v0.Passo(false, true, q(5), out ps) == 0 && v0.Passo(false, true, q(7), out ps) == -1 && ps;
        bool entrou = v0.Passo(true, true, q(10), out ps) == 0 &&
                      v0.Passo(true, true, q(10.5), out ps) == 1 && ps &&
                      v0.Passo(true, true, q(12), out ps) == 0;
        yield return ok("headset no controle: avisa uma vez ao conectar e percebe ao tirar", saiu && entrou);
        var v1 = new VigiaFone();
        v1.Passo(false, false, q(0), out ps);
        bool mauContato =
            v1.Passo(true, false, q(5), out ps) == 0 && v1.Passo(false, false, q(5.2), out ps) == 0 &&
            v1.Passo(true, false, q(6), out ps) == 0 && v1.Passo(true, false, q(6.5), out ps) == 1 && !ps;
        yield return ok("headset no controle: filtra mau contato rapido do pino", mauContato);

        yield return ok(
            "headset no controle: reconhece DualSense, DualShock e Xbox sem confundir outros fones",
            Audio.EhFoneControle(@"USB\VID_054C&PID_0CE6&MI_00", "Alto-falantes", true) &&
                Audio.EhFoneControle("", "DualSense Wireless Controller", true) &&
                !Audio.EhFoneControle(@"USB\VID_0B0E&PID_1234", "JBL Quantum 650 Wireless Chat", true) &&
                !Audio.EhFoneControle("", "fifine Microphone", true) &&
                Audio.EhFoneControle(@"USB\VID_045E&PID_0B12", "Headset Earphone", false) &&
                !Audio.EhFoneControle("", "JBL Quantum 650 Wireless Game", false));

        var dispS = new HashSet<string> { "jbl_jogo", "jbl_voz", "ds_som" };
        var dispM = new HashSet<string> { "fifine", "ds_mic" };
        var papeis = new string[] { "jbl_jogo", "jbl_jogo", "jbl_voz", "fifine", "fifine", "fifine" };
        var arq = Path.Combine(pasta, "fone_antes_teste.txt");
        File.Delete(arq);
        Func<TrocaFone> novo = () => new TrocaFone(f => f == 0 ? dispS : dispM, (f, r) => papeis[f * 3 + r],
                                                   (id, r) =>
                                                   {
                                                       int f = dispS.Contains(id) ? 0 : 1;
                                                       papeis[f * 3 + r] = id;
                                                       return true;
                                                   },
                                                   id =>
                                                   {
                                                       int f = dispS.Contains(id) ? 0 : 1;
                                                       for (int r = 0; r < 3; r++)
                                                           papeis[f * 3 + r] = id;
                                                       return true;
                                                   },
                                                   s =>
                                                   {}) { Arq = arq };
        var tr = novo();
        bool antes0 = !tr.JaEsta("ds_som", "ds_mic") && tr.Aplicar("ds_som", "ds_mic") &&
                      tr.JaEsta("ds_som", "ds_mic") && papeis[2] == "ds_som" && papeis[5] == "ds_mic" &&
                      File.Exists(arq);
        var tr2 = novo();
        tr2.Desfazer();
        bool voltou = papeis[0] == "jbl_jogo" && papeis[1] == "jbl_jogo" && papeis[2] == "jbl_voz" &&
                      papeis[3] == "fifine" && papeis[5] == "fifine" && !File.Exists(arq);
        yield return ok(
            "headset no controle: troca jogos e Discord (papel de voz) e devolve cada um ao tirar",
            antes0 && voltou);

        tr = novo();
        tr.Aplicar("ds_som", "ds_mic");
        papeis[0] = papeis[1] = papeis[2] = "jbl_jogo";
        tr.Desfazer();
        yield return ok("headset no controle: respeita se a pessoa trocou o som na mao",
                        papeis[2] == "jbl_jogo" && papeis[5] == "fifine");
    }
}
