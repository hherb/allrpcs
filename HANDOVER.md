# Allrpcs Handover

Read [AGENTS.md](AGENTS.md), [CONTINUATION.json](CONTINUATION.json) and the named remaining
roadmap item, then run `python3 scripts/check-continuation.py`. Direct owner instructions
and terminal acceptance take precedence. Preserve every persistent closure.

## Current checkpoint

The owner accepted the five-site [building group](art-direction/buildings-gameplay-integration/README.md),
closed the [sickhouse bed/patient slice](art-direction/sickhouse-patient-bed/README.md) and, after merging
PR #478, closed the [Healer/Sage art slice](art-direction/healer-sage-runtime/README.md) on 2026-10-29
([acceptance](art-direction/healer-sage-runtime/owner-acceptance.json)). Still open from it: the Sage's walk
on the reference gait ([#480](https://github.com/hherb/allrpcs/issues/480), deferred) and the
untriggered Healer inspect gesture ([#481](https://github.com/hherb/allrpcs/issues/481)). The
[depth-order slice](art-direction/character-depth-order/README.md) (#479, #477) merged as PR #482 and was closed
on 2026-10-30 ([acceptance](art-direction/character-depth-order/owner-acceptance.json)). The owner is replacing
greybox markers one at a time: the stone marker tablet (PR #483), herb patch sprigs (PR #484) and wagon clue
broken strap (PR #485) merged and were closed ([stone](art-direction/stone-marker-art/owner-acceptance.json),
[herb](art-direction/herb-patch-art/owner-acceptance.json), [wagon](art-direction/wagon-clue-art/owner-acceptance.json)). The #486 smoke flake fix merged as PR #487 and was closed on
2026-10-31 ([acceptance](docs/superpowers/evidence/2026-10-31-ci-flake-486-owner-acceptance.json)). The #476
shutdown guard (PR #488), #467 save backup (PR #489), #462 Seeker reference gait (PR #490) and the Healer half of
#480 (PR #492) merged and were closed ([Healer acceptance](docs/superpowers/evidence/2026-11-07-healer-reference-gait-480-owner-acceptance.json));
the Sage half of #480 is deferred (the Sage never walks), and pinning the Seeker's accepted frames at HEAD is #491.
The approved [Forest gate](art-direction/forest-gate-art/README.md) merged as PR #493. Gate approach
presentation (#494), the water cask and exit markers are separate scopes.

The ending-screen correction (#458) is owner-merged as [PR #495](https://github.com/hherb/allrpcs/pull/495)
on 2026-12-06. Final PR CI passed all four jobs (378 Godot passes, zero failures, three
existing quarantines); retain the [closure](docs/superpowers/evidence/2026-12-06-ending-screen-458-closure.json).
The approved script-shutdown follow-up [PR #498](https://github.com/hherb/allrpcs/pull/498) is implemented
and verified locally and on hosted Linux; owner review/merge remains outstanding
([evidence](docs/superpowers/evidence/2026-12-06-script-shutdown-496-verification.json)).

Phase 3 and Phase 4 implementation items 1–6 are closed on main. The Phase 4 exit full
quality gate passed on 2026-10-23 (218 stages, no retries;
[record](docs/superpowers/evidence/2026-10-23-phase4-exit-quality.json)). The fresh-profile
owner playthrough to an ending on local Ollama remains unfinished
([findings](docs/superpowers/evidence/phase4-owner-playtest.md)); it is deferred while the
owner prioritises fitting existing artwork into gameplay, starting with buildings.
Do not infer playtest acceptance from automated checks. A fresh profile removes both
`user://save-v1.json` and `user://seeker-profile-v1.json` (their `.bak` backups do not affect
launch); preserve real user saves.

Live OpenAI #417 capture and the already requested Keychain save result remain
[owner-deferred](docs/superpowers/evidence/2026-10-18-phase3-authority.json). Phase 2 and
#417 remain open; do not repeat the pending question or claim those live results.
Microphone qualification is paused at 3 pass / 5 partial / 7 unperformed; physical controls
are deferred pending hardware and authority, and VoiceOver remains unperformed. Accepted
controls/dialogue, art, audio, speech repairs, privacy and provider disclosures stay closed.
Future walking work uses the [reference gait model](art-direction/reference-gait-model.md).

Standing publication authority: “ALWAYS commit and push when you finish a task.” Retain
[the recorded grant](audio-direction/footstep-runtime-review/publication/authority.json).
It authorizes review-branch publication; no merge or release is authorized here.

Standing issue authority (2026-12-06): “I authorize you to open issues for allrpc.”
This authorizes project-related issues in `hherb/allrpcs`; retain the
[recorded grant](docs/superpowers/evidence/2026-12-06-issue-publication-authority.json).
The previously blocked native shutdown follow-up is [#496](https://github.com/hherb/allrpcs/issues/496).

<!-- active-slice:start -->
## Next bounded slice

**script-shutdown-496 — Cover smoke script launches with explicit shutdown protection** (in_progress).

Roadmap item: - [ ] Fix native shutdown failures after no-deadline script smoke checks pass (#496).

Missing deliverable: Owner review/merge of PR #498. The approved implementation, local and hosted
validation, evidence and review-branch publication are complete.

Owner approved this exact scope on 2026-12-06; authority is recorded in
docs/superpowers/evidence/2026-12-06-script-shutdown-496-authority.json. Implemented and published
in PR #498 on codex/script-shutdown-496. The wrapper retains the debug-only shutdown guard for
script launches independently of frame deadlines. Format/build, all 6,188 standard-runner tests, 55
harness assertions and 25 unchanged script launches (ten sickhouse repetitions) pass locally. Hosted
Linux run 47601782116 on a8381c4d passes all four jobs, including 378 Godot passes, zero failures
and three existing quarantines. Evidence: docs/superpowers/evidence/2026-12-06-script-
shutdown-496-verification.json. Final evidence-only maintenance preserves all five tested
product/harness fingerprints and reuses that CI result. The intermittent crash itself was not
reproduced locally; native probes directly verify the protection gap is closed. On resumption check
PR #498 before doing more work. No additional scope or unchanged-area approval is pending; owner
review/merge remains outstanding. Preserve accepted sickhouse scripts/validators, retry policy and
all deferred work; do not repeat passing product checks for prose alone.

Done when: After the exact new implementation grant, no-deadline script launches explicitly retain
the smoke shutdown guard; numeric deadlines and ordinary gameplay retain their prior behavior;
lifecycle, harness and affected native checks pass; hosted Linux results and limits are recorded;
the bounded review branch is published.

Expected outputs:

- `docs/superpowers/plans/2026-12-06-script-shutdown-496.md`
- `docs/superpowers/evidence/2026-12-06-script-shutdown-496-verification.json`

Boundary: Smoke-only lifetime protection for script launches and its harness/probes. No accepted
art/evidence/validator edits, gameplay scope, retry broadening, deferred human qualification, owner
playthrough, merge or release.
<!-- active-slice:end -->

## Verification and local exceptions

After ledger maintenance run `python3 scripts/check-continuation.py --sync`, its checker and
`--self-test`. Speech evidence and reproduction: [reply playback](speech-direction/dialogue-integration/verification.json) and
[player recognition](speech-direction/player-asr-integration/verification.json) and
[Space gesture](speech-direction/space-hold-to-talk/verification.json).
Runner checks: `python3 quality.py --self-test`. Full quality gate (required for product/CI changes;
slow — hundreds of stages). Exception: under the owner-approved code-health program (decision D2 in
[the plan](docs/superpowers/plans/2026-10-17-code-health-and-playable-slice.md)) the full gate runs
once per phase exit; between phase exits run `dotnet format`/`build`/`test` plus the affected smoke
launches. Reuse completed product evidence for subsequent prose-only planning.

Frozen validators remain unchanged in private historical source trees/indexes, including accepted
dialogue `e7b17575`, controls `1b0cab40` and herb `db298c8f`. Cold checks restore before build/import; cooling seeds its
four accepted UID sidecars. Run Godot on the host, serialize native focus fixtures, and retry only
diagnosed native mutex shutdowns identically. No OS reader setting or broad reader claim is authorized.

The Godot editor rewrite of `game/project.godot` is committed at `a55e9e8d` (`EDITOR_REVISION` in
`quality.py` pins the historical snapshot overlays), so `game/project.godot` may now change normally.
Preserve/exclude `.DS_Store` and concurrent `speech-direction/` work. UID cleanup removes only newly generated sidecars of unchanged tracked
GD sources. The existing C# executable-export limitation remains; no executable release is verified.
