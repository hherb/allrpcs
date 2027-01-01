using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;
using Allrpcs.Domain.Persistence;

namespace Allrpcs.Application.Tests.Journal;

public sealed class NellWagesTests
{
    private static readonly CharacterId Orin = new("village-sage");
    private static JournalSnapshot Fresh() => JournalSaveStateRestorationProjection.Restore(
        new JournalSaveState(new CharacterId("seeker"), [], [], [], [], [], null)).Journal;

    private static JournalSnapshot Hear(JournalSnapshot journal, CharacterId speaker, string line) =>
        HeardTestimonyTransition.Record(journal, new DialogueEvent(
            new DialogueDelivery(new DialogueUtterance(speaker, line), DialogueDeliveryMode.OrdinarySpeech),
            new DialogueAudienceSnapshot(speaker, [journal.SeekerId])));

    [Fact]
    public void RequiresTheActualSlipAndKitsOwnPaymentAnswer()
    {
        var fresh = Fresh();
        var read = LaundryAccount.Record(fresh);
        string payment = KitConversation.PaymentAnswer(read)!;
        Assert.Equal(WageAccount.Unavailable, NellWages.Read(read, Orin));
        Assert.Equal(WageAccount.Unavailable, NellWages.Read(Hear(fresh, KitConversation.Speaker, payment), Orin));
        Assert.Equal(WageAccount.Unavailable, NellWages.Read(Hear(read, Orin, payment), Orin));
        Assert.Equal(WageAccount.Unavailable, NellWages.Read(Hear(read, KitConversation.Speaker, KitConversation.Shirt), Orin));
        var eligible = Hear(read, KitConversation.Speaker, payment);
        Assert.Equal(WageAccount.Undecided, NellWages.Read(eligible, Orin));
        Assert.Equal(WageAccount.Undecided, NellWages.Read(Hear(eligible, KitConversation.Speaker, NellWages.Named), Orin));
    }

    [Theory]
    [InlineData(NellWages.Named, WageAccount.KitNamed)]
    [InlineData(NellWages.Protected, WageAccount.KitProtected)]
    public void OnlyOrinsHeardAnswerCarriesTheDecisionAcrossSave(string reply, WageAccount expected)
    {
        var read = LaundryAccount.Record(Fresh());
        var before = Hear(read, KitConversation.Speaker, KitConversation.PaymentAnswer(read)!);
        var after = Hear(before, Orin, reply);
        Assert.Same(after, Hear(after, Orin, reply));
        Assert.Same(before.Observations, after.Observations);
        Assert.Same(before.Hypotheses, after.Hypotheses);
        var restored = JournalSaveStateRestorationProjection.Restore(
            JournalSaveStateCaptureProjection.Capture(after, null)).Journal;
        Assert.Equal(expected, NellWages.Read(restored, Orin));
        Assert.Equal(WageAccount.Undecided, NellWages.Read(before, Orin));
    }
}
