# Journey continuity across 100 saves

Passed 2026-12-29 on Apple Silicon macOS, Godot 4.6.3 .NET. From the repository root:

```sh
dotnet build game
sh scripts/check-long-journey.sh
```

The wrapper creates a private temporary directory and removes it on exit. Both launches
require smoke storage. The first creates a new Forester through the title flow and uses
the ingredient fixture's scripted Healer, one ineffective treatment, herb examination,
collection and handoff. No player files or external models are needed.

After fixture placement, the Seeker alternated left and right with movement actions,
travelling 4,398.045 pixels in total. Each of 100 cycles required displacement, opened
and closed the map, pressed Save and compared the primary with the live canonical JSON
before the next frame. The first save had no backup. All 99 replacements retained the
exact preceding document. Each primary differed from its predecessor.

A second Godot process received only the final save and remembered profile. The entire
canonical snapshot matched immediately after Continue, including both positions, the
Forester profile, one treatment, the field lens, moonwort leaves and five world events.
The current time event was `healer-collected-herb-patch`. Continue did not rewrite the save.

An initial comparison delayed until two frames after Continue flagged the continuation
section. Comparing at both points showed the Healer's x coordinate changing from
2370.0554 to 2370.002 after restoration. The Seeker remained at (2257.924, 1010).
The test requires exact equality at load and checks all sections except the moving
Healer's position again two frames later. Godot reported an ObjectDB instance leak at
shutdown; the run exited 0. The ordinary ingredient remedy flow also passed separately.

This is a repeated-save exercise with one cold relaunch, not a multi-hour soak,
100 relaunches, a live Ollama playthrough or schema migration coverage.
