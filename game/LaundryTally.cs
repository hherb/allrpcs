using Allrpcs.Application.Inventory;
using Allrpcs.Application.Journal;
using Godot;

namespace Allrpcs.Game;

/// <summary>A two-sided wash tally. Only reading the reverse records Kit's account.</summary>
public partial class LaundryTally : Node2D
{
    private const string Search = "focused_search_start";
    private const string Front = "Six shirts in. Five returned white.\nOne spoiled. Charge Nell one day’s wages.\n\nA second hand has written on the back.";
    private Seeker seeker = null!;
    private MapStructuresPresentation buildings = null!;
    private ControlSettingsController controls = null!;
    private SaveSnapshotRestorationController restore = null!;
    private CanvasLayer reader = null!;
    private Label prompt = null!, title = null!, words = null!, detail = null!;
    private Button turn = null!, leave = null!;
    private bool reverse;

    // Allow both entrances, but never read through a wall.
    private bool InReach => GlobalPosition.DistanceSquaredTo(seeker.GlobalPosition) <= 152 * 152
        && seeker.GlobalPosition.X is > OpeningRegionStreamLaundryGeometry.LaundryLeft
            and < OpeningRegionStreamLaundryGeometry.LaundryRight
        && seeker.GlobalPosition.Y is > OpeningRegionStreamLaundryGeometry.LaundryTop
            and < OpeningRegionStreamLaundryGeometry.LaundryBottom;

    /// <inheritdoc />
    public override void _Ready()
    {
        seeker = GetNode<Seeker>("../Seeker");
        buildings = GetNode<MapStructuresPresentation>("../MapStructuresPresentation");
        controls = GetNode<ControlSettingsController>("../ControlSettingsController");
        restore = GetNode<SaveSnapshotRestorationController>("../SaveSnapshotRestorationController");
        reader = GetNode<CanvasLayer>("Reader");
        prompt = GetNode<Label>("Prompt");
        var card = reader.GetNode<Control>("Shade/Card");
        title = card.GetNode<Label>("Title");
        words = card.GetNode<Label>("Words");
        detail = card.GetNode<Label>("Detail");
        turn = card.GetNode<Button>("Turn");
        leave = card.GetNode<Button>("Leave");
        turn.Pressed += Flip;
        leave.Pressed += Close;
        controls.Changed += Hint;
        restore.PresentationReset += Close;
        Hint();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        controls.Changed -= Hint;
        restore.PresentationReset -= Close;
    }

    private void Hint() => prompt.Text = $"WASH TALLY  ·  {controls.ShortBinding(Search)}";

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        Visible = buildings.IsCutaway("Laundry");
        if (reader.Visible && (!InReach || SliceEndPanelController.IsOpenFor(this))) { Close(); }
        prompt.Visible = InReach && !reader.Visible && ControlInputContext.WorldAllowed(this);
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!ControlInputMatcher.Pressed(@event, Search) || reader.Visible || !InReach
            || !ControlInputContext.WorldAllowed(this) || GetNode<CanvasLayer>("../DialogueOverlay").Visible
            || GetNode<CanvasLayer>("../SettingsOverlay").Visible) { return; }
        GetViewport().SetInputAsHandled();
        seeker.SuspendForModal(this);
        reader.Show();
        ShowFront();
        turn.GrabFocus();
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (!reader.Visible || @event is not (InputEventKey or InputEventJoypadButton or InputEventJoypadMotion
            or InputEventAction)) { return; }
        GetViewport().SetInputAsHandled();
        if (ControlInputMatcher.Pressed(@event, "ui_cancel")) { Close(); }
        else if (ControlInputMatcher.Pressed(@event, "ui_accept"))
        {
            if (leave.HasFocus()) { Close(); }
            else { Flip(); }
        }
        else if (ControlInputMatcher.Pressed(@event, "ui_left") || ControlInputMatcher.Pressed(@event, "ui_right")
            || ControlInputMatcher.Pressed(@event, "ui_focus_next") || ControlInputMatcher.Pressed(@event, "ui_focus_prev"))
        {
            (turn.HasFocus() ? leave : turn).GrabFocus();
        }
    }

    private void ShowFront()
    {
        reverse = false;
        title.Text = "Wash tally";
        words.Text = Front;
        detail.Text = "For Nell, care of her sister Sera at Redwick market.";
        turn.Text = "Turn it over";
    }

    private void Flip()
    {
        if (!reader.Visible || !InReach) { return; }
        if (reverse) { ShowFront(); return; }
        var journal = GetNode<JournalController>("../JournalController");
        if (journal.Journal is null)
        {
            _ = GetNode<RepresentativeJournalCompositionCoordinator>("../RepresentativeJournalCompositionCoordinator")
                .TryComposeAndInitialize();
        }
        if (journal.Journal is not { } before) { detail.Text = "Your journal is unavailable. Try again."; return; }
        var after = LaundryAccount.Record(before);
        bool known = ReferenceEquals(before, after);
        if (!known && !journal.TryReplace(before, after)) { detail.Text = "Could not copy the tally. Try again."; return; }
        reverse = true;
        var inventory = GetNode<InventoryController>("../InventoryController");
        bool readBook = inventory.Carries(before.SeekerId, RiversideNotebook.Book)
            || inventory.Carries(RiversideNotebook.Washer, RiversideNotebook.Book);
        title.Text = "Kit’s note";
        words.Text = LaundryAccount.Note;
        detail.Text = (known ? "In Observations. " : "Copied to Observations. ") + (readBook
            ? "Sera wrote noon at the ford. Kit says first bell here."
            : "Sera might know more. Try Redwick market.");
        turn.Text = "Read the front";
    }

    private void Close()
    {
        if (!reader.Visible) { return; }
        reader.Hide();
        if (turn.HasFocus()) { turn.ReleaseFocus(); }
        if (leave.HasFocus()) { leave.ReleaseFocus(); }
        seeker.ResumeAfterModal(this);
        ControlInputContext.Current?.Fence();
    }
}
