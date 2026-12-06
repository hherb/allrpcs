# Ending-screen #458 review — 2026-12-06

PR: [#495](https://github.com/hherb/allrpcs/pull/495), branch `codex/ending-screen-458`.
Reviewed implementation: `fb1f741de985114ee506c374f59906917e083aaf`.

## Finding and correction

The new `TogglesAllowed` launch guard used `LaunchChoiceOpenFor`, which includes both
StartPanel and the customization form. That unintentionally blocked the established
map/journal open and close routes during customization. Fourteen of the twenty existing
modal-recovery cases failed in hosted CI. Locally, `map-custom-custom-active` reproduced
`Overlapping modals failed to suspend` before the correction.

The guard now checks StartPanel specifically. Controls, title and ending containment remain;
customization can again overlap reading views, with each modal retaining its own suspension.
No test expectations or historical validators were changed. The existing failing tests pin
this correction; the Main ending check retains the Enter-on-Continue title regression.

## Validation

- `dotnet format Allrpcs.sln --no-restore --verify-no-changes`: passed.
- `dotnet build Allrpcs.sln --no-restore --disable-build-servers --maxcpucount:1 --verbosity:minimal`:
  passed, zero warnings/errors.
- All 6,188 xUnit tests passed, none skipped: Architecture 42, Domain 2,899,
  Application 1,613, Infrastructure 1,634.
- All twenty existing map/journal modal-recovery launches passed: both opening/closing
  orders, active/suspended baselines, and successful restoration cases.
- Nine other affected Godot launches passed: Main ending input/reload/in-session restore,
  stakes/completion, fresh customization, remembered customization, save/Continue relaunch,
  save/load input, customization menu, and Space hold in headless/unavailable modes.
- Continuation checker and its fifteen regression probes/history self-test passed.

The standard `dotnet test` invocation could not create its MSBuild socket under this session's
sandbox. A temporary bridge used the installed xUnit 2.4.5 `AssemblyRunner.WithoutAppDomain`
to discover and execute the same four built test assemblies directly, resolving dependencies
from each output directory. The bridge ran beside those assemblies so the architecture tests
retained their normal repository-root lookup. No test source or expectations changed.
On an unrestricted host the standard reproduction remains `dotnet test Allrpcs.sln --no-build
--no-restore`. Godot used `--log-file /tmp/...` because its normal user log location is not
writable in this session. Space fixtures disabled both local speech-config paths as in
`quality.py`; no physical microphone was opened.

## Handoff

The original hosted smoke run has a separate native shutdown failure after the sickhouse
assertions pass. It is not a passing full CI result. Creating a follow-up issue was initially rejected
by automatic approval review. The owner subsequently authorized opening allrpcs issues;
[issue #496](https://github.com/hherb/allrpcs/issues/496) now records the native failure.
The [standing grant](2026-12-06-issue-publication-authority.json) is retained. No retry rule
was broadened, and accepted art/evidence remains unchanged.

The final code review found no further blocker within #458. Review-branch publication is
covered by the standing owner grant. Local `.git/index.lock` creation is denied by the
sandbox, so publication uses the connected GitHub Git-data API; local HEAD stays at
`fb1f741d` with the reviewed changes in the working tree. Check the remote PR head before
resuming; do not recommit or repeat this correction merely because local HEAD is older.
Owner acceptance/merge, the fresh-profile Ollama playthrough and deferred physical checks
remain outstanding. No merge or release is claimed.
