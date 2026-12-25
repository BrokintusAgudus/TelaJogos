# TelaJogos

**English** · [Português](README.pt-BR.md)

A Windows app that makes a gaming PC feel like a console. It checks the machine, sets a graphics target for it, and takes care of each game: the right display, sound, turbo and graphics settings.

![TelaJogos console mode](docs/console.png)

![TelaJogos window](docs/janela.png)

![Downloads: progress and shut down when done](docs/downloads.png)

## What it does

- **Console mode.** A full-screen home driven by a DualSense or Xbox controller: your games, Discord, browser, screen sharing, captures, sound and power. It prepares the PC while it opens.
- **The right display for each game.** Desk monitor or TV, picked per game. Sound follows the picture. Games with a launcher switch at the launcher.
- **Graphics per display.** Keeps one graphics profile per display and applies it while the game is closed. Supported: No Man's Sky, Helldivers 2, Assassin's Creed Black Flag, League of Legends, Cyberpunk 2077, Deadlock, Overwatch, Resident Evil Requiem, and many Unreal games. Other games still get the right display, turbo and a session summary.
- **Every change is tested.** With FPS measurement on, the next session judges each change. If it didn't help, the app undoes it.
- **Menu over the game.** Hold Create + Options (View + Menu on Xbox): share, friends, browser, capture, sound and close game. These are ordinary Windows windows; nothing is injected into the game.
- **Downloads.** Progress, speed and time left inside the app, without opening Steam. When they finish, the PC can stay on, sleep or shut down, with 60 seconds to cancel.
- **Standby that downloads.** The screen turns off, downloads continue, and the PC sleeps when they are done.
- **Controller battery.** Shown at the top of console mode when the controller reports it.
- **Turbo.** Background programs step aside while you play and come back afterwards.
- **PC check.** Finds what costs FPS, fixes it with one click, and can undo it.
- **Your libraries.** Finds games from Steam, Epic, GOG and Xbox, plus the ones you add. It reads lists already on your PC, with no password.
- **Languages.** English, Portuguese, Spanish, French and German. The app follows Windows, and you can change it in Settings. Translations live in [idiomas.tsv](idiomas.tsv); corrections are welcome.

The app doesn't read or change game memory. In Overwatch, League of Legends, Deadlock and Helldivers 2, turbo doesn't touch the game process. The app doesn't search for games or recommend download sites; you are responsible for where your files come from.

## Turn on the PC with the controller

You can press the PS or Xbox button from the couch and have the PC wake straight into console mode. It takes three things:

1. **The PC asleep, not shut down.** When it is fully off, the USB port can't pass the controller's signal along. That's why the app offers "sleep" when downloads finish.
2. **A USB adapter that can wake the PC.** Ordinary Bluetooth often can't.
3. **In the app:** Settings > Start the PC in console mode.

| Controller | Adapter | What to do |
|---|---|---|
| DualSense (PS5) | [DS5Dongle](https://github.com/awalol/DS5Dongle), an open project for the Raspberry Pi Pico 2 W. Also sold ready-made on AliExpress | Turn on "Wake PC from sleep on PS button" in the DS5Dongle web config. It is off by default. |
| Xbox One and Series | Official Xbox Wireless Adapter for Windows | Let the adapter wake the PC in Device Manager |

Check in Windows:

- `powercfg /a` must list **Standby (S3)**. DS5Dongle can't wake PCs that only have Modern Standby (S0).
- `powercfg /devicequery wake_armed` must list the adapter. DS5Dongle appears as an HID keyboard.
- Still not waking with DS5Dongle? The project explains one more Windows setting, `SelectiveSuspendEnabled`, under [Wake-on-PS](https://github.com/awalol/DS5Dongle#wake-on-ps-optional).

TelaJogos writes nothing to the adapter. DS5Dongle is made by other authors and isn't affiliated with this project.

**Status:** on the PC this app was built on, Windows already allows both adapters to wake it. The test with a controller in hand hasn't been done yet.

## Shortcuts

| Shortcut | Action |
|---|---|
| Ctrl+Shift+F9 | Switch display |
| Ctrl+Shift+F10 | Open the window |
| Ctrl+Shift+F11, or hold Create + Options (View + Menu on Xbox) | Console mode; with a game open, the game menu |

## How to use

You need 64-bit Windows 10 or 11. The compiler already comes with Windows (.NET Framework 4).

```powershell
powershell -ExecutionPolicy Bypass -File .\compilar.ps1
powershell -ExecutionPolicy Bypass -File .\instalar.ps1
```

`instalar.ps1` starts the app, adds a desktop shortcut and makes it open with Windows.

Displays are detected automatically. Changed monitors? Use Settings and detect the displays again.

`testar.ps1` runs the tests on copies of the game files, and needs the listed games installed. The code and its comments are in Portuguese.
