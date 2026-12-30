using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;
using Godot;
using Point = System.Numerics.Vector2;

namespace Allrpcs.Game;

/// <summary>An optional, authored conversation on the north bank, clear of the bridge.</summary>
public partial class KitNorthBank : Node2D
{
    private const string Search = "focused_search_start";
    private const float Reach = 130;
    private Seeker seeker = null!;
    private ControlSettingsController controls = null!;
    private SaveSnapshotRestorationController restore = null!;
    private JournalController journal = null!;
    private CanvasLayer panel = null!;
    private Label hint = null!, words = null!, status = null!;
    private Button shirt = null!, bell = null!, pay = null!, leave = null!;
    private Button[] choices = [];

    private bool InRange => seeker.GlobalPosition.Y < OpeningRegionStreamLaundryGeometry.StreamTop
        && seeker.GlobalPosition.DistanceSquaredTo(GlobalPosition) <= Reach * Reach;

    /// <inheritdoc />
    public override void _Ready()
    {
        seeker = GetNode<Seeker>("../Seeker");
        controls = GetNode<ControlSettingsController>("../ControlSettingsController");
        restore = GetNode<SaveSnapshotRestorationController>("../SaveSnapshotRestorationController");
        journal = GetNode<JournalController>("../JournalController");
        hint = GetNode<Label>("Hint");
        panel = GetNode<CanvasLayer>("Conversation");
        var card = panel.GetNode<Control>("Shade/Card");
        words = card.GetNode<Label>("Words");
        status = card.GetNode<Label>("Status");
        shirt = card.GetNode<Button>("Topics/Shirt");
        bell = card.GetNode<Button>("Topics/Bell");
        pay = card.GetNode<Button>("Topics/Pay");
        leave = card.GetNode<Button>("Topics/Leave");
        shirt.Pressed += () => Ask(shirt);
        bell.Pressed += () => Ask(bell);
        pay.Pressed += () => Ask(pay);
        leave.Pressed += Close;
        controls.Changed += UpdateHint;
        restore.PresentationReset += Close;
        UpdateHint();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        controls.Changed -= UpdateHint;
        restore.PresentationReset -= Close;
    }

    private void UpdateHint() => hint.Text = $"KIT  ·  {controls.ShortBinding(Search)}";

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (panel.Visible && (!InRange || SliceEndPanelController.IsOpenFor(this))) { Close(); }
        hint.Visible = InRange && !panel.Visible && ControlInputContext.WorldAllowed(this);
        // Kit is stationary. Keep the existing actor ranks and sort only his own figure.
        ZIndex = seeker.GlobalPosition.Y < GlobalPosition.Y ? seeker.ZIndex + 1 : 0;
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!ControlInputMatcher.Pressed(@event, Search) || panel.Visible || !InRange
            || !ControlInputContext.WorldAllowed(this) || GetNode<CanvasLayer>("../DialogueOverlay").Visible
            || GetNode<CanvasLayer>("../SettingsOverlay").Visible) { return; }
        GetViewport().SetInputAsHandled();
        if (journal.Journal is null)
        {
            _ = GetNode<RepresentativeJournalCompositionCoordinator>("../RepresentativeJournalCompositionCoordinator")
                .TryComposeAndInitialize();
        }
        if (journal.Journal is not { } current) { return; }
        pay.Visible = KitConversation.PaymentAnswer(current) is not null;
        choices = pay.Visible ? [shirt, bell, pay, leave] : [shirt, bell, leave];
        seeker.SuspendForModal(this);
        panel.Show();
        words.Text = KitConversation.Greeting(current);
        status.Text = "Ask Kit";
        (pay.Visible ? pay : shirt).GrabFocus();
    }

    private void Ask(Button topic)
    {
        if (!panel.Visible || !InRange || journal.Journal is not { } before) { return; }
        // Check the observation again at activation, even for a programmatically pressed button.
        string? answer = topic == shirt ? KitConversation.Shirt
            : topic == bell ? KitConversation.Bell : KitConversation.PaymentAnswer(before);
        if (answer is null) { return; }
        var dialogue = GetNode<DialogueEventController>("../DialogueEventController");
        var delivery = new DialogueDelivery(new DialogueUtterance(KitConversation.Speaker, answer),
            DialogueDeliveryMode.OrdinarySpeech);
        if (!dialogue.TryOccur(delivery, new Point(GlobalPosition.X, GlobalPosition.Y), Reach, 24,
            [new DialogueHearingCandidate(before.SeekerId, new Point(seeker.GlobalPosition.X, seeker.GlobalPosition.Y))])
            || dialogue.LastOccurredEvent is not { } speech
            || !speech.Audience.ListenerCharacterIds.Contains(before.SeekerId)) { return; }
        var after = HeardTestimonyTransition.Record(before, speech);
        bool repeated = ReferenceEquals(before, after);
        words.Text = answer;
        status.Text = repeated ? "Already in Testimony"
            : journal.TryReplace(before, after) ? "Added to Testimony" : "Could not add to Testimony";
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (!panel.Visible || @event is not (InputEventKey or InputEventJoypadButton or InputEventJoypadMotion
            or InputEventAction)) { return; }
        GetViewport().SetInputAsHandled();
        if (ControlInputMatcher.Pressed(@event, "ui_cancel")) { Close(); return; }
        int index = Array.FindIndex(choices, option => option.HasFocus());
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
        if (!panel.Visible) { return; }
        foreach (var option in choices) { if (option.HasFocus()) { option.ReleaseFocus(); } }
        panel.Hide();
        seeker.ResumeAfterModal(this);
        ControlInputContext.Current?.Fence();
    }
}
