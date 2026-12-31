# Click-to-walk and the north-bank approach

31 December 2026, Sydney. After Kit reached main the next open exploration
item was point-and-click movement, conditional on prototype testing. The
owner explicitly chose “Add the short approach” for both keyboard and mouse,
keeping the river, artwork and conversation unchanged. This is a prototype,
not a record of a human playtest or a final retention decision.

## What changed

At the previous main revision, the nearest navigation point to Kit at
(1892, 355) was (1816, 472), about 139.5 pixels away and outside the
north-bank interaction constraint (130 pixels and north of the stream).
The earlier encounter test placed the Seeker at (1790, 398), which was
off the navigation surface. The same point is now navigable. A short spur
from (1696, 400) to (1856, 392) joins the existing path on the grass.
The collision boundary and navigation clearance derive from the same line.
There is no change to the river, crossing, artwork or dialogue code.

An unassigned left button requests a visible world destination using the
camera transform at the time of the press. The prototype allows at most
eight pixels of target snapping. It checks the route with the Seeker's
collision shape before walking and checks each motion during traversal.
Rejected clicks stop the previous route and briefly show a cross. The
normal velocity, animation, collision and footstep pipeline owns motion.
No route is serialized and there is no automatic interaction. A new click
replaces a route; an unassigned right button, manual movement, a reading
panel, loss of focus or a successful restore cancels it.

## Reproduce

```sh
set -e
dotnet build game
. scripts/smoke-lib.sh
export ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
run_check 2400 ALLRPCS_CLICK_WALK_CHECK=1 godot --fixed-fps 60 --headless --path game
smoke_summary
```

The Main fixture drives viewport mouse events, not direct actor placement.
It checks blocked terrain, speed, retargeting, right-click, manual takeover,
an in-memory button remap, focus loss, the journal and in-memory JSON restore.
It walks to Redwick and back, crosses the bridge, reaches Kit, walks to the
laundry, acknowledges the route notification, reads the tally and returns
by keyboard across the grass to ask the wages question. It then walks back
to the bridge. Existing navigation, stream/laundry, boundary, reference gait,
Kit, wash tally and independent ending checks also passed. Some native runs
reported an ObjectDB shutdown warning. No personal save or controls file
was written.

For a rendered example with the same exports, run
`godot --fixed-fps 60 --path game --script ../scripts/capture-click-walk.gd`.
It uses the normal follow camera and hides unrelated HUD layers. It reissues
a synthetic click if the capture window loses focus and writes two frames
under `artifacts/walking/`. The separate automated check verifies cancellation
without reissuing a click.
