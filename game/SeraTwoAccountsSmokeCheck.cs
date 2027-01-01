using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Inventory;
using Allrpcs.Application.Journal;
using Godot;
using static Allrpcs.Game.MainFlowCheckSteps;

namespace Allrpcs.Game;

/// <summary>Compare the two written accounts in Main, without forcing a notebook decision.</summary>
public partial class SeraTwoAccountsSmokeCheck : Node
{
    /// <inheritdoc />
    public override async void _Ready()
    {
        if (OS.GetEnvironment("ALLRPCS_SERA_TWO_ACCOUNTS_CHECK") != "1") { return; }
        try
        {
            await Frames();
            await Check();
            GD.Print("PASS: Sera at Redwick: both leads and orders, both owners, deferral, testimony and rewind");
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
        var journal = main.GetNode<JournalController>("JournalController");
        var inventory = main.GetNode<InventoryController>("InventoryController");
        var saves = main.GetNode<SaveSnapshotJsonController>("SaveSnapshotJsonController");
        var dialogue = main.GetNode<DialogueEventController>("DialogueEventController");
        var world = main.GetNode<WorldEventController>("WorldEventController");
        var patient = main.GetNode<FirstPatientStateController>("FirstPatientStateController");
        var panel = main.GetNode<CanvasLayer>("SeraEncounter/Encounter");
        var card = panel.GetNode<Control>("Shade/Card");
        var words = card.GetNode<Label>("Text");
        var accounts = card.GetNode<Control>("Accounts");
        var bell = accounts.GetNode<Button>("Bell");
        var ford = accounts.GetNode<Button>("Ford");
        var square = accounts.GetNode<Button>("Square");
        var market = new Vector2(2904, 904);
        var laundry = new Vector2(1550, 222);
        main.GetNode<FirstPatientStakesController>("FirstPatientStakesController").Active = true;
        Button Option(string name) => card.GetNode<Button>("Options/" + name);
        string Capture() => saves.CaptureSerialized() ?? throw new InvalidOperationException("No checkpoint");
        int Answers() => journal.Journal!.Testimony!.Entries.Count(e => e.SpeakerCharacterId == RiversideNotebook.Washer
            && e.Text is SeraTwoAccounts.Bell or SeraTwoAccounts.Ford or SeraTwoAccounts.Square);
        async Task Open(Vector2 point)
        {
            seeker.GlobalPosition = point;
            await Frames();
            Press(Key.F);
            await Frames();
        }
        async Task ReadTally()
        {
            await Open(laundry);
            Press(Key.Enter);
            Press(Key.Escape);
            Require(journal.Journal!.Observations.Entries.Any(e => e.ObjectId == LaundryAccount.Slip), "Copied tally");
        }
        async Task Ask(Button question, string expected, int count)
        {
            if (question == ford)
            {
                var point = question.GetGlobalRect().GetCenter();
                GetViewport().PushInput(new InputEventMouseMotion { Position = point, GlobalPosition = point }, true);
                foreach (bool down in new[] { true, false })
                {
                    GetViewport().PushInput(new InputEventMouseButton
                    {
                        ButtonIndex = MouseButton.Left,
                        Pressed = down,
                        Position = point,
                        GlobalPosition = point
                    }, true);
                }
            }
            else
            {
                Press(Key.Up);
                if (question == square) { Press(Key.Left); }
                Require(question.HasFocus(), "Keyboard reaches question");
                Press(Key.Enter);
            }
            await Frames();
            Require(Answers() == count && words.Text == expected && dialogue.LastOccurredEvent is { } speech
                && speech.Utterance.SpeakerCharacterId == RiversideNotebook.Washer
                && speech.Utterance.Text == expected && speech.Audience.ListenerCharacterIds.Contains(journal.Journal!.SeekerId)
                && question.Text.Contains("recorded", StringComparison.Ordinal), "Heard and marked: " + question.Name);
            Require(words.GetRect().End.Y <= card.GetNode<Control>("Options").Position.Y
                && accounts.GetGlobalRect().Position.Y >= 0 && accounts.GetRect().End.Y <= 0
                && question.GetRect().End.X <= accounts.Size.X, "Answer fits beside portrait");
        }

        Require(main.GetNode<RepresentativeJournalCompositionCoordinator>("RepresentativeJournalCompositionCoordinator")
            .TryComposeAndInitialize(), "Initial journal");
        string fresh = Capture();
        await Open(laundry);
        Press(Key.Escape);
        await Open(market);
        Press(Key.Enter);
        bell.EmitSignal(BaseButton.SignalName.Pressed);
        Require(!accounts.Visible && Answers() == 0, "Front of tally alone does not identify Kit’s note");
        Press(Key.Escape);

        foreach (string owner in new[] { "counter", "Sera", "Seeker" })
        {
            Require(saves.TryRestoreSerialized(fresh), "Rewind to fresh");
            bool pending = owner == "counter";
            if (!pending)
            {
                await Open(market);
                Press(Key.Enter);
                Require(!accounts.Visible && Option("Close").HasFocus(), "No tally yet");
                Press(owner == "Sera" ? Key.Right : Key.Left);
                Press(Key.Enter);
                Press(Key.Escape);
            }
            await ReadTally();
            await Open(market);
            if (pending)
            {
                ford.EmitSignal(BaseButton.SignalName.Pressed);
                Require(!accounts.Visible && Answers() == 0, "The unopened notebook is not evidence");
                Press(Key.Enter);
                Press(Key.Right);
                Require(Option("Return").HasFocus(), "Original notebook row is independent");
                Press(Key.Left);
                Press(Key.Enter);
                Require(!panel.Visible && Answers() == 0, "Defer without speaking");
                await Open(market);
                Press(Key.Enter);
            }
            Require(accounts.IsVisibleInTree() && !square.Visible && Answers() == 0, "Both sources, no automatic reply");
            square.EmitSignal(BaseButton.SignalName.Pressed);
            Require(Answers() == 0, "Cannot force the hidden question");
            var time = world.WorldTime;
            var truth = patient.DiseaseTruth;
            var items = inventory.Ownerships;
            var start = journal.Journal!;
            bool bellFirst = owner != "Sera";
            await Ask(bellFirst ? bell : ford, bellFirst ? SeraTwoAccounts.Bell : SeraTwoAccounts.Ford, 1);
            Require(!square.Visible && Option("Back").HasFocus(), "One account is not enough");
            string halfway = Capture();
            await Ask(bellFirst ? ford : bell, bellFirst ? SeraTwoAccounts.Ford : SeraTwoAccounts.Bell, 2);
            Require(square.Visible && Answers() == 2, "Public question offered, not answered automatically");
            await Ask(square, SeraTwoAccounts.Square, 3);
            var finished = journal.Journal!;
            await Ask(square, SeraTwoAccounts.Square, 3);
            Require(ReferenceEquals(finished, journal.Journal) && ReferenceEquals(start.Observations, finished.Observations)
                && ReferenceEquals(start.Hypotheses, finished.Hypotheses) && ReferenceEquals(items, inventory.Ownerships)
                && ReferenceEquals(time, world.WorldTime) && ReferenceEquals(truth, patient.DiseaseTruth)
                && main.ReadingPause.Active && !seeker.IsPhysicsProcessing(), "Only testimony changes");
            Press(Key.Enter);
            Require(Option("Return").Visible == pending && Option("Keep").Visible == pending, "Back restores prior choice");
            string done = Capture();
            foreach (bool rewind in new[] { true, false })
            {
                Require(saves.TryRestoreSerialized(rewind ? halfway : done) && !panel.Visible
                    && !main.ReadingPause.Active && seeker.IsPhysicsProcessing(), "Restore dismisses modal");
                await Open(market);
                if (pending) { Press(Key.Enter); }
                Require(square.IsVisibleInTree() == !rewind && Answers() == (rewind ? 1 : 3)
                    && bell.Text.Contains("recorded", StringComparison.Ordinal) == (!rewind || bellFirst)
                    && ford.Text.Contains("recorded", StringComparison.Ordinal) == (!rewind || !bellFirst)
                    && inventory.Carries(RiversideNotebook.Washer, RiversideNotebook.Book) == (owner == "Sera")
                    && inventory.Carries(journal.Journal!.SeekerId, RiversideNotebook.Book) == (owner == "Seeker"),
                    "Progress and book owner match the save");
            }
            Press(Key.Escape);
        }
    }

    private void Press(Key key)
    {
        foreach (bool down in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down }, true);
        }
    }

    private async Task Frames()
    {
        for (int i = 0; i < 3; i++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    }
}
