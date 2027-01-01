using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;

namespace Allrpcs.Application.Dialogue;

/// <summary>What the Seeker can put to Orin, derived only from the current journal.</summary>
public enum WageAccount
{
    /// <summary>The written charge and Kit's own payment account are not both known.</summary>
    Unavailable,
    /// <summary>The Seeker can still decide whose name to give.</summary>
    Undecided,
    /// <summary>Orin agreed to stand beside Kit.</summary>
    KitNamed,
    /// <summary>Orin offered his own name instead.</summary>
    KitProtected
}

/// <summary>One optional conversation, not a finding of guilt or a settled debt.</summary>
public static class NellWages
{
    /// <summary>Orin knows who paid for the shirt.</summary>
    public const string Named = "Kit? He counts out his rent in halfpennies. That shirt must have cost him a week. "
        + "I’ll put his name here. When the clerk calls him to the window, I’ll stand beside him.";

    /// <summary>Orin can challenge the deduction without identifying Kit.</summary>
    public const string Protected = "No name, then. I signed for six clean shirts that morning. "
        + "If the clerk wants a witness, he can start with the fool who signed before he counted.";

    /// <summary>Only hearing the correct speaker in the saved conversation establishes each step.</summary>
    public static WageAccount Read(JournalSnapshot journal, CharacterId orin)
    {
        ArgumentNullException.ThrowIfNull(journal);
        ArgumentNullException.ThrowIfNull(orin);
        bool Heard(CharacterId speaker, string text) => journal.Testimony?.Entries.Any(entry =>
            entry.SpeakerCharacterId == speaker && entry.DeliveryMode == DialogueDeliveryMode.OrdinarySpeech
            && entry.Text == text) == true;
        if (KitConversation.PaymentAnswer(journal) is not { } payment || !Heard(KitConversation.Speaker, payment))
        {
            return WageAccount.Unavailable;
        }
        if (Heard(orin, Named)) { return WageAccount.KitNamed; }
        if (Heard(orin, Protected)) { return WageAccount.KitProtected; }
        return WageAccount.Undecided;
    }
}
