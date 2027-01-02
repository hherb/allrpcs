using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;
using Allrpcs.Domain.Persistence;

namespace Allrpcs.Application.Tests.Journal;

public sealed class ShrineSignalTests
{
    private static readonly CharacterId Orin = new("village-sage");
    private static JournalSnapshot Fresh() => JournalSaveStateRestorationProjection.Restore(
        new JournalSaveState(new CharacterId("seeker"), [], [], [], [], [], null)).Journal;

    private static JournalSnapshot Hear(JournalSnapshot journal, CharacterId speaker,
        string line = ShrineSignal.OrinReply, DialogueDeliveryMode? mode = null, bool heard = true) =>
        HeardTestimonyTransition.Record(journal, new DialogueEvent(
            new DialogueDelivery(new DialogueUtterance(speaker, line), mode ?? DialogueDeliveryMode.OrdinarySpeech),
            new DialogueAudienceSnapshot(speaker, heard ? [journal.SeekerId] : [])));

    [Fact]
    public void TheTagAndOrinsOwnExplanationAreBothRequired()
    {
        var fresh = Fresh();
        var news = Hear(fresh, Orin);
        Assert.Same(news, ShrineSignal.Answer(news, Orin));
        var read = ShrineSignal.Read(fresh);
        Assert.Same(read, ShrineSignal.Read(read));
        Assert.Same(read, ShrineSignal.Answer(read, Orin));
        var wrong = Hear(read, new CharacterId("kit"));
        wrong = Hear(wrong, Orin, ShrineSignal.OrinReply + "?");
        wrong = Hear(wrong, Orin, mode: DialogueDeliveryMode.Whispering);
        wrong = Hear(wrong, Orin, heard: false);
        Assert.False(ShrineSignal.Understood(wrong, Orin));
        Assert.Same(wrong, ShrineSignal.Answer(wrong, Orin));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OnlyACompletedSignalSurvivesInTheJournal(bool basketFirst)
    {
        var start = LaundryAccount.Record(Fresh());
        var both = basketFirst ? Hear(ShrineSignal.Read(start), Orin) : ShrineSignal.Read(Hear(start, Orin));
        Assert.False(ShrineSignal.Answered(both));
        var sent = ShrineSignal.Answer(both, Orin);
        Assert.Same(both.Testimony, sent.Testimony);
        Assert.Same(both.Hypotheses, sent.Hypotheses);
        var restored = JournalSaveStateRestorationProjection.Restore(
            JournalSaveStateCaptureProjection.Capture(sent, null)).Journal;
        Assert.True(ShrineSignal.Answered(restored));
        Assert.Same(restored, ShrineSignal.Read(restored));
        Assert.Same(restored, ShrineSignal.Answer(restored, Orin));
        Assert.Equal([LaundryAccount.Slip, ShrineSignal.Tag, ShrineSignal.Knots],
            restored.Observations.Entries.Select(entry => entry.ObjectId));
        Assert.False(ShrineSignal.Answered(both));
    }
}
