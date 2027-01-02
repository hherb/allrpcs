using Allrpcs.Application.Journal;
using Allrpcs.Domain.Identifiers;
using Godot;

namespace Allrpcs.Game;

/// <summary>Two separate inspections on the walk between Kit and the market road.</summary>
public partial class BleachGreen : Node2D
{
    private const string Search = "focused_search_start";
    private Seeker seeker = null!;
    private JournalController journal = null!;
    private ControlSettingsController controls = null!;
    private SaveSnapshotRestorationController restore = null!;
    private Node2D rack = null!, basket = null!;
    private Label prompt = null!, title = null!, words = null!, lead = null!;
    private Button close = null!;
    private CanvasLayer reader = null!;
    private ObjectId? inspected;

    private ObjectId? Nearby => seeker.GlobalPosition.DistanceSquaredTo(rack.GlobalPosition) <= 106 * 106
        ? SplitTally.Rack : seeker.GlobalPosition.DistanceSquaredTo(basket.GlobalPosition) <= 106 * 106
            ? SplitTally.Basket : null;

    /// <inheritdoc />
    public override void _Ready()
    {
        GlobalPosition = OpeningRegionProjectionSource.BleachGreen;
        seeker = GetNode<Seeker>("../Seeker");
        journal = GetNode<JournalController>("../JournalController");
        controls = GetNode<ControlSettingsController>("../ControlSettingsController");
        restore = GetNode<SaveSnapshotRestorationController>("../SaveSnapshotRestorationController");
        rack = GetNode<Node2D>("Rack");
        basket = GetNode<Node2D>("Basket");
        prompt = GetNode<Label>("Prompt");
        reader = GetNode<CanvasLayer>("Reader");
        var card = reader.GetNode<Panel>("Shade/Card");
        title = card.GetNode<Label>("Title");
        words = card.GetNode<Label>("Words");
        lead = card.GetNode<Label>("Lead");
        close = card.GetNode<Button>("Close");
        close.Pressed += Close;
        restore.PresentationReset += Close;
    }

    /// <inheritdoc />
    public override void _ExitTree() => restore.PresentationReset -= Close;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        var site = Nearby;
        if (reader.Visible && (inspected != site || SliceEndPanelController.IsOpenFor(this))) { Close(); }
        prompt.Visible = site is not null && !reader.Visible && ControlInputContext.WorldAllowed(this);
        if (!prompt.Visible) { return; }
        bool west = site == SplitTally.Rack;
        prompt.Position = new Vector2((west ? rack : basket).Position.X - 124, 44);
        prompt.Text = $"{(west ? "DRYING RACK" : "MENDING BASKET")}  ·  {controls.ShortBinding(Search)}";
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (reader.Visible || !ControlInputMatcher.Pressed(@event, Search) || Nearby is not { } site
            || !ControlInputContext.WorldAllowed(this) || GetNode<CanvasLayer>("../DialogueOverlay").Visible
            || GetNode<CanvasLayer>("../SettingsOverlay").Visible) { return; }
        GetViewport().SetInputAsHandled();
        if (journal.Journal is null)
        {
            _ = GetNode<RepresentativeJournalCompositionCoordinator>("../RepresentativeJournalCompositionCoordinator")
                .TryComposeAndInitialize();
        }
        if (journal.Journal is not { } before) { return; }
        var after = SplitTally.Record(before, site);
        if (!ReferenceEquals(after, before) && !journal.TryReplace(before, after)) { return; }
        var note = SplitTally.Examine(site);
        title.Text = note.DisplayName;
        words.Text = note.Description;
        lead.Text = SplitTally.Matched(after) ? SplitTally.Match
            : site == SplitTally.Rack ? "A strand of pink thread trails from the basket to the east."
            : "There’s more pink thread on the drying rack to the west.";
        inspected = site;
        seeker.SuspendForModal(this);
        reader.Show();
        close.GrabFocus();
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (!reader.Visible || @event is not (InputEventKey or InputEventAction or InputEventJoypadButton
            or InputEventJoypadMotion)) { return; }
        GetViewport().SetInputAsHandled();
        if (ControlInputMatcher.Pressed(@event, "ui_cancel") || ControlInputMatcher.Pressed(@event, "ui_accept"))
        { Close(); }
    }

    private void Close()
    {
        if (!reader.Visible) { return; }
        inspected = null;
        reader.Hide();
        seeker.ResumeAfterModal(this);
        ControlInputContext.Current?.Fence();
    }
}
