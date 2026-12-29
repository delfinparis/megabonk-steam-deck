# BonkQoL on Steam Deck

Mods for Megabonk on a Steam Deck, set up by one script. No Windows needed: the game runs through Proton.

You get:

- The [BonkQoL](https://thunderstore.io/c/megabonk/p/NoHurry/BonkQoL/) mod by NoHurry (1.0.0), with its loader, BepInEx (6.0.794).
- **Controller support** for BonkQoL's menu, which otherwise needs a mouse.
- A **Map tab** that tells you when a new map is worth keeping, gives each thing on the map its own icon, and lets you drop pins.
- A **Runs tab** that saves the build and results of your runs.
- A picture-shape fix, automatic save backups, and a desktop icon for updates.

Status: the mod, controller support and picture fix work on a real Steam Deck (December 2026). The Map and Runs tabs are new and haven't been tried on one yet.

## What's in the menu

Open the menu by clicking both sticks (L3 + R3), then switch tabs with L1 and R1. Tabs marked *blocks scores* stop Steam score uploads for that run while they're in use.

| Tab | What it does |
| --- | --- |
| HUD | Hide, fade, resize or move parts of the screen |
| Leaderboard | See whether this run's score will upload, or block uploads yourself |
| Loadout | Choose what you start a run with (*blocks scores*) |
| Banish | Keep items, weapons and tomes out of your runs (*blocks scores*) |
| Sell | Sell weapons and tomes during a run (*blocks scores*) |
| Inspect | More detail when you point at things in the pause menu |
| Map | Get told when a new map is a good one, and see clearer icons and pins on the map |
| Runs | Look back at your past runs |

### HUD

Hide the whole HUD, or set 39 parts one by one. Each part can be shown or hidden, and **Customize** changes its opacity. Most can also be resized and moved. **Reset** puts one part back, and **Reset Everything** puts them all back.

- **Health and bars:** HP bar, floating HP bar, HP numbers, shield bar and numbers, overheal bar, XP bar, ability bar
- **Counters:** gold, chest cost, kills, silver, level, FPS
- **Timers and alerts:** run, stage and speedrun timers, swarm and boss alerts, final swarm panel, objective box, score popups
- **Map and gear:** minimap, weapon and tome slots, passive items, boss and shrine markers, shrine info, enemy scaling info
- **Effects:** damage numbers, enemy HP bars, pickup text, gold flash, low-HP red edge, color filter, time-freeze effect, crosshair, button tips and prompts

### Leaderboard

- Shows whether this run's score is safe to upload or blocked, and how many uploads were blocked.
- **Manual Block Uploads:** block every run's score, whatever else is on.
- **Log Blocked Uploads:** write each blocked upload to the log.

### Loadout

- Turn custom starting loadouts on or off. Your choices are kept while it's off.
- Pick a different starting weapon and extra bonus weapons.
- Pick starting tomes and their levels.
- Pick starting items and how many of each. You can filter the list by rarity.

### Banish

- Turn it on or off. Your block list is kept while it's off.
- Block any weapon, tome or item from showing up in runs, with filters for long lists.
- **Unlimited In-Run Banishes:** keeps your banish count at 99.

### Sell

- Sell a weapon or tome you own mid-run to free its slot. You can't sell your last weapon.
- **Gold Refund:** on or off, and how much gold per level (0 to 500).
- **Banish on Sell:** also keeps what you sold from coming back that run.
- **Confirm Click:** asks before selling.

### Inspect

Point at a weapon, tome or item in the pause menu to see more. Each of these can be turned off:

- Live weapon stats and cooldowns
- Total weapon upgrades so far
- Tome bonuses and your current stat
- Item rarity, count and description
- Tooltips that appear faster

### Map: new map messages

When stage 1 loads, a message shows what's on the map, whether it's a good one, and what's missing if it isn't. You decide whether to restart; the game itself isn't changed. Later stages aren't checked, because you can't reroll them.

| Setting | Forest and Desert | Odds | Graveyard | Odds |
| --- | --- | --- | --- | --- |
| Casual | 7+ Moai and Shady Guys together | 1 in 3 | 6+ Bald Heads | 1 in 3 |
| **Suggested** (default) | 2+ microwaves, and 4+ Moai or 8+ Moai and Shady Guys together | 1 in 6 | 7+ Bald Heads | 1 in 6 |
| Great | 8+ together, 2+ microwaves, 2+ Boss Curses | 1 in 23 | 9+ Bald Heads | 1 in 30 |
| Dream | 9+ together, 2+ microwaves, 3+ Boss Curses | 1 in 196 | 10+ Bald Heads | 1 in 85 |
| Custom | Your own numbers | | Your own numbers | |

- To make your own, press **-** or **+** next to a number. It starts from the setting you had and becomes Custom. "any" means it doesn't matter.
- **Enough Moai, or enough Moai + Shady together, will do:** when on, a map needs only one of those two.
- **Legendary Shady Guy, Legendary microwave and golden Charge Shrine:** each has its own switch, and all start on. The message adds a line for them, and shows even if the map misses your numbers. Golden Charge Shrines give only Legendary upgrades; they're the only shrines with a special version. About 1 in 5 Forest or Desert maps has a Legendary Shady Guy or microwave. There are no published odds for golden shrines, so turn that switch off if it shows up too often.
- Forest and Desert share one setting. Graveyard has its own.
- Turn off all messages, or only the ones for maps that miss. A Legendary or golden find still shows with those off.
- **Reset to Suggested** goes back to the default. **Close and show an example** lets you see the message.

The odds are worked out from published spawn rules, not measured in the game. The research is in [docs/map-alert.md](docs/map-alert.md).

### Map: icons and pins

Each of these has its own switch.

- **Icons:** a hat for Shady Guys, a microwave, a skull for Boss Curses and so on, instead of similar dots. Shady Guys and microwaves are colored by rarity: white, blue, pink, then gold for Legendary. A golden Charge Shrine has a gold bolt.
- **Icon list:** shows what the icons mean while the full map is open.
- **Your own pins:** click the right stick to drop a pin where you stand, with an arrow to it on the minimap. Click again on the same spot to pick it up. You can choose another button. If the game already uses that button for something, both will happen.
- **Arrows to good finds:** once you've been near a Legendary Shady Guy, Legendary microwave or golden Charge Shrine, an arrow points back to it until it's used.
- **Arrows to portals:** once you've been near a boss or stage portal, an arrow points back to it on every tier.
- **Show the boss portal before you find it:** off by default. It's an advantage, so it blocks score uploads for any run where it's used.

Pins last until you leave the stage.

### Runs

Each run is saved when you die, win, restart or quit to the menu, with its weapons, tomes, items, kills, time and most damaging sources. Runs you leave in the first minute aren't kept, and closing the game mid-run loses that run.

It keeps the newest 200 runs, plus any you star. They're in `BepInEx/config/bonkqol-run-history.txt`, which updates don't touch.

### The menu window

- **Pop Out** turns a tab into its own window. **Dock** or **Dock All** puts it back.
- The bar at the bottom changes the window's opacity and resets its size. X on the controller fills the screen.

## Setup

Do steps 1 to 5 in Desktop Mode. Commands go in Konsole.

1. **Download the installer and back up your save.** Close the game. On GitHub, open **Releases** and download `install-bonkqol.tar.gz`. In Downloads, right-click it > **Extract** > **Extract archive here**, then run:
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

   Or double-click `install-bonkqol.sh` and choose **Execute**. It's already allowed to run, as long as it came from the `.tar.gz`.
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
| A | Select. On a slider, hold A and push left or right. If you've scrolled away from the chosen option, the first press goes back to it |
| Right stick | Scroll (lists also scroll by themselves as you move) |
| L1 / R1 | Previous / next tab, including popped-out ones |
| X | Fill the screen, or go back to normal size |
| B | Close the menu |

While the menu is open, the game ignores the controller. It doesn't pause, so pause first if you're mid-run.

This needs a **Gamepad** controller layout in Steam, which is the default. If the options can't be found, the stick and D-pad move a pointer instead, and a line of live readings shows at the top of the menu. Set `ShowReadings` to `true` to always show that line, or edit `StickSpeed` to change the pointer speed. Both are in `BepInEx/config/com.delfinparis.bonkqol.controller.cfg`. To remove the plugin, delete `BepInEx/plugins/BonkQoLController`.

### Trackpad instead

1. In Gaming Mode, open Megabonk's page > controller icon > **Edit Layout**.
2. **Back buttons:** set **R4** to the keyboard key **F1**.
3. **Trackpads:** set the **right trackpad** to **As Mouse**, and its **click** to **Left Mouse Click**.

## Leaderboards

According to the mod's docs, custom starting loadouts, expanded banish and selling items block Steam score uploads for that run. The HUD options and pause tooltips don't. The Map and Runs tabs don't either, except for showing a boss portal you haven't found. Some leaderboard sites that aren't Steam's, such as [Leaderboard.gg](https://megabonk.leaderboard.gg/), don't allow mods at all.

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

If it says 0, delete the file and extract `install-bonkqol.tar.gz` again. If that doesn't help, on GitHub use **Copy raw file** instead, paste into a new file in Kate, and save it to Downloads as `install-bonkqol.sh`.

### "This is the native Linux version"

The game folder has no `Megabonk.exe`. Redo step 2 and wait for the download. If none starts, restart Steam.

You'll also see this message if you pass the script a wrong folder.

### No message when a map loads

Open the **Map** tab. The first line says if the map can't be read, and **Close and show an example** tests the message. The log has a line for each map: run `grep "new map" ~/.local/share/Steam/steamapps/common/Megabonk/BepInEx/LogOutput.log`.

### Map icons look wrong, or there are none

Turn off **A different icon for each kind of thing** in Map > Icons and pins to get the game's own icons back. To see what went wrong, run `grep -iE "icon|pins" ~/.local/share/Steam/steamapps/common/Megabonk/BepInEx/LogOutput.log`.

### The mod doesn't show up

Check the log:

```
tail -n 30 ~/.local/share/Steam/steamapps/common/Megabonk/BepInEx/LogOutput.log
```

- **No `BepInEx` folder:** the installer didn't finish. Redo step 4.
- **Mod works but the controller doesn't:** run `grep -i controller` on that log. It should say `Controller ready` and `Controller: running`. If there's nothing, run the installer again and check it prints `Added controller support, map pins and run history`.
- **No log file:** the loader never started. Recheck steps 2 and 5.

To open the game folder: Steam > right-click Megabonk > Manage > Browse local files.

## Updating versions

To update the mod on your Deck, close the game and double-click **Install or update BonkQoL** on the desktop. The first install adds that icon. It gets the latest release from GitHub, or uses the newest installer in Downloads if it can't. The installer backs up your save, removes the previous version and installs the new one. Your mod settings and any other mods are kept.

The script only accepts the exact mod and loader files it was tested with. To update, change the download URLs and the two SHA-256 values in the script.

The source for the controller support, Map tab and Runs tab is in `controller/`. After changing it, run `controller/build.sh <path to BepInEx/core> <path to BepInEx/interop>` to test it, build it, embed it in the installer and pack `dist/install-bonkqol.tar.gz`. Attach that file to a new GitHub release. BepInEx creates the `interop` folder the first time the game starts. It's made from the game's code, so don't share or commit it. The plugin depends on the internals of BonkQoL 1.0.0 and the game, so check it again when either is updated.
