using Allrpcs.Application.Journal;
using Godot;
using static Allrpcs.Game.MainFlowCheckSteps;

namespace Allrpcs.Game;

/// <summary>Walk to the watch order, follow the Redwick lead, and decide whether to post.</summary>
public partial class SquareOrderSmokeCheck : Node
{
    /// <inheritdoc />
    public override async void _Ready()
    {
        if (OS.GetEnvironment("ALLRPCS_SQUARE_ORDER_CHECK") != "1") { return; }
        try
        {
            await Frames(6);
            await Check();
            GD.Print("PASS: Watch order: walk, both discovery orders, quiet exit, public account, journal and rewind");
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
        var order = main.GetNode<SquareOrderReader>("SquareOrder");
        var reader = order.GetNode<CanvasLayer>("Reader");
        var sheet = order.GetNode<Sprite2D>("SecondSheet");
        var card = reader.GetNode<Control>("Shade/Card");
        var post = card.GetNode<Button>("Post");
        var leave = card.GetNode<Button>("Leave");
        var account = card.GetNode<Label>("Account");
        var journal = main.GetNode<JournalController>("JournalController");
        var saves = main.GetNode<SaveSnapshotJsonController>("SaveSnapshotJsonController");
        var inventory = main.GetNode<InventoryController>("InventoryController");
        var world = main.GetNode<WorldEventController>("WorldEventController");
        var patient = main.GetNode<FirstPatientStateController>("FirstPatientStateController");
        var walk = main.GetNode<SeekerClickWalk>("SeekerClickWalk");
        var approach = order.GlobalPosition;
        string Capture() => saves.CaptureSerialized() ?? throw new InvalidOperationException("No save");
        async Task Open(Vector2 position)
        {
            seeker.GlobalPosition = position;
            await Frames();
            Press(Key.F);
            await Frames();
        }
        void Fit()
        {
            Require(card.GetNode<Label>("Order").GetRect().End.Y <= card.GetNode<Control>("Paper").GetRect().End.Y
                && account.GetRect().End.Y <= post.Position.Y && leave.GetRect().End.X <= card.Size.X
                && card.GetNode<Label>("Status").GetRect().End.Y <= card.Size.Y, "Both sheets fit");
        }

        main.GetNode<FirstPatientStakesController>("FirstPatientStakesController").Active = true;
        Require(main.GetNode<RepresentativeJournalCompositionCoordinator>("RepresentativeJournalCompositionCoordinator")
            .TryComposeAndInitialize(), "Fresh journal");
        var start = journal.Journal!;
        string fresh = Capture();
        MainFlowCheckSteps.Press(main, "SquareOrder", "focused_search_start");
        Require(!reader.Visible && ReferenceEquals(start, journal.Journal), "No remote reading at spawn");
        Click(seeker.GetCanvasTransform() * approach);
        Require(walk.Active, "Start a real route to the notice");
        for (int i = 0; i < 180 && walk.Active; i++) { await Frames(1); }
        await Frames();
        Require(seeker.GlobalPosition.DistanceTo(approach) <= 1,
            $"Walk to {approach}: at {seeker.GlobalPosition}, rejected={walk.Rejected}, active={walk.Active}");
        Require(order.GetNode<Label>("Hint").Visible, "Arrival shows the notice hint");
        Require(!reader.Visible && !journal.Journal!.Observations.Entries.Any(e => e.ObjectId == SquareOrder.Notice),
            "Approach does not read the order");
        Press(Key.F);
        await Frames();
        Require(reader.Visible && !sheet.Visible && !post.Visible && leave.HasFocus()
            && account.Text.Contains("Redwick", StringComparison.Ordinal)
            && journal.Journal!.Observations.Entries.Count(e => e.ObjectId == SquareOrder.Notice) == 1, "A lead, not a draft");
        Fit();
        post.EmitSignal(BaseButton.SignalName.Pressed);
        Press(Key.J);
        Require(!main.GetNode<JournalSectionPanel>("JournalSectionPanel").Visible && !sheet.Visible, "Reader owns input");
        Press(Key.Escape);
        await Frames();
        string orderOnly = Capture();

        foreach (bool orderFirst in new[] { true, false })
        {
            Require(saves.TryRestoreSerialized(orderFirst ? orderOnly : fresh), "Rewind to first discovery");
            await Open(new(1550, 222));
            Press(Key.Enter);
            Press(Key.Escape);
            await Open(new(2904, 904));
            Press(Key.Enter);
            Press(Key.Up);
            Press(Key.Enter);
            Press(Key.Up);
            Press(Key.Right);
            Press(Key.Enter);
            Require(!SquareOrder.CanPost(journal.Journal!), "Both earlier answers are insufficient");
            Press(Key.Up);
            Press(Key.Left);
            Press(Key.Enter);
            Press(Key.Escape);
            Require(!sheet.Visible && SquareOrder.CanPost(journal.Journal!) == orderFirst, "No automatic posting");
            await Open(approach);
            Require(reader.Visible && !sheet.Visible && post.Visible && leave.HasFocus()
                && account.Text == SquareOrder.Account, "Preview with safe focus");
            Fit();
            Press(Key.Enter);
            await Frames();
            Require(!reader.Visible && !SquareOrder.Posted(journal.Journal!) && seeker.IsPhysicsProcessing(), "Defer");
            string deferred = Capture();
            await Open(approach);
            var before = journal.Journal!;
            var time = world.WorldTime;
            var truth = patient.DiseaseTruth;
            var items = inventory.Ownerships;
            if (orderFirst)
            {
                Press(Key.Left);
                Require(post.HasFocus(), "Deliberate keyboard selection");
                Press(Key.Enter);
            }
            else { Click(post.GetGlobalRect().GetCenter()); }
            await Frames();
            var after = journal.Journal!;
            post.EmitSignal(BaseButton.SignalName.Pressed);
            Require(sheet.Visible && !post.Visible && leave.HasFocus() && SquareOrder.Posted(after)
                && ReferenceEquals(after, journal.Journal) && ReferenceEquals(before.Testimony, after.Testimony)
                && ReferenceEquals(before.Hypotheses, after.Hypotheses) && ReferenceEquals(time, world.WorldTime)
                && ReferenceEquals(truth, patient.DiseaseTruth) && ReferenceEquals(items, inventory.Ownerships)
                && main.ReadingPause.Active && !seeker.IsPhysicsProcessing(), "Only the posted note changes");
            string posted = Capture();
            Require(saves.TryRestoreSerialized(deferred) && !reader.Visible && !main.ReadingPause.Active
                && !sheet.Visible && SquareOrder.CanPost(journal.Journal!), "Load rolls back the public sheet");
            Require(saves.TryRestoreSerialized(posted) && sheet.Visible, "Posted sheet restored before reopening");
            await Open(approach);
            Require(reader.Visible && !post.Visible && account.Text == SquareOrder.Account
                && journal.Journal!.Observations.Entries.Count(e => e.ObjectId == SquareOrder.Reply) == 1,
                "Revisit keeps a single reply");
            Press(Key.Escape);
            await Frames();
            Press(Key.J);
            await Frames();
            var listing = main.GetNode<Label>("JournalSectionPanel/Panel/Scroll/Content").Text;
            Require(listing.Contains(SquareOrder.Order, StringComparison.Ordinal)
                && listing.Contains(SquareOrder.Account, StringComparison.Ordinal), "Both accounts visible in Observations");
            Press(Key.J);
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

    private void Press(Key key)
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
