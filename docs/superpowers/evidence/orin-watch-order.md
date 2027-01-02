# Orin and the loose nail

2 January 2027, Sydney. The owner requested the next slice after the
[watch order](https://github.com/hherb/allrpcs/pull/519) reached main.
This optional conversation follows the Seeker’s discovery of the order.

## Play it

1. In the square read the parchment above and to the right of Orin with F.
   Before reading, the original K behaviour is unchanged.
2. Approach Orin and press K. Ask **Whose blood?** to learn why he stopped
   trying to pull the nail. The default is Leave. Enter or Escape at the
   opening discloses nothing.
3. Turn over the tally at the laundry. At Redwick examine Sera’s notebook
   and ask both questions, then ask what she will tell the square.
4. Return to Orin. Without posting you can tell him what Sera said. Or pin
   the Seeker’s signed account beside the order and choose to show it to
   him. You can also tell him privately first and show him the note later.
   Posting alone never changes what he remembers.
5. On returning, Orin recalls his last relevant reply. A repeated question
   does not duplicate Testimony. The wagon is available throughout. If Kit
   has answered the payment question, choose **Nell’s wages** to reach the
   original witness decision. Once the patient has testified, K goes to
   the clinical consultation instead.

Private here means telling Orin instead of posting. His authored reply uses
the existing ordinary speech and hearing rules. No whisper mode, posting,
admission of the carter, treatment change or new save fields are implied.

## Reproduce

After building and importing the Godot project, run from the repository root:

```sh
set -e
. scripts/smoke-lib.sh
export ALLRPCS_CHARACTER_MODEL_COMPOSITION_DISABLED=1
export ALLRPCS_ORDINARY_PARTICIPATION_SMOKE_MODEL=1
run_check 900 ALLRPCS_ORIN_WATCH_ORDER_CHECK=1 godot --fixed-fps 60 --headless --path game
smoke_summary
```

The Main test uses positioned visits and keyboard and mouse events, not a
human playthrough. It covers distance, the original introduction, hidden
buttons, silence, both paths to a posted reply, the reading hold, testimony
deduplication, JSON restores, wagon and wage access, and clinical priority.
Application tests cover wrong speakers, altered lines, whispers and unheard
replies. Build, changed-file formatting, 6,208 .NET tests and six focused
Godot checks passed (this conversation, wages, the order, Sera, Kit and the
reading pause). Some checks printed ObjectDB warnings at shutdown. All three
replies rendered in a 1280 × 720 offscreen viewport using a review camera,
synthetic focus and hidden unrelated overlays.

## Closure, 2 January 2027 (Sydney)

The owner requested review and merge of [PR #520](https://github.com/hherb/allrpcs/pull/520).
Main at `76a3b7e5` has the same tree as tested head `70422237`. The
[verification record](https://github.com/hherb/allrpcs/pull/520#issuecomment-8296001526)
and [CI run](https://github.com/hherb/allrpcs/actions/runs/53225054838) cover
219 local stages, 6,208 .NET tests, 393 Godot passes and three passing
quarantined checks. Close the loose nail, both disclosure paths, silence
and restored replies. Orin’s son is still outside the village.
