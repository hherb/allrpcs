using Allrpcs.Application.Journal;
using Godot;

namespace Allrpcs.Game;

/// <summary>Read a watch order in the square and, only by choice, pin a signed note beside it.</summary>
public partial class SquareOrderReader : Node2D
{
    private const string Search = "focused_search_start";
    private Seeker seeker = null!;
    private JournalController journal = null!;
    private SaveSnapshotRestorationController restore = null!;
    private ControlSettingsController controls = null!;
    private CanvasLayer reader = null!;
    private Sprite2D secondSheet = null!;
    private Label hint = null!, heading = null!, account = null!, status = null!;
    private Button post = null!, leave = null!;
    private JournalSnapshot? displayed;

    private bool Nearby => seeker.GlobalPosition.DistanceSquaredTo(GlobalPosition) <= 80 * 80
        && seeker.GlobalPosition.X > OpeningRegionVillageTransitionGeometry.VillageSquareLeft
        && seeker.GlobalPosition.Y > OpeningRegionVillageTransitionGeometry.VillageSquareTop;

    /// <inheritdoc />
    public override void _Ready()
    {
        seeker = GetNode<Seeker>("../Seeker");
        journal = GetNode<JournalController>("../JournalController");
        restore = GetNode<SaveSnapshotRestorationController>("../SaveSnapshotRestorationController");
        controls = GetNode<ControlSettingsController>("../ControlSettingsController");
        reader = GetNode<CanvasLayer>("Reader");
        hint = GetNode<Label>("Hint");
        secondSheet = GetNode<Sprite2D>("SecondSheet");
        var card = reader.GetNode<Control>("Shade/Card");
        card.GetNode<Label>("Order").Text = SquareOrder.Order;
        heading = card.GetNode<Label>("Heading");
        account = card.GetNode<Label>("Account");
        status = card.GetNode<Label>("Status");
        post = card.GetNode<Button>("Post");
        leave = card.GetNode<Button>("Leave");
        post.Pressed += Post;
        leave.Pressed += Close;
        controls.Changed += UpdateHint;
        restore.PresentationReset += Reset;
        UpdateHint();
        Reset();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        controls.Changed -= UpdateHint;
        restore.PresentationReset -= Reset;
    }

    private void UpdateHint() => hint.Text = $"WATCH ORDER  ·  {controls.ShortBinding(Search)}";

    private void Reset()
    {
        Close();
        secondSheet.Visible = journal.Journal is { } current && SquareOrder.Posted(current);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (reader.Visible && (!Nearby || SliceEndPanelController.IsOpenFor(this))) { Close(); }
        hint.Visible = Nearby && !reader.Visible && ControlInputContext.WorldAllowed(this);
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (reader.Visible || !Nearby || !ControlInputContext.WorldAllowed(this)
            || !ControlInputMatcher.Pressed(@event, Search) || GetNode<CanvasLayer>("../DialogueOverlay").Visible
            || GetNode<CanvasLayer>("../SettingsOverlay").Visible) { return; }
        GetViewport().SetInputAsHandled();
        if (journal.Journal is null)
        {
            _ = GetNode<RepresentativeJournalCompositionCoordinator>("../RepresentativeJournalCompositionCoordinator")
                .TryComposeAndInitialize();
        }
        if (journal.Journal is not { } before) { return; }
        var after = SquareOrder.Read(before);
        if (!ReferenceEquals(before, after) && !journal.TryReplace(before, after)) { return; }
        seeker.SuspendForModal(this);
        reader.Show();
        Present(after);
    }

    private void Present(JournalSnapshot current)
    {
        displayed = current;
        bool posted = SquareOrder.Posted(current);
        secondSheet.Visible = posted;
        post.Visible = SquareOrder.CanPost(current);
        heading.Text = posted ? "Posted beside the order" : post.Visible ? "Your draft" : "A loose corner";
        account.Text = posted || post.Visible ? SquareOrder.Account
            : "Someone has tried to pull the nail free. There’s a crescent of blood under its head.\n\n"
                + "What did Sera actually see? Ask her at Redwick about the laundry tally.";
        status.Text = posted ? "Your account is public. The watch order still stands."
            : post.Visible ? "Only pin this if you want the whole square to read it." : "Watch order copied to Observations.";
        leave.Text = post.Visible ? "Leave without posting" : "Leave";
        leave.GrabFocus();
    }

    private void Post()
    {
        if (!reader.Visible || !post.Visible || !Nearby || displayed is not { } before
            || !ReferenceEquals(before, journal.Journal)) { return; }
        var after = SquareOrder.Post(before);
        if (!ReferenceEquals(before, after) && journal.TryReplace(before, after)) { Present(after); }
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        var input = @event;
        if (!reader.Visible || input is not (InputEventKey or InputEventAction or InputEventJoypadButton
            or InputEventJoypadMotion)) { return; }
        GetViewport().SetInputAsHandled();
        if (ControlInputMatcher.Pressed(input, "ui_cancel")) { Close(); return; }
        if (ControlInputMatcher.Pressed(input, "ui_accept"))
        {
            if (post.HasFocus()) { Post(); }
            else { Close(); }
            return;
        }
        if (post.Visible && (ControlInputMatcher.Pressed(input, "ui_left") || ControlInputMatcher.Pressed(input, "ui_right")
            || ControlInputMatcher.Pressed(input, "ui_focus_prev") || ControlInputMatcher.Pressed(input, "ui_focus_next")))
        {
            (post.HasFocus() ? leave : post).GrabFocus();
        }
    }

    private void Close()
    {
        if (!reader.Visible) { return; }
        displayed = null;
        reader.Hide();
        seeker.ResumeAfterModal(this);
        ControlInputContext.Current?.Fence();
    }
}
