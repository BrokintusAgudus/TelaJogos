<div align="center">

# TelaJogos

**O otimizador universal de jogos para Windows. Ajusta cada jogo para as peças que você tem e junta tudo em uma tela cheia feita para o controle.**

[**Baixar**](https://github.com/BrokintusAgudus/TelaJogos/releases/latest/download/TelaJogos.exe) · [Tutorial](docs/TUTORIAL.pt-BR.md) · [Segurança e Transparência](SECURITY.md) · [English](README.md)

Grátis e de código aberto · Windows 10 e 11 · Controles de PlayStation e Xbox

[![Testes](https://github.com/BrokintusAgudus/TelaJogos/actions/workflows/testes.yml/badge.svg?branch=main)](https://github.com/BrokintusAgudus/TelaJogos/actions/workflows/testes.yml)

![TelaJogos abrindo e passando pelos jogos com o controle](docs/tour.gif)

![Tela inicial atual do Modo Imersão com Downloads, Energia e nova logo](docs/home-pt.jpg)

![Nova abertura 3D nas cores da logo](docs/intro-pt.jpg)

</div>

O TelaJogos acha os jogos que você já tem, lê a sua placa de vídeo, o processador e a tela, e entrega uma tela inicial cheia para jogar do sofá. Sem teclado, sem área de trabalho e sem janela de launcher atrapalhando.

## Feito para o seu PC e para os seus jogos

![Painel Otimizar com duas metas para este PC](docs/optimize-pt.jpg)

Aperte **Otimizar** ao lado de qualquer jogo. O app lê as suas peças e mostra a meta para a sua tela: **Resposta rápida** ou **Imagem bonita**. Nada é fixo para um PC só, e um botão devolve tudo como estava.

| O seu jogo | O que o TelaJogos faz |
|---|---|
| **Qualquer jogo que ele encontra** | Abre na tela certa com o som junto, libera processador e memória enquanto você joga e mostra um resumo no fim |
| **Muitos jogos feitos na Unreal** | Também ajusta os arquivos de gráficos para o seu PC |
| **Muitos jogos feitos na Unity** | Também põe a resolução certa para a sua placa e a sua tela |
| **Jogos com perfil próprio** | Também guarda um perfil de gráficos por tela. Hoje: No Man's Sky, Helldivers 2, Assassin's Creed Black Flag, League of Legends, Cyberpunk 2077, Deadlock, Overwatch e Resident Evil Requiem |
| **Jogos antigos** | Reconhece o ano, 32 ou 64 bits e o DirectX, e deixa os menus no tamanho certo sem mudar arquivos do jogo |
| **Jogos que não deixam mudar por fora** | Diz qual meta escolher dentro do jogo |

O **Raio-x do jogo** mostra o que o app mediu e o que vale a pena mudar: memória de vídeo cheia, disco lento, travadas ou FPS acima do que a tela mostra. Ele também lista o que o app mudou no jogo.

Se você ligar a medição de FPS, as partidas seguintes conferem as mudanças nos jogos compatíveis, e o que não ajudou é desfeito.

## Otimização máxima: cada jogo ajustado para as suas peças

![Tela da Otimização máxima de um jogo](docs/max-optimization-pt.jpg)

Vai além de trocar os gráficos de alto para médio. Os estúdios ajustam cada jogo peça por peça para uma máquina. A **Otimização máxima** faz isso no seu PC, em cada jogo:

1. **Lê as suas peças.** Placa de vídeo, memória de vídeo, processador, driver, resolução e Hz da tela.
2. **Olha o jogo.** Quais arquivos ele tem, o que ele aceita e se é online.
3. **Ajusta.** Escolhe os gráficos, nos jogos que deixam, e liga a criação de quadros: o jogo calcula parte das imagens e a placa cria o resto, de 2x a 4x.
4. **Se adapta durante o jogo.** O app escolhe 2x, 3x ou 4x pela sua tela. Dá para trocar no menu por cima do jogo.
5. **Devolve tudo.** Um toque põe os arquivos originais de volta.

Medido no Resident Evil Requiem com uma RTX 4060, no mesmo ponto do jogo:

| Ajuste | Quadros que o jogo calcula | Quadros na tela |
|---|---|---|
| 1440p, 2x | 66 | 133 |
| 1440p, 3x | 56 | 170 |
| 1440p, 4x | 50 | 202 |
| 4K com DLSS Desempenho, 2x | 44 | 88 |

**O que cada PC pode usar**

| Placa de vídeo | Situação |
|---|---|
| RTX 20, 30, 40 e 50 | Funciona. Testado em uma RTX 4060 |
| AMD | Experimental: pelo próprio driver (AMD Fluid Motion Frames), pelo gerador do TelaJogos ou pelo Intel XeSS. Ainda não testado em uma placa AMD |
| Intel Arc e GTX | Experimental: pelo gerador do TelaJogos ou pelo Intel XeSS. Ainda não testado nessas placas |

### O gerador de quadros do TelaJogos (em teste)

Um gerador feito do zero, de código aberto, que não depende da marca da placa. Ele usa a imagem e a profundidade do jogo para criar os quadros que faltam até a sua tela, de 2x a 4x. Nada é baixado: ele já vem no app.

- **Onde serve:** jogos offline de 64 bits em DirectX 11 ou 12. Vulkan, OpenGL e jogos de 32 bits ainda não.
- **Como ligar:** em **Otimizar > Otimização máxima**, escolha **Usar o gerador do TelaJogos**. É por jogo e vem desligado.
- **Medido em uma RTX 4060, 1080p, tela de 100 Hz:** 50 quadros viraram cerca de 100 no Cyberpunk 2077 (teste de desempenho do jogo) e no menu do Resident Evil Requiem.
- **O que falta:** testar em placas AMD e Intel, em 4K e em mais jogos. Ele usa parte da placa de vídeo: com ela já no limite, não ajuda.

Testou em outra placa? Conte em uma [issue](https://github.com/BrokintusAgudus/TelaJogos/issues). O código está em [codigo/gerador](codigo/gerador).

**Bom saber**

- Vem desligado. Você escolhe um jogo, ou aperta **Ligar em todos os jogos** uma vez: o app cuida de todos os jogos offline que você tem e dos que instalar depois.
- Se um jogo fechar logo depois do ajuste, o app desfaz sozinho. Ele também tira a criação de quadros dos jogos que já passam do que a sua tela mostra.
- É só para jogos offline. O app procura proteção contra trapaça, confere a página do jogo na Steam e não coloca nada nos online. Se o jogo tem modo para um jogador e online sem proteção, só o driver da placa pode criar quadros.
- Jogos antigos (32 bits ou sem DirectX 11/12) não aceitam. Eles continuam com o Otimizar normal.
- Pode dar falha na imagem ou fechar alguns jogos. Desligar devolve os arquivos.
- Quadros criados deixam o movimento mais liso. Eles não fazem o controle responder mais rápido, e calcular menos quadros reais pode atrasar um pouco. Em TV de 60 Hz, 2x costuma bastar.

Fora do gerador próprio e do driver da placa, a criação de quadros usa o [MFG-Unlocker](https://github.com/dashdogy/MFG-Unlocker), de dashdogy, com arquivos oficiais do NVIDIA DLSS e do Intel XeSS. O app baixa tudo das páginas deles no GitHub quando você liga e confere se cada arquivo é o original.

## Tudo por cima do jogo

![Menu por cima do jogo com compartilhar e música](docs/overlay-pt.jpg)

Compartilhe, fale com amigos, troque a música, tire uma captura ou mude o volume de cada app sem sair da partida. São janelas comuns do Windows, separadas do jogo.

Escolha o formato: gaveta à esquerda, gaveta à direita, barra embaixo ou painel no centro.

![Os quatro formatos do menu do jogo](docs/layouts-pt.jpg)

## Todos os seus jogos em um lugar só

![Biblioteca com capas](docs/library-pt.jpg)

Steam, Epic, GOG, Xbox, Ubisoft, EA, Rockstar, Battle.net e Riot. Na Steam e na Epic, também os jogos que você tem e não instalou. Sem senha: ele lê as listas que já estão no seu PC.

## Aplicativos pelo controle

![Tela de aplicativos com Discord, Spotify, navegador e vídeo](docs/apps-pt.jpg)

Discord, Spotify, YouTube, Netflix e o navegador abrem dentro do modo imersão. Uma moldura anda de botão em botão, então você não precisa de mouse.

## O seu progresso guardado

![Jogos salvos com cópias para voltar](docs/saves-pt.jpg)

Depois de cada partida, o app guarda no seu PC uma cópia do jogo salvo. Deu algo errado? Volte a qualquer uma das 5 últimas cópias pelo controle, e desfaça se mudar de ideia. Ele acha sozinho os jogos salvos de muitos jogos da Steam, da Unity e da Unreal, e nos outros aprende a pasta depois que você joga e salva uma vez; jogos online guardam o progresso no servidor deles.

## Uma cidade com os seus jogos

![Aba Troféus: cada jogo é uma torre que acende a cada conquista](docs/trophies-pt.jpg)

Cada jogo é uma torre, e cada conquista acende um andar. Veja quanto falta para platinar, abra o jogo e siga conquista por conquista, com as mais fáceis primeiro. Platinou? O alto da torre acende, e você ganha um troféu do app.

![O que falta em um jogo, conquista por conquista](docs/platinum-pt.jpg)

As conquistas vêm da Steam e das contas que você ligou no GOG Galaxy (GOG, Epic, Xbox, Ubisoft, EA e outras). Sem senha: o app lê o que já está no seu PC. A leitura do GOG Galaxy ainda é nova e foi testada só com dados de exemplo.

## Amigos e conquistas

| Amigos | Conquistas |
|---|---|
| ![Lista de amigos](docs/friends-pt.jpg) | ![Aviso de conquista](docs/achievement-pt.jpg) |
| Veja quem está jogando, entre, convide ou escreva uma mensagem com o controle. | Um aviso com som, na cor do jogo, quando você ganha uma na Steam. |

## Quando você sai de perto, e na mesa

| Vitrine | Janela no Windows |
|---|---|
| ![Vitrine com relógio e arte dos jogos](docs/showcase-pt.jpg) | ![Janela do TelaJogos](docs/window-pt.jpg) |
| A arte dos seus jogos passa devagar com um relógio grande. | Os mesmos jogos e ajustes com mouse e teclado. |

## Comece aqui

1. [Baixe o `TelaJogos.exe`](https://github.com/BrokintusAgudus/TelaJogos/releases/latest/download/TelaJogos.exe), ou [compile pelo código](docs/TUTORIAL.pt-BR.md#1-instalar) com um comando.
2. Ponha numa pasta só dele e abra. Ele oferece verificar o seu PC primeiro.
3. Na área de trabalho, aperte o botão PS ou Xbox 3 vezes para abrir o modo imersão.

O **[tutorial completo](docs/TUTORIAL.pt-BR.md)** ensina o controle, a otimização, as telas, o menu no jogo, os problemas comuns e como remover o app.

<details>
<summary><b>Ver tudo o que ele faz</b></summary>

- **Conhece o PC.** Na primeira vez, pede para verificar peças, telas, Windows e jogos. Mostra o que atrapalha, ajusta com um clique e sabe desfazer.
- **Acha os jogos.** Steam, Epic, GOG, Xbox, Ubisoft, EA, Rockstar, Battle.net, Riot e os que você adicionar.
- **Nomes das telas.** Lidos do próprio monitor ou TV, e a pessoa pode mudar em Ajustes.
- **Seus jogos das lojas.** Mostra os jogos da Steam e da Epic que a pessoa tem e não instalou. O botão Baixar pede a instalação à própria loja. Lê só as listas que já estão no PC, sem senha.
- **Jogos na Unreal.** Muitos guardam os gráficos num formato comum: o app baixa o que passa da meta do PC. Jogos online de competição ficam de fora.
- **Baixar.** Abre as lojas e entrega links ao navegador ou ao programa de torrent da pessoa. O app não procura jogos nem indica sites. Quem usa responde pela origem dos arquivos.
- **Tela certa para cada jogo.** Cada jogo tem a sua tela. O som vai junto para a TV.
- **Gráficos por tela.** Guarda um perfil de gráficos por tela e aplica com o jogo fechado. Jogos com ajuste: No Man's Sky, Helldivers 2, Assassin's Creed Black Flag, League of Legends, Cyberpunk 2077, Deadlock, Overwatch e Resident Evil Requiem. Os outros ganham tela certa, turbo e resumo da partida.
- **Aplicativos no modo imersão.** R1 abre a tela com Discord, compartilhar tela, navegador, sites de vídeo e os últimos endereços digitados. Eles rodam dentro do modo imersão, com os logins da pessoa. O controle vira mouse (alavanca esquerda move, direita rola, X clica) e há um teclado na tela. A chamada do Discord continua quando um jogo abre.
- **Digitar no jogo com o controle.** Selecione o campo no jogo. O teclado aparece quando o Windows reconhece o campo editável e há um controle conectado. Se o jogo desenhar o próprio campo, abra o menu do TelaJogos com Create + Options ou View + Menu e aperte Triângulo/Y. Escolha **Inserir** para digitar no campo original. Confirme no próprio jogo. Voltar cancela. O recurso evita campos de senha padrão do Windows e jogos identificados como protegidos. Não use para senhas.
- **Perfis por jogo.** Em Configurações → Controle → Perfis por jogo, os modos Ação e Mouse guardam botões e velocidades separados. Escolha Deixar como está para usar o controle nativo.
- **DS5Dongle.** Em Aplicativos ou Configurações → Controle, o painel lê o DualSense por USB-C ou DS5Dongle. O antigo atalho do Hub abre o painel integrado.
- **Menu por cima do jogo.** Segurar Create + Options (View + Menu no Xbox) ou Ctrl+Shift+F11 escurece o jogo e abre um painel com compartilhar, amigos, navegador, captura, som (volume do Windows) e fechar o jogo; no alto ficam a placa de vídeo, o processador, a memória e a hora. São janelas comuns do Windows, separadas do jogo e o pedido de fechar só sai depois de segurar o botão por 1 segundo. O jogo não é pausado. Jogos em tela cheia exclusiva podem minimizar enquanto o menu está aberto.
- **Entrar no app com o jogo aberto.** O botão TelaJogos desse menu abre a tela inicial sem fechar o jogo. O botão PS, ou "Voltar ao jogo", devolve você para onde estava.
- **O jogo aparece pronto.** A tela de carregamento cobre tudo até o jogo ocupar a tela; launcher e avisos que pedem resposta continuam passando na frente.
- **Otimizar para o seu PC.** Um botão ao lado de Jogar lê a placa, o processador e a tela e oferece dois jeitos: Resposta rápida (meta de 100 FPS ou mais, até 10 ms por quadro) e Imagem bonita (o que a tela mostra, com a melhor qualidade). Com o FPS medido, as partidas seguintes acertam os gráficos até chegar na meta. Ele nunca sobe a resolução sem folga provada, e diz quando o jogo já está no melhor ponto. Dá para voltar como estava. Em jogos que não deixam mudar os gráficos por fora, ele diz o que escolher dentro do jogo.
- **Som separado.** No menu do jogo: volume de cada programa, saída de som e microfone.
- **Menu do seu jeito.** Em Personalizar, a pessoa escolhe um dos quatro formatos, escolhe e ordena os botões do menu do jogo, põe programas e sites e liga o FPS num canto da tela.
- **Dois controles ligados.** O app escuta todos (PlayStation e Xbox) e segue o último que foi usado; os desenhos dos botões mudam junto.
- **Modo imersão.** Ao abrir, prepara o PC sozinho: programas de fundo cedem a vez, os programas marcados fecham, os gráficos dos jogos são conferidos e os ajustes seguros do Windows são feitos, sempre com como desfazer. Enquanto isso, uma abertura em 3D mostra cada jogo como uma torre, mais alta quanto mais horas jogadas; no fim elas se juntam e viram o símbolo do app. Qualquer botão pula. A tela de início é só a arte do jogo, a logo e as capas. As artes grandes vêm do endereço público da Steam, uma vez por jogo, e só o número do jogo é enviado.
- **Tela de início.** Cheia, controlada pelo DualSense ou por um controle de Xbox, com painel de desempenho e chaves para fechar programas ao jogar. Fecha quando o jogo abre e volta quando ele termina. Também abre Stremio, Steam e Xbox, muda o volume e escurece quando fica parada.
- **Gráficos que se ajustam.** Em jogos com limite de FPS, o app procura a melhor combinação: placa no máximo, baixa um ajuste; placa sobrando, sobe um. O que não aguentou fica anotado. Vale para No Man's Sky, Cyberpunk 2077 e jogos na Unreal.
- **Turbo.** Durante o jogo, programas de fundo conhecidos cedem a vez no processador e a tela não apaga. Qualquer programa pesado de fundo, como um vídeo sendo exportado, fica com um quarto do processador até o jogo fechar. Voz, som, gravação e lojas ficam livres.
- **Espaço para o jogo.** Mostra quais programas ocupam a memória da placa. Os que a pessoa marcar fecham quando o jogo abre, como num clique no X, e voltam depois. O app nunca força: quem se recusar ou perguntar algo fica aberto. Lojas, anti-trapaça e programas do Windows ficam de fora.
- **Botão PS.** Com um jogo aberto, o botão PS ou Xbox abre e fecha só o menu do TelaJogos. O app também evita que a Steam e a Game Bar abram juntas em controles que mandam Windows+G.
- **Cada ajuste é provado.** Com o FPS medido, a partida seguinte julga a mudança: subiu e pesou, ou baixou e não ajudou, o app desfaz e não repete. Vale para No Man's Sky, Cyberpunk 2077, Helldivers 2, Assassin's Creed Black Flag, Resident Evil Requiem (só o DLSS) e jogos feitos na Unreal.
- **Só os jogos trazem cor.** A janela é preta, branca e cinza: menu lateral, o jogo escolhido em destaque e as capas embaixo. Ícones em traço e a marca das quatro barras, a mesma da abertura.
- **FPS e travadas.** Se a pessoa ligar em Meu PC > FPS e partidas, o app mede FPS médio, 1% piores e travadas por minuto e compara com a primeira medição. Ele só escuta os avisos de quadro do Windows (ETW), sem tocar no jogo. Precisa entrar no grupo "Usuários de log de desempenho" e reiniciar o PC uma vez. Com o FPS medido, os gráficos só baixam se a placa for a culpada.
- **Downloads no próprio app.** Mostra o jogo, a porcentagem, a velocidade e o tempo que falta, também em um aviso pequeno no canto da tela, sem abrir a Steam. Ao terminar, o PC pode ficar ligado, suspender ou desligar, com 60 segundos para cancelar.
- **Standby que baixa.** A tela apaga, os downloads continuam e o PC dorme quando eles acabam.
- **Timer para desligar.** Suspende ou desliga depois de 30 minutos a 3 horas, com aviso de 60 segundos para cancelar.
- **Inicia com o Windows.** Opcional: o PC liga direto no modo imersão. Fica em Ajustes e, no modo imersão, em Configurações, Sistema. Com isso ligado, o app também tira a espera que o Windows faz antes de abrir os programas do início e cobre a tela assim que começa. Desligou, tudo volta como estava.
- **Tela de carregamento.** Ao abrir um aplicativo, uma tela cobre tudo até o conteúdo dele estar pronto. Ao voltar para o modo imersão, o aplicativo fica recolhido, sem aparecer atrás.
- **Modo imersão completo.** Com "Iniciar o modo imersão com o Windows" ligado, o TelaJogos abre antes da área de trabalho, que carrega escondida atrás dele. A área de trabalho e a barra ficam escondidas também com o jogo abrindo, rodando e fechando. Para ir ao Windows, use Energia > "Voltar para o Windows" ou, com um jogo aberto, Ctrl+Shift+F12. A cada ligada, o app primeiro devolve o início normal do Windows e só assume de novo depois que o modo imersão abriu bem: se algo falhar, a ligada seguinte é a comum. Nesse modo a tecla Windows chama o TelaJogos ou o menu do jogo, e não o menu Iniciar; painéis de fone e mouse só abrem depois que o TelaJogos está pronto. "Voltar para o Windows" devolve tudo ao normal, com o jogo recolhido.
- **Launcher dentro do app.** Enquanto o jogo abre, a arte dele cobre a tela e a janela do launcher fica sozinha no meio. Ali o controle vira mouse, menos nos jogos com anti-trapaça, e para assim que o jogo aparece.
- **Trocar de programa pelo controle.** O botão PS ou Xbox mostra os programas abertos. Dá para ir a um deles, com o controle virando mouse, ou fechar.
- **Uma tela por vez ou as duas juntas.** O app pergunta na primeira vez e cumpre: apaga a que não está em uso, ou deixa as duas e só muda qual é a principal. Dá para mudar em Ajustes.
- **O jogo cobre a tela inteira e fica na frente.** Se o Windows voltar a TV para outra resolução, o app corrige. Se outro programa ficar na frente, o jogo vem.
- **Biblioteca.** Todos os jogos que você tem na Steam e na Epic, instalados ou não, com capas, filtros, busca que filtra enquanto você digita e sorteio. Dá para baixar sem sair do modo imersão: a janela da Steam abre por cima e o controle move o ponteiro.
- **O fundo acompanha o jogo.** Na Biblioteca e nas Capturas, a tela pega as cores da capa ou da foto escolhida. As capturas abrem em galeria: a foto grande, o jogo e a data ao lado, as outras numa fita.
- **Sons com modo noturno.** Sons curtos e suaves em cada ação. Das 22h às 7h eles ficam bem baixinhos sozinhos; dá para deixar o noturno sempre ligado ou desligar os sons. O volume do jogo nunca muda.
- **Controle em jogos que não aceitam controle.** Cada botão vira uma tecla, uma alavanca anda e a outra mira, ou a alavanca move o ponteiro. Dá para mudar todos os botões. Nunca funciona em jogo com anti-trapaça. No League of Legends, o app só completa os botões de controle na configuração do próprio jogo (modo WASD), com cópia e desfazer.
- **Amigos.** Os seus amigos da Steam com foto e jogo, na tela inicial e por cima do jogo: entrar, chamar, mandar mensagem pronta ou escrever uma com o controle, sem abrir a Steam. Sem senha, lido da Steam já aberta no PC. Discord e outras lojas abrem na tela delas.
- **Aviso de conquista.** Animado e com som, quando você ganha uma em um jogo da Steam. Você escolhe: no alto e no centro, ou no canto, por cima do aviso da Steam.
- **Troféus.** Uma aba com o que falta para platinar cada jogo, dica em vídeo para cada conquista e 15 troféus do próprio app.
- **Conquistas.** A tela inicial mostra quantas você tem em cada jogo da Steam, as últimas e as mais fáceis que faltam. Só lê o que a Steam já guardou no PC.
- **Vitrine dos jogos.** Parado 5 minutos, o modo imersão passa devagar pela arte dos jogos. Depois de mais 30, fica escuro para proteger a tela.
- **Jogos no disco.** Lista os jogos da Steam por tamanho e mostra os que estão sem abrir há 3 meses. Desinstalar passa sempre pela pergunta da própria Steam.
- **Ligar de longe.** Em Meu PC, mostra o que já está pronto e o que falta para ligar o PC pelo controle ou pela rede.
- **Bateria do controle.** Aparece no alto do modo imersão quando o controle informa a carga.
- **Resolução da tela pelo jogo.** Se o jogo não roda na resolução da TV, a TV muda para a do jogo, para o menu abrir por cima sem minimizar nada. Depois tudo volta.
- **Iniciadores.** Jogo que abre um iniciador antes troca de tela já nele.
- **Configurações sem sair do modo.** Som (volume, saída, estéreo ou surround, qualidade, sons do app), desempenho (silencioso, equilibrado, máximo), jogos e telas, controle e sistema. Só aparecem as opções que a sua saída de som aceita.
- **Abrir direto, sem launcher.** Nos jogos que deixam, pula a janela do launcher. Jogos com anti-trapaça ficam como estão.
- **Música na tela inicial e no menu do jogo.** Mostra o que está tocando no Spotify ou no navegador, com capa e tempo. Durante o jogo, a parte de música do menu do jogo troca de música, pausa, embaralha e repete sem sair da partida, e abre o Spotify escondido se ele estiver fechado.
- **Três estilos de página inicial.** Fileira, Gaveta (a arte ocupa a tela e os jogos sobem com o direcional) ou Biblioteca. No botão Personalizar.
- **Amigos separados por aplicativo.** Uma aba geral e uma para cada app do PC, com L1 e R1. A lista da Steam aparece aqui; Discord, Xbox e os outros abrem na tela deles, porque não deixam ler a lista de fora.
- **Andar nos aplicativos sem mouse.** No Spotify, YouTube, Discord e outros, uma moldura passa de botão em botão pelo direcional e rola a página sozinha. O L3 ou as Configurações trazem o ponteiro de volta.
- **Mouse, se quiser.** No modo imersão, mexa no mouse e ele aparece. A roda passa os jogos e as listas, e o botão direito volta. Nos aplicativos, aperte L3 para o controle virar mouse. Dá para desligar o mouse em Configurações.
- **Você escolhe as telas.** Uma por vez ou as duas juntas, e em qual delas o modo imersão abre. Veja um vídeo na TV enquanto joga no monitor: o vídeo mantém o som e a velocidade. Em Configurações, Sistema, ou no ícone ao lado do relógio.
- **Tela inicial do seu jeito.** Mude o estilo, o tamanho das capas, o fundo e a moldura vendo tudo na hora. Escolha o que aparece e mude a ordem dos botões de baixo, ou esconda os que não usa.
- **Sua música de abertura.** Fique com a original, escolha uma calma, use uma música do seu PC ou nenhuma. A sua pode continuar baixinho na tela inicial e para quando um jogo abre.
- **Favoritos e escondidos.** Ponha os jogos que você mais joga no começo da tela inicial e esconda os que não quer ver. Os escondidos continuam na Biblioteca.
- **Coleções.** Separe os jogos em grupos com o nome que quiser, até os que você ainda não baixou. Elas viram filtros na Biblioteca, e a tela inicial pode mostrar só uma delas.
- **Tela de descanso.** Depois de alguns minutos parado, a TV mostra a arte dos seus jogos e a hora. Se preferir, ela só escurece ou não faz nada.
- **Aviso de pausa.** Se você quiser, um lembrete curto aparece por cima do jogo a cada 1, 2 ou 3 horas. Vem desligado.
- **Sua semana.** Veja quanto você jogou em cada um dos últimos 7 dias e em quais jogos. Fica só no seu PC.
- **Atualiza por dentro.** Aperte Procurar atualização em Ajustes. O app baixa a versão nova desta página, confere se o arquivo é o original e reabre. Se a nova não abrir, a de antes volta. Ele procura uma vez por dia e nunca instala sozinho. Dá para desligar.
- **Jogos recompilados.** Versões para PC feitas por fãs de clássicos, como Zelda 64 Recompiled e Unleashed Recompiled. O TelaJogos baixa só a recompilação, da página oficial de cada projeto. O jogo é seu: ele pede o seu arquivo original, confere, e sem ele nada é baixado. O app nunca baixa o jogo nem diz onde achar.
- **Cancelar a abertura.** Escolheu o jogo errado? Aperte Cancelar na tela de abertura: você volta na hora, e o jogo que ia abrir é fechado. Um jogo que já estava aberto nunca é fechado. A tela também mostra quanto tempo cada jogo costuma levar no seu PC.
- **Novidades sempre à vista.** O botão Atualizar fica no alto da tela. As novidades aparecem antes de atualizar e mais uma vez quando a versão nova abre.
- **Limpo de fábrica.** A barra de baixo mostra só o essencial, e o botão Mais guarda o resto. As explicações aparecem só na linha escolhida.
- **Aviso de controle.** Som e ícone no canto quando um controle conecta, desconecta ou fica com pouca bateria.
- **Leve no PC.** As animações param quando ninguém está vendo, o app confere menos coisas quando ninguém está usando o PC e devolve memória enquanto você joga. Ao lado do relógio, usa cerca de 18 MB de memória e 0,05% do processador. Com o modo imersão aberto, de 140 a 300 MB e por volta de 1%, medido em um Ryzen 7 5700X. Se a tela engasgar em um PC mais fraco, o app tira sozinho as animações que pesam. Dá para escolher em Configurações > Desempenho > Efeitos visuais.
- **Desligar o controle.** Segure PS ou o botão Xbox por 3 segundos, em qualquer tela. O vídeo ou o jogo continua na tela. Vale por Bluetooth e para controles de Xbox. Num adaptador USB ou no cabo, o PC não consegue desligar o DualSense, e o app avisa para continuar segurando.
- **Volume de cada app.** Jogo, música, conversa e navegador, um por um, por cima do jogo ou nas Configurações.
- **Pausa a música ao abrir um jogo.** Spotify tocando no celular ou em outro aparelho continua. Vale para jogos abertos pelo app ou por fora. Desliga em Configurações, Som.
- **Cada aplicativo com o fundo dele.** O nome, o estado e a cor do programa escolhido tomam a tela. O programa que você já usou mostra a última imagem dele, desfocada e guardada só na memória.
- **Teclado que acompanha o campo.** O app puxa o programa para cima, mostra o que você digita acima das teclas e o Pesquisar acha a busca do programa sozinho.
- **Tela de descanso com as horas.** Depois de 5 minutos parado, a arte dos jogos passa devagar com a hora grande, a data e a música que está tocando.
- **Seus atalhos e seus botões.** Coloque programas e sites na tela inicial e escolha o que cada botão do controle faz. As setas pulam de botão em botão nos programas que permitem.
- **Fechou, fechou junto.** Ao sair do modo imersão, fecha o que ele abriu. O que já estava aberto continua.
- **Idiomas.** Português, inglês, espanhol, francês e alemão. O app segue o Windows, e dá para mudar em Ajustes. As traduções ficam em [idiomas.tsv](codigo/idiomas.tsv).
- **Capa em todos os jogos.** Jogos de outras lojas ganham capa, arte de fundo e logo. O app usa primeiro os endereços que os apps da Epic e do GOG guardam no PC e depois procura o nome do jogo na loja pública da Steam. Só o nome é enviado, e dá para desligar em Configurações > Sistema.
- **Contar um problema.** Em Ajustes > Aplicativo, junta o seu Windows, as peças e os últimos erros do app, sem o seu nome, as suas pastas e a sua rede. Você vê o texto inteiro, copia e decide se publica. Se o programa ao lado do relógio cair, ele anota o motivo e volta sozinho.
- **Procurar jogos neste PC.** Um botão varre os discos atrás de jogos instalados fora das lojas, e você escolhe quais entram. Na Steam, na Epic e no GOG, deixe a sua conta aberta no app oficial: o TelaJogos lê a lista que esse app guarda no PC e nunca pede senha.
- **Jogos salvos.** Copia o seu progresso depois de cada partida para Documentos\TelaJogos_saves e devolve qualquer uma das 5 últimas cópias em Mais > Jogos salvos. Em jogos com pastas muito grandes, guarda os jogos salvos mais novos, até 300 MB. Desliga em Configurações, Jogos e telas.
- **Saúde do PC.** Discos, erros do Windows, memória, placa de vídeo e resumo de cada partida.

</details>

Fora da Otimização máxima, o app não lê nem altera a memória dos jogos. A Otimização máxima coloca um componente na pasta do jogo offline que você escolher, e ele roda dentro do jogo. Em Overwatch, League of Legends, Deadlock e Helldivers 2, o turbo não mexe no processo do jogo.

## Ligar o PC pelo controle

Dá para apertar o botão PS ou Xbox no sofá e o PC acordar já no modo imersão. Três coisas são necessárias:

1. **O PC suspenso, não desligado.** Desligado por completo, a porta USB não recebe o aviso do controle. Por isso o app oferece "suspender" ao terminar os downloads.
2. **Um adaptador USB que saiba acordar o PC.** O Bluetooth comum muitas vezes não acorda.
3. **No app:** Ajustes > Iniciar o modo imersão com o Windows.

| Controle | Adaptador | O que fazer |
|---|---|---|
| DualSense (PS5) | [DS5Dongle](https://github.com/awalol/DS5Dongle), um projeto aberto para o Raspberry Pi Pico 2 W. Também é vendido pronto no AliExpress | Ligar "Wake PC from sleep on PS button" na página de configuração do DS5Dongle. Vem desligado. |
| Xbox One e Series | Adaptador sem fio Xbox oficial para Windows | Deixar o adaptador acordar o PC no Gerenciador de Dispositivos |

Confira no Windows:

- `powercfg /a` precisa mostrar **Espera (S3)**. O DS5Dongle não acorda PCs que só têm a espera moderna (S0).
- `powercfg /devicequery wake_armed` precisa listar o adaptador. No DS5Dongle ele aparece como um teclado HID.
- Não acordou com o DS5Dongle? O projeto explica mais um ajuste do Windows, o `SelectiveSuspendEnabled`, na seção [Wake-on-PS](https://github.com/awalol/DS5Dongle#wake-on-ps-optional).

O TelaJogos não grava nada no adaptador. O DS5Dongle é de outros autores, sem ligação com este projeto.

**Situação:** no PC onde o app foi feito, o Windows já aceita que os dois adaptadores o acordem. O teste com o controle na mão ainda não foi feito.

### PC desligado de vez? Use o Wake-on-LAN

O controle não liga um PC desligado, mas a rede liga. Quem manda o sinal é o celular, a Alexa ou outro aparelho ligado em casa, não o controle.

| Estado do PC | Como ligar |
|---|---|
| Suspenso | Botão PS ou Xbox, com um dos adaptadores acima |
| Desligado | Wake-on-LAN, pelo celular ou outro aparelho na mesma rede |

1. **Ligue o PC na rede por cabo.** Pelo Wi-Fi, o PC desligado normalmente não recebe o sinal.
2. **BIOS:** deixe a placa de rede ligar o PC e desligue o sono profundo. Os nomes mudam com a marca, e o app mostra os da sua: ASRock, "PCIE Devices Power On" ligada e "Deep Sleep" desligada; ASUS, "Power On By PCI-E" ligada e "ErP Ready" desligada; MSI, "Resume By PCI-E Device" ligada e "ErP Ready" desligada; Gigabyte, "Wake on LAN" ligada e "ErP" desligada. Podem variar um pouco com o modelo.
3. **Placa de rede**, em Gerenciador de Dispositivos > Propriedades > Avançado: ligue "Wake on Magic Packet" e, nas Realtek, "Shutdown Wake-On-Lan". Em Gerenciamento de Energia, deixe a placa acordar o computador.
4. **Desligue a Inicialização Rápida**, em Painel de Controle > Opções de Energia > Escolher a função dos botões de energia. Ela costuma impedir o Wake-on-LAN depois de desligar. O PC pode demorar alguns segundos a mais para iniciar.
5. **No celular**, na mesma rede, use qualquer app de Wake on LAN com o "Endereço físico" que o `ipconfig /all` mostra para a placa do cabo.
6. Desligue o PC e mande o sinal.

O TelaJogos não manda o sinal nem muda essas opções, mas confere quase todas (menos a BIOS) e mostra os endereços para copiar. Em "Testar pela rede", ele suspende o PC e depois confere no Windows se foi mesmo a rede que o acordou. Para cair direto no modo imersão, deixe ligado "Iniciar o modo imersão com o Windows"; o Windows ainda pode pedir o PIN antes.

**Situação:** ainda não testado no PC onde o app foi feito.

## Controle pela Alexa (100% local e grátis)

O TelaJogos emula uma ponte local na sua rede Wi-Fi, sem nuvem, sem conta de desenvolvedor e sem assinatura:

1. Deixe o PC e a Echo na mesma rede e mantenha **Ajustes > Aplicativo > Controle pela Alexa (rede local)** ligado.
2. Diga na sua Echo: **"Alexa, descubra dispositivos"** e aguarde cerca de 20 segundos.
3. Cinco dispositivos virtuais aparecem na Alexa:
   - **Modo Imersao** — abre ou fecha o Modo Imersão.
   - **TV do PC** — alterna entre a TV e o Monitor.
   - **Volume do PC** — ajusta o volume de 0% a 100% ou silencia.
   - **Suspender PC** — coloca o PC para dormir.
   - **Desligar PC** — inicia o desligamento com aviso cancelável de 60 segundos.
4. **Dica de Rotina:** no app da Alexa no celular, crie uma rotina (por exemplo, *"Alexa, hora de jogar"*) para ligar **TV do PC** e **Modo Imersao** de uma vez.

### Aceitar avisos de permissão do Windows (UAC) pelo sofá

Por segurança, quando o Windows escurece a tela para pedir permissão de administrador (UAC / *Área de Trabalho Segura*), ele bloqueia cliques de qualquer controle (PlayStation ou Xbox). O TelaJogos derruba a cortina preta e pausa o tempo limite automaticamente para o aviso nunca ficar escondido. Se você quiser clicar em **Sim** usando o próprio controle sem levantar do sofá, abra no Windows **Alterar configurações de Controle de Conta de Usuário** e desça a barra apenas um nível (*"Notificar-me somente quando aplicativos tentarem fazer alterações no meu computador — não esmaecer a área de trabalho"*), mantendo o aviso ativo; ou confirme pelo celular com um app remoto como o KDE Connect.

## Atalhos

| Atalho | Ação |
|---|---|
| Ctrl+Shift+F9 | Trocar de tela |
| Ctrl+Shift+F10 | Abrir a janela |
| Ctrl+Shift+F11, ou segurar Create + Options (View + Menu no Xbox) | Modo imersão; com um jogo aberto, o menu do jogo |
| Ctrl+Shift+F12 | Entrar e sair do modo imersão, ou trazer o Windows com um jogo aberto |
| Botão PS ou Xbox 3 vezes, na área de trabalho | Modo imersão (dá para desligar em Ajustes) |
| Botão PS ou Xbox, no modo imersão | Programas abertos. Aperte de novo para voltar ao vídeo ou programa |

## Como usar

Cada mudança é compilada e testada pelo GitHub Actions no Windows Server 2022, no Windows Server 2025 e no Windows 11 ARM. Essas máquinas não têm placa de vídeo, então a criação de quadros só é testada em PCs de verdade.

Precisa do Windows 10 ou 11 de 64 bits. O compilador já vem com o Windows (.NET Framework 4).

```powershell
powershell -ExecutionPolicy Bypass -File .\compilar.ps1
powershell -ExecutionPolicy Bypass -File .\instalar.ps1
```

O `instalar.ps1` liga o app, cria um atalho na área de trabalho e faz ele abrir junto com o Windows.

As telas são reconhecidas sozinhas. Trocou de monitor? Use Ajustes > Reconhecer telas de novo.

O `ferramentas/testar.ps1` confere tudo usando cópias dos arquivos dos jogos, e precisa que os jogos da lista estejam instalados.

## Quer melhorar?

O código está todo aqui, com a [licença MIT](LICENSE): pode usar, mudar e compartilhar. Achou um erro ou teve uma ideia? Abra uma [issue](https://github.com/BrokintusAgudus/TelaJogos/issues). Para mandar uma mudança, leia o [guia curto](docs/CONTRIBUTING.md). As traduções ficam em [idiomas.tsv](codigo/idiomas.tsv), uma linha por texto.

O TelaJogos é de graça e continua assim. Se ele ajudou você, dá para [apoiar pelo Ko-fi](https://ko-fi.com/bronkitusagudus).

Nomes, logos e artes dos jogos são dos seus donos. O TelaJogos não tem ligação com Sony, Microsoft, Valve ou qualquer editora de jogos.

<sub>Os amigos, as músicas e os números de conquistas das imagens são exemplos. As imagens do menu no jogo e da conquista mostram os painéis reais do app sobre a arte de um jogo.</sub>
