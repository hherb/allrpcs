using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Journal;
using Allrpcs.Domain.Identifiers;
using Godot;
using static Allrpcs.Game.MainFlowCheckSteps;

namespace Allrpcs.Game;

/// <summary>Play the square conversation and both ways of reporting Sera's words in Main.</summary>
public partial class OrinWatchOrderSmokeCheck : Node
{
    /// <inheritdoc />
    public override async void _Ready()
    {
        if (OS.GetEnvironment("ALLRPCS_ORIN_WATCH_ORDER_CHECK") != "1") { return; }
        try
        {
            await Frames(5);
            await Check();
            GD.Print("PASS: Orin and the nail: silence, private news, later posting, rewind, wages, wagon and treatment");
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
        var notice = main.GetNode<Node2D>("SquareOrder").GlobalPosition;
        var panel = main.GetNode<NellWagesPanel>("NellWages");
        var card = panel.GetNode<Control>("Shade/Card");
        var words = card.GetNode<Label>("Words");
        var journal = main.GetNode<JournalController>("JournalController");
        var dialogue = main.GetNode<DialogueEventController>("DialogueEventController");
        var saves = main.GetNode<SaveSnapshotJsonController>("SaveSnapshotJsonController");
        var inventory = main.GetNode<InventoryController>("InventoryController");
        var world = main.GetNode<WorldEventController>("WorldEventController");
        var state = main.GetNode<FirstPatientStateController>("FirstPatientStateController");
        var consultation = main.GetNode<OpeningRegionSageConsultationInputCoordinator>("OpeningRegionSageConsultationInputCoordinator");
        var orin = main.GetNode<TemporaryOrdinaryCharacterParticipantSource>(
            "TemporaryOrdinaryCharacterParticipantSource").Participants[1].Identity.Id;
        main.GetNode<FirstPatientStakesController>("FirstPatientStakesController").Active = true;
        Button Option(string name) => card.GetNode<Button>("Choices/" + name);
        string Capture() => saves.CaptureSerialized() ?? throw new InvalidOperationException("No checkpoint");
        int Count(string answer) => journal.Journal!.Testimony!.Entries.Count(e => e.SpeakerCharacterId == orin && e.Text == answer);
        async Task Visit(Vector2 point, Key key = Key.F)
        {
            seeker.GlobalPosition = point;
            await Frames();
            PressKey(key);
            await Frames();
        }
        void Fit()
        {
            Require(words.GetRect().End.Y <= card.GetNode<Label>("Status").Position.Y
                && Option("Leave").GetGlobalRect().End.X <= card.GetGlobalRect().End.X
                && card.GetNode<Label>("Order/Excerpt").GetRect().End.Y <= card.GetNode<Control>("Order").Size.Y,
                "Order, dialogue and topics fit");
        }
        async Task ShowNote(bool previouslyTold)
        {
            await Visit(notice);
            PressKey(Key.Left);
            PressKey(Key.Enter);
            PressKey(Key.Escape);
            Require(SquareOrder.Posted(journal.Journal!) && Count(OrinWatchOrder.Posted) == 0, "Posting is not telling");
            await Visit(sage, Key.K);
            Require(Option("Share").Text == "Show my posted note" && Option("Leave").HasFocus()
                && words.Text.Contains(previouslyTold ? "short way" : "thumb", StringComparison.Ordinal),
                "Orin remembers only what he was told");
            Fit();
            var before = journal.Journal!;
            var time = world.WorldTime;
            var truth = state.DiseaseTruth;
            var items = inventory.Ownerships;
            var point = Option("Share").GetGlobalRect().GetCenter();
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
            await Frames();
            Require(words.Text == OrinWatchOrder.Posted && Count(OrinWatchOrder.Posted) == 1
                && Count(OrinWatchOrder.Private) == (previouslyTold ? 1 : 0)
                && dialogue.LastOccurredEvent is { } speech && speech.Utterance.SpeakerCharacterId == orin
                && speech.Audience.ListenerCharacterIds.Contains(before.SeekerId)
                && ReferenceEquals(before.Observations, journal.Journal!.Observations)
                && ReferenceEquals(time, world.WorldTime) && ReferenceEquals(truth, state.DiseaseTruth)
                && ReferenceEquals(items, inventory.Ownerships) && main.ReadingPause.Active
                && !seeker.IsPhysicsProcessing(), "Posted reply in hearing with no other changes");
            Fit();
            string shown = Capture();
            Require(saves.TryRestoreSerialized(shown) && !panel.Visible && !main.ReadingPause.Active, "Restore dismisses");
            await Visit(sage, Key.K);
            Require(words.Text.Contains("by heart", StringComparison.Ordinal) && Count(OrinWatchOrder.Posted) == 1,
                "Posted reply remembered without another entry");
            PressKey(Key.Escape);
        }

        await Visit(sage, Key.K);
        Require(!panel.Visible && journal.Journal is not null, "Normal wagon introduction before reading");
        await Visit(notice);
        PressKey(Key.Escape);
        PressKey(Key.K);
        Require(!panel.Visible, "Cannot speak from the order");
        await Visit(sage, Key.K);
        Require(panel.Visible && !Option("Share").Visible && !Option("Wages").Visible && Option("Leave").HasFocus(),
            "Only the nail and original wagon topic");
        Option("Share").EmitSignal(BaseButton.SignalName.Pressed);
        PressKey(Key.Right);
        PressKey(Key.Enter);
        await Frames();
        Require(words.Text == OrinWatchOrder.Nail && Count(OrinWatchOrder.Nail) == 1 && Count(OrinWatchOrder.Private) == 0,
            "Orin owns the blood, no unearned news");
        Fit();
        Option("Wagon").EmitSignal(BaseButton.SignalName.Pressed);
        Require(!panel.Visible && main.GetNode<Label>("CommandOverlay/Panel/RecoveryStatus")
            .Text.StartsWith("Orin:", StringComparison.Ordinal), "Wagon still available");
        await Visit(new(1550, 222));
        PressKey(Key.Enter);
        PressKey(Key.Escape);
        await Visit(new(1790, 398));
        PressKey(Key.Enter);
        PressKey(Key.Escape);
        await Visit(new(2904, 904));
        foreach (var key in new[] { Key.Enter, Key.Up, Key.Enter, Key.Up, Key.Right, Key.Enter, Key.Up, Key.Left, Key.Enter, Key.Escape })
        {
            PressKey(key);
        }
        await Visit(sage, Key.K);
        Require(Option("Share").Text == "Tell him about Sera" && Option("Wages").Visible
            && words.Text.Contains("thumb", StringComparison.Ordinal), "No automatic disclosure after Redwick");
        Fit();
        Option("NameKit").EmitSignal(BaseButton.SignalName.Pressed);
        PressKey(Key.Enter);
        Require(!panel.Visible && Count(OrinWatchOrder.Private) == 0 && NellWages.Read(journal.Journal!, orin) == WageAccount.Undecided,
            "Leaving silently cannot settle the wage question");
        string silent = Capture();
        await Visit(sage, Key.K);
        PressKey(Key.Right);
        PressKey(Key.Right);
        PressKey(Key.Enter);
        await Frames();
        Require(words.Text == OrinWatchOrder.Private && Count(OrinWatchOrder.Private) == 1
            && !SquareOrder.Posted(journal.Journal!), "Tell privately without posting");
        Fit();
        var told = journal.Journal;
        Option("Share").EmitSignal(BaseButton.SignalName.Pressed);
        Require(ReferenceEquals(told, journal.Journal), "No duplicated reply");
        PressKey(Key.Escape);
        await ShowNote(true);
        Require(saves.TryRestoreSerialized(silent) && Count(OrinWatchOrder.Private) + Count(OrinWatchOrder.Posted) == 0,
            "Rewind to silence");
        await ShowNote(false);
        await Visit(sage, Key.K);
        Option("Wages").EmitSignal(BaseButton.SignalName.Pressed);
        Require(Option("NameKit").Visible && !Option("Share").Visible && Option("Leave").HasFocus(), "Wage handoff");
        PressKey(Key.Right);
        PressKey(Key.Right);
        PressKey(Key.Enter);
        Require(NellWages.Read(journal.Journal!, orin) == WageAccount.KitProtected, "Explicit choice still works");
        PressKey(Key.Escape);
        foreach (var id in new[] { "herb-patch-identified", "healer-examined-herb-patch", "healer-collected-herb-patch" })
        {
            Require(world.TryOccur(new WorldEventId(id)), "Gathering: " + id);
        }
        Require(inventory.TryTake(journal.Journal!.SeekerId, InventoryController.MoonwortLeaves), "Gathered moonwort");
        await Frames();
        PrepareAtStation(main, 7);
        Administer(main);
        await Frames(5);
        await Visit(sage, Key.K);
        Require(!panel.Visible && consultation.Consultation is not null, "Treatment still takes precedence");
    }

    private void PressKey(Key key)
    {
        foreach (bool down in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down }, true);
        }
    }

    private async Task Frames(int count = 3)
    {
        for (int i = 0; i < count; i++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    }
}
