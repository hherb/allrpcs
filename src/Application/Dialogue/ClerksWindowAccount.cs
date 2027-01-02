using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;

namespace Allrpcs.Application.Dialogue;

/// <summary>Where the one signed claim was left, not whether it was honoured.</summary>
public enum ClaimPlace
{
    /// <summary>No instruction was given.</summary>
    None,
    /// <summary>The clerk keeps a sealed copy for Nell.</summary>
    Sealed,
    /// <summary>The clerk pins the claim at the window.</summary>
    Posted
}

/// <summary>The Seeker's evidence and the clerk's own words determine what can be asked.</summary>
public sealed record ClerksWindowAccount(bool Asked, bool BothPieces, bool CanChallenge, bool Offered, ClaimPlace Filed)
{
    /// <summary>Voice behind the west window at Redwick.</summary>
    public static CharacterId Clerk { get; } = new("bram");
    private static readonly ObjectId SealedClaim = new("redwick-wage-claim-sealed");
    private static readonly ObjectId PostedClaim = new("redwick-wage-claim-posted");

    /// <summary>The clerk's first answer, available before either discovery.</summary>
    public const string Charge = "One pink shirt, one day off Nell’s pay. That’s my handwriting. "
        + "If someone paid for it, there’ll be a split tally. Try the drying rack and the mending basket up on Bleach Green.";

    /// <summary>A claim about the drawer, not proof of the clerk's motives.</summary>
    public const string Admission = "I took my half out of the drawer. The master burns the sticks at dusk, so I tied mine to the rack. "
        + "Brave enough for that. Not brave enough to cross out Nell’s name. Give me the pen.";

    /// <summary>The paper identifies the worker and the clerk, never the payer.</summary>
    public const string Claim = "I charged Nell a day’s wages for a shirt already paid for. "
        + "I ask that the day be put back to her credit.\n\nBram, wage clerk at Redwick";

    /// <summary>Visits, other speakers and the paper wash tally cannot substitute for Kit's account.</summary>
    public static ClerksWindowAccount Read(JournalSnapshot journal)
    {
        ArgumentNullException.ThrowIfNull(journal);
        bool Heard(CharacterId speaker, string words) => journal.Testimony?.Entries.Any(e =>
            e.SpeakerCharacterId == speaker && e.DeliveryMode == DialogueDeliveryMode.OrdinarySpeech
            && e.Text == words) == true;
        var entries = journal.Observations.Entries;
        var filed = entries.Any(e => e.ObjectId == PostedClaim) ? ClaimPlace.Posted
            : entries.Any(e => e.ObjectId == SealedClaim) ? ClaimPlace.Sealed : ClaimPlace.None;
        bool both = SplitTally.Matched(journal);
        bool challenge = both && Heard(KitConversation.Speaker, SplitTally.Reply);
        return new(Heard(Clerk, Charge), both, challenge, challenge && Heard(Clerk, Admission), filed);
    }

    /// <summary>Recheck the offer on confirmation. A preview has no journal representation.</summary>
    public static JournalSnapshot FileClaim(JournalSnapshot journal, ClaimPlace destination)
    {
        if (destination is not (ClaimPlace.Sealed or ClaimPlace.Posted)
            || Read(journal) is not { Offered: true, Filed: ClaimPlace.None }) { return journal; }
        bool post = destination == ClaimPlace.Posted;
        var copy = new JournalObservationAuthoredCopy(post ? PostedClaim : SealedClaim,
            post ? "Redwick · Claim posted at the wage window" : "Redwick · Claim sealed for Nell", Claim);
        var prior = journal.Observations;
        return new JournalSnapshot(journal.Catalogue,
            new JournalObservationSectionSnapshot(prior.Section, journal.SeekerId, [.. prior.Entries, copy]),
            journal.Testimony, journal.Hypotheses, journal.Experiments, journal.OpenQuestions, journal.PendingSections);
    }
}
