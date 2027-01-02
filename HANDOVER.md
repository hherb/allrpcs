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
presentation (#494) merged as [PR #500](https://github.com/hherb/allrpcs/pull/500) and closed
on 2026-12-29 ([closure](docs/superpowers/evidence/2026-12-29-forest-gate-greybox-494-closure.json)).
The terrain offset, water cask and exit markers are separate scopes. Journey
backup recovery merged as PR #499 and was closed on 2026-12-29
([closure](docs/superpowers/evidence/2026-12-29-journey-backup-recovery-closure.json)).
The [100-save check](docs/superpowers/evidence/journey-long-session.md) closed with PR #502
and reached main in PR #501. [Play first](docs/superpowers/evidence/2026-12-29-play-first.md):
legacy-save testing retired, extended soak left for release. Prioritise dialogue, exploration and story.
Orin's story and Redwick merged in [PR #503](https://github.com/hherb/allrpcs/pull/503)
on 2026-12-30 ([closure](docs/superpowers/evidence/orins-last-load.md)). Both are closed.
[Sera's notebook](docs/superpowers/evidence/encounter-possession.md) is closed:
[PR #505](https://github.com/hherb/allrpcs/pull/505) reached main through
[PR #504](https://github.com/hherb/allrpcs/pull/504) at `cccc0021` on 2026-12-30.
[Kit's wash tally](docs/superpowers/evidence/laundry-red-water-account.md) is closed:
[PR #507](https://github.com/hherb/allrpcs/pull/507) reached main through
[PR #506](https://github.com/hherb/allrpcs/pull/506) at `21ca5020` on 2026-12-30.
[Kit's north-bank conversation](docs/superpowers/evidence/kit-north-bank.md)
closed with [PR #509](https://github.com/hherb/allrpcs/pull/509) reaching main
through [PR #508](https://github.com/hherb/allrpcs/pull/508) at `d288cacc` on 2026-12-31.
[Click-to-walk and the approach to Kit](docs/superpowers/evidence/seeker-click-to-walk.md)
were retained and closed on 2026-12-31 after [PR #510](https://github.com/hherb/allrpcs/pull/510)
merged into main at `e793d696`.
The owner accepted and closed the [disease pause](docs/superpowers/evidence/exploration-reading-pause.md)
on 2027-01-01. [PR #512](https://github.com/hherb/allrpcs/pull/512) reached main through
[PR #511](https://github.com/hherb/allrpcs/pull/511) at `028f1f55`.
The [F3 exploration overlay](docs/superpowers/evidence/exploration-debug-overlay.md) closed
on 2027-01-01 when [PR #514](https://github.com/hherb/allrpcs/pull/514) merged into
[PR #513's branch](https://github.com/hherb/allrpcs/pull/513) at `0e8ee50c`.
The owner accepted and closed [Nell’s wages](docs/superpowers/evidence/nells-wages.md)
on 2027-01-01. [PR #515](https://github.com/hherb/allrpcs/pull/515) reached main with
the overlay through [PR #513](https://github.com/hherb/allrpcs/pull/513) at `767ce5ba`.
The closure record merged in [PR #516](https://github.com/hherb/allrpcs/pull/516) at `f0dd797e`.
[Kit’s return conversation](docs/superpowers/evidence/kit-witness-news.md) closed on 2027-01-02
after the owner merged [PR #517](https://github.com/hherb/allrpcs/pull/517) at `b26c4e3a`.
[First Bell and Noon at Redwick](docs/superpowers/evidence/sera-two-accounts.md) closed on
2027-01-02 when [PR #518](https://github.com/hherb/allrpcs/pull/518) merged at `5000a270`.
The [watch order](docs/superpowers/evidence/square-exclusion-order.md) closed on 2027-01-02
when [PR #519](https://github.com/hherb/allrpcs/pull/519) merged at `7c33ee76`.
[Orin and the loose nail](docs/superpowers/evidence/orin-watch-order.md) closed on 2027-01-02
when [PR #520](https://github.com/hherb/allrpcs/pull/520) merged at `76a3b7e5`.
[Two knots on the shrine road](docs/superpowers/evidence/shrine-two-knots.md) closed on
2027-01-02 when [PR #521](https://github.com/hherb/allrpcs/pull/521) merged at `1c2049a1`.
[Vale’s road book](docs/superpowers/evidence/vale-road-book.md) closed on 2027-01-02
when [PR #522](https://github.com/hherb/allrpcs/pull/522) merged at `0f88d242`.
[Bleach Green and the split tally](docs/superpowers/evidence/bleach-green.md) closed on
2027-01-02 when [PR #523](https://github.com/hherb/allrpcs/pull/523) merged at `38e5ad66`.

The ending-screen correction (#458) is owner-merged as [PR #495](https://github.com/hherb/allrpcs/pull/495)
on 2026-12-06. Final PR CI passed all four jobs (378 Godot passes, zero failures, three
existing quarantines); retain the [closure](docs/superpowers/evidence/2026-12-06-ending-screen-458-closure.json).
The owner merged the script-shutdown follow-up [PR #498](https://github.com/hherb/allrpcs/pull/498)
on 2026-12-06 ([closure](docs/superpowers/evidence/2026-12-28-script-shutdown-496-closure.json)).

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

**clerks-window — The clerk’s window at Redwick** (in_progress).

Roadmap item: - [ ] Question the Redwick wage clerk about the split tally and choose where to leave
Nell’s claim.

Missing deliverable: A clerk who answers from the west window, explains the missing half and offers
a signed wage claim with a private or public destination.

Implemented on play/clerks-window for owner review. Ask about the charge first or bring both
observations and Kit’s testimony. Compare the private and public claim before deciding.

Done when: Reach the window in Main, check both evidence gates, defer or confirm either destination,
and verify the statement, notice and testimony on return and rewind.

Expected outputs:

- `game/ClerksWindowSmokeCheck.cs`
- `docs/superpowers/evidence/clerks-window.md`

Boundary: One authored exchange behind an existing window. No character art promotion, new
navigation, outing Kit, automatic payment, clinical change or save schema change.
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
