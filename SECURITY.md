# Security & Transparency Policy / Segurança e Transparência

**TelaJogos** is a 100% free, open-source (MIT License) Windows 10/11 desktop & living-room console utility. Because it interacts with Windows display, audio, controller, and game-process APIs, this document explains transparently **everything the application does and does not do** so anyone can audit it with confidence.

---

## What TelaJogos NEVER Does
- **No obfuscation or hidden payloads:** All 103 C# source files (`codigo/*.cs`) and the C++/HLSL frame generator (`codigo/gerador/peca.cpp`, `fluxo.hlsl`) are plain, standard-formatted, human-readable source code.
- **No credentials or store logins:** Never asks for Steam, Epic, GOG, Xbox, Discord, or Spotify passwords/tokens.
- **No telemetry, analytics, or remote C2 servers:** Does not collect or send personal data. Optional network access is strictly limited to:
  - Checking `github.com/BrokintusAgudus/TelaJogos/releases` when you check for updates.
  - Fetching public Steam store cover art by game title if enabled.
  - Downloading official open-source Recompiled game binaries from their official GitHub releases with SHA-256 verification (never ROMs).
- **No admin/UAC bypasses:** Never escalates privileges silently or modifies system security controls.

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
