using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;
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
    private CharacterId orin = null!;
    private Button shirt = null!, bell = null!, pay = null!, leave = null!, news = null!;
    private Button tally = null!;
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
        orin = GetNode<TemporaryOrdinaryCharacterParticipantSource>("../TemporaryOrdinaryCharacterParticipantSource")
            .Participants[1].Identity.Id;
        hint = GetNode<Label>("Hint");
        panel = GetNode<CanvasLayer>("Conversation");
        var card = panel.GetNode<Control>("Shade/Card");
        words = card.GetNode<Label>("Words");
        status = card.GetNode<Label>("Status");
        shirt = card.GetNode<Button>("Topics/Shirt");
        bell = card.GetNode<Button>("Topics/Bell");
        pay = card.GetNode<Button>("Topics/Pay");
        leave = card.GetNode<Button>("Topics/Leave");
        news = card.GetNode<Button>("News");
        tally = card.GetNode<Button>("Tally");
        tally.Pressed += () => Ask(tally);
        news.Pressed += () => Ask(news);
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
        var offer = KitWitnessNews.Read(current, orin);
        news.Visible = offer is not null;
        news.Text = offer?.Topic ?? string.Empty;
        tally.Visible = SplitTally.Matched(current);
        words.OffsetBottom = news.Visible || tally.Visible ? 158 : 181;
        status.OffsetLeft = tally.Visible || news.Visible ? 510 : 32;
        status.OffsetTop = tally.Visible ? 24 : 185;
        status.OffsetBottom = tally.Visible ? 52 : 213;
        choices = new[] { news, tally, shirt, bell, pay, leave }.Where(button => button.Visible).ToArray();
        seeker.SuspendForModal(this);
        panel.Show();
        words.Text = offer?.Revisit ?? KitConversation.Greeting(current);
        status.Text = "Ask Kit";
        (pay.Visible ? pay : shirt).GrabFocus();
    }

    private void Ask(Button topic)
    {
        if (!panel.Visible || !topic.Visible || !InRange || journal.Journal is not { } before) { return; }
        // Never disclose a different decision from the one the Seeker selected.
        var offer = topic == news ? KitWitnessNews.Read(before, orin) : null;
        if (topic == news && offer?.Topic != news.Text) { return; }
        if (topic == tally && !SplitTally.Matched(before)) { return; }
        string? answer = topic == tally ? SplitTally.Reply
            : topic == shirt ? KitConversation.Shirt : topic == bell ? KitConversation.Bell
            : topic == pay ? KitConversation.PaymentAnswer(before) : offer?.Reply;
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
        if (!repeated && !journal.TryReplace(before, after))
        {
            status.Text = "Could not add to Testimony";
            return;
        }
        status.Text = repeated ? "Already in Testimony" : "Added to Testimony";
        if (topic == news) { news.Text = KitWitnessNews.Read(after, orin)!.Topic; }
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (!panel.Visible || @event is not (InputEventKey or InputEventJoypadButton or InputEventJoypadMotion
            or InputEventAction)) { return; }
        GetViewport().SetInputAsHandled();
        if (ControlInputMatcher.Pressed(@event, "ui_cancel")) { Close(); return; }
        int index = Array.FindIndex(choices, option => option.HasFocus());
        if ((news.Visible || tally.Visible) && ControlInputMatcher.Pressed(@event, "ui_up"))
        {
            (tally.Visible && (!news.Visible || leave.HasFocus()) ? tally : news).GrabFocus();
            return;
        }
        if ((news.HasFocus() || tally.HasFocus()) && ControlInputMatcher.Pressed(@event, "ui_down"))
        {
            (pay.Visible ? pay : shirt).GrabFocus();
            return;
        }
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
