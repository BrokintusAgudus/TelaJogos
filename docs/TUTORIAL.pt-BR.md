# Tutorial do TelaJogos

[English](TUTORIAL.md) · **Português** · [Voltar ao início](../README.pt-BR.md)

1. [Instalar](#1-instalar)
2. [Primeira vez](#2-primeira-vez)
3. [Usar com o controle](#3-usar-com-o-controle)
4. [Otimizar um jogo](#4-otimizar-um-jogo)
5. [Escolher a tela de cada jogo](#5-escolher-a-tela-de-cada-jogo)
6. [Menu por cima do jogo](#6-menu-por-cima-do-jogo)
7. [Ligar o PC direto no modo imersão](#7-ligar-o-pc-direto-no-modo-imersão)
8. [Medir o FPS](#8-medir-o-fps)
9. [Desligar ou remover](#9-desligar-ou-remover)
10. [Problemas comuns](#10-problemas-comuns)

## 1. Instalar

Precisa do Windows 10 ou 11 de 64 bits.

**Programa pronto**

1. Abra [Releases](https://github.com/BrokintusAgudus/TelaJogos/releases) e baixe `TelaJogos.exe`.
2. Ponha o arquivo numa pasta só dele, por exemplo `Documentos\TelaJogos`. O app guarda as configurações e as cópias de segurança nessa pasta.
3. Abra o `TelaJogos.exe`.

O programa não tem assinatura digital paga, então o Windows pode avisar que não conhece o autor. Se preferir não confiar no arquivo pronto, compile você mesmo: é um comando e o resultado é o mesmo programa.

**Compilar pelo código**

Não precisa instalar nada: o compilador já vem com o Windows. Baixe o código em **Code > Download ZIP**, extraia, abra o PowerShell na pasta e rode:

```powershell
powershell -ExecutionPolicy Bypass -File .\compilar.ps1
powershell -ExecutionPolicy Bypass -File .\instalar.ps1
```

O primeiro cria o programa. O segundo abre o app, põe um atalho na área de trabalho e faz ele abrir junto com o Windows.

## 2. Primeira vez

O app pergunta se pode olhar o seu PC. Clique em **Verificar meu PC**: ele lê as peças, as telas e os jogos instalados. Nada muda no Windows sem você clicar, e dá para desfazer.

Com mais de uma tela, ele pergunta se você quer **uma por vez** ou **as duas juntas**.

Depois, o app fica ao lado do relógio. Clique no ícone para abrir a janela.

### Se faltar algum jogo

1. No modo imersão, abra **Configurações > Sistema > Procurar jogos neste PC**. Na janela, fica na página **Baixar**.
2. Escolha **Varrer os discos**. Leva de alguns segundos a um minuto.
3. Tire o que não for jogo e aperte **Adicionar**.

Para ver os jogos da sua conta da Epic ou do GOG, abra o app oficial da loja e entre na conta por lá. O TelaJogos nunca pede a sua senha.

## 3. Usar com o controle

Funciona com controle de PlayStation (DualSense) e de Xbox.

Para abrir o modo imersão, aperte o **botão PS ou Xbox 3 vezes** na área de trabalho, segure **Create + Options** (View + Menu no Xbox) ou aperte Ctrl+Shift+F11.

| Botão | O que faz |
|---|---|
| Setas ou alavanca | Andar pelos jogos |
| X (A no Xbox) | Escolher. Na capa, abre a página do jogo; em **Jogar**, inicia |
| Círculo (B no Xbox) | Voltar |
| L1 e R1 | Trocar entre Jogos, Biblioteca, Aplicativos, Capturas e Troféus |
| L2 e R2 (LT e RT no Xbox) | Passar os jogos em Jogos, trocar os filtros na Biblioteca e em Troféus |
| Options (Menu no Xbox) | Energia |
| L3 (LS no Xbox), dentro dos aplicativos | Troca entre a moldura e o ponteiro de mouse |
| Mouse | A roda passa os jogos e as listas, o botão direito volta |
| PS ou Xbox | Programas abertos. Aperte de novo para voltar ao vídeo ou programa |

Para sair, escolha **Voltar para o Windows**.

Não quer os 3 toques? Desligue em **Ajustes > Botão PS 3 vezes abre o modo imersão**.

## 4. Otimizar um jogo

1. No modo imersão, escolha o jogo e suba até **Otimizar**.
2. Escolha **Resposta rápida** (mais FPS e controle respondendo antes) ou **Imagem bonita**.
3. Aperte **Jogar agora**.

O app guarda uma cópia do arquivo do jogo antes de mudar. Para desfazer, abra **Otimizar > Voltar como estava**.

Nem todo jogo deixa mudar os gráficos por fora. Nesses, o app só mostra o que escolher dentro do jogo. O tempo que aparece no botão é a meta, não uma promessa: o resultado depende do jogo e do PC.

### Otimização máxima

Nos jogos offline, **Otimizar > Otimização máxima** também liga a criação de quadros (de 2x a 4x).

1. Feche o jogo e escolha **Ligar a otimização máxima**. Na primeira vez, o app baixa o que precisa.
2. Abra o jogo. Em alguns, você também precisa ligar a geração de quadros do DLSS no menu de gráficos.
3. Para trocar entre 2x, 3x e 4x, abra o menu por cima do jogo e escolha **Quadros**.

Para cuidar de todos os jogos offline de uma vez, use **Configurações > Desempenho > Otimização máxima em todos os jogos**. O app trabalha quando não há jogo aberto, e a mesma tela devolve todos.

Para desfazer um jogo, abra a mesma tela e desligue: os arquivos originais voltam. Se o jogo fechar sozinho ou a imagem falhar, desligue. Se o antivírus bloquear um arquivo, não crie exceção para ele; deixe a Otimização máxima desligada.

### Voltar a um jogo salvo

Depois de cada partida, o app guarda uma cópia do seu progresso quando acha a pasta dos jogos salvos. Se não conhece o jogo, jogue e salve uma vez: ele vê qual pasta mudou e lembra dela. Para voltar a uma delas:

1. Feche o jogo.
2. Na página inicial, escolha o jogo e abra **Mais > Jogos salvos**.
3. Escolha a data e confirme em **Voltar para**. O progresso de agora vira outra cópia antes, então dá para desfazer.

Se a Steam perguntar quais arquivos usar, escolha os deste PC. As cópias ficam em `Documentos\TelaJogos_saves`. Para desligar: **Configurações > Jogos e telas > Copiar os jogos salvos**.

## 5. Escolher a tela de cada jogo

Na janela do app, escolha o jogo e clique na tela em que ele deve abrir. O som vai junto, e tudo volta ao normal quando o jogo fecha.

Trocou de monitor ou de TV? Use **Ajustes > Reconhecer telas de novo**.

## 6. Menu por cima do jogo

Com um jogo aberto, aperte o **botão PS ou Xbox**. Dá para compartilhar a tela, falar com amigos, abrir o navegador, tirar uma captura, controlar a música, mudar o volume de cada programa e fechar o jogo.

Escolha **TelaJogos** para entrar no app sem fechar o jogo. Para voltar, aperte o botão PS ou Xbox, ou escolha **Voltar ao jogo**.

Em **Personalizar** você escolhe o formato (gaveta à esquerda ou à direita, barra embaixo, painel no centro) e os botões, põe programas e sites e liga o FPS no canto da tela.

O jogo precisa estar em **janela sem borda**. Em tela cheia exclusiva, o Windows não deixa outra janela aparecer por cima.

### Música

O menu mostra o que está tocando. **Quadrado** pausa, **L1 e R1** trocam de música. Aperte **para a direita** (ou **para baixo**, no painel no centro) para entrar na música e usar os outros botões: aleatório, repetir e abrir o Spotify. Com o Spotify fechado, o **Quadrado** abre ele escondido e já começa a tocar. No controle de Xbox, o Quadrado é o X e L1/R1 são LB/RB.

### Desligar o controle

Segure **PS** ou o **botão Xbox** por 3 segundos, em qualquer tela. O vídeo ou o jogo continua na tela, então dá para assistir com o controle desligado. Com o DualSense num adaptador USB ou no cabo, continue segurando por uns 10 segundos: nesse caso só o próprio controle consegue se desligar. Dá para tirar essa função em Configurações, Controle.

### Amigos

No menu do jogo ou na tela inicial do modo imersão, abra **Amigos**. Com a Steam aberta e na sua conta, aparecem os seus amigos, com foto e o jogo de cada um. Escolha uma pessoa para entrar no jogo dela (quando a sala está aberta), chamar para jogar, mandar uma mensagem pronta ou escrever a sua no teclado da tela. A Steam fica quieta no fundo.

O app não pede senha e não guarda nada fora do seu PC. Discord, Xbox, Battle.net e outras lojas não deixam ler a lista de fora: cada uma tem a sua aba (L1 e R1) e abre na tela dela.

### Aviso de conquista

Ao ganhar uma conquista em um jogo da Steam, um aviso com som aparece no alto da tela, no centro. O aviso da Steam continua no canto. Prefere que o do app fique por cima do da Steam? Em **Configurações > Jogos e telas > Aviso de conquista**, escolha o canto em que a Steam mostra o dela. O da Steam pode aparecer por 1 ou 2 segundos antes de ser coberto. Conquistas que menos de 10% dos jogadores têm aparecem em dourado. Ele mostra a imagem, o nome do jogo, o total da sua conta e quantos jogadores têm aquela conquista. O app acompanha o total que a Steam guarda no PC e pergunta à Steam aberta qual foi, sem senha e sem alterar nada. Em jogos com proteção contra trapaça, ele avisa sem perguntar qual foi. Desligue ou veja um exemplo no mesmo lugar.

Em tela cheia exclusiva só o som toca, para não minimizar o jogo. O aviso durante a partida ainda é só para jogos da Steam.

### Troféus e platina

No modo imersão, vá com R1 até a aba **Troféus**. Cada jogo é uma torre, e cada conquista acende um andar. Ande com o direcional e aperte X (A no Xbox) para ver o que falta, uma por uma, com as mais fáceis primeiro. Em cada conquista, X procura uma dica em vídeo. As secretas só aparecem se você pedir.

Para incluir jogos de outras lojas, instale o GOG Galaxy, ligue as suas contas nele e deixe carregar a lista. O app lê o que o GOG Galaxy guardou no PC, sem senha. Em algumas lojas vêm só os números, sem a lista.

## 7. Ligar o PC direto no modo imersão

Ligue **Ajustes > Iniciar o modo imersão com o Windows**. Se algo der errado numa ligada, a seguinte volta a ser a normal do Windows.

Para acordar o PC pelo controle ou ligar de longe, veja [Ligar o PC pelo controle](../README.pt-BR.md#ligar-o-pc-pelo-controle).

## 8. Medir o FPS

O Windows só mostra o FPS dos jogos a quem tem essa permissão. Em **Otimizar > Medir o FPS de verdade**, aceite o aviso do Windows e reinicie o PC. Depois disso, o app compara as partidas e desfaz o ajuste que não ajudou.

## 9. Desligar ou remover

1. Em cada jogo que você otimizou, use **Voltar como estava**.
2. Em **Ajustes**, desligue **Iniciar o modo imersão com o Windows** e **Abrir junto com o Windows**.
3. Clique com o botão direito no ícone ao lado do relógio e escolha **Sair**.
4. Apague a pasta do app e o atalho.

## 10. Problemas comuns

| Problema | O que fazer |
|---|---|
| O botão PS abre a Steam ou a Game Bar junto | Na Steam, em Configurações > Controle > Configurações avançadas, desligue **Ativar atalhos do botão central para controles** e **Botão Guia coloca a Steam em primeiro plano**. Com isso, os atalhos PS + outro botão da Steam param de funcionar. Em jogos em que a Steam cuida do controle, ela ainda pode abrir. Na janela do app, em Ajustes, veja o botão "Botão PS abre" |
| O menu não aparece por cima do jogo | Ponha o jogo em janela sem borda |
| O controle não responde | Desligue e ligue o controle; o app o encontra em alguns segundos |
| Um jogo não aparece na lista | Use **Procurar jogos neste PC** (parte 2) |
| A tela engasga | No modo imersão, **Configurações > Desempenho > Efeitos visuais > Leves** |
| Outra coisa deu errado | Na janela, **Ajustes > Aplicativo > Contar um problema** copia os dados técnicos, sem o seu nome e as suas pastas, e abre a página de [Issues](https://github.com/BrokintusAgudus/TelaJogos/issues) |
