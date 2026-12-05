# Blast Island (ubuild24) vs Original BTOOOM — Ranked Difference List

Date: 2026-12-03 (~04:20 EET). Build compared: ubuild24 (clean, POSTBUILD_OK).
Sources: all 67 files of /downloads/BTOOOM_Revival_Research_Package + original gameplay footage (/downloads/btooom-real.fvideo-h264-360p-low-1.mp4).
Per Dec 2 ruling, footage beats the research package on conflicts. Package confidence labels kept (VERIFIED / STRONGLY SUPPORTED / INFERRED / UNKNOWN / MODERN PROPOSAL).
Scope: everything — look, gameplay feel, buttons/HUD, characters, models. Ranked by visibility + gameplay impact. NOTHING on this list has been fixed yet; Ahmed picks what to fix next.

## What already matches the original (baseline, not gaps)

- Core loop and rules: 8 players, 6 chips to win, tower conversion, supply drops, radar wave with reveal, danger markers on enemy BIMs, red vignette at low HP (footage-verified).
- 5 BIM behaviors (Timer / Cracker / Mine / Homing / Flame) with VERIFIED package behaviors.
- 3 styles (Walker / Finder / Tracker) VERIFIED; style pick screen.
- Home screen structure: BP 80, STAGE 1, SHOP / BOX / MENU, SUPPLY MISSION 0/20 (v1_t040 vs our v24-smoke).
- Ranked lobby structure: 8 slots, stage average, map preview, style select, countdown (v1_t090 vs our v22-m1).
- Golden champagne radar ring, overcast/moody grade, dense jungle (Ahmed's Dec 3 direction, footage-consistent).
- Permadeath + spectate with frozen placement (Ahmed's explicit choice, matches footage 観戦中).
- Collect-supplies and craft channels with progress + cancel (playguide_fig2).
- "Chip generation possible" prompt equivalent: "CHIP GEN READY - GO TO TOWER" (playguide_fig2 チップ生成可能).
- Circular minimap with view cone (matches later original client, v1_t150).

---

## TIER 1 — most visible / gameplay-affecting

### 1. Character models and proportions (LOOK + CHARACTERS)
- Original: adult-proportioned, cell-shaded anime humans with detailed faces, hair, distinct outfits (school-uniform style); green chip implant in the hand. (Evidence: mainvisual.png, graphic01/02/03/04.jpg, playguide_fig1/2/3, v1_t150.)
- Ours: chibi big-head blocky figures, flat colors, no faces, palette-only variation between players.
- Impact: highest-visibility difference in every frame. Note: license-clean realistic anime models are hard to source; options are (a) keep chibi, (b) adjust proportions/outfits of current pack, (c) hunt for a licensed realistic pack (bar: explicit CC0/store license).

### 2. Environment fidelity and terrain shape (LOOK + MODELS + FEEL)
- Original: textured, realistic jungle — detailed palm trunks, broadleaf undergrowth, grass, textured rock faces; TERRAIN ELEVATION with hills, cliffs you can shoot from below/above (playguide_fig3 "can aim from below a cliff"), a waterfall, and man-made ruins (concrete building, graphic03; stone-room home, v1_t040).
- Ours: flat island, low-poly untextured primitives (smooth palms/rocks/grass), no elevation, no cliffs, no ruins, no waterfall.
- Impact: biggest environment gap; elevation also changes gameplay (high ground, throw arcs over cliffs).

### 3. Explosion VFX (LOOK + FEEL)
- Original: big orange fireball with dirt/debris particles and lingering smoke (graphic04.jpg, playguide shots).
- Ours: flat colored flash sphere that fades.
- Impact: explosions are the core action; this is felt constantly.

### 4. Supply drop presentation (LOOK)
- Original: crate descends under a red/white parachute (graphic02.jpg, seen mid-drop in v1_t150), then stands as a big gold crate in the field (playguide_fig2).
- Ours: crate spawns on the ground with a banner; no parachute descent.
- Impact: medium-high; supply drops are focal events.

### 5. Victory / results presentation (LOOK)
- Original: match winner shown as a victory pose inside the rescue helicopter interior with a big gold "1st" (v1_t340).
- Ours: FINISH!! banner (matches footage) + text VICTORY + standings table.
- Impact: every match ends here; medium-high visibility.

### 6. Homing BIM model and trail (MODELS)
- Original: drone-like white/black sphere with a green light and a glowing cyan spiral flight trail (graphic01.jpg).
- Ours: plain colored sphere, no trail.
- Impact: medium; also applies to other BIMs being plain spheres vs distinct devices (Timer = black sphere with chain, Cracker = red cylinder in original art).

---

## TIER 2 — HUD / buttons / controls

### 7. No Action button
- Original HUD has a context "Action" button (playguide_fig3). Ours: none. Low-medium impact.

### 8. BIM inventory counts (xN) — balance-relevant
- Original: BIM icons carry limited counts (x4, x7, x8 in playguide/v1_t150); Cracker and others are pickup/craft-limited ammo.
- Ours: Timer and Cracker are free and unlimited; crafted BIMs have no visible count row.
- Impact: gameplay balance (spam vs ammo economy) + HUD completeness. Related: the death-BIM penalty is toothless while Timer/Cracker are unlimited.

### 9. Throw-aim presentation
- Original: while aiming, a visible throw-arc trajectory line and a CANCEL button (playguide_fig3).
- Ours: camera-forward crosshair aim; cancel exists only for channels (craft/supply), not for aiming.
- Impact: aiming feel; medium.

### 10. Floating combat text
- Original: white floaters for kill bonus (+1 Chip) and damage bonus (+10 CData) mid-screen (playguide_fig1).
- Ours: pickup floaters only (+1 MAT / +25 CDATA); hits and kills give no floating numbers.
- Impact: small but constant feedback difference.

### 11. Tower conversion visuals
- Original: green spiral energy rings climb the tower during conversion with a live percent (playguide_fig2 チップ生成中 ...46%).
- Ours: golden lattice tower (matches Ahmed's direction) + plain progress bar; manual channel only.
- Impact: small-medium; the tower is a focal object.

### 12. Home screen ambience
- Original: your avatar stands in a 3D stone room with holographic selection panels, chat window, and news ticker (v1_t040).
- Ours: flat green menu (structure matches; no avatar scene, no chat/ticker).
- Impact: first screen of the game; medium visibility, low gameplay impact.

### 13. Japanese text (permanent)
- Unity WebGL default font can't render Japanese glyphs; all our labels are English even when mimicking the original UI. Impossible without bundling a JP font; note as standing divergence.

---

## TIER 3 — systems / feel (mostly out-of-MVP or Phase 2)

### 14. Multiplayer — original is online 8-player; ours is bots (Phase 2, paused by plan).

### 15. Skills / gacha / shop / costumes — original has skill gacha (500/pull), costumes, character collection (VERIFIED); ours are SHOP/BOX stubs (out of MVP).

### 16. Audio — original has BGM/SE/explosion sounds; ours is silent. Large feel gap; CC0 audio possible. (Original audio itself cannot be reused.)

### 17. Style perks incomplete — Tracker supply-collection speed and Finder craft/throw boosts not yet wired (VERIFIED effects in Character_and_Skills_Database.xlsx).

### 18. Numeric fidelity — all original numbers (HP, damage, fuse, radii, C-data costs) are UNKNOWN in the package; ours are MODERN PROPOSAL values. Cannot be matched; listed for honesty.

---

## Deliberate divergences (not gaps; do not "fix" without Ahmed's word)

- Permadeath + spectate to match end with frozen placement — Ahmed chose "زي الاصلي" (like the original), Dec 3 00:29; matches footage spectate mode.
- Overcast/moody grade instead of the bright sunny look of official promo shots — Ahmed's Dec 3 direction; footage is darker/overcast too.
- No BTOOOM assets, names, or branding — legal requirement; all art is CC0/store-licensed or original.
- English UI text — font limitation (item 13).

## Evidence files referenced

- Package: 02_VISUAL_REFERENCE/Screenshots/{mainvisual.png, graphic01-06.jpg, v1_t040/090/150/210/270/340.jpg}, UI_References/{playguide_fig1, fig2, fig3}.jpg, 03_GAMEPLAY_DATABASE/Character_and_Skills_Database.xlsx, 04_TECHNICAL_SPECIFICATION/HUD_and_UI_Specification.md.
- Footage: /downloads/btooom-real.fvideo-h264-360p-low-1.mp4 (frames in /tmp/redscan).
- Our build screenshots: /tmp/v24-smoke.png (home), /tmp/v22-m1.png (lobby), /tmp/v22-s1.png, /tmp/v22-q1.png (gameplay/HUD), /tmp/v21-r2.png (ring), /tmp/v19-r1.png (overcast), /tmp/v17-w4.png (jungle).
