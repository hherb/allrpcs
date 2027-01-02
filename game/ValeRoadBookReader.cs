using Allrpcs.Application.Journal;
using Godot;

namespace Allrpcs.Game;

/// <summary>A courier's open book at the fork between the shrine road and the wagon.</summary>
public partial class ValeRoadBookReader : Node2D
{
    private const string Search = "focused_search_start";
    private Seeker seeker = null!;
    private JournalController journal = null!;
    private FocusedSearchActivityController searches = null!;
    private ControlSettingsController controls = null!;
    private SaveSnapshotRestorationController restore = null!;
    private CanvasLayer reader = null!;
    private Label hint = null!, title = null!, directions = null!, detail = null!;
    private Button bridge = null!, wagon = null!, confirm = null!, back = null!, leave = null!;
    private Button[] choices = [];
    private LetterStop draft;
    private JournalSnapshot? opened;

    private bool Nearby => seeker.GlobalPosition.DistanceSquaredTo(GlobalPosition) <= 88 * 88;

    /// <inheritdoc />
    public override void _Ready()
    {
        seeker = GetNode<Seeker>("../Seeker");
        searches = seeker.GetNode<FocusedSearchActivityController>("FocusedSearchActivityController");
        controls = GetNode<ControlSettingsController>("../ControlSettingsController");
        restore = GetNode<SaveSnapshotRestorationController>("../SaveSnapshotRestorationController");
        journal = GetNode<JournalController>("../JournalController");
        hint = GetNode<Label>("Hint");
        reader = GetNode<CanvasLayer>("Reader");
        var card = reader.GetNode<Control>("Shade/Card");
        card.GetNode<Label>("Request").Text = ValeRoadBook.Request;
        title = card.GetNode<Label>("Title");
        directions = card.GetNode<Label>("Directions");
        detail = card.GetNode<Label>("Detail");
        bridge = card.GetNode<Button>("Options/Bridge");
        wagon = card.GetNode<Button>("Options/Wagon");
        confirm = card.GetNode<Button>("Options/Confirm");
        back = card.GetNode<Button>("Options/Back");
        leave = card.GetNode<Button>("Options/Leave");
        bridge.Pressed += () => Preview(LetterStop.Bridge);
        wagon.Pressed += () => Preview(LetterStop.Wagon);
        confirm.Pressed += Confirm;
        back.Pressed += () => Preview(LetterStop.None);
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

    private void Hint() => hint.Text = $"ROAD BOOK  ·  {controls.ShortBinding(Search)}";

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (reader.Visible && (!Nearby || !ReferenceEquals(opened, journal.Journal) || SliceEndPanelController.IsOpenFor(this)))
        {
            Close();
        }
        hint.Visible = Nearby && !reader.Visible && ControlInputContext.WorldAllowed(this);
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (reader.Visible || !Nearby || !ControlInputMatcher.Pressed(@event, Search)
            || !ControlInputContext.WorldAllowed(this) || GetNode<CanvasLayer>("../DialogueOverlay").Visible
            || GetNode<CanvasLayer>("../SettingsOverlay").Visible) { return; }
        GetViewport().SetInputAsHandled();
        if (journal.Journal is null)
        {
            _ = GetNode<RepresentativeJournalCompositionCoordinator>("../RepresentativeJournalCompositionCoordinator")
                .TryComposeAndInitialize();
        }
        if (journal.Journal is not { } before) { return; }
        var after = ValeRoadBook.Read(before);
        if (!ReferenceEquals(before, after) && !journal.TryReplace(before, after)) { return; }
        seeker.SuspendForModal(this);
        reader.Show();
        Present(after, LetterStop.None);
    }

    private void Preview(LetterStop stop)
    {
        if (!reader.Visible || !Nearby || opened is null || !ReferenceEquals(opened, journal.Journal)) { return; }
        if (stop == LetterStop.None ? !back.Visible
            : draft != LetterStop.None || !ValeRoadBook.Inspect(opened, searches.Perception).Offers(stop)) { return; }
        Present(opened, stop);
    }

    private void Confirm()
    {
        if (!reader.Visible || !confirm.Visible || !Nearby || opened is null
            || !ReferenceEquals(opened, journal.Journal)) { return; }
        var after = ValeRoadBook.Write(opened, searches.Perception, draft);
        if (ReferenceEquals(opened, after) || !journal.TryReplace(opened, after)) { return; }
        Present(after, LetterStop.None);
    }

    private void Present(JournalSnapshot current, LetterStop stop)
    {
        opened = current;
        draft = stop;
        var book = ValeRoadBook.Inspect(current, searches.Perception);
        bool written = book.Written != LetterStop.None;
        bool preview = stop != LetterStop.None;
        bridge.Visible = !preview && book.Offers(LetterStop.Bridge);
        wagon.Visible = !preview && book.Offers(LetterStop.Wagon);
        confirm.Visible = back.Visible = preview;
        choices = new[] { bridge, wagon, confirm, back, leave }.Where(b => b.Visible).ToArray();
        title.Text = written ? "Your entry" : preview ? "Before you write" : "The two roads";
        if (written || preview)
        {
            directions.Text = ValeRoadBook.Instructions(written ? book.Written : stop);
            detail.Text = written ? "The ink has dried. You don’t know whether Vale has read it."
                : stop == LetterStop.Bridge ? "He comes for the basket after dark. Anyone who opens this book will know where."
                : "The wagon is easy to find. There’s no telling when he’ll go back for it.";
        }
        else
        {
            string northwest = book.BridgeKnown ? "You read the carter’s tag." : "Read the tag in the basket on the bridge.";
            string southeast = book.WagonKnown ? "You found the red stitches."
                : $"Search the strap with the lens ({controls.ShortBinding(Search)}, {controls.ShortBinding("focused_search_complete")}, {controls.ShortBinding("focused_search_resolve")}).";
            directions.Text = $"Northwest  /  Bridge by the old shrine\n{northwest}\n\nSoutheast  /  Abandoned wagon\n{southeast}";
            detail.Text = bridge.Visible || wagon.Visible ? "Preview a route or leave the line blank." : "Check either road before writing.";
        }
        leave.Text = written ? "Close book" : "Leave it blank";
        leave.GrabFocus();
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (!reader.Visible || @event is not (InputEventKey or InputEventAction or InputEventJoypadButton
            or InputEventJoypadMotion)) { return; }
        GetViewport().SetInputAsHandled();
        if (ControlInputMatcher.Pressed(@event, "ui_cancel")) { Close(); return; }
        int index = Array.FindIndex(choices, button => button.HasFocus());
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
        if (!reader.Visible) { return; }
        opened = null;
        draft = LetterStop.None;
        reader.Hide();
        seeker.ResumeAfterModal(this);
        ControlInputContext.Current?.Fence();
    }
}
