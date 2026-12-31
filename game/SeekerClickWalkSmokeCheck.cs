using Allrpcs.Application.Input;
using Godot;
using static Allrpcs.Game.MainFlowCheckSteps;

namespace Allrpcs.Game;

/// <summary>Drives real viewport clicks from the ordinary start; never places the Seeker at a target.</summary>
public partial class SeekerClickWalkSmokeCheck : Node
{
    private Seeker seeker = null!;
    private SeekerClickWalk walk = null!;

    /// <inheritdoc />
    public override async void _Ready()
    {
        if (OS.GetEnvironment("ALLRPCS_CLICK_WALK_CHECK") != "1") { return; }
        try
        {
            await Frames(6);
            seeker = GetNode<Seeker>("../Seeker");
            walk = GetNode<SeekerClickWalk>("../SeekerClickWalk");
            await CheckControls();
            await CheckRoutes();
            GD.Print("PASS: Seeker click walking: real routes, interruption, remapping, restore and collision");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private async Task CheckControls()
    {
        Vector2 home = seeker.GlobalPosition;
        Vector2 square = new(2200, 900);
        Vector2 west = new(1700, 900);
        Click(new(2260, 744));
        await Frames(3);
        Require(walk.Rejected && !walk.Active && seeker.GlobalPosition == home, "Blocked ground rejected");
        Click(west);
        await Frames(5);
        Require(walk.Active && seeker.GlobalPosition != home, "Start walking from ordinary spawn");
        Click(west, MouseButton.Right);
        await Stopped("Right click stops immediately");
        Click(west);
        await Frames(4);
        Input.ActionPress("move_right");
        try
        {
            await Frames(2);
            Require(!walk.Active && seeker.Velocity.X > 0, "Manual input owns movement");
        }
        finally { Input.ActionRelease("move_right"); }
        await Stopped("No auto-resume after a manual step");
        Click(west);
        await Frames(4);
        Require(walk.Active, "Route to replace");
        await WalkTo(square);
        Click(west);
        await Frames(3);
        Require(walk.Active, "Route to interrupt with a modal");
        Toggle("journal_toggle");
        Require(GetNode<JournalSectionPanel>("../JournalSectionPanel").Visible, "Journal opened");
        Click(west);
        await Stopped("No walk behind a journal");
        Toggle("journal_toggle");
        await Stopped("Closing the journal does not resume walking");
        var snapshots = GetNode<SaveSnapshotJsonController>("../SaveSnapshotJsonController");
        var prior = seeker.GlobalPosition;
        var saved = snapshots.CaptureSerialized() ?? throw new InvalidOperationException("No save");
        Click(west);
        await Frames(6);
        Require(walk.Active && snapshots.TryRestoreSerialized(saved), "Restore while walking");
        await Stopped("Load forgets the pending route");
        Require(seeker.GlobalPosition.DistanceTo(prior) < 1, "Restored original position");
        var controls = GetNode<ControlSettingsController>("../ControlSettingsController");
        var original = controls.Preferences;
        var assigned = ControlBindingEdit.Set(original, "healer_toggle_follow_wait", new("mouseButton", 1), 0);
        var healer = GetNode<Healer>("../Healer");
        var mode = healer.CommandMode;
        Require(controls.Apply(assigned), "Assign left button in memory");
        Click(west);
        await Stopped("A user binding takes precedence");
        Require(healer.CommandMode != mode && controls.Apply(original), "Mapped click still reaches the command");
        Click(west);
        await Frames(3);
        Require(walk.Active, "Route to interrupt with focus loss");
        walk._Notification((int)NotificationApplicationFocusOut);
        await Stopped("Focus loss cancels movement");
    }

    private async Task CheckRoutes()
    {
        // Keep the eastbound clicks on visible ground, clear of the contextual cask panel.
        await WalkTo(new(2430, 900));
        await WalkTo(new(2660, 900));
        await WalkTo(new(2864, 900));
        await WalkTo(new(2440, 900));
        await WalkTo(new(2200, 900));
        await WalkTo(new(1700, 900));
        await WalkTo(new(1736, 750));
        await WalkTo(new(1770, 620));
        Vector2 before = seeker.GlobalPosition;
        Click(new(1650, 500));
        await Frames(3);
        Require(walk.Rejected && !walk.Active && seeker.GlobalPosition == before, "Water outside bridge rejected");
        await WalkTo(new(1800, 500));
        var kit = GetNode<CanvasLayer>("../KitNorthBank/Conversation");
        var pay = kit.GetNode<Button>("Shade/Card/Topics/Pay");
        await WalkTo(new(1792, 398));
        Require(!kit.Visible, "Walking beside Kit does not start dialogue");
        Toggle("focused_search_start");
        Require(kit.Visible && !pay.Visible, "Reach Kit on foot from the bridge");
        Toggle("ui_cancel");
        await Frames(3);
        await WalkTo(new(1664, 372));
        // Redwick initialized the map. Crossing the laundry visit radius completes
        // the stream route, so the normal acknowledgement must interrupt the walk.
        var completion = GetNode<CanvasLayer>("../OpeningRegionInvestigationRouteCompletionPanel");
        Click(new(1500, 220));
        for (int i = 0; i < 120 && !completion.Visible; i++) { await Frames(1); }
        var acknowledge = completion.GetNode<Button>("Panel/Acknowledge");
        Require(completion.Visible && acknowledge.HasFocus(), "Arrival notification took focus");
        await Frames(2);
        await Stopped("A route notification cancels movement");
        acknowledge.EmitSignal(BaseButton.SignalName.Pressed);
        await Stopped("Acknowledging does not resume the old click");
        await WalkTo(new(1500, 220));
        Require(!GetNode<CanvasLayer>("../LaundryTally/Reader").Visible, "Arrival never interacts automatically");
        Toggle("focused_search_start");
        Require(GetNode<CanvasLayer>("../LaundryTally/Reader").Visible, "Normal interaction available on arrival");
        Toggle("ui_accept");
        Toggle("ui_cancel");
        await Frames(3);
        await WalkTo(new(1696, 400));
        Input.ActionPress("move_right");
        try { await Frames(26); }
        finally { Input.ActionRelease("move_right"); }
        await Frames(2);
        Require(seeker.GlobalPosition.X > 1790 && seeker.GlobalPosition.Y < 420, "Keyboard crosses the grass");
        Toggle("focused_search_start");
        Require(kit.Visible && pay.Visible && pay.HasFocus(), "Return to Kit with the wage question");
        Toggle("ui_accept");
        Require(kit.GetNode<Label>("Shade/Card/Words").Text.Contains("coin", StringComparison.Ordinal),
            "Kit answers after a continuous journey");
        Toggle("ui_cancel");
        await Frames(3);
        await WalkTo(new(1800, 500));
    }

    private async Task WalkTo(Vector2 target)
    {
        Click(target);
        Require(walk.Active, $"Click at {target} not routed: screen={seeker.GetCanvasTransform() * target}, "
            + $"focus={GetViewport().GuiGetFocusOwner()?.Name}, hovered={GetViewport().GuiGetHoveredControl()?.Name}");
        await Frames(2);
        for (int i = 0; i < 360 && walk.Active; i++)
        {
            Require(seeker.Velocity.Length() <= seeker.MovementSpeedPixelsPerSecond + 0.01f, "Speed cap");
            await Frames(1);
        }
        Require(!walk.Active && !walk.Rejected && seeker.GlobalPosition.DistanceTo(target) <= 1,
            $"Could not reach {target} from click: {seeker.GlobalPosition}, rejected={walk.Rejected}, "
            + $"active={walk.Active}, velocity={seeker.Velocity}, physics={seeker.IsPhysicsProcessing()}, "
            + $"focus={GetViewport().GuiGetFocusOwner()?.Name}, allowed={ControlInputContext.WorldAllowed(this)}");
        await Stopped("No oscillation after arrival");
    }

    private void Click(Vector2 world, MouseButton button = MouseButton.Left)
    {
        var point = seeker.GetCanvasTransform() * world;
        Require(GetViewport().GetVisibleRect().HasPoint(point), $"Offscreen test click {world}: {point}");
        foreach (bool down in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventMouseButton
            { Position = point, GlobalPosition = point, ButtonIndex = button, Pressed = down }, true);
        }
    }

    private void Toggle(string action)
    {
        foreach (bool down in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventAction { Action = action, Pressed = down }, true);
        }
    }

    private async Task Stopped(string reason)
    {
        var point = seeker.GlobalPosition;
        await Frames(4);
        Require(!walk.Active && point.DistanceTo(seeker.GlobalPosition) < 0.01f, reason);
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++) { await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
    }
}
