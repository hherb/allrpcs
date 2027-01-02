using Allrpcs.Application.Journal;
using Allrpcs.Domain.Identifiers;
using Allrpcs.Domain.Perception;
using Allrpcs.Domain.Persistence;

namespace Allrpcs.Application.Tests.Journal;

public sealed class ValeRoadBookTests
{
    private static JournalSnapshot Fresh() => JournalSaveStateRestorationProjection.Restore(
        new JournalSaveState(new CharacterId("seeker"), [], [], [], [], [], null)).Journal;

    private static CharacterPerceptionSnapshot See(string who, VisibilityState state) =>
        new(new CharacterId(who), [new WorldObjectVisibility(new ObjectId("wagon-clue"), state)]);

    [Fact]
    public void OnlyTheSeekersIdentifiedStrapAndTheActualTagUnlockDirections()
    {
        var journal = ValeRoadBook.Read(LaundryAccount.Record(Fresh()));
        Assert.Same(journal, ValeRoadBook.Read(journal));
        Assert.Same(journal, ValeRoadBook.Write(journal, null, LetterStop.Bridge));
        Assert.Same(journal, ValeRoadBook.Write(journal, See("kit", VisibilityState.Identified), LetterStop.Wagon));
        Assert.Same(journal, ValeRoadBook.Write(journal, See("seeker", VisibilityState.Noticed), LetterStop.Wagon));
        var strap = See("seeker", VisibilityState.Identified);
        Assert.Equal(new ValeRoadBook(true, false, LetterStop.None), ValeRoadBook.Inspect(journal, strap));
        Assert.Equal(new ValeRoadBook(false, true, LetterStop.None), ValeRoadBook.Inspect(ShrineSignal.Read(journal), null));
    }

    [Theory]
    [InlineData(LetterStop.Wagon, LetterStop.Bridge)]
    [InlineData(LetterStop.Bridge, LetterStop.Wagon)]
    public void EitherAnswerRequiresTheBookAndExcludesAFollowUpOverwrite(LetterStop choice, LetterStop other)
    {
        var discoveries = ShrineSignal.Read(Fresh());
        var strap = See("seeker", VisibilityState.Identified);
        Assert.Same(discoveries, ValeRoadBook.Write(discoveries, strap, choice));
        var blank = ValeRoadBook.Read(discoveries);
        Assert.Same(blank, ValeRoadBook.Write(blank, strap, LetterStop.None));
        var after = ValeRoadBook.Write(blank, strap, choice);
        Assert.Same(blank.Testimony, after.Testimony);
        Assert.Same(blank.Hypotheses, after.Hypotheses);
        var restored = JournalSaveStateRestorationProjection.Restore(
            JournalSaveStateCaptureProjection.Capture(after, null)).Journal;
        Assert.Equal(choice, ValeRoadBook.Inspect(restored, null).Written);
        Assert.Same(restored, ValeRoadBook.Write(restored, strap, choice));
        Assert.Same(restored, ValeRoadBook.Write(restored, strap, other));
        Assert.Equal(LetterStop.None, ValeRoadBook.Inspect(blank, strap).Written);
        Assert.False(ShrineSignal.Answered(restored));
    }
}
