# Midnight Hour: Devlog

A running log of what was built, what broke, and what's next. Newest entries go at the top.

<!--
Template: copy this block for each session.

## YYYY-MM-DD: Short title
**Time spent:** ~Xh
**Goal:** what I set out to do

### Done
- 

### Problems & fixes
- 

### AI prompts that mattered
- 

### Next
- [ ] 

**Screenshot / GIF:** Docs/devlog/YYYY-MM-DD.png
-->

---

## 2026-12-01: #18 README, DEVLOG, credits, screenshot
**Goal:** get the README and the docs ready to submit.

### Done
- **README:**
  - author: Harrison Min ([hmin6](https://github.com/hmin6))
  - the student's gameplay screenshot (`Docs/screenshot.png`, Floor 1 in battle), now committed with alt text
  - checked against the game and corrected:
    - targeting by role
    - the help overlay is on by default
    - Hermes and Jack Frost are the lobbed shots (not the starter kit's "Agi Inferno"), and Melchizedek has no projectile
    - health-bar pips for every ailment
    - the Shadow model look
    - the full project structure
    - the tested Unity version (6000.6.7f1, URP), instead of untested claims about 2022.3, Built-in and HDRP
  - credits were already done in #20
- **DEVLOG:** removed the 23 "Time spent: _(fill in)_" lines. The commit history shows when work landed, not how long it took, so they couldn't be filled honestly. The template keeps its own line for future entries.
- **`Docs/REQUIREMENTS.md`:** the submission row (G4 / P3) is Done, so every requirement is now Done. It still notes that the PDF's due date has passed.

### Problems & fixes
- None.

### AI prompts that mattered
- "Check that the README's feature list, controls and A+ list match the current game."

### Next
- [ ] #17 playtest and tune

---

## 2026-12-01: #20 Non-basic assets
**Goal:** meet requirement A's "non-basic assets" with openly licensed models, music, sound effects and a font, and credit every one.

### Done
- **Housekeeping:** merged PR #44 into `dev`, merged `dev` into `main` with a merge commit (PR #45, which closed #16), and fast-forwarded `dev` to `main`.
- **Assets, all downloaded from their official pages and checked to be CC0 or SIL OFL** (they live in `Assets/Resources/MidnightHour/`, with license files or license notes beside them):
  - **Quaternius Animated Monster Pack:** Bat, Dragon, Skeleton and Slime, used for 12 of the Shadow types
  - **Quaternius LowPoly RPG Characters:** six figures used as stand-ins for the Personas (no Persona likeness)
  - **Juhani Junkala, Chiptune Adventures:** a floor track and a boss track
  - **SFX:** "80 CC0 RPG SFX" (rubberduck) and "RPG Sound Pack" (artisticdude)
  - **Font:** Bebas Neue (OFL)
- **Wiring** (`Core/ArtLibrary.cs`): at startup it fills every *empty* Model Prefab, sound, music and font slot by name, so anything assigned in the Inspector wins (GameBootstrap → Art → `Use Bundled Art`). This avoids hand-editing scene references or `.meta` files.
- **Shadow models:** sized to the placeholder shape, centred (so towers still aim at the middle), tinted per type, and given the white mask with weakness-coloured eyes. Walk / Fly / Idle clips loop with the Playables API (`Core/ModelAnimation.cs`), so there's no Animator Controller asset. The Arcane Turret, Sleeping Table, Jailer and Opulent Hand keep their built shapes.
- **Persona figures** stand on the tower pillars, so tower heights still differ (requirement B). They turn upright to face the target, while an invisible head pivot does the actual aiming.
- **Audio:** a sound when a skill goes off, the Jailer's chain sound, and a boss track while the Jailer is out. Weakness, All-Out, kill, defeat and victory sounds, plus firing sounds by damage type (the fastest towers stay quiet). The display font is on headers, banners, buttons and names.
- New per-model fields on towers and Shadows: `modelHeight`, `modelYaw`, `modelTint`.
- **Docs:** README (the requirement-A row, credits, "Using your own art") and REQUIREMENTS.md (C11 / U11, G3, M1 and P4 done).

### Problems & fixes
- Kenney's sound packs need a signed link from their download button. Scripting that was blocked here, so CC0 packs from OpenGameArt (direct downloads) were used instead. Kenney's Impact and Interface Sounds are optional extras the student can add by hand.
- I can't see the models in the Editor, so their facing, scale and materials are unverified. `modelYaw` / `modelHeight` / `modelTint` let the student correct any of them in the Inspector.
- Matthew Pablo's "Colossal Boss Battle Theme" was CC-BY on OpenGameArt, but his own site now says to contact him before using his music, so "Omens" was used instead.
- `ParticleSystemShapeType` has no cylinder, so the aura emits from a box column around the figure.

- **Tartarus pass (same PR, after the first import):**
  - **Music** replaced with darker CC-BY 3.0 tracks: "Mysterious Ambience" (cynicmusic, credit pixelsphere.org) while deploying and between floors, "Perpetual Tension" (Zander Noriega) in battle, and "Omens" (Eliot Corley) while the Jailer is out. `GameManager.UpdateMusic` picks the track from the phase.
  - **Shadows:** a near-black glossy body, dark smoke particles, and a new simple blue mask (a plate with a brow ridge and dark eye slots), with the weakness-coloured eyes kept.
  - **Personas:** `Towers/PersonaAura.cs` adds motes and a soft light in the Persona's colour, plus a blue-flame burst when it fires (5 particles), pulses (14) or uses a skill (40).
  - **Volume:** `Music Volume` (0.4) and `Sfx Volume` (0.7) under GameBootstrap → Volume. They're tunable outside Play mode, apply live in Play mode, and **[** / **]** change the music in game (shown in a notice and on the pause screen).
- **Particles** use a generated soft-dot texture (`VisualFactory.SoftParticleMaterial`), so there's no texture asset. `RendererBounds` now ignores particles and lines, so smoke doesn't inflate the freeze shell or the colliders.

### AI prompts that mattered
- "Use only CC0 / free-license assets ... Wire them into the existing prefab and audio slots, record every asset's source and license in the README credits."
- "Make the look and sound fit Tartarus."

### Next
- [ ] Student imports and tests (Unity generates the `.meta` files, which go in this PR)
- [ ] #18 README author, screenshot and final credits check

---

## 2026-12-01: #16 Requirement check
**Goal:** check every CSCI 381 / 780 requirement against the game, and fix what code can fix.

### Done
- **Housekeeping:** fast-forwarded `dev` to `main` after the #43 merge commit, so both point at `d8825c4`.
- **`Docs/REQUIREMENTS.md`:** every requirement in the assignment's own wording (general, CSCI 780, and CSCI 381 for reference), where it lives in the code or game, and its status. The assignment PDF stays local (`/Docs/*.pdf` and `desktop.ini` are in `.gitignore`).
- **P1, "the game ends when an enemy completes its path":** the Opulent Hand used to reach the end without ending the game. It now escapes at 75% of the path (`EnemyDef.escapeAt`, `Enemy.Escape`): a golden poof and Fuuka's "It's getting away!", with no game over and no reward. The treasure exception is gone from `EnemyReachedGoal`, so every Shadow that reaches the team ends the game.
- **P2, enemy stats:** every type now has its own speed and its own HP. Death Twins 2.9 m/s, Magical Magus 3.1, Hakurou Musha 2.7, the Jailer 1.1, the Opulent Hand 150 HP. Fuuka's scan reads them from the data.
- **Content upgrade v14 is targeted:** it only changes values still at their old defaults, and sets the Hand's `escapeAt`.
- **Still open:** M1, non-basic assets (#20), the only unmet graded requirement. P3 / P4, README placeholders, screenshot and credits (#18).
- README (enemy row, Opulent Hand bullet) and STORY.md (decisions list) updated.

### Problems & fixes
- The assignment PDF gives the due date as Tuesday, November 17, which has passed. Flagged to the student.

### AI prompts that mattered
- "Go through every CS381 and CS780 requirement from the assignment and make a table."

### Next
- [ ] Student tests this PR and merges it into `dev`
- [ ] #20 non-basic assets (needed for the A grade), then #18

---

## 2026-11-30: Fixes from the student's test of dev
**Goal:** fix the HUD overlaps found in the first full test, add a way to reopen Fuuka's scan, and apply the student's decisions.

### Done
- **Test result (student):** the whole climb plays through on `dev` (intro, 6 floors, the Jailer and its summons, victory, loss with Retry / Retreat, the camera at 16:9 and 4:3, and the P / L toggles), with 0 Console errors and 0 warnings.
- **Skill buttons** are two lines now: the name on top, then the cost (left) and the state (right). The state is measured and never shares space with the name. Unknown states show "UNAVAILABLE", and the full reason is on hover.
- **Party cards** have their own layout (wider and taller): title, then member / element / role, then rate / projectile / height, and a bottom row with the placement cost (or ON FIELD) on the left and the SP readout on the right. The SP no longer sits in the title row, so long names like Penthesilea fit.
- **No overlaps at 16:9 or 4:3:**
  - Makoto's label row is measured, so the title, his SP and the Persona Swap button never collide, and the row widens if it has to.
  - The skill-targeting instruction (including Persona Swap's) is no longer drawn at the cursor, where it wrapped onto Makoto's cards. It sits in a fixed panel in the reserved strip.
  - Cursor hints (placing, dismissing) are measured, flip left at the screen edge, and flip above the cursor if they would land on a HUD panel.
- **Fuuka's scan, reopenable:** a SCAN [Tab] button between Fuuka's box and the start button, and the Tab key (`GameKey.Scan`, in both input tables). It shows the current floor's scan over the deploy phase or a battle, and the game waits while it's open. Tab, Esc or Enter closes it. It's listed in the help panel and the README controls.
- **Next floor's scan at the breather (after the retest):** the "CHANGE THE PARTY?" screen has a SCAN NEXT FLOOR [Tab] button. `FloorIndex` already points at the next floor there, so the same overlay shows that floor and you can pick members to counter it. While it's open, the party screen isn't drawn at all, so clicks and number keys can't change the party, and Enter closes the scan instead of confirming.
- **Second retest:** the scan button's label was cut off, so the button is now sized to its measured label. The very first party screen also gets it (SCAN FLOOR 1 [Tab]), so the starting party can be picked knowing Floor 1's Shadows.
- **Third and fourth retests:** the top-left status panel (floor, phase, FIELD, SHADOWS) showed through under the full-screen menus' banners. It now shows **only during deploy and battle**, and is hidden on the intro, the arrival and breather scans, the bond screen, both party screens, and victory / defeat. Fuuka's line box is hidden while the Tab scan is open, and her current line stops counting down, so it comes back unread when the scan closes.
- **Fixed with it:** IMGUI gives clicks to whatever was drawn first, so the tower cards, skill buttons and start button drawn *under* the battle scan overlay could still be clicked (a Self skill like Orgia Mode would fire). While the scan is open, nothing clickable is drawn underneath it.
- **Akasha Arts:** Shinjiro's skill is renamed from "Heavy Blow" in the code (`SkillEffect.AkashaArts`, same int value), README and STORY.md (the §5 table and the decisions list). Older DEVLOG entries keep the old name as history.
- **Mudo approved:** STORY.md §5 and the decisions list are updated, and the "(default)" note is gone from the skill text.
- **Content upgrade v13 is targeted:** it only renames the two skills in the scene's Members list. From now on upgrades must not reset lists, because the student may have tuned values.
- **Process:** PR #41's text now says "Part of #17", so #17 stays open until real playtesting. The batch self-merge was a one-time exception: from now on the student tests and merges.

### Problems & fixes
- The bar layout is identical at 16:9 and 4:3 (Makoto's cards are capped at 190 px, so both make two rows of 6), so the 4:3 overlap wasn't the static layout. The cursor-anchored Persona Swap hint wrapped to two lines and was drawn over the card rows when the mouse sat on the swap button.

### AI prompts that mattered
- "Fix these on dev (one PR into dev; I'll retest before merging)."

### Next
- [ ] The student retests this PR, then merges it into `dev`
- [ ] Merge `dev` into `main` after that

---

## 2026-11-30: Batch build complete (waiting for the student's test)
**Goal:** build every remaining issue on `dev` in one go, then test the whole game once.

### Done
- Merged into `dev` (one PR per issue, each says "Closes #N"):
  - #5 (PR #27), #22 (PR #28), #25 (PR #29)
  - #6 (PR #30), #7 (PR #31), #8 (PR #32), #9 (PR #33)
  - #10 (PR #34), #11 (PR #35)
  - #12 (PR #36), #13 (PR #37), #14 (PR #38), #26 (PR #39), #15 (PR #40)
  - #17 (PR #41, defaults only)
- Skipped as asked: #16, #18, #20. #20 has a list of suggested CC0 / OFL assets in an issue comment.
- Every PR compiled with **0 errors** against Unity 6000.6.7f1's DLLs (the same 5 CS0618 warnings as `main`). Nothing has been run in the Editor yet.
- STORY.md: the student's defaults are marked "default, review after testing", and every other new call is in "Decisions to review".
- `dev` has **not** been merged into `main`.

### Problems & fixes
- **New scripts need their `.meta` files committed after Unity imports them:**
  - `Towers/RoleEffects.cs`, `Towers/FrostMine.cs`
  - `Core/Zap.cs`, `Core/Tutorial.cs`
  - `Skills/SkillSystem.cs`, `Skills/SkillEffects.cs` (and the `Skills` folder)
  - `Enemies/BossAbilities.cs`
  - `Data/FuukaLines.cs`, `Data/BondLines.cs`
- `ContentVersion` is now 12. Opening `Main.unity` swaps the scene's saved lists for the current defaults once. Save the scene afterwards.

### AI prompts that mattered
- "New plan: build all remaining issues in one batch; I'll test once at the end."

### Next
- [ ] Test the whole game with the batch checklist, and paste any Console errors
- [ ] Review STORY.md's "Decisions to review" (including the [CHECK] skills for Koromaru and Shinjiro)
- [ ] Commit the `.meta` files, then merge `dev` into `main`
- [ ] #16 requirement check, #18 README credits and screenshots, #20 assets

---

## 2026-11-30: #17 Balance pass (defaults only)
**Goal:** sensible default numbers before the first full playtest. Claude can't press Play, so this was a paper model, not a playtest.

### Done
- A quick model of every floor: total Shadow HP, crossing time on its layout, towers allowed, rough kill time, and the SP flow floor by floor.

  | Floor | Total HP | Slowest crossing | Towers | Kill time at ~16 DPS/tower |
  |---|---|---|---|---|
  | 1 | 700 | 23 s | 8 | 5 s |
  | 2 | 775 | 21 s | 7 | 7 s |
  | 3 | 3410 | 121 s | 6 | 36 s |
  | 4 | 1000 | 43 s | 6 | 10 s |
  | 5 | 4990 | 169 s | 5 | 62 s |
  | 6 | ~6500 (with summons) | 143 s | 4 | ~101 s |

- **What it found, and the changes:**
  - Thoth at 2 SP/s to *every* pool filled everyone to max within one floor. He's now **0.5 SP/s**.
  - Without Thoth, Makoto starved: he could field only 2 of the 4 Personas he's allowed on floors 2-3. Now: **Makoto starts with 150 SP** (was 120), **Makoto's Personas cost 20-35** (about 26 on average, was about 31), the **breather top-up is +40** (was 30), and **weakness hits give +4** (was 3). The model then has Makoto fielding 3/4 on floor 2 and a full set afterwards, with members steady at about 60-75 SP.
  - The Jailer summons every **18 s** (was 15), so floor 6 stays hard but not a wall with 4 towers and its chains.
- Tower rate / projectile speed / height are unchanged, so requirement B still holds. `ContentVersion` 12 also resets the SP fields on GameBootstrap.

### Problems & fixes
- The model is crude (an average tower DPS, and a guess of 20 weakness hits per floor). The real numbers need the playtest.

### AI prompts that mattered
- (batch build, see the #22 entry)

### Next
- [ ] **Playtest the whole climb** (the checklist from the batch), beat each floor with two different parties, then copy the tuned Inspector values back into `DefaultContent`

---

## 2026-11-30: #15 The Opulent Hand
**Goal:** the optional treasure Shadow: rare, fast, runs for the exit, and gives everyone SP if you catch it.

### Done
- **Opulent Hand** (`DefaultContent.OpulentHand`, appended as Enemies[15], so no existing index moves): Treasure rank, Fast, 6.4 m/s, 140 HP, no weaknesses, a gold orb with four grasping fingers.
- **Appearing:** `GameManager.opulentHandChance` (35%) is rolled at the start of each floor's battle. On a hit, the Hand appears 6-20 s in, but only while the floor's waves are still running. Banner "A TREASURE SHADOW!" and a Fuuka line.
- **Caught:** +40 SP (`opulentHandSP`) to every party member and Makoto, with a banner and a Fuuka line.
- **Escaped:** it runs the normal path, and reaching the end is **not** an overrun (`EnemyReachedGoal` checks the rank). Every other Shadow still ends the game (requirement C).
- Both numbers are on the GameBootstrap Inspector. `ContentVersion` 11. README: an A+ bullet.

### Problems & fixes
- None.

### AI prompts that mattered
- (batch build, see the #22 entry)

### Next
- [ ] #17 balance defaults
- [ ] #20 asset suggestions

---

## 2026-11-30: #26 Story intro and the Floor 1 tutorial
**Goal:** a short story intro before the party screen, and a Floor 1 that teaches the game with Fuuka's lines.

### Done
- **Intro** (`GameState.Intro`): after the briefing, Fuuka explains in four pages: the stairs sealed, the chains, the seals breaking floor by floor, the suppression of the Personas, and "choose who climbs with Makoto". Enter or NEXT advances, Esc or SKIP skips. The lines are `FuukaLines.Intro`, matching STORY.md §1. Retreat goes straight back to the party screen, without the intro.
- **Tutorial** (the new `Core/Tutorial.cs`), on Floor 1 only, one prompt per moment, once per session (so not after Retry floor):
  - deploy: how to place, and the field limit
  - first placement: SP costs, the owner's bar, and how SP comes back
  - first Shadow: its eye colour = its weakness (slow-motion hold)
  - first knockdown: ONE MORE and the All-Out Attack (slow-motion hold)
  - first skill ready: how to click it and target it, and its cost
- `GameManager.TutorialHold` runs the game at 0.2× for 1.6 real seconds, so the important prompts can be read without stopping the game.
- **Switches:** TUTORIAL ON/OFF on the first party screen, plus `playIntro` and `tutorial` on GameBootstrap > Story.
- The placement help overlay (requirement B) is unchanged and still always available.
- README: an intro and tutorial A+ bullet, and the intro keys.

### Problems & fixes
- The tutorial and Fuuka's arrival lines share one box, so the tutorial's ordinary lines queue behind her arrival and callout, and only the two important prompts interrupt.

### AI prompts that mattered
- (batch build, see the #22 entry)

### Next
- [ ] #15 the Opulent Hand

---

## 2026-11-30: #14 Bonds between floors
**Goal:** replace the starter kit's Social Links with bonds at the stairs breather.

### Done
- **A new breather step** (`GameState.Bond`) between Fuuka's preview and the party screen. You pick one of the current party (1-3) or Fuuka (4), and a short line plays (the new `Data/BondLines.cs`, original writing).
- **Bond ranks per Arcana** (`GameManager.BondRank`). Each talk adds a rank, up to 5. Each rank gives +10% damage and +5% fire rate (`bondDamageBonus`, `bondFireRateBonus`, `maxBondRank` in the Inspector).
- **Arcana matching:** the boost goes to every Persona of that Arcana, matched by `TowerDef.arcana`. Shinjiro (Hierophant) boosts Castor, Thoth and Shiisaa. Fuuka (Priestess) boosts Sarasvati and never becomes a tower. Orpheus (Fool) gains a rank every time a floor is cleared.
- The bond screen lists each option's Arcana, rank and boosted Personas. The tower tooltip shows "(bond N)".
- **Removed:** the `SocialLink` enum, the ranks array, `Rank`, `LinkFor`, `RankFor` and the `rankDamageBonus` / `rankFireRateBonus` fields. The sidebar already went in #22. Nothing raises the field limit.
- README: a bonds A+ bullet and the breather controls.

### Problems & fixes
- None.

### AI prompts that mattered
- (batch build, see the #22 entry)

### Next
- [ ] #26 the story intro and the Floor 1 tutorial

---

## 2026-11-30: #13 Fuuka's lines, story text and the Tziah gold look
**Goal:** tell the STORY.md story through Fuuka, and finish the gold Tziah art direction.

### Done
- **Fuuka's line box** (`HUD.Fuuka`, `GameManager.Fuuka`): one line at a time, queued, each shown for as long as it takes to read. While deploying or fighting, it sits in a strip above the party row (the start button moved to the right of that strip), so it never covers the board. On the menus, it sits near the bottom.
- **Her lines** (the new `Data/FuukaLines.cs`, original writing):
  - each floor's arrival line (`FloorDef.fuukaArrival`, editable in the Inspector), also shown at the top of her scan
  - a weakness callout generated from the scan
  - "here they come" on the first battle
  - floor-boss warnings that name the boss's weaknesses
  - out of SP, seal broken, the Jailer appearing and falling, overrun, retry and victory
- **Floors in Tartarus:** `FloorDef.tartarusFloor` gives 116F, 119F, 122F (the Arcane Turrets, as in the original), 128F, 135F (the Sleeping Table) and 138F (just below the barrier). It shows as "Floor 3 · 122F" on the status panel, the scan and the banners.
- **Briefing:** the STORY.md §1 premise (September, Tziah, the chains, the seals breaking floor by floor).
- **Gold look:** a gold-black sky and fog, a warm gold light ("Tartarus Light"), and warm ambient light. Ground, path, corridors and the holdout were done in #25.
- No Nights, Clock Tower, Full Moon or Dark Hour text is left. `ContentVersion` 10 (stepwise: the sky colour plus the floor data).
- README: the premise and a Fuuka A+ bullet.

### Problems & fixes
- Fuuka needed room that never covers the board, so the strip above the party row is now part of the HUD's reserved area, and the camera frames above it.

### AI prompts that mattered
- (batch build, see the #22 entry)

### Next
- [ ] #14 bonds between floors

---

## 2026-11-30: #12 The Jailer
**Goal:** the original floor-6 boss replaces the Reaper: it chains towers and summons Shadows.

### Done
- **Boss abilities are data** on `EnemyDef` (`chainEvery`, `chainDuration`, `summonEvery`, `summonEnemyIndex`, `summonCount`). The new `Enemies/BossAbilities.cs` runs them in game time, during battle only. Any Shadow with those numbers gets the component.
- **Chains:**
  - every 8 s the Jailer binds the unchained tower with the highest damage × fire rate, for 4 s
  - `Tower.Chain` shows chain rings and a padlock on the tower; while chained it can't turn, fire, pulse or give an aura (Sarasvati, Lakshmi, Thoth all respect `IsChained`)
  - a chain bolt (`Zap`) flies from the Jailer to the tower, with "CHAINED!"
- **Summons:** every 15 s, 2 Magical Magus appear at the Jailer's own place on the path (`Factory.SpawnEnemy` and `Enemy.Init` take a start distance). They count towards the wave, so the floor only clears when they're gone too.
- **Look:** a big dark capsule wrapped in chain rings, crossed chains and gold padlocks.
- **Story beats:** "THE JAILER - ITS CHAINS HOLD EVERY SEAL" when it appears, and "THE CHAINS SHATTER" when it falls (Fuuka's lines come in #13).
- **Big bars:** the final boss and floor bosses (Turrets, Table) get big bars at the top, stacked up to 3, with weakness pips and DOWN. Floor bosses can still be knocked down (the student's default).
- `ContentVersion` 9. README: the enemy row and a Jailer A+ bullet.

### Problems & fixes
- Summoned Shadows used to always appear at the spawn. They now enter the path at the Jailer's distance, so they don't start a full lap behind it.

### AI prompts that mattered
- (batch build, see the #22 entry)

### Next
- [ ] #13 Fuuka's lines and the Tziah gold look

---

## 2026-11-30: #11 Signature skills
**Goal:** each member's signature skill through the #10 skill system (Persona Swap already landed in #10).

### Done
- `SkillEffects.Apply` now covers every skill:
  - **Magaru:** area damage plus a physics shove back along the path for every Shadow hit
  - **Agilao:** one 160-damage fire hit on the clicked Shadow
  - **Mazio / Mabufu:** area damage with a 50% chance per Shadow to stun (2 s) or freeze (2.5 s). The new `Enemy.ApplyHold` holds the Shadow in place (`CurrentSpeed` = 0, so towers lead it correctly). Freeze adds an ice shell around the model. Yellow / white pips.
  - **Orgia Mode** (Self: no click needed): `Tower.StartOrgia` gives Palladion 3× fire rate for 6 s, then a 3 s overheat in which he neither turns nor fires
  - **Hama:** area damage with a 35% instant kill on normal Shadows (the same rules as Nemesis)
  - **Mudo:** area damage and a +50% curse for 6 s
  - **Heavy Blow:** a Strike slam that deals double damage to heavy Shadows and throws them
- **Bosses:** the final boss ignores stun, freeze and shoves. The Sleeping Table blocks stun, freeze, curse and instant kill, but can still be knocked down (the student's default).
- `ContentVersion` 8. README: a skills table.

### Problems & fixes
- Koromaru's and Shinjiro's skills are [CHECK] in STORY.md. Per the batch instructions, they got the simplest fitting defaults (Mudo = area curse; Heavy Blow, a placeholder name) and are listed under "Decisions to review".

### AI prompts that mattered
- (batch build, see the #22 entry)

### Next
- [ ] M4: #12 the Jailer

---

## 2026-11-30: #10 Individual SP and the skill system
**Goal:** every party member has their own SP; placing and skills spend it; skills have buttons, targeting and cooldowns.

### Done
- **Pools:** `GameManager` keeps one SP pool per member and one for Makoto (`SP`, `MaxSP`, `CanAfford`, `SpendSP`, `GainSP`, `GainSPAll`). `MemberDef` has `startSP` / `maxSP` and a `skill`. `TowerDef.placementCost` is per Persona. Makoto's pool and the SP rules (`spPerWeakness`, `breatherTopUp`, `dismissRefund`) are on the GameBootstrap Inspector.
- **Spending:** placing spends the owner's SP. If they can't afford it, the card is dimmed and the ghost says "Yukari needs 30 SP (has 12)". Skills spend their owner's SP.
- **Gaining:**
  - a weakness hit gives the tower's owner +3 SP, or the skill user's
  - Thoth refills every party member and Makoto
  - the stairs breather gives +30 each
  - X refunds 50% of the placement cost
  - **kills give nothing:** `spReward` and the wave `clearBonus` are removed
- **No drain:** a placed Persona never leaves because of SP. If nobody can afford a placement when a floor starts, the banner "S.E.E.S. IS OUT OF SP!" shows (Fuuka voices it in #13).
- **Retry floor** restores every pool to its value at the start of that floor's deploy phase and resets the cooldowns.
- **Skill system** (the new `Skills/SkillSystem.cs` and `SkillEffects.cs`):
  - click a skill button, or press Q / E / T (G for Makoto), then click the target
  - area skills show a ring preview, Shadow skills highlight the Shadow under the cursor, and Self skills fire at once
  - right-click or Esc cancels
  - cooldowns tick in game time
  - a skill needs its member's Persona on the field
  - the test skill is an area blast in each member's element; #11 brings the real skills
- **Persona Swap** works already: G, click one of Makoto's placed Personas, then the incoming card. It costs the incoming Persona's placement cost and has a 20 s cooldown.
- **HUD:**
  - each party card shows its SP bar (red when it can't afford what it needs) and its placement cost
  - under each card there's a skill button (key, name, cost, READY / cooldown / NO SP / NOT PLACED), and hovering it shows the description
  - Makoto's row shows his SP and the Persona Swap button, and his cards show their cost
  - the status panel no longer has a single SP number
- `ContentVersion` 7. README: the limited-towers row, an SP and skills A+ bullet, and the controls.

### Problems & fixes
- The skill button's status text could run into its label, so it shows short codes and the full reason appears on hover.

### AI prompts that mattered
- (batch build, see the #22 entry)

### Next
- [ ] #11 the real signature skills

---

## 2026-11-30: #9 Makoto's support Personas
**Goal:** Sarasvati, Thoth and Lakshmi make the rest of the team better.

### Done
- **Sarasvati (support aura):** `RoleEffects.SupportBonusAt` gives every other tower within 6 m +35% fire rate. It takes the best aura covering a tower, so it doesn't stack, and since it's computed live it ends the moment she leaves. The aura shows as a ring on the ground, and buffed towers light a disc at their base.
- **Thoth (SP battery):** `GameManager.RegenerateSP` adds 2 SP/s while he's on the field **during a battle**, with a "+SP" float every 2 s. Until #10 it fills the shared pool; #10 moves it to every member's own SP.
- **Lakshmi (resistance breaker):** `RoleEffects.ResistBrokenAt` switches resistances off for Shadows inside her 6 m aura ("RESIST BROKEN", a pink pip on the health bar). Weaknesses still apply.
- `Tower.IsChained` exists as a placeholder for the Jailer (#12), and the auras and Thoth already respect it.
- `ContentVersion` 6. README: the support roles.

### Problems & fixes
- Thoth gives fractional SP per frame while SP is an int, so a carry accumulator adds whole points.

### AI prompts that mattered
- (batch build, see the #22 entry)

### Next
- [ ] M3: #10 individual SP and the skill system

---

## 2026-11-30: #8 Makoto's traps and area
**Goal:** Jack Frost, Melchizedek and Shiisaa control space instead of picking single targets.

### Done
- **Jack Frost (trapper):**
  - He lobs mines with the ballistic solver, so each one lands where the target will be. When nothing's in range during a battle, he lobs one onto a random stretch of path within his range instead.
  - The new `Towers/FrostMine.cs` checks a physics overlap sphere every physics step. The first ground Shadow to touch it sets off a burst: damage and a chill (slow) through `RoleEffects.Hit` to every ground Shadow within 2 m. Flyers pass over.
  - He can have up to 4 mines; at the cap he holds his fire. Mines melt after 20 s and are cleared with the field.
- **Melchizedek (pulse):** no projectile and no aim. His head turns slowly, and every 2.5 s (while a Shadow is in range) he hits every Shadow within 6 m. `Flash` gained a flat mode for the ground wave. His tooltip says "No projectile (pulse)", and the README leaves him out of the projectile-speed comparison.
- **Shiisaa (last line):** `RoleEffects.CanTarget` makes her ignore Shadows with more than 14 m of path left. Her damage went up to 30.
- `ContentVersion` 5. README: the requirement-B row and the roles bullet.

### Problems & fixes
- A tower that loses its target used to stop completely. Jack Frost needed an idle behaviour, or a trapper would only ever plant mines under Shadows that were already there.

### AI prompts that mattered
- (batch build, see the #22 entry)

### Next
- [ ] #9 support (Sarasvati, Thoth, Lakshmi)

---

## 2026-11-30: #7 Makoto's attackers
**Goal:** Orpheus, Oberon, Pixie, Valkyrie and Thor each pick or hit targets in their own way.

### Done
- **Target priority** moved into `RoleEffects.TargetScore`. The default is still the Shadow furthest along the path. Valkyrie adds speed (fastest first), and Thor puts any flyer first.
- **Oberon (chain lightning):** after the main hit, the bolt jumps to the nearest new Shadow within 4.5 m, 3 times, each at 70% of the one before. It's drawn with the new `Core/Zap.cs` (a jagged, fading line). A jump that hits a weakness still knocks the Shadow down and gives Oberon ONE MORE.
- **Pixie (multishot):** each volley also fires at the next 2 Shadows in priority order, and every shot gets its own predictive aim (`ComputeShot` per target).
- **Valkyrie (interceptor):** fastest first, and double damage against Shadows with the Fast movement type (Killer Drive, Brave Wheel).
- **Thor (anti-air):** flyers first, and 2.5× damage against them.
- **Orpheus (generalist):** no special trick. His per-floor growth comes with the bonds (#14).
- Tooltips describe each role. `ContentVersion` 4.
- README: the five attackers added to the roles bullet.

### Problems & fixes
- None; it compiled first time.

### AI prompts that mattered
- (batch build, see the #22 entry)

### Next
- [ ] #8 traps and area (Jack Frost, Melchizedek, Shiisaa)

---

## 2026-11-30: #6 Member tower roles
**Goal:** each of the 8 S.E.E.S. member towers gets its own role behaviour.

### Done
- **One hit pipeline:** the new `Towers/RoleEffects.cs` handles every role's on-hit effect. Bullets, explosions (and later mines, pulses and skills) all call `RoleEffects.Hit`. Role numbers live in the new `TowerDef.roleStats` (`RoleStats`), which is collapsible in the Inspector.
- **The roles:**
  - **Io (pushback):** `Enemy.Shove` makes the Shadow a dynamic Rigidbody with a backward impulse, moves its place on the path back 1.6 m, and it recovers onto the path from there. It isn't a knockdown, so it doesn't count for All-Out Attacks.
  - **Hermes (artillery):** ground-only (`roleStats.groundOnly`). He never targets flyers and his splash misses them. The ballistic solver and its Euler correction are unchanged.
  - **Polydeuces (brawler):** +15% per consecutive shot at the same Shadow, up to ×7, and the punches grow with the combo.
  - **Penthesilea (controller):** the slow, unchanged.
  - **Palladion (sniper):** pierce. The projectile sweep now sorts its hits, so the bullet passes through 2 Shadows (with a long tracer) and stops at the third or at the ground.
  - **Nemesis (executioner):** `Enemy.Execute` has a 35% chance at or below 30% HP. Normal Shadows only.
  - **Cerberus (debuffer):** `Enemy.ApplyCurse`, +30% damage taken for 4 s, with a purple pip. It's an ailment, so the Sleeping Table ignores it.
  - **Castor (tank buster):** double damage against Shadows with 200+ max HP ("HEAVY!", small screen shake).
- **Tooltips** show each role's numbers (`DefInfo.RoleDetail`) and size themselves to their text.
- `ContentVersion` 3 brings the new member stats into old scenes.
- README: a "19 tower roles" A+ bullet with the 8 member roles.

### Problems & fixes
- A piercing bullet must hit Shadows in order along its path. The sphere-cast results aren't sorted, so the projectile now sorts them by distance before walking through them.

### AI prompts that mattered
- (batch build, see the #22 entry)

### Next
- [ ] #7 Makoto's attackers (Orpheus, Oberon, Pixie, Valkyrie, Thor)

---

## 2026-11-30: #25 Tartarus layouts, one per floor
**Goal:** each floor gets its own gold Tziah I layout, and towers no longer carry over between floors.

### Done
- **Six layouts** (`DefaultContent.Layout1-6`, stored in each `FloorDef.pathPoints`): an S for the tutorial floor, long switchbacks for the fast Shadows, a spiral ending mid-floor, zigzag halls for the flyers, a long snake, and an inward spiral for the Jailer's lair. They run from 64 m to 152 m.
- **Tziah I look**, built with `VisualFactory`:
  - a gold floor with gilded tile lines
  - a gold path with railings and glowing pillars along both edges (pieces that would land inside a bend are skipped)
  - a palace colonnade around the hall
  - a dark arch with a purple portal at the spawn
  - the team's holdout: a gold dais in front of the sealed stairs, with chains, a padlock and a red S.E.E.S. banner (replacing the Clock Tower)
- **No carry-over:** `FloorCleared` clears the field (`ClearField`), so every deploy phase starts at FIELD 0/limit.
- **Removed:** the "THE SEAL TIGHTENS" dismiss screen (`GameState.Dismiss`, the marks, `DrawDismiss`), the party screen's dismiss warning and its "Leaving the field" list.
- **Old scenes:** `ContentVersion` 2 upgrades step by step. v2 swaps in the new floors and the gold colours, and resets the content lists to the defaults, since nothing has been tuned yet.
- README: the non-straight-path row, the limited-towers row, the floors and party bullets, and the controls.

### Problems & fixes
- Catmull-Rom smoothing overshoots at sharp corners. A quick script smoothed every layout the way `EnemyPath` does: floor 6 reached the board edge (|x| = 20) and floor 4 reached |z| = 12.5. Both were pulled in. Now every path stays on the board, and separate corridors are at least 5.4 m apart, so towers fit between them.

### AI prompts that mattered
- (batch build, see the #22 entry)

### Next
- [ ] M2: #6 member tower roles

---

## 2026-11-30: #22 Camera framing at any aspect ratio
**Goal:** the camera frames the whole floor at every aspect ratio, and no HUD panel covers the path, the spawn or the goal.

### Done
- **Batch plan:** the student asked for every remaining issue to be built in one go on a new `dev` branch and tested once at the end. PR #27 (#5) was retargeted to `dev` and merged there. The student's default answers to the open questions are in STORY.md, marked "default, review after testing", with a new "Decisions to review" list.
- **Framing solver** (`CameraRig.FrameHome` / `Solve`): with a fixed 52° pitch and the camera's real field of view and aspect, it iterates the camera position until all 8 corners of the floor's frame (path + spawn + goal + margin) project inside the HUD's free area, as large as possible. There are no fixed camera numbers any more.
- **HUD free area** (`HUD.GetSafeViewports`): two candidates, below every top panel or beside the help panel, both above the tower bar (including Makoto's second row and the start-button strip). The camera picks the one that shows the board largest. `SafeAreaVersion` changes on resize, help toggle or bar growth, and the camera re-frames.
- **The SOCIAL LINKS sidebar is gone** (its ranks were always 0). Its control hints moved into the help overlay, which now sizes itself to its text.
- Pan limits follow the framed area, and the zoom-out limit is relative to the framed distance.
- README: an A+ bullet for the adaptive framing.

### Problems & fixes
- Unity's generated csproj lists scripts by name, so a compile check from Claude Code wouldn't see new files. The check now builds a copy with a wildcard against Unity 6000.6.7f1's DLLs, outside `Temp/`.

### AI prompts that mattered
- "New plan: build all remaining issues in one batch; I'll test once at the end."

### Next
- [ ] #25 Tartarus layouts per floor

---

## 2026-11-19: #5 Tziah I Shadow roster
**Goal:** replace the starter Shadows with the Tziah I lineup from STORY.md §3: their original weaknesses, fast and flying Shadows, and the floor waves with their finales.

### Done
- Recorded the review decisions in STORY.md and the issues; none of them are built yet:
  - Retry floor / Retreat (built in PR #24)
  - a unique Tziah layout per floor with no carry-over (#25)
  - placement anywhere beside the path
  - individual SP: spent only on placing and skills, no drain, refilled by weakness hits, Thoth and the Opulent Hand (#9, #10, #11, #15)
  - a story intro and a Floor 1 tutorial (#26)
- **Roster:** the 14 Tziah I Shadows, with weaknesses and resistances exactly as in STORY.md (Champion Knight resists Slash, Strike and Pierce). HP and speed are placeholders that follow STORY.md's relations: Drives and Wheels are the fastest, the Arcane Turret has the highest HP of the regular Shadows, and Hakurou Musha is the strongest regular Shadow. The Reaper stays as the floor-6 boss until #12.
- **Flying:** Writhing Tiara and Tranquil Idol hover `flyingHeight` (2.5 m) above the path. The new `Enemy.RideHeight` is used for path following, prediction and recovery, so towers lead them in 3D. A weakness hit knocks them out of the air with real gravity, and they fly back up afterwards.
- **Ailments:** the new `EnemyDef.blocksAilments` is set on the Sleeping Table. It blocks slows today, and later ailments (#6, #11) should check it too.
- **Floors** follow STORY.md §3:
  - Floor 1: Maya and Sigil
  - Floor 2: Drive and Wheel
  - Floor 3: Knights, ending with **3 Arcane Turrets**
  - Floor 4: Tiara and Idol
  - Floor 5: Twins, Mother, Relic, Magus and Musha, ending with the **Sleeping Table**
  - Floor 6: the Reaper with mixed summons (a placeholder for the Jailer)
- **Fuuka's scan** shows FLOOR BOSS and NO AILMENTS tags.
- **Old scenes:** `Main.unity` still held the old 4-Shadow list, which the new floors can't index. GameBootstrap now has a `contentVersion` and swaps old saved content for the current defaults (`UpgradeContent`, run in `OnValidate` and `Awake`).
- README: the enemy types row (requirement A).

### Problems & fixes
- The scene's serialized `enemies` list always wins over `DefaultContent`, so changing the defaults alone would have left the old Shadows in play, with floors pointing at missing indices. That's why the version upgrade exists.

### AI prompts that mattered
- "Don't build this yet; just update the docs and issues. Then continue with the current M1 issue."

### Next
- [ ] Test the PR for #5 after PR #24 (checklist in the PR)
- [ ] Answer the open questions (ailments, flyers vs. splash and mines, floor-boss behaviour)
- [ ] #22 camera framing, #25 Tartarus layouts

---

## 2026-11-18: #4 Floor progression
**Goal:** replace nights and Free Time with six sealed floors of Tartarus: arrive, Fuuka's scan, deploy, the floor's waves, seal broken, the stairs breather, the next floor.

### Done
- Merged PR #23 (#3) after testing. Bond decisions added to STORY.md and #14: Fuuka can be chosen at the breather and boosts Sarasvati, and Orpheus grows each time a floor is cleared.
- **Floors:** new `FloorDef` (title, several `WaveDef`s, optional `pathPoints`), with `floors` on the GameBootstrap Inspector replacing `waves`. The six default floors have two waves each and still use the starter Shadows, until #5 brings the Tziah I roster and #12 the Jailer.
- **Flow** (`GameState.Night` became `Battle`, and `Scan` is new):
  - Floor 1: Briefing → party → **arrival** ("the stairs seal behind S.E.E.S.", with Fuuka's scan) → deploy → waves (a short pause between waves, so towers can still be placed) → **SEAL BROKEN**.
  - Floors 2-6: **the stairs breather** (Fuuka's scan of the next floor) → party swap → dismiss if over the new limit → deploy.
  - Floor 6 cleared means victory ("THE LAST SEAL BREAKS"), and the first Shadow through means defeat ("S.E.E.S. IS OVERRUN").
- **Fuuka's scan** is generated from the floor's waves: every Shadow type with its count, HP, speed, BOSS / FAST / FLYING tags, and coloured WEAK / RESISTS lists. The header shows the wave count and the field limit.
- **Per-floor paths:** `GameBootstrap.ApplyFloorLayout` rebuilds the spline, the path strip, the spawn portal and the goal when a floor defines its own points. Otherwise the board's default path is used.
- **Free Time removed entirely:** the screen, the "after school" line, and all Free Time / day / night / dawn / Clock Tower wording, including the briefing text. The Social Link pick went with it, and the rest of the Social Links are removed in #14.
- The field limit now follows the floor number.
- README: the premise line, the "game ends" requirement row, the floors A+ bullet and the controls.
- **Review fixes (after the first Unity test):**
  - **Hover bug:** all text lit up under the mouse. The cause was the built-in label style, which has its own hover text colour, while `Text()` only set the normal one. `Text()` now sets the colour on every interaction state, and the base style's hover/active backgrounds are cleared, so only buttons and cards react to the mouse.
  - **Losing now offers two choices.** **Retry floor** (Enter) uses the same party on the same floor, rewound to the start of its deploy phase (SP, kills and All-Out count as they were then), with an empty field. **Retreat** (R) restarts the climb from Floor 1, with the party chosen again.
- Decisions recorded in STORY.md and the issues, not built yet:
  - every floor gets its own Tziah layout, and towers no longer carry over (a new M1 issue)
  - placement is anywhere beside the path
  - SP is now individual per member, with Makoto's Personas sharing one pool (#10 and #11)
  - a story intro and a Floor 1 tutorial (a new M4 issue)

### Problems & fixes
- `ShadowsRemaining` had to count the waves still queued on the floor, not only the current one, so the HUD doesn't show 0 between waves.
- A floor with no waves would have stalled the battle. It now breaks its seal immediately.

### AI prompts that mattered
- "Then start the next M1 issue and stop at the PR."

### Next
- [ ] Test the PR for #4 in Unity (checklist in the PR)
- [ ] Open question: what happens to placed towers when a floor has its own path?
- [ ] Open question: STORY.md says towers go on "fixed spots" around the team. Should that get its own issue?
- [ ] #5 Tziah I Shadow roster and floor waves

---

## 2026-11-18: #3 Field limit per floor
**Goal:** placing is free; the only limit is the Jailer's field limit (8, 7, 6, 6, 5, 4), with each Persona on the field once and a dismiss screen when a floor's limit drops.

### Done
- Merged PR #21 (#2) after the retest passed. Decided with the student that bonds also boost Makoto's Personas of the member's Arcana (STORY.md and #14 updated).
- **Field limit:** `fieldLimits` on the GameBootstrap Inspector (default 8, 7, 6, 6, 5, 4). Until floors exist (#4), night N uses floor N's limit. `TowerLimit` became `FieldLimit`, and the HUD reads "FIELD 5/6".
- **Placing is free:** removed `TowerDef.cost`, the refund (`refundFraction`, `RefundFor`) and the SP check. SP stays for the skills (#10).
- **Each Persona once:** this covers both "one tower per member" and "each Makoto Persona once". Placed Personas show **ON FIELD**, their cards are disabled, key 4 skips them, and the ghost explains why ("Yukari's Io is already on the field (one tower per member)"). A successful placement ends the selection.
- **Dismiss screen** (`GameState.Dismiss`, "THE SEAL TIGHTENS"): opens after the party screen when the field is over the new limit. You mark towers with 1-8 or a click, and Continue unlocks once you're at or under the limit. The party screen already warns you ("the field limit drops from 8 to 7 ... you'll dismiss 1 next").
- **No way to win slots back:** removed the Fool Social Link (+1 tower slot) from Free Time, the sidebar and `TowerLimit`. The rest of the Social Links go in #14.
- README: the limited-towers row, a field-limit A+ bullet, and the controls (dismiss screen, Free Time 1-3).

### Problems & fixes
- `Destroy` only happens at the end of the frame, so a tower removed by a party swap still counted toward the limit on that frame and could wrongly open the dismiss screen. Removed towers are now deactivated first (`SetActive(false)` takes them out of `Tower.All` right away), then destroyed.

### AI prompts that mattered
- "Start the next issue in M1 order and stop at the PR."

### Next
- [ ] Test the PR for #3 in Unity (checklist in the PR)
- [ ] #4 floor progression (the stairs breather replaces Free Time)

---

## 2026-11-18: #2 Party selection
**Goal:** pick Makoto + 3 members before the climb, place only the party's Personas, and swap members at the break.

### Done
- Merged PR #19 (#1) after testing it in Unity (0 errors).
- New **party screen** (`GameState.PartySelect`). Makoto is fixed as leader, and the player picks exactly 3 of the 8 members (keys 1-8 or click, Enter to confirm). It opens before the first night, after every restart (the party is cleared, so you choose again), and at every break after Free Time.
- **Swapping at the break:** the screen lists which placed towers will leave the field, and confirming removes them. Makoto's Personas always stay.
- **New tower bar:** the party row (3 member Personas, keys 1-3) sits above Makoto's row (11 Personas, key 4 cycles, or click). Hovering any card shows its full stats: rate, projectile speed, height, range, damage and role.
- Removed the 3 starter towers (Zio Spark, Bufu Frost, Agi Inferno). Every placeable tower is now a Persona from the roster. Placing is free (cost 0), and the tower limit still applies.
- Added `GameKey.Choice5`-`Choice8` (appended to the enum and to both InputCompat tables).
- README: updated the requirement rows (placing, tower types, limited towers), controls, A+ list and aiming section.
- **Review fixes (after the first Unity test, 0 errors):**
  - Hover highlights only clickable things. Disabled cards (party full, tower limit reached) and the disabled confirm button are dimmed, have no hover and ignore clicks.
  - "Selected" looks clearly different from hover. Selected is a bright red fill with a thick white border, and party members also get a white **IN PARTY** badge. Hover is a slightly lighter fill with a faint outline.
  - Restart clears the party.
  - Makoto's cards are sized from the measured width of their longest text (`GUIStyle.CalcSize`), so nothing is cut off. When they don't fit in one row (4:3), they split into balanced rows (6 + 5), and the party row and start button move up.
  - At the tower limit, keys 1-4 do nothing either, and the bar says "Tower limit reached: press X on a tower to dismiss it".
- Updated issues #4 (the stairs breather replaces Free Time) and #14 (remove the Social Links and their side panel), and opened #22 (camera framing and HUD overlap at any aspect ratio).

### Problems & fixes
- Free Time also uses keys 1-4, so the key that picks a Social Link could have toggled a member on the same frame. The party keys skip the frame the screen opened (`StateChangedFrame`).
- 14 cards don't fit in one row at 1080p, so the bar now has two rows (full cards for the party, compact cards for Makoto), with the details moved into a hover tooltip.
- There's no floor break yet (#4), so the swap hooks into the existing Free Time → Planning transition. #4 can move it with the break.
- At 4:3, eleven fixed-width cards were too narrow ("Melchizedek", "Last line of defen..."). Fixed by measuring the text instead of guessing a width.

### AI prompts that mattered
- "Start issue #2 on a new branch ... include a test checklist I can follow in Unity, and stop for my review."

### Next
- [ ] Test PR for #2 in Unity (checklist in the PR)
- [ ] #3 field limit per floor (one tower per member, each Makoto Persona once)

---

## 2026-11-18: Repo setup, issue plan, and #1 damage types + data model
**Goal:** put the project on GitHub, turn STORY.md into issues, and lay the data foundation for the new design.

### Done
- Initialised git, committed the working starter kit as the baseline on `main`, then committed `Docs/STORY.md` separately. Pushed both to `hmin6/TowerDefense`.
- Rewrote CLAUDE.md around the STORY.md design (Tziah I, field limit, 19 Persona towers, shared SP) and added a Workflow section (one branch per issue, `Closes #N`, a DEVLOG entry per PR, no STORY.md changes without approval, flag [CHECK] items).
- Created 9 labels, 5 milestones (M1-M5) and 18 issues from STORY.md.
- **#1:** expanded the damage types from Agi / Bufu / Zio to Slash, Strike, Pierce, Fire, Ice, Elec, Wind, Light, Dark and Almighty. Shadows can now have several weaknesses and resistances, plus a movement type (Ground / Fast / Flying) and a rank (Normal / FloorBoss / Boss / Treasure).
- **#1:** added the S.E.E.S. roster data: `MemberDef` for the 8 members, and 11 Makoto Personas as `TowerDef`s with user, Arcana, role and source. They're on the GameBootstrap Inspector but aren't placeable yet (that's #2).
- Decisions from review: STORY.md marked APPROVED on `main`, and Makoto's Persona elements were added to it (Orpheus Fire, Jack Frost Ice, Sarasvati neutral, Oberon Elec, Thoth Fire, Shiisaa Strike, Thor Elec, Melchizedek Light, Lakshmi Ice, Pixie Elec, Valkyrie Slash). Cerberus is Dark, with Fire as flavour only. Both are in the roster data now.
- Added #20 (import non-basic assets) under M5.

### Problems & fixes
- `Main.unity` saves enums as ints (`element: 3` meant Zio). Renumbering the enum would silently turn old data into the wrong element, so the new enum keeps the old numbers (Fire = 1, Ice = 2, Elec = 3, Almighty = 4) and adds the new types after them.
- The single `weakness` / `resist` / `isBoss` fields became lists and a rank. `EnemyDef` now migrates old scene data in `OnAfterDeserialize`, so nothing is lost and no Inspector reset is needed.
- Couldn't press Play from Claude Code, so I compiled the scripts against Unity's DLLs with `dotnet build` (0 errors) and ran a small console check of the data model and migration (all pass).

### AI prompts that mattered
- "Turn STORY.md into GitHub issues, each with a description, a checklist of what 'done' means, and a reference to the STORY.md section."
- "Never change anything in STORY.md without my approval; anything marked [CHECK] gets flagged, not guessed."
- Flagging the missing Persona elements on the PR, instead of guessing them, got a quick, complete answer.

### Next
- [ ] Press Play and confirm the starter game plays exactly as before (see the PR test list)
- [ ] #2 party selection

---

## 2026-11-17: Day 1: Concept and starter kit
**Goal:** pick a theme that can reach A+ on the CSCI 780 track, then get a full playable loop working on the first day.

### Concept
- Theme: **Persona-inspired**. A school that turns into a dungeon at midnight, Shadows walking toward a Clock Tower, and the player "summoning" towers.
- Persona's battle system maps neatly onto tower defense:
  - Elemental **weaknesses** become tower choice and counter-play.
  - **Knockdown / One More** becomes a stun plus an instant extra shot.
  - **All-Out Attack** becomes a field-wide bonus when every enemy is down.
  - **Social Links** become between-wave upgrades.
  - The **calendar** becomes waves as "nights", with the Full Moon as the boss wave.

### Done
- Generated the starter codebase with Claude: a runtime `GameBootstrap` that builds the whole scene from one component.
- Path: a Catmull-Rom spline, so enemies follow a **non-straight** path (a C-level requirement for 780).
- Three towers with different fire rate, projectile speed and **height**.
- Predictive aim: a closed-form quadratic intercept, plus a ballistic solver with gravity for the mortar.
- Four enemy types with different speed and HP, including the Reaper boss.
- Tower limit and SP economy, placement ghost and range ring, and an always-visible placement help overlay.
- README with a requirement-to-code mapping table.

### Problems & fixes
- _(fill in after the first Play-mode test: Console errors, balance problems, etc.)_

### AI prompts that mattered
- "Design a Persona-themed tower defense that hits every CSCI 780 requirement, plus A+ extras."
- "Make the ballistic tower lead moving targets and land exactly despite PhysX integration."

### Next
- [ ] Open in Unity, press Play, fix any Console errors
- [ ] Playtest all 6 nights and tune HP / SP / costs in the Inspector
- [ ] Import non-basic assets (character models, music, SFX, a font) and fill in the README credits
- [ ] Add Bloom (URP Global Volume) for the glow
- [ ] Take screenshots / a GIF for the README
- [ ] Push to GitHub before the deadline
