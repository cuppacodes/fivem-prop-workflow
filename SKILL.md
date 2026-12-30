---
name: fivem-prop-workflow
description: Props for FiveM / GTA V Enhanced - find and reuse vanilla props first (bundled tool mapscan - search every archetype by name and size, export game files to XML, find which ytd holds a texture, xml2bin / bin2xml), make a custom prop (ydr / yft, ytd, ytyp archetype, embedded collision, fxmanifest), place props in world ymaps or from scripts, remove or hide vanilla props, ped animations (ycd) for held props, a build-from-code method with model audits (see-through, z-fighting, floating parts, LODs, file size), and a symptom table. Use when making or spawning a prop, placing or removing one in a manual (non-Rivo) build, picking vanilla models for a vehicle build, converting GTA files with mapscan, or when a prop is invisible, dark at night, has no collision, floats or falls over.
---

# FiveM prop workflow

For personal interiors and exteriors, use `rivo-mlo` (if installed). The team interior workflow is
[fivem-mlo-workflow](https://github.com/cuppacodes/fivem-mlo-workflow). Vehicles use `fivem-vehicle-workflow`.
See the [shared Blender / Sollumz reference](../blender/references/gta5-sollumz.md) for export facts.

Before handback, run `review-gate` (if installed) and record its checks and render paths for review.
Then run `stop-check` (if installed) and resolve or record each audit finding and log error.

**Texture sizes: game defaults.** Use the size vanilla uses for the same kind of asset (check a vanilla one first); no cap of our own.

## Vanilla first

Every prop is a vanilla archetype unless nothing vanilla fits; every surface uses a texture from a vanilla txd. Build a
new model or texture only then, and say which and why. GTA ships tens of thousands of props: search before modelling.

**mapscan** (`scripts/mapscan`, a CodeWalker.Core console app) does the searching:

1. Install the .NET 8 SDK, clone `https://github.com/dexyfex/CodeWalker` into `scripts/mapscan/CodeWalker` (or pass
   `-p:CodeWalkerDir=...`), and set `GTA5_DIR` to the GTA V install for the game modes.
2. `dotnet run --project scripts/mapscan -- <outdir> <mode> <args>`. Copy `scripts/` out of any downloads folder
   first, and keep game dumps out of repos (they are Rockstar's data).
   If it is already built, run `scripts/mapscan/bin/Release/net8.0/mapscan.exe <outdir> <mode> <args>` directly.
   `xml2bin` / `bin2xml` take no `<outdir>`: `mapscan.exe bin2xml <in> <out dir>`. There is no `--help`: the usage is at the top of `Program.cs`.
3. Point `GTA5_DIR` at the GTA V **Enhanced** folder, so every result exists in the game the build ships to (mapscan sees
   `GTA5_Enhanced.exe` and reads gen9; a Legacy folder is read as Legacy). Each game-mode run loads the whole game and
   takes minutes, so batch names into one run.

| Mode | Gives |
|---|---|
| `find <substr...>` | every archetype whose name contains a substring: name, bbMin, bbMax, size, txd, drawable dictionary, ytyp. Many substrings in one run (each run loads the whole game). It rewrites `<out>/found.txt` on every run: if a build reads that file for bounding boxes, point `find` at a scratch folder |
| `arch <name...>` | archetype details and the ytyp XML |
| `export <file...>` | a game file (ydr, ydd, yft, ytd, ybn, ymap, ytyp) as CodeWalker XML. `NOT FOUND x.ydr` often means it is a fragment: try `.yft` (parasols, some BBQs, CCTV cameras) |
| `tex <name...>` | which ytd holds a texture, and saves its dds (for previews of props whose textures live in a shared ytd) |
| `texindex` | `tex_index.tsv`: every texture in the game (name, width, height, format, ytd path; ~335k rows), to grep offline for finishes (marble, parquet, brick) instead of loading the game per search; then `tex` the picks and look at them on a contact sheet |
| `near <x> <y> <r>` | vanilla entities near a world point, plus their ymap XML |
| `prefix <p...>` | game files by name prefix, ymap / ytyp as XML |
| `xml2bin` / `bin2xml <in> <out>` | XML ↔ binary by file name, one file or a folder; no game needed. `xml2bin` on one file wants an output **file** name; a folder there gives "Access denied". `bin2xml` always wants a folder. `bin2xml` reads Legacy and Enhanced files, `xml2bin` writes Legacy |
| `mats` | `materials.txt`: collision material id → name (the `<Type value>` in ybn XML), from the game's materials.dat (MARBLE 14, WOOD_SOLID_POLISHED 72, CERAMIC 81, CARPET_SOLID 97, PLASTER_SOLID 101, GLASS_SHOOT_THROUGH 112) |

Renaming an asset: re-export under the new name, never rename the files (names and hashes are inside). A plain grep can't see a leftover:
RSC7 files are packed. Inflate from byte 16 (`zlib.decompressobj(-15)`) and search for the old text and the joaat of each old name; run the
same search on the old build first, it must find some.

Prefer archetypes from props ytyps (`*_props.ytyp`, `v_*.ytyp`). One from an interior's own ytyp (kitchen islands,
bars) only exists while that ytyp is loaded: list that ytyp as a dependency (`_manifest.ymf` itypDep). A cheap agent can
pick and export candidates; its idea of each prop's "front" needs a render or a game check.

Shops: vanilla has no glass showcase counter (Vangelico's `des_jewel_cab_*` are RayFire destruction objects). Build
the case as a custom piece and fill it with Vangelico's stock, which is ordinary props: `prop_j_disptray_01`-`05`
(0.55 x 0.52 m trays), `prop_j_neck_disp_01`-`03`, `vw_prop_vw_watch_case_01b`. Many retail props are fragments
(guitar racks, amps, flat TVs, laptops): export them as `.yft`.

A prop's name is not what it is: render every new pick before placing it. `v_res_m_sinkunit` ("sink unit", 2.7 m)
is Michael's bathroom vanity with a toilet built in; `prop_tool_box_05` is a "WATER ONLY" cool box;
`prop_cabinet_01` is a filing cabinet, not a locker (`ch_prop_ch_service_locker_01a` is a bank of six);
`ch_prop_ch_security_monitor_01a` hangs from a ceiling pole. Vanilla has no plain domestic kitchen run (its sinks are
bar, fast-food or bathroom pieces), so build one as a custom built-in piece. A fragment's preview that shows cracks
(flat TVs) is its damaged drawable (`DrawableArray`) drawn over the intact one: preview only.

## A custom prop

Keep custom props, your own textures and reusable build tools in a parts library repo of their own, not inside one
resource's build: one standalone module per part, with its frame, material keys, tri budget and a self-check that
builds it, pulled into each build (a submodule at `parts/`), so the next build reuses it. Rockstar's files never go in
it. The `asset-library` skill (if installed) says where to keep reusable assets.

| File | Must have |
|---|---|
| `name.ydr` (`.yft` if it breaks or has moving parts) | Origin where it should sit (usually bottom centre, so placement puts the origin on the floor). LOD levels as needed (HIGH, then MEDIUM / LOW for anything seen from afar). Embedded collision (below). ≤ 127 geometries per model on Enhanced. |
| `name.ytd`, or embedded textures | Small single props may embed. A set of props shares one ytd named in each archetype's `textureDictionary` (vanilla cones all use `prop_roadcone`). Reuse vanilla textures where they fit. |
| `name.ytyp` | One archetype per model (table below). In Sollumz: select the drawable, YTYP panel → **Auto-Create From Selected**. It fills name, asset type, `textureDictionary` (when textures are embedded) and `physicsDictionary` (when the drawable has collision); bb and bounding sphere are computed from the model at export. |
| `fxmanifest.lua` | `data_file 'DLC_ITYP_REQUEST' 'stream/name.ytyp'`: the community-standard way to make a streamed prop usable by `CreateObject` and ymaps (FiveM's docs list the type but don't spell this out). `this_is_a_map 'yes'` when the resource streams ymaps (it reloads map storage when the resource starts). Files in `stream/`, gen9 copies in `stream_enhanced/` for Enhanced. **`mapscan xml2bin` writes Legacy files** (resource version in bytes 4-8 after `RSC7`: ydr 165, ytd 13). Enhanced wants ydr/ydd 159 and ytd 5: with Legacy files the model name is known but nothing ever draws, with no error. Convert every file for `stream_enhanced/` and check those bytes before any game test. One-line check, run in the resource folder: `python -c "import glob,struct;W={'ydr':159,'ydd':159,'ytd':5};[print('LEGACY',f) for f in glob.glob('**/stream_enhanced/**/*.y*',recursive=True) if f[-3:] in W and struct.unpack('<I',open(f,'rb').read(8)[4:])[0]!=W[f[-3:]]]"` (prints nothing when all is well). |

Archetype fields, measured on vanilla props (`mapscan arch`):

| Field | Vanilla |
|---|---|
| `assetType` | `ASSET_TYPE_DRAWABLE` (ydr), `ASSET_TYPE_FRAGMENT` (yft: benches, street lights, CCTV cameras), `ASSET_TYPE_DRAWABLEDICTIONARY` (ydd) |
| `physicsDictionary` | Drawables with collision name one: their own name (`prop_hottub2`) or a shared one (`prop_roadcone`). Fragments: empty. Sollumz's auto-create sets the prop's own name; do that. |
| `lodDist` | 65 (CCTV camera), 80 (yacht table), 100 (cone, barrel), 120 (bench, hot tub, street light). Sollumz defaults to 200. Larger for big props seen from afar. |
| `hdTextureDist` | Mostly 10–30 (Sollumz defaults to 100). Only matters with `+hi` HD texture dictionaries. |
| `flags` | Every vanilla prop has **Use Ambient Scale** (bit 29, 536870912). Movable props add **Dynamic** (bit 17): physics on, can be knocked over. Small props often add **Does Not Provide AI / Player Cover** (bits 22, 23). Doors add **Enable Door Physics** (bit 26). |

Common vanilla flag values (Sollumz `flagN` = bit N−1):

| Value | Flags | Seen on |
|---|---|---|
| 536870912 | Use Ambient Scale | prop_hottub2 (fixed in place) |
| 537001984 | Dynamic + Use Ambient Scale | prop_bench_01a |
| 549584896 | Dynamic + no AI cover + no player cover + Use Ambient Scale | cone, barrel, street light, CCTV camera |
| 604110848 | Dynamic + Enable Door Physics + Use Ambient Scale | swing doors |

- **Collision:** a Composite bound inside the drawable, as every vanilla drawable prop has. The flags of its children
  should be Sollumz's preset **General (Default)**: exactly what vanilla prop_barrel_02a and prop_roadcone02a carry.
  Sollumz 2.9 gives it to bounds made with its own operators (Sollumz Tools → Collisions → Create Bounds, *Default Flag
  Preset*); bounds made by your own script stay empty, so apply it (preset menu in the header of Object Properties →
  Composite Flags). A water surface is a separate child with the
  **Water surface** preset (`MAP_RIVER`), as prop_hottub2 does. No flags = everything walks through it. Give each
  collision material a real material type (wood, metal, glass) for bullet holes and footsteps.
  For [surface and impact sounds](https://github.com/cuppacodes/sound-design/blob/main/references/fivem.md#props-and-interiors), use `sound-design`.
- **Glass:** `glass.sps` as prop_yacht_table_03 uses, plus shoot-through glass collision. Window panes in a
  building use `glass_env.sps` instead (see Rivo MLO for Rivo interiors, [fivem-mlo-workflow](https://github.com/cuppacodes/fivem-mlo-workflow) for manual ones).
- **Other shaders that work for custom pieces:** `water_fountain.sps` (as prop_hottub2, no textures);
  `emissivenight.sps` glows at night only (a multiplier of ~4 keeps a warm colour, 12 blows out to white). Any emissive
  face needs vertex colour blue 255 (Symptoms, *dark at night*).
- **Big static geometry** (a deck, a roof extension): author it world-aligned, place the entity at the site origin
  with identity rotation (no quaternion to get wrong). A standalone world-space ybn with map collision flags and room
  ID 0 loads by itself like any static ybn.
- **Memory:** FiveM warns above 16 MiB per streamed file (a community table: blue under 32, yellow under 48, red over
  64 MiB). For large YTDs, omit unused maps or split the dictionary. Match texture sizes to a vanilla asset of the same kind.

## Building models from code

Script the build so every change is a rebuild: source → Blender → Sollumz export → binaries → resource, then offline
checks, then one game test. Method, audits (see-through, z-fighting, floating parts, texel density, faceting, LOD
pairs), hidden-face strip, LOD construction, file size and gotchas:
[references/model-audits.md](references/model-audits.md).

## Animations

A prop a ped holds or an emote needs a clip dictionary (ycd). Read Rockstar's first (`scripts/ycd_dump.ps1 -Gta <Legacy GTA V folder>`,
not the Enhanced one in `GTA5_DIR`, dumps any stock ycd to XML: how the phone clips key the clavicle, neck and head and put the phone in the hand with a tag, not a
track), build yours in Blender + Sollumz, preview in seconds, then check the game: [references/animations.md](references/animations.md).

## Placing props

- **World ymap** `CEntityDef`: archetypeName, position, rotation, lodDist, flags, lodLevel. Rotation is stored
  **inverted** (the conjugate): yaw a is q = (0, 0, −sin(a/2), cos(a/2)). MLO room entities are inverted the same way;
  only the MLO placement (`CMloInstanceDef`) stores its rotation as is (CodeWalker `YmapFile.cs`).
- **`scaleXY` / `scaleZ` do nothing on movable props** (archetype flag 0x20000 set, e.g. `prop_log_01`, many rocks): the
  game draws them full size, while previews show them scaled. Read the flag before scaling; if it is set, pick another
  model or ship a resized copy. Static plants and rocks without the flag do scale.
- **Never place a grass-batch plant as a single prop** (shader `grass_batch`: 58 stock plants, e.g.
  `h4_prop_grass_tropical_lush_01`, `h4_prop_bush_fern_low_01`, `prop_grass_ca`, all `proc_*` grasses). They belong only
  in a ymap's `GrassInstanceList`. As an entity Enhanced doesn't draw them, and seven tufts were enough to crash the
  client in the graphics driver when the player came back to the map a second time. Check before shipping:
  `py scripts/batch_props.py <mapscan.exe> <folder>`; for a model not in its list, export it and look for
  `<Name>grass_batch</Name>`.
- Vanilla street props near Legion Square: `LODTYPES_DEPTH_ORPHANHD`, `lodDist` -1 (falls back to the archetype's),
  flags **1572864** (Cast Static + Cast Dynamic Shadows) on most, **1572866** (+ Stream Low Priority) on many.
  Copy that for set dressing.
- **From a script:** `RequestModel(hash)` and wait for `HasModelLoaded` (with a timeout), then
  `CreateObject(hash, x, y, z, isNetwork, netMissionEntity, doorFlag)`. It returns 0 on failure. `isNetwork` false =
  only this client sees it. Door models need `doorFlag` true in network mode. Then `PlaceObjectOnGroundProperly`,
  `FreezeEntityPosition(obj, true)` for set dressing, and `SetModelAsNoLongerNeeded(hash)`. If `HasModelLoaded` never
  turns true for a custom prop, its ytyp isn't registered or the name doesn't match.
- **Fish in a small pond:** GTA V Enhanced has no koi, goldfish or small fish prop, and the stock `a_c_fish` ped is
  a 0.6 m sea fish (one spawned dead in an indoor pond). Make a small custom fish prop (no collision) and move it from
  a client script: each frame set its position on an ellipse, its heading along the path plus a small sine wiggle,
  and spawn or delete it at about 60 m.
- **Placement helpers** (do the maths once): bbox centre at a point; back against a wall (use the bbox from `mapscan
  find`, so props with an off-centre origin still sit flush); bottom at floor + lift − bbMin.z. Check no two
  floor-standing props overlap and none blocks a door (keep ~0.8 m clear in front).

## Removing vanilla props

These recipes cover manual map builds. For personal site edits, use `rivo-mlo` (if installed)
or `rivo-gta-terrain` (if installed).

- **Map override:** stream an edited copy of the ymap that holds the entity, under the same name. `mapscan near` lists
  every copy of a ymap in the area (base, patchday and DLC). Override every copy that places the entity: in one build
  only the heist DLC's `hei_*` copy mattered, in another emptying only `hei_*` left the object in place. Also check the LOD / SLOD ymaps: a removed object can still
  show from far away through its LOD entity.
- **An entity with a LOD parent** (`parentIndex` ≥ 0 in its ymap, e.g. an HD prop in `*_long_0`): the parent LOD in the
  parent ymap (`hw1_01` for `hw1_01_long_0`) counts its children in `numChildren`; a parent that has fewer children
  loaded than it says stays drawn up close. Delete the child AND lower that `numChildren` by one in an override of the
  parent ymap (same name, and the `hei_` copy). The parent's combined model keeps the prop, visible from far away only.
- **Script hide:** `CreateModelHide(x, y, z, radius, hash, surviveMapReload)` hides that model in a sphere for this
  client only (network players still see it); undo with `RemoveModelHide`. `CreateModelSwap` swaps one object model for
  another in a sphere (objects only, also local).
- Removing a building's part (to cut a door) means re-streaming its ydr under the vanilla name and stripping the
  collision ybn (and its `hi@` twin) and occluders too: see [fivem-mlo-workflow](https://github.com/cuppacodes/fivem-mlo-workflow) for manual builds.

## Whole-block terrain and MLO exteriors

Use `rivo-gta-terrain` (if installed) for personal terrain and `rivo-mlo` (if installed)
for personal MLO exteriors. For manual replacement builds, see [manual site notes](references/manual-sites.md).

## Symptoms → causes

| In game | Usual cause |
|---|---|
| Client crash in `nvwgf2umx.dll` (read of address 0) on coming back to a map, first visit fine | Grass-batch plants placed as single props (Placing props): run `scripts/batch_props.py`. Same spot every time, about 180 m from the plants; it can skip a pass, so test at least 3 returns. |
| Prop invisible, or `CreateObject` returns 0 | ytyp not registered (`DLC_ITYP_REQUEST`), archetype name ≠ ydr name, gen8 file only on Enhanced, `lodDist` 0, or the same archetype name in two resources. |
| Pops out too close, or vanishes at some angles | `lodDist` too small; wrong bb or bounding sphere in the ytyp (re-export so Sollumz recomputes them); or no lower LOD, so it disappears past HIGH's range. |
| Pieces attached to a hidden prop vanish too | `SetEntityVisible(parent, false)` hides everything already attached to it. Hide the parent first, then `SetEntityVisible(piece, true)` on each piece, again every time you re-hide it. A test that only counts the pieces passes while nobody can see them: check `IsEntityVisible` and look at a picture. |
| Known but never loaded: `IsModelInCdimage` is true, `HasModelLoaded` stays false, no error; clothes, lamps and frame-rate numbers look "tested" though nothing was there | Legacy files (ydr 165, ytd 13) in `stream_enhanced/`, which wants 159 and 5. Run the one-line check under *A custom prop*, convert, and let every test script stop when a model doesn't load. |
| Invisible but still solid | Drawable failed to load (oversized or wrong-generation file) while the collision did. |
| No collision | Composite flags empty, or the bound isn't inside the drawable. |
| Knocked over or moves when it shouldn't | **Dynamic** archetype flag set. Clear it, or `FreezeEntityPosition` script-spawned props. |
| Floats or sinks | Origin not at the base, or bbMin.z ignored by the placement maths. |
| Screen, sign, tube or LED strip fine by day but dark at night, or needs a huge `emissiveMultiplier` | Vertex colour (`Colour0`) **blue is 0** on those faces: the game multiplies an emissive shader's glow by blue / 255. Write 255, as Rockstar's own signs and phones have, on every LOD (seen in game: phone screens, black at midnight, lit after changing only that byte). Lower a multiplier that was raised to compensate: 12 at blue 40 equals about 2 at 255. |
| White / untextured | Texture name not in the archetype's `textureDictionary` ytd (the name comes from `image.filepath`, the [shared Sollumz reference](../blender/references/gta5-sollumz.md)). |
| Faces backwards | World-entity rotation not inverted, or the "front" guessed from the name. |
| Vanilla prop still there after removal | Another copy of the ymap (DLC / patchday, or another resource on the server) or its LOD ymap still streams it. |
| A scripted door snaps to heading 0 when unlocked, then stays open | The bound's angular inertia is 0,0,0. `szio`'s `try_load_asset()` on a binary .ydr reads it as None and `save_asset()` writes zeros. After any szio edit of a door, copy the 12 inertia bytes back from the original or save from the XML, and compare them. |
| Crash on Enhanced near it | > 127 geometries or too many materials in one model, or a gen8 file in `stream_enhanced/`. |
