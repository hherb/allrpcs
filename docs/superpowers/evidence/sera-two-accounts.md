# First Bell and Noon at Redwick

2 January 2027, Sydney. After the owner merged [Kit’s return](https://github.com/hherb/allrpcs/pull/517)
and requested the next slice, the two written accounts became a new line of
questioning at Redwick.

## Play it

1. At the laundry, press F at the basket. Turn over the tally to copy Kit’s
   account. The charge on the front is not enough.
2. Press F near Sera at Redwick and examine her notebook. The two questions
   appear above the page. If you started at Redwick instead, return after
   reading the tally. A returned or kept book also works. If you left it on
   the counter, open it again. You need not decide who keeps it.
3. Click a question or press Up, then Left or Right and Enter. Ask either
   question first. Sera places herself beside Nell at the bell. At noon she
   saw the water was already red, not the moment it changed.
4. After both answers, ask what she will tell the square. Sera acknowledges
   accusing Orin’s son. Her promise is testimony, not a public retraction,
   a diagnosis or a change to the boy’s circumstances.

Down returns to the safe exit. Back restores the page or conversation. Escape
leaves the encounter. The notebook controls still cycle on their own row.
Recorded answers come from Sera’s heard words in the current journal. No new
save fields, clock advancement during reading, wage disclosure or art changes.

## Reproduce

After building the solution and importing the Godot project:

```sh
set -e
. scripts/smoke-lib.sh
export ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
run_check 600 ALLRPCS_SERA_TWO_ACCOUNTS_CHECK=1 godot --fixed-fps 60 --headless --path game
smoke_summary
```

The Main test drives keyboard and mouse input. It checks the unopened book,
the tally front, hidden buttons, deferral, both question and discovery orders,
both owners and the counter, hearing, repeats, layout, the reading hold, and
JSON restores after one and three answers. It uses no player save files.
Application tests reject an imitation, a different speaker, a whisper and
an unheard reply. The build, changed-file formatting, 6,201 .NET tests and
six focused Godot checks passed (the new exchange, notebook, tally, Kit’s
return, wages and reading pause). Some runs printed ObjectDB shutdown warnings.
The notebook and all three answers were rendered in Main at 1280 × 720 with
a review camera and unrelated overlays hidden. These are not human playtest results.

## Closure, 2 January 2027 (Sydney)

The owner requested review and merge of [PR #518](https://github.com/hherb/allrpcs/pull/518).
Main at `5000a270` matches the verified tree of `43d1fd72`. The
[full quality report](https://github.com/hherb/allrpcs/pull/518#issuecomment-8291460983)
records 219 stages without retries, 6,201 .NET tests, 391 Godot passes and
three passing quarantined checks. All four [PR jobs](https://github.com/hherb/allrpcs/actions/runs/53197236358)
passed. Close the comparison and Sera’s testimony. Nothing has yet been posted
in the square and her promise is not evidence that the watch lifted its order.
