# Bleach Green and the split tally

2 January 2027, Sydney. After [Vale’s road book](https://github.com/hherb/allrpcs/pull/522),
the play-first priority is another way across the valley. The north bank
was a dead end past Kit. It now leads around the head of the water to a
drying ground and down between the houses to the Redwick road.

## Walk the loop

1. Go west from the square, then north over the stream bridge. Turn east
   at Kit and follow the bank around the water. Or take the east road out
   of the square and turn north at the sign before Redwick. Both paths
   lead to Bleach Green, a new verified map location.
2. At the green, approach the drying rack on the west or the mending
   basket beside the stone trough on the east. Press F (or your search
   binding). The other object has its own prompt. Examine both in either
   order, or leave and return later. The wood stays where you found it.
3. Take the bank path back to Kit. Ask about **The split tally** to hear
   what he put in Nell’s collar and why the second half troubles him.
   The Seeker can walk away without asking. Both inspections appear in
   Observations. Only Kit’s spoken answer goes into Testimony.

The account does not tell us who moved the tally. It does not cancel
the wage deduction, share the Seeker’s decision about Orin’s witness,
complete the old laundry account or establish a cause of illness.

## Boundaries

The trail uses one centreline for the path texture, collision perimeter
and the inset click-to-walk grid. No shortcut crosses the pond. Travel
adds a thirteenth site at (2672, 352) and links it to the stream and
Redwick. Its projection validates 288 pixels of landmark separation, so
the green’s 140-pixel visit radius falls below half that spacing. The
original eleven scenario landmarks, their projection, the channel and
the source art are unchanged. No save schema or inventory change.

## Reproduce

After building and importing the Godot project:

```sh
set -e
. scripts/smoke-lib.sh
export ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
run_check 3200 ALLRPCS_BLEACH_GREEN_CHECK=1 godot --fixed-fps 60 --headless --path game
smoke_summary
```

The Main check uses viewport clicks from spawn with the Healer waiting.
It checks both travel directions, rejection of a water click, actual
map visits without opening the map, both clue orders, a second look at
one piece, the reading hold, leaving silently, a hidden topic, the
optional answer and in-memory restores with one piece, both and the
recorded reply. The staged review images use a separate camera, synthetic
focus and hidden overlays. They are not a human playtest.

The build, changed-file formatting, 6,217 .NET tests, the continuation
history and 15 regression probes passed. Thirteen focused Godot checks
passed: the continuous green walk, both Kit checks, click walking, reading
pause, F3, map verification, two Redwick routes, navigation, original
projection, map panel and map open/close. Some runs printed ObjectDB
warnings at shutdown.

The [first full run](https://github.com/hherb/allrpcs/actions/runs/53273367569/job/164979008775)
exposed a walkable patch under the basket at the Healer’s excluded
destination (2800, 300). The trail now approaches the rack from farther
south and the apron stops at the basket’s edge. The unchanged Healer
command check and the green walk both passed after the fix. The latter
now also rejects a ground click on the basket itself.

## Closure, 2 January 2027 (Sydney)

The owner requested review and merge of [PR #523](https://github.com/hherb/allrpcs/pull/523).
Main at `38e5ad66` matches the reviewed tree of `445b4a12`. All 219
[local stages](https://github.com/hherb/allrpcs/pull/523#issuecomment-8304280320)
and all four [PR jobs](https://github.com/hherb/allrpcs/actions/runs/53275693435)
passed. Close the walking loop, map visit, two inspections and Kit’s
optional reply. Kit did not establish who took the clerk’s half.
