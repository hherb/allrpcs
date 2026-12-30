# Sera's notebook

30 December 2026. Sera, the existing riverside washer role, is now present at
Redwick's stall. Her sister Nell is ill. The dates in the notebook challenge
Sera's claim about the red water without establishing a cause. Her spoken
account goes to the Seeker's testimony section, not the disease model.

The encounter uses authored lines, not an additional live model participant.
The portrait, two idle frames and field notebook are unchanged exports from
the approved character and object batches. No walk cycle is added.

The counter is the unclaimed state. Examining and deferring do not take the
book. Only the Seeker or Sera can carry it. Ownership in the existing inventory
snapshot determines the later exchange, including after load. No new save format,
real player files or changes to Orin's story are required.

## Reproduce

From a debug checkout:

```sh
set -e
dotnet build game
. scripts/smoke-lib.sh
export ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
run_check 180 ALLRPCS_SERA_NOTEBOOK_CHECK=1 godot --headless --path game
```

The Main check exercises out-of-range rejection, the in-range action, focus,
Enter and Escape, inspection without transfer, deferral, both decisions,
duplicate activation, rereading, journal entries and restored conversations.
It uses in-memory serialization and restoration, not a human playthrough.
The focused scene checks also covered both Redwick visits, Save/Continue, the
remedy flow and the independent ending. Some Godot launches emitted cleanup
warnings at shutdown. The solution tests passed (6,190 tests).

For the two review images, run `godot --path game --script ../scripts/capture-sera.gd`
with a renderer and the environment above. The capture camera frames the
ordinary Main scene and hides unrelated HUD layers.
