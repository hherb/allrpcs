using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Diseases;
using Allrpcs.Domain.Identifiers;
using Godot;
using static Allrpcs.Game.MainFlowCheckSteps;

namespace Allrpcs.Game;

/// <summary>Drive the tally, Kit, Orin, both witness choices and the patient ending in Main.</summary>
public partial class NellWagesSmokeCheck : Node
{
    /// <inheritdoc />
    public override async void _Ready()
    {
        if (OS.GetEnvironment("ALLRPCS_NELL_WAGES_CHECK") != "1") { return; }
        try
        {
            await Frames(4);
            await Check();
            GD.Print("PASS: Nell’s wages: tally, Kit, deferral, both witnesses, restore, wagon and clinical priority");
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
        var sage = main.GetNode<Marker2D>("SageHearingPosition").GlobalPosition;
        var journal = main.GetNode<JournalController>("JournalController");
        var saves = main.GetNode<SaveSnapshotJsonController>("SaveSnapshotJsonController");
        var panel = main.GetNode<NellWagesPanel>("NellWages");
        var card = panel.GetNode<Control>("Shade/Card");
        var words = card.GetNode<Label>("Words");
        var lead = main.GetNode<Label>("CommandOverlay/Panel/NellLead");
        var world = main.GetNode<WorldEventController>("WorldEventController");
        var inventory = main.GetNode<InventoryController>("InventoryController");
        var stakes = main.GetNode<FirstPatientStakesController>("FirstPatientStakesController");
        var state = main.GetNode<FirstPatientStateController>("FirstPatientStateController");
        var sageInput = main.GetNode<OpeningRegionSageConsultationInputCoordinator>("OpeningRegionSageConsultationInputCoordinator");
        var orin = main.GetNode<TemporaryOrdinaryCharacterParticipantSource>(
            "TemporaryOrdinaryCharacterParticipantSource").Participants[1].Identity.Id;
        stakes.Active = true;
        Button Option(string name) => card.GetNode<Button>("Choices/" + name);
        string Capture() => saves.CaptureSerialized() ?? throw new InvalidOperationException("No checkpoint");
        WageAccount Account() => NellWages.Read(journal.Journal!, orin);
        int Replies() => journal.Journal!.Testimony!.Entries.Count(e => e.SpeakerCharacterId == orin
            && e.Text is NellWages.Named or NellWages.Protected);
        async Task Visit(Vector2 point, Key key)
        {
            seeker.GlobalPosition = point;
            await Frames(3);
            PressKey(key);
            await Frames(2);
        }

        await Visit(sage, Key.K);
        Require(!panel.Visible && journal.Journal!.Testimony!.Entries.Any(e => e.SpeakerCharacterId == orin),
            "Original introduction without Kit");
        await Visit(new(1550, 222), Key.F);
        PressKey(Key.Enter);
        PressKey(Key.Escape);
        string tallyOnly = Capture();
        await Visit(sage, Key.K);
        Require(!panel.Visible && !lead.Visible && Account() == WageAccount.Unavailable, "The written claim alone is insufficient");
        await Visit(new(1790, 398), Key.F);
        Require(main.GetNode<Button>("KitNorthBank/Conversation/Shade/Card/Topics/Pay").HasFocus(), "Payment topic");
        PressKey(Key.Enter);
        PressKey(Key.Escape);
        await Frames(3);
        Require(lead.Visible && Account() == WageAccount.Undecided, "Kit’s answer points back to the square");
        PressKey(Key.K);
        Require(!panel.Visible, "Cannot ask Orin from the bank");
        await Visit(sage + new Vector2(-40, 0), Key.K);
        Require(panel.Visible && Option("Leave").HasFocus() && !seeker.IsPhysicsProcessing()
            && main.ReadingPause.Active && !GetTree().Paused, "No disclosure by default; hold active");
        Require(words.GetRect().End.Y <= card.GetNode<Label>("Status").Position.Y
            && Option("Leave").GetGlobalRect().End.X < card.GetGlobalRect().End.X, "Question and choices fit");
        PressKey(Key.Enter);
        await Frames(2);
        Require(!panel.Visible && Replies() == 0 && seeker.IsPhysicsProcessing(), "Defer without a statement");
        PressKey(Key.K);
        Option("Wagon").EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
        Require(!panel.Visible && Replies() == 0 && main.GetNode<Label>("CommandOverlay/Panel/RecoveryStatus")
            .Text.StartsWith("Orin:", StringComparison.Ordinal), "Wagon route is still available");
        string pending = Capture();
        foreach (bool named in new[] { true, false })
        {
            Require(saves.TryRestoreSerialized(pending), "Restore undecided");
            await Frames(3);
            PressKey(Key.K);
            Require(panel.Visible && Account() == WageAccount.Undecided && Replies() == 0, "Both options return after rewind");
            var time = world.WorldTime;
            var truth = state.DiseaseTruth;
            var ownership = inventory.Ownerships;
            var before = journal.Journal!;
            PressKey(Key.Right);
            if (!named) { PressKey(Key.Right); }
            Require(Option(named ? "NameKit" : "Protect").HasFocus(), "Reach both choices by keyboard");
            PressKey(Key.Enter);
            Option(named ? "Protect" : "NameKit").EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(5);
            var expected = named ? WageAccount.KitNamed : WageAccount.KitProtected;
            Require(Account() == expected && Replies() == 1 && !Option("NameKit").Visible && !Option("Protect").Visible
                && words.Text == (named ? NellWages.Named : NellWages.Protected)
                && card.GetNode<Label>("Slip/Witness").Text == (named ? "Kit" : "Orin")
                && ReferenceEquals(before.Observations, journal.Journal!.Observations)
                && ReferenceEquals(before.Hypotheses, journal.Journal.Hypotheses)
                && ReferenceEquals(time, world.WorldTime) && ReferenceEquals(truth, state.DiseaseTruth)
                && ReferenceEquals(ownership, inventory.Ownerships) && sageInput.Consultation is null,
                "Exactly one attributed statement, no treatment, inventory, observation or time mutation");
            string decided = Capture();
            Require(saves.TryRestoreSerialized(decided) && !panel.Visible && !main.ReadingPause.Active, "Load dismisses the panel");
            await Frames(3);
            PressKey(Key.K);
            Require(panel.Visible && !lead.Visible && Account() == expected && Replies() == 1
                && !Option("Protect").Visible && words.Text == (named ? NellWages.Named : NellWages.Protected),
                "Revisit recalls the correct promise without repeating it");
            PressKey(Key.Escape);
            await Frames(2);
        }
        Require(saves.TryRestoreSerialized(tallyOnly) && Account() == WageAccount.Unavailable, "Rewind before Kit");
        Require(saves.TryRestoreSerialized(pending) && Account() == WageAccount.Undecided, "Unanswered case at treatment");
        await Frames(3);
        foreach (var id in new[] { "herb-patch-identified", "healer-examined-herb-patch", "healer-collected-herb-patch" })
        {
            Require(world.TryOccur(new WorldEventId(id)), "Gathering: " + id);
        }
        Require(inventory.TryTake(journal.Journal!.SeekerId, InventoryController.MoonwortLeaves), "Gathered moonwort");
        await Frames(2);
        PrepareAtStation(main, 7);
        Administer(main);
        await Frames(5);
        await Visit(sage, Key.K);
        Require(!panel.Visible && !lead.Visible && stakes.Outcome == FirstPatientSliceOutcome.Completed
            && sageInput.Consultation is not null, "Clinical consultation takes precedence without settling Nell’s account");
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
