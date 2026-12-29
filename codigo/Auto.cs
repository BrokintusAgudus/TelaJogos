// Troca de tela sozinha: abriu um jogo, vai para a tela escolhida; fechou, volta para a de antes.
using System;
using System.Collections.Generic;

class Auto
{
    public string Destino; // tela do jogo aberto; null = desligado
    readonly Func<string, bool> ir;
    readonly Func<string, bool> conectada;
    readonly Action<string> log;
    string voltar, fui, casa;
    bool havia, primeira = true;
    int fechado;
    const int ESPERA =
        10;            // segundos sem jogo antes de voltar (alguns jogos fecham e abrem de novo ao iniciar)
    public bool Ficar; // aberto pelo modo console: a tela continua onde esta quando o jogo fecha
    const int ABRINDO = 180; // tempo para o jogo aparecer depois do botao Jogar
    public Auto(Func<string, bool> i, Func<string, bool> c, Action<string> l)
    {
        ir = i;
        conectada = c;
        log = l;
    }

    // Uma vez por segundo. Devolve um aviso para mostrar, ou null.
    public string Passo(string atual, bool aberto, bool pausado)
    {
        if (atual == null)
            return null; // tela mudando
        if (primeira)
        {
            primeira = false;
            havia = aberto;
            casa = Destino;
            return null;
        } // jogo ja aberto quando o app iniciou: nao mexe
        if (aberto)
        {
            fechado = 0;
            if (havia && Destino == casa)
                return null; // o mesmo jogo, ou outro da mesma tela
            havia = true;
            casa = Destino;
            return pausado ? null : Levar(atual);
        }
        if (!havia || ++fechado < ESPERA)
            return null;
        havia = false;
        var v = voltar;
        voltar = null;
        if (Ficar)
            return null;
        if (v == null || pausado || atual != fui || v == atual)
            return null; // o usuario trocou no meio: respeita
        bool ok = conectada(v) && ir(v);
        log("Jogo fechado, volta para " + Tela.NomeDe(v) + ": " + (ok ? "ok" : "FALHOU"));
        return null;
    }
    string Levar(string atual)
    {
        if (Destino == null)
            return null;
        if (atual == Destino)
        {
            if (voltar != null)
                fui = Destino;
            return null;
        }
        if (!conectada(Destino))
        {
            log("Troca automatica: " + Tela.NomeDe(Destino) + " nao conectada");
            return Tela.NomeDe(Destino) + " não está conectada. O jogo ficou nesta tela.";
        }
        if (!ir(Destino))
        {
            log("Troca automatica FALHOU");
            return "Não consegui mudar para " + Tela.NomeDe(Destino) + ". Use Win + P.";
        }
        if (voltar == null)
            voltar = atual;
        fui = Destino;
        log("Jogo aberto, troca para " + Tela.NomeDe(Destino));
        return null;
    }
    // Botao Jogar: troca antes de abrir o jogo.
    public string Preparar(string atual)
    {
        primeira = false;
        if (atual == null)
            return null;
        var r = Levar(atual);
        havia = true;
        casa = Destino;
        fechado = ESPERA - ABRINDO;
        return r;
    }
    public void Esquecer()
    {
        voltar = null;
    } // o usuario escolheu a tela na mao
}
