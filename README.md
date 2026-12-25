# TelaJogos

App para Windows que deixa o PC com jeito de console. Ele verifica a máquina, monta uma meta de gráficos para ela e cuida de cada jogo: tela certa, som, turbo e gráficos.

![Janela do TelaJogos](docs/janela.png)

## O que ele faz

- **Conhece o PC.** Na primeira vez, pede para verificar peças, telas, Windows e jogos. Mostra o que atrapalha, ajusta com um clique e sabe desfazer.
- **Acha os jogos.** Steam, Epic, GOG, Xbox e os que você adicionar.
- **Nomes das telas.** Lidos do próprio monitor ou TV, e a pessoa pode mudar em Ajustes.
- **Seus jogos das lojas.** Mostra os jogos da Steam e da Epic que a pessoa tem e não instalou. O botão Baixar pede a instalação à própria loja. Lê só as listas que já estão no PC, sem senha.
- **Jogos na Unreal.** Muitos guardam os gráficos num formato comum: o app baixa o que passa da meta do PC. Jogos online de competição ficam de fora.
- **Baixar.** Abre as lojas e entrega links ao navegador ou ao programa de torrent da pessoa. O app não procura jogos nem indica sites. Quem usa responde pela origem dos arquivos.
- **Tela certa para cada jogo.** Cada jogo tem a sua tela. O som vai junto para a TV.
- **Gráficos por tela.** Guarda um perfil de gráficos por tela e aplica com o jogo fechado. Jogos com ajuste: No Man's Sky, Helldivers 2, Assassin's Creed Black Flag, League of Legends, Cyberpunk 2077, Deadlock, Overwatch e Resident Evil Requiem. Os outros ganham tela certa, turbo e resumo da partida.
- **Aplicativos no modo console.** R1 abre a tela com Discord, compartilhar tela, navegador, sites de vídeo e os últimos endereços digitados. Eles rodam dentro do modo console, com os logins da pessoa. O controle vira mouse (alavanca esquerda move, direita rola, X clica) e há um teclado na tela. A chamada do Discord continua quando um jogo abre.
- **Menu por cima do jogo.** Segurar Create + Options (View + Menu no Xbox) ou Ctrl+Shift+F11 escurece o jogo e abre um painel com compartilhar, amigos, navegador, captura, som (volume do Windows) e fechar o jogo; no alto ficam a placa de vídeo, o processador, a memória e a hora. São janelas comuns do Windows: nada entra no jogo e nenhum comando é enviado a ele, fora o pedido de fechar, que só sai depois de segurar o botão por 1 segundo. O jogo não é pausado. Jogos em tela cheia exclusiva podem minimizar enquanto o menu está aberto.
- **Dois controles ligados.** O app escuta todos (PlayStation e Xbox) e segue o último que foi usado; os desenhos dos botões mudam junto.
- **Modo console.** Ao abrir, prepara o PC sozinho: programas de fundo cedem a vez, os programas marcados fecham, os gráficos dos jogos são conferidos e os ajustes seguros do Windows são feitos, sempre com como desfazer. Enquanto isso, uma abertura em 3D mostra cada jogo como uma torre, mais alta quanto mais horas jogadas; no fim elas se juntam e viram o símbolo do app. Qualquer botão pula. A tela de início é só a arte do jogo, a logo e as capas. As artes grandes vêm do endereço público da Steam, uma vez por jogo, e só o número do jogo é enviado.
- **Tela de início.** Cheia, controlada pelo DualSense ou por um controle de Xbox, com painel de desempenho e chaves para fechar programas ao jogar. Fecha quando o jogo abre e volta quando ele termina. Também abre Stremio, Steam e Xbox, muda o volume e escurece quando fica parada.
- **Gráficos que se ajustam.** Em jogos com limite de FPS, o app procura a melhor combinação: placa no máximo, baixa um ajuste; placa sobrando, sobe um. O que não aguentou fica anotado. Vale para No Man's Sky, Cyberpunk 2077 e jogos na Unreal.
- **Turbo.** Durante o jogo, programas de fundo conhecidos cedem a vez no processador e a tela não apaga. Qualquer programa pesado de fundo, como um vídeo sendo exportado, fica com um quarto do processador até o jogo fechar. Voz, som, gravação e lojas ficam livres.
- **Espaço para o jogo.** Mostra quais programas ocupam a memória da placa. Os que a pessoa marcar fecham quando o jogo abre, como num clique no X, e voltam depois. O app nunca força: quem se recusar ou perguntar algo fica aberto. Lojas, anti-trapaça e programas do Windows ficam de fora.
- **Botão PS.** Evita que a Steam e a Game Bar abram juntas em controles que mandam Windows+G.
- **Cada ajuste é provado.** Com o FPS medido, a partida seguinte julga a mudança: subiu e pesou, ou baixou e não ajudou, o app desfaz e não repete. Vale para No Man's Sky, Cyberpunk 2077, Helldivers 2, Assassin's Creed Black Flag, Resident Evil Requiem (só o DLSS) e jogos feitos na Unreal.
- **Só os jogos trazem cor.** A janela é preta, branca e cinza: menu lateral, o jogo escolhido em destaque e as capas embaixo. Ícones em traço e a marca das quatro barras, a mesma da abertura.
- **FPS e travadas.** Se a pessoa ligar em Meu PC > FPS e partidas, o app mede FPS médio, 1% piores e travadas por minuto e compara com a primeira medição. Ele só escuta os avisos de quadro do Windows (ETW), sem tocar no jogo. Precisa entrar no grupo "Usuários de log de desempenho" e reiniciar o PC uma vez. Com o FPS medido, os gráficos só baixam se a placa for a culpada.
- **Saúde do PC.** Discos, erros do Windows, memória, placa de vídeo e resumo de cada partida.

O app não lê nem altera a memória dos jogos. Em Overwatch, League of Legends, Deadlock e Helldivers 2, o turbo não mexe no processo do jogo.

## Atalhos

| Atalho | Ação |
|---|---|
| Ctrl+Shift+F9 | Trocar de tela |
| Ctrl+Shift+F10 | Abrir a janela |
| Ctrl+Shift+F11, ou segurar Create + Options (View + Menu no Xbox) | Modo console; com um jogo aberto, o menu do jogo |

## Como usar

Precisa do Windows 10 ou 11 de 64 bits. O compilador já vem com o Windows (.NET Framework 4).

```powershell
powershell -ExecutionPolicy Bypass -File .\compilar.ps1
powershell -ExecutionPolicy Bypass -File .\instalar.ps1
```

O `instalar.ps1` liga o app, cria um atalho na área de trabalho e faz ele abrir junto com o Windows.

As telas são reconhecidas sozinhas. Trocou de monitor? Use Ajustes > Reconhecer telas de novo.

O `testar.ps1` confere tudo usando cópias dos arquivos dos jogos, e precisa que os jogos da lista estejam instalados.
