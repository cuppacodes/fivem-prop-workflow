# Ped animations (ycd clip dictionaries): read Rockstar's, build yours, see them in seconds

Rockstar's way is the default here too. Dump the stock clip that does what you want and copy its structure before
inventing one.

## Read a vanilla clip dictionary

`scripts/ycd_dump.ps1 -Match cellphone -Out <dir> -Gta <Legacy GTA V folder>` writes every `.ycd` whose name contains the text as CodeWalker XML
(`YcdXml.GetXml`; the Legacy install, the game's keys come from its exe). It needs only CodeWalker.Core.dll from a
release download, no .NET SDK: it looks under Downloads, or pass `-CodeWalker <folder>`. The XML has `<Clips>` (what the game plays by name) and `<Animations>` (the raw tracks).
Keep the dumps out of repos.

What a stock clip is made of (read from `cellphone@.ycd`, 2026-12-14):

- A **clip** (`Type AnimationList`) lists one or more **animations** with a start and end time each, and has **Tags**:
  timed events (start and end phase 0..1).
- The phone clips use **two layered animations**: an arm one (right clavicle, upper arm, forearm, hand, `PH_R_Hand`, and
  also `Spine3`, `Neck`, `Head`) and a finger-only one (the 15 right-hand finger bones, rotation only), so the pose of
  the hand can change without redoing the arm. Two-handed ones add the left fingers.
- **The prop is not animated.** No clip has a track for a phone model. The phone appears through an `object` tag
  (create / release flags on the tag) at a phase, attached to `PH_R_Hand`. Hand IK tags (a `left` / `right` boolean
  pair) cover the phases where the hand is held to the prop.
- **Tracks:** 1 = bone rotation, 0 = bone translation (only a few bones), 5 / 6 = mover translation / rotation, plus a
  few numbered ones on the root (33, 134, 137-140) every stock clip carries.
- **First person has its own clips** (`cellphone@first_person`): the head is left alone there, so the view does not nod.
  A clip that tips the head tips the first-person camera too.
- Bone tags are the skeleton's own (`PH_R_Hand` 28422, `SKEL_R_Hand` 57005, `SKEL_Head` 31086, `SKEL_Neck_1` 39317,
  `SKEL_Spine3` 24818, `SKEL_R_Clavicle` 10706, fingers `SKEL_R_Finger00` 58866 ...).

An animation of only arms, with the clavicle and the head left at rest, looks wrong at once: the head stares ahead, the
shoulder stays put while the hand reaches. Key the clavicle (follow the hand part of the way), the neck and the head
(turn toward what the hands hold, about 60% of the angle; the eyes do the rest).

## Build a clip dictionary

Blender + Sollumz (it imports and exports YCD as CodeWalker XML; its docs pages for YCD are still to-do): armature with
the ped skeleton, one action per clip, bone rotations keyed (quaternion), the clip's frame range and rate set, export to
`<name>.ycd.xml`. Convert with `mapscan xml2bin <name>.ycd.xml <name>.ycd` from the
[prop workflow](../SKILL.md). Put the binary in `stream_enhanced/` for Enhanced. After changing a streamed clip,
quit the game and rejoin.

Play it with `TaskPlayAnim` (flags: 1 loop, 16 upper body only, 32 the player keeps control, 2 hold the last frame; 49
= loop + upper body + control). Phase of a playing clip: `GetEntityAnimCurrentTime` (0..1), length
`GetEntityAnimTotalTime` (ms).

### A full-body clip from code (no armature; 12 clips built this way, 2026-12-19)

Pose by numbers, solve in numpy, write the CodeWalker XML yourself, convert it with `mapscan xml2bin`, then export the binary back to XML
in CodeWalker and compare the tracks.

- The male and female freemode skeletons are the same from neck to toe: one clip set fits both.
- The skeleton file has the ped facing -y (root turned 180 degrees). Clips have it facing +y: turn the root back before
  you solve, but skin the preview mesh with the file's own bind.
- Tracks a stock full-body clip has: rotation on every `SKEL_`, `IK_` and `PH_..Hand` bone, translation on `SKEL_ROOT`,
  `IK_` and `PH_..Hand`, mover 5 = (0, 0, 1) and 6 = identity, 134 and 137-140 = 0. `RB_` and `MH_` bones have none: the
  game drives them.
- **A still rotation (`StaticQuaternion`) is stored without w, and w comes back positive.** Write every track with w >= 0 on
  its first frame or those bones point the wrong way, with no error. Keep the sign steady between frames as well.
- Pin feet or hands with two-bone IK to the same target in every clip. The game blends joint angles, not positions, so
  blend the local rotations at a quarter, half and three quarters offline and measure the slip (18 mm was the worst here).
- Left and right are mirrored, so some turns change sign: fingers close on local -z on the left hand and +z on the right,
  forearm twist (local x) flips too, both thumbs turn the same way. The rest pose is already a half curled, relaxed hand:
  add 0 to 11 degrees a joint, not 30. Check by posing both arms alike and comparing mirrored bone positions.
- Give loops one shared length and one shared sway, and start each at the same phase (the 8th argument of `TaskPlayAnim`):
  the change from one to the next then shows no jump.
- Check which bones a borrowed clip really moves. A sports "idle" turned out to move one arm only; the legs were GTA's
  normal standing idle, which is why they kept trying to turn and slide.
- `SetEntityAnimSpeed` is local. A pose frozen with it can look different to other players; a clip that just plays does not
  depend on it.

## See it without a game cycle

- **Offline:** render seven phases of the clip from three sides in Blender Workbench. Save each PNG with a
  distinct name starting with `view_`. Make a contact sheet with `scripts/sheet.py` from `review-gate` (if installed).
  Use orange skin, a grey prop and blue screens so intersections show.
- **In game, exact:** freeze the clip at a phase and photograph it. `ctl.sh animt <phase>` (fivem-local-harness;
  `SetEntityAnimSpeed` 0 then `SetEntityAnimCurrentTime`) works on any clip; [film.sh](../../fivem-local-harness/film.sh) steps it and joins the screenshots
  into one sheet. A resource that drives the clip itself needs its own scrub so linked parts follow the clip's sync window.
- The game and Blender disagree about: how the shirt sleeve and the arm mesh meet at the shoulder (the open end of
  the arm shows when the shoulder does not follow the hand), the real head IK (the ped's own look-at adds on top of the
  clip), and the camera. Look in the game before calling a clip right.
