# TelaJogos

App para Windows que deixa o PC com jeito de console: percebe o jogo que abriu, vai para a tela certa (TV ou monitor), ajusta os gráficos para ela e volta quando o jogo fecha.

![Janela do TelaJogos](docs/janela.png)

## O que ele faz

- **Tela certa para cada jogo.** Cada jogo tem a sua tela. O som vai junto para a TV.
- **Gráficos por tela.** Guarda um perfil de gráficos por tela e aplica com o jogo fechado. Jogos com ajuste: No Man's Sky, Helldivers 2, Assassin's Creed Black Flag, League of Legends, Cyberpunk 2077, Deadlock, Overwatch e Resident Evil Requiem. Os outros jogos da Steam só trocam de tela.
- **Modo console.** Tela de início cheia, controlada pelo DualSense ou por um controle de Xbox. Fecha quando o jogo abre e volta quando ele termina. Também abre Stremio, Steam e Xbox, muda o volume e escurece quando fica parada.
- **Gráficos que se ajustam.** Se um jogo com limite de FPS passar a partida com a placa no máximo, o app baixa um ajuste para a próxima vez. Vale para No Man's Sky e Cyberpunk 2077.
- **Turbo.** Durante o jogo, programas de fundo conhecidos cedem a vez no processador e a tela não apaga.
- **Botão PS.** Evita que a Steam e a Game Bar abram juntas em controles que mandam Windows+G.
- **Saúde do PC.** Discos, erros do Windows, memória, placa de vídeo e resumo de cada partida.

O app não lê nem altera a memória dos jogos. Em Overwatch, League of Legends, Deadlock e Helldivers 2, o turbo não mexe no processo do jogo.

## Atalhos

| Atalho | Ação |
|---|---|
| Ctrl+Shift+F9 | Trocar de tela |
| Ctrl+Shift+F10 | Abrir a janela |
| Ctrl+Shift+F11, ou segurar Create + Options | Modo console |

## Como usar

Precisa do Windows 10 ou 11 de 64 bits. O compilador já vem com o Windows (.NET Framework 4).

```powershell
powershell -ExecutionPolicy Bypass -File .\compilar.ps1
powershell -ExecutionPolicy Bypass -File .\instalar.ps1
```

O `instalar.ps1` liga o app, cria um atalho na área de trabalho e faz ele abrir junto com o Windows.

**Em outro PC, troque os códigos das telas.** Eles ficam em `TelaJogos.cs`, na linha `public const string TV = ..., LG = ...`. Sem isso, a troca de tela não funciona.

O `testar.ps1` confere tudo usando cópias dos arquivos dos jogos, e precisa que os jogos da lista estejam instalados.
