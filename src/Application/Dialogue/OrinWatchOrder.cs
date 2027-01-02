using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;

namespace Allrpcs.Application.Dialogue;

/// <summary>Separate what the Seeker can tell Orin from what he has already answered.</summary>
public sealed record OrinWatchOrder(string Opening, string? News, bool Told)
{
    /// <summary>The blood beneath the nail belongs to Orin.</summary>
    public const string Nail = "Mine. I had that nail halfway out when two children came by, chanting the order "
        + "word for word. What good was tearing it down then? I pushed it back in with my thumb.";

    /// <summary>The Seeker has heard Sera's promise but has not challenged the order in writing.</summary>
    public const string Private = "She said that? I’ve been crossing the road to avoid her. "
        + "If she’s willing to stand here and say she was wrong, I can at least stand beside her.";

    /// <summary>Orin sees the Seeker's signed account for the first time.</summary>
    public const string Posted = "You signed it. I’ve had three people tell me in my kitchen that the watch was wrong. "
        + "Not one would put their name to it. Give me a moment. I want to learn this by heart.";

    /// <summary>Reading or posting a sheet alone never gives Orin knowledge of the Seeker's news.</summary>
    public static OrinWatchOrder? Read(JournalSnapshot journal, CharacterId orin)
    {
        ArgumentNullException.ThrowIfNull(journal);
        ArgumentNullException.ThrowIfNull(orin);
        if (!journal.Observations.Entries.Any(entry => entry.ObjectId == SquareOrder.Notice)) { return null; }
        bool Heard(string text) => journal.Testimony?.Entries.Any(entry => entry.SpeakerCharacterId == orin
            && entry.DeliveryMode == DialogueDeliveryMode.OrdinarySpeech && entry.Text == text) == true;
        string? news = SquareOrder.Posted(journal) ? Posted : SquareOrder.CanPost(journal) ? Private : null;
        bool told = news is not null && Heard(news);
        string opening = news == Posted && told
            ? "‘I ask the watch to hear her again.’ There. I know it by heart now."
            : news is not null && Heard(Private)
                ? "Tomorrow I’ll take the short way home. It goes right past Sera’s stall."
                : Heard(Nail) ? "The thumb’s healing. I still hear those children, though."
                : "Orin rubs a split thumbnail against his sleeve. There was blood under the nail that holds the order up.";
        return new(opening, news, told);
    }
}
