# Midnight Hour: a Persona-inspired 3D Tower Defense

> September. S.E.E.S. is climbing Tziah, the golden block of Tartarus, when the stairs seal shut behind them and ahead. A Shadow higher up, the Jailer, has locked the floors with its chains and is suppressing their Personas. To get out, they hold each floor against its Shadows, break its seal, and climb to the Jailer, with Fuuka navigating. If even **one** Shadow reaches the team, S.E.E.S. is overrun.

**Course:** Video Game Design and Development, Fall 2026, Assignment 2 (Tower Defense)
**Requirements targeted:** CSCI 780 (graduate), aiming for **A+**
**Engine:** Unity (3D physics)
**Author:** Harrison Min ([hmin6](https://github.com/hmin6))

![Gameplay screenshot: Floor 1 in battle, with Fuuka's line, the party and Makoto's cards, and a Shadow knocked DOWN](Docs/screenshot.png)

---

## Quick start

1. Open the project in **Unity 6** (built and tested with **6000.6.7f1**, using URP).
   The code never picks a shader by name (it clones the pipeline's default material), but only URP has been tested.
2. Open `Assets/Scenes/Main.unity` and press **Play**.

**First-time scene setup** (only once, if `Main.unity` doesn't exist yet):
open any scene → `GameObject > Create Empty` → name it `Game` → **Add Component → `GameBootstrap`** → `File > Save As` `Assets/Scenes/Main.unity` → Play.
The board, path, camera, lighting, HUD and every system are built at runtime, so no prefab wiring is needed.
Also add the scene in `File > Build Profiles` (or `Build Settings`) so it ends up in builds.

Both the new **Input System** and the old **Input Manager** work, so the *Active Input Handling* setting doesn't matter.

---

## CSCI 780 requirement checklist

| Grade | Requirement | How it's met | Where in the code |
|---|---|---|---|
| C | Player can place towers | Pick a party (Makoto + 3 S.E.E.S. members), then press 1-3 for a member's Persona or 4 to cycle Makoto's Personas (or click a card), and left-click the ground. A ghost previews the spot (green = valid, red = blocked). | `Towers/TowerPlacer.cs`, `GameManager.ConfirmParty`, `GameManager.TryBuildTower` |
| C | Towers fire continuously at a set rate | Each tower has a `fireRate` (shots/sec) cooldown and fires whenever a target is in range. | `Towers/Tower.cs` (`Update`) |
| C | Towers aim directly at an enemy | Every frame the tower's head turns to the shot direction (its Persona figure turns with it) and targets a Shadow in range: by default the one furthest along the path, while some roles pick differently (Valkyrie the fastest, Thor flyers first, Shiisaa only Shadows near the team). Melchizedek is a pulse with no aim. | `Tower.FindTarget`, `RoleEffects.TargetScore`, `Tower.Update` |
| C | Enemies travel predetermined **non-straight** paths | Each of the six floors has its **own winding Tziah I layout** (an S, long switchbacks, spirals, zigzag halls, a snake). Its control points are smoothed with a **Catmull-Rom spline**. | `Map/EnemyPath.cs`, `DefaultContent.Floors` (`Layout1-6`) |
| C | Game ends when an enemy completes its path | The first Shadow to reach the end of the path (the team's position) ends the game immediately: **S.E.E.S. is overrun**. You then choose **Retry floor** (same party, this floor again) or **Retreat** (start the climb over). | `Enemy.ReachedGoal`, `GameManager.EnemyReachedGoal` |
| B | ≥2 tower types with different rate of fire, projectile speed **and** tower height | **19 Persona towers**, each with its own rate, projectile speed and height (hover a card to see them). Melchizedek pulses with no projectile, so he doesn't count in the projectile-speed comparison; the other 18 all fire projectiles at different speeds. For example: Polydeuces (4.0/s, 32 m/s, 1.0 m), Penthesilea (1.1/s, 16 m/s, 2.4 m), Palladion (0.8/s, 45 m/s, 3.4 m), Hermes (0.5/s, 9 m/s arc, 4.0 m). | `Data/DefaultContent.cs` (`Members`, `MakotoPersonas`) |
| B | Text overlay clearly explains tower placement | A "HOW TO PLACE TOWERS" panel is on screen by default (H hides or shows it). Tooltips at the cursor explain *why* a spot is blocked. | `UI/HUD.cs` (`DrawHelp`, `DrawPlacementHint`) |
| B | Limited number of towers | Placing a Persona costs its **owner's own SP**, and the **field limit** caps the towers on the field per floor: **8, 7, 6, 6, 5, 4** (the Jailer's seal tightens as you climb), and nothing raises it. Each Persona can be on the field once. Towers don't carry over: every floor has its own layout and starts with an empty field, so you redeploy within its limit. Press X on a tower to dismiss it. | `GameManager.FieldLimit`, `GameManager.PlacementBlockReason`, `GameManager.ClearField` |
| B | Towers aim at the **predicted** location from current velocity and position | The closed-form quadratic intercept for straight shots, and a ballistic solver for arcing shots. Press **L** to see the lead lines. | `Towers/Aiming.cs`, `Tower.ComputeShot` |
| A | Multiple enemy types with different speed and HP | **14 Tziah I Shadows + the Jailer + the Opulent Hand**, and every type has its own HP and its own speed (no two share either; the numbers are placeholders to tune in playtesting). The roster includes **fast** vehicles (Killer Drive 5.6 m/s, Brave Wheel 4.8 m/s), **flying** Shadows that hover above the path (Writhing Tiara, Tranquil Idol), a physical-resistant tank (Champion Knight), floor bosses (3× Arcane Turret at 600 HP, the Sleeping Table at 1500 HP), and **the Jailer** (3200 HP), an original final boss. | `Data/DefaultContent.cs` (`Enemies`, `Floors`), `Enemies/Enemy.cs` (`RideHeight`) |
| A | Non-basic assets | Imported, openly licensed assets: **Quaternius 3D models** (animated monsters as 12 of the Shadow types, each tinted and sized, with its weakness-coloured eyes; RPG characters as the Persona figures standing on every tower), **music** (an eerie deploy track, a tense battle track and a heavy track for the Jailer, all CC-BY 3.0), **sound effects** (hits, weakness knockdowns, kills, skills, the Jailer's chains, All-Out Attack, defeat, victory) and the **Bebas Neue** display font. Every asset's source and license is in **Credits** below, and the license files sit next to the assets. | `Assets/Resources/MidnightHour/`, `Core/ArtLibrary.cs`, `Spawning/Factory.cs` |
| A+ | Above and beyond | See the next section. | |

### A+ features

- **Persona battle system as tower defense**
  - **Weakness / Resist:** Persona 3's ten damage types (Slash, Strike, Pierce, Fire, Ice, Elec, Wind, Light, Dark, Almighty). A Shadow can be weak to several (×1.5 damage) and resist several (×0.5), and Almighty ignores both. Its **glowing eye color shows its first weakness**, and its health bar shows a pip for each one.
  - **Knockdown (real physics):** a weakness hit switches the Shadow from a kinematic to a dynamic Rigidbody and launches it with an impulse and torque. When the stun ends it recovers and walks back onto the path.
  - **ONE MORE!:** a tower that knocks a Shadow down gets an instant extra shot.
  - **ALL-OUT ATTACK!:** when every Shadow on the field is knocked down at once, they all take 50% of their max HP, with a screen shake.
- **Ballistic predictive aim:** Hermes's fireballs and Jack Frost's lobbed mines are gravity-affected Rigidbodies. The solver iterates the flight time against the target's predicted position. It then **corrects for PhysX's semi-implicit Euler integration** (−½·g·Δt), so the simulated shell actually lands where the math says.
- **Path-aware aim mode (toggle P):** instead of linear lead, towers predict *along the spline*, so they hit Shadows rounding corners. The assignment's "current velocity" version stays the default, and you can switch modes live to compare them.
- **19 tower roles, no overlaps (STORY.md §5).** Every hit goes through one role pipeline (`RoleEffects.Hit`), whether it comes from a bullet, an explosion or a projectile-less attack.
  - **Io (pushback):** wind arrows shove a Shadow back along the path with a real physics impulse (a dynamic Rigidbody), and it recovers onto the path from its new, earlier spot.
  - **Hermes (artillery):** ballistic fireballs with splash. The splash is on the ground, so Hermes never targets flyers.
  - **Polydeuces (brawler):** a combo of +15% damage per consecutive punch on the same Shadow, up to ×7, and the punches visibly grow.
  - **Penthesilea (controller):** her hits slow Shadows.
  - **Palladion (sniper):** the longest range, and each bullet pierces through 2 Shadows in a line (a long tracer).
  - **Nemesis (executioner):** a 35% chance to instantly kill a normal Shadow at or below 30% HP ("EXECUTED").
  - **Cerberus (debuffer):** a curse that makes the Shadow take +30% damage from everyone (purple pip).
  - **Castor (tank buster):** slow, massive Strike hits that deal double damage to Shadows with 200+ max HP ("HEAVY!").
  - **Orpheus (generalist):** balanced at everything, a solid first tower.
  - **Oberon (chain lightning):** each hit jumps to 3 more Shadows within 4.5 m, 70% weaker each time, drawn as a jagged bolt.
  - **Pixie (multishot):** each volley goes to up to 3 different Shadows, and every shot has its own predicted aim.
  - **Valkyrie (interceptor):** targets the fastest Shadow in range first and deals double damage to fast Shadows.
  - **Thor (anti-air):** targets flyers first and deals 2.5× damage to them.
  - **Jack Frost (trapper):** lobs frost mines on a ballistic arc to where the Shadow will be (or onto his stretch of corridor when nothing's in range). A mine sits on the path and checks a physics overlap sphere every step. The first ground Shadow to touch it sets off a burst that hurts and chills every ground Shadow nearby, while flyers pass over. He can have up to 4 mines, and they melt after 20 s.
  - **Melchizedek (pulse):** no projectile and no aim. Every 2.5 s he hits every Shadow within 6 m (a flat light wave).
  - **Shiisaa (last line of defense):** short range and heavy hits, but she only engages Shadows within 14 m of the team.
  - **Sarasvati (support aura):** other towers within 6 m fire 35% faster. The aura is a ring on the ground, and buffed towers glow at the base. It doesn't stack, and it's gone the moment she's dismissed.
  - **Thoth (SP battery):** while he's on the field during a battle, he regenerates SP ("+SP" floats above him).
  - **Lakshmi (resistance breaker):** Shadows inside her 6 m aura lose their resistances (a pink pip, "RESIST BROKEN"), while weaknesses still apply. This turns Champion Knight's physical resistance off.
- **Party selection (Persona 3's S.E.E.S.):** before the climb, Makoto picks 3 of 8 members, and each brings their own Persona tower. Makoto is the Wild Card and can field any of his 11 Personas. At each stairs breather between floors, you can swap members before redeploying on the next floor.
- **Individual SP and skills (Persona 3's SP):** every party member has their own SP, and Makoto has one pool shared by all his Personas. SP is spent only on placing a Persona (each has its own cost) and on skills. There's no drain, so a placed Persona stays at 0 SP. SP comes back from **weakness hits** (to the attacker's owner), **Thoth**, the **stairs breather** top-up, and half the cost when you dismiss a tower. **Kills give no SP.** Each member's **skill** (Q / E / T, or click it, then click the target) costs their SP and cools down in game time, with an area preview while you aim. Makoto's **Persona Swap** (G) swaps one of his placed Personas for another on the same spot, for the incoming Persona's cost. If nobody can afford a placement when a floor starts, Fuuka warns "S.E.E.S. is out of SP!".
- **Signature skills:**

  | Member | Skill | Effect |
  |---|---|---|
  | Yukari | Magaru | Wind on an area that physically blows every Shadow back along the path |
  | Junpei | Agilao | One huge fire hit on a single Shadow (click the Shadow) |
  | Akihiko | Mazio | Electric area damage, with a 50% chance to stun each Shadow for 2 s |
  | Mitsuru | Mabufu | Ice area damage, with a 50% chance to freeze each Shadow for 2.5 s (encased in ice) |
  | Aigis | Orgia Mode | Palladion fires 3× faster for 6 s, then overheats for 3 s |
  | Ken | Hama | Light area damage, with a 35% instant-kill chance on normal Shadows |
  | Koromaru | Mudo | Curses every Shadow in an area: +50% damage taken for 6 s |
  | Shinjiro | Akasha Arts | A Strike slam that deals double damage to heavy Shadows and throws them |
  | Makoto | Persona Swap | Swaps a placed Persona for another of his in the same spot |

  Stun and freeze hold a Shadow in place, so towers lead it at zero velocity. The final boss shrugs them off, and the Sleeping Table blocks every ailment.
- **The Jailer (original boss, STORY.md §4):** a hulking Shadow wrapped in chains and padlocks. Every 8 s it **chains the hardest-hitting tower**, which can't turn, fire or use its aura for 4 s (chains and a padlock appear on it). Every 18 s it **summons** two Magical Magus at its own feet. It can't be knocked down, it has a big health bar at the top, and the chains shatter when it falls. Floor bosses (the Arcane Turrets and the Sleeping Table) get big bars too, with their weakness pips, but they can still be knocked down.
- **Bonds on the stairs (Persona 3's Social Links):** at each breather you talk with one party member, or Fuuka, and a short line plays. That raises the bond of their Arcana (up to rank 5). Each rank gives +10% damage and +5% fire rate to their Persona **and to Makoto's Personas of the same Arcana** (Yukari → Io + Pixie, Shinjiro → Castor + Thoth + Shiisaa, Fuuka → Sarasvati, and so on). Orpheus (Fool) grows by itself every time a floor is cleared, because the Fool bond is S.E.E.S. as a whole. Bonds never add tower slots.
- **Field limit (the Jailer's seal):** the number of towers allowed drops floor by floor (8 → 4), so later floors force hard choices about which Personas to keep.
- **Six sealed floors of Tartarus, each with its own Tziah I layout:** gold, palace-like corridors (gilded railings and pillars along every corridor, a colonnade around the hall, a dark arch where the Shadows enter, and the team's holdout in front of the chained, sealed stairs). Towers don't carry over, so every floor is redeployed from scratch. Each floor holds several waves, and its seal breaks only when every wave is cleared. **Fuuka's scan**, generated from the floor's data, lists every Shadow coming with its weaknesses and resistances, on arrival and again at each **stairs breather** before the next floor. Floor 6 is the boss floor.
- **Story intro and a guided Floor 1:** after the briefing, Fuuka explains what happened over a few pages (Enter for the next one, Esc to skip). On Floor 1 she then teaches the game as it happens: how to deploy (and the field limit), SP costs after the first placement, the first Shadow's weakness (eye colour), the first knockdown (ONE MORE and All-Out Attacks) and the first skill that's ready. The two important prompts briefly slow the game down. Each prompt shows once, so it doesn't replay after Retry floor, and the tutorial can be switched off on the party screen or in the Inspector.
- **The Opulent Hand (treasure Shadow):** each floor has a 35% chance that this rare gold Shadow appears mid-battle and runs for the exit at 6.4 m/s. It has no weaknesses and can't be executed. Defeat it and every party member and Makoto get +40 SP. If you don't, it **vanishes three quarters of the way along the path** in a golden poof ("It's getting away!"), so it never reaches the team. Any Shadow that does reach the team ends the game, with no exceptions.
- **Fuuka, the navigator:** her line box sits in a strip above the party row, so it never covers the board. She speaks on each floor's arrival (its own line), calls out the scanned weaknesses, warns when a floor boss comes (naming its weaknesses) and when S.E.E.S. is out of SP, and reacts to the seal breaking, the Jailer, defeat, a retry and victory. Floors show their Tartarus number (116F to 138F). Her scan of the current floor can be reopened any time during deploy or battle (Tab, or the SCAN button), and the game waits while it's open. On every party screen, the same button and key show the floor ahead (Floor 1 before the climb, the **next** floor at a breather), so you can pick members that counter it.
- **Tartarus look and sound:** every Shadow is a near-black, slightly glossy body trailing dark smoke, wearing a simple blue mask (an original design) whose eyes glow in its weakness colour. Every Persona has an aura in its colour (rising motes and a soft light), and flares with blue flame when it fires or its owner uses a skill. The music follows the phase: eerie while deploying, tense in battle, heavy when the Jailer appears.
- **Physics juice:** splash damage with `AddExplosionForce`, death shards, swept sphere-cast collisions (fast shots never tunnel), screen shake, trails and flashes.
- **Quality of life:** game speed ×1/×2/×3, pause, restart without reloading the scene, camera pan and zoom, a range ring while placing, health bars with a pip for each weakness and each ailment (slow, curse, stun / freeze, resistances broken), and music volume on **[** / **]**.
- **Adaptive camera framing:** the camera solves for the position that fits each floor's whole path, spawn and goal inside the screen area the HUD leaves free, at any aspect ratio (16:9, 16:10, 4:3, 21:9, free aspect). It re-frames when the window is resized, the help overlay is toggled, the tower bar grows or the floor changes.
- **Data-driven:** every tower, enemy and wave is editable in the Inspector, and any of them can take a custom model prefab.

---

## Controls

| Input | Action |
|---|---|
| **1 / 2 / 3** or click card | Select a party member's Persona (press again to deselect) |
| **4** or click card | Cycle through Makoto's Personas (the Wild Card) |
| **Left-click** | Place tower |
| **Right-click / Esc** | Cancel placement |
| **X** (hovering a tower) | Dismiss tower (frees its slot and refunds 50% of its SP; that Persona can be placed again) |
| **Q / E / T** or click a skill | Use party member 1 / 2 / 3's skill, then click the target (battle only; right-click / Esc cancels) |
| **G** or click Persona Swap | Makoto's Persona Swap: click one of his placed Personas, then the card of the one to bring in |
| **1–8** or click (party screen) | Add or remove a member |
| **1–4** or click (stairs breather) | Talk with a party member (1-3) or Fuuka (4) |
| **Enter** / **Esc** (intro) | Next page / skip the story intro |
| **Enter** | Start / continue (scan, bond, party) / face the Shadows / after losing: **Retry floor** |
| **Space** | Pause |
| **F** | Cycle game speed |
| **P** | Toggle aim mode: linear lead ↔ path-aware |
| **L** | Toggle aim lines (shows predicted intercept points) |
| **H** | Toggle the help overlay |
| **[** / **]** | Music volume down / up (10% steps; also shown in the pause screen) |
| **Tab** or click SCAN | Reopen Fuuka's scan: of the current floor during deploy and battle (the game waits while it's open), or of the floor ahead on the party screen (Floor 1 before the climb, the **next** floor at a stairs breather), to pick members that counter it |
| **WASD / Arrows**, **Scroll** | Pan / zoom camera |
| **R** | **Retreat**: restart the climb from Floor 1 (when paused, after losing, or after winning) |

---

## How the predictive aiming works

**Straight projectiles** (every Persona except Hermes and Jack Frost, who lob, and Melchizedek, who has no projectile). Find the time `t` when a projectile with speed `s` meets a target at `P + V·t`:

```
|P + V·t − S| = s·t   →   (V·V − s²)t² + 2(D·V)t + D·D = 0,   D = P − S
```

Take the smallest positive root. The aim point is `P + V·t`.

**Ballistic projectiles** (Hermes, Jack Frost). The horizontal speed is fixed. Iterate the flight time `T = horizontalDistance(S, P + V·T) / speed` a few times, then solve the launch velocity exactly:

```
v0 = (A − S)/T − ½·g·T − ½·g·Δt      (last term cancels Euler integration drift)
```

**Path-aware mode** swaps `P + V·t` for `path.Evaluate(distanceTravelled + speed·t)`, so the prediction follows curves.

---

## Project structure

```
Assets/Scripts/MidnightHour/
├── Core/          GameBootstrap (scene builder), GameManager (rules, flow, SP, bonds, music), Tutorial,
│                  ArtLibrary (bundled assets), ModelAnimation, VisualFactory, Compat (input/physics shims), Flash, Zap
├── Data/          TowerDef / MemberDef / SkillDef / EnemyDef / FloorDef + DefaultContent (all the numbers),
│                  FuukaLines, BondLines
├── Map/           EnemyPath (Catmull-Rom spline path)
├── Enemies/       Enemy (path following, weaknesses, ailments, knockdown physics), BossAbilities (the Jailer)
├── Skills/        SkillSystem (buttons, targeting, cooldowns), SkillEffects (the signature skills, Persona Swap)
├── Spawning/      WaveSpawner, Factory (builds towers, Shadows and effects)
├── Towers/        Tower, Projectile, Aiming (math), TowerPlacer, RoleEffects (the 19 roles), FrostMine, PersonaAura
├── UI/            HUD (IMGUI overlay, menus, banners, health bars, Fuuka's box)
└── CameraControl/ CameraRig (framing solver, pan, zoom, shake)
Assets/Resources/MidnightHour/   The bundled models, music, SFX and font, with their license files
```

## Using your own art

The bundled assets live in `Assets/Resources/MidnightHour/`. At startup, `ArtLibrary` puts them into every **empty** slot (GameBootstrap → Art → `Use Bundled Art`), so anything you assign yourself wins.

Select the `Game` object. In **GameBootstrap → Members** (each member's `Persona`), **Makoto Personas** or **Enemies**, drag a prefab into `Model Prefab`.
- **Towers:** the model is the Persona's figure. It stands on the tower's pillar (so tower heights still differ) and turns to face its target. `Model Height`, `Model Yaw` (if it faces the wrong way) and `Model Tint` fit it. A child named `Muzzle` is used as the shot origin if there is one.
- **Enemies:** any model works. It's sized to the placeholder shape (or `Model Height`) and centred so towers aim at its middle. It becomes a near-black Shadow body (`Model Tint` sets how much of the Shadow's colour shows through), trails dark smoke, and gets the blue mask with weakness-coloured eyes. If it has no collider, a capsule collider is added automatically. Walk / Fly / Idle clips loop on their own (no Animator Controller needed).
- **Ground / goal / spawn**, music (deploy, battle and boss tracks), SFX and the display font slots are on the same component.
- **Volume:** GameBootstrap → **Volume** → `Music Volume` (default 0.4) and `Sfx Volume` (default 0.7). They can be tuned outside Play mode and apply live in Play mode. In game, **[** and **]** change the music volume.
- For the glowing look, add **Bloom** to the URP Global Volume.

---

## Credits

| Asset | Used for | Author / source | License |
|---|---|---|---|
| **Animated Monster Pack** (Bat, Dragon, Skeleton, Slime) | 12 of the Shadow types | Quaternius, [OpenGameArt](https://opengameart.org/content/lowpoly-animated-monsters) | CC0 1.0 |
| **LowPoly RPG Characters** (Cleric, Monk, Ranger, Rogue, Warrior, Wizard) | The Persona figures on the towers (stand-ins, not Persona likenesses) | Quaternius, [OpenGameArt](https://opengameart.org/content/lowpoly-rpg-characters) | CC0 1.0 |
| **"Mysterious Ambience (song21)"** | Deploy and between-floor music | cynicmusic, credit: [pixelsphere.org](https://pixelsphere.org) ([OpenGameArt](https://opengameart.org/content/mysterious-ambience-song21)) | [CC-BY 3.0](https://creativecommons.org/licenses/by/3.0/) |
| **"Perpetual Tension"** | Battle music | [Zander Noriega](https://opengameart.org/users/zander-noriega) ([OpenGameArt](https://opengameart.org/content/perpetual-tension)) | [CC-BY 3.0](https://creativecommons.org/licenses/by/3.0/) |
| **"Omens"** | The Jailer's music | Eliot Corley ([OpenGameArt](https://opengameart.org/content/omens)) | [CC-BY 3.0](https://creativecommons.org/licenses/by/3.0/) |
| **80 CC0 RPG SFX** (metal_01, spell_01, spell_02, spell_fire_01, spell_fire_05, creature_die_01, creature_roar_02, creature_roar_03, chain_01, item_gem_04, item_coins_02) | Weakness hits, skills, firing, All-Out Attack, kills, defeat, the Jailer, chains, victory, the Opulent Hand | rubberduck, [OpenGameArt](https://opengameart.org/content/80-cc0-rpg-sfx) | CC0 1.0 |
| **RPG Sound Pack** (battle/swing2) | Physical towers firing | artisticdude, [OpenGameArt](https://opengameart.org/content/rpg-sound-pack) | CC0 1.0 |
| **Bebas Neue** | Headers, banners, buttons, names | Ryoichi Tsunekawa / Dharma Type, [Google Fonts](https://fonts.google.com/specimen/Bebas+Neue) | SIL Open Font License 1.1 |

All files are in `Assets/Resources/MidnightHour/`, with each pack's license (or, where the download had none, a note recording the license on its source page) next to it. Everything else (the board, corridors, holdout, the Jailer, the Turrets, the Sleeping Table and the Opulent Hand) is built from primitives at runtime.

Inspired by the *Persona* series (Atlus). This is a fan-made class project and is not affiliated with Atlus or SEGA.

## AI assistance

As the assignment allows, this project was developed with **Claude** (Anthropic), working in VS Code through Claude Code. The prompts, design direction, testing, tuning and integration in Unity are my own. See [DEVLOG.md](DEVLOG.md) for a session-by-session record.
