using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;
using Godot;
using Point = System.Numerics.Vector2;

namespace Allrpcs.Game;

/// <summary>Orin's optional square conversations, separate from the clinical consultation.</summary>
public partial class NellWagesPanel : CanvasLayer
{
    private const float Reach = OpeningRegionSageConsultationInputCoordinator.ConsultationRangePixels;
    private Seeker seeker = null!;
    private Marker2D sage = null!;
    private CharacterId orin = null!;
    private JournalController journal = null!;
    private OpeningRegionFirstPatientStabilizationTestimonyCoordinator patient = null!;
    private SaveSnapshotRestorationController restore = null!;
    private ControlSettingsController controls = null!;
    private Label lead = null!, words = null!, note = null!, status = null!;
    private Button nameKit = null!, protect = null!, wagon = null!, leave = null!;
    private Button nail = null!, share = null!, wages = null!;
    private Label heading = null!;
    private Control slip = null!, order = null!;
    private OrinWatchOrder? watch;
    private Action? otherNews;
    private Button[] choices = [];
    private JournalSnapshot? lastJournal;
    private WageAccount account;
    private string directions = string.Empty;

    private bool InRange => seeker.GlobalPosition.DistanceTo(sage.GlobalPosition) <= Reach;

    /// <inheritdoc />
    public override void _Ready()
    {
        seeker = GetNode<Seeker>("../Seeker");
        sage = GetNode<Marker2D>("../SageHearingPosition");
        orin = GetNode<TemporaryOrdinaryCharacterParticipantSource>("../TemporaryOrdinaryCharacterParticipantSource")
            .Participants[1].Identity.Id;
        journal = GetNode<JournalController>("../JournalController");
        patient = GetNode<OpeningRegionFirstPatientStabilizationTestimonyCoordinator>(
            "../OpeningRegionFirstPatientStabilizationTestimonyCoordinator");
        restore = GetNode<SaveSnapshotRestorationController>("../SaveSnapshotRestorationController");
        controls = GetNode<ControlSettingsController>("../ControlSettingsController");
        lead = GetNode<Label>("../CommandOverlay/Panel/NellLead");
        var card = GetNode<Control>("Shade/Card");
        heading = card.GetNode<Label>("Heading");
        slip = card.GetNode<Control>("Slip");
        order = card.GetNode<Control>("Order");
        words = card.GetNode<Label>("Words");
        status = card.GetNode<Label>("Status");
        note = card.GetNode<Label>("Slip/Witness");
        nameKit = card.GetNode<Button>("Choices/NameKit");
        protect = card.GetNode<Button>("Choices/Protect");
        wagon = card.GetNode<Button>("Choices/Wagon");
        leave = card.GetNode<Button>("Choices/Leave");
        nail = card.GetNode<Button>("Choices/Nail");
        share = card.GetNode<Button>("Choices/Share");
        wages = card.GetNode<Button>("Choices/Wages");
        nail.Pressed += () => AskAboutOrder(nail);
        share.Pressed += () => AskAboutOrder(share);
        wages.Pressed += OpenWages;
        nameKit.Pressed += () => Answer(NellWages.Named);
        protect.Pressed += () => Answer(NellWages.Protected);
        leave.Pressed += Close;
        wagon.Pressed += OnWagon;
        restore.PresentationReset += Close;
        controls.Changed += RefreshDirections;
        RefreshDirections();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        restore.PresentationReset -= Close;
        controls.Changed -= RefreshDirections;
    }

    private void RefreshDirections() =>
        directions = $"Nell’s wages: ask Orin in the village square · {controls.ShortBinding("sage_consult")}";

    private WageAccount Current()
    {
        if (!ReferenceEquals(lastJournal, journal.Journal))
        {
            lastJournal = journal.Journal;
            account = lastJournal is null ? WageAccount.Unavailable : NellWages.Read(lastJournal, orin);
        }
        return account;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (Visible && (!InRange || patient.Testimony is not null || SliceEndPanelController.IsOpenFor(this)))
        {
            Close();
        }
        lead.Text = !Visible && patient.Testimony is null && Current() == WageAccount.Undecided
            ? directions : string.Empty;
    }

    internal bool TryOpen(Action tellLastLoad)
    {
        if (Visible) { return true; }
        var state = Current();
        if (!InRange || patient.Testimony is not null || journal.Journal is not { } current) { return false; }
        var topic = OrinWatchOrder.Read(current, orin);
        if (topic is null && state == WageAccount.Unavailable) { return false; }
        otherNews = tellLastLoad;
        seeker.SuspendForModal(this);
        Show();
        if (topic is null) { Present(state, false); }
        else { PresentOrder(topic); }
        return true;
    }

    private void PresentOrder(OrinWatchOrder topic)
    {
        watch = topic;
        heading.Text = "ORIN   /   The watch order";
        slip.Visible = nameKit.Visible = protect.Visible = false;
        order.Visible = nail.Visible = true;
        wages.Visible = Current() != WageAccount.Unavailable;
        share.Visible = topic.News is not null;
        share.Text = topic.Told ? "Hear his reply again"
            : topic.News == OrinWatchOrder.Posted ? "Show my posted note" : "Tell him about Sera";
        wagon.Text = "The wagon";
        leave.Text = "Leave";
        choices = new[] { nail, share, wages, wagon, leave }.Where(button => button.Visible).ToArray();
        words.Text = topic.Opening;
        status.Text = "Ask Orin";
        leave.GrabFocus();
    }

    private void AskAboutOrder(Button button)
    {
        if (!Visible || !button.Visible || !InRange || patient.Testimony is not null || watch is null
            || journal.Journal is not { } before || OrinWatchOrder.Read(before, orin) != watch) { return; }
        string? reply = button == nail ? OrinWatchOrder.Nail : watch.News;
        if (reply is null || !TryRecord(before, reply)) { return; }
        PresentOrder(OrinWatchOrder.Read(journal.Journal!, orin)!);
        words.Text = reply;
        status.Text = ReferenceEquals(before, journal.Journal) ? "Already in Testimony" : "Added to Testimony";
    }

    private void OpenWages()
    {
        if (!Visible || !wages.Visible || !InRange || patient.Testimony is not null
            || Current() == WageAccount.Unavailable) { return; }
        Present(Current(), false);
    }

    private void Present(WageAccount state, bool justAnswered)
    {
        watch = null;
        heading.Text = "ORIN   /   Nell’s wages";
        slip.Visible = true;
        order.Visible = nail.Visible = share.Visible = wages.Visible = false;
        wagon.Text = "Ask about the wagon";
        bool pending = state == WageAccount.Undecided;
        bool named = state == WageAccount.KitNamed;
        nameKit.Visible = protect.Visible = pending;
        choices = pending ? [nameKit, protect, wagon, leave] : [wagon, leave];
        leave.Text = pending ? "Decide later" : "Leave";
        note.Text = pending ? "Not entered" : named ? "Kit" : "Orin";
        words.Text = pending
            ? "You tell Orin someone paid for the pink shirt. He finds Nell’s name in the wage book. Beside it, a whole day struck out.\n\n“Who paid?” His pen hovers over the page."
            : named ? NellWages.Named : NellWages.Protected;
        status.Text = pending ? "Whose name goes in the book?" : justAnswered
            ? "Orin’s reply added to Testimony" : "From Testimony · Orin’s promise";
        // A second Enter must never disclose Kit's name by accident.
        leave.GrabFocus();
    }

    private void Answer(string reply)
    {
        if (!Visible || watch is not null || !InRange || patient.Testimony is not null || journal.Journal is not { } before
            || Current() != WageAccount.Undecided) { return; }
        if (TryRecord(before, reply)) { Present(Current(), true); }
    }

    private bool TryRecord(JournalSnapshot before, string reply)
    {
        var dialogue = GetNode<DialogueEventController>("../DialogueEventController");
        var delivery = new DialogueDelivery(new DialogueUtterance(orin, reply), DialogueDeliveryMode.OrdinarySpeech);
        var source = sage.GlobalPosition;
        var listener = seeker.GlobalPosition;
        if (!dialogue.TryOccur(delivery, new Point(source.X, source.Y), Reach, 24,
                [new DialogueHearingCandidate(before.SeekerId, new Point(listener.X, listener.Y))])
            || dialogue.LastOccurredEvent is not { } speech || !speech.Audience.ListenerCharacterIds.Contains(before.SeekerId)
            || !journal.TryReplace(before, HeardTestimonyTransition.Record(before, speech)))
        {
            status.Text = "Couldn’t record Orin’s reply. Try again.";
            return false;
        }
        return true;
    }

    private void OnWagon()
    {
        if (!Visible || !InRange || patient.Testimony is not null) { return; }
        var tell = otherNews;
        Close();
        tell?.Invoke();
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (!Visible || @event is not (InputEventKey or InputEventJoypadButton or InputEventJoypadMotion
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
        if (!Visible) { return; }
        otherNews = null;
        foreach (var option in choices) { if (option.HasFocus()) { option.ReleaseFocus(); } }
        Hide();
        seeker.ResumeAfterModal(this);
        ControlInputContext.Current?.Fence();
    }
}
