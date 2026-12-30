using Allrpcs.Domain.Identifiers;

namespace Allrpcs.Application.Journal;

/// <summary>The Seeker copies a written claim, not a diagnosis or an overheard conversation.</summary>
public static class LaundryAccount
{
    /// <summary>Stable identity of the slip, which stays in the laundry basket.</summary>
    public static ObjectId Slip { get; } = new("laundry-wash-tally");

    /// <summary>Kit's handwriting on the reverse, also quoted in Observations.</summary>
    public const string Note = "Nell, the water at the laundry steps ran red at the first bell. "
        + "I had five shirts on the line. The sixth came up pink. "
        + "I paid for it. Don’t let them dock your wages too.\nKit";

    /// <summary>Copy the identified slip once. A reread keeps the exact existing journal.</summary>
    public static JournalSnapshot Record(JournalSnapshot journal)
    {
        ArgumentNullException.ThrowIfNull(journal);
        var prior = journal.Observations;
        if (prior.Entries.Any(entry => entry.ObjectId == Slip)) { return journal; }
        var entry = new JournalObservationAuthoredCopy(Slip, "Laundry tally · Third day",
            "Six shirts. One charged to Nell. On the back, in a different hand:\n" + Note);
        return new JournalSnapshot(journal.Catalogue,
            new JournalObservationSectionSnapshot(prior.Section, journal.SeekerId, [.. prior.Entries, entry]),
            journal.Testimony, journal.Hypotheses, journal.Experiments, journal.OpenQuestions, journal.PendingSections);
    }
}
