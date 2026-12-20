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
  **all placed together**, not one model at a time: an exterior's doorstep lay in the interior floor's plane, which no
  per-model check sees. Don't nudge surfaces apart: cut the hidden part out of the lower one (keep 1 mm under the edge), then
  shoot rays at every old face to prove no hole opened. Far copies need more: 9 cm between layers shown past 120 m.
  Before reporting a fault, check whether a player can see it. Faces behind another model don't count.
- Build curved walls from straight pieces with shared mitred corners. Square ends leave thin cracks at the bends.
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
  software with back faces culled and comparing pixels from the same camera views. The arena comparison script is a project-local example.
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
