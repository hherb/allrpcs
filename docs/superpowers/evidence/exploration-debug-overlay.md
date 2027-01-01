# Exploration debug overlay

## Closure, 1 January 2027 (Sydney)

The owner requested “Merge PR #514 after reviewing the exploration debug overlay, then continue with the next slice”.
[PR #514](https://github.com/hherb/allrpcs/pull/514) merged into the branch for
[PR #513](https://github.com/hherb/allrpcs/pull/513) at
[`0e8ee50c`](https://github.com/hherb/allrpcs/commit/0e8ee50c2f9021485e37bf820969f279a4ded9dc).
The merge tree matched tested head `a0fe5b0b`. The initial scene-order defect was fixed;
the unchanged channel and woodland checks passed. All 219 local stages passed without retries,
with 6,193 .NET tests, 388 Godot passes and all three quarantine-listed checks passing.
All four [hosted checks](https://github.com/hherb/allrpcs/actions/runs/53121735384) passed.
This closes the overlay, not the separate owner playthrough.

## Controls

In a debug build, start playing
and press **F3** to toggle the lower-right panel. It starts hidden, stops updating when hidden
and is not added to release Main. No shortcut or visibility preference is saved.

## Reading the panel

- **Position:** The Seeker's global X and Y coordinates in pixels, to one decimal place.
- **Region:** The current environmental region key. As with the regional audio, the nearest
  original anchor wins, with equal distances resolved by ordinal location ID.
- **Nearest:** The closest named travel anchor, including Redwick. This is a distance hint,
  not a map visit or a new environmental assignment.
- **Target:** The accepted click route's final world point. A blocked click, cancellation,
  manual takeover or arrival leaves no active target.
- **Time event:** The ID of the last event that advanced qualitative time, not the last logged
  event or the elapsed errand clock. The initial non-advancing event leaves this field empty
  of events. Both this field and Target display `none` when absent.

The panel ignores pointer input and cannot take focus. A remapped plain F3 belongs to
the player action, even if bound while the panel is open. Modifier combinations and
keyboard repeats do not toggle diagnostics.

## Main check

After restore, build and Godot import, run from the repository root:

```sh
set -e
. scripts/smoke-lib.sh
export ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
run_check 600 ALLRPCS_EXPLORATION_DEBUG_OVERLAY_CHECK=1 godot --fixed-fps 60 --headless --path game
smoke_summary
```

The registered check passed locally. It opened and closed the panel with the Save button
focused, rejected a blocked click, then walked from Village Square (`village-shelter`) to
Village Edge (`waterway`). Hiding and reopening the readout during travel preserved the
route and world time. Arrival and right-click cancellation cleared the target. An explicit
event and the Healer's independent errand updated the event field. An in-memory F3 remap
then operated the Healer command instead of the panel.

Separate rendered Main captures at 1280×720 and 1920×1080 showed the live destination
on the north-bank approach and the path toward the laundry. The panel stayed 16 pixels
from the right and bottom edges in both views. These are automated checks, not a human
playthrough.
