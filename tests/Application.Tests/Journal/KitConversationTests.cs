using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;
using Allrpcs.Domain.Persistence;

namespace Allrpcs.Application.Tests.Journal;

public sealed class KitConversationTests
{
    private static JournalSnapshot Fresh() => JournalSaveStateRestorationProjection.Restore(
        new JournalSaveState(new CharacterId("seeker"), [], [], [], [], [], null)).Journal;

    private static JournalSnapshot Hear(JournalSnapshot journal, CharacterId speaker, string line) =>
        HeardTestimonyTransition.Record(journal, new DialogueEvent(
            new DialogueDelivery(new DialogueUtterance(speaker, line), DialogueDeliveryMode.OrdinarySpeech),
            new DialogueAudienceSnapshot(speaker, [journal.SeekerId])));

    [Fact]
    public void SpokenWordsAloneDoNotUnlockThePaymentQuestion()
    {
        var fresh = Fresh();
        var heard = Hear(fresh, KitConversation.Speaker, KitConversation.Shirt);
        var quoted = Hear(heard, new CharacterId("another-washer"), LaundryAccount.Note);
        Assert.Null(KitConversation.PaymentAnswer(quoted));
        Assert.NotEqual(KitConversation.Greeting(fresh), KitConversation.Greeting(heard));
        Assert.NotNull(KitConversation.PaymentAnswer(LaundryAccount.Record(quoted)));
    }

    [Fact]
    public void OnlyKitCanGiveTheRememberedAnswerAndItSurvivesRestore()
    {
        var read = LaundryAccount.Record(Fresh());
        var reply = KitConversation.PaymentAnswer(read)!;
        var other = Hear(read, new CharacterId("another-washer"), reply);
        Assert.Equal(KitConversation.Greeting(read), KitConversation.Greeting(other));
        var answered = Hear(other, KitConversation.Speaker, reply);
        Assert.Same(answered, Hear(answered, KitConversation.Speaker, reply));
        var restored = JournalSaveStateRestorationProjection.Restore(
            JournalSaveStateCaptureProjection.Capture(answered, null)).Journal;
        Assert.NotEqual(KitConversation.Greeting(read), KitConversation.Greeting(restored));
        Assert.Equal(KitConversation.Greeting(answered), KitConversation.Greeting(restored));
        Assert.Equal(reply, KitConversation.PaymentAnswer(restored));
        Assert.Empty(restored.Hypotheses!.Entries);
    }
}
