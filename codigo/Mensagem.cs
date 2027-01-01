// Escrever para um amigo sem sair do jogo: o teclado e do TelaJogos, e a janela da Steam nao passa na frente.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

// Ao receber uma mensagem para enviar, a Steam as vezes abre a propria conversa. Por alguns segundos, o que
// ela trouxer para a frente e recolhido.
static class SemSteam
{
    static HashSet<IntPtr> antes;
    static DateTime ate;
    public static bool Ativo
    {
        get {
            return DateTime.Now < ate;
        }
    }
    public static void Comecar(int seg = 12)
    {
        antes = new HashSet<IntPtr>(Janelas.DaSteam().Where(h => !Janelas.IsIconic(h)));
        ate = DateTime.Now.AddSeconds(seg);
    }
    public static bool Recolhe(bool ativo, bool jaEstava, bool naFrente)
    {
        return ativo && (!jaEstava || naFrente);
    }
    public static bool Passo()
    {
        if (!Ativo)
            return false;
        bool r = false;
        var fr = Janelas.GetForegroundWindow();
        foreach (var h in Janelas.DaSteam())
            if (!Janelas.IsIconic(h) && Recolhe(true, antes.Contains(h), h == fr))
            {
                Janelas.Esconder(h);
                r = true;
            }
        return r;
    }
}

partial class Inicio
{
    // ---- No modo console
    Action<string> aoMandar;
    string[] falaTec;
    static string[] Fala(Amigo a)
    {
        return new[] { a.Nome, "Escreva a mensagem", "Enviar" };
    }
    void EscreverAmigo(Amigo a)
    {
        falaTec = Fala(a);
        AbrirTeclado("", s =>
                         {});
        aoMandar = t => MandarAmigo(a, t);
    }

    partial class MenuJogo
    {
        // ---- Por cima do jogo
        Teclado tecla;
        Faixa fTecla;
        Amigo para;
        bool escritaJogo;
        bool Escrevendo { get { return escritaJogo || para != null; } }
        void EscreverGente(Amigo a)
        {
            escritaJogo = a == null;
            para = a;
            PrepararTecla();
            tecla.Fala = escritaJogo ? (Idioma.Qual == "en" ?
                new[] { "Type in game", "Up to 128 characters", "Insert" } :
                new[] { "Digitar no jogo", "Até 128 caracteres", "Inserir" }) : Fala(a);
            tecla.Busca = true;
            tecla.Abrir("");
            PeDaTecla();
            if (teste)
                return;
            fMeio.Hide();
            fBaixo.Hide();
            LugarTecla();
            VeuAtras();
        }
        void PrepararTecla()
        {
            if (tecla == null)
            {
                tecla = new Teclado();
                tecla.Entra = () =>
                {
                    if (escritaJogo)
                    {
                        string texto = tecla.Campo ?? "";
                        if (texto.Length == 0 || texto.Length > 128 || texto.Any(char.IsControl))
                        {
                            Toque.Tocar("erro");
                            return;
                        }
                        if (!teste) ConfirmarTexto(texto);
                        return;
                    }
                    var t = (tecla.Campo ?? "").Trim();
                    if (t == "")
                    {
                        Toque.Tocar("erro");
                        return;
                    }
                    var p = para;
                    LargarTecla();
                    MandarGente(p, t);
                };
                if (!teste)
                    fTecla = new Faixa(tecla.Tela);
            }
        }
        void PeDaTecla()
        {
            tecla.Pe.Children.Clear();
            Atalho0(tecla.Pe, "Digitar",
                    () =>
                    {},
                    Tecla.Ok);
            Atalho0(tecla.Pe, "Apagar", () => tecla.Usar(Tecla.Quadrado), Tecla.Quadrado);
            Atalho0(tecla.Pe, "Espaço", () => tecla.Usar(Tecla.Triangulo), Tecla.Triangulo);
            Atalho0(tecla.Pe, "Maiúscula", () => tecla.Usar(Tecla.L1), Tecla.L1);
            Atalho0(tecla.Pe, "Símbolos", () => tecla.Usar(Tecla.R1), Tecla.R1);
            Atalho0(tecla.Pe, escritaJogo ? tecla.Fala[2] : "Enviar", () => tecla.Usar(Tecla.Opcoes), Tecla.Opcoes);
            Atalho0(tecla.Pe, "Voltar", LargarTecla, Tecla.Voltar);
        }
        void LugarTecla()
        {
            if (!Escrevendo || fTecla == null)
                return;
            int w = areaMenu.Width, a = areaMenu.Height, b = (int)(a * tecla.Alt / 1080);
            fTecla.Em(areaMenu.X, areaMenu.Bottom - b, w, b);
        }
        void LargarTecla()
        {
            escritaJogo = false;
            para = null;
            if (fTecla != null)
                fTecla.Hide();
            if (aberto)
            {
                PegarFoco();
                Lugar();
            }
        }
        // Devolve verdade quando a tecla era para a mensagem.
        bool NaEscrita(Tecla t)
        {
            if (!Escrevendo)
                return false;
            if (t == Tecla.PS)
            {
                LargarTecla();
                return false;
            }
            Toque.Tocar(t == Tecla.Voltar ? "voltar" : "digitar");
            if (t == Tecla.Voltar)
                LargarTecla();
            else
                tecla.Usar(t);
            return true;
        }
        // Teclado de verdade.
        bool NaEscrita(System.Windows.Input.Key k)
        {
            if (!Escrevendo)
                return false;
            if (k == System.Windows.Input.Key.Enter)
                tecla.Usar(Tecla.Opcoes);
            else if (k == System.Windows.Input.Key.Escape)
                LargarTecla();
            else if (k == System.Windows.Input.Key.Back)
                tecla.Apagar();
            else if (k == System.Windows.Input.Key.Space)
                tecla.Escrever(" ");
            else
                return false;
            return true;
        }
    }
}
