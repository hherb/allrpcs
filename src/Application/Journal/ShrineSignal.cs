using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;

namespace Allrpcs.Application.Journal;

/// <summary>The carter's request and the signal left for him are separate observations.</summary>
public static class ShrineSignal
{
    /// <summary>Original Redwick testimony. Keep the exact line in one place.</summary>
    public const string OrinReply =
        "Two knots? I taught him that when he was too small to write.\nIt means ‘I'm safe’. All this time I thought he'd drowned.";

    /// <summary>The tag inside the basket, readable before meeting Orin.</summary>
    public const string Request = "Did my father get the message I left at Redwick? His name’s Orin. "
        + "If he knows I’m safe, tie two knots in this cord.\n\nI come for the basket after dark. Please don’t wait for me.";

    /// <summary>What the Seeker did, without claiming the carter has returned.</summary>
    public const string Reply = "I tied two knots in the red cord. When the carter comes back, he’ll know his father got the message.";

    /// <summary>The original tag stays with the basket.</summary>
    public static ObjectId Tag { get; } = new("shrine-carter-tag");

    /// <summary>Only the completed signal is permanent.</summary>
    public static ObjectId Knots { get; } = new("shrine-basket-knots");

    /// <summary>The visit to Redwick alone does not establish that Orin understood.</summary>
    public static bool Understood(JournalSnapshot journal, CharacterId orin) =>
        journal.Testimony?.Entries.Any(entry => entry.SpeakerCharacterId == orin
            && entry.DeliveryMode == DialogueDeliveryMode.OrdinarySpeech && entry.Text == OrinReply) == true;

    /// <summary>Whether two knots should be visible on the roadside basket.</summary>
    public static bool Answered(JournalSnapshot journal) =>
        journal.Observations.Entries.Any(entry => entry.ObjectId == Knots);

    /// <summary>Read without committing to an answer.</summary>
    public static JournalSnapshot Read(JournalSnapshot journal) =>
        Copy(journal, Tag, "Shrine road · The carter’s basket", Request);

    /// <summary>Recheck both discoveries at the moment the second knot is tied.</summary>
    public static JournalSnapshot Answer(JournalSnapshot journal, CharacterId orin) =>
        journal.Observations.Entries.Any(entry => entry.ObjectId == Tag) && Understood(journal, orin)
            ? Copy(journal, Knots, "Shrine road · My signal", Reply) : journal;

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
