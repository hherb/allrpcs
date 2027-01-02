using Allrpcs.Application.Journal;
using Godot;
using static Allrpcs.Game.MainFlowCheckSteps;

namespace Allrpcs.Game;

/// <summary>Exercise both branches of the southern fork and the courier's written request.</summary>
public partial class ValeRoadBookSmokeCheck : Node
{
    /// <inheritdoc />
    public override async void _Ready()
    {
        if (OS.GetEnvironment("ALLRPCS_VALE_ROAD_BOOK_CHECK") != "1") { return; }
        try
        {
            await Frames(6);
            await Check();
            GD.Print("PASS: Vale’s road book: fork walk, both leads, preview, cancellation, confirmed routes and rewinds");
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
        var searches = seeker.GetNode<FocusedSearchActivityController>("FocusedSearchActivityController");
        var book = main.GetNode<ValeRoadBookReader>("ValeRoadBook");
        var panel = book.GetNode<CanvasLayer>("Reader");
        var card = panel.GetNode<Control>("Shade/Card");
        var options = card.GetNode<Control>("Options");
        var wagon = options.GetNode<Button>("Wagon");
        var bridge = options.GetNode<Button>("Bridge");
        var confirm = options.GetNode<Button>("Confirm");
        var leave = options.GetNode<Button>("Leave");
        var directions = card.GetNode<Label>("Directions");
        var detail = card.GetNode<Label>("Detail");
        var journal = main.GetNode<JournalController>("JournalController");
        var saves = main.GetNode<SaveSnapshotJsonController>("SaveSnapshotJsonController");
        var world = main.GetNode<WorldEventController>("WorldEventController");
        var state = main.GetNode<FirstPatientStateController>("FirstPatientStateController");
        var inventory = main.GetNode<InventoryController>("InventoryController");
        var basket = main.GetNode<Node2D>("ShrineBasket").GlobalPosition;
        var fork = book.GlobalPosition;
        var cart = main.GetNode<Marker2D>("OpeningRegionProjectionSource/abandoned-wagon").GlobalPosition;
        ValeRoadBook Progress() => ValeRoadBook.Inspect(journal.Journal!, searches.Perception);
        string Capture() => saves.CaptureSerialized() ?? throw new InvalidOperationException("No checkpoint");
        async Task Walk(Vector2 target)
        {
            var click = seeker.GetCanvasTransform() * target;
            Require(GetViewport().GetVisibleRect().HasPoint(click), $"Offscreen click at {target}");
            Click(click);
            Require(walk.Active, $"Blocked click to {target} at {click} from {seeker.GlobalPosition}");
            for (int i = 0; i < 240 && walk.Active; i++) { await Frames(1); }
            await Frames();
            Require(!walk.Active && seeker.GlobalPosition.DistanceTo(target) <= 1,
                $"Walking to {target} stopped at {seeker.GlobalPosition}, rejected={walk.Rejected}");
        }
        async Task VisitBridge()
        {
            for (int i = 1; i <= 8; i++) { await Walk(fork.Lerp(basket, i / 8f)); }
            Require(!Progress().BridgeKnown, "Arrival does not read the tag");
            PressKey(Key.F);
            Require(main.GetNode<CanvasLayer>("ShrineBasket/Reader").Visible && Progress().BridgeKnown, "Read tag");
            PressKey(Key.Escape);
            await Frames();
            for (int i = 7; i >= 0; i--) { await Walk(fork.Lerp(basket, i / 8f)); }
        }
        async Task VisitWagon()
        {
            await Walk(fork.Lerp(cart, 0.5f));
            // Approach through the north gap, then stop within ordinary search range.
            await Walk(new(1792, 1580));
            await Walk(new(1832, 1612));
            Require(!Progress().WagonKnown, "No automatic inspection");
            PressKey(Key.F);
            PressKey(Key.E);
            Require(!Progress().WagonKnown, "Searching alone is insufficient");
            PressKey(Key.R);
            await Frames();
            Require(Progress().WagonKnown, "Resolved wagon strap");
            await Walk(new(1800, 1580));
            await Walk(new(1776, 1560));
            await Walk(new(1744, 1544));
            await Walk(fork.Lerp(cart, 0.5f));
            await Walk(fork);
        }
        void Fit()
        {
            Require(card.GetNode<Label>("Request").GetRect().End.Y <= card.GetNode<Label>("Signature").Position.Y
                && directions.GetRect().End.Y <= detail.Position.Y && detail.GetRect().End.Y <= options.Position.Y
                && leave.GetGlobalRect().End.X <= card.GetGlobalRect().End.X, "No text or button overlap");
        }

        main.GetNode<Healer>("Healer").CommandWait();
        Require(main.GetNode<RepresentativeJournalCompositionCoordinator>("RepresentativeJournalCompositionCoordinator")
            .TryComposeAndInitialize(), "Fresh journal");
        var initial = journal.Journal;
        MainFlowCheckSteps.Press(main, "ValeRoadBook", "focused_search_start");
        Require(!panel.Visible && ReferenceEquals(initial, journal.Journal), "No remote reading");
        await Walk(new(1840, 1157));
        await Walk(fork);
        Require(!panel.Visible && book.GetNode<Label>("Hint").Visible && ReferenceEquals(initial, journal.Journal),
            "Arrival does not open the book");
        PressKey(Key.F);
        await Frames();
        Require(panel.Visible && leave.HasFocus() && !bridge.Visible && !wagon.Visible, "Unknown routes stay locked");
        Fit();
        var unread = journal.Journal;
        bridge.EmitSignal(BaseButton.SignalName.Pressed);
        confirm.EmitSignal(BaseButton.SignalName.Pressed);
        Require(ReferenceEquals(unread, journal.Journal) && !confirm.Visible, "Cannot force hidden option");
        PressKey(Key.Escape);
        await Frames();
        var start = Capture();
        foreach (bool bridgeFirst in new[] { true, false })
        {
            Require(saves.TryRestoreSerialized(start), "Restore unanswered request");
            await Frames(5);
            if (bridgeFirst) { await VisitBridge(); } else { await VisitWagon(); }
            PressKey(Key.F);
            Require(bridge.Visible == bridgeFirst && wagon.Visible != bridgeFirst, "Only the discovered stop");
            PressKey(Key.Escape);
            await Frames();
            if (bridgeFirst) { await VisitWagon(); } else { await VisitBridge(); }
            PressKey(Key.F);
            await Frames();
            Require(panel.Visible && leave.HasFocus() && bridge.Visible && wagon.Visible, "Both routes offered");
            Fit();
            var before = journal.Journal!;
            var time = world.WorldTime;
            var truth = state.DiseaseTruth;
            var ownership = inventory.Ownerships;
            PressKey(Key.Right);
            PressKey(Key.Enter);
            await Frames();
            Require(confirm.Visible && leave.HasFocus() && ReferenceEquals(before, journal.Journal)
                && detail.Text.Contains("Anyone", StringComparison.Ordinal), "Preview warns about disclosure");
            Fit();
            string preview = Capture();
            PressKey(Key.Left);
            PressKey(Key.Enter);
            Require(wagon.Visible && !confirm.Visible, "Back without writing");
            PressKey(Key.Left);
            PressKey(Key.Enter);
            PressKey(Key.Enter);
            Require(!panel.Visible && ReferenceEquals(before, journal.Journal), "Default leaves line blank");
            await Frames();
            PressKey(Key.F);
            PressKey(bridgeFirst ? Key.Right : Key.Left);
            PressKey(Key.Enter);
            await Frames();
            if (bridgeFirst) { Click(confirm.GetGlobalRect().GetCenter()); }
            else { PressKey(Key.Right); PressKey(Key.Enter); }
            await Frames();
            var expected = bridgeFirst ? LetterStop.Bridge : LetterStop.Wagon;
            var written = journal.Journal!;
            confirm.EmitSignal(BaseButton.SignalName.Pressed);
            Require(Progress().Written == expected && directions.Text == ValeRoadBook.Instructions(expected)
                && !confirm.Visible && !bridge.Visible && !wagon.Visible && ReferenceEquals(written, journal.Journal)
                && ReferenceEquals(before.Testimony, written.Testimony) && ReferenceEquals(time, world.WorldTime)
                && ReferenceEquals(truth, state.DiseaseTruth) && ReferenceEquals(ownership, inventory.Ownerships)
                && !ShrineSignal.Answered(written) && main.ReadingPause.Active && !seeker.IsPhysicsProcessing(),
                "One direction, no delivery, signal or clinical change");
            string done = Capture();
            Require(saves.TryRestoreSerialized(preview) && !panel.Visible && !main.ReadingPause.Active
                && Progress().Written == LetterStop.None && seeker.IsPhysicsProcessing(), "Draft was not committed");
            await Frames();
            PressKey(Key.F);
            Require(bridge.Visible && wagon.Visible && !confirm.Visible, "Both leads survive restore");
            Require(saves.TryRestoreSerialized(done), "Restore written book");
            await Frames();
            PressKey(Key.F);
            Require(Progress().Written == expected && directions.Text == ValeRoadBook.Instructions(expected)
                && journal.Journal!.Observations.Entries.Count(e => e.ObjectId == ValeRoadBook.Address) == 1
                && journal.Journal.Observations.Entries.Count(e => e.ObjectId == ValeRoadBook.Book) == 1,
                "Entry retained exactly once");
            PressKey(Key.Escape);
            await Frames();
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

    private void PressKey(Key key)
    {
        foreach (bool down in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down }, true);
        }
    }

    private async Task Frames(int count = 3)
    {
        for (int i = 0; i < count; i++) { await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
    }
}
