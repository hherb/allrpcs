# Two knots on the shrine road

2 January 2027, Sydney. The owner requested the next slice after
[Orin and the loose nail](https://github.com/hherb/allrpcs/pull/520).
This optional exploration encounter connects Redwick to the shrine road.

## Play the route

1. From the square take the southwest road. At the fork turn northwest
   toward the old shrine, not southeast toward the wagon. On the bridge
   just below the shrine, look for a wicker basket trailing red cord.
   Use F or the current search binding to read the tag.
2. The carter wants to know if his father got his message. Before the
   clinical consultation, speak to Orin with K, visit Redwick market and
   bring back the two-knot message. Choose the wagon topic if the watch
   order or wages panel opens. If you visited Redwick first, hear Orin’s
   introduction and then ask again. The explanation gives a bridge lead.
3. The tag and Orin’s explanation work in either order. Only after both
   can the Seeker tie a knot. Leave is always the default. Click or use
   Left and Enter to tie the first knot. Undo it, leave or press Escape to
   let it slip. A deliberate second knot leaves the answer.
4. Check the two knots on the bridge and both entries in Observations.
   The signal remains on return and after loading. Nothing says the carter
   has already seen it. The watch order remains in effect.

The basket uses the existing artwork and road surface at (632, 548).
It does not change shrine access, navigation, terrain or the inscription.
The shared Redwick reply preserves the original wording. No inventory,
treatment or save schema changes are required.

## Reproduce

After building and importing the Godot project:

```sh
set -e
. scripts/smoke-lib.sh
export ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
run_check 1800 ALLRPCS_SHRINE_SIGNAL_CHECK=1 godot --fixed-fps 60 --headless --path game
smoke_summary
```

The Main check uses real viewport clicks from spawn to the basket with the
Healer waiting. The later market and square visits use test positioning.
It checks both discovery orders, hidden activation, the lead, keyboard and
mouse, the reading hold, undo, repeated Enter, a save with a loose knot,
the completed signal, deduplication and rewinds. Application tests reject
unheard, whispered, altered or wrongly attributed explanations.

Build, changed-file formatting, 6,211 .NET tests and seven focused Godot
checks passed: the signal, Orin, the watch order, reading pause, click
walking and both Redwick round trips. Some runs printed ObjectDB warnings
on exit. The 1280 × 720 preview used a review camera, synthetic focus and
hidden unrelated overlays. It is not a human playtest.

## Closure, 2 January 2027 (Sydney)

The owner requested review and merge of [PR #521](https://github.com/hherb/allrpcs/pull/521).
Main at `1c2049a1` matches the tested tree of `c8771d60`. The
[verification record](https://github.com/hherb/allrpcs/pull/521#issuecomment-8297961208)
and [PR checks](https://github.com/hherb/allrpcs/actions/runs/53236830386)
cover 219 local stages, 6,211 .NET tests, 394 Godot passes and three passing
quarantined cases. Close the basket, the reversible first knot and the
completed signal. No delivery or reunion is implied.
