# Modern Arsenal compatibility (plan, 2026-11-23)

Finished; historical.

Goal: with Modern Arsenal (modid `modernarsenal`, our mod, repo `../VS Arsenal`) installed, rusted gun parts, guns and old
rounds are a rare scavenging find in Backrooms worlds without skewing balance. Target: the hotfix after `fix/0704`
(not in the build being gated). Without Modern Arsenal, nothing changes.

## Research findings (both repos, 2026-11-23)

- MA's rusted loot is a block behaviour on vanilla `game:lootvessel` (tool/ore); its traders patch vanilla trade lists.
  Backrooms has neither, so today MA in a Backrooms world is craft-only.
- Crafting is Level 8-gated: iron/steel ore only in L8; blasting powder = 4 saltpeter + 2 sulfur + bituminous coal
  (saltpeter reachable from the 0704 build); brass/lead from salvage.
- Gunfire is silent to Backrooms creatures: MA alerts via vanilla `AiTaskSeekEntity` (only Facelings have it);
  Backrooms hunters listen to `MenaceSystem` noise (`MakeNoise`/`RaiseNoise`). MA bullets are not entities, so no
  impact noise either.
- MA blasts decide by `EnumBlockMaterial` + `block.Resistance` (`BlockDestruction.cs:111`) and never consult
  `GetBlastResistance`, which is where Backrooms makes tier-99 blocks blast-proof (Protection.cs). Roofs and dividing
  walls are probably breachable by a rocket today (needs a test).
- Rusted parts count as IRON mechanism/barrel only: with found parts alone only M1911, R870, Marlin 39A, Win 21 can be
  restored; steel guns need forged steel parts. Restoring needs fat (L47 shucks, kitchen props) and a Gun Repair Kit
  (iron ingot, flax twine, fat).
- MA "corroded ammo" is plain fresh FMJ.
- Template: `src/Entities/Rewards.cs` other-mod schematics (0.610.4): rolled on cache break, no layout version, old
  worlds included, absent mod = no change.

## Decisions (the user, 2026-11-23)

1. Gun pool tiered: iron-tier civilian guns from Level 4; steel civilian/police from Level 8; military rifles very
   rare and deep; heavies (Barrett, RPG-7, M79, M249, BAR, M40A3) super rare, only at danger >= 0.82
   (L9, L10, L11, L73, Fun, !).
2. Old ammo = new MA corroded rounds: ~15% misfire (round lost, clear with R), ~0.9x damage, pulled down at the bench
   for a worn casing + lead bits.
3. Gunshots heard, very loud: MA server event per shot/blast; Backrooms loudness = noise radius / 32 (pistol ~1.0,
   rifles 1.3-1.8, Barrett ~2.8, suppressed/subsonic ~0.2); feeds the heard-from-afar hunters.
4. Lore: guns are relics; Backrooms adds no guns of its own; the Level 15 note stays true (no MA loot in Level 15).
5. Rarity: about one rusted iron-tier gun by the time a typical player reaches Level 8, steel guns 1-2 per run,
   heavies well under 1 per run. Tune by simulated cache breaks, not guesses.
6. Explosions respect Backrooms protection (MA checks blast resistance); drywall/glass/wood still break by MA rules.
7. No creature HP/boss changes: ammo scarcity, misfires, L8 powder and noise are the balance. Immortals stay immortal.
8. Traders: city + 9th Road wanderers buy spent brass/corroded rounds; the 9th Road sometimes sells a Gun Repair Kit
   or lens and small lots of corroded 9mm/.22/12 ga at a steep price. Never guns.
9. Cache pool: rusted guns, rusted parts, spent brass, corroded rounds, plus rare old frag/flash grenades (danger
   >= 0.82). Nothing else.
10. No new world setting: honour MA's RustedGunLoot, RustedGunLootMult, DisabledGuns (sent over the bridge).
11. Nothing above Level 4 (danger >= 0.4, as the schematics).
12. Ship together with a handshake: MA 0.500.0-pre.3 + the Backrooms hotfix; Backrooms gun loot is on only when MA
    announces the bridge.
13. Text: one handbook Salvage line plus one rare wanderer's note (a shot fired and regretted), MA-only, en + es.

## Build outline

Backrooms (branch off the released 0704 commit, own worktree):
- `src/Entities/ArsenalBridge.cs`: listen for MA's handshake (version, loot config) and noise events via
  `api.Event` bus (no assembly reference); noise -> `MenaceSystem.MakeNoise(shooter, ..., loudness, "gunshot"/"blast")`.
- `Rewards.cs`: arsenal roll per cache break (survival, d >= 0.4, not Level 15), tiered pools above; codes resolved with
  `Make` so absence is silent; a `/backrooms rig bal arsenal` sim to set the chances.
- Wanderer wares added at runtime (no `modernarsenal:` codes in JSON -> clean boot without MA).
- Handbook line + note, gated on the bridge; lang en/es-419/es-es.
- Gate: harness cases for MA absent (no change) and present (bridge, rates in band, shot raises noise).
- No layout version.

Modern Arsenal 0.500.0-pre.3:
- Event bridge: handshake at RunGame; per shot after the radius is computed (`FirearmServer.cs:344`,
  `FirearmServer.Launchers.cs:147`) and per explosion (frag, flash, rocket, 40 mm).
- Corroded rounds (new codes; misfire, pull-down recipe); MA's own ruin loot gives them too (default unless the user
  says otherwise).
- `BlockDestruction`: skip blocks whose `GetBlastResistance` is very high.

## Contract (agreed with the Modern Arsenal session, 2026-11-23)

- `modernarsenal:bridge` (server, synchronous query): Backrooms pushes an empty TreeAttribute; MA fills int `bridge` = 1,
  string `version`, bool `rustedLoot`, float `lootMult`, string[] `disabledGuns` (DisabledGuns ids: m1911 ... m79),
  int `guns` = 23, bool `corroded` (true only when every corroded variant is registered), string[] `calibers`.
- `modernarsenal:noise` (always pushed): double `x y z`, float `radius` (AI radius before EnclosedNoiseMult; frag 64,
  flash 48, 40 mm HE 72, rocket 90, times NoiseRadiusMult), bool `suppressed`, string `kind` shot|launch|explosion|flash
  (tripod M249 = shot; bayonet none; a 40 mm launch is "launch" and its HE detonation a separate "explosion"; a dud
  pushes nothing), long `entityId`, string `item` (full code).
- Corroded rounds `modernarsenal:ammocorroded-<cal>` for 9mm 45acp 22lr 12ga 357 3030 3006 556 762x39 762x51 50ae 50bmg;
  ~15% misfire, ~0.9x damage; pulled down: worn casing + lead (22lr lead only, 762x39 lead + scrap, 12ga worn hull + lead);
  MA's own ruin loot uses them.
- MA BlockDestruction skips any block with GetBlastResistance >= 1000 (both modes).
- Stable codes: rustedgun-<id>, rustedpart-mechanism/barrel, casing-<cal> (no 22lr; 38spl exists), hull-12ga,
  grenade-frag/flash, gunkit, gunpart-lens.
- MA 0.500.0-pre.3 (networkVersion bumped); documented in MA's docs/API_NOTES.md.

## Status

- 2026-11-23: Backrooms side built on branch `feat/arsenal` (worktree `../VS Backrooms-arsenal`, off main 220ee659) as
  0.701.4-pre.1. Chances in `ArsenalBridge` (GunChance 1.25 % per cache from Level 4, 2 % from Level 8, heavies 0.1 %
  and grenades 0.4 % at danger 0.82, parts 2 %, brass 2.5 %, rounds 2 %, note 1 %), all times MA's RustedGunLootMult.
  The cache counts per level are not measured (telemetry has almost no deep play), so "about one gun by Level 8"
  assumes roughly 80 caches broken in Levels 4 to 7: retune from deep-play telemetry.
- Not yet tested with MA itself (its pre.3 build pending), nor in a client (the handbook paragraph, the note, the wares).
