using Allrpcs.Application.Inventory;
using Allrpcs.Application.Journal;
using Godot;
using static Allrpcs.Game.MainFlowCheckSteps;

namespace Allrpcs.Game;

/// <summary>Exercises discovery, both visit orders, journal presentation and restoration in Main.</summary>
public partial class LaundryAccountSmokeCheck : Node
{
    /// <inheritdoc />
    public override async void _Ready()
    {
        if (OS.GetEnvironment("ALLRPCS_LAUNDRY_ACCOUNT_CHECK") != "1") { return; }
        try
        {
            await Frame();
            await Frame();
            await Check();
            GD.Print("PASS: Laundry tally: walls, both visit orders, return and keep, journal and reload");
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
        var tally = main.GetNode<LaundryTally>("LaundryTally");
        var reader = tally.GetNode<CanvasLayer>("Reader");
        var card = reader.GetNode<Control>("Shade/Card");
        var words = card.GetNode<Label>("Words");
        var detail = card.GetNode<Label>("Detail");
        var seeker = main.GetNode<Seeker>("Seeker");
        var journal = main.GetNode<JournalController>("JournalController");
        var panel = main.GetNode<JournalSectionPanel>("JournalSectionPanel");
        var snapshots = main.GetNode<SaveSnapshotJsonController>("SaveSnapshotJsonController");
        var inventory = main.GetNode<InventoryController>("InventoryController");
        var world = main.GetNode<WorldEventController>("WorldEventController");
        var sera = main.GetNode<CanvasLayer>("SeraEncounter/Encounter");
        int Copies() => journal.Journal?.Observations.Entries.Count(e => e.ObjectId == LaundryAccount.Slip) ?? 0;
        string Capture() => snapshots.CaptureSerialized() ?? throw new InvalidOperationException("No checkpoint");
        void Action(string action) => GetViewport().PushInput(new InputEventAction { Action = action, Pressed = true }, true);
        void KeyPress(Key key)
        {
            foreach (bool pressed in new[] { true, false })
            {
                GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed }, true);
            }
        }
        async Task Move(Vector2 position)
        {
            seeker.GlobalPosition = position;
            await Frame();
            await Frame();
        }
        async Task VisitSera(string choice)
        {
            await Move(new(2904, 904));
            Action("focused_search_start");
            Require(sera.Visible && !reader.Visible, "Sera owns the market action");
            foreach (string option in new[] { "Examine", choice, "Close" })
            {
                sera.GetNode<Button>("Shade/Card/Options/" + option).EmitSignal(BaseButton.SignalName.Pressed);
            }
            Require(!sera.Visible && inventory.Carries(choice == "Return" ? RiversideNotebook.Washer
                : journal.Journal!.SeekerId, RiversideNotebook.Book), "Sera's decision still works");
        }

        foreach (var outside in new Vector2[] { new(1390, 305), new(1460, 381) })
        {
            await Move(outside);
            Press(main, "LaundryTally", "focused_search_start");
            Require(!reader.Visible && Copies() == 0, "Cannot read through a wall");
        }
        await Move(new(1550, 222));
        Action("focused_search_start");
        Require(reader.Visible && tally.Visible && card.GetNode<Button>("Turn").HasFocus()
            && !seeker.IsPhysicsProcessing() && !words.Text.Contains("first bell", StringComparison.Ordinal), "Front only");
        Action("journal_toggle");
        Require(!panel.Visible, "Tally owns modal input");
        KeyPress(Key.Escape);
        await Frame();
        Require(!reader.Visible && seeker.IsPhysicsProcessing() && Copies() == 0, "Leave before turning over");
        // A raw in-memory checkpoint requires an initialized journal, even when empty.
        Require(main.GetNode<RepresentativeJournalCompositionCoordinator>("RepresentativeJournalCompositionCoordinator")
            .TryComposeAndInitialize() && Copies() == 0, "Fresh journal knows nothing of the reverse");
        string unread = Capture();
        foreach (bool laundryFirst in new[] { true, false })
        {
            if (!laundryFirst)
            {
                Require(snapshots.TryRestoreSerialized(unread) && Copies() == 0, "No leaked discovery");
                await VisitSera("Keep");
            }
            await Move(new(1455, 225));
            var time = world.WorldTime;
            var items = inventory.Ownerships;
            Action("focused_search_start");
            KeyPress(Key.Enter);
            await Frame();
            Require(reader.Visible && words.Text == LaundryAccount.Note && Copies() == 1
                && detail.Text.Contains(laundryFirst ? "Redwick" : "noon", StringComparison.Ordinal)
                && words.GetRect().End.Y <= detail.Position.Y && detail.GetRect().End.Y <= card.GetNode<Button>("Turn").Position.Y,
                "Reverse fits and refers only to known history");
            KeyPress(Key.Right);
            KeyPress(Key.Enter);
            await Frame();
            Require(!reader.Visible && ReferenceEquals(time, world.WorldTime)
                && ReferenceEquals(items, inventory.Ownerships), "No time or inventory cost");
            if (laundryFirst) { await VisitSera("Return"); }
            await Move(new(1530, 235));
            string read = Capture();
            Action("focused_search_start");
            Require(reader.Visible && snapshots.TryRestoreSerialized(read) && !reader.Visible
                && seeker.IsPhysicsProcessing() && Copies() == 1, "Reload dismisses the tally and retains the entry");
            await Frame();
            Action("journal_toggle");
            Require(panel.Visible && panel.GetNode<Label>("Panel/Scroll/Content").Text.Contains(LaundryAccount.Note,
                StringComparison.Ordinal), "Kit's words in the visible journal");
            Action("journal_toggle");
            await Frame();
            Action("focused_search_start");
            card.GetNode<Button>("Turn").EmitSignal(BaseButton.SignalName.Pressed);
            Require(reader.Visible && Copies() == 1 && detail.Text.StartsWith("In Observations", StringComparison.Ordinal)
                && detail.Text.Contains("noon", StringComparison.Ordinal), "Reread after either notebook decision");
            KeyPress(Key.Escape);
            await Frame();
        }
    }

    private async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
}
