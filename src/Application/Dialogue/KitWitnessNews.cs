using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;

namespace Allrpcs.Application.Dialogue;

/// <summary>Orin's entry gives the Seeker something to say. Only Kit's reply changes his greeting.</summary>
public sealed record KitWitnessNews(string Topic, string Reply, string? Revisit)
{
    /// <summary>Kit hears that the Seeker gave his name without asking.</summary>
    public const string Named = "You gave him my name? I wrote it on the back so Nell would know who paid. "
        + "Not for the clerk. When he calls me, you’d best be there too.";

    /// <summary>Relief gives way to a small decision of Kit's own.</summary>
    public const string Protected = "Orin put his own name down? Oh, thank God. "
        + "I’ll wait by the steps, then. If the clerk calls him a liar, I can be at that window in three strides.";

    /// <summary>Recompute the offer and any memory from this save, never from visiting the bank.</summary>
    public static KitWitnessNews? Read(JournalSnapshot journal, CharacterId orin)
    {
        KitWitnessNews Offer(string topic, string reply, string revisit)
        {
            bool told = journal.Testimony!.Entries.Any(entry => entry.SpeakerCharacterId == KitConversation.Speaker
                && entry.DeliveryMode == DialogueDeliveryMode.OrdinarySpeech && entry.Text == reply);
            return told ? new("About the wage book…", reply, revisit) : new(topic, reply, null);
        }

        return NellWages.Read(journal, orin) switch
        {
            WageAccount.KitNamed => Offer("Tell Kit: “Orin wrote your name in the book.”", Named,
                "I’ve practised what I’ll say to the clerk. Comes out fine here. It’s that little window that shuts my throat."),
            WageAccount.KitProtected => Offer("Tell Kit: “Orin put his own name down.”", Protected,
                "See that step? From there I can hear every word at the window. Orin won’t have to shout for me."),
            _ => null
        };
    }
}
