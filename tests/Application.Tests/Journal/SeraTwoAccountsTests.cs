using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Inventory;
using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;
using Allrpcs.Domain.Persistence;

namespace Allrpcs.Application.Tests.Journal;

public sealed class SeraTwoAccountsTests
{
    private static JournalSnapshot Fresh() => JournalSaveStateRestorationProjection.Restore(
        new JournalSaveState(new CharacterId("seeker"), [], [], [], [], [], null)).Journal;

    private static JournalSnapshot Hear(JournalSnapshot current, string text, CharacterId? speaker = null,
        DialogueDeliveryMode? mode = null, bool heard = true)
    {
        speaker ??= RiversideNotebook.Washer;
        return HeardTestimonyTransition.Record(current, new DialogueEvent(
            new DialogueDelivery(new DialogueUtterance(speaker, text), mode ?? DialogueDeliveryMode.OrdinarySpeech),
            new DialogueAudienceSnapshot(speaker, heard ? [current.SeekerId] : [])));
    }

    [Fact]
    public void NeitherSourceAloneNorImitatedTestimonyOpensTheAccusation()
    {
        var fresh = Fresh();
        Assert.Null(SeraTwoAccounts.Read(Hear(fresh, LaundryAccount.Note), true));
        var tally = LaundryAccount.Record(fresh);
        Assert.Null(SeraTwoAccounts.Read(tally, false));
        var journal = Hear(tally, SeraTwoAccounts.Bell);
        journal = Hear(journal, SeraTwoAccounts.Ford, KitConversation.Speaker);
        journal = Hear(journal, SeraTwoAccounts.Ford + "?");
        journal = Hear(journal, SeraTwoAccounts.Ford, mode: DialogueDeliveryMode.Whispering);
        journal = Hear(journal, SeraTwoAccounts.Ford, heard: false);
        Assert.Equal(new SeraTwoAccounts(true, false, false), SeraTwoAccounts.Read(journal, true));
        Assert.False(SeraTwoAccounts.Read(journal, true)!.CanAskSquare);
    }

    [Theory]
    [InlineData(SeraTwoAccounts.Bell, SeraTwoAccounts.Ford)]
    [InlineData(SeraTwoAccounts.Ford, SeraTwoAccounts.Bell)]
    public void OnlyTwoDistinctRepliesUnlockTheSquare(string first, string second)
    {
        var once = Hear(LaundryAccount.Record(Fresh()), first);
        Assert.Same(once, Hear(once, first));
        Assert.False(SeraTwoAccounts.Read(once, true)!.CanAskSquare);
        var both = Hear(once, second);
        Assert.True(SeraTwoAccounts.Read(both, true)!.CanAskSquare);
        Assert.False(SeraTwoAccounts.Read(both, true)!.SquareHeard);
        var heard = Hear(both, SeraTwoAccounts.Square);
        var restored = JournalSaveStateRestorationProjection.Restore(
            JournalSaveStateCaptureProjection.Capture(heard, null)).Journal;
        Assert.Equal(new SeraTwoAccounts(true, true, true), SeraTwoAccounts.Read(restored, true));
        Assert.Same(both.Observations, heard.Observations);
        Assert.Same(both.Hypotheses, heard.Hypotheses);
    }
}
