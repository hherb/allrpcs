# Nell’s wages

## Owner-accepted closure, 1 January 2027 (Sydney)

The owner requested “Start the Nell's Wages closure and record it in the ledger”.
This closes the optional exchange with Orin: name Kit, keep his name out or defer.
Orin remembers the chosen witness across visits and saves. The closure does not
mean Nell has been repaid or that the player has told Kit what happened.

[PR #515](https://github.com/hherb/allrpcs/pull/515) merged into the branch for
[PR #513](https://github.com/hherb/allrpcs/pull/513) at
[`f255d10d`](https://github.com/hherb/allrpcs/commit/f255d10d63c6f72273579ce8c58fd6985d9ca137).
The combined changes reached main at
[`767ce5ba`](https://github.com/hherb/allrpcs/commit/767ce5bac069c70e8b85bd1567218c2a3bf36d1b)
at 23:06:50 AEDT. The merged tree matched [the tested head](https://github.com/hherb/allrpcs/commit/0318cfcaa4969722de6e354e9abb7b6c0cd81bf9)
exactly. All four [post-merge checks](https://github.com/hherb/allrpcs/actions/runs/53136117791) passed.

The clean local gate passed all 219 stages without retries, including 6,196 .NET tests.
Godot reported 389 passes, and all three quarantine-listed checks passed. The Main check
confirmed that the player can still follow the wagon story and complete treatment without
choosing a witness.

## How to play

1. Read the reverse of the wash tally at the abandoned laundry.
2. Ask Kit on the north bank why Nell was charged if he paid. A prompt points
   back to Orin and shows the current sage consultation binding.
3. Before the patient testifies, use that binding (K by default) beside Orin.
   The wage book shows a day docked from Nell’s pay. Decide whether to name Kit.

Naming Kit puts him on the page and Orin promises to stand beside him. Keeping Kit’s
name out prompts Orin to offer his own signature and explain what he signed for.
Neither answer proves misconduct or pays Nell back. The book is a view of the exchange,
not a new inventory item. Decide later is focused initially. Escape, Decide later and
the existing wagon conversation do not choose a witness.

## State and limits

The offer needs the slip in Observations and the exact payment answer heard from Kit.
Opening the front, hearing another line or reading someone else’s quotation is insufficient.
The ordinary hearing path records Orin’s reply once in Testimony. The saved journal supplies
the witness on a return visit; no additional save fields or global choice flags are needed.
The reading hold covers the panel. The original clinical consultation has priority once the
patient has testified, including if the wage question was left undecided.

## Reproduction

After restore, build and import, run from the repository root:

```sh
set -e
. scripts/smoke-lib.sh
export ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
run_check 600 ALLRPCS_NELL_WAGES_CHECK=1 godot --fixed-fps 60 --headless --path game
smoke_summary
godot --fixed-fps 60 --path game --script ../scripts/capture-nells-wages.gd
```

The Main check places the Seeker at each site and drives real input. It covers the
initial K story, slip alone, out-of-range input, safe deferral, the wagon option,
keyboard selection of both witnesses, rejection of a forced second choice, restored
and rewound checkpoints, and the original treatment ending with no witness chosen.
The application tests cover attribution and journal round trips. The renderer uses a
disposable viewport and writes the question and Orin’s response to `artifacts/nells-wages/`.
These automated checks do not establish a human playthrough or live model evaluation.
