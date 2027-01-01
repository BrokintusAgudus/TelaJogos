using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

partial class Inicio
{
    partial class MenuJogo
    {
        [StructLayout(LayoutKind.Sequential)]
        struct FocoTexto
        {
            public int tamanho, flags;
            public IntPtr ativa, foco, captura, menu, mover, cursor;
            public int x, y, direita, baixo;
        }
        [DllImport("user32.dll")]
        static extern bool GetGUIThreadInfo(uint thread, ref FocoTexto info);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern short VkKeyScanW(char c);

        EventWaitHandle parar;
        bool digitando, mapeado, avisouMapa;
        DateTime verMapa = DateTime.MinValue, clicou = DateTime.MinValue;
        readonly ToqueCurto par = new ToqueCurto();
        // Enquanto o menu ou o teclado esta na tela, o controle nao vira tecla dentro do jogo.
        void PararTeclas(bool sim)
        {
            if (teste)
                return;
            if (parar == null)
                parar = new EventWaitHandle(false, EventResetMode.ManualReset, Mapeador.PAUSA);
            if (sim)
                parar.Set();
            else
                parar.Reset();
        }
        // Jogo em que o controle imita o teclado: a caixa de texto e desenhada pelo jogo e o Windows nao a mostra.
        // L3 + R3 abre o teclado na hora; clicar com o ponteiro de texto tambem abre.
        bool AtalhoTexto()
        {
            var t = DateTime.Now;
            if (t >= verMapa)
            {
                verMapa = t.AddSeconds(15);
                Mapa mp;
                mapeado = ctl.Ligado && Mapa.Todos(dir).TryGetValue(nome, out mp) && mp.Ligado;
            }
            if (!mapeado)
            {
                par.Zerar();
                return false;
            }
            bool quer = par.Passo(ctl.Analogicos(), t);
            if ((GetAsyncKeyState(1) & 1) != 0 && Rato.EmTexto())
                clicou = t;
            else if (clicou != DateTime.MinValue && (t - clicou).TotalMilliseconds > 200 &&
                     GetAsyncKeyState(1) >= 0)
            {
                clicou = DateTime.MinValue;
                quer |= Rato.EmTexto();
            }
            if (!avisouMapa && tique % 20 == 0 && DoJogo(Janelas.GetForegroundWindow()))
            {
                avisouMapa = true;
                PrepararTecla(); // pronto antes, para o primeiro toque nao se perder
                Avisar(Idioma.Qual == "en" ? "Press L3 + R3 to type" : "Para digitar, aperte L3 + R3");
            }
            return quer && AbrirTexto();
        }
        bool AbrirTexto()
        {
            var h = Janelas.GetForegroundWindow();
            if (digitando || Ocupado() || !AceitaTexto(h))
                return false;
            ctl.Novas();
            Mostrar(true);
            if (!aberto || jogo != h)
                return false;
            if (alvoTexto == IntPtr.Zero)
            {
                Avisar(Idioma.Qual == "en" ? "Select the text field first" : "Selecione o campo de texto primeiro", false);
                return true;
            }
            EscreverGente(null);
            return true;
        }
        IntPtr campoVisto, alvoTexto;
        int repeticoes;
        uint pidTexto;
        bool avisouAlice;
        static IntPtr FocoAtual(IntPtr janela, out bool editavel)
        {
            editavel = false;
            var info = new FocoTexto { tamanho = Marshal.SizeOf(typeof(FocoTexto)) };
            if (janela == IntPtr.Zero || !GetGUIThreadInfo(0, ref info) || info.ativa != janela ||
                info.foco == IntPtr.Zero) return IntPtr.Zero;
            string classe = Janelas.Classe(info.foco);
            bool edit = classe.Equals("Edit", StringComparison.OrdinalIgnoreCase) ||
                classe.StartsWith("RichEdit", StringComparison.OrdinalIgnoreCase) ||
                classe.StartsWith("WindowsForms10.EDIT.", StringComparison.OrdinalIgnoreCase);
            if (edit && (Janelas.GetWindowLong(info.foco, -16) & 0x820) != 0) return IntPtr.Zero;
            editavel = edit || info.cursor == info.foco;
            return info.foco;
        }
        bool AceitaTexto(IntPtr h)
        {
            if (!DoJogo(h) || Mapa.Protegido(titulo, null) || Mapa.Protegido(nome, null)) return false;
            uint pid;
            Janelas.GetWindowThreadProcessId(h, out pid);
            string exe = Vigia.Caminho(pid);
            return !string.IsNullOrEmpty(exe) && !Mapa.Protegido(System.IO.Path.GetFileNameWithoutExtension(exe), Mapa.Raiz(exe));
        }
        bool NovoCampo(IntPtr foco, bool edit)
        {
            if (!edit || foco == IntPtr.Zero)
            {
                campoVisto = IntPtr.Zero;
                repeticoes = 0;
                return false;
            }
            if (campoVisto != foco) { campoVisto = foco; repeticoes = 0; }
            return repeticoes < 2 && ++repeticoes == 2;
        }
        static bool MesmoDestino(IntPtr jogo, IntPtr campo, uint pid, IntPtr frente, IntPtr foco, uint processo)
        {
            return jogo != IntPtr.Zero && campo != IntPtr.Zero && pid != 0 &&
                   frente == jogo && foco == campo && processo == pid;
        }
        public static void TestarEntrada(string pasta)
        {
            var m = new MenuJogo(pasta, "Alice", "Alice: Madness Returns", "19680", new[] { "AliceMadnessReturns" }) { teste = true };
            var campo = new IntPtr(123);
            if (m.NovoCampo(campo, false) || m.NovoCampo(campo, true) || !m.NovoCampo(campo, true) ||
                m.NovoCampo(campo, true) || m.NovoCampo(IntPtr.Zero, false) ||
                m.NovoCampo(campo, true) || !m.NovoCampo(campo, true)) throw new Exception("foco do teclado");
            var janela = new IntPtr(1);
            if (!MesmoDestino(janela, campo, 2, janela, campo, 2) ||
                MesmoDestino(janela, campo, 2, IntPtr.Zero, campo, 2) ||
                MesmoDestino(janela, campo, 2, janela, janela, 2) ||
                MesmoDestino(janela, campo, 2, janela, campo, 3)) throw new Exception("destino do texto");
            m.Usar(Tecla.Triangulo);
            if (!m.escritaJogo || m.para != null || m.tecla.Campo != "") throw new Exception("abrir teclado");
            m.Usar(Tecla.Ok);
            m.Usar(Tecla.Triangulo);
            m.Usar(Tecla.Quadrado);
            if (m.tecla.Campo != "q") throw new Exception("digitar e apagar");
            var tela = m.tecla.Tela;
            var tamanho = new Size(tela.Width, tela.Height);
            tela.Measure(tamanho);
            tela.Arrange(new Rect(tamanho));
            tela.UpdateLayout();
            var imagem = Folha(tela.Width, tela.Height);
            imagem.Render(tela);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(imagem));
            using (var arq = File.Create(System.IO.Path.Combine(pasta, "teclado_jogo.png"))) png.Save(arq);
            m.Usar(Tecla.Voltar);
            if (m.Escrevendo) throw new Exception("voltar do teclado");
        }
        bool CampoDoJogo()
        {
            var h = Janelas.GetForegroundWindow();
            bool edit;
            var foco = FocoAtual(h, out edit);
            if (!avisouAlice && (id == "19680" || (titulo ?? "").IndexOf("Madness Returns", StringComparison.OrdinalIgnoreCase) >= 0)
                && DoJogo(h))
            {
                avisouAlice = true;
                Avisar(Idioma.Qual == "en" ? "Game menu > Triangle / Y to type" : "Para digitar, abra o menu do jogo e aperte Triângulo / Y");
            }
            if (!NovoCampo(foco, edit) || !AceitaTexto(h) || Ocupado() ||
                Janelas.GetForegroundWindow() != h) return false;
            ctl.Novas();
            Mostrar(true);
            if (!aberto || jogo != h) return false;
            EscreverGente(null);
            return true;
        }
        void ConfirmarTexto(string texto)
        {
            var h = jogo;
            var alvo = alvoTexto;
            uint pid = pidTexto;
            if (alvo == IntPtr.Zero || !AceitaTexto(h))
            {
                Avisar(Idioma.Qual == "en" ? "Select the text field first" : "Selecione o campo de texto primeiro", false);
                return;
            }
            Fechar(() => {
                int tentativas = 0, indice = 0;
                digitando = true;
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(65) };
                Action acabou = () =>
                {
                    timer.Stop();
                    digitando = false;
                    if (!aberto)
                        PararTeclas(false);
                };
                timer.Tick += (s, e) => {
                    uint atual;
                    bool edit;
                    Janelas.GetWindowThreadProcessId(h, out atual);
                    bool destino = MesmoDestino(h, alvo, pid, Janelas.GetForegroundWindow(), FocoAtual(h, out edit), atual);
                    if (!aberto && indice == 0 && !destino && ++tentativas < 18 && atual == pid) return;
                    if (aberto || !destino || (indice == 0 && !AceitaTexto(h)) ||
                        GetAsyncKeyState(0x11) < 0 || GetAsyncKeyState(0x12) < 0 || GetAsyncKeyState(0x10) < 0)
                    {
                        acabou();
                        if (!aberto) Avisar(Idioma.Qual == "en" ? "Typing interrupted" : "Digitação interrompida", false);
                        return;
                    }
                    char c = texto[indice++];
                    if (indice == texto.Length) acabou();
                    short k = VkKeyScanW(c);
                    if (Janelas.GetForegroundWindow() != h || FocoAtual(h, out edit) != alvo)
                    {
                        acabou();
                        return;
                    }
                    if (k == -1 || (k & 0xfe00) != 0 || c > 127) Rato.Texto(c.ToString());
                    else
                    {
                        bool shift = (k & 256) != 0;
                        if (char.IsLetter(c) && System.Windows.Forms.Control.IsKeyLocked(System.Windows.Forms.Keys.CapsLock))
                            shift = !shift;
                        Rato.Digitar(k & 255, shift);
                    }
                };
                timer.Start();
            });
        }
    }
}
