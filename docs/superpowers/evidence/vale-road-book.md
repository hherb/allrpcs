# Vale’s road book

2 January 2027, Sydney. After [Two knots on the shrine road](https://github.com/hherb/allrpcs/pull/521),
the next play-first slice gives the Seeker a reason to walk both roads.
Vale has a letter for Orin’s son. In place of an address, Orin drew a wheel.

## Play the encounter

1. Take the southwest road from the square. Look for a small book at the
   southern fork (1500, 1400). Press F, or your search binding, to read
   Vale’s request. The Seeker copies it into Observations.
2. Go northwest to the bridge below the old shrine. Read the basket tag
   with F. You need not tie a knot or speak to Orin. Naming this place
   in a public book could expose the carter’s hiding place.
3. Or head southeast to the abandoned wagon. Approach through the gap
   on its north side and inspect the broken strap with the lens (F, E, R
   by default). The red stitches identify the spot, but the carter may
   never return to collect the letter.
4. Return after either discovery, or investigate both in either order.
   Click a preview or use Left/Right and Enter. Go back to compare,
   leave the line blank, or press Escape. Leaving is the default even
   after previewing. Only **Write in ink** records an address.
5. Reopen the book or check Observations to see the chosen instruction.
   It stays on the page after loading. A save made during preview restores
   the discoveries, not a commitment.

The book reuses existing artwork. The encounter changes neither the road
layout nor the shrine signal. Vale appears in writing only. There is no
automatic delivery, treatment, testimony, inventory or save-format change.

## Verification

After building and importing the Godot project:

```sh
set -e
. scripts/smoke-lib.sh
export ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
run_check 3200 ALLRPCS_VALE_ROAD_BOOK_CHECK=1 godot --fixed-fps 60 --headless --path game
smoke_summary
```

With the Healer waiting, the Main check sends viewport clicks from spawn
to the fork and along both roads and back. It performs the actual search
and tag interactions in both orders. It checks locked and hidden actions,
reading pause, keyboard and mouse, deferral, both final answers, one copy
of each entry and rewinds. Application tests also reject another
character’s discovery, a merely noticed strap and a second address.

Build, changed-file formatting, 6,214 .NET tests and five focused Godot
checks passed: the road book, shrine signal, click walking, reading pause
and Orin’s wagon-first route. Some runs logged ObjectDB warnings at exit.
The 1280 × 720 review image uses staged positioning, synthetic focus and
a review camera with unrelated labels hidden. It is not a human playtest.

## Closure, 2 January 2027 (Sydney)

The owner requested review and merge of [PR #522](https://github.com/hherb/allrpcs/pull/522).
Main at `0f88d242` matches the tested tree of `2887fb66`. All 219
[local stages](https://github.com/hherb/allrpcs/pull/522#issuecomment-8302119637)
and all four [post-merge jobs](https://github.com/hherb/allrpcs/actions/runs/53269666683)
passed. Close the book, both discovery gates, reversible previews and the
single saved direction. This does not establish that Vale delivered the letter.
