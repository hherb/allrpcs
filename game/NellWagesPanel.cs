using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;
using Godot;
using Point = System.Numerics.Vector2;

namespace Allrpcs.Game;

/// <summary>Orin can take a statement about Nell without starting the clinical consultation.</summary>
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
        words = card.GetNode<Label>("Words");
        status = card.GetNode<Label>("Status");
        note = card.GetNode<Label>("Slip/Witness");
        nameKit = card.GetNode<Button>("Choices/NameKit");
        protect = card.GetNode<Button>("Choices/Protect");
        wagon = card.GetNode<Button>("Choices/Wagon");
        leave = card.GetNode<Button>("Choices/Leave");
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
        if (state == WageAccount.Unavailable || !InRange || patient.Testimony is not null) { return false; }
        otherNews = tellLastLoad;
        seeker.SuspendForModal(this);
        Show();
        Present(state, false);
        return true;
    }

    private void Present(WageAccount state, bool justAnswered)
    {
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
        if (!Visible || !InRange || patient.Testimony is not null || journal.Journal is not { } before
            || Current() != WageAccount.Undecided) { return; }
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
            return;
        }
        Present(Current(), true);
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
