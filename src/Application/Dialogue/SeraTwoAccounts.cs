using Allrpcs.Application.Inventory;
using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;

namespace Allrpcs.Application.Dialogue;

/// <summary>Questions unlocked by comparing the open or previously entrusted notebook with Kit's note.</summary>
public sealed record SeraTwoAccounts(bool BellHeard, bool FordHeard, bool SquareHeard)
{
    /// <summary>Sera can place herself at first bell, not the water.</summary>
    public const string Bell = "At the first stroke I was plaiting Nell’s hair. I’d done one side before I noticed "
        + "she’d let go of the ribbon. I called her name till the bell stopped. She never stirred.";

    /// <summary>The time of an observation is not the time the water changed.</summary>
    public const string Ford = "Did I see it turn? No. I went down at noon to rinse Nell’s cup. "
        + "The reeds were already pink halfway up their stems. I wrote ‘reached’. I should’ve written ‘saw’.";

    /// <summary>What Sera intends to say, not an accomplished change to the village.</summary>
    public const string Square = "I told them Orin’s boy brought the sickness on his cart. They shut him out. "
        + "I’ll stand where I stood yesterday and say it just as loud: I don’t know what made Nell ill.";

    /// <summary>The Seeker can ask about the public accusation only after hearing both recollections.</summary>
    public bool CanAskSquare => BellHeard && FordHeard;

    /// <summary>Project progress from this journal only, without adding notebook ownership or save flags.</summary>
    public static SeraTwoAccounts? Read(JournalSnapshot journal, bool pageKnown)
    {
        ArgumentNullException.ThrowIfNull(journal);
        if (!pageKnown || !journal.Observations.Entries.Any(entry => entry.ObjectId == LaundryAccount.Slip))
        {
            return null;
        }

        bool Heard(string line) => journal.Testimony?.Entries.Any(entry =>
            entry.SpeakerCharacterId == RiversideNotebook.Washer && entry.Text == line
            && entry.DeliveryMode == DialogueDeliveryMode.OrdinarySpeech) == true;
        return new(Heard(Bell), Heard(Ford), Heard(Square));
    }
}
