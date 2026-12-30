using Allrpcs.Application.Journal;
using Allrpcs.Domain.Identifiers;

namespace Allrpcs.Application.Dialogue;

/// <summary>Kit's optional north-bank conversation is derived from the Seeker's current journal.</summary>
public static class KitConversation
{
    /// <summary>Speaker of the north-bank testimony.</summary>
    public static CharacterId Speaker { get; } = new("kit");

    /// <summary>Kit remembers the stitching and points to the laundry without revealing the note.</summary>
    public const string Shirt = "Nell sews a tiny bird inside each collar. Five white birds on the line, "
        + "and the sixth came out pink. I left the tally in the basket by the drying rack, up at the laundry.";

    /// <summary>Kit distinguishes the sound at dawn from the noon bell.</summary>
    public const string Bell = "Two quick strokes, then a long wait. The bell rope sticks in the morning dew. "
        + "By the third stroke I was up to my wrists in red water at the laundry steps. At noon it rings clean.";

    private const string Payment = "The clerk took my coin. He said he’d strike out Nell’s name when the ink dried. "
        + "I went back at dusk. Her name was still there. That’s when I wrote on the back.";

    /// <summary>Only a recorded reverse, never a visit or spoken line, unlocks the pay question.</summary>
    public static string? PaymentAnswer(JournalSnapshot journal)
    {
        ArgumentNullException.ThrowIfNull(journal);
        return journal.Observations.Entries.Any(entry => entry.ObjectId == LaundryAccount.Slip) ? Payment : null;
    }

    /// <summary>Revisits reflect heard answers, not menu clicks or a previous save's state.</summary>
    public static string Greeting(JournalSnapshot journal)
    {
        ArgumentNullException.ThrowIfNull(journal);
        var heard = journal.Testimony?.Entries.Where(entry => entry.SpeakerCharacterId == Speaker).ToArray() ?? [];
        if (PaymentAnswer(journal) is not null && heard.Any(entry => entry.Text == Payment))
        {
            return "I used to think I’d done right by Nell, paying for that shirt. I should’ve stayed at the window till he crossed her name out.";
        }
        if (heard.Length > 0)
        {
            return PaymentAnswer(journal) is not null
                ? "You found the tally? Tell me you turned it over. The part in pencil is mine."
                : "Back again? I’m still counting shirts. Every time I get to five, I hear that bell.";
        }
        return "I’m Kit. I was here the morning the water turned. Everyone asks about the bell. Nobody asks about the shirt.";
    }
}
