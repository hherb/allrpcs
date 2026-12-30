using Allrpcs.Application.Inventory;
using Godot;
using static Allrpcs.Game.MainFlowCheckSteps;

namespace Allrpcs.Game;

/// <summary>Exercises the real market encounter, its modal controls and both saved outcomes.</summary>
public partial class SeraNotebookSmokeCheck : Node
{
    /// <inheritdoc />
    public override async void _Ready()
    {
        if (OS.GetEnvironment("ALLRPCS_SERA_NOTEBOOK_CHECK") != "1") { return; }
        try
        {
            await Frame();
            await Frame();
            await Check();
            GD.Print("PASS: Sera's notebook: range, examination, defer, return, keep and restored conversations");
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
        var encounter = main.GetNode<SeraEncounter>("SeraEncounter");
        var overlay = encounter.GetNode<CanvasLayer>("Encounter");
        var card = overlay.GetNode<Control>("Shade/Card");
        var words = card.GetNode<Label>("Text");
        var seeker = main.GetNode<Seeker>("Seeker");
        var player = main.GetNode<TemporarySeekerCharacterSource>("TemporarySeekerCharacterSource").Character.Identity.Id;
        var inventory = main.GetNode<InventoryController>("InventoryController");
        var snapshots = main.GetNode<SaveSnapshotJsonController>("SaveSnapshotJsonController");
        var journal = main.GetNode<JournalController>("JournalController");
        var book = RiversideNotebook.Book;
        var originalTime = main.GetNode<WorldEventController>("WorldEventController").WorldTime;
        var before = inventory.Ownerships;
        void Open() => GetViewport().PushInput(new InputEventAction { Action = "focused_search_start", Pressed = true }, true);
        Button Option(string name) => card.GetNode<Button>("Options/" + name);
        void PressButton(string name) => Option(name).EmitSignal(BaseButton.SignalName.Pressed);
        void KeyPress(Key key)
        {
            foreach (bool pressed in new[] { true, false })
            {
                GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed }, true);
            }
        }

        Require(seeker.GlobalPosition.DistanceTo(encounter.GlobalPosition) > 120, "Distant start");
        encounter._UnhandledInput(new InputEventAction { Action = "focused_search_start", Pressed = true });
        Require(!overlay.Visible && journal.Journal is null, "No distant interaction");
        seeker.GlobalPosition = new(2904, 904);
        await Frame();
        Open();
        Require(overlay.Visible && Option("Examine").HasFocus() && !seeker.IsPhysicsProcessing(), "Offer owns focus");
        PressButton("Keep");
        Require(ReferenceEquals(before, inventory.Ownerships), "No choice before reading");
        KeyPress(Key.Enter);
        await Frame();
        Require(words.Text.Contains("first light", StringComparison.Ordinal) && Option("Keep").Visible
            && words.GetRect().End.Y <= card.GetNode<Control>("Options").Position.Y
            && ReferenceEquals(before, inventory.Ownerships), "Read page without taking it");
        Require(Option("Close").HasFocus(), "Reading defaults to deciding later");
        KeyPress(Key.Enter);
        await Frame();
        Require(!overlay.Visible && seeker.IsPhysicsProcessing() && ReferenceEquals(before, inventory.Ownerships)
            && ReferenceEquals(originalTime, main.GetNode<WorldEventController>("WorldEventController").WorldTime),
            "Cancel returns to play without spending time");
        Open();
        KeyPress(Key.Escape);
        await Frame();
        Require(!overlay.Visible && seeker.IsPhysicsProcessing(), "Escape dismissed the offer");
        string pending = snapshots.CaptureSerialized() ?? throw new InvalidOperationException("No pending checkpoint");
        foreach (bool keep in new[] { false, true })
        {
            Require(snapshots.TryRestoreSerialized(pending), "Restore undecided");
            await Frame();
            Open();
            PressButton("Examine");
            KeyPress(keep ? Key.Left : Key.Right);
            Require(Option(keep ? "Keep" : "Return").HasFocus(), "Keyboard reaches both choices");
            KeyPress(Key.Enter);
            PressButton(keep ? "Return" : "Keep");
            PressButton("Close");
            await Frame();
            var recipient = keep ? player : RiversideNotebook.Washer;
            Require(inventory.Carries(recipient, book) && inventory.Ownerships!.Entries.Count(entry => entry.ObjectId == book) == 1
                && !encounter.GetNode<Sprite2D>("Notebook").Visible, "Exactly one owner");
            string decided = snapshots.CaptureSerialized() ?? throw new InvalidOperationException("No decided checkpoint");
            Require(snapshots.TryRestoreSerialized(pending) && !inventory.Carries(recipient, book)
                && snapshots.TryRestoreSerialized(decided) && inventory.Carries(recipient, book), "Restored ownership");
            await Frame();
            Open();
            Require(overlay.Visible && words.Text.Contains(keep ? "both entries" : "little bird", StringComparison.Ordinal)
                && !Option("Return").Visible && !Option("Keep").Visible
                && journal.Journal!.Testimony!.Entries.Count(entry => entry.SpeakerCharacterId == RiversideNotebook.Washer) == 3,
                "Distinct later testimony, no duplicated offer");
            if (keep)
            {
                PressButton("Examine");
                Require(!Option("Return").Visible && !Option("Keep").Visible, "Rereading does not duplicate the item");
            }
            Require(snapshots.TryRestoreSerialized(decided) && !overlay.Visible && seeker.IsPhysicsProcessing(),
                "Restoring exits the encounter");
            await Frame();
        }
    }

    private async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
}
