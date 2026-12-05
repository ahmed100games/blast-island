# Third-party assets (all CC0 1.0 - public domain, no attribution required; kept for provenance)

- Ultimate Animated Character Pack (Nov 2019) by Quaternius (@Quaternius), CC0 1.0.
  Source: https://opengameart.org/content/animated-characters-pack (mirror of quaternius.com pack)
  Files: Assets/Models/Characters/Casual*.fbx
  License: https://creativecommons.org/publicdomain/zero/1.0/
- Stylized Nature Pack (FBX + Textures) by Quaternius, CC0 1.0.
  Source: quaternius.com pack, mirrored in github.com/tilakpatell/tilakverse-assets (CC0)
  Files: Assets/Models/Nature/*.fbx, Assets/Models/Nature/Textures/*.png, License.txt alongside.
- Universal Animation Library by Quaternius, CC0 1.0 (staged at /downloads/cc0-assets/UAL1.fbx, not yet imported).
  License text saved at Assets/Models/Characters/UAL-License.txt.

## Anime character models (Ahmed's request 2026-12-02: anime-style fighters)
- Anime Maid Character (Maid.fbx) by 413 Games — CC0 1.0 (explicit License.txt in pack;
  page: https://413games.itch.io/maid-character). Commercial use allowed, no attribution required.
Evaluated but NOT used:
- "Miku the Cat Girl" by Grigory_Petrov (itch.io) — file names show Meshy AI-generated source;
  the page's "royalty-free" claim is self-asserted over AI output of unknown tier. Held back.
- NINJA CHARACTER by Styl0o_ (itch.io, CC0) — skipped: minimum $1 purchase; needs Ahmed's ok to buy.
- PSX anime character by stephanrobertgames (CC0) — skipped: .blend source only, no FBX.
- Fox Jump Nao/Rin/Miyu (itch.io) — skipped: no license text on pages.
- Universal Animation Library (UAL1.fbx, clip donor only) by Quaternius — CC0 1.0
  (https://quaternius.com/packs/ultimatemodularmen.html / universalanimationlibrary). Humanoid Idle/Walk clips retargeted onto the Maid avatar via Unity Mecanim.

## Realistic forest (Ahmed's request 2026-12-02: more realistic forest models)
All from Poly Haven (https://polyhaven.com), every asset CC0 (https://polyhaven.com/license).
Downloaded as 1k glTF, decimated locally with fast-simplification to WebGL-friendly counts:
- island_tree_02, searsia_lucida, quiver_tree_01 (trees)
- rock_moss_set_01, rock_moss_set_02, boulder_01 (rocks)
- shrub_01, tree_stump_01 (bushes/stumps)
- grass_medium_01, fern_02 (ground cover)
Import via com.unity.cloud.gltfast; re-shaded at runtime with custom double-sided matte shaders
(Assets/Shaders/MatteDS.shader, MatteCutoutDS.shader) to match the game's flat-light pipeline.

## Stylized forest candidates (Ahmed 2026-12-02: rejected the Poly Haven realistic look; wants a nicer-looking stylized forest)
REJECTED: the Poly Haven set above (Ahmed: "لا غيرها تحسها مش حلوة. مش لازم واقعية شكلا"). GLBs kept out of builds (Assets/DisabledModels_NatureReal).
- Stylized Nature MegaKit [Standard] by Quaternius (https://quaternius.itch.io/stylized-nature-megakit) — CC0 1.0
  (License_Standard.txt in pack). 68 free models; we use 23 FBX (trees, rocks, bushes, grass, flowers, mushroom)
  under Assets/Resources/Models/NatureMega/ with the pack's own PNG textures (colored _C variants for the green look,
  white tint-mask bases for the autumn variant). Imported via Unity's native FBX importer.
- Kenney Nature Kit (kenney.nl) — CC0, downloaded and REJECTED by us: it is a 2D isometric PNG kit, no 3D models.

## Stylized forest candidates (Ahmed 2026-12-02: rejected the Poly Haven realistic look; wants a nicer-looking stylized forest)
REJECTED: the Poly Haven set above (Ahmed: "لا غيرها تحسها مش حلوة. مش لازم واقعية شكلا"). GLBs kept out of builds (Assets/DisabledModels_NatureReal).
- Stylized Nature MegaKit [Standard] by Quaternius (https://quaternius.itch.io/stylized-nature-megakit) — CC0 1.0
  (License_Standard.txt in pack). 68 free models; we use 23 FBX (trees, rocks, bushes, grass, flowers, mushroom)
  under Assets/Resources/Models/NatureMega/ with the pack's own PNG textures (colored _C variants for the green look,
  white tint-mask bases for the autumn variant). Imported via Unity's native FBX importer.
- Kenney Nature Kit (kenney.nl) — CC0, downloaded and REJECTED by us: it is a 2D isometric PNG kit, no 3D models.
