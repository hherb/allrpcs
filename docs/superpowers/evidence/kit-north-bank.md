# Kit on the north bank

30 December 2026, Sydney. The owner requested Kit's north-bank conversation.
Kit stands just east of the north end of the bridge. The focused search
binding opens an optional authored exchange within 130 pixels on the north
bank, not on the bridge. No route, collision, ordinary model participant or
treatment condition has been added.

## Conversation

The shirt leads to the basket and the bell gives Kit's reason for placing
the incident at dawn. Only the existing wash tally observation unlocks
“You paid. Why charge Nell?” No conversation, visit, notebook ownership or
inspection of the front alone substitutes for reading the reverse.

The ordinary hearing selector and heard-testimony transition record each
answer once. The written account stays in Observations. The greeting reflects
Kit's prior answers in the current journal, including the exchange about the
clerk. Loading a checkpoint before the discovery removes the question again.
These are witness statements, not a diagnosis. The save format is unchanged.

## Artwork for review

The [new sheet](../../../art-direction/kit-north-bank/source.png) is an original
AI-generated transparent character design using the Sera portrait and idle
figure as style and scale references. The portrait and standing cutouts
are retained as separate 2x PNGs under `art-direction/kit-north-bank/masters/`.
Runtime exports are 256×320 and 128×192 respectively, with a 148-pixel visible
figure. Kit is stationary. No previously accepted artwork, gait or layout
has been modified. This is not a record of owner art acceptance.

## Verification

The zero-warning build and 6,193 .NET tests passed. The Main check uses F,
keyboard navigation and button signals at the two locations, with in-memory
JSON checkpoints. It covers the bridge exclusion, both visit orders, the
unread front, a forced hidden button, duplicate answers, restoring while
talking and rewinding to an earlier save. Separate checks passed for the
tally, Sera and the ending without Kit. Some native launches emitted an
ObjectDB cleanup warning at exit. No human playthrough is inferred.

From the repository root in a debug checkout:

```sh
set -e
dotnet build game
. scripts/smoke-lib.sh
export ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
run_check 300 ALLRPCS_KIT_NORTH_BANK_CHECK=1 godot --headless --path game
run_check 240 ALLRPCS_LAUNDRY_ACCOUNT_CHECK=1 godot --headless --path game
run_check 180 ALLRPCS_SERA_NOTEBOOK_CHECK=1 godot --headless --path game
run_check 900 ALLRPCS_SLICE_STAKES_CHECK=1 godot --headless --path game res://SliceStakesEndingFlowCheck.tscn
```

With the same exports and a renderer, `godot --path game --script ../scripts/capture-kit.gd`
frames the actual Main scene, hides unrelated HUD layers and writes three
images to `artifacts/kit/`. It opens the real tally to reach the wage question.

## Closure, 31 December 2026 (Sydney)

[PR #509](https://github.com/hherb/allrpcs/pull/509) merged at
`37d3f15510fc8dd002d647d6c6c4d6e41688ccc1`. [PR #508](https://github.com/hherb/allrpcs/pull/508)
brought the conversation to main at [`d288caccd4c2ae722d3fbc14ee4f89c5450a754d`](https://github.com/hherb/allrpcs/commit/d288caccd4c2ae722d3fbc14ee4f89c5450a754d).
Both trees matched the reviewed `a6f26441fe8f6a079b0efded4f1ca2ab3ec23499`.
All four [hosted jobs](https://github.com/hherb/allrpcs/actions/runs/52851751394)
passed. The [Godot job](https://github.com/hherb/allrpcs/actions/runs/52851751394/job/163610865207)
reported 385 passes and no failures; all three quarantined checks also passed.
Local quality passed 219 stages; quarantined #439 and #448 failed locally.
Both visit orders, restored testimony and the independent ending passed.
The encounter fixture placed the Seeker at each site. This closes Kit's
conversation, not traversal between sites or a human playthrough.
