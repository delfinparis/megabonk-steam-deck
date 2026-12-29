# BonkQoL on Steam Deck

Installs the [BonkQoL](https://thunderstore.io/c/megabonk/p/NoHurry/BonkQoL/) mod (1.0.0) and its loader, BepInEx (6.0.794), for Megabonk on SteamOS. No Windows needed: the game runs through Proton.

Status: the mod is installed and working on a real Steam Deck (December 2026).

## Setup

Do steps 1 to 5 in Desktop Mode. Commands go in Konsole.

1. **Download the installer and back up your save.** Close the game. Open `install-bonkqol.sh` on GitHub, click **Download raw file**, then run:
   ```
   bash ~/Downloads/install-bonkqol.sh --backup
   ```
   It should say `Backed up your save to` and a folder. If it prints nothing, see [The installer prints nothing](#the-installer-prints-nothing). Do this before switching to Proton.
2. **Switch to the Windows version.** Steam > right-click Megabonk > Properties > Compatibility > force **Proton 9.0**. Proton Experimental should also work, but it updates often and could break mods. Let the download finish. The game folder should now contain `Megabonk.exe`, not `Megabonk.x86_64`.
3. **Launch once and check your unlocks are there**, then quit. If they're missing, stop; switching Proton off should bring back the old save. If the text is a blur, see [Blurry text](#blurry-text).
4. **Install.** This backs up your save again first, including the Proton one.
   ```
   bash ~/Downloads/install-bonkqol.sh
   ```
   It should end with `Installed. Last step:`.

   To double-click the file instead: right-click it > Properties > Permissions, allow it to run as a program, then double-click it and choose **Execute**.
5. **Set the launch option.** Steam > Megabonk > Properties > General > Launch Options:
   ```
   WINEDLLOVERRIDES="winhttp=n,b" %command%
   ```
6. **Launch.** The first start can take a few minutes, and a text console window may open. "BonkQoL v1.0.0" should show in the bottom-right corner.

## Controls

The installer adds a small plugin that lets the gamepad control the mod menu. BonkQoL itself only supports a mouse and the F1 key.

Tested on a real Steam Deck.

| Button | Action |
| --- | --- |
| Click both sticks (L3 + R3), or a button set to F1 | Open or close the menu |
| D-pad or left stick | Move from option to option |
| A | Select. On a slider, hold A and push left or right |
| Right stick | Scroll (lists also scroll by themselves as you move) |
| L1 / R1 | Previous / next tab |
| X | Fill the screen, or go back to normal size |
| B | Close the menu |

While the menu is open, the game ignores the controller. It doesn't pause, so pause first if you're mid-run.

This needs a **Gamepad** controller layout in Steam, which is the default. If the options can't be found, the stick and D-pad move a pointer instead, and a line of live readings shows at the top of the menu. Set `ShowReadings` to `true` to always show that line, or edit `StickSpeed` to change the pointer speed. Both are in `BepInEx/config/com.delfinparis.bonkqol.controller.cfg`. To remove the plugin, delete `BepInEx/plugins/BonkQoLController`.

### Trackpad instead

1. In Gaming Mode, open Megabonk's page > controller icon > **Edit Layout**.
2. **Back buttons:** set **R4** to the keyboard key **F1**.
3. **Trackpads:** set the **right trackpad** to **As Mouse**, and its **click** to **Left Mouse Click**.

## Leaderboards

According to the mod's docs, custom starting loadouts, expanded banish and selling items block Steam score uploads for that run. The HUD options and pause tooltips don't.

## Turning mods off and on

```
bash ~/Downloads/install-bonkqol.sh --off
bash ~/Downloads/install-bonkqol.sh --on
```

`--off` stops the mods loading but leaves their files in the game folder.

## Save backups

Every install backs up your save before changing anything, and stops if the backup fails. Backups go in a dated folder in `~/Megabonk-save-backups`, and old ones are never deleted. To make one at any time:

```
bash ~/Downloads/install-bonkqol.sh --backup
```

To restore, close the game and open the backup. Its `README.txt` lists where each folder came from; copy the contents back there. If Steam then reports a cloud conflict, choose the local files.

## Troubleshooting

### Blurry text

The Windows version can start at a very low resolution. On the main menu, click the top button in the bottom-left stack (Settings), then the second tab. Click the value in the first row (Resolution) and choose **1280 x 800**.

### Black bars at the sides

The game can start in a 4:3 picture. The controller plugin sets it back to 1280 x 800 within a few seconds of starting. To turn that off, set `FixScreenShape` to `false` in `BepInEx/config/com.delfinparis.bonkqol.controller.cfg`.

### The mod menu changed size

BonkQoL shrinks its menu to fit the game window and saves the smaller size. Set the game's resolution to **1280 x 800** (see [Blurry text](#blurry-text)), then click **Reset** at the bottom of the mod menu, or press **X** on the controller.

### The installer prints nothing

The downloaded file is probably empty. Check its size:

```
wc -c ~/Downloads/install-bonkqol.sh
```

If it says 0, delete the file. On GitHub, use **Copy raw file** instead, paste into a new file in Kate, and save it to Downloads as `install-bonkqol.sh`.

### "This is the native Linux version"

The game folder has no `Megabonk.exe`. Redo step 2 and wait for the download. If none starts, restart Steam.

You'll also see this message if you pass the script a wrong folder.

### The mod doesn't show up

Check the log:

```
tail -n 30 ~/.local/share/Steam/steamapps/common/Megabonk/BepInEx/LogOutput.log
```

- **No `BepInEx` folder:** the installer didn't finish. Redo step 4.
- **Mod works but the controller doesn't:** run `grep -i controller` on that log. It should say `Controller ready` and `Controller: running`. If there's nothing, run the installer again and check it prints `Added controller support`.
- **No log file:** the loader never started. Recheck steps 2 and 5.

To open the game folder: Steam > right-click Megabonk > Manage > Browse local files.

## Updating versions

To update the mod on your Deck, download the latest `install-bonkqol.sh`, then double-click **Install or update BonkQoL** on the desktop. The first install adds that icon, and it runs the newest installer in Downloads. The installer backs up your save, removes the previous version and installs the new one. Your mod settings and any other mods are kept.

The script only accepts the exact mod and loader files it was tested with. To update, change the download URLs and the two SHA-256 values in the script.

The gamepad plugin's source is in `controller/`. After changing it, run `controller/build.sh <path to BepInEx/core>` to test it, build it and embed it in the installer. It depends on BonkQoL 1.0.0's internals, so check it again when updating the mod.
