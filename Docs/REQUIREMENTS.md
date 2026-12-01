# Requirements check (#16)

**Source:** *Video Game Design and Development Fall 2026, Assignment 2: Tower Defense* (the assignment PDF, kept locally in `Docs/` and not committed).
**Track:** this project targets **CSCI 780** (graduate), aiming for A+. The CSCI 381 list is included below for completeness.
**Checked:** 2026-12-01, against `dev` / `main` at `d8825c4`, by reading the code and from the student's full playtest of `dev` (0 Console errors). **Updated** with the #16 fixes (P1, P2), #20 (M1, P4) and #18 (P3). Every item is now Done.

Status key: **Done** = met and demonstrable in play · **Partial** = met with a caveat a grader could question · **Missing** = not met yet.

## General requirements (both tracks)

| # | Requirement (assignment wording) | Where in the code / game | Status |
|---|---|---|---|
| G1 | "Create a Tower Defense game with 3D physics." | 3D board built at runtime (`Core/GameBootstrap.cs`). Rigidbodies everywhere: Shadows are kinematic while walking and **dynamic** when knocked down, shoved (Io, Magaru) or thrown (Akasha Arts) (`Enemies/Enemy.cs`: `KnockDown`, `Shove`). Projectiles are Rigidbodies, with real gravity for Hermes's and Jack Frost's arcs (`Towers/Projectile.cs`). Splash uses `AddExplosionForce`, death shards are physics debris (`Spawning/Factory.Shatter`), and frost mines use physics overlap spheres (`Towers/FrostMine.cs`). | **Done** |
| G2 | "The actual work you submit must either be your own work or the result of your own AI prompts." | README "AI assistance" section; `DEVLOG.md` records each session's key prompts. | **Done** |
| G3 | "You may import graphics from an outside source if permitted by that source." | Every imported asset is CC0, CC-BY 3.0 (credited as each author asks) or SIL OFL, and all three permit this use. The README credits table lists each one's source and license, and the license files sit next to the assets in `Assets/Resources/MidnightHour/`. | **Done** (#20) |
| G4 | "You will submit your project by uploading it to GitHub." / "The project is due on Tuesday, November 17." | Public repo: <https://github.com/hmin6/TowerDefense>. The README names the author (Harrison Min, hmin6), shows a gameplay screenshot (`Docs/screenshot.png`), and credits every asset. The due date in the PDF has passed: confirm the deadline with the instructor. | **Done** (#18) |

## CSCI 780 requirements (this project's track)

| # | Grade | Requirement (assignment wording) | Where in the code / game | Status |
|---|---|---|---|---|
| C1 | C | "The player can place towers." | Pick a Persona (1-3, 4, or click a card), then left-click the ground beside the path. Green / red ghost and range ring. `Towers/TowerPlacer.cs`, `GameManager.TryBuildTower`, `Spawning/Factory.BuildTower`. | **Done** |
| C2 | C | "Towers fire continuously at a set rate." | Each tower fires every `1 / fireRate` s while a target is in range (`Tower.Update`, cooldown). The rate comes from `TowerDef.fireRate` (Inspector), adjusted by bonds and Sarasvati's aura. By design, Jack Frost pauses at his mine cap, Palladion overheats after Orgia Mode, and a tower chained by the Jailer stops for 4 s. | **Done** |
| C3 | C | "Towers aim directly at an enemy." | The tower's head rotates to the shot direction every frame and targets a Shadow in range (`Tower.Update`, `Tower.FindTarget`, `RoleEffects.TargetScore`). Exception by design: Melchizedek is a pulse with no projectile and no aim. | **Done** |
| C4 | C | "Enemies travel in predetermined non-straight-line paths." | Six fixed layouts (`DefaultContent.Layout1-6`, `FloorDef.pathPoints`), smoothed by a Catmull-Rom spline (`Map/EnemyPath.cs`). Every layout winds (S, switchbacks, spirals, zigzags). | **Done** |
| C5 | C | "The game ends when an enemy completes its path of travel without being destroyed." | `Enemy.ReachedGoal` → `GameManager.EnemyReachedGoal` → `GameState.GameOver` (time stops; "S.E.E.S. IS OVERRUN"; then Retry floor / Retreat). **No exceptions:** the optional Opulent Hand escapes at 75% of the path (`EnemyDef.escapeAt`, `Enemy.Escape`), so it never completes the path. | **Done** (P1 fixed in #16) |
| C6 | B | "There are at least two types of towers with different stats (rate of fire, projectile speed, and tower height)." | 19 Persona towers. All 19 have different fire rates and heights, and the 18 that fire projectiles all have different projectile speeds (Melchizedek has none). `Data/DefaultContent.cs` (`Members`, `MakotoPersonas`). Shown on the cards and tooltips. | **Done** |
| C7 | B | "A textual overlay clearly conveys how to place towers." | The "HOW TO PLACE TOWERS" panel is on screen by default (`HUD.DrawHelp`, `showHelp = true`, H toggles it). Cursor hints say why a spot is blocked (`HUD.CursorHint`), and the Floor 1 tutorial explains placing (`Core/Tutorial.cs`). | **Done** |
| C8 | B | "Players have a limited number of towers that can be placed." | Field limit per floor 8 / 7 / 6 / 6 / 5 / 4 (`GameManager.FieldLimit`, `PlacementBlockReason`). Each Persona can be placed once, and placing costs its owner's SP. Nothing raises the limit. | **Done** |
| C9 | B | "Towers aim toward the predicted location of the target based on its current velocity and location." | Default aim is the closed-form intercept from the target's **current position and velocity** (`Towers/Aiming.TryIntercept` with `Enemy.AimPoint` / `Enemy.Velocity`, in `Tower.ComputeShot`). The arcing shots use the same linear predictor in `Aiming.BallisticLaunch` (with the Euler correction). `pathAwareAim = false` by default; P switches to the A+ path-aware mode, and L shows the aim lines. | **Done** |
| C10 | A | "There are multiple enemy types with different statistics (speed and hp)." | 16 Shadow types (`DefaultContent.Enemies`), and **every type has its own HP and its own speed**, e.g. Killer Drive 45 HP / 5.6 m/s, Champion Knight 230 HP / 1.8 m/s, Sleeping Table 1500 HP / 0.9 m/s, the Jailer 3200 HP / 1.1 m/s. Fuuka's scan shows each type's HP and speed. | **Done** (P2 fixed in #16) |
| C11 | A | "The game includes non-basic assets." | Imported Quaternius 3D models (Shadows; Persona figures on every tower), CC-BY 3.0 music (deploy, battle and boss tracks), CC0 sound effects and the Bebas Neue font (`Assets/Resources/MidnightHour/`, filled into the art and audio slots by `Core/ArtLibrary.cs`). | **Done** (#20; pending the student's in-Editor test) |
| C12 | A+ | "Above and beyond!" | README "A+ features": weaknesses, physics knockdowns, ONE MORE and All-Out Attacks, ballistic aim with Euler correction, path-aware aim, party selection, the field limit, 19 distinct roles, individual SP and skills, the Jailer, Fuuka, bonds, the intro and tutorial, the Opulent Hand, and adaptive camera framing. | **Done** |

## CSCI 381 requirements (for reference)

The 381 list mostly matches 780's. The differences: 381's **C** asks for straight-line paths (its **B** then requires non-straight ones), and predicted aim is an **A** item in 381 but a **B** item in 780.

| # | Grade | Requirement (assignment wording) | Status in this game |
|---|---|---|---|
| U1 | C | "The player can place towers." | **Done** (C1) |
| U2 | C | "Towers fire continuously at a set rate." | **Done** (C2) |
| U3 | C | "Towers aim directly at an enemy." | **Done** (C3) |
| U4 | C | "Enemies travel in predetermined straight-line paths." | Not applicable: superseded by 381's own B item, and this project follows 780, which requires non-straight paths. |
| U5 | C | "The game ends when an enemy completes its path of travel without being destroyed." | **Done** (C5) |
| U6 | B | "There are at least two types of towers with different stats (rate of fire, projectile speed, and tower height)." | **Done** (C6) |
| U7 | B | "A textual overlay clearly conveys how to place towers." | **Done** (C7) |
| U8 | B | "Players have a limited number of towers that can be placed." | **Done** (C8) |
| U9 | B | "Enemy paths are not straight lines." | **Done** (C4) |
| U10 | A | "There are multiple enemy types with different statistics (speed and hp)." | **Done** (C10) |
| U11 | A | "The game includes non-basic assets." | **Done** (C11, #20) |
| U12 | A | "Towers aim toward the predicted location of the target based on its current velocity and location." | **Done** (C9) |
| U13 | A+ | "Above and beyond!" | **Done** (C12) |

## Partial and missing items

| ID | Item | Status | Problem | Fix |
|---|---|---|---|---|
| **M1** | C11 Non-basic assets (**A grade**) | **Done (#20)** | Every visual was a primitive, with no audio or custom font: the only unmet graded requirement. | Imported Quaternius CC0 models (Shadows; Persona figures), CC-BY 3.0 music (deploy / battle / boss), CC0 sound effects and the Bebas Neue font (OFL), filled into the existing art and audio slots by `Core/ArtLibrary.cs`, with every source and license in the README credits. |
| **P1** | C5 Game ends when an enemy completes its path | **Done (#16)** | The Opulent Hand reaching the end didn't end the game, so a literal reading of C5 could flag it. | It now **escapes at 75% of the path** (`EnemyDef.escapeAt`): a golden poof and Fuuka's "It's getting away!", with no game over and no reward. The treasure exception is gone from `EnemyReachedGoal`, so every Shadow that reaches the team ends the game. |
| **P2** | C10 README accuracy | **Done (#16)** | The README said every type has its own HP and speed, but four speeds and one HP were shared. | Nudged apart by 0.1 m/s or 10 HP: Death Twins 2.8 → **2.9** m/s, Magical Magus 3.0 → **3.1**, Hakurou Musha 2.6 → **2.7**, the Jailer 1.0 → **1.1**, the Opulent Hand 140 → **150** HP. A targeted content upgrade (v14) only moves values still at their old defaults. |
| **P3** | G4 Submission | **Done (#18)** | The README had `_Your Name_` placeholders and linked a `Docs/screenshot.png` that didn't exist. | The README names Harrison Min ([hmin6](https://github.com/hmin6)) and shows the gameplay screenshot. Credits were done in #20. The PDF's due date (Tuesday, November 17) has passed: confirm the deadline with the instructor. |
| **P4** | G3 Outside assets | **Done (#20)**: credits and license files recorded | Nothing is imported yet, so there's nothing to credit. Once #20 lands, each asset needs its source and license. | With M1: record each asset's source and license (CC0 / OFL / CC-BY) in the README credits table, and keep the downloaded license files with the assets. |

Notes (by design, not gaps): Melchizedek has no projectile or aim (pulse role), so he's left out of the projectile-speed comparison, and the other 18 still satisfy C6 and C9. Pauses in firing (Jack Frost's mine cap, Orgia Mode's overheat, the Jailer's chains) are game mechanics on top of a set fire rate.
