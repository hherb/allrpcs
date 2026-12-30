# The sixth shirt: Kit's account

30 December 2026, Sydney. The owner requested the laundry red water account
as the next slice. The basket and open parchment are unmodified copies of
`containers-01.png` and `scrolls-03.png` from the approved objects batch.
They appear inside the existing laundry cutaway without changing collision,
the building, routes or Orin's stream lead.

## What the Seeker learns

The wash tally charges Nell for a spoiled shirt. On the back, Kit says the
water ran red at the laundry steps at the first bell and that Kit already
paid. Sera dates red water at the ford to noon. The times refer to different
places; neither account proves what made Nell ill.

Focused search inside the laundry opens the front. Putting it back unread
leaves no entry. Turning it over copies the written account under Observations,
not heard speech or disease evidence. The slip stays in the basket. Its stable
observation ID prevents duplicates on reread and after restoration.
The comparison mentions noon only after the notebook was returned or kept.
If still undecided, the slip points to Redwick without revealing the page.

## Checks

The solution passed 6,191 tests. The Main check passed with the laundry first
and the market first, including blocked access through walls, focus, dismissal,
both notebook owners, the visible journal, restoration while reading and
rereading. It uses in-memory JSON, not real player files. The independent
Sera and patient ending checks also passed. Some Godot launches reported
an ObjectDB cleanup warning on exit. These are not human playthrough results.

From the repository root:

```sh
set -e
dotnet build game
. scripts/smoke-lib.sh
export ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
run_check 240 ALLRPCS_LAUNDRY_ACCOUNT_CHECK=1 godot --headless --path game
run_check 180 ALLRPCS_SERA_NOTEBOOK_CHECK=1 godot --headless --path game
run_check 900 ALLRPCS_SLICE_STAKES_CHECK=1 godot --headless --path game res://SliceStakesEndingFlowCheck.tscn
```

With a renderer, use `godot --path game --script ../scripts/capture-laundry.gd`
with the same exports. The camera frames the Main cutaway and hides unrelated
HUD layers for the basket, front and reverse under `artifacts/laundry/`.
