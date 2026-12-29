using Allrpcs.Domain.Dialogue;

namespace Allrpcs.Application.Journal;

/// <summary>Retains a heard line once, without replacing other entries or player work.</summary>
public static class HeardTestimonyTransition
{
    /// <summary>Returns the current journal unchanged for unheard or repeated testimony.</summary>
    public static JournalSnapshot Record(JournalSnapshot journal, DialogueEvent speech)
    {
        ArgumentNullException.ThrowIfNull(journal);
        ArgumentNullException.ThrowIfNull(speech);
        var prior = journal.Testimony ?? throw new ArgumentException("Missing testimony section.", nameof(journal));
        var copy = JournalTestimonyAuthoredCopyProjection.Project(
            JournalTestimonySectionProjection.Bind(journal, [speech])).SingleOrDefault();
        if (copy is null || prior.Entries.Any(entry => entry.SpeakerCharacterId == copy.SpeakerCharacterId
            && entry.Text == copy.Text && entry.DeliveryMode == copy.DeliveryMode))
        {
            return journal;
        }

        return new JournalSnapshot(journal.Catalogue, journal.Observations,
            new JournalTestimonySectionSnapshot(prior.Section, journal.SeekerId, [.. prior.Entries, copy]),
            journal.Hypotheses, journal.Experiments, journal.OpenQuestions, journal.PendingSections);
    }
}
