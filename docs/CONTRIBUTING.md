# Como ajudar no TelaJogos

[English below](#helping-with-telajogos)

## Compilar e testar

Só precisa do Windows de 64 bits. No PowerShell, na pasta do projeto:

```powershell
powershell -ExecutionPolicy Bypass -File .\compilar.ps1 -Saida TelaJogos.exe
powershell -ExecutionPolicy Bypass -File .\ferramentas\testar_nuvem.ps1
```

O segundo comando roda os testes e grava imagens de cada tela em `resultado\`. Leva alguns minutos.

## Mandar uma mudança

1. Crie um ramo com o nome do que vai mudar. Não mande direto para o `main`.
2. Mude, compile e teste.
3. Abra um pull request dizendo o que mudou e como você testou. O GitHub testa em três versões do Windows sozinho.

Não crie releases: o app de todo mundo se atualiza por elas. Quem publica é o dono do projeto.

## Regras do projeto

- **Nada entra em jogo online ou com proteção contra trapaça.** Nem arquivos, nem teclas simuladas.
- **Tudo tem volta.** Antes de mudar um arquivo da pessoa, guarde o original.
- **A pessoa escolhe.** O que mexe em jogo ou no Windows vem desligado, ou pergunta antes.
- **Leve.** Ler disco, rede ou placa de vídeo fica fora da tela principal, e nada fica maior por causa de quem tem muitos jogos.
- **Só dados reais.** Sem número inventado na tela.
- **C# 5.** É o compilador que já vem com o Windows: sem `$"..."`, `?.` nem `nameof`.
- **Textos.** Escreva em português no código e ponha as traduções em `codigo/idiomas.tsv` (pt, en, es, fr, de, separados por tab).

## Onde fica cada coisa

O código fica em `codigo/`, os testes e outros scripts em `ferramentas/`.

| Arquivo | O que faz |
|---|---|
| `TelaJogos.cs` | Começo do app, lista de jogos e comandos de teste |
| `Janela.cs`, `Visual.cs` | A janela e o programa ao lado do relógio |
| `Inicio.cs`, `Casa.cs`, `Movimento.cs` | O modo imersão |
| `Menu.cs` | O menu por cima do jogo |
| `Otimo.cs`, `Maquina.cs` (Unreal), `Unity.cs` | Ajuste de gráficos |
| `Nivel.cs`, `Todos.cs` | Otimização máxima |
| `NaPlaca.cs` | Quadros criados pelo driver da AMD ou da NVIDIA |
| `gerador/` | O gerador de quadros próprio, em C++. `montar.py` monta a `gerador.dll` com o Build Tools 2022 |
| `Controle.cs`, `Ouvido.cs` | Controles |
| `Varrer.cs`, `Lojas.cs`, `Contas.cs` | Achar jogos |

---

# Helping with TelaJogos

## Build and test

You only need 64-bit Windows. In PowerShell, from the project folder:

```powershell
powershell -ExecutionPolicy Bypass -File .\compilar.ps1 -Saida TelaJogos.exe
powershell -ExecutionPolicy Bypass -File .\ferramentas\testar_nuvem.ps1
```

The second command runs the tests and saves an image of each screen in `resultado\`. It takes a few minutes.

## Send a change

1. Create a branch named after your change. Don't push straight to `main`.
2. Edit, build and test.
3. Open a pull request saying what changed and how you tested it. GitHub tests it on three versions of Windows by itself.

Don't create releases: everyone's app updates from them. The project owner publishes them.

## Project rules

- **Nothing touches online games or games with anti-cheat.** No files, no simulated keys.
- **Everything can be undone.** Keep the original before changing someone's file.
- **The person decides.** Anything that touches a game or Windows is off by default, or asks first.
- **Light.** Disk, network and graphics card reads stay off the main thread, and big libraries must not slow it down.
- **Real data only.** No made-up numbers on screen.
- **C# 5.** It is the compiler that comes with Windows: no `$"..."`, `?.` or `nameof`.
- **Where things are.** The code is in `codigo/`, tests and other scripts in `ferramentas/`. The frame generator is in `codigo/gerador/` (C++; `montar.py` builds `gerador.dll` with Build Tools 2022).
- **Text.** Write it in Portuguese in the code and add translations to `codigo/idiomas.tsv` (pt, en, es, fr, de, separated by tabs).
