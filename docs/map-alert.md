# Map Alert: plan and research

Status: built as the **Map** tab, with the four presets below and custom numbers. Legendary alerts were added in 1.8.0. How to use it is in the [README](../README.md#map). Not yet tried on a real Deck.

- "Default" below is called **Suggested** in the menu.
- Legendary Shady Guys, Legendary microwaves and golden Charge Shrines ([only Legendary stat bonuses](https://megabonk.wiki/wiki/Charge_Shrine)) are bonus alerts with their own switches. They don't change whether a map counts as good.
- Counts come from the game's own shrine counter. Every new map's counts are written to `BepInEx/LogOutput.log`, which can be used to check the odds.

The research behind the presets follows.

---

## Chase Moais and microwaves, not chests

On Forest and Desert, the ideal starting map has **8 or more Moais and Shady Guys combined, 2 microwaves, and at least 2 Boss Curses**. That is about 1 map in 23. A good default alert is looser: **2 microwaves, plus either 4+ Moais or 8+ Moais and Shady Guys combined**, about 1 map in 6. Graveyard needs its own rule, because what matters there is Bald Heads (Balance Shrines), and **10 or more is the "keep this map" mark**, about 1 in 85. If you only want to clear tiers, you don't need to reset at all. Two cautions: the odds are calculated from spawn rules published mainly by one fan site, not measured in the game, and no source shows that better maps lead to more kills.

## Four presets cover most players

The presets are my judgement. The "Based on" column shows which ones copy a published target. All of them check stage 1 only, since you can't reroll later stages without restarting.

**Forest and Desert** (same spawn rules, so same presets)

| Preset | Alert when the map has | Odds | Based on |
|---|---|---|---|
| Casual | 7+ Moai + Shady | 1 in 3 | My judgement |
| **Default** | 2 microwaves, and 4+ Moai or 8+ Moai + Shady | **1 in 6** | [Steam 300k-kill guide](https://steamcommunity.com/sharedfiles/filedetails/?id=3668329509) |
| Great | 8+ Moai + Shady, 2 microwaves, 2+ Boss Curses | 1 in 23 | [BonkScanner "Perfect"](https://github.com/ALuiell/BonkScanner/blob/HEAD/src/app/config.py) |
| Dream | 9+ Moai + Shady, 2 microwaves, 3+ Boss Curses | 1 in 196 | [BonkScanner "Perfect+"](https://github.com/ALuiell/BonkScanner/blob/HEAD/src/app/config.py) |

**Graveyard**

| Preset | Alert when the map has | Odds | Based on |
|---|---|---|---|
| Casual | 6+ Bald Heads | 1 in 3 | My judgement |
| **Default** | 7+ Bald Heads | **1 in 6** | My judgement, set to match the Forest default |
| Great | 9+ Bald Heads | 1 in 30 | My judgement |
| Dream | 10+ Bald Heads | 1 in 85 | [bonk.wiki](https://bonk.wiki/max-runs.html) |

"1 in 6" is an average, not a promise. To have a 90% chance of seeing one, expect about 13 maps for the Forest default and about 52 for Great.

## Only a few features change between maps

Each Forest or Desert stage has **14 shrine slots**. Each slot is an equal roll between Moai, Shady Guy, Boss Curse, Magnet and Challenge, so you average 2.8 of each ([bonk.wiki](https://bonk.wiki/faq.html)). A Magnet or Challenge therefore takes a slot that could have been something better. Chests (46), Charge Shrines (15), Greed Shrines (8) and pots (55) are the same every time, so **an alert should ignore them**.

| Feature | Why it matters |
|---|---|
| Moai | Free item choice that gets the full benefit of your Luck ([bonk.wiki](https://bonk.wiki/faq.html)) |
| Shady Guy | Another item choice, but it costs gold. About 7% are Legendary ([bonk.wiki](https://bonk.wiki/faq.html)) |
| Microwave | Copies an item you have, using up another of the same rarity ([bonk.wiki](https://bonk.wiki/economy.html)) |
| Boss Curse | More bosses, so more free chests: 3 per stage with no curses, 12 with three. Bosses also get tougher ([bonk.wiki](https://bonk.wiki/max-runs.html)) |
| Bald Head (Graveyard only) | Doubles one stat and halves another, and the doublings stack ([bonk.wiki](https://bonk.wiki/max-runs.html)) |

Boss Curses help only if your build kills bosses quickly. The 300k guide suggests [trying two first](https://steamcommunity.com/sharedfiles/filedetails/?id=3668329509). They also don't appear until you have [played more than 2 runs](https://bonk.wiki/faq.html), so a new account can't trigger Great or Dream.

## Tools agree on eight, but not on rarity

Eight Moais and Shady Guys combined, with 2 microwaves, is the most common bar. The tools borrow from each other, though, so that isn't fully independent agreement. BonkScanner's [default templates](https://github.com/ALuiell/BonkScanner/blob/HEAD/src/app/config.py) look like this:

| BonkScanner template | Moai + Shady | Microwaves | Boss Curses | Odds |
|---|---|---|---|---|
| Light | 7+ | 2 | 2+ | 1 in 10 |
| Good | 8+ | 2 | 1+ | 1 in 15 |
| Perfect | 8+ | 2 | 2+ | 1 in 23 |
| Perfect+ | 9+ | 2 | 3+ | 1 in 196 |
| Boss Rush | 5+ | 1+ | 5+ | 1 in 18 |

Eight Moai + Shady with 2 microwaves, ignoring curses, is 1 in 13.

Players disagree about rarity. The 300k guide wants [common (white) microwaves](https://steamcommunity.com/sharedfiles/filedetails/?id=3668329509), because they work three times and can copy Keys. Requiring two white ones moves the default from 1 in 6 to 1 in 10. bonk.wiki instead treats a [Legendary microwave](https://bonk.wiki/max-runs.html) as the prize, at about 1 Forest stage in 27. One rank-100 player [advises against microwaving at all](https://steamcommunity.com/sharedfiles/filedetails/?id=3768205904). I would leave rarity out of the default and offer it as an optional setting.

## Your goal decides how picky to be

**Clearing tiers:** play the map you get. The rank-100 guide is written to work [without "resetting a million times"](https://steamcommunity.com/sharedfiles/filedetails/?id=3768205904). Casual is there if you want a stronger start.

**High kills on Forest:** use Default for a 300k attempt and Great for a serious leaderboard push. A good map still won't rescue bad item luck, as the [300k guide](https://steamcommunity.com/sharedfiles/filedetails/?id=3668329509) says. I found no separate kill-run target for Desert.

**Record attempts:** go to Graveyard. Every run above the Forest record of 2,011,436 kills [was played there](https://bonk.wiki/tiers.html), and the record maps had [11 and 13 Bald Heads](https://bonk.wiki/faq.html). Don't reuse Forest numbers: Graveyard has 28 slots and [4, 6 or 8 microwaves](https://bonk.wiki/faq.html), so 8+ Moai + Shady alone shows up on **77% of maps**.

## Custom settings need only a few sliders

My suggestion is minimums for Moai, Shady Guy, Moai + Shady combined, microwaves, Boss Curses and Bald Heads, with separate Forest/Desert and Graveyard profiles. The default also needs an "either/or" option for its two Moai rules. Add optional switches for microwave rarity and for a Legendary Shady Guy or Legendary microwave. At least one of those two appears on about 1 Forest map in 5, so it works better as a bonus message than as the main alert.

One setup detail matters. The Megabonk Community Patch [raises the default to 2 microwaves](https://thunderstore.io/c/megabonk/p/turnipthebeet/Megabonk_Community_Patch/), so the odds here don't apply with it. If every map has 2, the Forest default would fire on about 1 map in 3.

Mods also carry a leaderboard risk. The third-party site [Leaderboard.gg bans them](https://megabonk.leaderboard.gg/), and I found no developer statement on map-reset tools. Without mods, the game's own [Shrine Counter setting](https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1818752592131516) shows how many of each shrine a map has.

## What is still unproven

- **Spawn rules:** they rest mainly on bonk.wiki, which says it reads the code of game version 1.0.69. A few details match other sources, but I didn't check the code.
- **Odds:** they assume 1 or 2 microwaves are equally likely. The site doesn't state that split, though its 1-in-27 figure fits it.
- **Results:** no source links map quality to final kills. The case rests on how the features work and what players say.
- **The subreddit mod:** I couldn't open Reddit, Nexus or YouTube, so I can't confirm which mod you saw. [BonkScanner](https://github.com/ALuiell/BonkScanner) is my best guess. [Better Minimap](https://thunderstore.io/c/megabonk/p/wafuruns/MegabonkBetterMinimap/) also fits, since it shows a map rating in the game.

## Conclusion

The best map alert is a time-saver, not a promise of a big run. Start with Default and tighten it only if it fires too often for your goal. If the mod also logs the counts from each new map, 100 or more maps would show whether these odds hold in the real game.
