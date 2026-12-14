# Ped animations (ycd clip dictionaries): read Rockstar's, build yours, see them in seconds

Rockstar's way is the default here too. Dump the stock clip that does what you want and copy its structure before
inventing one.

## Read a vanilla clip dictionary

`scripts/ycd_dump.ps1 -Match cellphone -Out <dir>` writes every `.ycd` whose name contains the text as CodeWalker XML
(`YcdXml.GetXml`; the legacy GTA V install, the game's keys come from its exe). It needs only CodeWalker.Core.dll from a
release download, no .NET SDK. The XML has `<Clips>` (what the game plays by name) and `<Animations>` (the raw tracks).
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
`<name>.ycd.xml`, then CodeWalker's `XmlMeta.GetYcdData` makes the binary (the whip_phone `tools/prop/ycd_to_bin.ps1`
is a 15-line example). The binary goes in `stream_enhanced/` (Enhanced); a changed streamed clip needs a full game quit
and rejoin, not a resource restart.

Play it with `TaskPlayAnim` (flags: 1 loop, 16 upper body only, 32 the player keeps control, 2 hold the last frame; 49
= loop + upper body + control). Phase of a playing clip: `GetEntityAnimCurrentTime` (0..1), length
`GetEntityAnimTotalTime` (ms).

## See it without a game cycle

- **Offline, seconds:** render the clip's frames from three sides in Blender's Workbench and join them in a grid:
  whip_phone's `tools/prop/sheet.py <clip|all> [frames] [size]` (renderer `contact_sheet.py`). One clip, 7 frames,
  3 sides, about 4 s. Skin orange, the prop grey, screens blue so a finger through glass shows.
- **In game, exact:** freeze the clip at a phase and photograph it. `ctl.sh animt <phase>` (fivem-local-harness;
  `SetEntityAnimSpeed` 0 then `SetEntityAnimCurrentTime`) works on any clip; `film.sh` steps it and joins the screenshots
  into one sheet. A resource that drives the clip itself needs its own scrub (whip_phone: `/phoneprop scrub <clip> <phase>`,
  which also puts the lid where the clip's sync window says).
- The game and Blender disagree about: how the shirt sleeve and the arm mesh meet at the shoulder (the open end of
  the arm shows when the shoulder does not follow the hand), the real head IK (the ped's own look-at adds on top of the
  clip), and the camera. Look in the game before calling a clip right.
