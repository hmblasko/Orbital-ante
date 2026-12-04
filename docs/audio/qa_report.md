# Audio QA report

Written by `tools/audio/qa.py`. Every number here was measured from the files on disk. **None of it is a listening result**: these checks can prove a file is clean, level, loops exactly and measures differently from its neighbours. They cannot say it sounds good.

**Result: PASS** (0 failed checks, 8 warnings).

## Warnings
- Audio/Sfx/combat/fx_slowmo_in: 86% of its energy is under 250 Hz, so little of it would reach Deck speakers
- Audio/Sfx/melee/melee_butterfly_knife_takedown: 100% of its energy is under 250 Hz, so little of it would reach Deck speakers
- Audio/Sfx/melee/melee_hit_wall_01: 100% of its energy is under 250 Hz, so little of it would reach Deck speakers
- Audio/Sfx/melee/melee_laser_sword_ready: 86% of its energy is under 250 Hz, so little of it would reach Deck speakers
- Audio/Sfx/player/player_land_01: 89% of its energy is under 250 Hz, so little of it would reach Deck speakers
- Audio/Sfx/player/player_land_02: 87% of its energy is under 250 Hz, so little of it would reach Deck speakers
- Audio/Sfx/ship/ship_engine_ignite_01: 90% of its energy is under 250 Hz, so little of it would reach Deck speakers
- Audio/Sfx/ship/ship_engine_ignite_02: 91% of its energy is under 250 Hz, so little of it would reach Deck speakers

## Sound effects

162 events, 262 files, all 48 kHz.

- Highest true peak in any file: -1.0 dB.
- Clipped samples: 0 files affected.
- Loudness of one-shots as played (file loudness plus the event's volume): -41 to -14 LUFS.

## Weapon distinctiveness

Each shot is reduced to twelve numbers (length, tail decay, brightness, how pitched it is, energy in eight bands). The table is the distance between weapons; the last column is the largest distance between two recordings of the *same* weapon. A weapon is distinct when every other weapon is further away than its own recordings are from each other.

| | rifle | smg | handcannon | sniper | suppressed | laser_revolver | raygun | laser_shotgun | own spread |
|---|---|---|---|---|---|---|---|---|---|
| **rifle** | - | 4.9 | 3.6 | 2.1 | 7.5 | 3.4 | 2.4 | 2.5 | 1.2 |
| **smg** | 4.9 | - | 7.9 | 5.8 | 4.1 | 4.3 | 4.9 | 6.7 | 1.7 |
| **handcannon** | 3.6 | 7.9 | - | 4.1 | 10.1 | 6.1 | 5.2 | 3.2 | 1.6 |
| **sniper** | 2.1 | 5.8 | 4.1 | - | 8.0 | 4.0 | 3.0 | 2.4 | 1.2 |
| **suppressed** | 7.5 | 4.1 | 10.1 | 8.0 | - | 6.5 | 6.7 | 8.5 | 1.5 |
| **laser_revolver** | 3.4 | 4.3 | 6.1 | 4.0 | 6.5 | - | 3.7 | 4.2 | 0.7 |
| **raygun** | 2.4 | 4.9 | 5.2 | 3.0 | 6.7 | 3.7 | - | 3.5 | 1.1 |
| **laser_shotgun** | 2.5 | 6.7 | 3.2 | 2.4 | 8.5 | 4.2 | 3.5 | - | 0.7 |

## Creature warnings and the clock

Each creature warns with two sounds: its wind-up, then its aim (one hard mark, played when it takes aim). *Ring* is how far a sound stands, in dB, over its neighbouring pitches two semitones either side of the clock's tick (979 and 1629 Hz) or of its warning's knocks (640 Hz); the clock's own tick stands 37 to 55 dB over. Allowed: under 10. *Mark over wind-up* compares the loudest 5 ms of each above 200 Hz, as played (at least 5 dB). *Wind-up heard* is the wind-up's loudest 100 ms above 200 Hz, so a quiet one is not lost on the Deck's speakers (at least -35 dB).

| Creature | Aim's mark at | Mark rings at 979 / 1629 Hz | Wind-up rings at 979 / 1629 / 640 Hz | Mark over wind-up | Wind-up heard |
|---|---|---|---|---|---|
| strider | 6 ms | -32 / 1 | -3 / -5 / -2 | 10.1 dB | -26.8 dB |
| sprinter | 4 ms | -1 / -4 | -1 / -10 / -1 | 12.2 dB | -28.7 dB |
| roller | 8 ms | -8 / 5 | 6 / 2 / 2 | 12.4 dB | -31.0 dB |
| hunter | 4 ms | -3 / -3 | 3 / 3 / 0 | 11.2 dB | -26.3 dB |
| maw | 7 ms | 0 / -16 | 3 / -3 / 7 | 8.0 dB | -26.4 dB |
| biter | 4 ms | 2 / -3 | 3 / -6 / -1 | 8.9 dB | -29.3 dB |
| screamer | 4 ms | 4 / -16 | 3 / -2 / -1 | 10.0 dB | -31.7 dB |
| ambusher | 5 ms | -8 / -4 | 0 / 1 / 3 | 8.4 dB | -24.8 dB |
| stalker | 4 ms | -14 / -4 | 1 / 6 / 2 | 19.0 dB | -31.1 dB |

## The glance and the armour knock against the marks

A shot that a creature's armour turns plays the glance and the creature's knock, while the creature may be about to give its one hard mark. *Front* is its level 1 ms after it starts as a share of its loudest moment, above 200 Hz (the bright marks are at 0.6 to 1); allowed for the glance, which is in the player's head on every shot: at most 0.35 (the knock keeps a knock's front). *Brightness* is the centre of its first 45 ms; allowed: under 2 kHz (the bright marks are at 2.4 to 4.8 kHz). *Under the quietest mark* compares the loudest 5 ms above 200 Hz as played (the glance only; the knock plays where the mark does); allowed: at least 6 dB. *Nearest mark* is the gunshots' measure of difference to the closest mark (two sounds closer than 1.5 are told apart badly); allowed: at least 3. *Rings*: as for the wind-ups, under 10.

| Sound | Front | Brightness | Under the quietest mark | Nearest mark | Rings at 979 / 1629 / 640 Hz |
|---|---|---|---|---|---|
| hit.glance | 0.10 | 1317 Hz | 6.4 dB | 7.0 (strider) | 2 / 3 / 2 |
| impact.armor 1 (worst of 0.42 to 1.06) | 1.00 | 1590 Hz |  | 4.0 (strider) | 6 / 4 / 9 |
| impact.armor 2 (worst of 0.42 to 1.06) | 0.90 | 1847 Hz |  | 3.6 (strider) | 4 / 6 / 7 |

## Creature calls against the marks

A creature that hunts by sight calls once as it sees the player afresh. *Front* and *Nearest mark* as for the glance (allowed: at most 0.35, at least 3). *Loudest at* is where its loudest 5 ms falls (a mark's is in its first 45 ms; allowed: after 45 ms). *Under its mark* compares the loudest 5 ms above 200 Hz of the call and its own kind's aim, as played (allowed: at least 3 dB). *Rings*: as for the wind-ups, under 10.

| Sound | Front | Loudest at | Under its mark | Nearest mark | Rings at 979 / 1629 / 640 Hz |
|---|---|---|---|---|---|
| creature.hunter.spot 1 | 0.10 | 99 ms | 10.2 dB | 3.3 (sprinter) | -2 / -10 / -0 |
| creature.hunter.spot 2 | 0.15 | 169 ms | 9.6 dB | 3.7 (sprinter) | -1 / -10 / -2 |

## The prize envelope

*Rings* is measured as for the creature wind-ups at the three loudest moments (allowed: under 10). *Under 250 Hz* is the share the Deck's speakers lose (allowed: under 85%). *As played* is the file's loudness plus its volume. *Nearest reward* is the gunshots' measure of difference to the closest other reward sound (allowed: at least 2.5).

| Sound | Length | As played | Under 250 Hz | Rings at 979 / 1629 / 640 Hz | Nearest reward |
|---|---|---|---|---|---|
| envelope_present | 1.50 s | -35.5 | 19% |  | 8.1 (reward.loot.common) |
| envelope_star | 0.45 s | -30.2 | 0% |  |  |
| envelope_rattle_01 | 0.55 s | -34.2 | 0% | -10 / 2 / -12 |  |
| envelope_rattle_02 | 0.55 s | -33.1 | 0% | -2 / 2 / -26 |  |
| envelope_rattle_03 | 0.55 s | -35.1 | 0% | -3 / 0 / -14 |  |
| envelope_seal_crack_01 | 0.40 s | -38.9 | 48% | 7 / 1 / 1 |  |
| envelope_seal_crack_02 | 0.40 s | -37.4 | 20% | -0 / -1 / -3 |  |
| envelope_seal_break | 0.70 s | -29.8 | 30% | 0 / 3 / -12 |  |
| envelope_flap | 0.72 s | -30.6 | 0% | 2 / 1 / -2 |  |
| envelope_card_slide | 1.15 s | -29.7 | 0% | -2 / 1 / -0 |  |
| envelope_kind_cosmetic | 0.50 s | -28.6 | 0% | 0 / -2 / 1 |  |
| envelope_kind_skin | 0.55 s | -27.9 | 3% | -2 / -4 / -1 |  |
| envelope_kind_upgrade | 0.60 s | -28.0 | 20% | -8 / 4 / 8 |  |
| envelope_kind_paint | 0.62 s | -29.5 | 0% | -2 / -4 / -1 |  |
| envelope_kind_art | 0.55 s | -28.1 | 0% | 2 / 2 / -25 |  |
| envelope_reveal_common | 1.40 s | -27.4 | 0% |  | 5.2 (reward.points.rack_end) |
| envelope_reveal_uncommon | 1.80 s | -26.1 | 0% |  | 8.0 (reward.points.rack_end) |
| envelope_reveal_rare | 2.40 s | -23.2 | 0% |  | 4.0 (reward.target) |
| envelope_reveal_exotic | 3.00 s | -20.4 | 22% |  | 3.3 (reward.tier3) |
| envelope_reveal_legendary | 3.80 s | -19.1 | 19% |  | 6.0 (reward.tier4) |
| envelope_reveal_celestial | 4.80 s | -16.8 | 2% |  | 6.3 (reward.tier3) |

The kind of prize over each reveal: its best own band over the reveal / above 200 Hz against the reveal, in dB (allowed: at least 6 / at least -6).

| Reveal | cosmetic | skin | upgrade | paint | art |
|---|---|---|---|---|---|
| common | 8.9 / 1.6 | 9.8 / 5.5 | 50.1 / 10.1 | 19.6 / 0.5 | 40.9 / 6.7 |
| uncommon | 10.3 / 1.2 | 14.9 / 4.1 | 54.1 / 9.1 | 10.3 / -0.9 | 50.7 / 6.8 |
| rare | 12.9 / -1.7 | 15.9 / 4.1 | 13.5 / 5.5 | 19.9 / -3.9 | 30.8 / 19.3 |
| exotic | 25.0 / 11.4 | 23.6 / 11.5 | 14.1 / 6.1 | 18.0 / -4.7 | 26.4 / 13.3 |
| legendary | 28.4 / 10.1 | 22.2 / 10.8 | 22.0 / 6.8 | 18.0 / -2.6 | 24.8 / 15.0 |
| celestial | 23.0 / -0.2 | 19.2 / 0.2 | 17.2 / 6.0 | 14.3 / -4.9 | 48.0 / 10.1 |

## The worm tunnelling

*Rings* as for the creature wind-ups, at its three loudest moments (allowed: under 10). *250 Hz to 1.75 kHz* is the share both the Deck's speakers and Mars's thin air keep (allowed: at least 50%).

| Sound | Length | As played, full | Rings at 979 / 1629 / 640 Hz | Under 250 Hz | 250 Hz to 1.75 kHz |
|---|---|---|---|---|---|
| creature_ambusher_tunnel | 2.40 s | -24.1 | 6 / 7 / 4 | 21% | 59% |

## Music

| Piece | Tempo | Bars | Length | Stems | Full mix | True peak | Under 250 Hz | Above 2 kHz | Loop exactness |
|---|---|---|---|---|---|---|---|---|---|
| All In | 126 | 64 | 121.9 s | 5 | -15.1 LUFS | -1.3 dB | 46% | 8% | -136.5 dB |
| Regolith Lullaby | 126 | 64 | 121.9 s | 6 | -17.5 LUFS | -1.5 dB | 55% | 5% | -138.7 dB |
| Burn Window | 126 | 64 | 121.9 s | 5 | -15.6 LUFS | -1.3 dB | 59% | 11% | -138.1 dB |
| Long Way From Anywhere | 126 | 64 | 121.9 s | 5 | -16.5 LUFS | -1.3 dB | 49% | 8% | -136.0 dB |
| What the Dish Heard | 126 | 48 | 91.4 s | 4 | -20.5 LUFS | -7.1 dB | 44% | 5% | -214.2 dB |

Loop exactness: each piece is rendered as three joined copies and the third is compared with the second. Below -100 dB means going round the loop is, sample for sample, the same as carrying on. Measured before Ogg encoding.

| Cue | Length | Lead-in | Loudness | True peak |
|---|---|---|---|---|
| hit_combat | 3.0 s | 0.00 s | -14.1 LUFS | -1.9 dB |
| resolve_combat | 7.5 s | 0.00 s | -14.2 LUFS | -3.0 dB |
| to_calm | 5.0 s | 0.00 s | -17.4 LUFS | -7.8 dB |
| to_combat | 5.1 s | 1.90 s | -13.2 LUFS | -1.2 dB |
| to_flight | 6.4 s | 3.81 s | -12.8 LUFS | -1.8 dB |

## The five-minute showcase (offline preview of the game's own decisions)

Whole run -23.51 LUFS. Highest peak of everything added together, with no limiter: **-4.53 dBFS**; samples over full scale: **0**.

| Section | Starts | Loudness | Peak | Music alone |
|---|---|---|---|---|
| Exploration | 0:00 | -25.7 LUFS | -7.4 dB | -26.4 LUFS |
| Discovery | 0:55 | -28.2 LUFS | -11.2 dB | -29.2 LUFS |
| Rising Tension | 1:38 | -24.5 LUFS | -8.3 dB | -25.0 LUFS |
| Combat | 2:13 | -20.4 LUFS | -4.7 dB | -23.0 LUFS |
| Chaos | 2:32 | -20.8 LUFS | -4.5 dB | -23.1 LUFS |
| Loot And Scoring | 3:10 | -24.2 LUFS | -10.5 dB | -27.5 LUFS |
| Take-Off | 3:36 | -22.6 LUFS | -7.0 dB | -24.7 LUFS |
| Return To Calm | 4:35 | -27.2 LUFS | -9.7 dB | -27.3 LUFS |

