using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Journal;
using Godot;
using static Allrpcs.Game.MainFlowCheckSteps;

namespace Allrpcs.Game;

/// <summary>Walk the north loop in both directions without positioning the Seeker at a clue.</summary>
public partial class BleachGreenSmokeCheck : Node
{
    private Seeker seeker = null!;
    private SeekerClickWalk walk = null!;

    /// <inheritdoc />
    public override async void _Ready()
    {
        if (OS.GetEnvironment("ALLRPCS_BLEACH_GREEN_CHECK") != "1") { return; }
        try
        {
            await Frames(6);
            await Check();
            GD.Print("PASS: Bleach Green: both walks, map, split tally in both orders, Kit, pause and rewinds");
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
        seeker = main.GetNode<Seeker>("Seeker");
        walk = main.GetNode<SeekerClickWalk>("SeekerClickWalk");
        main.GetNode<Healer>("Healer").CommandWait();
        var map = main.GetNode<SeekerMapController>("SeekerMapController");
        var journal = main.GetNode<JournalController>("JournalController");
        var saves = main.GetNode<SaveSnapshotJsonController>("SaveSnapshotJsonController");
        var world = main.GetNode<WorldEventController>("WorldEventController");
        var panel = main.GetNode<CanvasLayer>("BleachGreen/Reader");
        var card = panel.GetNode<Panel>("Shade/Card");
        var kit = main.GetNode<CanvasLayer>("KitNorthBank/Conversation");
        var question = kit.GetNode<Button>("Shade/Card/Tally");
        var reply = kit.GetNode<Label>("Shade/Card/Words");
        bool Visited(string id) => map.Map?.VerifiedLocations.Any(l => l.Id.Value == id) == true;
        int Pieces() => journal.Journal!.Observations.Entries.Count(e =>
            e.ObjectId == SplitTally.Rack || e.ObjectId == SplitTally.Basket);
        int Heard() => journal.Journal!.Testimony!.Entries.Count(e =>
            e.SpeakerCharacterId == KitConversation.Speaker && e.Text == SplitTally.Reply);
        string Capture() => saves.CaptureSerialized() ?? throw new InvalidOperationException("Missing checkpoint");
        async Task Restore(string checkpoint)
        {
            Require(saves.TryRestoreSerialized(checkpoint), "Restore trail checkpoint");
            await Frames(6);
            Require(!panel.Visible && !kit.Visible && !main.ReadingPause.Active && seeker.IsPhysicsProcessing(),
                "Restoring closes readers and resumes play");
        }

        Vector2[] bank = [new(1792, 398), new(1856, 392), new(2048, 236), new(2232, 190), new(2400, 218)];
        Vector2[] road = [new(2464, 900), new(2440, 724), new(2456, 540), new(2544, 456)];
        var green = OpeningRegionProjectionSource.BleachGreen;
        async Task Inspect(bool rack, int count)
        {
            await Walk(green + new Vector2(rack ? -116 : 118, -8));
            Require(!panel.Visible && Visited("bleach-green"), "Map visit is not an inspection");
            PressKey(Key.F);
            var time = world.WorldTime;
            await Frames(10);
            var expected = SplitTally.Examine(rack ? SplitTally.Rack : SplitTally.Basket);
            Require(panel.Visible && card.GetNode<Label>("Words").Text == expected.Description
                && Pieces() == count && (card.GetNode<Label>("Lead").Text == SplitTally.Match) == (count == 2)
                && main.ReadingPause.Active && !seeker.IsPhysicsProcessing() && ReferenceEquals(time, world.WorldTime),
                "Only this object, with the right hint and reading hold");
            Require(card.GetNode<Label>("Words").GetRect().End.Y < card.GetNode<Label>("Lead").Position.Y
                && card.GetNode<Label>("Lead").GetRect().End.Y < card.Size.Y, "Clue text fits");
            PressKey(Key.Enter);
            await Frames();
            Require(!panel.Visible && !main.ReadingPause.Active, "Return to walking");
        }

        Require(main.GetNode<RepresentativeJournalCompositionCoordinator>("RepresentativeJournalCompositionCoordinator")
            .TryComposeAndInitialize(), "Fresh journal");
        MainFlowCheckSteps.Press(main, "BleachGreen", "focused_search_start");
        Require(!panel.Visible && Pieces() == 0 && map.Map is null, "No remote discovery");
        await Walk(new(1700, 900));
        await Walk(new(1736, 750));
        await Walk(new(1770, 620));
        await Walk(new(1800, 500));
        await Walk(bank[0]);
        PressKey(Key.F);
        Require(kit.Visible && !question.Visible, "No question before finding the wood");
        PressKey(Key.Escape);
        await Frames();
        foreach (var point in bank.Skip(1)) { await Walk(point); }
        Require(!Visited("bleach-green"), "Approach is not a visit");
        Click(new(2240, 380));
        await Frames();
        Require(walk.Rejected && !walk.Active, "No shortcut through the water");
        await Walk(new(2552, 336));
        await Walk(green);
        Require(Visited("bleach-green") && !Visited("redwick") && Pieces() == 0, "Green alone on map");
        var basket = main.GetNode<Node2D>("BleachGreen/Basket").GlobalPosition;
        var start = seeker.GlobalPosition;
        Click(basket);
        await Frames();
        Require(walk.Rejected && !walk.Active && seeker.GlobalPosition == start,
            "The basket is a landmark, not a walking destination");
        string arrival = Capture();
        await Inspect(true, 1);
        await Inspect(true, 1);
        string half = Capture();
        await Inspect(false, 2);
        await Walk(green);
        foreach (var point in road.Reverse()) { await Walk(point); }
        await Walk(new(2660, 900));
        await Walk(OpeningRegionProjectionSource.Redwick);
        Require(Visited("redwick") && Visited("bleach-green"), "Through route to the stall");
        await Walk(new(2660, 900));
        foreach (var point in road) { await Walk(point); }
        await Walk(green);
        Require(Pieces() == 2 && Heard() == 0, "The walk back is not testimony");
        await BackToKit();
        Require(question.Visible && Visited("redwick") && Visited("bleach-green") && Heard() == 0,
            "Continuous walk from the bank to market and back unlocks but does not ask");
        PressKey(Key.Escape);
        await Frames();
        await Restore(half);
        Require(Pieces() == 1 && !Visited("redwick") && Visited("bleach-green"), "One half and original map");
        await BackToKit();
        Require(!question.Visible, "One piece is insufficient");
        question.EmitSignal(BaseButton.SignalName.Pressed);
        Require(Heard() == 0, "Cannot force hidden topic");
        await Restore(arrival);
        await Inspect(false, 1);
        await Inspect(true, 2);
        PressKey(Key.F);
        Require(panel.Visible, "Reopen after matching");
        await Restore(Capture());
        Require(Pieces() == 2 && Heard() == 0, "Both pieces before conversation");
        await BackToKit();
        Require(question.Visible && Heard() == 0, "Kit waits for the question");
        PressKey(Key.Up);
        Require(question.HasFocus(), "Reach the new topic by keyboard");
        PressKey(Key.Enter);
        await Frames();
        Require(reply.Text == SplitTally.Reply && Heard() == 1
            && reply.GetRect().End.Y <= question.Position.Y, "Kit's answer fits and reaches Testimony");
        PressKey(Key.Enter);
        PressKey(Key.Escape);
        await Frames();
        await Restore(Capture());
        Require(Heard() == 1 && Pieces() == 2, "No duplicate testimony or observations");
        await Restore(half);
        Require(Heard() == 0 && !SplitTally.Matched(journal.Journal!), "No future knowledge");

        async Task BackToKit()
        {
            await Walk(new(2552, 336));
            foreach (var point in bank.Reverse()) { await Walk(point); }
            PressKey(Key.F);
            await Frames();
            Require(kit.Visible, "Return to Kit by the north bank");
        }
    }

    private async Task Walk(Vector2 target)
    {
        Click(target);
        Require(walk.Active, $"Click not routed: {target} from {seeker.GlobalPosition}");
        for (int i = 0; i < 180 && walk.Active; i++) { await Frames(1); }
        await Frames();
        Require(!walk.Active && !walk.Rejected && seeker.GlobalPosition.DistanceTo(target) <= 1,
            $"Walking to {target} stopped at {seeker.GlobalPosition}, rejected={walk.Rejected}");
    }

    private void Click(Vector2 target)
    {
        var point = seeker.GetCanvasTransform() * target;
        Require(GetViewport().GetVisibleRect().HasPoint(point), $"Offscreen click {target} at {point}");
        foreach (bool down in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventMouseButton
            { Position = point, GlobalPosition = point, ButtonIndex = MouseButton.Left, Pressed = down }, true);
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
