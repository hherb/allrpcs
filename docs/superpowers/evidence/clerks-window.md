# The clerk’s window at Redwick

2 January 2027, Sydney. [Bleach Green](https://github.com/hherb/allrpcs/pull/523)
left Kit wondering who took the thicker half of the tally from the wage
clerk’s drawer. The Seeker can now ask the clerk himself.

## Play the exchange

1. Follow the east road from the square. At the first house in Redwick,
   just west of the stall, press F or your search binding at **Wage Window**.
   Ask Bram why he charged Nell. You can also visit with the evidence
   already in hand. Arriving or looking at the book does not speak for you.
2. Follow the north turn between the houses to Bleach Green. Inspect the
   mending basket and the drying rack in either order. Follow the path
   west around the water and ask Kit about the split tally.
3. Return to the window. **Who took the other half?** requires both
   observations and Kit’s own explanation. The paper wash tally, a visit
   to the green or the wage-book decision with Orin cannot substitute.
4. Hear Bram’s account and read his claim. Preview either destination.
   A sealed claim waits for Nell to wake. A public claim lets other
   workers read her name and the deduction now. Neither names the payer.
5. Choose **Go back** to compare, **Decide later** or Escape to defer,
   or explicitly seal or post the claim. Leave is the default on each
   screen. Use mouse clicks or Left/Right and Enter. Only posting pins
   the sheet to the shutter.

Bram’s words go into Testimony. Once confirmed, the Seeker’s copy in
Observations records the chosen destination. A claim is not a refund.
The encounter changes neither the earlier witness decision nor the
clinical state, existing character art, navigation, inventory or save
schema. Bram speaks from inside the building; he has no new actor model.

## Reproduce

After building and importing the Godot project:

```sh
set -e
. scripts/smoke-lib.sh
export ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
run_check 2600 ALLRPCS_CLERKS_WINDOW_CHECK=1 godot --fixed-fps 60 --headless --path game
smoke_summary
```

The Main check sends viewport clicks from spawn to the window, both
objects, Kit and back, with the Healer waiting. It checks hidden actions,
Kit’s prerequisite, the reading hold, keyboard and mouse, backing out,
repeated Enter, single-copy testimony and observations, both destinations,
public notice visibility and restores before asking, during preview and
after signing. Application tests cover missing or unrelated evidence,
unheard, whispered and misattributed testimony, invalid choices and
attempts to overwrite a filed claim.

Build, changed-file formatting, 6,220 .NET tests, ledger history and 15
continuation probes passed. Ten focused Godot checks passed: this window,
Bleach Green, both Kit checks, Nell’s wages, both Sera checks, the reading
pause and both Redwick routes. Some launches logged ObjectDB warnings on
exit. The 1280 × 720 review image uses staged positions, synthetic focus
and a review camera with unrelated overlays hidden, not a human playtest.
