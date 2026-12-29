// Efeitos conforme a forca do PC. O app mede o tempo de cada quadro enquanto a tela anda: se engasga, tira o
// que pesa e lembra disso. 0 completos; 1 sem animacao continua e com imagens em qualidade simples; 2 tambem
// sem transicoes.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Media;

static class Efeitos
{
    public static readonly string[] MODOS = { "auto", "completos", "leves" };
    public static string Modo = "auto";
    public static int Leve;
    public static bool Quieto; // nos testes de tela, varias copias juntas pareceriam um PC fraco
    static string Arq(string dir)
    {
        return Path.Combine(Mapa.Teste ?? dir, "efeitos.txt");
    }
    public static void Ler(string dir)
    {
        Modo = "auto";
        Leve = 0;
        try
        {
            if (File.Exists(Arq(dir)))
            {
                var c = File.ReadAllText(Arq(dir)).Trim().Split('\t');
                int n;
                if (MODOS.Contains(c[0]))
                    Modo = c[0];
                if (c.Length > 1 && int.TryParse(c[1], out n) && n >= 0 && n <= 2)
                    Leve = n;
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        if (Modo == "completos")
            Leve = 0;
        else if (Modo == "leves")
            Leve = Math.Max(1, Leve);
        else if (RenderCapability.Tier >> 16 == 0)
            Leve = 2;
    }
    public static void Guardar(string dir)
    {
        try
        {
            File.WriteAllText(Arq(dir), Modo + "\t" + Leve);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    public static void Escolher(string dir, string m)
    {
        Modo = m;
        Leve = m == "leves" ? 1 : 0;
        Guardar(dir);
    }

    // Junta trechos de pouco mais de um segundo com a tela andando. O tempo do meio nao liga para um tranco
    // solto; dois trechos ruins seguidos sao PC sem folga, e dois lisos devolvem os efeitos.
    static readonly List<double> trecho = new List<double>();
    static int ruins, bons;
    public static void Zerar()
    {
        trecho.Clear();
        ruins = bons = 0;
    }
    // Devolve true quando o nivel mudou (desceu ou recuperou).
    public static bool Reparar(double seg)
    {
        if (Modo == "completos" || seg <= 0 || seg > 0.25)
            return false;
        trecho.Add(seg);
        if (trecho.Count < 10 || trecho.Sum() < 1.2)
            return false;
        var l = trecho.OrderBy(x => x).ToList();
        double meio = l[l.Count / 2];
        trecho.Clear();
        if (meio < 0.020)
        {
            ruins = 0;
            if (Modo == "auto" && Leve > 0 && ++bons >= 2)
            {
                bons = 0;
                Leve--;
                return true;
            }
            return false;
        }
        if (meio < (Leve == 0 ? 0.026 : 0.045))
        {
            ruins = bons = 0;
            return false;
        }
        bons = 0;
        if (Leve >= 2 || ++ruins < 2)
            return false;
        ruins = 0;
        Leve++;
        return true;
    }
    public static IEnumerable<string> Testar(string d)
    {
        Func<string, bool, string> r = (n, c) => (c ? "PASSOU  " : "FALHOU  ") + "efeitos: " + n;
        var antes = Mapa.Teste;
        Mapa.Teste = null;
        string m0 = Modo;
        int l0 = Leve;
        var o = new List<string>();
        try
        {
            File.Delete(Arq(d));
            Modo = "auto";
            Leve = 0;
            Zerar();
            bool liso = false;
            for (int i = 0; i < 600; i++)
                liso |= Reparar(i % 100 == 50 ? 0.9 : 0.0167);
            o.Add(r("PC liso com um tranco solto fica completo", !liso && Leve == 0));
            Zerar();
            for (int i = 0; i < 200 && Leve == 0; i++)
                Reparar(0.040);
            int um = Leve;
            for (int i = 0; i < 200; i++)
                Reparar(0.030);
            int ainda = Leve;
            for (int i = 0; i < 200 && Leve < 2; i++)
                Reparar(0.070);
            o.Add(r("PC sem folga desce um nivel por vez", um == 1 && ainda == 1 && Leve == 2));
            Guardar(d);
            Leve = 0;
            Ler(d);
            o.Add(r("lembra o que mediu", Leve == 2 && Modo == "auto"));
            Zerar();
            for (int i = 0; i < 400 && Leve > 0; i++)
                Reparar(0.016);
            o.Add(r("PC que voltou a ficar liso recupera os efeitos", Leve == 0));
            Escolher(d, "completos");
            Zerar();
            for (int i = 0; i < 300; i++)
                Reparar(0.2);
            Ler(d);
            o.Add(r("a escolha da pessoa vale mais", Leve == 0 && Modo == "completos"));
            File.Delete(Arq(d));
        }
        finally
        {
            Mapa.Teste = antes;
            Modo = m0;
            Leve = l0;
            Zerar();
        }
        return o;
    }
}

partial class Inicio
{
    static bool Calmo
    {
        get {
            return parado0 || Efeitos.Leve >= 2;
        }
    }
    static readonly bool parado0 = !System.Windows.SystemParameters.ClientAreaAnimation;
    void Reparar(double seg)
    {
        if (!Efeitos.Quieto && Efeitos.Reparar(seg))
        {
            Efeitos.Guardar(dir);
            if (Mapa.Teste == null)
                motor0(Efeitos.Leve == 0
                           ? "Efeitos completos recuperados"
                           : "Efeitos leves, nivel " + Efeitos.Leve + ": a tela estava engasgando");
            PorEfeitos();
        }
    }
    // Desenhar em Full HD e aumentar foi medido e ficou pior sem placa de video: perde o redesenho so do
    // pedaco que mudou.
    void PorEfeitos()
    {
        bool leve = Efeitos.Leve > 0;
        RenderOptions.SetBitmapScalingMode(raiz,
                                           leve ? BitmapScalingMode.Linear : BitmapScalingMode.HighQuality);
        if (leve)
        {
            LargarZoom();
            foreach (var c in voltas)
                c.Controller.Pause();
            vivendo = false;
        }
        else
            Ritmo();
    }
}
