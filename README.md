# CombatCues

A client-side Valheim mod that tells you when to parry or roll. It never blocks or rolls for you: it shows a cue above your character's head early enough for you to react in time.

## What it does

- A **cyan shield** means parry: raise your shield. A **violet curved arrow** means roll.
- The icon shows dim when a projectile is on its way to you, then pulses once at the moment to press.
- The pulse comes early by your reaction time (300 ms to start), plus half the 0.25 s parry window, or plus the delay before a roll turns invincible. That way a late press still lands inside the game's window.
- The mod learns your real reaction time from how fast you block or roll after each pulse, and measures the roll's invincibility delay from your own rolls.

It covers projectiles: greydwarf rocks, arrows, spears, and area attacks such as bombs and Yagluth's meteors. An area attack that will land with you inside its blast always asks for a roll.

It also covers melee swings aimed at you whose wind-up the timing log has measured: Seeker claws, slam, flying slam and pincers, Seeker Brood pincers, Goblin longsword, Greydwarf, Blob, Skeleton, Bjorn swipe and Deathsquito. Each swing lands a fixed time after it starts, so the cue counts down from the swing's start and drops if the swing is interrupted. A swing faster than your reaction time (Deathsquito) pulses right away.

With `ShowDirection` on (the default), a small white pointer on the icon's edge shows where the threat comes from, relative to the camera: it points up for a threat ahead and down for one behind you. It follows the attacker or the incoming projectile the cue is for, and hides for an attack from straight above.

Parry needs a shield with a parry bonus and a blockable projectile or swing. Otherwise the cue asks for a roll, if the projectile can be dodged.

## Timing log

With `TimingLog = true` the mod appends events to `BepInEx/CombatCues/timings.csv` (columns `time,event,actor,detail,a,b,c`):

| Event | Actor | a / b / c |
|---|---|---|
| `enemy_attack` | creature prefab | distance to you; detail has the attack animation |
| `player_hit` | attacker prefab | seconds since that attacker's attack start, if under 3 s (melee wind-up) / block timer if blocking / for projectiles, hit time minus that projectile's predicted hit time, else time since the last pulse |
| `threat` | projectile prefab | predicted seconds to hit / speed / distance |
| `cue_now` | projectile prefab, or creature and swing | seconds left at the pulse / lead used / reaction used |
| `reaction` | | your measured reaction / the running average |
| `dodge_press`, `dodge_invuln_start`, `dodge_invuln_end` | | roll input to invincibility / running average; invincibility length |

`player_hit` detail starts with the hit type and main damage type (`EnemyHit Blunt`, `Burning Fire`, ...), so lingering damage is told apart from swings and projectiles. It also records whether you were blocking, rolling or invincible when the hit landed and, for projectiles, `proj=<prefab>` of the projectile it was matched to.

## Install

Requires [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/).

```sh
dotnet build src/CombatCues -c Release -p:Deploy=true
```

This copies `CombatCues.dll` to `BepInEx/plugins` of the default Steam install; pass `-p:ValheimDir=...` for another path. Close the game first.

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
| `TimingLog` | true | Writes the timing log |

## Development

```sh
dotnet test tests/CombatCues.Tests
```

The tests cover the Unity-free parts: projectile flight and time to impact, cue timing, and reaction tracking.

## Credits

Original mod. Written from scratch against Valheim's own code; not based on or inspired by another mod.
