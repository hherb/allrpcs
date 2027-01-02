using Allrpcs.Application.Journal;
using Allrpcs.Domain.Identifiers;
using Allrpcs.Domain.Persistence;

namespace Allrpcs.Application.Tests.Journal;

public sealed class SplitTallyTests
{
    private static JournalSnapshot Reload(JournalSnapshot journal) =>
        JournalSaveStateRestorationProjection.Restore(JournalSaveStateCaptureProjection.Capture(journal, null)).Journal;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OnlyTwoDistinctPiecesUnlockKitsQuestionAcrossRestores(bool rackFirst)
    {
        var fresh = JournalSaveStateRestorationProjection.Restore(
            new JournalSaveState(new CharacterId("seeker"), [], [], [], [], [], null)).Journal;
        var paper = LaundryAccount.Record(fresh);
        Assert.False(SplitTally.Matched(paper));
        Assert.Throws<ArgumentOutOfRangeException>(() => SplitTally.Record(fresh, LaundryAccount.Slip));
        var first = rackFirst ? SplitTally.Rack : SplitTally.Basket;
        var second = rackFirst ? SplitTally.Basket : SplitTally.Rack;
        var one = Reload(SplitTally.Record(paper, first));
        Assert.Same(one, SplitTally.Record(one, first));
        Assert.False(SplitTally.Matched(one));
        var both = SplitTally.Record(one, second);
        Assert.Same(one.Testimony, both.Testimony);
        Assert.Same(one.Hypotheses, both.Hypotheses);
        var restored = Reload(both);
        Assert.True(SplitTally.Matched(restored));
        Assert.Same(restored, SplitTally.Record(restored, second));
        Assert.Equal([LaundryAccount.Slip, first, second], restored.Observations.Entries.Select(e => e.ObjectId));
        Assert.False(SplitTally.Matched(Reload(one)));
    }
}
