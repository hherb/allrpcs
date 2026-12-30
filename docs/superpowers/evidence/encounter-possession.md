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

## Closure, 30 December 2026 (Sydney)

[PR #505](https://github.com/hherb/allrpcs/pull/505) merged into the Redwick
closure branch at `9c61c5482d45a36dc614cf0a0614f3eb6466bd8f`.
[PR #504](https://github.com/hherb/allrpcs/pull/504) brought it to main at
[`cccc00210ab7a2b7b8ce32549ead4a84d807bdb9`](https://github.com/hherb/allrpcs/commit/cccc00210ab7a2b7b8ce32549ead4a84d807bdb9)
at 03:58:18 UTC. Both merge trees matched the reviewed encounter commit
`a50c57f165c53e59ffd6cc8ae99586080d13f75d` exactly.

All four [PR #504 checks](https://github.com/hherb/allrpcs/actions/runs/52673041578)
passed. The [Godot job](https://github.com/hherb/allrpcs/actions/runs/52673041578/job/163008667647)
reported 383 passes, zero failures and three quarantines. The reviewed commit
also passed all 219 local quality stages without retries. The focused rerun
confirmed that reading or deferring leaves the notebook on the counter, either
decision leaves exactly one owner, and each later conversation survives restore.
This closes Sera's notebook encounter, not the separate owner playthrough.
