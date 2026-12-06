# Script-launch shutdown follow-up #496

## Missing deliverable

An explicit smoke-only shutdown guard for script launches, with native lifecycle evidence
and unchanged failure/retry semantics. This is a new testing-infrastructure scope proposed
after the owner merged ending-screen PR #495. The owner approved this exact scope on 2026-12-06; see
[authority](../evidence/2026-12-06-script-shutdown-496-authority.json).

## Evidence and hypothesis

[Issue #496](https://github.com/hherb/allrpcs/issues/496) records hosted Linux Godot 4.6.3
aborting with `csharp_lang && !csharp_lang->script_bindings.is_empty()` after the sickhouse
check prints PASS. The final [PR run](https://github.com/hherb/allrpcs/actions/runs/47591902688)
passed, including that check; the defect is intermittent and remains unresolved.

`scripts/smoke-godot.sh` invokes the sickhouse check through `run_check -`.
`scripts/smoke-lib.sh` clears `ALLRPCS_CHECK_DEADLINE_FRAMES`, and supplies it only for
numeric deadlines. `game/CheckDeadline.cs` queues itself for deletion when that variable
is absent. Its existing finalizer/no-GC shutdown protection therefore does not cover
this launch. The original #476 verification explicitly records this limitation.
This is a confirmed coverage gap and a candidate explanation, not a reproduced root cause.

## Proposed implementation boundary

1. Give the existing debug-only CheckDeadline autoload a separate explicit smoke-shutdown
   opt-in. Permit that opt-in to retain its shutdown lifecycle without enabling a frame
   deadline. Keep normal gameplay and editor sessions inert when no smoke opt-in exists.
2. Set the opt-in only inside the shared smoke wrapper's launch environment. Preserve
   numeric deadlines, no-deadline script behavior, launch IDs, quarantine accounting,
   nonzero-exit handling and the existing single identical mutex-only retry.
3. Add a disposable native script probe that verifies the guard survives until shutdown,
   and harness regressions for opt-in scoping, deadline independence and the fatal
   script-bindings signature remaining a failure without a retry.
4. Leave the accepted sickhouse script, artwork, validators, hashes and historical
   #476 implementation/acceptance evidence unchanged. Update only the current guard,
   wrapper, their new probes and this follow-up's evidence.

Likely files: `game/CheckDeadline.cs`, `scripts/smoke-lib.sh`,
`scripts/test-smoke-harness.sh`, a new script lifecycle probe and its runner registration
if needed. Any broader gameplay fix or changed failure policy requires a different scope.

## Finite completion condition

- Solution formatting, build, tests and smoke-harness regressions pass.
- The native no-deadline probe proves guard lifetime; normal and numeric-deadline
  probes still behave as before. Assertions also prove the wrapper does not leak opt-in
  state and the #496 fatal signature still fails immediately.
- The unchanged sickhouse launch and affected script-launch checks exit cleanly. Record
  the exact host/runtime, command, repetition count and all outcomes; bounded repetition
  supplements the lifecycle proof and cannot alone establish that an intermittent fault
  is fixed. Observe hosted Linux CI on the published branch.
- Publish the bounded correction and an honest evidence record for review. Keep the
  issue open if the original failure persists or the available evidence is insufficient.

The owner approved implementation of this exact scope.
The fresh-profile Ollama playthrough, physical sessions and accepted art remain deferred.

Implementation is complete in [PR #498](https://github.com/hherb/allrpcs/pull/498);
local and hosted Linux results are recorded in the [verification](../evidence/2026-12-06-script-shutdown-496-verification.json).
Owner review/merge remains outstanding. No further implementation-scope decision is pending.
