# The watch order in the village square

2 January 2027, Sydney. The owner requested the next slice after
[First Bell and Noon at Redwick](https://github.com/hherb/allrpcs/pull/518).
The notice gives the Seeker a choice about challenging the watch.

## Play it

1. In the opening square, look for the parchment with a red pin just above
   and to the right of Orin. Click the sheet to approach, then press F
   (or the current search binding). Walking over it does not read it.
2. Read the watch’s allegation. The order names Sera as its witness and
   points to the laundry tally and her stall in Redwick. The Seeker copies
   the order into Observations without taking it.
3. Read the reverse of the laundry tally. At Redwick compare the notebook
   and tally, ask about both times and then ask what Sera will tell the
   square. You can also do this before ever seeing the watch order.
4. Open the order again. The Seeker’s draft quotes Sera and asks the watch
   to hear her again. Enter defaults to leaving without posting; Escape
   also leaves the decision open. Click **Pin my account** or move focus
   left and press Enter to make it public.
5. Look for the second sheet. Reopen the notice or check Observations for
   both texts. Loading a save from before posting removes the second sheet.

The account is signed by the Seeker, not Sera. It does not lift the ban, decide
what caused the illness, alter the wage choice or make Orin know what happened.
The two sheets use existing parchment art and the existing observation format.
There is no new terrain, obstacle, path, inventory object or save field.

## Check in Main

After building and importing the game, run from the repository root:

```sh
set -e
. scripts/smoke-lib.sh
export ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
run_check 900 ALLRPCS_SQUARE_ORDER_CHECK=1 godot --fixed-fps 60 --headless --path game
smoke_summary
```

The first placement was off the click navigation surface. Moving the sheet
to (2288, 816) let a click on the paper reach it from the actual spawn,
without navigation changes. The remaining site visits use test positioning.
The check exercises both discovery orders, hidden activation, modal pause,
deferral, keyboard and mouse posting, repeats, visible journal text and
in-memory JSON rewinds. Tests also reject an imitation, the wrong speaker,
a whisper and an unheard answer. The build, changed-file formatting, 6,204
.NET tests and five focused Godot checks passed (watch order, Redwick accounts,
wages, reading pause and click walking). Some checks logged an ObjectDB
warning at shutdown. The 1280 × 720 preview used an offscreen viewport and
synthetic focus events, not a human playtest.

## Closure, 2 January 2027 (Sydney)

The owner requested review and merge of [PR #519](https://github.com/hherb/allrpcs/pull/519).
Main at `7c33ee76` has the same tree as reviewed head `78d68bbd`. The
[verification record](https://github.com/hherb/allrpcs/pull/519#issuecomment-8294851212)
and [PR checks](https://github.com/hherb/allrpcs/actions/runs/53216355472)
cover 219 local stages, 6,204 .NET tests, 392 Godot passes and three passing
quarantined checks. Close discovery, optional posting and restoration of the
second sheet. Posting neither lifts the order nor tells Orin.
