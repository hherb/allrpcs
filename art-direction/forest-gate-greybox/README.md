# Forest gate greybox cleanup (#494)

The two dark-green `ApproachBoundary` strokes and the yellow `ClosedForestPathOpening` polygon
around the closed forest gate now draw nothing (`self_modulate` alpha 0). They stay `Visible`, so
older checks keep their meaning, and their collision and navigation are unchanged. This works the
same way as the gate line in PR #493.

![Seeker away from the gate](captures/forest-gate-seeker-away.png)
![Seeker at the gate](captures/forest-gate-seeker-at-gate.png)

Compare with the frozen [forest-gate-art captures](../forest-gate-art/captures/).

- `scripts/check-forest-gate-greybox.gd` passes with this change and fails on the previous `Main.tscn`.
- These checks pass unchanged: the closed-forest-path, runtime terrain ground, background-route state
  and navigation smokes, plus `scripts/check-forest-gate-art.gd`.
- `scripts/capture-forest-gate-greybox.gd` writes these captures. It needs a renderer.

This is out of scope here: the accepted dirt path leaves the clearing slightly west of the gate opening.
