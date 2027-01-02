using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;
using Allrpcs.Domain.Persistence;
using Account = Allrpcs.Application.Dialogue.ClerksWindowAccount;

namespace Allrpcs.Application.Tests.Journal;

public sealed class ClerksWindowAccountTests
{
    private static JournalSnapshot Fresh() => JournalSaveStateRestorationProjection.Restore(
        new JournalSaveState(new CharacterId("seeker"), [], [], [], [], [], null)).Journal;

    private static JournalSnapshot Hear(JournalSnapshot journal, CharacterId speaker, string text,
        DialogueDeliveryMode? mode = null, bool heard = true) =>
        HeardTestimonyTransition.Record(journal, new DialogueEvent(
            new DialogueDelivery(new DialogueUtterance(speaker, text), mode ?? DialogueDeliveryMode.OrdinarySpeech),
            new DialogueAudienceSnapshot(speaker, heard ? [journal.SeekerId] : [])));

    [Fact]
    public void TheChargeAndTwoPiecesAreNotKitsExplanation()
    {
        var paper = LaundryAccount.Record(Fresh());
        var asked = Hear(paper, Account.Clerk, Account.Charge);
        Assert.True(Account.Read(asked).Asked);
        var one = SplitTally.Record(asked, SplitTally.Basket);
        Assert.False(Account.Read(Hear(one, KitConversation.Speaker, SplitTally.Reply)).CanChallenge);
        var both = SplitTally.Record(one, SplitTally.Rack);
        Assert.True(Account.Read(both).BothPieces);
        var wrong = Hear(both, Account.Clerk, SplitTally.Reply);
        wrong = Hear(wrong, KitConversation.Speaker, SplitTally.Reply, heard: false);
        wrong = Hear(wrong, KitConversation.Speaker, SplitTally.Reply, DialogueDeliveryMode.Whispering);
        wrong = Hear(wrong, KitConversation.Speaker, SplitTally.Reply + "?");
        Assert.False(Account.Read(wrong).CanChallenge);
        Assert.Same(wrong, Account.FileClaim(wrong, ClaimPlace.Posted));
        var ready = Hear(both, KitConversation.Speaker, SplitTally.Reply);
        Assert.True(Account.Read(ready).CanChallenge);
        var fake = Hear(ready, KitConversation.Speaker, Account.Admission);
        fake = Hear(fake, Account.Clerk, Account.Admission, DialogueDeliveryMode.Whispering);
        fake = Hear(fake, Account.Clerk, Account.Admission, heard: false);
        Assert.False(Account.Read(fake).Offered);
        Assert.Same(fake, Account.FileClaim(fake, ClaimPlace.Sealed));
    }

    [Theory]
    [InlineData(ClaimPlace.Sealed, ClaimPlace.Posted)]
    [InlineData(ClaimPlace.Posted, ClaimPlace.Sealed)]
    public void OnlyOneClaimSurvivesRegardlessOfAFirstVisit(ClaimPlace place, ClaimPlace other)
    {
        var both = SplitTally.Record(SplitTally.Record(Fresh(), SplitTally.Rack), SplitTally.Basket);
        var ready = Hear(both, KitConversation.Speaker, SplitTally.Reply);
        var offer = Hear(ready, Account.Clerk, Account.Admission);
        Assert.False(Account.Read(offer).Asked);
        Assert.Same(offer, Account.FileClaim(offer, ClaimPlace.None));
        Assert.Same(offer, Account.FileClaim(offer, (ClaimPlace)99));
        var filed = Account.FileClaim(offer, place);
        Assert.Same(offer.Testimony, filed.Testimony);
        Assert.Same(offer.Hypotheses, filed.Hypotheses);
        var restored = JournalSaveStateRestorationProjection.Restore(
            JournalSaveStateCaptureProjection.Capture(filed, null)).Journal;
        Assert.Equal(place, Account.Read(restored).Filed);
        Assert.Same(restored, Account.FileClaim(restored, other));
        Assert.Same(restored, Account.FileClaim(restored, place));
        var claim = Assert.Single(restored.Observations.Entries.Where(e => e.Description == Account.Claim));
        Assert.DoesNotContain("Kit", claim.Description, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(ClaimPlace.None, Account.Read(offer).Filed);
    }
}
