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
