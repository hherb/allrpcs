using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Journal;
using Allrpcs.Domain.Dialogue;
using Godot;
using Account = Allrpcs.Application.Dialogue.ClerksWindowAccount;
using Point = System.Numerics.Vector2;

namespace Allrpcs.Game;

/// <summary>Bram answers from inside the west window. Only the public claim appears on the shutter.</summary>
public partial class ClerksWindow : Node2D
{
    private const string Search = "focused_search_start";
    private const float Reach = 96;
    private Seeker seeker = null!;
    private JournalController journal = null!;
    private DialogueEventController dialogue = null!;
    private ControlSettingsController controls = null!;
    private SaveSnapshotRestorationController restore = null!;
    private Sprite2D notice = null!;
    private CanvasLayer panel = null!;
    private Label prompt = null!, title = null!, words = null!, hint = null!, heading = null!, paper = null!;
    private Button charge = null!, challenge = null!, seal = null!, post = null!, back = null!, confirm = null!, leave = null!;
    private Button[] choices = [];
    private JournalSnapshot? displayed;
    private ClaimPlace draft;
    private bool Nearby => seeker.GlobalPosition.DistanceSquaredTo(GlobalPosition) <= Reach * Reach;
    private bool Current => panel.Visible && Nearby && displayed is not null && ReferenceEquals(displayed, journal.Journal);

    /// <inheritdoc />
    public override void _Ready()
    {
        seeker = GetNode<Seeker>("../Seeker");
        journal = GetNode<JournalController>("../JournalController");
        dialogue = GetNode<DialogueEventController>("../DialogueEventController");
        controls = GetNode<ControlSettingsController>("../ControlSettingsController");
        restore = GetNode<SaveSnapshotRestorationController>("../SaveSnapshotRestorationController");
        notice = GetNode<Sprite2D>("Notice");
        prompt = GetNode<Label>("Prompt");
        panel = GetNode<CanvasLayer>("Conversation");
        var card = panel.GetNode<Control>("Shade/Card");
        title = card.GetNode<Label>("Title");
        words = card.GetNode<Label>("Words");
        hint = card.GetNode<Label>("Hint");
        heading = card.GetNode<Label>("Paper/Heading");
        paper = card.GetNode<Label>("Paper/Text");
        Button Action(string name, Action pressed)
        {
            var button = card.GetNode<Button>("Options/" + name);
            button.Pressed += pressed;
            return button;
        }
        charge = Action("Charge", () => Ask(false));
        challenge = Action("Challenge", () => Ask(true));
        seal = Action("Seal", () => Preview(ClaimPlace.Sealed));
        post = Action("Post", () => Preview(ClaimPlace.Posted));
        back = Action("Back", () => Preview(ClaimPlace.None));
        confirm = Action("Confirm", Confirm);
        leave = Action("Leave", Close);
        controls.Changed += UpdatePrompt;
        restore.PresentationReset += Reset;
        UpdatePrompt();
        Reset();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        controls.Changed -= UpdatePrompt;
        restore.PresentationReset -= Reset;
    }

    private void UpdatePrompt() => prompt.Text = $"WAGE WINDOW  ·  {controls.ShortBinding(Search)}";

    private void Reset()
    {
        Close();
        notice.Visible = journal.Journal is { } saved && Account.Read(saved).Filed == ClaimPlace.Posted;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (panel.Visible && (!Current || SliceEndPanelController.IsOpenFor(this))) { Close(); }
        prompt.Visible = Nearby && !panel.Visible && ControlInputContext.WorldAllowed(this);
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (panel.Visible || !Nearby || !ControlInputMatcher.Pressed(@event, Search)
            || !ControlInputContext.WorldAllowed(this) || GetNode<CanvasLayer>("../DialogueOverlay").Visible
            || GetNode<CanvasLayer>("../SettingsOverlay").Visible) { return; }
        GetViewport().SetInputAsHandled();
        if (journal.Journal is null)
        {
            _ = GetNode<RepresentativeJournalCompositionCoordinator>("../RepresentativeJournalCompositionCoordinator")
                .TryComposeAndInitialize();
        }
        if (journal.Journal is not { } before) { return; }
        seeker.SuspendForModal(this);
        panel.Show();
        Present(before);
    }

    private void Ask(bool aboutWood)
    {
        if (!Current || displayed is not { } before || !(aboutWood ? challenge : charge).Visible) { return; }
        var state = Account.Read(before);
        if (state.Filed != ClaimPlace.None || state.Offered || (aboutWood && !state.CanChallenge)) { return; }
        string reply = aboutWood ? Account.Admission : Account.Charge;
        var delivery = new DialogueDelivery(new DialogueUtterance(Account.Clerk, reply), DialogueDeliveryMode.OrdinarySpeech);
        var listener = new DialogueHearingCandidate(before.SeekerId, new Point(seeker.GlobalPosition.X, seeker.GlobalPosition.Y));
        if (!dialogue.TryOccur(delivery, new Point(GlobalPosition.X, GlobalPosition.Y), Reach, 24, [listener])
            || dialogue.LastOccurredEvent is not { } speech
            || !speech.Audience.ListenerCharacterIds.Contains(before.SeekerId)) { return; }
        var after = HeardTestimonyTransition.Record(before, speech);
        if (!ReferenceEquals(before, after) && !journal.TryReplace(before, after)) { return; }
        Present(after);
    }

    private void Preview(ClaimPlace place)
    {
        if (!Current || displayed is not { } before || Account.Read(before) is not { Offered: true, Filed: ClaimPlace.None })
        { return; }
        if (place == ClaimPlace.None ? !back.Visible : draft != ClaimPlace.None) { return; }
        Present(before, place);
    }

    private void Confirm()
    {
        if (!Current || !confirm.Visible || displayed is not { } before) { return; }
        var after = Account.FileClaim(before, draft);
        if (ReferenceEquals(before, after) || !journal.TryReplace(before, after)) { return; }
        notice.Visible = draft == ClaimPlace.Posted;
        Present(after);
    }

    private void Present(JournalSnapshot current, ClaimPlace preview = ClaimPlace.None)
    {
        displayed = current;
        draft = preview;
        var state = Account.Read(current);
        bool filed = state.Filed != ClaimPlace.None;
        bool reviewing = preview != ClaimPlace.None;
        charge.Visible = !filed && !state.Offered && !state.Asked;
        challenge.Visible = !filed && !state.Offered && state.CanChallenge;
        seal.Visible = post.Visible = !filed && state.Offered && !reviewing;
        back.Visible = confirm.Visible = reviewing;
        confirm.Text = preview == ClaimPlace.Posted ? "Post the claim" : "Seal the claim";
        leave.Text = !filed && state.Offered ? "Decide later" : "Leave";
        choices = new[] { charge, challenge, seal, post, back, confirm, leave }.Where(b => b.Visible).ToArray();
        heading.Text = state.Offered ? "CLAIM FOR ONE DAY" : "WAGE BOOK   /   THIRD DAY";
        paper.Text = state.Offered ? Account.Claim : "Nell   /   Laundry\n\nOne shirt spoiled.\nDeduct one day’s pay.";
        if (filed)
        {
            bool posted = state.Filed == ClaimPlace.Posted;
            title.Text = posted ? "Posted at the window" : "Sealed for Nell";
            words.Text = posted ? "Bram’s signature sits beneath Nell’s name. Anyone passing the window can read the claim."
                : "A folded paper lies beneath the ledger, its seal unbroken. Only Nell’s name shows on the outside.";
            hint.Text = "Your copy is in Observations. No payment is recorded.";
        }
        else if (reviewing)
        {
            bool posting = preview == ClaimPlace.Posted;
            title.Text = posting ? "Post it at market?" : "Seal it for Nell?";
            words.Text = posting ? "The other workers could speak up now. They would also see Nell’s name and what she lost."
                : "The paper will wait for Nell, out of public view. Until she wakes, nobody can take it to the master for her.";
            hint.Text = "The payer isn’t named. You can still go back.";
        }
        else
        {
            title.Text = state.Offered || state.Asked ? "Bram   /   Wage clerk" : "Redwick   /   The wage window";
            words.Text = state.Offered ? Account.Admission : state.Asked ? Account.Charge
                : "A hand slides a book across the sill. The pen has bitten so deep into Nell’s name that you can read it on the next page.";
            hint.Text = state.Offered ? "Read the claim and choose who can see it."
                : state.CanChallenge ? "You can ask about the wood without naming Kit."
                : state.BothPieces ? "Ask Kit on the north bank about the split tally."
                : state.Asked ? "Follow the north trail west of the market." : "A pen taps twice behind the shutter.";
        }
        leave.GrabFocus();
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (!panel.Visible || @event is not (InputEventKey or InputEventAction or InputEventJoypadButton
            or InputEventJoypadMotion)) { return; }
        GetViewport().SetInputAsHandled();
        if (ControlInputMatcher.Pressed(@event, "ui_cancel")) { Close(); return; }
        int index = Array.FindIndex(choices, b => b.HasFocus());
        if (ControlInputMatcher.Pressed(@event, "ui_accept"))
        {
            if (index >= 0) { choices[index].EmitSignal(BaseButton.SignalName.Pressed); }
            return;
        }
        bool reverse = ControlInputMatcher.Pressed(@event, "ui_left") || ControlInputMatcher.Pressed(@event, "ui_focus_prev");
        if (reverse || ControlInputMatcher.Pressed(@event, "ui_right") || ControlInputMatcher.Pressed(@event, "ui_focus_next"))
        {
            choices[(index + (reverse ? -1 : 1) + choices.Length) % choices.Length].GrabFocus();
        }
    }

    private void Close()
    {
        if (!panel.Visible) { return; }
        displayed = null;
        draft = ClaimPlace.None;
        panel.Hide();
        seeker.ResumeAfterModal(this);
        ControlInputContext.Current?.Fence();
    }
}
