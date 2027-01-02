using Allrpcs.Application.Journal;
using Godot;
using static Allrpcs.Game.MainFlowCheckSteps;

namespace Allrpcs.Game;

/// <summary>Walk from the square and follow the carter's two-knot message in either order.</summary>
public partial class ShrineSignalSmokeCheck : Node
{
    /// <inheritdoc />
    public override async void _Ready()
    {
        if (OS.GetEnvironment("ALLRPCS_SHRINE_SIGNAL_CHECK") != "1") { return; }
        try
        {
            await Frames(6);
            await Check();
            GD.Print("PASS: Shrine road: walk from spawn, both orders, Orin, undo, signal, journal and rewind");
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
        var walk = main.GetNode<SeekerClickWalk>("SeekerClickWalk");
        var basket = main.GetNode<ShrineBasket>("ShrineBasket");
        var reader = basket.GetNode<CanvasLayer>("Reader");
        var card = reader.GetNode<Control>("Shade/Card");
        var signal = basket.GetNode<Node2D>("Signal");
        var lead = main.GetNode<Label>("CommandOverlay/Panel/ShrineLead");
        var journal = main.GetNode<JournalController>("JournalController");
        var saves = main.GetNode<SaveSnapshotJsonController>("SaveSnapshotJsonController");
        var world = main.GetNode<WorldEventController>("WorldEventController");
        var inventory = main.GetNode<InventoryController>("InventoryController");
        var patient = main.GetNode<FirstPatientStateController>("FirstPatientStateController");
        var orin = main.GetNode<TemporaryOrdinaryCharacterParticipantSource>(
            "TemporaryOrdinaryCharacterParticipantSource").Participants[1].Identity.Id;
        var tie = card.GetNode<Button>("Tie");
        var undo = card.GetNode<Button>("Undo");
        var finish = card.GetNode<Button>("Finish");
        var leave = card.GetNode<Button>("Leave");
        string Capture() => saves.CaptureSerialized() ?? throw new InvalidOperationException("No checkpoint");
        async Task Move(Vector2 point)
        {
            seeker.GlobalPosition = point;
            await Frames(4);
        }
        async Task Walk(Vector2 target)
        {
            var click = seeker.GetCanvasTransform() * target;
            Require(GetViewport().GetVisibleRect().HasPoint(click), $"Offscreen {target} at {click}");
            Click(click);
            Require(walk.Active, $"Click {target} blocked at {click} from {seeker.GlobalPosition}");
            for (int i = 0; i < 240 && walk.Active; i++) { await Frames(1); }
            await Frames(3);
            Require(!walk.Active && seeker.GlobalPosition.DistanceTo(target) <= 1,
                $"Walk to {target} stopped at {seeker.GlobalPosition}: rejected={walk.Rejected}");
        }
        void Fit()
        {
            Require(card.GetNode<Label>("Tag").GetRect().End.Y <= card.GetNode<Label>("Status").Position.Y
                && card.GetNode<Label>("Status").GetRect().End.Y <= leave.Position.Y
                && leave.GetRect().End.X <= card.Size.X, "Basket tag, directions and controls fit");
        }

        main.GetNode<Healer>("Healer").CommandWait();
        Require(main.GetNode<RepresentativeJournalCompositionCoordinator>("RepresentativeJournalCompositionCoordinator")
            .TryComposeAndInitialize(), "Initial journal");
        string fresh = Capture();
        MainFlowCheckSteps.Press(main, "ShrineBasket", "focused_search_start");
        Require(!reader.Visible && !lead.Visible && !signal.Visible, "No remote read, lead or signal");
        await Walk(new(1840, 1157));
        await Walk(new(1500, 1400));
        for (int i = 1; i <= 8; i++) { await Walk(new Vector2(1500, 1400).Lerp(basket.GlobalPosition, i / 8f)); }
        Require(basket.GetNode<Label>("Hint").Visible && !reader.Visible
            && !journal.Journal!.Observations.Entries.Any(e => e.ObjectId == ShrineSignal.Tag), "Arrival only hints");
        KeyPress(Key.F);
        await Frames(3);
        Require(reader.Visible && !tie.Visible && leave.HasFocus() && card.GetNode<Label>("Status").Text
            .Contains("Redwick", StringComparison.Ordinal), "Find request before Redwick");
        Fit();
        tie.EmitSignal(BaseButton.SignalName.Pressed);
        finish.EmitSignal(BaseButton.SignalName.Pressed);
        Require(!signal.Visible && !finish.Visible && !ShrineSignal.Answered(journal.Journal!), "Hidden controls inert");
        KeyPress(Key.Escape);
        await Frames(3);
        string found = Capture();
        foreach (bool basketFirst in new[] { true, false })
        {
            Require(saves.TryRestoreSerialized(basketFirst ? found : fresh), "Rewind discovery order");
            await Move(new(2220, 900));
            KeyPress(Key.K);
            await Move(main.GetNode<Node2D>("Redwick").GlobalPosition);
            Require(!ShrineSignal.Understood(journal.Journal!, orin) && !lead.Visible, "Market alone is insufficient");
            await Move(new(2220, 900));
            KeyPress(Key.K);
            await Frames(4);
            Require(ShrineSignal.Understood(journal.Journal!, orin) && lead.Visible
                && !signal.Visible, "Orin decoded the message; no automatic answer");
            await Move(basket.GlobalPosition);
            KeyPress(Key.F);
            await Frames(3);
            Require(reader.Visible && tie.Visible && !finish.Visible && leave.HasFocus() && !lead.Visible,
                "Ready with safe default");
            Fit();
            var before = journal.Journal!;
            var time = world.WorldTime;
            var items = inventory.Ownerships;
            var truth = patient.DiseaseTruth;
            KeyPress(Key.Left);
            KeyPress(Key.Enter);
            await Frames(3);
            Require(undo.Visible && finish.Visible && leave.HasFocus() && !signal.Visible
                && card.GetNode<Node2D>("First").Visible && !card.GetNode<Node2D>("Second").Visible
                && ReferenceEquals(before, journal.Journal), "Loose knot is not a permanent answer");
            Fit();
            string loose = Capture();
            KeyPress(Key.Right);
            KeyPress(Key.Enter);
            Require(tie.Visible && !finish.Visible && ReferenceEquals(before, journal.Journal), "Undo first knot");
            KeyPress(Key.Left);
            KeyPress(Key.Enter);
            KeyPress(Key.Enter);
            Require(!reader.Visible && !signal.Visible && !main.ReadingPause.Active, "Repeated Enter safely leaves");
            await Frames(3);
            KeyPress(Key.F);
            Require(tie.Visible && !finish.Visible, "Leaving releases loose knot");
            KeyPress(Key.Left);
            KeyPress(Key.Enter);
            if (basketFirst)
            {
                KeyPress(Key.Left);
                Require(finish.HasFocus(), "Keyboard reaches second knot");
                KeyPress(Key.Enter);
            }
            else { Click(finish.GetGlobalRect().GetCenter()); }
            await Frames(4);
            var sent = journal.Journal!;
            finish.EmitSignal(BaseButton.SignalName.Pressed);
            Require(signal.Visible && leave.HasFocus() && !tie.Visible && !finish.Visible
                && ReferenceEquals(sent, journal.Journal) && ReferenceEquals(before.Testimony, sent.Testimony)
                && ReferenceEquals(before.Hypotheses, sent.Hypotheses) && ReferenceEquals(items, inventory.Ownerships)
                && ReferenceEquals(truth, patient.DiseaseTruth) && ReferenceEquals(time, world.WorldTime)
                && main.ReadingPause.Active && !seeker.IsPhysicsProcessing(), "Signal only, no other changes");
            Fit();
            string complete = Capture();
            Require(saves.TryRestoreSerialized(loose) && !reader.Visible && !signal.Visible && seeker.IsPhysicsProcessing(),
                "Load rolls back both knots");
            await Frames(4);
            KeyPress(Key.F);
            Require(tie.Visible && !finish.Visible && !card.GetNode<Node2D>("First").Visible, "No half signal in save");
            Require(saves.TryRestoreSerialized(complete) && signal.Visible && !reader.Visible, "Visible before reread");
            await Frames(4);
            KeyPress(Key.F);
            Require(!tie.Visible && !undo.Visible && !finish.Visible && ShrineSignal.Answered(journal.Journal!)
                && journal.Journal!.Observations.Entries.Count(e => e.ObjectId == ShrineSignal.Tag) == 1
                && journal.Journal.Observations.Entries.Count(e => e.ObjectId == ShrineSignal.Knots) == 1, "One reply");
            KeyPress(Key.Escape);
            await Frames(4);
            Require(!lead.Visible, "No stale directions");
        }
    }

    private void Click(Vector2 point)
    {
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

    private void KeyPress(Key key)
    {
        foreach (bool down in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down }, true);
        }
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++) { await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
    }
}
