using Allrpcs.Domain.Identifiers;

namespace Allrpcs.Application.Journal;

/// <summary>Two observations at Bleach Green, not a change to the clerk's accounts.</summary>
public static class SplitTally
{
    /// <summary>The piece tied to the drying rack.</summary>
    public static ObjectId Rack { get; } = new("bleach-green-rack");
    /// <summary>The piece tucked into the shirt.</summary>
    public static ObjectId Basket { get; } = new("bleach-green-basket");

    /// <summary>Kit recognises the two pieces only when asked about the pair.</summary>
    public const string Reply = "The clerk cut that notch when I paid for Nell’s shirt. He gave me the thin half. "
        + "I tucked it in the collar for her. The thick one’s meant to stay in his drawer. Who took it out?";

    /// <summary>Compare the grain without assigning blame.</summary>
    public const string Match = "The two pieces fit. One notch cuts across both halves. Ask Kit on the north bank.";

    /// <summary>A map visit or the paper tally alone says nothing about these two pieces.</summary>
    public static bool Matched(JournalSnapshot journal) =>
        journal.Observations.Entries.Any(entry => entry.ObjectId == Rack)
        && journal.Observations.Entries.Any(entry => entry.ObjectId == Basket);

    /// <summary>What the Seeker can see at the particular object in reach.</summary>
    public static JournalObservationAuthoredCopy Examine(ObjectId site)
    {
        if (site == Rack)
        {
            return new(Rack, "Bleach Green · The drying rack",
                "A thick strip of hazel hangs from a peg by a loop of pink thread. "
                + "One deep notch, then a split down the grain. Someone has scratched a little bird on the back.");
        }
        if (site == Basket)
        {
            return new(Basket, "Bleach Green · The mending basket",
                "A pink shirt lies under the folded linen. Inside the collar, beside a tiny stitched bird, "
                + "is a thin sliver of hazel. Half a notch runs off its broken edge.");
        }
        throw new ArgumentOutOfRangeException(nameof(site));
    }

    /// <summary>Leave each piece in place. Rereading neither duplicates nor reorders the notes.</summary>
    public static JournalSnapshot Record(JournalSnapshot journal, ObjectId site)
    {
        ArgumentNullException.ThrowIfNull(journal);
        var entry = Examine(site);
        var prior = journal.Observations;
        if (prior.Entries.Any(existing => existing.ObjectId == site)) { return journal; }
        return new JournalSnapshot(journal.Catalogue,
            new JournalObservationSectionSnapshot(prior.Section, journal.SeekerId, [.. prior.Entries, entry]),
            journal.Testimony, journal.Hypotheses, journal.Experiments, journal.OpenQuestions, journal.PendingSections);
    }
}
