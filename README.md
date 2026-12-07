# CombatCues

Tells you when to parry or roll. An icon above your character's head flashes early enough for you to react in time. It never blocks or rolls for you.

## What it does

- A **cyan shield** means parry: raise your shield. A **violet curved arrow** means roll.
- The icon shows dim when a projectile is on its way to you, then pulses once at the moment to press.
- The pulse comes early by your reaction time, so pressing when you see it lands inside the game's parry or roll window.
- It learns your reaction time from how fast you block or roll after each pulse.

It covers projectiles: greydwarf rocks, arrows, spears, and area attacks such as bombs and Yagluth's meteors. An area attack that will land with you inside its blast always asks for a roll.

It also covers these melee attacks: Seeker claws, slam, flying slam and pincers, Seeker Brood pincers, Goblin longsword, Greydwarf, Blob, Skeleton, Bjorn swipe and Deathsquito. If the swing is interrupted, the cue goes away. A Deathsquito attacks faster than your reaction time, so its cue flashes right away.

A small white pointer on the icon's edge shows where the attack comes from: up for ahead of you, down for behind (`ShowDirection`).

Without a shield that can parry, or against an attack you can't block, the cue asks for a roll.

## Install

Only you need it, nothing on the server. Needs [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/).

Download `CombatCues-<version>.zip` from [Releases](../../releases), then:

- **r2modman / Thunderstore Mod Manager:** Settings > Import local mod, pick the zip.
- **Manual:** copy `plugins/CombatCues.dll` from the zip into `BepInEx/plugins` of your Valheim folder.

## Configuration

`BepInEx/config/rkmax.combatcues.cfg`:

| Setting | Default | What it does |
|---|---|---|
| `Enabled` | true | Shows the cues |
| `ReactionMs` | 300 | Starting reaction time |
| `AdaptReaction` | true | Learns your reaction time from your presses |
| `DodgeInvulnDelayMs` | 100 | Roll-to-invincibility delay until your own rolls measure it |
| `WarnSeconds` | 1 | How long the dim warning shows before the pulse |
| `PulseMs` | 120 | Length of the pulse |
| `IconSize` | 30 | Icon size in pixels at 1080p |
| `ShowDirection` | true | Shows the pointer toward the threat on the icon |
| `ParryColor` / `RollColor` | cyan / violet | Cue colours |
| `TimingLog` | false | Writes attack and reaction times to `BepInEx/CombatCues/timings.csv`, used to tune the cues; it grows without limit, so turn it on only while tuning |

## Build

```sh
dotnet build src/CombatCues -c Release -p:Deploy=true   # close the game first
dotnet test tests/CombatCues.Tests
```

Valheim installed somewhere else: add `-p:ValheimDir=<path to Valheim>`. `scripts/package.sh` needs bash (Linux, macOS or WSL).

## More mods

Part of [NO fun mods](https://rkmax.github.io/valheim-no-fun-mods/), the index of my Valheim mods: each one removes something the game makes you suffer.

## Credits

Original mod: made from scratch, not based on or inspired by any other mod.

## License

[MIT](LICENSE)
