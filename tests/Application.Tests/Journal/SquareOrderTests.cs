using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Inventory;
using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;
using Allrpcs.Domain.Persistence;

namespace Allrpcs.Application.Tests.Journal;

public sealed class SquareOrderTests
{
    private static JournalSnapshot Fresh() => JournalSaveStateRestorationProjection.Restore(
        new JournalSaveState(new CharacterId("seeker"), [], [], [], [], [], null)).Journal;

    private static JournalSnapshot Hear(JournalSnapshot journal, string line, CharacterId? speaker = null,
        DialogueDeliveryMode? mode = null, bool heard = true)
    {
        speaker ??= RiversideNotebook.Washer;
        return HeardTestimonyTransition.Record(journal, new DialogueEvent(
            new DialogueDelivery(new DialogueUtterance(speaker, line), mode ?? DialogueDeliveryMode.OrdinarySpeech),
            new DialogueAudienceSnapshot(speaker, heard ? [journal.SeekerId] : [])));
    }

    [Fact]
    public void RequiresTheNoticeAndSeraSpeakingForHerselfAboutTheSquare()
    {
        var fresh = Fresh();
        Assert.False(SquareOrder.CanPost(Hear(fresh, SeraTwoAccounts.Square)));
        var read = SquareOrder.Read(fresh);
        Assert.Same(read, SquareOrder.Read(read));
        Assert.Same(read, SquareOrder.Post(read));
        var first = Hear(Hear(read, SeraTwoAccounts.Bell), SeraTwoAccounts.Ford);
        var wrong = Hear(first, SeraTwoAccounts.Square, KitConversation.Speaker);
        wrong = Hear(wrong, SeraTwoAccounts.Square + "?");
        wrong = Hear(wrong, SeraTwoAccounts.Square, mode: DialogueDeliveryMode.Whispering);
        wrong = Hear(wrong, SeraTwoAccounts.Square, heard: false);
        Assert.Same(wrong, SquareOrder.Post(wrong));
        Assert.False(SquareOrder.Posted(wrong));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OnlyPostingChangesTheSecondSheet(bool orderFirst)
    {
        var start = LaundryAccount.Record(Fresh());
        var ready = orderFirst ? Hear(SquareOrder.Read(start), SeraTwoAccounts.Square)
            : SquareOrder.Read(Hear(start, SeraTwoAccounts.Square));
        Assert.True(SquareOrder.CanPost(ready));
        Assert.False(SquareOrder.Posted(ready));
        var posted = SquareOrder.Post(ready);
        Assert.Same(ready.Testimony, posted.Testimony);
        Assert.Same(ready.Hypotheses, posted.Hypotheses);
        Assert.Same(ready.OpenQuestions, posted.OpenQuestions);
        var restored = JournalSaveStateRestorationProjection.Restore(
            JournalSaveStateCaptureProjection.Capture(posted, null)).Journal;
        Assert.True(SquareOrder.Posted(restored));
        Assert.Same(restored, SquareOrder.Post(restored));
        Assert.Same(restored, SquareOrder.Read(restored));
        Assert.Equal([LaundryAccount.Slip, SquareOrder.Notice, SquareOrder.Reply],
            restored.Observations.Entries.Select(entry => entry.ObjectId));
        Assert.True(SquareOrder.CanPost(ready));
    }
}
