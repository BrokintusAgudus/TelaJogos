# TelaJogos tutorial

**English** · [Português](TUTORIAL.pt-BR.md) · [Back to the start](../README.md)

1. [Install](#1-install)
2. [First run](#2-first-run)
3. [Use it with a controller](#3-use-it-with-a-controller)
4. [Optimize a game](#4-optimize-a-game)
5. [Pick a display for each game](#5-pick-a-display-for-each-game)
6. [Menu over the game](#6-menu-over-the-game)
7. [Start the PC in immersive mode](#7-start-the-pc-in-immersive-mode)
8. [Measure FPS](#8-measure-fps)
9. [Turn it off or remove it](#9-turn-it-off-or-remove-it)
10. [Common problems](#10-common-problems)

## 1. Install

You need 64-bit Windows 10 or 11.

**Ready-made program**

1. Open [Releases](https://github.com/BrokintusAgudus/TelaJogos/releases) and download `TelaJogos.exe`.
2. Put it in a folder of its own, such as `Documents\TelaJogos`. The app keeps its settings and backups there.
3. Open `TelaJogos.exe`.

The program has no paid digital signature, so Windows may say it doesn't know the publisher. If you'd rather not trust the ready-made file, build it yourself: it takes one command and gives you the same program.

**Build from source**

There is nothing to install: the compiler comes with Windows. Get the code from **Code > Download ZIP**, extract it, open PowerShell in the folder and run:

```powershell
powershell -ExecutionPolicy Bypass -File .\compilar.ps1
powershell -ExecutionPolicy Bypass -File .\instalar.ps1
```

The first command builds the program. The second starts it, adds a desktop shortcut and makes it open with Windows.

## 2. First run

The app asks to look at your PC. Click **Check my PC**: it reads your parts, displays and installed games. Nothing changes in Windows unless you click, and you can undo it.

With more than one display, it asks whether you want **one at a time** or **both together**.

After that, the app stays next to the clock. Click its icon to open the window.

### If a game is missing

1. In immersive mode, open **Settings > System > Find games on this PC**. In the window, it is on the **Download** page.
2. Choose **Scan the drives**. It takes from a few seconds to a minute.
3. Take out anything that isn't a game and press **Add**.

To see the games in your Epic or GOG account, open the store's official app and sign in there. TelaJogos never asks for your password.

## 3. Use it with a controller

It works with PlayStation (DualSense) and Xbox controllers.

To open immersive mode, press the **PS or Xbox button 3 times** on the desktop, hold **Create + Options** (View + Menu on Xbox), or press Ctrl+Shift+F11.

| Button | What it does |
|---|---|
| D-pad or stick | Move through your games |
| Cross (A on Xbox) | Select. On a cover it opens the game page; on **Play** it starts it |
| Circle (B on Xbox) | Back |
| L1 and R1 | Switch between Games, Library, Apps, Captures and Trophies |
| L2 and R2 (LT and RT on Xbox) | Move through games in Games, switch filters in the Library and Trophies |
| Options (Menu on Xbox) | Power |
| L3 (LS on Xbox), inside apps | Switch between the frame and a mouse pointer |
| Mouse | Wheel moves through games and lists, right-click goes back |
| PS or Xbox | Open programs. Press again to go back to your video or app |

To leave, choose **Back to Windows**.

Don't want the 3 presses? Turn off **Settings > PS button 3 times opens immersive mode**.

## 4. Optimize a game

1. In immersive mode, pick the game and move up to **Optimize**.
2. Choose **Fast response** (more FPS and a quicker controller) or **Best picture**.
3. Start the game.

The app backs up the game's file before changing it. To undo, open **Optimize > Put it back as it was**.

Not every game allows its graphics to be changed from outside. For those, the app only shows what to choose inside the game. The time on the button is a target, not a promise: the result depends on the game and the PC.

### Max Optimization

For offline games, **Optimize > Max Optimization** also adds frame generation (2x to 4x).

1. Close the game and choose **Turn on Max Optimization**. The app downloads what it needs the first time.
2. Start the game. In some games you also need to turn on DLSS frame generation in the graphics menu.
3. To change between 2x, 3x and 4x, open the in-game menu and choose **Frames**.

To cover every offline game at once, use **Settings > Performance > Max Optimization for all games**. The app works while no game is open, and the same screen restores all games.

To undo one game, open the same screen and turn it off: the original files come back. If the game crashes or the picture glitches, turn it off. If your antivirus blocks a file, don't create an exception for it; leave Max Optimization off.

### Go back to a saved game

After each session, the app keeps a copy of your progress when it finds the game's save folder. If it doesn't know the game, play and save once: it sees which save folder changed and remembers it. To go back to one:

1. Close the game.
2. On the home page, pick the game and open **More > Saved games**.
3. Pick the date and confirm with **Go back to**. Your current progress is copied first, so you can undo this.

If Steam asks which files to use, choose the ones on this PC. The copies are in `Documents\TelaJogos_saves`. To turn it off: **Settings > Games and screens > Copy saved games**.

## 5. Pick a display for each game

In the app window, pick the game and click the display it should open on. Sound follows, and everything goes back when the game closes.

Changed monitors or TVs? Use **Settings > Detect displays again**.

## 6. Menu over the game

With a game open, press the **PS or Xbox button**. You can share your screen, talk to friends, open the browser, take a capture, control music, set the volume of each program and close the game.

Choose **TelaJogos** to enter the app without closing the game. To return, press the PS or Xbox button, or pick **Back to game**.

Under **Customize** you choose the layout (drawer on the left or right, bar at the bottom, panel in the center) and the buttons, add programs and websites, and turn on FPS in the corner.

The game must run in **borderless window**. In exclusive fullscreen, Windows doesn't let another window show on top.

### Music

The menu shows the song that is playing. **Square** pauses, **L1 and R1** change the song. Press **right** (or **down**, with the panel in the center) to move into the music part and use the other buttons: shuffle, repeat and open Spotify. If Spotify is closed, **Square** opens it hidden and starts playing. On an Xbox controller, Square is X and L1/R1 are LB/RB.

### Turn off the controller

Hold **PS** or the **Xbox button** for 3 seconds, on any screen. Your video or game stays on screen, so you can keep watching with the controller off. With a DualSense on a USB dongle or cable, keep holding for about 10 seconds: only the controller itself can turn off in that case. You can disable this in Settings, Controller.

### Friends

In the game menu or on the immersive mode home screen, open **Friends**. With Steam open and signed in, you see your friends with their picture and current game. Pick someone to join their game (when the lobby is open), invite them to play, send a ready-made message or write your own with the on-screen keyboard. Steam stays in the background.

The app never asks for a password and keeps nothing outside your PC. Discord, Xbox, Battle.net and other stores don't let outside apps read the list: each one has its own tab (L1 and R1) and opens on its own screen.

### Achievement notice

When you unlock an achievement in a Steam game, a notice with sound appears at the top center of the screen. Steam's own notice stays in the corner. Want the app's notice to cover Steam's? Under **Settings > Games and screens > Achievement notice**, pick the corner where Steam shows its own. Steam's may be visible for 1 or 2 seconds before it is covered. Achievements that fewer than 10% of players have appear in gold. It shows the picture, the game, your account total and how many players have that achievement. The app follows the total Steam keeps on the PC and asks the running Steam which one it was, with no password and without changing anything. In games with anti-cheat it shows the notice without asking which one. Turn it off or see an example in the same place.

In exclusive full screen only the sound plays, so the game is not minimized. Notices during play are still only for Steam games.

### Trophies and platinum

In immersive mode, press R1 until you reach the **Trophies** tab. Each game is a tower, and each achievement lights up a floor. Move with the d-pad and press Cross (A on Xbox) to see what is left, one by one, easiest first. On each achievement, Cross looks for a video tip. Secret ones only show if you ask.

To include games from other stores, install GOG Galaxy, link your accounts there and let it load the list. The app reads what GOG Galaxy saved on the PC, with no password. Some stores only give the totals, without the list.

## 7. Start the PC in immersive mode

Turn on **Settings > Start immersive mode with Windows**. If something goes wrong on one start, the next one is the normal Windows start.

To wake the PC with the controller or start it from afar, see [Turn on the PC with the controller](../README.md#turn-on-the-pc-with-the-controller).

## 8. Measure FPS

Windows only shows game FPS to users with that permission. Under **Optimize > Measure real FPS**, accept the Windows prompt and restart the PC. After that, the app compares sessions and undoes a change that didn't help.

## 9. Turn it off or remove it

1. For each game you optimized, use **Put it back as it was**.
2. In **Settings**, turn off **Start immersive mode with Windows** and **Start with Windows**.
3. Right-click the icon next to the clock and choose **Exit**.
4. Delete the app folder and the shortcut.

## 10. Common problems

| Problem | What to do |
|---|---|
| The PS button also opens Steam or the Game Bar | In Steam, under Settings > Controller > Advanced settings, turn off the **guide button chords** option and the option that makes the **guide button focus Steam**. Steam's PS + other button shortcuts stop working. In games where Steam handles the controller, it may still open. In the app window, under Settings, check the "PS button opens" button |
| The menu doesn't show over the game | Set the game to borderless window |
| The controller doesn't respond | Turn it off and on; the app finds it within seconds |
| A game is missing from the list | Use **Find games on this PC** (section 2) |
| The screen stutters | In immersive mode, **Settings > Performance > Visual effects > Light** |
| Controller can't click "Yes" on Windows permission prompts (UAC) | By design, Windows blocks controller/virtual mouse input on the dimmed Secure Desktop. To allow clicking with your controller from the couch while keeping UAC notifications on, open Windows **Change User Account Control settings** and move the slider one notch down (*"Notify me only when apps try to make changes to my computer (do not dim my desktop)"*), or confirm via a phone remote app such as KDE Connect |
| Something else went wrong | In the window, **Settings > Application > Report a problem** copies the technical details, with your name and folders removed, and opens [Issues](https://github.com/BrokintusAgudus/TelaJogos/issues) |
