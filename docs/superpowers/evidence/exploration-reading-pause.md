# Time to read and talk

On 2027-01-01 the owner requested the disease pause slice and the reading and dialogue hold.
This implements the open Phase 1 exploration item. It is not an acceptance record or a human playtest.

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
