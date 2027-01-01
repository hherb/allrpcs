# Nell’s wages

After the F3 overlay closed, the next play-first slice gives the Seeker a reason to
return to the village square with what Kit said. It adds a new conversation without
changing the notebook, the tally, Kit’s existing lines or the original wagon story.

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
These checks are not a human playthrough, a live model evaluation or owner acceptance.
