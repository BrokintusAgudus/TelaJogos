<div align="center">

# TelaJogos

**The universal game optimizer for Windows. It tunes each game for the hardware you have, and puts everything on one full-screen home for your controller.**

[**Download**](https://github.com/BrokintusAgudus/TelaJogos/releases/latest/download/TelaJogos.exe) · [Tutorial](docs/TUTORIAL.md) · [Security & Transparency](SECURITY.md) · [Português](README.pt-BR.md)

Free and open source · Windows 10 and 11 · PlayStation and Xbox controllers

[![Testes](https://github.com/BrokintusAgudus/TelaJogos/actions/workflows/testes.yml/badge.svg?branch=main)](https://github.com/BrokintusAgudus/TelaJogos/actions/workflows/testes.yml)

![TelaJogos opening and browsing games with a controller](docs/tour.gif)

![Current Immersive Mode home screen with Downloads, Power and new logo](docs/home-pt.jpg)

![New 3D intro matching the app logo](docs/intro-pt.jpg)

</div>

TelaJogos finds the games you already have, reads your graphics card, processor and display, and gives you one full-screen home to play from the couch. No keyboard, no desktop, no launcher windows in the way.

## Made for your PC and your games

![Optimize panel with two targets for this PC](docs/optimize-en.jpg)

Press **Optimize** next to any game. The app reads your hardware and shows the target for your display: **Fast response** or **Best picture**. Nothing is fixed to one machine, and one press puts everything back.

| Your game | What TelaJogos does |
|---|---|
| **Any game it finds** | Opens on the right display with sound following, frees processor and memory while you play, and gives you a summary afterwards |
| **Many Unreal Engine games** | Also adjusts the graphics files to fit your PC |
| **Many Unity games** | Also sets the resolution that fits your graphics card and display |
| **Games with their own profile** | Also keeps one graphics profile per display. Today: No Man's Sky, Helldivers 2, Assassin's Creed Black Flag, League of Legends, Cyberpunk 2077, Deadlock, Overwatch and Resident Evil Requiem |
| **Older games** | Detects the year, 32 or 64-bit and DirectX, and gives menus the right size without changing game files |
| **Games that block outside changes** | Tells you the target to choose inside the game |

**Game X-ray** shows what the app measured and what is worth changing: full graphics memory, a slow drive, stutters or FPS above what the screen shows. It also lists what the app changed in the game.

If you turn on FPS measurement, the next sessions check the changes in supported games, and what didn't help is undone.

## Max Optimization: each game tuned to your hardware

![Max Optimization screen for one game](docs/max-optimization-en.jpg)

This goes beyond switching graphics from high to medium. Studios tune each game piece by piece for one machine. **Max Optimization** does that kind of work on your PC, for each game:

1. **Reads your hardware.** Graphics card, video memory, processor, driver, and the resolution and refresh rate of the display.
2. **Looks at the game.** Which files it has, what it supports, and whether it is online.
3. **Tunes it.** Picks the graphics settings, in games that allow it, and adds frame generation: the game renders some frames and the graphics card creates the rest, from 2x to 4x.
4. **Adapts while you play.** The app picks 2x, 3x or 4x for your display. You can change it from the in-game menu.
5. **Puts everything back.** One press restores the original files.

Measured in Resident Evil Requiem on an RTX 4060, in the same spot of the game:

| Setting | Frames the game renders | Frames on screen |
|---|---|---|
| 1440p, 2x | 66 | 133 |
| 1440p, 3x | 56 | 170 |
| 1440p, 4x | 50 | 202 |
| 4K with DLSS Performance, 2x | 44 | 88 |

**What each PC can use**

| Graphics card | Status |
|---|---|
| RTX 20, 30, 40 and 50 | Supported. Tested on an RTX 4060 |
| AMD | Experimental: through the driver itself (AMD Fluid Motion Frames), the TelaJogos generator or Intel XeSS. Not tested on an AMD card yet |
| Intel Arc and GTX | Experimental: through the TelaJogos generator or Intel XeSS. Not tested on those cards yet |

### The TelaJogos frame generator (in testing)

A generator written from scratch, open source and not tied to a graphics card brand. It uses the game's image and depth to create the frames your display is missing, from 2x to 4x. Nothing is downloaded: it comes with the app.

- **Where it works:** offline 64-bit games on DirectX 11 or 12. Not yet on Vulkan, OpenGL or 32-bit games.
- **How to turn it on:** in **Optimize > Max Optimization**, choose the TelaJogos generator. It is per game and off by default.
- **Measured on an RTX 4060, 1080p, 100 Hz display:** 50 frames became about 100 in Cyberpunk 2077 (the game's benchmark) and in the Resident Evil Requiem menu.
- **Still to do:** test on AMD and Intel cards, in 4K and in more games. It uses part of the graphics card: if the card is already at its limit, it doesn't help.

Tried it on another card? Tell us in an [issue](https://github.com/BrokintusAgudus/TelaJogos/issues). The code is in [codigo/gerador](codigo/gerador).

**Good to know**

- It is off until you turn it on. Choose one game, or press **Turn on for all games** once: the app then handles every offline game you have and the ones you install later.
- If a game crashes right after the change, the app undoes it by itself. It also removes frame generation from games that already run faster than your display.
- It is only for offline games. The app checks for anti-cheat and the game's Steam page, and puts nothing in online games. If a game has single-player and unprotected online modes, only the graphics card's driver can create frames.
- Older games (32-bit or without DirectX 11/12) can't use it. They keep the regular Optimize.
- It can cause visual glitches or crashes in some games. Turning it off puts the files back.
- Created frames make motion look smoother. They don't make the controls respond faster, and rendering fewer real frames can make them a little slower. On a 60 Hz TV, 2x is usually enough.

Apart from its own generator and the card's driver, frame generation uses [MFG-Unlocker](https://github.com/dashdogy/MFG-Unlocker) by dashdogy, with official NVIDIA DLSS and Intel XeSS files. The app downloads them from their GitHub pages when you turn it on and checks that each file is the original.

## Everything over the game

![Menu over the game with sharing and music](docs/overlay-en.jpg)

Share, talk to friends, change the song, take a capture or set the volume of each app without leaving the match. They are ordinary Windows windows, separate from the game.

Pick the layout you like: drawer on the left, drawer on the right, bar at the bottom or panel in the center.

![The four layouts of the game menu](docs/layouts-en.jpg)

## All your games in one place

![Library with covers](docs/library-en.jpg)

Steam, Epic, GOG, Xbox, Ubisoft, EA, Rockstar, Battle.net and Riot. For Steam and Epic, also the games you own and haven't installed. No password: it reads the lists already on your PC.

## Apps, driven by the controller

![Apps screen with Discord, Spotify, browser and streaming](docs/apps-en.jpg)

Discord, Spotify, YouTube, Netflix and the browser open inside immersive mode. A frame moves from button to button, so you don't need a mouse.

## Your progress, kept safe

![Saved games with copies to go back to](docs/saves-en.jpg)

After each session, the app keeps a copy of your saved game on your PC. Something went wrong? Go back to any of the last 5 copies with the controller, and undo it if you change your mind. It finds the saves of many Steam, Unity and Unreal games by itself, and for other games it learns the folder after you play and save once; online games keep progress on their own servers.

## A city made of your games

![Trophies tab: each game is a tower that lights up with every achievement](docs/trophies-en.jpg)

Each game is a tower, and each achievement lights up a floor. See how far you are from platinum, open a game and go through what's left one by one, easiest first. Got them all? The top of the tower lights up and you earn an app trophy.

![What is left in a game, one achievement at a time](docs/platinum-en.jpg)

Achievements come from Steam and from the accounts you linked in GOG Galaxy (GOG, Epic, Xbox, Ubisoft, EA and others). No password: the app reads what is already on your PC. Reading GOG Galaxy is new and has only been tested with sample data.

## Friends and achievements

| Friends | Achievements |
|---|---|
| ![Friends list](docs/friends-en.jpg) | ![Achievement notice](docs/achievement-en.jpg) |
| See who is playing, join, invite or write a message with the controller. | A notice with sound, in the color of the game, when you unlock one on Steam. |

## When you step away, and at the desk

| Showcase | Desktop window |
|---|---|
| ![Showcase with clock and game art](docs/showcase-en.jpg) | ![TelaJogos window](docs/window-en.jpg) |
| Your games' art moves slowly with a large clock. | The same games and settings with mouse and keyboard. |

## Start here

1. [Download `TelaJogos.exe`](https://github.com/BrokintusAgudus/TelaJogos/releases/latest/download/TelaJogos.exe), or [build it from source](docs/TUTORIAL.md#1-install) with one command.
2. Put it in a folder of its own and open it. It offers to check your PC first.
3. On the desktop, press the PS or Xbox button 3 times to open immersive mode.

The **[full tutorial](docs/TUTORIAL.md)** covers the controller, optimizing games, displays, the in-game menu, common problems and how to remove the app.

<details>
<summary><b>See everything it does</b></summary>

- **Immersive mode.** A full-screen home driven by a DualSense or Xbox controller: your games, Discord, browser, screen sharing, captures, sound and power. It prepares the PC while it opens.
- **One screen at a time, or both.** The app asks once and sticks to it. Change it anytime in Settings.
- **The right display for each game.** Desk monitor or TV, picked per game. Sound follows the picture. Games with a launcher switch at the launcher.
- **Graphics per display.** Keeps one graphics profile per display and applies it while the game is closed. Supported: No Man's Sky, Helldivers 2, Assassin's Creed Black Flag, League of Legends, Cyberpunk 2077, Deadlock, Overwatch, Resident Evil Requiem, and many Unreal games. Other games still get the right display, turbo and a session summary.
- **Optimize for your PC.** A button next to Play reads your graphics card, processor and display and offers two targets: Fast response (100 FPS or more, up to 10 ms per frame) or Best picture. One press puts everything back.
- **Make the in-game menu yours.** Choose one of four layouts, pick and order its buttons, add programs and websites, show FPS in a corner, and set volume per program, sound output and microphone.
- **Many stores.** Steam, Epic, GOG, Xbox, Ubisoft, EA, Rockstar, Battle.net and Riot.
- **Every change is tested.** With FPS measurement on, the next session judges each change. If it didn't help, the app undoes it.
- **Type in a game.** Focus a text field with a controller connected. For custom fields, open the overlay with Create + Options or View + Menu and press Triangle/Y. Choose Insert to type in the original field, then confirm in the game. Back cancels. Avoid entering passwords. Recognized protected games and standard Windows password controls are excluded.
- **Game profiles.** Settings → Controller → Game profiles saves separate button layouts and speeds for Action and Mouse.
- **DS5Dongle.** Apps and Settings → Controller open the built-in panel for USB-C or DS5Dongle. Old Hub shortcuts open the same panel.
- **Menu over the game.** Hold Create + Options (View + Menu on Xbox): share, friends, browser, capture, sound and close game. These are ordinary Windows windows, separate from the game.
- **Enter the app with the game open.** The TelaJogos button in that menu opens the home screen without closing the game. The PS button, or "Back to game", takes you right back.
- **Games show up ready.** The loading screen covers everything until the game fills the screen; launchers and prompts that need an answer still come to the front.
- **Downloads.** Progress, speed and time left inside the app and in a small notice in the corner of the screen, without opening Steam. When they finish, the PC can stay on, sleep or shut down, with 60 seconds to cancel.
- **Standby that downloads.** The screen turns off, downloads continue, and the PC sleeps when they are done.
- **Shutdown timer.** Sleep or shut down after 30 minutes to 3 hours, with a 60-second warning you can cancel.
- **Starts with Windows.** Optional: the PC goes straight to immersive mode. Turn it on in Settings, or in Settings > System inside immersive mode. It also removes the wait Windows adds before startup programs and covers the screen as soon as it runs. Turn it off and everything goes back.
- **Loading screen.** When you open an app, a screen covers everything until its content is ready. Back in immersive mode, the app is tucked away and never shows behind.
- **Full immersive mode.** With "Start immersive mode with Windows" on, TelaJogos opens before the Windows desktop, which loads hidden behind it. The desktop and taskbar stay hidden while games open, run and close. To go to Windows, choose Power > "Back to Windows", or press Ctrl+Shift+F12 with a game open. Each time the PC turns on, the app restores the normal Windows start first and only takes over again after immersive mode has opened correctly, so if something fails, the next start is the normal one.
- **Launchers inside the app.** While a game opens, its artwork fills the screen and the launcher window sits alone in the middle. The controller works as a mouse there, except in games with anti-cheat protection, and stops as soon as the game appears.
- **Switch apps with the controller.** The PS or Xbox button lists open programs. Go to one, with the controller as a mouse, or close it.
- **Two displays on at once.** If you use both at the same time, the app only changes which one is the main display.
- **Library.** Every game you own on Steam and Epic, installed or not, with covers, filters, search as you type and a random pick. Start a download without leaving immersive mode: the Steam window opens on top and the controller moves the pointer.
- **Sounds with a night mode.** Short, soft sounds for every action. From 10 PM to 7 AM they get very quiet on their own; you can also keep night mode always on, or turn the sounds off. Game volume is never touched.
- **Controller in games without controller support.** Each button becomes a key, one stick moves and the other aims, or the stick moves the pointer. You can change every button. It never runs in games with anti-cheat. For League of Legends, the app only fills in the controller buttons in the game's own settings (WASD mode), with a backup and undo.
- **Friends.** Your Steam friends with picture and current game, on the home screen and over the game: join, invite, send a ready-made message or write one with the controller, without opening Steam. No password, read from the Steam already open on the PC. Discord and other stores open on their own screen.
- **Achievement notice.** An animated notice with sound when you unlock one in a Steam game. You choose: top center, or in the corner, over Steam's own.
- **Trophies.** A tab with what is left for platinum in each game, a video tip for each achievement and 15 trophies from the app itself.
- **Achievements.** The home screen shows how many you have in each Steam game, your latest ones and the easiest ones left. It only reads what Steam already saved on the PC.
- **Game showcase.** After 5 minutes idle, immersive mode slowly shows your games' art. After 30 more, it goes dark to protect the screen.
- **Games on disk.** Lists Steam games by size and shows the ones not opened for 3 months. Uninstalling always goes through Steam's own prompt.
- **Remote power check.** PC check > Turn on the PC remotely shows what is ready and what is missing to start the PC with the controller or over the network.
- **Controller battery.** Shown at the top of immersive mode when the controller reports it.
- **Turbo.** Background programs step aside while you play and come back afterwards.
- **PC check.** Finds what costs FPS, fixes it with one click, and can undo it.
- **Your libraries.** Finds games from Steam, Epic, GOG and Xbox, plus the ones you add. It reads lists already on your PC, with no password.
- **Settings without leaving the mode.** Sound (volume, output, stereo or surround, quality, app sounds), performance (quiet, balanced, maximum), games and screens, controller and system. Only options your audio output accepts are shown.
- **Straight to the game, no launcher.** Skips the launcher window in games that allow it. Games with anti-cheat are left alone.
- **Music on the home screen and in the game menu.** Shows what is playing in Spotify or the browser, with cover art and time. During a game, the music part of the game menu changes the song, pauses, shuffles and repeats without leaving the match, and starts Spotify hidden if it is closed.
- **Browse apps without a mouse.** In Spotify, YouTube, Discord and other apps, a frame moves from button to button with the D-pad and scrolls the page by itself. L3 or Settings brings the pointer back.
- **Mouse, if you want it.** In immersive mode, move the mouse and it appears. The wheel moves through games and lists, and right-click goes back. In apps, press L3 to turn the controller into a mouse. You can turn mouse use off in Settings.
- **You choose the screens.** One screen at a time or both together, and which one immersive mode opens on. Watch a video on the TV while you play on the monitor: the video keeps its sound and speed. In Settings, System, or in the icon next to the clock.
- **Make the home screen yours.** Change the page style, cover size, background and frame and watch it happen live. Choose what is shown, and reorder or hide the bottom buttons.
- **Your opening music.** Keep the original, pick a calm one, use a song from your PC or none. Your song can keep playing softly on the home screen, and it stops when a game opens.
- **Favorites and hidden games.** Pin the games you play most to the start of the home screen and hide the ones you don't want to see. Hidden games stay in the Library.
- **Collections.** Sort games into groups with any name you like, even ones you have not downloaded yet. They become filters in the Library, and the home screen can show just one of them.
- **Screen saver.** After a few minutes idle, the TV shows your games' art and the time. Or have it just dim, or never start.
- **Break reminder.** If you want, a short note shows over the game every 1, 2 or 3 hours. Off by default.
- **Your week.** See how much you played on each of the last 7 days and which games took your time. It stays on your PC.
- **Updates inside the app.** Press Check for updates in Settings. The app downloads the new version from this page, checks that the file is the original and restarts. If the new one doesn't open, the old one comes back. It looks for a new version once a day and never installs by itself. You can turn that off.
- **Recompiled games.** Fan-made PC versions of classics, such as Zelda 64 Recompiled and Unleashed Recompiled. TelaJogos downloads only the recompilation, from each project's official page. The game is yours: it asks for your original file, checks it, and downloads nothing without it. It never downloads games or tells you where to find them.
- **Cancel a launch.** Picked the wrong game? Press Cancel on the opening screen: you go straight back, and the game that was starting is closed. A game that was already open is never touched. The screen also shows how long each game usually takes on your PC.
- **Always see what's new.** An Update button sits at the top of the screen. The news shows before you update and once more when the new version opens.
- **Clean by default.** The bottom bar shows only the essentials, and More holds the rest. Explanations show only on the selected line.
- **Controller notices.** Sound and an icon in the corner when a controller connects, disconnects or runs low on battery.
- **Light on your PC.** Animations stop when nobody sees them, the app checks less often while nobody is using the PC, and it gives memory back while you play. Next to the clock it uses about 18 MB of memory and 0.05% of the processor. With immersive mode open, 140 to 300 MB and around 1%, measured on a Ryzen 7 5700X. If the screen stutters on a slower PC, the app removes the heavy animations by itself. You can choose in Settings > Performance > Visual effects.
- **Turn off the controller.** Hold PS or the Xbox button for 3 seconds, on any screen. Your video or game stays on screen. Works over Bluetooth and with Xbox controllers. On a USB dongle or cable the PC cannot turn off a DualSense, so the app tells you to keep holding.
- **Volume of each app.** Game, music, chat and browser, one by one, over the game or in Settings.
- **Pauses music when a game opens.** Spotify playing on your phone or another device is left alone. Works for games started from the app or outside it. Turn it off in Settings, Sound.
- **Each app with its own backdrop.** The name, status and color of the selected program fill the screen. A program you already used shows its last picture, blurred and kept only in memory.
- **Keyboard that follows the field.** The app pulls the program up, shows what you type above the keys, and Search finds the program's own search box.
- **Idle screen with a clock.** After 5 minutes idle, your games' art moves slowly with a large clock, the date and the song playing.
- **Your shortcuts and your buttons.** Put programs and sites on the home screen and choose what each controller button does. The arrows jump from button to button in programs that allow it.
- **Closes what it opened.** Leaving immersive mode closes what it opened. Anything already open stays open.
- **Three home page styles.** Row, Drawer (the art fills the screen and the games slide up with the D-pad) or Library. In the Customize button.
- **Friends split by app.** One general tab and one for each app on the PC, with L1 and R1. The Steam list shows up right here; Discord, Xbox and the others open on their own screen, because they don't let outside apps read the list.
- **Cover art for every game.** Games from other stores get their cover, background and logo. The app first uses the addresses the Epic and GOG apps keep on your PC, then looks the game's name up in the public Steam store. Only the name is sent, and you can turn this off in Settings > System.
- **Report a problem.** Settings > Application gathers your Windows, hardware and the app's latest errors, with your name, folders and network removed. You see the whole text, copy it and decide whether to post it. If the app next to the clock crashes, it writes down why and comes back on its own.
- **Find games on this PC.** One button scans your drives for games installed outside the stores, and you choose which ones go in. For Steam, Epic and GOG, keep the official app signed in: TelaJogos reads the list that app stores on your PC and never asks for a password.
- **Saved games.** Copies your progress after each session into Documents\TelaJogos_saves and brings back any of the last 5 copies from More > Saved games. For games with very large save folders, it keeps the newest saves, up to 300 MB. Turn it off in Settings, Games and screens.
- **Languages.** English, Portuguese, Spanish, French and German. The app follows Windows, and you can change it in Settings. Translations live in [idiomas.tsv](codigo/idiomas.tsv); corrections are welcome.

</details>

Outside Max Optimization, the app doesn't read or change game memory. Max Optimization places a component in the folder of the offline game you choose, and that component runs inside the game. In Overwatch, League of Legends, Deadlock and Helldivers 2, turbo doesn't touch the game process. The app doesn't search for games or recommend download sites; you are responsible for where your files come from.

## Turn on the PC with the controller

You can press the PS or Xbox button from the couch and have the PC wake straight into immersive mode. It takes three things:

1. **The PC asleep, not shut down.** When it is fully off, the USB port can't pass the controller's signal along. That's why the app offers "sleep" when downloads finish.
2. **A USB adapter that can wake the PC.** Ordinary Bluetooth often can't.
3. **In the app:** Settings > Start immersive mode with Windows.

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

### PC fully off? Use Wake-on-LAN

The controller can't start a PC that is shut down, but the network can. The signal comes from a phone, a smart speaker or any other device that is on at home, not from the controller.

| PC state | How to start it |
|---|---|
| Asleep | PS or Xbox button, with one of the adapters above |
| Shut down | Wake-on-LAN, from a phone or another device on the same network |

1. **Connect the PC with a network cable.** Wi-Fi usually can't do this from a shut-down PC.
2. **BIOS:** allow the network card to power on the PC and turn off deep sleep. Names change with the brand, and the app shows the ones for yours: ASRock, "PCIE Devices Power On" on and "Deep Sleep" off; ASUS, "Power On By PCI-E" on and "ErP Ready" off; MSI, "Resume By PCI-E Device" on and "ErP Ready" off; Gigabyte, "Wake on LAN" on and "ErP" off. They may vary slightly by model.
3. **Network card**, in Device Manager > Properties > Advanced: enable "Wake on Magic Packet" and, on Realtek cards, "Shutdown Wake-On-Lan". Under Power Management, let it wake the computer.
4. **Turn off Fast Startup**, in Control Panel > Power Options > Choose what the power buttons do. It often blocks Wake-on-LAN after a shutdown. Startup may take a few seconds longer.
5. **On the phone**, on the same network, use any Wake-on-LAN app with the "Physical address" that `ipconfig /all` shows for the cabled card.
6. Shut the PC down and send the signal.

TelaJogos doesn't send the signal or change these settings, but it checks most of them for you (except the BIOS) and shows the addresses to copy. "Test over the network" puts the PC to sleep and then checks in Windows whether the network really woke it. To land straight in immersive mode, keep "Start immersive mode with Windows" on; Windows may still ask for your PIN first.

**Status:** not tested yet on the PC this app was built on.

## Alexa control (100% local and free)

TelaJogos emulates a local smart-home bridge on your Wi-Fi network — no cloud, no developer account, and no subscription:

1. Keep your PC and Echo on the same network with **Settings > App > Alexa control (local network)** turned on.
2. Say to your Echo: **"Alexa, discover devices"** and wait about 20 seconds.
3. Five virtual devices appear in Alexa:
   - **Modo Imersao** — opens or closes Immersive Mode.
   - **TV do PC** — switches between your TV and Monitor.
   - **Volume do PC** — sets Windows volume from 0% to 100% or mutes.
   - **Suspender PC** — puts the PC to sleep.
   - **Desligar PC** — starts a 60-second cancellable shutdown countdown.
4. **Routine tip:** in the Alexa phone app, create a routine (e.g. *"Alexa, gaming time"*) that turns on **TV do PC** and **Modo Imersao** together.

### Accepting Windows permission prompts (UAC) from the couch

For security, when Windows dims the screen for an administrator prompt (UAC / *Secure Desktop*), it blocks simulated clicks from any controller (PlayStation or Xbox). TelaJogos automatically drops its loading curtain and pauses timeouts so the prompt is never hidden. If you want to click **Yes** with your controller from the couch while keeping UAC prompts on, open Windows **Change User Account Control settings** and lower the slider by one step (*"Notify me only when apps try to make changes to my computer — do not dim my desktop"*), or tap confirm from a phone remote app such as KDE Connect.

## Shortcuts

| Shortcut | Action |
|---|---|
| Ctrl+Shift+F9 | Switch display |
| Ctrl+Shift+F10 | Open the window |
| Ctrl+Shift+F11, or hold Create + Options (View + Menu on Xbox) | Immersive mode; with a game open, the game menu |
| Ctrl+Shift+F12 | Enter and exit immersive mode, or bring Windows back while a game is open |
| PS or Xbox button 3 times, on the desktop | Immersive mode (can be turned off in Settings) |
| PS or Xbox button, in immersive mode | Open programs. Press it again to go back to your video or app |

## How to use

Every change is built and tested by GitHub Actions on Windows Server 2022, Windows Server 2025 and Windows 11 ARM. Those machines have no graphics card, so frame generation is tested on real PCs only.

You need 64-bit Windows 10 or 11. The compiler already comes with Windows (.NET Framework 4).

```powershell
powershell -ExecutionPolicy Bypass -File .\compilar.ps1
powershell -ExecutionPolicy Bypass -File .\instalar.ps1
```

`instalar.ps1` starts the app, adds a desktop shortcut and makes it open with Windows.

Displays are detected automatically. Changed monitors? Use Settings and detect the displays again.

`ferramentas/testar.ps1` runs the tests on copies of the game files, and needs the listed games installed. The code and its comments are in Portuguese.

## Improve it

The source code is all here, under the [MIT license](LICENSE): use it, change it and share it. Found a bug or have an idea? Open an [issue](https://github.com/BrokintusAgudus/TelaJogos/issues). To send a change, read the short [contributing guide](docs/CONTRIBUTING.md). Translations are in [idiomas.tsv](codigo/idiomas.tsv), one line per text.

TelaJogos is free and stays that way. If it helped you, you can [support it on Ko-fi](https://ko-fi.com/bronkitusagudus).

Game names, logos and artwork belong to their owners. TelaJogos is not affiliated with Sony, Microsoft, Valve or any game publisher.

<sub>Friends, songs and achievement numbers in the pictures are examples. The in-game menu and achievement pictures show the app's real panels placed over game artwork.</sub>
