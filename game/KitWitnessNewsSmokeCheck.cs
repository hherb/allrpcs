using Allrpcs.Application.Dialogue;
using Allrpcs.Domain.Dialogue;
using Godot;
using static Allrpcs.Game.MainFlowCheckSteps;

namespace Allrpcs.Game;

/// <summary>Drive both returns to Kit, including not telling him, in a disposable Main.</summary>
public partial class KitWitnessNewsSmokeCheck : Node
{
    /// <inheritdoc />
    public override async void _Ready()
    {
        if (OS.GetEnvironment("ALLRPCS_KIT_WITNESS_NEWS_CHECK") != "1") { return; }
        try
        {
            await Frames(4);
            await Check();
            GD.Print("PASS: Kit’s wage-book news: silence, keyboard, mouse, testimony, both witnesses and rewind");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private async Task Check()
    {
        var main = GetParent<Main>();
        var seeker = main.GetNode<Seeker>("Seeker");
        var sage = main.GetNode<Marker2D>("SageHearingPosition").GlobalPosition + new Vector2(-40, 0);
        var bank = new Vector2(1790, 398);
        var journal = main.GetNode<JournalController>("JournalController");
        var saves = main.GetNode<SaveSnapshotJsonController>("SaveSnapshotJsonController");
        var panel = main.GetNode<CanvasLayer>("KitNorthBank/Conversation");
        var card = panel.GetNode<Control>("Shade/Card");
        var words = card.GetNode<Label>("Words");
        var status = card.GetNode<Label>("Status");
        var news = card.GetNode<Button>("News");
        var pay = card.GetNode<Button>("Topics/Pay");
        var dialogue = main.GetNode<DialogueEventController>("DialogueEventController");
        var world = main.GetNode<WorldEventController>("WorldEventController");
        var state = main.GetNode<FirstPatientStateController>("FirstPatientStateController");
        var inventory = main.GetNode<InventoryController>("InventoryController");
        var orin = main.GetNode<TemporaryOrdinaryCharacterParticipantSource>(
            "TemporaryOrdinaryCharacterParticipantSource").Participants[1].Identity.Id;
        main.GetNode<FirstPatientStakesController>("FirstPatientStakesController").Active = true;
        string Capture() => saves.CaptureSerialized() ?? throw new InvalidOperationException("No checkpoint");
        int Replies() => journal.Journal!.Testimony!.Entries.Count(e => e.SpeakerCharacterId == KitConversation.Speaker
            && e.Text is KitWitnessNews.Named or KitWitnessNews.Protected);
        async Task Visit(Vector2 point, Key key = Key.F)
        {
            seeker.GlobalPosition = point;
            await Frames(3);
            PressKey(key);
            await Frames(3);
        }
        void Fit()
        {
            Require(words.GetRect().End.Y <= news.Position.Y && news.GetRect().End.X <= status.Position.X
                && news.GetRect().End.Y <= card.GetNode<Control>("Topics").Position.Y
                && status.GetRect().End.X <= card.GetNode<Control>("Portrait").Position.X, "News fits beside Kit");
        }

        await Visit(new(1550, 222));
        PressKey(Key.Enter);
        PressKey(Key.Escape);
        await Visit(bank);
        Require(pay.HasFocus() && !news.Visible, "No news from the slip alone");
        PressKey(Key.Enter);
        PressKey(Key.Escape);
        await Visit(sage, Key.K);
        PressKey(Key.Enter);
        await Visit(bank);
        var deferred = journal.Journal!;
        var greeting = words.Text;
        news.EmitSignal(BaseButton.SignalName.Pressed);
        Require(panel.Visible && !news.Visible && ReferenceEquals(deferred, journal.Journal)
            && NellWages.Read(deferred, orin) == WageAccount.Undecided, "Deferring gives Kit no news");
        PressKey(Key.Escape);
        string pending = Capture();
        string? lastRevisit = null;
        foreach (bool named in new[] { true, false })
        {
            Require(saves.TryRestoreSerialized(pending) && Replies() == 0, "Rewind to before Orin");
            await Visit(sage, Key.K);
            PressKey(Key.Right);
            if (!named) { PressKey(Key.Right); }
            PressKey(Key.Enter);
            PressKey(Key.Escape);
            var expected = named ? WageAccount.KitNamed : WageAccount.KitProtected;
            var reply = named ? KitWitnessNews.Named : KitWitnessNews.Protected;
            var decided = journal.Journal!;
            Require(NellWages.Read(decided, orin) == expected, "Orin gave the chosen answer");
            await Visit(bank);
            Require(panel.Visible && pay.HasFocus() && words.Text == greeting && news.Visible
                && news.Text.Contains(named ? "your name" : "his own name", StringComparison.Ordinal),
                "The choice is offered but not revealed by the greeting");
            Fit();
            PressKey(Key.Up);
            Require(news.HasFocus(), "Reach disclosure from the earlier questions");
            PressKey(Key.Escape);
            Require(ReferenceEquals(decided, journal.Journal) && Replies() == 0, "Leave silently even with news focused");
            string untold = Capture();
            Require(saves.TryRestoreSerialized(untold), "Restore silent visit");
            await Visit(bank);
            Require(words.Text == greeting && pay.HasFocus() && news.Visible, "Still untold");
            var before = journal.Journal!;
            var time = world.WorldTime;
            var truth = state.DiseaseTruth;
            var ownership = inventory.Ownerships;
            if (named)
            {
                PressKey(Key.Up);
                PressKey(Key.Enter);
            }
            else
            {
                var point = news.GetGlobalRect().GetCenter();
                GetViewport().PushInput(new InputEventMouseMotion { Position = point, GlobalPosition = point }, true);
                foreach (bool down in new[] { true, false })
                {
                    GetViewport().PushInput(new InputEventMouseButton
                    {
                        ButtonIndex = MouseButton.Left,
                        Pressed = down,
                        Position = point,
                        GlobalPosition = point
                    }, true);
                }
            }
            await Frames(5);
            var after = journal.Journal!;
            Require(words.Text == reply && Replies() == 1 && dialogue.LastOccurredEvent is { } speech
                && speech.Delivery.Utterance.SpeakerCharacterId == KitConversation.Speaker
                && speech.Delivery.Utterance.Text == reply && speech.Delivery.Mode == DialogueDeliveryMode.OrdinarySpeech
                && speech.Audience.ListenerCharacterIds.Contains(after.SeekerId), "Kit answers in the Seeker’s hearing");
            Require(main.ReadingPause.Active && !seeker.IsPhysicsProcessing() && !GetTree().Paused
                && ReferenceEquals(time, world.WorldTime) && ReferenceEquals(truth, state.DiseaseTruth)
                && ReferenceEquals(ownership, inventory.Ownerships) && ReferenceEquals(before.Observations, after.Observations)
                && NellWages.Read(after, orin) == expected, "Clock, treatment, inventory and Orin’s statement preserved");
            Fit();
            news.EmitSignal(BaseButton.SignalName.Pressed);
            Require(ReferenceEquals(after, journal.Journal) && status.Text == "Already in Testimony", "No duplicate");
            var told = Capture();
            Require(saves.TryRestoreSerialized(told) && !panel.Visible && !main.ReadingPause.Active, "Load releases modal");
            await Visit(bank);
            Require(words.Text == KitWitnessNews.Read(journal.Journal!, orin)!.Revisit && words.Text != greeting
                && words.Text != lastRevisit && Replies() == 1, "Distinct memory after disclosure");
            lastRevisit = words.Text;
            PressKey(Key.Enter);
            Require(words.Text == KitConversation.PaymentAnswer(after) && Replies() == 1, "Payment topic still works");
            Require(saves.TryRestoreSerialized(untold), "Rewind across disclosure");
            await Visit(bank);
            Require(words.Text == greeting && news.Visible && Replies() == 0, "Rewind removes only the news");
            PressKey(Key.Escape);
        }
    }

    private void PressKey(Key key)
    {
        foreach (bool pressed in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed }, true);
        }
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    }
}
