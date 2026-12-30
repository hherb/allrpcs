# The last load

Optional opening encounter, 29 December 2026. Orin's son has disappeared.
His account is testimony, not an authoritative disease explanation. The player
can follow a thread caught on the bank or a repair on the wagon strap first.
Returning after either clue changes Orin's response; bringing both changes
what he is prepared to admit. The formal patient consultation still takes
precedence as soon as the patient has testified.

## Reproduce

From a built checkout, without a live provider or player save:

```sh
set -e
. scripts/smoke-lib.sh
export ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
for lead in stream wagon; do
    run_check 120 ALLRPCS_OPENING_REGION_SAGE_CONSULTATION_INPUT_CHECK=1 \
        ALLRPCS_LAST_LOAD="$lead" godot --headless --path game
done
```

Both orders passed on Godot 4.6.3 .NET on Apple Silicon. The tests place the
Seeker at the relevant anchors, use the actual visit, map and search handlers
and restore a current in-memory snapshot after the first lead. They check
range, map reports before visits, repeated testimony, encounter text and
separation from formal consultation. They do not establish walking usability
or human playtest acceptance.

The first runs exposed two bugs: a restored wagon lookup compared ID instances,
and the restored map no longer recognised the live Seeker. The lookup now
uses ID equality within the exact active perception. The journal and map
rebind to the live owner only after validating IDs. No schema change.

The focused suite passed 15 launches, including the original consultation,
recovery, map, journal, discovery, Save/Continue and ending checks. Some
launches reported an ObjectDB cleanup warning on exit.

## Redwick

The owner asked to “Add a second village location Orin can point the Seeker toward”.
The east road connects the square to Redwick market. A lane returns southwest to the
Healer's Garden. The village uses the unmodified approved cottage, stall and fence
exports from the structures batch. The travel projection extends the original
eleven-site scenario for visits without changing its historical approval hash.

The two additional Main checks walk the Seeker east and back with gameplay inputs,
probe the garden lane with navigation and swept collision, and check Orin's new
reply without completing the formal consultation. One follows directions and reloads
at market; the other discovers the stall without opening the map or meeting Orin.
Both passed. After sourcing the smoke library and setting the two exports above:

```sh
for lead in redwick explore; do
    run_check 600 ALLRPCS_OPENING_REGION_SAGE_CONSULTATION_INPUT_CHECK=1 \
        ALLRPCS_LAST_LOAD="$lead" godot --fixed-fps 60 --headless --path game
done
```

For landscape-only captures run `godot --path game --script ../scripts/capture-redwick.gd`
with a renderer. This hides interface layers and frames the two views under `artifacts/redwick/`.

## Closure, 30 December 2026 (Sydney)

[PR #503](https://github.com/hherb/allrpcs/pull/503) merged into main at
`13960af769304209c5378c9c89d9a0ca1d11879c` on 2026-12-29 at 23:47:39 UTC.
Its tree matched reviewed head `7630fe3ce94e5c36351b2e2efacff8b04dc60999`.
The review found no blocking issues. All four [hosted jobs](https://github.com/hherb/allrpcs/actions/runs/52521145538)
and 219 local stages passed without local retries. The Godot suite reported 382
passes plus three existing quarantines, which also passed. Both clue orders and
both Redwick approaches passed. The garden lane was checked with pathfinding and
swept collision, not a human playthrough. Orin's account and the Redwick extension
are closed together. The independent owner playthrough remains separate.
