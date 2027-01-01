# Security & Transparency Policy / Segurança e Transparência

**TelaJogos** is a 100% free, open-source (MIT License) Windows 10/11 desktop & living-room console utility. Because it interacts with Windows display, audio, controller, and game-process APIs, this document explains transparently **everything the application does and does not do** so anyone can audit it with confidence.

---

## What TelaJogos NEVER Does
- **No obfuscation or hidden payloads:** Every C# source file (`codigo/*.cs`) and the C++/HLSL frame generator (`codigo/gerador/peca.cpp`, `fluxo.hlsl`) are plain, human-readable source code.
- **No credentials or store logins:** Never asks for Steam, Epic, GOG, Xbox, Discord, or Spotify passwords/tokens.
- **No telemetry, analytics, or remote C2 servers:** Does not collect or send personal data. Optional network access is strictly limited to:
  - Checking `github.com/BrokintusAgudus/TelaJogos/releases` when you check for updates.
  - Fetching game cover art and public game pages from Steam, GOG, Epic and Riot servers.
  - Downloading achievement icons from Steam's image servers.
  - Opening the sites and apps you choose yourself (browser, YouTube, Spotify and so on).
  - Reading the public Steam store page data of a game, to confirm it is not an online game before frame generation is offered.
  - Downloading frame generation parts, **only when you turn that option on** and only if the same file is not already on your PC (in the app folder or in another game). They come from the official pages of [MFG-Unlocker](https://github.com/dashdogy/MFG-Unlocker), NVIDIA DLSS and Intel XeSS on GitHub, and each one must match a fixed SHA-256 written in `codigo/Nivel.cs`.
  - Downloading official open-source Recompiled game binaries from their official GitHub releases with SHA-256 verification (never ROMs).
- **No admin/UAC bypasses:** Never escalates privileges silently or modifies system security controls.

## What TelaJogos changes in a game, and why an antivirus may complain
Said plainly, so nobody has to guess:
- **Graphics settings:** edits the game's own settings file. The original is copied first.
- **Frame generation (optional, offline games only):** places a DLL such as `version.dll` or `winmm.dll` in the game folder, so the game loads it when it opens. This is how most game mods work, and it is also a technique some malware uses, so an antivirus may warn about it. If that worries you, leave the option off: everything else works without it.
- **Old games:** the app reads the game program (year, 32 or 64 bits, DirectX, engine) without changing it. "Preparar jogo antigo" only sets the Windows compatibility option for high-DPI screens for that game.
- **See it and undo it:** in the app, *Otimizar > Raio-x do jogo* lists the recorded files and settings for that game, and *Voltar como estava* puts the originals back.

O mesmo em português: o app mostra, jogo por jogo, o que colocou e o que trocou, e devolve os originais. A criação de quadros põe uma peça na pasta do jogo, como os mods fazem, e por isso um antivírus pode avisar. Ela é opcional e só para jogos offline.

---

## Why Windows APIs Are Used
| Subsystem | APIs / Mechanism | Purpose |
|---|---|---|
| **Display switching** | `SetDisplayConfig`, `QueryDisplayConfig` | Switches automatically between your desk monitor and living-room TV per game and restores on exit. |
| **Audio & Spotify volume** | Windows CoreAudio (`IMMDeviceEnumerator`, `ISimpleAudioVolume`, `IPolicyConfig`) | Routes audio with the active screen and adjusts Spotify/game/mic volumes independently. |
| **Controller support** | `xinput1_4.dll`, `hid.dll`, `BluetoothAPIs.dll` | Reads DualSense/Xbox inputs, battery level, and powers off native Bluetooth/Xbox controllers when holding PS/Xbox for 3s. |
| **Global shortcuts** | `RegisterHotKey` (`Ctrl+Shift+F5..F12`) | Screen switching, overlay menu, Spotify volume, global screenshot, and 30s instant replay (`Win+Alt+G`). |
| **Local Alexa control** | LAN-only UDP multicast SSDP (`239.255.255.250:1900`) + local HTTP (`port 80` / `47315`) | Lets Echo devices on your home Wi-Fi toggle Modo Imersão, Tela do Jogo, PC/Spotify volume, and Sleep/Shutdown with zero cloud or paid skill. |
| **Frame Generation (`gerador.dll`)** | DirectX 10/11/12 DXGI hook + HLSL optical flow (`codigo/gerador/peca.cpp`, `fluxo.hlsl`) | Optional optical-flow frame generation for offline games only (never attaches to anti-cheat/online games). |

---

## Reproducible Builds & Binary Verification
1. **Main executable (`TelaJogos.exe`):** Compiled directly on public GitHub Actions (`windows-2022`) from `codigo/*.cs` using Windows' built-in `.NET Framework 4` `csc.exe` via `.github/workflows/release.yml`, with its **SHA-256** published in every Release. You can also build it yourself locally in one command:
   ```powershell
   .\compilar.ps1 -Saida TelaJogos.exe
   ```
2. **Frame generator (`codigo/gerador/gerador.dll`):** Built from `codigo/gerador/peca.cpp` and `codigo/gerador/fluxo.hlsl` using `codigo/gerador/montar.py` (MSVC + `fxc.exe`). You can rebuild and compare it directly from source.

---

## Reporting a Vulnerability
If you find a security issue or suspicious behavior, please open an Issue on GitHub at [BrokintusAgudus/TelaJogos](https://github.com/BrokintusAgudus/TelaJogos/issues).
