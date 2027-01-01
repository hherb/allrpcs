using Godot;

namespace Allrpcs.Game;

/// <summary>Transient ground clicks feed the same physics, gait and footsteps as direct movement.</summary>
public partial class SeekerClickWalk : Node2D
{
    private const float Arrival = 0.75f;
    private const float Snap = 8;
    private Seeker seeker = null!;
    private NavigationRegion2D region = null!;
    private ControlSettingsController controls = null!;
    private SaveSnapshotRestorationController restore = null!;
    private CanvasLayer dialogue = null!, settings = null!;
    private Control commands = null!, captions = null!;
    private Vector2? pending;
    private Vector2[] route = [];
    private int next;
    private Vector2 marker;
    private double rejected;
    private bool OverlaysOpen => dialogue.Visible || settings.Visible;
    internal bool Active => pending.HasValue || next < route.Length;
    // Only an accepted route has a destination. A rejected marker is not a navigation target.
    internal Vector2? Destination => next < route.Length ? route[^1] : null;
    internal bool Rejected => rejected > 0;

    /// <inheritdoc />
    public override void _Ready()
    {
        seeker = GetNode<Seeker>("../Seeker");
        region = GetNode<NavigationRegion2D>("../GreyboxNavigation");
        controls = GetNode<ControlSettingsController>("../ControlSettingsController");
        restore = GetNode<SaveSnapshotRestorationController>("../SaveSnapshotRestorationController");
        dialogue = GetNode<CanvasLayer>("../DialogueOverlay");
        settings = GetNode<CanvasLayer>("../SettingsOverlay");
        commands = GetNode<Control>("../CommandOverlay/Panel");
        captions = GetNode<Control>("../MaterialSoundCaptionPanel/Panel");
        restore.PresentationReset += Cancel;
        controls.Changed += Cancel;
        SetProcess(false);
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        restore.PresentationReset -= Cancel;
        controls.Changed -= Cancel;
    }

    /// <inheritdoc />
    public override void _Notification(int what)
    {
        if (what is (int)NotificationApplicationFocusOut or (int)NotificationWMWindowFocusOut) { Cancel(); }
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } click
            || click.Canceled || click.ShiftPressed || click.CtrlPressed || click.MetaPressed || click.AltPressed
            || !seeker.IsPhysicsProcessing() || OverlaysOpen || !ControlInputContext.WorldAllowed(this)
            || !GetViewportRect().HasPoint(click.Position)
            || Covers(commands, click.Position) || Covers(captions, click.Position)
            || controls.Preferences.Actions.Any(a => a.Bindings.Any(b =>
                b.Kind == "mouseButton" && b.Code == (int)click.ButtonIndex))) { return; }
        if (click.ButtonIndex == MouseButton.Right && !Active) { return; }
        GetViewport().SetInputAsHandled();
        Cancel();
        // Freeze the world coordinate at press time, not after the follow camera has moved.
        if (click.ButtonIndex == MouseButton.Left) { pending = GetCanvasTransform().AffineInverse() * click.Position; }
    }

    private static bool Covers(Control panel, Vector2 point) =>
        panel.IsVisibleInTree() && panel.GetGlobalRect().HasPoint(point);

    internal void Cancel()
    {
        if (!Active && !Rejected && route.Length == 0) { return; }
        pending = null;
        route = [];
        next = 0;
        rejected = 0;
        SetProcess(false);
        QueueRedraw();
    }

    // Called by the Seeker only on a physics tick. Never assign position or bypass MoveAndSlide.
    internal Vector2 Steer(float delta)
    {
        if (OverlaysOpen || delta <= 0 || seeker.MovementSpeedPixelsPerSecond <= 0) { Cancel(); return Vector2.Zero; }
        if (pending is { } target)
        {
            if (!Plan(target)) { return Reject(target); }
            pending = null;
            marker = route[^1];
            QueueRedraw();
        }
        while (next < route.Length && seeker.GlobalPosition.DistanceSquaredTo(route[next]) <= Arrival * Arrival) { next++; }
        if (next == route.Length) { Cancel(); return Vector2.Zero; }
        float step = delta * seeker.MovementSpeedPixelsPerSecond;
        var motion = (route[next] - seeker.GlobalPosition).LimitLength(step);
        if (seeker.TestMove(seeker.GlobalTransform, motion)) { return Reject(marker); }
        QueueRedraw();
        return motion / step;
    }

    private bool Plan(Vector2 target)
    {
        Rid map = region.GetNavigationMap();
        if (!target.IsFinite() || !region.Enabled || !map.IsValid || NavigationServer2D.MapGetIterationId(map) == 0)
        { return false; }
        var origin = seeker.GlobalPosition;
        var destination = NavigationServer2D.MapGetClosestPoint(map, target);
        if (target.DistanceSquaredTo(destination) > Snap * Snap) { return false; }
        var path = NavigationServer2D.MapGetPath(map, origin, destination, true);
        if (path.Length == 0 || path[^1].DistanceTo(destination) > Arrival
            || path[0].DistanceTo(origin) > OpeningRegionProjectionSource.MinimumPathClearancePixels) { return false; }
        // The navigation grid is not collision authority. Sweep the full body over each leg,
        // including the join from a keyboard stop just beyond the clearance grid.
        route = NavigationServer2D.SimplifyPath(path, 0.5f);
        var from = seeker.GlobalTransform;
        foreach (var point in route)
        {
            if (seeker.TestMove(from, point - from.Origin)) { return false; }
            from.Origin = point;
        }
        return route.Length != 0;
    }

    private Vector2 Reject(Vector2 target)
    {
        Cancel();
        marker = target;
        rejected = 0.48;
        SetProcess(true);
        QueueRedraw();
        return Vector2.Zero;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        rejected -= delta;
        if (!Rejected) { SetProcess(false); QueueRedraw(); }
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (pending.HasValue || (!Active && !Rejected)) { return; }
        Vector2 center = ToLocal(marker);
        Color ink = new("282218");
        Color ivory = new("ffe6a5");
        if (Rejected)
        {
            foreach (float width in new[] { 6f, 3f })
            {
                var color = width > 3 ? ink : new Color("ffad8d");
                DrawLine(center - new Vector2(7, 7), center + new Vector2(7, 7), color, width, true);
                DrawLine(center - new Vector2(-7, 7), center + new Vector2(-7, 7), color, width, true);
            }
            return;
        }
        // Space dots back from the destination so they stay anchored as the camera follows.
        float interval = 30;
        var start = marker;
        for (int i = route.Length - 1; i >= next; i--)
        {
            var end = i == next ? seeker.GlobalPosition : route[i - 1];
            float length = start.DistanceTo(end);
            while (interval < length)
            {
                var dot = start.MoveToward(end, interval);
                if (dot.DistanceSquaredTo(seeker.GlobalPosition) > 24 * 24)
                {
                    DrawCircle(ToLocal(dot), 3, ink);
                    DrawCircle(ToLocal(dot), 2, ivory);
                }
                interval += 30;
            }
            interval -= length;
            start = end;
        }
        DrawArc(center, 12, 0, Mathf.Tau, 40, ink, 5, true);
        DrawArc(center, 12, 0, Mathf.Tau, 40, ivory, 2.5f, true);
        DrawCircle(center, 4, ink);
        DrawCircle(center, 2.5f, ivory);
    }
}
