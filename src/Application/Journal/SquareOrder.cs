using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Inventory;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;

namespace Allrpcs.Application.Journal;

/// <summary>The order and the Seeker's optional account are separate pieces of written evidence.</summary>
public static class SquareOrder
{
    /// <summary>The notice remains in place even after a challenge.</summary>
    public static ObjectId Notice { get; } = new("square-watch-order");

    /// <summary>A note in the Seeker's hand, not a statement signed by Sera.</summary>
    public static ObjectId Reply { get; } = new("square-seeker-account");

    /// <summary>The watch's allegation, not a finding about transmission.</summary>
    public const string Order = "Bar the carter, Orin’s son, from the village. His load of linen brought "
        + "the sickness among us.\n\nWitness: Sera of Redwick.";

    /// <summary>The limited account the player can choose to make public.</summary>
    public const string Account = "I heard Sera say at Redwick, “I don’t know what made Nell ill.”\n\n"
        + "I ask the watch to hear her again.\nSigned, the Seeker.";

    /// <summary>Reading the notice alone never posts a reply.</summary>
    public static JournalSnapshot Read(JournalSnapshot journal) =>
        Copy(journal, Notice, "Village square · Watch order", Order);

    /// <summary>Whether the second sheet should appear in this save.</summary>
    public static bool Posted(JournalSnapshot journal) =>
        journal.Observations.Entries.Any(entry => entry.ObjectId == Reply);

    /// <summary>Neither the two earlier recollections nor someone quoting Sera grants this choice.</summary>
    public static bool CanPost(JournalSnapshot journal) =>
        !Posted(journal) && journal.Observations.Entries.Any(entry => entry.ObjectId == Notice)
        && journal.Testimony?.Entries.Any(entry => entry.SpeakerCharacterId == RiversideNotebook.Washer
            && entry.DeliveryMode == DialogueDeliveryMode.OrdinarySpeech && entry.Text == SeraTwoAccounts.Square) == true;

    /// <summary>Commit only the explicit public act. No change to the original order or anyone's testimony.</summary>
    public static JournalSnapshot Post(JournalSnapshot journal) =>
        CanPost(journal) ? Copy(journal, Reply, "Village square · My posted account", Account) : journal;

    private static JournalSnapshot Copy(JournalSnapshot journal, ObjectId id, string title, string body)
    {
        var prior = journal.Observations;
        if (prior.Entries.Any(entry => entry.ObjectId == id)) { return journal; }
        var entry = new JournalObservationAuthoredCopy(id, title, body);
        return new JournalSnapshot(journal.Catalogue,
            new JournalObservationSectionSnapshot(prior.Section, journal.SeekerId, [.. prior.Entries, entry]),
            journal.Testimony, journal.Hypotheses, journal.Experiments, journal.OpenQuestions, journal.PendingSections);
    }
}
