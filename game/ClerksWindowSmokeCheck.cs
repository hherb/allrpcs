using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Journal;
using Godot;
using static Allrpcs.Game.MainFlowCheckSteps;
using Account = Allrpcs.Application.Dialogue.ClerksWindowAccount;

namespace Allrpcs.Game;

/// <summary>Walk to the window, fetch the evidence, then check both mutually exclusive claims.</summary>
public partial class ClerksWindowSmokeCheck : Node
{
    /// <inheritdoc />
    public override async void _Ready()
    {
        if (OS.GetEnvironment("ALLRPCS_CLERKS_WINDOW_CHECK") != "1") { return; }
        try
        {
            await Frames(6);
            await Check();
            GD.Print("PASS: Redwick wage window: walk, Kit prerequisite, admission, deferral, sealed and posted claims, rewind");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private async Task Check()
    {
        var main = GetParent<Main>();
        var seeker = main.GetNode<Seeker>("Seeker");
        main.GetNode<Healer>("Healer").CommandWait();
        var walk = main.GetNode<SeekerClickWalk>("SeekerClickWalk");
        var journal = main.GetNode<JournalController>("JournalController");
        var events = main.GetNode<DialogueEventController>("DialogueEventController");
        var saves = main.GetNode<SaveSnapshotJsonController>("SaveSnapshotJsonController");
        var state = main.GetNode<FirstPatientStateController>("FirstPatientStateController");
        var world = main.GetNode<WorldEventController>("WorldEventController");
        var inventory = main.GetNode<InventoryController>("InventoryController");
        var window = main.GetNode<ClerksWindow>("ClerksWindow");
        var notice = window.GetNode<Sprite2D>("Notice");
        var panel = window.GetNode<CanvasLayer>("Conversation");
        var card = panel.GetNode<Control>("Shade/Card");
        var words = card.GetNode<Label>("Words");
        var hint = card.GetNode<Label>("Hint");
        var paper = card.GetNode<Label>("Paper/Text");
        Button Option(string name) => card.GetNode<Button>("Options/" + name);
        Account Progress() => Account.Read(journal.Journal!);
        int Copies() => journal.Journal!.Observations.Entries.Count(e => e.Description == Account.Claim);
        int Statements() => journal.Journal!.Testimony!.Entries.Count(e => e.SpeakerCharacterId == Account.Clerk);
        string Capture() => saves.CaptureSerialized() ?? throw new InvalidOperationException("No checkpoint");
        async Task Restore(string checkpoint)
        {
            Require(saves.TryRestoreSerialized(checkpoint), "Restore wage window checkpoint");
            await Frames(5);
            Require(!panel.Visible && seeker.IsPhysicsProcessing() && !main.ReadingPause.Active, "Restored world");
        }
        async Task Walk(Vector2 point)
        {
            var screen = seeker.GetCanvasTransform() * point;
            Require(GetViewport().GetVisibleRect().HasPoint(screen), $"Offscreen click at {point}");
            Click(screen);
            Require(walk.Active, $"Click to {point} not routed from {seeker.GlobalPosition}");
            for (int i = 0; i < 220 && walk.Active; i++) { await Frames(1); }
            await Frames();
            Require(!walk.Active && !walk.Rejected && seeker.GlobalPosition.DistanceTo(point) <= 1,
                $"Walk to {point} stopped at {seeker.GlobalPosition}");
        }
        async Task Fit()
        {
            await Frames();
            Require(words.GetRect().End.Y <= hint.Position.Y && hint.GetRect().End.Y < card.GetNode<Control>("Options").Position.Y
                && paper.GetRect().End.Y <= card.GetNode<Control>("Paper").Size.Y
                && Option("Leave").GetGlobalRect().End.X < card.GetGlobalRect().End.X, "Window layout");
        }

        Require(main.GetNode<RepresentativeJournalCompositionCoordinator>("RepresentativeJournalCompositionCoordinator")
            .TryComposeAndInitialize(), "Fresh journal");
        MainFlowCheckSteps.Press(main, "ClerksWindow", "focused_search_start");
        Require(!panel.Visible && !notice.Visible && Statements() == 0, "No remote dialogue");
        await Walk(new(2430, 900));
        Vector2 sill = new(2660, 900);
        await Walk(sill);
        Require(window.GetNode<Label>("Prompt").Visible && Statements() == 0, "Arrival is not testimony");
        PressKey(Key.F);
        await Fit();
        Require(panel.Visible && Option("Leave").HasFocus() && !Option("Challenge").Visible
            && !main.GetNode<CanvasLayer>("SeraEncounter/Encounter").Visible, "Separate from Sera");
        Option("Challenge").EmitSignal(BaseButton.SignalName.Pressed);
        Option("Post").EmitSignal(BaseButton.SignalName.Pressed);
        Option("Confirm").EmitSignal(BaseButton.SignalName.Pressed);
        Require(Statements() == 0 && Copies() == 0 && !notice.Visible, "Hidden actions are inert");
        PressKey(Key.Right);
        PressKey(Key.Enter);
        await Fit();
        Require(Progress().Asked && words.Text == Account.Charge && !Progress().CanChallenge, "Bram gives the lead");
        PressKey(Key.Escape);
        await Frames();
        Vector2[] lane = [new(2464, 900), new(2440, 724), new(2456, 540), new(2544, 456), new(2672, 352)];
        Vector2[] bank = [new(2552, 336), new(2400, 218), new(2232, 190), new(2048, 236), new(1856, 392), new(1792, 398)];
        foreach (var point in lane) { await Walk(point); }
        foreach (var point in new[] { new Vector2(2790, 344), new Vector2(2556, 344) })
        {
            await Walk(point);
            PressKey(Key.F);
            Require(main.GetNode<CanvasLayer>("BleachGreen/Reader").Visible, "Inspect each station");
            PressKey(Key.Escape);
            await Frames();
        }
        Require(Progress().BothPieces && !Progress().CanChallenge, "Both observations still need Kit");
        foreach (var point in bank) { await Walk(point); }
        PressKey(Key.F);
        PressKey(Key.Up);
        PressKey(Key.Enter);
        Require(Progress().CanChallenge && !Progress().Offered, "Kit unlocks the question, not the signature");
        PressKey(Key.Escape);
        await Frames();
        foreach (var point in bank.Reverse().Skip(1)) { await Walk(point); }
        foreach (var point in lane.Reverse()) { await Walk(point); }
        await Walk(sill);
        string before = Capture();
        PressKey(Key.F);
        Require(Option("Challenge").Visible && !Option("Seal").Visible && Statements() == 1, "Ask explicitly");
        var clock = world.WorldTime;
        var truth = state.DiseaseTruth;
        var ownership = inventory.Ownerships;
        Click(Option("Challenge").GetGlobalRect().GetCenter());
        await Fit();
        Require(Progress().Offered && events.LastOccurredEvent?.Utterance.SpeakerCharacterId == Account.Clerk
            && words.Text == Account.Admission && paper.Text == Account.Claim && Copies() == 0
            && Statements() == 2 && Option("Leave").HasFocus() && main.ReadingPause.Active
            && !seeker.IsPhysicsProcessing() && ReferenceEquals(clock, world.WorldTime)
            && ReferenceEquals(truth, state.DiseaseTruth) && ReferenceEquals(ownership, inventory.Ownerships),
            "Admission heard without filing, illness, time or inventory change");
        PressKey(Key.Left);
        PressKey(Key.Enter);
        await Fit();
        Require(Option("Confirm").Visible && Option("Leave").HasFocus() && !notice.Visible, "No automatic posting");
        string preview = Capture();
        PressKey(Key.Right);
        PressKey(Key.Enter);
        Require(Option("Post").Visible && !Option("Confirm").Visible, "Go back");
        PressKey(Key.Right);
        PressKey(Key.Enter);
        PressKey(Key.Enter);
        Require(!panel.Visible && Copies() == 0, "Repeated Enter defers");
        foreach (var place in new[] { ClaimPlace.Posted, ClaimPlace.Sealed })
        {
            bool post = place == ClaimPlace.Posted;
            await Restore(preview);
            PressKey(Key.F);
            await Frames();
            Require(Option("Post").Visible && Option("Seal").Visible && !Option("Confirm").Visible
                && !notice.Visible && Copies() == 0, "No draft or future notice after rewind");
            PressKey(post ? Key.Left : Key.Right);
            PressKey(Key.Enter);
            await Fit();
            Require(Option("Leave").HasFocus() && words.Text.Contains(post ? "workers" : "wakes", StringComparison.Ordinal),
                "Disclosure tradeoff before confirmation");
            if (post) { Click(Option("Confirm").GetGlobalRect().GetCenter()); }
            else { PressKey(Key.Left); PressKey(Key.Enter); }
            await Fit();
            Option("Confirm").EmitSignal(BaseButton.SignalName.Pressed);
            Require(Progress().Filed == place && notice.Visible == post && Copies() == 1
                && !Option("Post").Visible && !Option("Seal").Visible && Statements() == 2, "One final choice");
            await Restore(Capture());
            Require(notice.Visible == post, "Public notice is restored before reopening");
            PressKey(Key.F);
            Require(Progress().Filed == place && Copies() == 1 && Statements() == 2
                && paper.Text == Account.Claim && !Option("Confirm").Visible, "One copy on return");
            PressKey(Key.Escape);
            await Frames();
        }
        await Restore(before);
        Require(!notice.Visible && Progress().CanChallenge && !Progress().Offered && Copies() == 0 && Statements() == 1,
            "Rewind to just before asking about the drawer");
    }

    private void Click(Vector2 point)
    {
        GetViewport().PushInput(new InputEventMouseMotion { Position = point, GlobalPosition = point }, true);
        foreach (bool down in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventMouseButton
            { Position = point, GlobalPosition = point, ButtonIndex = MouseButton.Left, Pressed = down }, true);
        }
    }

    private void PressKey(Key key)
    {
        foreach (bool down in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down }, true);
        }
    }

    private async Task Frames(int count = 3)
    {
        for (int i = 0; i < count; i++) { await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
    }
}
