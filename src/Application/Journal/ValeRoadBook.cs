using Allrpcs.Domain.Identifiers;
using Allrpcs.Domain.Perception;

namespace Allrpcs.Application.Journal;

/// <summary>A written direction, never a claim that the letter was delivered.</summary>
public enum LetterStop
{
    /// <summary>The line is still blank.</summary>
    None,
    /// <summary>Leave the letter by the damaged strap.</summary>
    Wagon,
    /// <summary>Direct the courier to the basket.</summary>
    Bridge
}

/// <summary>What the Seeker can write in the courier's book from this save's discoveries.</summary>
public sealed record ValeRoadBook(bool WagonKnown, bool BridgeKnown, LetterStop Written)
{
    /// <summary>The book stays at the fork.</summary>
    public static ObjectId Book { get; } = new("vale-road-book");
    /// <summary>Only one entry can occupy the address line.</summary>
    public static ObjectId Address { get; } = new("vale-letter-stop");

    /// <summary>Vale's public request, not spoken testimony.</summary>
    public const string Request = "I’ve carried a letter for Orin’s boy so long the fold’s gone soft. "
        + "His father drew a little wheel where the address should be.\n\n"
        + "If you know a place he’ll look, write it here. I make one more run before dark.";

    /// <summary>Exact instructions retained in Observations.</summary>
    public static string Instructions(LetterStop stop) => stop switch
    {
        LetterStop.Wagon => "Leave it under the broken strap on the wagon. Look for three crooked red stitches.",
        LetterStop.Bridge => "Leave it in the basket on the bridge south of the old shrine. Tuck it under the cord.",
        _ => throw new ArgumentOutOfRangeException(nameof(stop))
    };

    /// <summary>Neither arriving at a landmark nor hearing a rumour identifies the strap or reads the tag.</summary>
    public static ValeRoadBook Inspect(JournalSnapshot journal, CharacterPerceptionSnapshot? perception)
    {
        ArgumentNullException.ThrowIfNull(journal);
        var entries = journal.Observations.Entries;
        bool wagon = perception is not null && perception.CharacterId == journal.SeekerId
            && perception.Entries.Any(e => e.ObjectId.Value == "wagon-clue" && e.VisibilityState == VisibilityState.Identified);
        bool bridge = entries.Any(e => e.ObjectId == ShrineSignal.Tag);
        string? entry = entries.FirstOrDefault(e => e.ObjectId == Address)?.Description;
        var written = entry == Instructions(LetterStop.Wagon) ? LetterStop.Wagon
            : entry == Instructions(LetterStop.Bridge) ? LetterStop.Bridge : LetterStop.None;
        return new(wagon, bridge, written);
    }

    /// <summary>Whether the player may preview this route.</summary>
    public bool Offers(LetterStop stop) => Written == LetterStop.None && stop switch
    {
        LetterStop.Wagon => WagonKnown,
        LetterStop.Bridge => BridgeKnown,
        _ => false
    };

    /// <summary>Copy the request without disclosing either location.</summary>
    public static JournalSnapshot Read(JournalSnapshot journal) => Copy(journal, Book, "Southern fork · Vale’s road book", Request);

    /// <summary>Re-evaluate eligibility on confirmation, not on preview.</summary>
    public static JournalSnapshot Write(JournalSnapshot journal, CharacterPerceptionSnapshot? perception, LetterStop stop)
    {
        if (!journal.Observations.Entries.Any(e => e.ObjectId == Book) || !Inspect(journal, perception).Offers(stop))
        {
            return journal;
        }
        return Copy(journal, Address, "Southern fork · My directions for Vale", Instructions(stop));
    }

    private static JournalSnapshot Copy(JournalSnapshot journal, ObjectId id, string title, string text)
    {
        var prior = journal.Observations;
        if (prior.Entries.Any(e => e.ObjectId == id)) { return journal; }
        var entry = new JournalObservationAuthoredCopy(id, title, text);
        return new JournalSnapshot(journal.Catalogue,
            new JournalObservationSectionSnapshot(prior.Section, journal.SeekerId, [.. prior.Entries, entry]),
            journal.Testimony, journal.Hypotheses, journal.Experiments, journal.OpenQuestions, journal.PendingSections);
    }
}
