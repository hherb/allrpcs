# Time to read and talk

## Owner-accepted closure, 1 January 2027 (Sydney)

The owner requested “Update the disease pause roadmap item and ledger to record the owner-accepted closure”.
This closes the Phase 1 hold for dialogue, reading and inventory decisions, including overlapping
views and resumption without catch-up. It does not close the separate owner playthrough to an ending.

[PR #512](https://github.com/hherb/allrpcs/pull/512) reached main through
[PR #511](https://github.com/hherb/allrpcs/pull/511) at
[`028f1f55`](https://github.com/hherb/allrpcs/commit/028f1f559c053e9b68e244ebac7603227f363999).
The merged tree matched the tested [PR #512 head](https://github.com/hherb/allrpcs/commit/1145672636dac2cf7ad5c53f280680ed51a630c2)
exactly. All four [post-merge checks](https://github.com/hherb/allrpcs/actions/runs/53063451425) passed.

A clean checkout of that head passed all 219 local quality stages without retries, including
6,193 .NET tests. Godot reported 387 passes; all three quarantine-listed checks also passed.
The separate disposable stage-transition check confirmed that the hold still worked at Wasting:
with Final Decline due, closing dialogue left the witness list protected. Closing the last reader
allowed exactly one transition. This additional check was not part of the registered suite.

## What waits

Main watches the actual visibility of dialogue, journal, map, Sera's encounter and notebook,
the laundry tally, Kit's conversation, the route summary and both witness reading views.
The always-available witness review button is not a reading view. The last view to close releases
the hold, including when a load dismisses an encounter. There is no saved pause flag.

The command panel indicates the hold and tells players how to let an absent Healer return.
Independent travel keeps its partial step and consumes no held frames. Automatic follow, patient
testimony, disease and ending evaluation, sabotage scheduling and background decision resolution
wait. Only processing owners suspended by the hold are re-enabled. No tree pause or time scaling.

The patient still worsens after three meaningful advancing events, not a wall-clock interval.
Dialogue participation, speech, text entry and requests to examine or collect herbs keep working.
An explicit action can record an event; the patient is evaluated when the final view closes.
The notebook decision is the current sustained inventory interaction. Taking, giving, using or
preparing ingredients is an explicit transaction, not a second open inventory screen. An unfinished
recipe, proximity prompt, persistent Orin status line, settings or GUI focus alone cannot latch a hold.

## Reproduce

From the repository root, after restore and Godot import:

```sh
set -e
dotnet build --no-restore
. scripts/smoke-lib.sh
export ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
run_check 1200 ALLRPCS_EXPLORATION_READING_PAUSE_CHECK=1 godot --fixed-fps 60 --headless --path game
smoke_summary
```

The registered Main check passed locally with stakes explicitly enabled and an in-memory restore.
It drives Sera's inventory choice, the tally, Kit, dialogue, map and journal. It switches the actual
witness list, comparison and route layers directly to test overlap without inventing testimony.
Across 420 fixed frames in dialogue the errand clock stayed unchanged. Two explicit events produced
one opportunity after release; the third reached the disease threshold while reading. The patient
remained in deep sleep until the final view closed, then reached wasting once. Settings alone let
the clock advance. The controlled examination and conversation Main checks also passed, including
a reply while the requested examination was under way. These are fixtures, not live-provider results.
