using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Inventory;
using Allrpcs.Application.Journal;
using Allrpcs.Domain.Characters;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Identifiers;
using Godot;
using Point = System.Numerics.Vector2;

namespace Allrpcs.Game;

/// <summary>An optional, authored exchange at the east end of Redwick market.</summary>
public partial class SeraEncounter : Node2D
{
    private const float Reach = 120;
    private const string FocusAction = "focused_search_start";
    private const string Offer = "My sister Nell washed linen with me. Now she won't wake. I blamed the red water. Will you check my notebook before I say that again?";
    private const string Page = "Third day, first light · Nell slept through the bell. I shook her twice.\nThird day, noon · The first red water reached the ford.\n\nThe ink has run, but the two entries are in the same hand.";
    private const string Returned = "You brought it back. See that little bird in the margin? Nell drew one every time she beat me to the river. I can't remember the last time I won.";
    private const string Kept = "You still have my book. If you show anyone, read both entries aloud. I was so sure about the water that I left out the first one.";
    private enum View { Closed, Offer, Reading, Response, Revisit }
    private View view;
    private Seeker seeker = null!;
    private CharacterId player = null!;
    private InventoryController inventory = null!;
    private SaveSnapshotRestorationController restore = null!;
    private ControlSettingsController controls = null!;
    private CanvasLayer overlay = null!;
    private Sprite2D book = null!;
    private Label prompt = null!, heading = null!, text = null!;
    private Button examine = null!, give = null!, keep = null!, leave = null!;
    private Button[] buttons = [];

    internal Character Washer { get; } = RepresentativeHermitCharacterSource.Create()
        .Single(role => role.Identity.Id == RiversideNotebook.Washer);
    private bool InReach => seeker.GlobalPosition.DistanceTo(GlobalPosition) <= Reach;
    private bool OnCounter => !inventory.Carries(player, RiversideNotebook.Book)
        && !inventory.Carries(Washer.Identity.Id, RiversideNotebook.Book);

    /// <inheritdoc />
    public override void _Ready()
    {
        seeker = GetNode<Seeker>("../Seeker");
        player = GetNode<TemporarySeekerCharacterSource>("../TemporarySeekerCharacterSource").Character.Identity.Id;
        inventory = GetNode<InventoryController>("../InventoryController");
        restore = GetNode<SaveSnapshotRestorationController>("../SaveSnapshotRestorationController");
        controls = GetNode<ControlSettingsController>("../ControlSettingsController");
        overlay = GetNode<CanvasLayer>("Encounter");
        prompt = GetNode<Label>("Prompt");
        book = GetNode<Sprite2D>("Notebook");
        Control card = overlay.GetNode<Control>("Shade/Card");
        heading = card.GetNode<Label>("Heading");
        text = card.GetNode<Label>("Text");
        examine = card.GetNode<Button>("Options/Examine");
        give = card.GetNode<Button>("Options/Return");
        keep = card.GetNode<Button>("Options/Keep");
        leave = card.GetNode<Button>("Options/Close");
        buttons = [examine, give, keep, leave];
        examine.Pressed += Examine;
        give.Pressed += () => Decide(false);
        keep.Pressed += () => Decide(true);
        leave.Pressed += Close;
        restore.PresentationReset += Close;
        controls.Changed += UpdateHint;
        UpdateHint();
        overlay.Hide();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        restore.PresentationReset -= Close;
        controls.Changed -= UpdateHint;
    }

    private void UpdateHint() => prompt.Text = $"SERA  ·  {controls.ShortBinding(FocusAction)}";

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        book.Visible = OnCounter;
        prompt.Visible = view == View.Closed && InReach;
        if (view != View.Closed && (!InReach || SliceEndPanelController.IsOpenFor(this))) { Close(); }
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (view != View.Closed || !InReach || !ControlInputContext.WorldAllowed(this)
            || !ControlInputMatcher.Pressed(@event, FocusAction)
            || GetNode<CanvasLayer>("../DialogueOverlay").Visible || GetNode<CanvasLayer>("../SettingsOverlay").Visible) { return; }
        GetViewport().SetInputAsHandled();
        seeker.SuspendForModal(this);
        overlay.Show();
        if (OnCounter) { Speak(View.Offer, Offer); }
        else { Speak(View.Revisit, inventory.Carries(player, RiversideNotebook.Book) ? Kept : Returned); }
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        var input = @event;
        if (view == View.Closed || input is not (InputEventKey or InputEventJoypadButton or InputEventJoypadMotion)) { return; }
        // Keep navigation and activation in the card; do not route Tab, Enter or Space to world actions.
        GetViewport().SetInputAsHandled();
        if (ControlInputMatcher.Pressed(input, "ui_cancel")) { Close(); return; }
        if (ControlInputMatcher.Pressed(input, "ui_accept"))
        {
            buttons.FirstOrDefault(b => b.Visible && b.HasFocus())?.EmitSignal(BaseButton.SignalName.Pressed);
            return;
        }
        bool back = ControlInputMatcher.Pressed(input, "ui_focus_prev") || ControlInputMatcher.Pressed(input, "ui_left");
        if (!back && !ControlInputMatcher.Pressed(input, "ui_focus_next") && !ControlInputMatcher.Pressed(input, "ui_right")) { return; }
        var available = buttons.Where(b => b.Visible).ToArray();
        int index = Array.FindIndex(available, b => b.HasFocus());
        available[(index + (back ? -1 : 1) + available.Length) % available.Length].GrabFocus();
    }

    private void Examine()
    {
        if (view != View.Offer && !(view == View.Revisit && inventory.Carries(player, RiversideNotebook.Book))) { return; }
        Present(View.Reading, "SERA'S NOTEBOOK   /   A water-stained page", Page);
    }

    private void Decide(bool take)
    {
        if (!InReach || view != View.Reading || !OnCounter) { return; }
        if (!inventory.TryTake(take ? player : Washer.Identity.Id, RiversideNotebook.Book))
        {
            text.Text = "There is no room to carry the notebook. It stays on the counter.";
            return;
        }
        book.Hide();
        Speak(View.Response, take
            ? "Keep it, then. But promise me you won't tear out the page with her drawing."
            : "Thank you. I'll go back to the square and tell them which came first.");
    }

    private void Speak(View next, string words)
    {
        var dialogue = GetNode<DialogueEventController>("../DialogueEventController");
        var journal = GetNode<JournalController>("../JournalController");
        if (journal.Journal is null)
        {
            _ = GetNode<RepresentativeJournalCompositionCoordinator>("../RepresentativeJournalCompositionCoordinator")
                .TryComposeAndInitialize();
        }
        var speech = new DialogueDelivery(new DialogueUtterance(Washer.Identity.Id, words), DialogueDeliveryMode.OrdinarySpeech);
        if (dialogue.TryOccur(speech, new Point(GlobalPosition.X, GlobalPosition.Y), Reach, 24,
            [new DialogueHearingCandidate(player, new Point(seeker.GlobalPosition.X, seeker.GlobalPosition.Y))])
            && dialogue.LastOccurredEvent is { } heard && journal.Journal is { } before)
        {
            var after = HeardTestimonyTransition.Record(before, heard);
            if (!ReferenceEquals(after, before)) { _ = journal.TryReplace(before, after); }
        }
        Present(next, "SERA   /   Redwick market", words);
    }

    private void Present(View next, string title, string words)
    {
        view = next;
        heading.Text = title;
        text.Text = words;
        examine.Visible = next == View.Offer || (next == View.Revisit && inventory.Carries(player, RiversideNotebook.Book));
        give.Visible = keep.Visible = next == View.Reading && OnCounter;
        leave.Text = give.Visible ? "Decide later" : "Leave";
        // A repeated confirmation while reading must never commit a permanent choice.
        (next == View.Reading ? leave : buttons.First(b => b.Visible)).GrabFocus();
    }

    private void Close()
    {
        if (view == View.Closed) { return; }
        view = View.Closed;
        overlay.Hide();
        foreach (var button in buttons) { if (button.HasFocus()) { button.ReleaseFocus(); } }
        seeker.ResumeAfterModal(this);
        ControlInputContext.Current?.Fence();
    }
}
