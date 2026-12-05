# Blast Island vs BTOOOM! Revival Research Package — Full Evaluation

**Date:** 2026-12-02. **Build evaluated:** current LOCAL build (HUD overhaul + Phase 1 items + palm island + casual-modern characters + face fix). Not deployed.
**Method:** every documented mechanic/system/control/visual in the package was checked against the actual code (`GameController.cs` 1,518 lines, `MatchCore.cs`, `BotBrain.cs`, `Net*.cs`) and the in-browser screenshot verifications taken this session. Package labels (VERIFIED / STRONGLY SUPPORTED / INFERRED / UNKNOWN / MODERN PROPOSAL / NOT VERIFIED AS RELEASED) are preserved. Build-tuned values whose originals are UNKNOWN are marked **MP** (MODERN PROPOSAL), as the package requires.
**Statuses:** MATCHES / PARTIAL / DIFFERS / MISSING / OUT-OF-SCOPE (a documented MVP-scope exclusion) / EXTRA (in build, not in package).

---

## A. The 67 files, accounted for

| Group | Files | What they are |
|---|---|---|
| 00_README | 3 md | README, PROJECT_STATUS, RESEARCH_LIMITATIONS (package orientation) |
| 01_MASTER_RESEARCH | 2 md + 1 pdf + 2 xlsx | Research Bible (+PDF twin), Research_Sources, Evidence_Register, Historical_Timeline |
| 02_VISUAL_REFERENCE | 1 md + 1 pdf + 2 xlsx + 20 media | Visual reference doc (+PDF twin), 2 video catalogs; 14 screenshots/frames, 3 play-guide HUD composites, 3 official BIM demo videos |
| 03_GAMEPLAY_DATABASE | 5 md + 5 pdf + 2 xlsx | BIM database, Combat/Movement, HUD/UI, Maps, Match Rules (+PDF twins), BIM xlsx, Characters/Skills xlsx |
| 04_TECHNICAL_SPECIFICATION | 4 md + 4 pdf + 1 xlsx | Art/Audio, Feature Spec, Multiplayer, Progression/Economy (+PDF twins), Technical_Unknowns xlsx |
| 05_DEVELOPMENT_HANDOFF | 3 md + 3 pdf + 2 xlsx | Master Prompt, MVP Roadmap, Tech Architecture (+PDF twins), Backlog + Acceptance Criteria xlsx |
| 06_RESEARCH_AUDIT | 5 md + 1 pdf | Conflicts, Final Audit (+PDF), Gap Analysis, Source Quality, Unverified Features |
| **Total** | **67** | PDFs verified as twins of the md docs (word counts match); xlsx contents read in full |

Nothing in the package was skipped. The 20 media files are *evidence*, not specs; each one's documented content is mapped to build state in section F.

---

## B. Match rules & economy (Match Rules doc, Bible §5, Evidence_Register)

| # | Documented mechanic | Package label | Build state | Status |
|---|---|---|---|---|
| 1 | Free-for-all, 6-8 players | VERIFIED | 8 players (1 human + 7 bots) | MATCHES |
| 2 | Minimum 3 to start | VERIFIED | No matchmaking (offline); n/a | OUT-OF-SCOPE (Phase 2) |
| 3 | 300-second match | VERIFIED | `MATCH_SECONDS = 300` | MATCHES |
| 4 | Win: reach 6 chips immediately | VERIFIED | `CHIPS_TO_WIN = 6`, instant win path | MATCHES |
| 5 | Time-up: most chips wins | VERIFIED | Implemented | MATCHES |
| 6 | Tie-break: fewer deaths, then C-data | VERIFIED | `Standings()` = chips, deaths, C-data | MATCHES |
| 7 | Start with 1 chip | VERIFIED | `START_CHIPS = 1` | MATCHES |
| 8 | Kill steals 1 chip from victim | VERIFIED | Transfer semantics: killer gains only what victim actually loses | MATCHES |
| 9 | Death: -1 chip, floor 1 | STRONGLY SUPPORTED | Implemented with floor | MATCHES |
| 10 | Death: -1 random BIM, floor 1 | STRONGLY SUPPORTED | Ledger implements it, but Timer/Cracker are unlimited so the penalty has **no gameplay effect** | DIFFERS (no teeth) |
| 11 | C-data never lost on death | STRONGLY SUPPORTED | Kept | MATCHES |
| 12 | Crown exposes 5-chip leader | STRONGLY SUPPORTED | Gold crown object on leader at 5+ chips | MATCHES |
| 13 | C-data gauge 0-100, from pickups + damage dealt | VERIFIED | Max 100; +25 pickup (MP), +8/hit (MP) | MATCHES (values MP) |
| 14 | Tower conversion 50%=1 chip, 100%=2 chips | VERIFIED | Exact thresholds; gauge consumed | MATCHES |
| 15 | Conversion interaction at tower (prompt + gauge UI) | VERIFIED (V1) | Auto-converts after 0.8s standing on pad; no "chip generation possible" prompt | DIFFERS (interaction) |
| 16 | Periodic supply drops + banner | VERIFIED (schedule UNKNOWN) | Every 60s (MP), "SUPPLY DROP INBOUND" banner | MATCHES (schedule MP) |
| 17 | Gold supply crates contain chips | VERIFIED | Crate grants +1 chip | MATCHES |
| 18 | No permanent elimination; respawn, match continues | INFERRED | 3s respawn (MP), match runs full 300s | MATCHES |

## C. BIMs (BIM Database doc/xlsx, official demo videos)

| # | BIM | Documented behavior | Build state | Status |
|---|---|---|---|---|
| 19 | Timer | Thrown arc, ~4s fuse (STRONGLY SUPPORTED) | 4.0s fuse, arc, starting BIM | MATCHES |
| 20 | Cracker | Impact detonation | Instant on terrain/player contact | MATCHES behavior — **DIFFERS acquisition: free/unlimited; package says crafted** |
| 21 | Homing | Lock-on then tracks; cover counters (INFERRED) | 75° forward-cone lock, turn-limited pursuit, explodes on obstacles | MATCHES |
| 22 | Flame | Cross-shaped field, 10+s DoT | 5-tile cross, exactly 10s, 16/s DoT (MP) | MATCHES |
| 23 | Placed | Proximity mine on ground | Arms after 1s, 2m trigger, 30s lifetime (MP) | MATCHES |
| 24 | Non-starting BIMs crafted from field materials | VERIFIED (recipes UNKNOWN) | Material pickups + recipes 2/3/3 MAT (MP, labeled) | MATCHES (recipes MP) |
| 25 | Official per-BIM stats (blast power, fuse, radius...) with min/max; BIM levels in kill feed | VERIFIED system, values UNKNOWN | Not modeled; HUD shows static "Lv1" | MISSING (impossible: values UNKNOWN) |
| 26 | Remote BIM / Barrier throwable | NOT VERIFIED AS RELEASED | Correctly absent | MATCHES (exclusion honored) |

## D. HUD & controls (HUD spec, play-guide figs 1-3, V1 frames)

| # | Element | Build state | Status |
|---|---|---|---|
| 27 | TIME top-left counting from 300 | Yes, m:ss | MATCHES |
| 28 | HP bar green | Yes (100 HP, MP) | MATCHES |
| 29 | C-data yellow numeric gauge | Yes | MATCHES |
| 30 | Rank + chips x/6 | Yes | MATCHES |
| 31 | Kill feed: killer/victim + BIM name + "+1 Chip" | Yes, red banner + history | MATCHES |
| 32 | "+CData" floating popup on hit | C-data awarded silently | DIFFERS (minor) |
| 33 | Minimap top-right, **square launch version** (period-correct per Conflict C2) | Square, with obstacles/tower/pickups/crate | MATCHES |
| 34 | Radar tap = wave revealing enemies briefly | R key/button, expanding wave ring, 12s cd / 4s reveal / 40m (all MP) | MATCHES (values MP) |
| 35 | Move pad bottom-left | Fixed virtual stick | MATCHES |
| 36 | Camera pad right, double-tap = snap to movement direction | Implemented (VERIFIED S7) | MATCHES |
| 37 | JUMP button | Yes | MATCHES |
| 38 | ESCAPE button | Yes (vertical pill, original-style) | MATCHES |
| 39 | BIM select / craft buttons right side + bottom bar | Inventory row + BIM CRAFT / BIM SELECT / Empty bar | MATCHES |
| 40 | Skill icons right edge | No skills in MVP | MISSING (out of MVP) |
| 41 | Supply-drop banner center-top | Yes | MATCHES |
| 42 | Chip tower world UI ("generation possible" prompt) | Tower + gold pad in world; no prompt text | PARTIAL |
| 43 | Japanese dense mobile layout | Dense layout yes; **English labels** (Unity WebGL default font cannot render Japanese) | DIFFERS (disclosed limitation) |

## E. Combat & movement (Combat spec)

| # | Mechanic | Build state | Status |
|---|---|---|---|
| 44 | Third-person 3D, walk/run | Yes (over-the-shoulder camera — user-requested PUBG-style view) | MATCHES |
| 45 | ESCAPE dodge with i-frames | STRONGLY SUPPORTED in package; 0.35s window, 2.2s cd (MP) | MATCHES |
| 46 | Knockdown on heavy hits | ≥45 dmg knocks down 1.6s (MP) | MATCHES |
| 47 | Confirm-kill punish on downed | 2x damage while downed (MP) | MATCHES |
| 48 | Throw arcs with aim flow | Physics arc, camera-forward crosshair aim (throw gesture UNKNOWN → MP) | MATCHES |
| 49 | Friendly fire | Package: UNKNOWN. Build: everyone hurt; owner self-damage halved | MP decision (labeled) |
| 50 | Move/jump speeds, HP pool | Package: UNKNOWN. Build: 6 m/s base, HP 100 (MP tuning) | MP as required |
| 51 | Styles: Walker mobility / Finder craft+radar+throw / Tracker supply+stealth; hidden pick | Walker +18% speed; Finder wider radar; Tracker radar-resist. **Tracker supply-speed and Finder craft/throw boosts not implemented.** Hidden pick: menu states it, "STYLES LOCKED IN - GO" banner | PARTIAL |
| 52 | Player stats VIT/AGI/DEX/SP | Not implemented | OUT-OF-SCOPE (post-MVP) |
| 53 | Skill units (equip, level, gacha) | Not implemented | OUT-OF-SCOPE (MVP exclusion, documented) |

## F. Visual reference files → build state (the 20 media files)

| File(s) | What they document | Build state |
|---|---|---|
| playguide_fig1.jpg | Full in-match HUD + control layout | Layout replicated (section D); English not Japanese |
| playguide_fig2.jpg | Chip counter, kill "+1 Chip" flow | Replicated |
| playguide_fig3.jpg | Chip tower UI, +CData popups | PARTIAL (no prompt, no floaters) |
| timer/cracker/homing.mp4 | Fuse timing, impact burst, lock-on pursuit | Behaviors replicated; VFX simpler (flat flash vs textured burst) |
| graphic01/02/03/05.jpg | Tropical palms, gray boulders, ocean, modern-casual anime humans, supply drop | Island look replicated (palms/ocean/beach/grass/rocks, verified screenshots); humans replicated as chibi casual (different proportions, user-approved) |
| graphic04/06, mainvisual.png | Character key art, manga-faithful cell shading | Flat toon shading replicated; manga faces not replicated (chibi pack, user-approved) |
| v1_t040.jpg | Home: BP, STAGE, SHOP/BOX/MENU, mission gauge | MISSING (custom minimal menu instead) |
| v1_t090.jpg | 8p lobby: avg STAGE, style select, map preview, countdown | MISSING (menu → match directly; style pick exists on menu) |
| v1_t150/210/270.jpg | In-match HUD (later circular-minimap client) | Launch square minimap used instead — package says launch is period-correct |
| v1_t340.jpg | 1st-place victory-pose screen (helicopter interior) | MISSING (text VICTORY + standings instead) |
| v1_t420.jpg | Skill level-up screen with EXP toggle | MISSING (no skills in MVP) |

## G. Maps, multiplayer, progression

| # | Item | Build state | Status |
|---|---|---|---|
| 54 | 4 documented maps (Peninsula, Quarry, Urban, Prison) | 1 tropical island map, Peninsula-spirit (tower, open lanes, beach ring). Full layouts UNKNOWN in package → any map is a reconstruction | PARTIAL (1 of 4, MP blockout per package guidance) |
| 55 | Map grid hotspots (D7 tower etc.) | Tower at island center, spawn ring | MP layout |
| 56 | Ranked matchmaking | Not implemented | OUT-OF-SCOPE (Phase 2) |
| 57 | Friend matches 2-8 via matching ID | Not implemented (server URL param join exists) | MISSING (Phase 2) |
| 58 | Authoritative server, 20-30Hz updates (MP doc) | Code exists: 30Hz sim, 15Hz snapshots, server owns ledger; **not live, untested with real clients, hosting undecided** | PARTIAL (paused Phase 2) |
| 59 | Prediction/reconciliation | Client lerp only | PARTIAL |
| 60 | BP/STAGE progression, missions, cases | Not implemented | OUT-OF-SCOPE (MVP exclusion) |
| 61 | Monetization (B-dama, gacha, TC) | Deliberately excluded | OUT-OF-SCOPE (MVP exclusion; revival guidance says drop paid gacha) |
| 62 | Audio (BGM/SE) | None. Package: UNKNOWN, MP direction only | MISSING |
| 63 | Replay capture | None | MISSING (Phase 3) |

## H. What the package does NOT document (honesty section)

These cannot be "matched" because no original data survives — the build's values are all labeled MP in code: movement/jump/camera numbers, HP pool, damage per BIM, blast radius, non-Timer fuse times, lock-on cone/turn rate, dodge window, knockdown threshold, crafting recipes, material/cdata pickup values, radar cooldown/radius/reveal time, supply schedule, respawn time, bot AI, netcode model, friendly fire, full map geometry, post-launch maps/patches, skill catalog, all audio. **Per the package's own rule, none of these are presented as original — in code comments they are tagged MP.**

## I. Extras in the build (not from the package)

MAT counter in HUD, craft-material pickups, gear/pause menu, center crosshair, PLAY AGAIN button, bot AI (FSM), online server/client mode (paused), `?forest=` look variants, **TEMP `?demo=kd`/`?demo=dodge` evidence triggers (must be stripped before any deploy)**, CC0 asset pipeline + CREDITS.md.

## J. Acceptance criteria (Acceptance_Criteria.xlsx) status

| AC | Status |
|---|---|
| AC-1 50-match soak, no crash | NOT RUN |
| AC-2 both win paths | Implemented; scripted per-path test not run this session |
| AC-3 server-authoritative chip ledger | Server mode only; offline uses same `MatchCore` ledger locally |
| AC-4 conversion 50/100 | Implemented (code-verified) |
| AC-5 all 5 BIMs behave per DB | Implemented; spot-verified in-browser (kd/dodge evidence), no automated suite |
| AC-6 hidden style pick | Implemented (menu wording + lock-in banner) |
| AC-7 HUD matches spec | ~90% (see D; gaps: skill icons, tower prompt, +CData floaters, Japanese) |
| AC-8 supply banner + chip crates | Implemented |
| AC-9 8-client online 300s | NOT MET (Phase 2 paused) |
| AC-10 no UNKNOWN presented as original | MET (MP labels throughout code) |

---

## Overall coverage picture

- **Core loop & rules: ~95% covered.** Every VERIFIED rule is implemented and code-verified; the two soft spots are the toothless random-BIM death penalty and auto-convert vs tower prompt.
- **BIMs: 5/5 behaviors**; numeric fidelity impossible (package itself marks values UNKNOWN); Cracker acquisition deviates (free vs crafted).
- **In-match HUD/controls: ~90%** — layout, radar, pads, feed all match; gaps are skill icons, tower prompt, +CData floaters, Japanese text.
- **Combat/stealth/styles: ~80%** — dodge/knockdown/confirm-kill/radar all in; style effects partially implemented (Tracker supply-speed, Finder craft/throw boosts missing).
- **Out-of-match flow: ~30%** — results screen exists; home (BP/STAGE/SHOP/missions), lobby, victory pose, skill screens all missing.
- **Maps: 1 of 4** (package itself says layouts don't survive; MVP scope is one map).
- **Online: skeleton only**, not live, hosting decision open.
- **Progression/monetization/audio/replay: absent** — first two by documented MVP-scope decision; audio/replay simply not built.
- **Negative compliance: full** — no Remote/Barrier, no BTOOOM assets or branding, all UNKNOWN values labeled MP, third-party assets CC0 with CREDITS.md.

**Verdict:** the build faithfully covers the package's *verified core loop* — the thing the package calls MVP-ready — with every deviation labeled. What it does not yet cover is mostly what the package itself marks out-of-MVP or unrecoverable (UNKNOWN). The true gaps worth a decision: (1) Cracker should arguably be crafted not free; (2) death BIM penalty needs teeth; (3) tower conversion prompt; (4) lobby/home/victory screens if fidelity beyond MVP is wanted; (5) Phase 2 online is the next real milestone.
