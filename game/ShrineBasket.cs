using Allrpcs.Application.Journal;
using Allrpcs.Domain.Identifiers;
using Godot;

namespace Allrpcs.Game;

/// <summary>Read the tag and optionally tie an answering signal outside the old shrine.</summary>
public partial class ShrineBasket : Node2D
{
    private const string Search = "focused_search_start";
    private Seeker seeker = null!;
    private CharacterId orin = null!;
    private JournalController journal = null!;
    private SaveSnapshotRestorationController restore = null!;
    private ControlSettingsController controls = null!;
    private CanvasLayer reader = null!;
    private Label hint = null!, lead = null!, status = null!, caption = null!;
    private Node2D first = null!, second = null!, outside = null!;
    private Button tie = null!, undo = null!, finish = null!, leave = null!;
    private Button[] choices = [];
    private JournalSnapshot? shown;
    private bool holding;
    private bool Nearby => seeker.GlobalPosition.DistanceSquaredTo(GlobalPosition) <= 88 * 88
        && seeker.GlobalPosition.Y > OpeningRegionOldShrineGeometry.ShrineBottom;

    /// <inheritdoc />
    public override void _Ready()
    {
        seeker = GetNode<Seeker>("../Seeker");
        orin = GetNode<TemporaryOrdinaryCharacterParticipantSource>("../TemporaryOrdinaryCharacterParticipantSource")
            .Participants[1].Identity.Id;
        journal = GetNode<JournalController>("../JournalController");
        restore = GetNode<SaveSnapshotRestorationController>("../SaveSnapshotRestorationController");
        controls = GetNode<ControlSettingsController>("../ControlSettingsController");
        reader = GetNode<CanvasLayer>("Reader");
        outside = GetNode<Node2D>("Signal");
        hint = GetNode<Label>("Hint");
        lead = GetNode<Label>("../CommandOverlay/Panel/ShrineLead");
        var card = reader.GetNode<Control>("Shade/Card");
        card.GetNode<Label>("Tag").Text = ShrineSignal.Request;
        status = card.GetNode<Label>("Status");
        caption = card.GetNode<Label>("Caption");
        first = card.GetNode<Node2D>("First");
        second = card.GetNode<Node2D>("Second");
        tie = card.GetNode<Button>("Tie");
        undo = card.GetNode<Button>("Undo");
        finish = card.GetNode<Button>("Finish");
        leave = card.GetNode<Button>("Leave");
        tie.Pressed += () => Tie(tie);
        undo.Pressed += () => Tie(undo);
        finish.Pressed += () => Tie(finish);
        leave.Pressed += Close;
        restore.PresentationReset += Reset;
        controls.Changed += UpdateHint;
        UpdateHint();
        Reset();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        restore.PresentationReset -= Reset;
        controls.Changed -= UpdateHint;
    }

    private void UpdateHint() => hint.Text = $"CARTER’S BASKET  ·  {controls.ShortBinding(Search)}";

    private void Reset()
    {
        Close();
        RefreshWorld();
    }

    private void RefreshWorld()
    {
        shown = journal.Journal;
        outside.Visible = shown is not null && ShrineSignal.Answered(shown);
        lead.Text = !reader.Visible && !outside.Visible && shown is not null && ShrineSignal.Understood(shown, orin)
            ? "Red thread · Look on the bridge just south of the old shrine." : string.Empty;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (reader.Visible && (!Nearby || SliceEndPanelController.IsOpenFor(this))) { Close(); }
        if (!ReferenceEquals(shown, journal.Journal)) { RefreshWorld(); }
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
        var after = ShrineSignal.Read(before);
        if (!ReferenceEquals(before, after) && !journal.TryReplace(before, after)) { return; }
        seeker.SuspendForModal(this);
        reader.Show();
        Present(after);
    }

    private void Present(JournalSnapshot current)
    {
        RefreshWorld();
        bool done = outside.Visible;
        bool ready = !done && ShrineSignal.Understood(current, orin);
        first.Visible = done || holding;
        second.Visible = done;
        tie.Visible = ready && !holding;
        undo.Visible = finish.Visible = ready && holding;
        choices = holding ? [undo, finish, leave] : ready ? [tie, leave] : [leave];
        caption.Text = done ? "Two knots left for the carter" : holding ? "One loose knot" : "A length of red cord";
        status.Text = done ? ShrineSignal.Reply
            : holding ? "The first knot will slip free if you leave. Tie the second to send your answer."
            : ready ? "Orin understood the message. You can leave a signal or walk away."
            : $"Find the message at Redwick market. Ask Orin about the wagon in the square ({controls.ShortBinding("sage_consult")}).";
        leave.Text = holding ? "Let go and leave" : "Leave";
        leave.GrabFocus();
    }

    private void Tie(Button action)
    {
        if (!reader.Visible || !action.Visible || !Nearby || journal.Journal is not { } current
            || !ReferenceEquals(current, shown) || ShrineSignal.Answered(current)
            || !ShrineSignal.Understood(current, orin)) { return; }
        if (action == finish)
        {
            if (!holding) { return; }
            var after = ShrineSignal.Answer(current, orin);
            if (ReferenceEquals(current, after) || !journal.TryReplace(current, after)) { return; }
            current = after;
        }
        holding = action == tie;
        Present(current);
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (!reader.Visible || @event is not (InputEventKey or InputEventAction or InputEventJoypadButton
            or InputEventJoypadMotion)) { return; }
        GetViewport().SetInputAsHandled();
        if (ControlInputMatcher.Pressed(@event, "ui_cancel")) { Close(); return; }
        int index = Array.FindIndex(choices, choice => choice.HasFocus());
        if (ControlInputMatcher.Pressed(@event, "ui_accept"))
        {
            if (index >= 0) { choices[index].EmitSignal(BaseButton.SignalName.Pressed); }
            return;
        }
        bool back = ControlInputMatcher.Pressed(@event, "ui_left") || ControlInputMatcher.Pressed(@event, "ui_focus_prev");
        if (back || ControlInputMatcher.Pressed(@event, "ui_right") || ControlInputMatcher.Pressed(@event, "ui_focus_next"))
        {
            choices[(index + (back ? -1 : 1) + choices.Length) % choices.Length].GrabFocus();
        }
    }

    private void Close()
    {
        if (!reader.Visible) { return; }
        holding = false;
        reader.Hide();
        seeker.ResumeAfterModal(this);
        ControlInputContext.Current?.Fence();
        RefreshWorld();
    }
}
