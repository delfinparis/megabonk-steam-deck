# BonkQoL on Steam Deck

Installs the [BonkQoL](https://thunderstore.io/c/megabonk/p/NoHurry/BonkQoL/) mod (1.0.0) and its loader, BepInEx (6.0.794), for Megabonk on SteamOS. No Windows needed: the game runs through Proton.

Status: installer tested on a mock Steam folder, not yet on a real Deck.

## Setup

1. Steam > Megabonk > Properties > Compatibility > force **Proton 9.0**. Let the download finish.
2. Launch once and check your unlocks are there. Proton keeps saves in a different place. If they're missing, stop; switching Proton off should bring back the old save.
3. In Desktop Mode, open Konsole and run this from the folder holding the script:
   ```
   bash install-bonkqol.sh
   ```
4. Steam > Megabonk > Properties > General > Launch Options:
   ```
   WINEDLLOVERRIDES="winhttp=n,b" %command%
   ```
5. Launch. The first start can take a minute or more. "BonkQoL v1.0.0" should show in the bottom-right corner.

## Controls

The menu opens with F1. In the controller settings, set a back button to F1, and the right trackpad to mouse with its click as left click.

## Turning mods off and on

```
bash install-bonkqol.sh --off
bash install-bonkqol.sh --on
```

## Troubleshooting

Check `BepInEx/LogOutput.log` in the game folder. If it doesn't exist, the loader never started: recheck steps 1 and 4.

The script only accepts the exact mod and loader files it was tested with. To update versions, change the download URLs and the two SHA-256 values in the script.
