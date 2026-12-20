# Building a model from code: method and audits

Recipes for any scripted GTA model build (prop, vehicle, interior piece) in Blender + Sollumz. Each audit is a headless
Blender script over the built model that prints clusters (5–10 cm cells) you can rank and look at. Run every one on a
known-bad build once to prove it catches the bug, then keep it clean. Vehicles add their own audits in
`fivem-vehicle-workflow`, `references/build-audits.md`.

## Build layout

- **Stages:** import or generate the source → generated parts → rig, materials and LODs → Sollumz export → gen8
  binaries → gen9 → copy into the resource. Keep a fast path (geometry only, no export) for geometry work.
- **Two blends:** a *model* blend with ordinary Principled materials for previews, and an *export* blend with Sollumz
  shaders, which render pink. Preview the model blend; check LODs and culling on the export one.
- **Preview switches** worth having as environment variables: hide parts, a lens, one-off cameras
  (`name:camera xyz:target xyz`), open moving parts on their hinges, cull back faces, swap every model for one LOD.
- **Pick tool:** for pixel (x, y) of a render, ray-cast the same camera into the same blend and print object, material,
  face, position and normal. Skip hidden parts and collision objects (a plain `scene.ray_cast` hits them). Use the
  blend that made the render: an export blend may be scaled.
- **Log what matters:** echo tagged lines and anything with WARNING; write the full log to a file and grep it for
  `Traceback`. The build's exit status is the truth: verification that runs after a failed build reports old outputs.
- **Verify the export:** models per LOD and their triangle counts, geometries per model (≤ 127 on Enhanced), stray
  geometry (read the whole list; a keyword grep drops plain lines), every texture the model names exists in its ytd,
  file memory per generation (16 MiB warning).

## Audits

| Audit | How | Typical finds |
|---|---|---|
| See-through | GTA culls back faces; Blender previews don't. Cast rays from inside and from a ring round the model. Count back-face hits, ranked by the ones whose ray then escapes without meeting a front face (real holes). | Normals flipped by a "point away from centroid" fix on arches or anything seen from inside; boxes seen through an open side; slots between strips |
| Trace a hole | Cast the ray from the audit point to the cell and list every hit along it (step 1e-4 past each), then grid-probe the spot with straight rays. | Flanges tapered to nothing; edge-on fins at panel gaps |
| Z-fighting | Same-facing faces of different parts, parallel (< ~0.8°) and within ~0.05 mm, seen from 2 m out along their normal. GTA's reversed-Z depth resolves ~0.1 mm, so only ~0 offsets matter. | A part sized to a constant another part also uses; a flat part placed by one sample on a curve (drape it: bisect every 2 cm, shift each vertex to the surface); solid cylinder end discs on insert discs (use hollow sleeves) |
| Stacked overlays | Parts that can be fitted together (dirt, scrapes, prints, seals, lamp lenses): check every pair that can be on one model at once, for each variant, same-facing faces within 0.2 mm. Keep a table of layer heights, at least 0.25 mm apart, and pick a new layer's height from it. Skip faces that another part covers. Run it at every LOD: each step has its own heights and its own thinned surface. After thinning, also sample from above that nothing sank under what it should cover. | A layer copied from a surface that runs on under another part (wood under a grip pad) leaves a hidden second sheet just above that part: cut the covered area out of the copy first. Moving one layer off a clash puts it level with the next one: check all pairs again |
| Floating parts | Loose islands with no other island's face within a tolerance (3–8 mm) and not buried behind the nearest one. | Pieces placed against the wrong surface, pipes short of their ends |
| Poke-out | Rays at the outer surfaces from outside; list first hits on materials that should be inside. | Parts swept along a wall by sparse samples (chords cut corners where the wall steps) |
| Texel density | Per material, faces under median density / factor. | Smeared box-UV patches |
| Faceting | Corner normals equal to the face normal under a glossy material. Census non-smooth edges per material, bucketed by dihedral and by 10 cm cell. | Smoothing-group splits from an imported source: clear same-material sharp edges under ~15° before auto-smooth |
| Reflections | Zebra render: mirror material under a striped sky. | Kinks at triangle edges. Normal-smoothing passes made sparse panels worse (domes, steps): keep shade-by-angle plus weighted normals |
| LOD pairs | Render LOD n and n+1 side by side at the switch distance, from a three-quarter view, at the target screen density (a 105 mm lens ≈ a crop of a 4K screen at 54° FOV). | Faceted panels, polygonal round parts |
| Vertex splits | Per model and LOD, what splits GPU vertices: hard normals vs UV seams. | Seams on materials with detail normal maps can't be welded |

## Shading

- Faceting under gloss: see the audit; clear false sharp edges, then smooth by angle.
- Face-area weighted normals on curves give blotchy highlights (each vertex's biggest face wins). Area-weight flat
  fans (faces within ~1° of the fan's plain normal), angle-weight curves.
- Per-face material assignment on triangles leaves a sawtooth edge: bisect along the wanted line first, then assign by
  face centre.
- A dark strip under an overhang in previews is the sun's shadow, not normals: probe corner normals before chasing it.

## Hidden-face strip

Removing faces nobody can see shrinks the file and helps the decimator. Delete a face only if it is buried (median free
path under ~6 cm) **and** hidden from a few hundred viewpoints plus a few hundred escape rays per sample. Scale samples
with area, because a big panel may show only a strip. Skip anything that moves or spins. Deleting faces can push
Blender's custom normals out of range, so restore the faces round any vertex whose kept normal would turn by more than
~0.5°. Check by diffing culled renders before and after; a diff where the pick tool hits the same face is only shadow
or AO from the removed faces.

## LODs

- Tag detail faces with a tier attribute when you make them. Decimate each tier on its own: detail goes hard at
  MEDIUM and disappears from LOW.
- Every level the model should draw at needs a mesh: a model with no mesh at a level is not drawn at that range.
- At low levels keep only the outside-visible shell: mark faces seen from outside by ray test, plus a 1–2.5 cm margin
  that closes gaps; the margin eats a tiny budget, so shrink it at the lowest level.
- Fold low levels onto a few materials (vanilla draws 4–6 shaders on far LODs).
- Area-weighted normals on every decimated LOD: smooth normals ripple reflections across big decimated triangles.
- Inner copies of panels (an offset skin for the inside view) decimate apart from their outer skin and poke through
  it. Keep them on the top level only, or rebuild them per LOD as flipped coincident copies; culling stops the pair
  z-fighting.
- Source-side savings before LODs: planar dissolve; decimate matte materials (~0.75) while pinning glossy ones;
  simplify swept profiles (seals, channels) with Douglas–Peucker. LOD ratios are of that thinned source.
- Thin surfaces stacked 1-2 mm apart (a pad on a deck) sink into each other when each is decimated on its own: cap their
  error well under the gap (0.4 mm for 1.5 mm), everything else may move more.
- A very low LOD from a dense model: per-part decimation shatters. Join, drop tiny islands, solidify ~3 cm inward,
  voxel remesh ~2.5 cm, keep outside faces, pick each face's material by a ray from outside, majority-filter, decimate
  uniformly, then copy UVs and colours from the nearest source face of the same material.

## File size

A drawable is mostly vertex buffers: bytes per vertex depend on the shader's layout (position, normal, colour, UVs,
tangent, and weights when skinned; ~60 B for a vehicle layout) plus 6 B per triangle of index. Vertices split at hard
edges and UV seams. Embedded textures count too: share a ytd instead.

## Reuse and structure

- Reuse Rockstar's parts where they fit (a vanilla model's piece cut from its XML dump keeps UVs, normals, colours and
  shader params).
- Keep reusable parts (props, fittings, a pipe router) in their own module or repo, built at the origin in their own
  frame and placed by the caller, never copied in. Prove a refactor changed nothing by building old and new in one
  session and matching faces by centre and normal.
- Pipes and hoses are routed, not hand-drawn: A* over a lazy ~2 cm free-space grid, then string pulling, biggest runs
  first. Failures should say whether an end has no free cell (it faces a wall: add an elbow point) or there is no way
  through (it is in a closed pocket).

## Gotchas

- Ray-cast against a BVH of the world-space model; object-local BVHs give bogus hits.
- Builders that create scene objects must return every object they make; replaced list entries leave leftovers that
  break the export (vertex groups with no bone).
- A new bmesh layer frees face references: create layers before collecting faces.
- Any material name the export doesn't map should be an error, not silently a default shader.
- A face attribute marking a region must survive later merges: limit dissolves to faces agreeing on every int layer.
