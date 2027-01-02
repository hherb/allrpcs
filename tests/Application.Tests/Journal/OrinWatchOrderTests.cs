using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Inventory;
using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;
using Allrpcs.Domain.Persistence;

namespace Allrpcs.Application.Tests.Journal;

public sealed class OrinWatchOrderTests
{
    private static readonly CharacterId Orin = new("village-sage");
    private static JournalSnapshot Fresh() => JournalSaveStateRestorationProjection.Restore(
        new JournalSaveState(new CharacterId("seeker"), [], [], [], [], [], null)).Journal;

    private static JournalSnapshot Hear(JournalSnapshot journal, CharacterId speaker, string text,
        DialogueDeliveryMode? mode = null, bool heard = true) =>
        HeardTestimonyTransition.Record(journal, new DialogueEvent(
            new DialogueDelivery(new DialogueUtterance(speaker, text), mode ?? DialogueDeliveryMode.OrdinarySpeech),
            new DialogueAudienceSnapshot(speaker, heard ? [journal.SeekerId] : [])));

    [Fact]
    public void TheOrderUnlocksTheNailButNotSerasNews()
    {
        var fresh = Fresh();
        Assert.Null(OrinWatchOrder.Read(Hear(fresh, RiversideNotebook.Washer, SeraTwoAccounts.Square), Orin));
        var read = SquareOrder.Read(fresh);
        var topic = OrinWatchOrder.Read(read, Orin)!;
        Assert.Null(topic.News);
        Assert.Equal(topic, OrinWatchOrder.Read(Hear(read, KitConversation.Speaker, SeraTwoAccounts.Square), Orin));
        Assert.Equal(topic, OrinWatchOrder.Read(Hear(read, Orin, OrinWatchOrder.Nail, heard: false), Orin));
        Assert.NotEqual(topic.Opening, OrinWatchOrder.Read(Hear(read, Orin, OrinWatchOrder.Nail), Orin)!.Opening);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OnlyTheRelevantReplySpokenByOrinCounts(bool posted)
    {
        var read = SquareOrder.Read(Fresh());
        var ready = Hear(read, RiversideNotebook.Washer, SeraTwoAccounts.Square);
        if (posted) { ready = SquareOrder.Post(ready); }
        var topic = OrinWatchOrder.Read(ready, Orin)!;
        string line = posted ? OrinWatchOrder.Posted : OrinWatchOrder.Private;
        Assert.Equal(line, topic.News);
        Assert.False(topic.Told);
        Assert.Equal(OrinWatchOrder.Read(read, Orin)!.Opening, topic.Opening);
        Assert.Equal(topic, OrinWatchOrder.Read(Hear(ready, KitConversation.Speaker, line), Orin));
        Assert.Equal(topic, OrinWatchOrder.Read(Hear(ready, Orin, line, DialogueDeliveryMode.Whispering), Orin));
        Assert.Equal(topic, OrinWatchOrder.Read(Hear(ready, Orin, line + "?"), Orin));
        Assert.Equal(topic, OrinWatchOrder.Read(Hear(ready, Orin, line, heard: false), Orin));
        var answered = Hear(ready, Orin, line);
        Assert.True(OrinWatchOrder.Read(answered, Orin)!.Told);
        Assert.Same(answered, Hear(answered, Orin, line));
        Assert.Same(ready.Observations, answered.Observations);
    }

    [Fact]
    public void PostingAfterAPrivateConversationDoesNotDiscloseTheNewSheet()
    {
        var ready = Hear(SquareOrder.Read(Fresh()), RiversideNotebook.Washer, SeraTwoAccounts.Square);
        var told = Hear(ready, Orin, OrinWatchOrder.Private);
        var posted = SquareOrder.Post(told);
        var restored = JournalSaveStateRestorationProjection.Restore(
            JournalSaveStateCaptureProjection.Capture(posted, null)).Journal;
        var pending = OrinWatchOrder.Read(restored, Orin)!;
        Assert.Equal(OrinWatchOrder.Read(told, Orin)!.Opening, pending.Opening);
        Assert.Equal(OrinWatchOrder.Posted, pending.News);
        Assert.False(pending.Told);
        var shown = OrinWatchOrder.Read(Hear(restored, Orin, OrinWatchOrder.Posted), Orin)!;
        Assert.True(shown.Told);
        Assert.NotEqual(pending.Opening, shown.Opening);
    }
}
