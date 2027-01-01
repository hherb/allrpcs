using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;
using Allrpcs.Domain.Persistence;

namespace Allrpcs.Application.Tests.Journal;

public sealed class KitWitnessNewsTests
{
    private static readonly CharacterId Orin = new("village-sage");
    private static readonly CharacterId Kit = KitConversation.Speaker;

    private static JournalSnapshot Hear(JournalSnapshot journal, CharacterId speaker, string line,
        DialogueDeliveryMode? mode = null, bool heard = true) =>
        HeardTestimonyTransition.Record(journal, new DialogueEvent(
            new DialogueDelivery(new DialogueUtterance(speaker, line), mode ?? DialogueDeliveryMode.OrdinarySpeech),
            new DialogueAudienceSnapshot(speaker, heard ? [journal.SeekerId] : [])));

    [Theory]
    [InlineData(NellWages.Named, KitWitnessNews.Named, KitWitnessNews.Protected)]
    [InlineData(NellWages.Protected, KitWitnessNews.Protected, KitWitnessNews.Named)]
    public void AnOfferIsNotDisclosure(string decision, string reply, string opposite)
    {
        var fresh = JournalSaveStateRestorationProjection.Restore(
            new JournalSaveState(new CharacterId("seeker"), [], [], [], [], [], null)).Journal;
        var read = LaundryAccount.Record(fresh);
        var paid = Hear(read, Kit, KitConversation.PaymentAnswer(read)!);
        Assert.Null(KitWitnessNews.Read(Hear(read, Orin, decision), Orin));
        Assert.Null(KitWitnessNews.Read(paid, Orin));
        Assert.Null(KitWitnessNews.Read(Hear(paid, Kit, decision), Orin));
        var before = Hear(paid, Orin, decision);
        var offer = KitWitnessNews.Read(before, Orin)!;
        Assert.Equal(reply, offer.Reply);
        Assert.Null(offer.Revisit);
        Assert.Equal(offer, KitWitnessNews.Read(Hear(before, Orin, reply), Orin));
        Assert.Equal(offer, KitWitnessNews.Read(Hear(before, Kit, opposite), Orin));
        Assert.Equal(offer, KitWitnessNews.Read(Hear(before, Kit, reply + "?"), Orin));
        Assert.Equal(offer, KitWitnessNews.Read(Hear(before, Kit, reply, DialogueDeliveryMode.Whispering), Orin));
        Assert.Equal(offer, KitWitnessNews.Read(Hear(before, Kit, reply, heard: false), Orin));
        var after = Hear(before, Kit, reply);
        Assert.Same(after, Hear(after, Kit, reply));
        var restored = JournalSaveStateRestorationProjection.Restore(
            JournalSaveStateCaptureProjection.Capture(after, null)).Journal;
        Assert.NotNull(KitWitnessNews.Read(restored, Orin)!.Revisit);
        Assert.Equal(offer, KitWitnessNews.Read(before, Orin));
    }
}
