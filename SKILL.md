---
name: fivem-prop-workflow
description: Props for FiveM / GTA V Enhanced - find and reuse vanilla props first (bundled CodeWalker.Core tool mapscan - search every archetype by name and size, export game files to XML, find which ytd holds a texture, xml2bin / bin2xml), make a custom prop (ydr / yft, texture dictionary, ytyp archetype, embedded collision, fxmanifest registration), place props in world ymaps or from scripts, remove or hide vanilla props, shaders that work for custom pieces, a build-from-code method with automated model audits (see-through, z-fighting, floating parts, LODs, file size), and a symptom table. Use when making, placing, spawning or removing a prop, dressing an exterior (roof, deck, yard), "prop is invisible / has no collision / floats", or picking vanilla models for an MLO or vehicle build.
---

# FiveM prop workflow

Vehicles and interiors build on this: `fivem-vehicle-workflow`, `fivem-mlo-workflow`. Blender / Sollumz export facts
(texture names, dictionaries, previews, gen9, limits): `blender` skill, `references/gta5-sollumz.md`.

Before you hand back or call a prop done, run the `stop-check` skill (if installed): fix every audit finding and log
error, or list it as open with a reason and who decides.

**Texture sizes: game defaults.** Use the size vanilla uses for the same kind of asset (check a vanilla one first); no cap of our own.

## Vanilla first

Every prop is a vanilla archetype unless nothing vanilla fits; every surface uses a texture from a vanilla txd. Build a
new model or texture only then, and say which and why. GTA ships tens of thousands of props: search before modelling.

**mapscan** (`scripts/mapscan`, a CodeWalker.Core console app) does the searching:

1. Install the .NET 8 SDK, clone `https://github.com/dexyfex/CodeWalker` into `scripts/mapscan/CodeWalker` (or pass
   `-p:CodeWalkerDir=...`), and set `GTA5_DIR` to the GTA V install for the game modes.
2. `dotnet run --project scripts/mapscan -- <outdir> <mode> <args>`. Copy `scripts/` out of any downloads folder
   first, and keep game dumps out of repos (they are Rockstar's data).
   On the user's PC it is already built: run `scripts/mapscan/bin/Release/net8.0/mapscan.exe <outdir> <mode> <args>`
   with `GTA5_DIR=D:\SteamLibrary\steamapps\common\Grand Theft Auto V Enhanced`, the game the user plays. mapscan
   sees `GTA5_Enhanced.exe` there and reads the game in Enhanced (gen9) mode; pointed at a Legacy install it reads
   Legacy. Use Enhanced, so every result exists in the game the build ships to. Don't search the disk for it. Each
   game-mode run loads the whole game and takes minutes, so batch names into one run.

| Mode | Gives |
|---|---|
| `find <substr...>` | every archetype whose name contains a substring: name, bbMin, bbMax, size, txd, drawable dictionary, ytyp. Many substrings in one run (each run loads the whole game). It rewrites `<out>/found.txt` on every run: if a build reads that file for bounding boxes, point `find` at a scratch folder |
| `arch <name...>` | archetype details and the ytyp XML |
| `export <file...>` | a game file (ydr, ydd, yft, ytd, ybn, ymap, ytyp) as CodeWalker XML. `NOT FOUND x.ydr` often means it is a fragment: try `.yft` (parasols, some BBQs, CCTV cameras) |
| `tex <name...>` | which ytd holds a texture, and saves its dds (for previews of props whose textures live in a shared ytd) |
| `texindex` | `tex_index.tsv`: every texture in the game (name, width, height, format, ytd path; ~335k rows), to grep offline for finishes (marble, parquet, brick) instead of loading the game per search; then `tex` the picks and look at them on a contact sheet |
| `near <x> <y> <r>` | vanilla entities near a world point, plus their ymap XML |
| `prefix <p...>` | game files by name prefix, ymap / ytyp as XML |
| `xml2bin` / `bin2xml <in> <out>` | XML ↔ binary by file name; no game needed |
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
it. If the user keeps one, a private `parts-library` skill says where.

| File | Must have |
|---|---|
| `name.ydr` (`.yft` if it breaks or has moving parts) | Origin where it should sit (usually bottom centre, so placement puts the origin on the floor). LOD levels as needed (HIGH, then MEDIUM / LOW for anything seen from afar). Embedded collision (below). ≤ 127 geometries per model on Enhanced. |
| `name.ytd`, or embedded textures | Small single props may embed. A set of props shares one ytd named in each archetype's `textureDictionary` (vanilla cones all use `prop_roadcone`). Reuse vanilla textures where they fit. |
| `name.ytyp` | One archetype per model (table below). In Sollumz: select the drawable, YTYP panel → **Auto-Create From Selected**. It fills name, asset type, `textureDictionary` (when textures are embedded) and `physicsDictionary` (when the drawable has collision); bb and bounding sphere are computed from the model at export. |
| `fxmanifest.lua` | `data_file 'DLC_ITYP_REQUEST' 'stream/name.ytyp'`: the community-standard way to make a streamed prop usable by `CreateObject` and ymaps (FiveM's docs list the type but don't spell this out). `this_is_a_map 'yes'` when the resource streams ymaps (it reloads map storage when the resource starts). Files in `stream/`, gen9 copies in `stream_enhanced/` for Enhanced. |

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

- **Collision:** a Composite bound inside the drawable, as every vanilla drawable prop has. Sollumz leaves composite
  flags empty; apply its flag preset **General (Default)** (Sollumz Tools → Collision Tools → Flag Presets). It is
  exactly what vanilla prop_barrel_02a and prop_roadcone02a carry. A water surface is a separate child with the
  **Water surface** preset (`MAP_RIVER`), as prop_hottub2 does. No flags = everything walks through it. Give each
  collision material a real material type (wood, metal, glass) for sounds, bullet holes and footsteps.
- **Glass:** `glass.sps` as prop_yacht_table_03 uses, plus shoot-through glass collision. Window panes in a
  building use `glass_env.sps` instead (`fivem-mlo-workflow`, Real windows).
- **Other shaders that work for custom pieces:** `water_fountain.sps` (as prop_hottub2, no textures);
  `emissivenight.sps` glows at night only (a multiplier of ~4 keeps a warm colour, 12 blows out to white).
- **Big static geometry** (a deck, a roof extension): author it world-aligned, place the entity at the site origin
  with identity rotation (no quaternion to get wrong). A standalone world-space ybn with map collision flags and room
  ID 0 loads by itself like any static ybn.
- **Memory:** FiveM warns above 16 MiB per streamed file (a community table: blue under 32, yellow under 48, red over
  64 MiB). Big ytds are the usual culprit: shrink textures or split dictionaries.

## Building models from code

Script the build so every change is a rebuild: source → Blender → Sollumz export → binaries → resource, then offline
checks, then one game test. Method, audits (see-through, z-fighting, floating parts, texel density, faceting, LOD
pairs), hidden-face strip, LOD construction, file size and gotchas:
[references/model-audits.md](references/model-audits.md).

## Animations

A prop a ped holds or an emote needs a clip dictionary (ycd). Read Rockstar's first (`scripts/ycd_dump.ps1` dumps any stock
ycd to XML: how the phone clips key the clavicle, neck and head and put the phone in the hand with a tag, not a
track), build yours in Blender + Sollumz, preview in seconds, then check the game: [references/animations.md](references/animations.md).

## Placing props

- **World ymap** `CEntityDef`: archetypeName, position, rotation, lodDist, flags, lodLevel. Rotation is stored
  **inverted** (the conjugate): yaw a is q = (0, 0, −sin(a/2), cos(a/2)). MLO room entities are inverted the same way;
  only the MLO placement (`CMloInstanceDef`) stores its rotation as is (CodeWalker `YmapFile.cs`).
- **`scaleXY` / `scaleZ` do nothing on movable props** (archetype flag 0x20000 set, e.g. `prop_log_01`, many rocks): the
  game draws them full size, while previews show them scaled. Read the flag before scaling; if it is set, pick another
  model or ship a resized copy. Static plants and rocks without the flag do scale.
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
  collision ybn (and its `hi@` twin) and occluders too: `fivem-mlo-workflow`, Inside a vanilla building.

## Replacing a whole block (new ground that meets the vanilla roads)

- Don't join new ground to the old ground's vertices or to road heights sampled half a metre out: kerbs and barriers put
  that up to 0.8 m off. Take the old ground's outline, step it every metre, and snap each point to the surviving
  road/terrain meshes with `BVHTree.find_nearest`; then snap midpoints again for corners. Check the line between points
  the same way (under 3 cm almost everywhere on a 750 m edge).
- Lay the site out in shapely: node all linework once, `polygonize`, `constrained_delaunay_triangles`, one height
  function per vertex. Assert: triangle area equals the outline's area, and every edge used once lies on the outline.
  Those two pass even when zones leak into each other: never filter out tiny line pieces after noding (it opens the
  kerb lines), and assert that no road triangle wider than the kerb face changes height.
- Objects standing on the block go, but keep road pieces (`*_rd_*`, their origin can sit inside the block) and anything
  within about 0.7 m of the edge (streetlights on the road barrier). Look at where each stair and ramp lands: a road
  barrier in front of it is invisible in a plan.
- **Two resources streaming the same file:** the client uses the copy from the resource whose NAME is later
  in the alphabet. Start order and restarts don't change it (tested on Enhanced). Put merged copies in a small resource of
  their own named `zz_...`.
  To see which copy a client really uses: `%LOCALAPPDATA%/FiveM for GTAV Enhanced/servercache/*/<hash>/files.json` lists
  each resource's files; a listed file that never appears on disk there was never used.
- **Hiding a far model:** `lodDist` 1 is not enough, the parent's `childLodDist` overrides it and the model still draws.
  Also scale the entity to 0.001. Don't delete it: `parentIndex` in other ymaps counts on its place in the list.
- **Is the old tree or prop really gone?** `GetClosestObjectOfType` / `DoesObjectOfTypeExistAtCoords` miss map trees. Stand
  within a few metres and shoot a short ray through each trunk, with some trees you know are there as the control.
- **Light on your own models:** the game gives faces that look down about a quarter of the ambient light. Don't darken
  undersides again in the vertex colour (R = natural ambient, G = artificial, B = glow, 255 on emissive faces), or a
  leaning wall goes near black in shade. `emissivenight` starts late at night; for dusk or a lit lobby by day use `emissive`.
- **A lit wall behind glass, day and night:** one `emissive` strength has to serve both. Around 7 worked for a pale wall
  (3 is dull at midday, 12 and up burns out at night). To pick one, split the wall into strips with different
  `emissiveMultiplier` values and shoot it at 12:00, 20:00 and 23:00 in one run. Don't point its normals up to catch
  daylight: it goes blotchy and stops taking light from nearby lamps.
- **Tinting a DXT texture** by scaling its block colours makes green or pink patches: red and blue have 32 steps, green 64.
  For greys, work out one brightness per colour and set all three channels from it.
- Preview what the game will show: measure pixels of a known texture in a game shot, divide by the texture, and light the
  Blender preview with those sky levels. Measure up close, distance haze adds blue.
- Audit the exported models for faces in the same plane facing the same way (under 6 mm apart): they flicker. Check them
- A curved wall built from straight pieces needs shared (mitred) corners: pieces that each end square leave cracks of millimetres at every bend, seen up close as thin dashed lines. And before reporting a fault found in the files, check that a player can see it: faces behind another model don't count.
  **all placed together**, not one model at a time: an exterior's doorstep lay in the interior floor's plane, which no
  per-model check sees. Don't nudge surfaces apart: cut the hidden part out of the lower one (keep 1 mm under the edge), then
  shoot rays at every old face to prove no hole opened. Far copies need more: 9 cm between layers shown past 120 m.
- Lights baked in a model that make small bright pools with black between them: `FalloffExponent` is too high for floor light (32 to 256 is Rockstar's lamp look). 6 with a 28 to 60 m `Falloff` and a wide outer cone runs the pools together; raise the spot a little, not the intensity. For an open area with no lamp posts, put soft wide spots high on the building (cone 60, inner 5, intensity 4 from 22 m up), aimed short of the far edge, or the near edge of the cone shows as a line.
- **Hot spots on tinted metal under your own spotlights:** set light flag bit 13 (8192, no specular) on those lights.
- **The walking map (ynv) has to be rebuilt too**, or peds walk through the new building and stop at old walls.
  `mapscan export "navmesh[x][y].ynv"` and `xml2bin` handle it (same file in both editions). Rules that held:
  - Patches outside the site keep their index: neighbour tiles refer to them by number. Reuse the freed numbers for yours.
  - A patch may not cross a 150 m tile line. Unlinked edge = `16383:16383` with edge flags `1:0, 1:1`.
  - Flags: pavement `4 0 33`, road `0 0 2`, other flat ground `0 0 1`, grass `0 0 0`. One-way links are normal in vanilla.
  - Find obstacles in the real collision, but judge **stairs against their own slope**: against the ground beside them every
    riser looks like a wall and the whole flight is closed off.
  - A link into the next tile needs edge flags `0:N, 0:4` (every one of 1,897 in the game's files) and its patch flag 4 in the
    third number. `N` is twice the quarter metres from the edge's first corner to the nearest wall, 31 quarters at most.
  - Don't cut holes for bollards and lamp posts: a row of them closes the way. Peds step round.
  - "Every place is connected" proves little, since a stair's foot also connects by the street. Assert a way *straight along* each
    stair and ramp, and look at a drawn map of the patches.
- **Traffic paths (ynd):** cars drive ~2.7 m right of the line between two nodes and round the corners off. Check that offset
  line against walls in both directions; a wall end 3.7 m from the node line still caught every car on the way out.
- **Test on foot and by AI, not only by pictures:** walk each stair both ways, send a ped by `TaskFollowNavMeshToCoord`, drive
  a car in *and out* with `TaskVehicleDriveToCoordLongrange`, climb the stage. A 0.4 m wall across the top of a stair, a stage
  with no steps and a blocked car park exit all looked fine in every render.
  `TaskFollowNavMeshToCoord` **teleports the ped to the goal at its timeout**: one jump of more than 3 m in the track is a fail.
- **If the collision build drops small triangles, shoot rays down on every stair tread afterwards.** A filter meant for window
  bars took the treads off a stage stair: it looked right and nobody could climb it.
- **Run every AI test on an untouched street too.** `TaskFollowNavMeshToCoord` leaves 4 of 12 NPCs standing at a corner downtown
  on Rockstar's own map, so one that stops at a corner proves nothing. A route far longer than the straight way
  (`GetNavmeshRouteDistanceRemaining`) does: that is a broken link.
- **Own doors** (19 Dec 2026, files read from the game, not yet swung in game): archetype `flags` 604110848 and `specialAttribute` 7 = swing, 5 = garage (tilts up, zero point in the middle of the leaf),
  8 = slides sideways, 10 = slides up. Collision must be a Composite of `Box` children, never a triangle net (that one can't move). Zero point at the hinge.
- **Cutting an opening into a finished building:** inside an interior the game doesn't draw the outside model, so the roof seen from a hall must be an object of the interior. Interiors also stop
  drawing far away: keep the old fake window wall as a LOD parent with a tiny child, so it shows only past the child's `lodDist`. Prove "same from outside" by drawing both file sets in
  software with back faces culled and comparing pixels (example: arena `hall_opening/check_views.py`, 10 views in 10 s).
- Alchemist can crash (exit 0xC0000374) on a whole folder whose files each convert fine: convert one at a time.
- **Emptying an interior's ymap does not remove its collision.** The game loads the interior's own ybn (`v_stadium.ybn` and `hi@v_stadium.ybn`
  for the old arena) by itself, invisible. Ship empty copies of both. After any removal, sweep the whole site in game with capsules at
  body height and compare with your own collision: every picture looked right while peds stopped at things nobody could see.
  Same for old **trees**: their trunks (capsules) and bushes are baked into the area's road ybn files (`sp1_rd_1.ybn`, `hi@sp1_rd_0.ybn`...),
  not into the tree. Export those ybn files and take out the pieces inside the site; bark and leaf are materials 54, 50 and 52.
  Editing a vanilla ybn has two silent traps. **Alchemist** writes a 0-byte file, and still exits 0 even with `--fail-on-error`, when a
  Box is a hair off square (`BOUND_GEOM_BOX_NOT_RECTANGULAR`; many of Rockstar's are): write boxes as 12 triangles and check for empty
  output. An empty ybn falls back to the vanilla one, so the game looks almost right. **CodeWalker** takes the box from the polygons still
  in use but measures corners from `GeometryCenter`, so after removing pieces far corners get cut off by metres: drop unused vertices,
  renumber, and put the centre in the middle of the rest. Always read the final file back (`bin2xml`) and compare every polygon's place.
- **ynv tiles replaced by a DLC** (`ContentFlags` has `Unknown8, Unknown16`) are joined to older neighbours again at load, only through
  two-corner connector patches: own patch -> connector (`0:0, 0:4`), connector -> neighbour (`0:0, 0:4`) and -> own patch (`0:0, 0:0`). Without them peds
  walked up a stair over that tile line but never down.
- **Parked-car generators** don't spawn from a ymap that also holds far (LOD) models; in the ordinary props ymap they do.
- **Swinging gate from a vanilla leaf:** check how the door system moves it before you build on it. `prop_facgate_08` has its
  pivot at the hinge and the door flag, yet the game SLIDES it. Keep it locked there, freeze it, and turn it yourself with
  `SetEntityHeading` + `SetEntityCoordsNoOffset` each frame (it turns round its middle otherwise), stopping for anyone in the way.
  For the lock on WHIP: create both leaves with `CreateDoor`, then call `LinkDoors(first, second)`. `linkedDoorId` on create
  links one way only, so a press on the first leaf moves it alone.
- **Search the server's scripts for positions inside the site** (configs, not only maps): an NPC or shop ends up inside the new walls.
- Headless renders: pass Blender an absolute output path. A relative one can save to the drive root.

## Symptoms → causes

| In game | Usual cause |
|---|---|
| Prop invisible, or `CreateObject` returns 0 | ytyp not registered (`DLC_ITYP_REQUEST`), archetype name ≠ ydr name, gen8 file only on Enhanced, `lodDist` 0, or the same archetype name in two resources. |
| Pops out too close, or vanishes at some angles | `lodDist` too small; wrong bb or bounding sphere in the ytyp (re-export so Sollumz recomputes them); or no lower LOD, so it disappears past HIGH's range. |
| Pieces attached to a hidden prop vanish too | `SetEntityVisible(parent, false)` hides everything already attached to it. Hide the parent first, then `SetEntityVisible(piece, true)` on each piece, again every time you re-hide it. A test that only counts the pieces passes while nobody can see them: check `IsEntityVisible` and look at a picture. |
| Invisible but still solid | Drawable failed to load (oversized or wrong-generation file) while the collision did. |
| No collision | Composite flags empty, or the bound isn't inside the drawable. |
| Knocked over or moves when it shouldn't | **Dynamic** archetype flag set. Clear it, or `FreezeEntityPosition` script-spawned props. |
| Floats or sinks | Origin not at the base, or bbMin.z ignored by the placement maths. |
| White / untextured | Texture name not in the archetype's `textureDictionary` ytd (the name comes from `image.filepath`, `gta5-sollumz.md`). |
| Faces backwards | World-entity rotation not inverted, or the "front" guessed from the name. |
| Vanilla prop still there after removal | Another copy of the ymap (DLC / patchday, or another resource on the server) or its LOD ymap still streams it. |
| A scripted door snaps to heading 0 when unlocked, then stays open | The bound's angular inertia is 0,0,0. `szio`'s `try_load_asset()` on a binary .ydr reads it as None and `save_asset()` writes zeros. After any szio edit of a door, copy the 12 inertia bytes back from the original or save from the XML, and compare them. |
| Crash on Enhanced near it | > 127 geometries or too many materials in one model, or a gen8 file in `stream_enhanced/`. |
