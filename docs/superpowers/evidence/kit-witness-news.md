# Tell Kit whose name went in the wage book

On 2027-01-01 the owner requested the next slice after the [Nell’s Wages
closure](https://github.com/hherb/allrpcs/pull/516) merged at `f0dd797e`.

## Play the return

1. At the laundry, use F and turn over the tally. Ask Kit on the north bank
   why Nell was charged. Speak to Orin in the square with K.
2. Decide later to withhold the topic entirely, or let Orin enter a witness.
   Return to Kit with F. His greeting and the default payment question do not
   reveal the decision. Leave with Escape to keep it to yourself.
3. Press Up and Enter, or click the quoted line above the questions. If the
   Seeker named Kit, he asks the Seeker to face the clerk with him. If Orin
   offered his own name, Kit chooses a spot close enough to defend him.
4. Visit again. Kit now rehearses what he will say or points out the step
   where he can listen. Repeating the topic does not duplicate Testimony.

## Checks

The application tests cover both outcomes and reject a missing prerequisite,
the wrong speaker or branch, a changed line, whispering and an unheard reply.
The Main check uses real keyboard and mouse events and in-memory JSON checkpoints.
It exercises deferral, hidden activation, a silent visit, each reply and its
listener, repeated questions, the reading hold, restores before and after telling
Kit, and a rewind to a different witness. No profile files are needed.

The build and changed-file formatting passed, as did all 6,198 .NET tests and
the four focused Godot checks (Kit, witness news, Nell’s Wages and reading
pause). At 1280 × 720 both choices and replies fit beside the original portrait.
Two initial offscreen preview attempts stopped before the protected capture;
with focus tracing, three consecutive runs across both branches completed.
The automated gameplay check independently exercises both routes.

From the repository root after building and importing Godot:

```sh
set -e
. scripts/smoke-lib.sh
export ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
run_check 600 ALLRPCS_KIT_WITNESS_NEWS_CHECK=1 godot --fixed-fps 60 --headless --path game
smoke_summary
```

The existing journal holds Orin’s answer and Kit’s heard response separately.
There is no new save field, repayment, treatment change, map edit or artwork.

## Closure, 2 January 2027 (Sydney)

The owner merged [PR #517](https://github.com/hherb/allrpcs/pull/517) and asked
to continue. Main at `b26c4e3a` has the same tree as the tested head `38481f4b`.
The [verification record](https://github.com/hherb/allrpcs/pull/517#issuecomment-8282430292)
and [CI run](https://github.com/hherb/allrpcs/actions/runs/53139843233) cover
219 local stages, 6,198 .NET tests and 390 Godot passes. The three quarantined
cases also passed. Close the optional disclosure, silence and restored responses.
