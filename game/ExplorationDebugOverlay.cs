using Allrpcs.Application.Navigation;
using Allrpcs.Domain.EnvironmentalStates;
using Godot;
using NumericsVector2 = System.Numerics.Vector2;

namespace Allrpcs.Game;

/// <summary>Optional, non-interactive exploration readout. Only debug Main creates it.</summary>
public partial class ExplorationDebugOverlay : CanvasLayer
{
    private Seeker seeker = null!;
    private SeekerClickWalk walk = null!;
    private WorldEventController world = null!;
    private OpeningRegionProjectionSource projection = null!;
    private OpeningRegionEnvironmentalStateSource environment = null!;
    private ControlSettingsController controls = null!;
    private Label position = null!, region = null!, nearby = null!, target = null!, time = null!;
    private Vector2? lastPoint;
    private Vector2? lastTarget;
    private string? lastEvent;
    private OpeningRegionEnvironmentalRegionSet? lastRegions;

    /// <inheritdoc />
    public override void _Ready()
    {
        Layer = 2; // Above terrain and below dialogue, reading and settings.
        Hide();
        SetProcess(false);
        seeker = GetNode<Seeker>("../Seeker");
        walk = GetNode<SeekerClickWalk>("../SeekerClickWalk");
        world = GetNode<WorldEventController>("../WorldEventController");
        projection = GetNode<OpeningRegionProjectionSource>("../OpeningRegionProjectionSource");
        environment = GetNode<OpeningRegionEnvironmentalStateSource>("../OpeningRegionEnvironmentalStateSource");
        controls = GetNode<ControlSettingsController>("../ControlSettingsController");
        controls.Changed += OnBindingsChanged;
        OnBindingsChanged();
    }

    /// <inheritdoc />
    public override void _ExitTree() => controls.Changed -= OnBindingsChanged;

    private void OnBindingsChanged()
    {
        bool assigned = controls.Preferences.Actions.Any(action => action.Bindings.Any(binding =>
            binding.Kind == "key" && binding.Code == (int)Key.F3 && !binding.Shift && !binding.Ctrl
            && !binding.Alt && !binding.Meta));
        SetProcessUnhandledKeyInput(!assigned);
        if (assigned) { Hide(); SetProcess(false); }
    }

    /// <inheritdoc />
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key
            || (key.Keycode != Key.F3 && key.PhysicalKeycode != Key.F3)
            || key.AltPressed || key.CtrlPressed || key.ShiftPressed || key.MetaPressed) { return; }
        GetViewport().SetInputAsHandled();
        if (Visible) { Hide(); SetProcess(false); return; }
        if (position is null) { BuildPanel(); }
        Refresh();
        Show();
        SetProcess(true);
    }

    /// <inheritdoc />
    public override void _Process(double delta) => Refresh();

    private void Refresh()
    {
        var point = seeker.GlobalPosition;
        var regions = environment.CurrentRegions;
        if (point != lastPoint || !ReferenceEquals(lastRegions, regions))
        {
            lastPoint = point;
            lastRegions = regions;
            position.Text = Coordinates(point);
            Vector2 local = projection.ToLocal(point);
            var here = new NumericsVector2(local.X, local.Y);
            // Match the material bed's environmental anchors. Travel also has Redwick,
            // which is not itself a new environmental region or a verified map visit.
            var anchor = Nearest(projection.Projection, here);
            region.Text = OpeningRegionEnvironmentalRegionLookup.FindByLocation(regions, anchor.Location)?.Key ?? "none";
            nearby.Text = Nearest(projection.TravelProjection, here).Location.Identity.DisplayName;
        }
        if (lastTarget != walk.Destination)
        {
            lastTarget = walk.Destination;
            target.Text = lastTarget is { } destination ? Coordinates(destination) : "none";
        }
        if (lastEvent != world.WorldTime?.CurrentEventId?.Value)
        {
            lastEvent = world.WorldTime?.CurrentEventId?.Value;
            time.Text = lastEvent ?? "none";
        }
    }

    private static OpeningRegionAnchor Nearest(OpeningRegionProjection source, NumericsVector2 here) =>
        source.Anchors.OrderBy(a => NumericsVector2.DistanceSquared(a.Position, here))
            .ThenBy(a => a.Location.Identity.Id.Value, StringComparer.Ordinal).First();

    private static string Coordinates(Vector2 p) => FormattableString.Invariant($"{p.X:0.0}, {p.Y:0.0} px");

    private void BuildPanel()
    {
        const Control.MouseFilterEnum pass = Control.MouseFilterEnum.Ignore;
        Color gold = new("efd098");
        var panel = new PanelContainer { Name = "Panel", MouseFilter = pass };
        AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        panel.GrowVertical = Control.GrowDirection.Begin;
        panel.OffsetLeft = -324;
        panel.OffsetRight = -16;
        panel.OffsetTop = panel.OffsetBottom = -16;
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color("101d21f2"),
            BorderColor = gold,
            BorderWidthLeft = 3,
            ContentMarginLeft = 15,
            ContentMarginRight = 14,
            ContentMarginTop = 8,
            ContentMarginBottom = 8
        });
        var grid = new GridContainer { Name = "Fields", Columns = 2, MouseFilter = pass };
        grid.AddThemeConstantOverride("v_separation", 1);
        grid.AddThemeConstantOverride("h_separation", 10);
        panel.AddChild(grid);

        Label Field(string name, string title, bool header = false, int size = 14)
        {
            var caption = new Label { Text = title, MouseFilter = pass };
            var value = new Label
            {
                Name = name,
                MouseFilter = pass,
                HorizontalAlignment = HorizontalAlignment.Right,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            caption.AddThemeColorOverride("font_color", header ? gold : new Color("a4c3c4"));
            value.AddThemeColorOverride("font_color", header ? gold : new Color("fff8e8"));
            caption.AddThemeFontSizeOverride("font_size", 13);
            value.AddThemeFontSizeOverride("font_size", size);
            grid.AddChild(caption);
            grid.AddChild(value);
            return value;
        }

        Field("Shortcut", "DEBUG", header: true, size: 13).Text = "EXPLORATION   /   F3";
        position = Field("Position", "Position");
        region = Field("Region", "Region");
        nearby = Field("Nearest", "Nearest");
        target = Field("Target", "Target");
        target.Text = "none";
        time = Field("Event", "Time event", size: 13);
        time.Text = "none";
    }
}
