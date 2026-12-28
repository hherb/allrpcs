# Journey recovery after a failed Continue

On 2026-12-28 the owner selected “Implement Load backup” for the existing
Continue button after a failed load. This is a new read path, not a change to
the accepted one-generation writer, save format, profile fallback or in-game Load.

## Reproduction and result

On `210f6afc`, three successive saves retained the immediately preceding journey.
Truncating the current disposable document to `{` caused Continue to say
“The save could not be loaded. Choose New game.” Copying the intact backup into
place in the fixture proved that the earlier journey was playable.

The revised start panel instead offers **Load backup** beside **New game**.
The second activation reads the sibling backup through the same strict decoder,
migration and scenario preflight. An invalid or vanished backup leaves the title
open with Continue available. Success reports **BACKUP LOADED**. The player
must save to make the recovered journey current; that save rotates the damaged
primary into the backup slot. Neither a missing primary at startup nor a valid
but unwanted save triggers recovery.

## Native regression

From a built debug checkout, run:

```sh
. scripts/smoke-lib.sh
export ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
run_check 120 ALLRPCS_SAVE_CONTINUE_CHECK=1 godot --headless --path game res://SaveContinueRelaunchCheck.tscn
```

The test requires isolated storage. It checks the actual title controls, keyboard
focus, prompt fit, blocked Save, bad and missing backups, no writes during recovery,
Mara’s position and profile, character memory, continuation data, explicit resave
and normal relaunch. It also covers a corrupt primary without a backup.

On Apple Silicon macOS, Godot 4.6.3 .NET and SDK 8.0.130: format and build passed
with zero build warnings or errors. All 6,188 .NET tests passed with none skipped.
Nine focused native launches passed: save/Continue, document storage, save/load
input, fresh and remembered starts, stakes, ending navigation, ingredients and
hypotheses. Some launches logged Godot cleanup warnings; the hypothesis check
also reported resources in use at exit. The runner self-tests (23) and continuation
probes (15 plus Git history) passed. These checks do not stand in for a human
Ollama playthrough, long-session testing or the full migration matrix.
