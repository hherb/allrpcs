using Allrpcs.Application.Input;
using Allrpcs.Domain.Identifiers;
using Godot;
using static Allrpcs.Game.MainFlowCheckSteps;

namespace Allrpcs.Game;

/// <summary>Exercises real Main input, navigation and world time with the diagnostics on and off.</summary>
public partial class ExplorationDebugOverlaySmokeCheck : Node
{
    private ExplorationDebugOverlay overlay = null!;
    private Seeker seeker = null!;
    private SeekerClickWalk walk = null!;
    private WorldEventController world = null!;

    /// <inheritdoc />
    public override async void _Ready()
    {
        if (OS.GetEnvironment("ALLRPCS_EXPLORATION_DEBUG_OVERLAY_CHECK") != "1") { return; }
        try
        {
            await Frames(6);
            overlay = GetNode<ExplorationDebugOverlay>("../ExplorationDebugOverlay");
            seeker = GetNode<Seeker>("../Seeker");
            walk = GetNode<SeekerClickWalk>("../SeekerClickWalk");
            world = GetNode<WorldEventController>("../WorldEventController");
            var controls = GetNode<ControlSettingsController>("../ControlSettingsController");
            var prior = controls.Preferences;
            Require(controls.Apply(ControlPreferences.Defaults()), "Isolated in-memory defaults");
            await CheckDisplay();
            await CheckTravel();
            await CheckBindings(controls);
            Require(controls.Apply(prior), "Restore in-memory controls");
            GD.Print("PASS: exploration overlay: live position, region, target and time; focus, travel and remaps preserved");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private async Task CheckDisplay()
    {
        Require(!overlay.Visible && !overlay.IsProcessing(), "Hidden and idle on launch");
        var focus = GetNode<Button>("../CommandOverlay/SaveLoadPanel/Save");
        focus.GrabFocus();
        var initial = world.WorldTime;
        var log = world.EventLog;
        KeyPress(shift: true);
        Require(!overlay.Visible, "Modified F3 does not open diagnostics");
        KeyPress();
        Require(overlay.Visible && focus.HasFocus(), "F3 opens without stealing focus");
        KeyPress(echo: true);
        await Frames(3);
        Require(overlay.Visible && focus.HasFocus() && ReferenceEquals(initial, world.WorldTime)
            && ReferenceEquals(log, world.EventLog) && !GetParent<Main>().ReadingPause.Active, "Read-only toggle");
        Require(Value("Position") == "2120.0, 950.0 px" && Value("Region") == "village-shelter"
            && Value("Nearest") == "Village Square" && Value("Target") == "none"
            && Value("Event") == "none", "Spawn and no advancing event");
        var panel = overlay.GetNode<Control>("Panel");
        Require(GetViewport().GetVisibleRect().Encloses(panel.GetGlobalRect())
            && panel.GetGlobalRect().Size.X > 250 && panel.GetGlobalRect().Size.Y > 100, "Panel fits viewport");
        foreach (Control item in panel.FindChildren("*", "Control", true, false).Cast<Control>().Prepend(panel))
        {
            Require(item.MouseFilter == Control.MouseFilterEnum.Ignore && item.FocusMode == Control.FocusModeEnum.None,
                item.Name + " does not capture input");
        }
        KeyPress();
        Require(!overlay.Visible && focus.HasFocus(), "Hiding retains focus");
        focus.ReleaseFocus();
        await Frames(3);
    }

    private async Task CheckTravel()
    {
        KeyPress();
        Click(new(2260, 744));
        await Frames(3);
        Require(walk.Rejected && Value("Target") == "none", "Rejected marker is not a target");
        Vector2 edge = new(1700, 900);
        Click(edge);
        await Frames(5);
        Require(walk.Active && Value("Target") == "1700.0, 900.0 px", "Accepted endpoint");
        var point = seeker.GlobalPosition;
        var time = world.WorldTime;
        KeyPress();
        await Frames(4);
        Require(!overlay.Visible && !overlay.IsProcessing() && walk.Active && seeker.GlobalPosition != point,
            "Hiding does not interrupt the route");
        KeyPress();
        Require(Value("Position") == FormattableString.Invariant($"{seeker.GlobalPosition.X:0.0}, {seeker.GlobalPosition.Y:0.0} px")
            && Value("Target") == "1700.0, 900.0 px" && ReferenceEquals(time, world.WorldTime)
            && GetViewport().GuiGetFocusOwner() is null, "Immediate refresh without time or focus changes");
        for (int i = 0; i < 140 && walk.Active; i++) { await Frames(1); }
        await Frames(3);
        Require(!walk.Active && seeker.GlobalPosition.DistanceTo(edge) <= 1 && Value("Region") == "waterway"
            && Value("Nearest") == "Village Edge" && Value("Target") == "none", "Arrival across region boundary");
        Require(world.TryOccur(new WorldEventId("herb-patch-identified")), "Explicit advancing event");
        await Frames(2);
        Require(Value("Event") == "herb-patch-identified" && Value("Event") == world.WorldTime!.CurrentEventId!.Value,
            "Real event identifier after time advances");
        Click(new(2100, 900));
        await Frames(4);
        Require(walk.Active && Value("Target") != "none", "Return route");
        Click(new(2100, 900), MouseButton.Right);
        await Frames(3);
        Require(!walk.Active && Value("Target") == "none", "Cancellation clears target");
        await Frames(80);
        Require(Value("Event") == "healer-examined-herb-patch" && Value("Event") == world.WorldTime!.CurrentEventId!.Value,
            "Independent errand advances normally while visible");
        Require(overlay.GetNode<Label>("Panel/Fields/Event").GetLineCount() == 1, "Errand fits on one line");
        Require(world.TryOccur(new WorldEventId("healer-administered-first-patient-second-dose")),
            "Longest authored time event");
        await Frames(5);
        var panel = overlay.GetNode<Control>("Panel");
        Require(Value("Event") == "healer-administered-first-patient-second-dose"
            && panel.GetGlobalRect().Position.Y > 542 && GetViewport().GetVisibleRect().Encloses(panel.GetGlobalRect()),
            "Long time event fits below the hand-tool controls");
    }

    private async Task CheckBindings(ControlSettingsController controls)
    {
        var healer = GetNode<Healer>("../Healer");
        var mode = healer.CommandMode;
        var mapped = ControlBindingEdit.Set(controls.Preferences, "healer_toggle_follow_wait",
            new("key", (int)Key.F3, "physical"), 0);
        Require(controls.Apply(mapped) && !overlay.Visible, "Assigning F3 retires the debug shortcut");
        KeyPress();
        await Frames(2);
        Require(!overlay.Visible && healer.CommandMode != mode, "F3 belongs to the mapped action");
    }

    private string Value(string name) => overlay.GetNode<Label>("Panel/Fields/" + name).Text;

    private void KeyPress(bool shift = false, bool echo = false)
    {
        foreach (bool pressed in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventKey
            { Keycode = Key.F3, PhysicalKeycode = Key.F3, Pressed = pressed, ShiftPressed = shift, Echo = pressed && echo }, true);
        }
    }

    private void Click(Vector2 destination, MouseButton button = MouseButton.Left)
    {
        Vector2 point = seeker.GetCanvasTransform() * destination;
        Require(GetViewport().GetVisibleRect().HasPoint(point), "Destination is on screen");
        foreach (bool pressed in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventMouseButton
            { Position = point, GlobalPosition = point, ButtonIndex = button, Pressed = pressed }, true);
        }
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++) { await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
    }
}
