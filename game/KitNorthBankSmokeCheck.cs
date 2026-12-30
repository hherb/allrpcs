using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Journal;
using Godot;
using static Allrpcs.Game.MainFlowCheckSteps;

namespace Allrpcs.Game;

/// <summary>Drives the real Seeker controls between Kit and the wash tally in both visit orders.</summary>
public partial class KitNorthBankSmokeCheck : Node
{
    /// <inheritdoc />
    public override async void _Ready()
    {
        if (OS.GetEnvironment("ALLRPCS_KIT_NORTH_BANK_CHECK") != "1") { return; }
        try
        {
            await Frame();
            await Frame();
            await Check();
            GD.Print("PASS: Kit on the north bank: both orders, unread front, wages, testimony and restore");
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
        var kit = main.GetNode<KitNorthBank>("KitNorthBank");
        var panel = kit.GetNode<CanvasLayer>("Conversation");
        var card = panel.GetNode<Control>("Shade/Card");
        var words = card.GetNode<Label>("Words");
        var reader = main.GetNode<CanvasLayer>("LaundryTally/Reader");
        var journal = main.GetNode<JournalController>("JournalController");
        var snapshots = main.GetNode<SaveSnapshotJsonController>("SaveSnapshotJsonController");
        var time = main.GetNode<WorldEventController>("WorldEventController");
        var inventory = main.GetNode<InventoryController>("InventoryController");
        Button Topic(string name) => card.GetNode<Button>("Topics/" + name);
        int Replies() => journal.Journal!.Testimony!.Entries.Count(e => e.SpeakerCharacterId == KitConversation.Speaker);
        string Capture() => snapshots.CaptureSerialized() ?? throw new InvalidOperationException("No checkpoint");
        void KeyPress(Key key)
        {
            foreach (bool pressed in new[] { true, false })
            {
                GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = pressed }, true);
            }
        }
        async Task Visit(Vector2 position)
        {
            seeker.GlobalPosition = position;
            await Frame();
            await Frame();
            KeyPress(Key.F);
            await Frame();
        }
        async Task CheckFit()
        {
            await Frame();
            Require(words.GetRect().End.Y <= card.GetNode<Label>("Status").Position.Y
                && Topic("Leave").GetGlobalRect().End.X < card.GetNode<Control>("Portrait").GlobalPosition.X,
                "Dialogue text and buttons fit beside the portrait");
        }

        Vector2 bank = new(1790, 398);
        Vector2 laundry = new(1530, 235);
        await Visit(new(1840, 460));
        Require(!panel.Visible && journal.Journal is null, "Bridge is outside the conversation");
        Require(main.GetNode<RepresentativeJournalCompositionCoordinator>("RepresentativeJournalCompositionCoordinator")
            .TryComposeAndInitialize(), "Empty journal for the baseline checkpoint");
        string fresh = Capture();
        await Visit(bank);
        Require(panel.Visible && Topic("Shirt").HasFocus() && !Topic("Pay").Visible
            && !seeker.IsPhysicsProcessing() && Replies() == 0, "Two starting questions without the tally");
        Topic("Pay").EmitSignal(BaseButton.SignalName.Pressed);
        Require(Replies() == 0, "Hidden payment answer cannot be forced");
        KeyPress(Key.J);
        Require(!main.GetNode<JournalSectionPanel>("JournalSectionPanel").Visible, "Conversation owns input");
        KeyPress(Key.Enter);
        Require(words.Text == KitConversation.Shirt && Replies() == 1, "Shirt points to the basket");
        await CheckFit();
        KeyPress(Key.Right);
        KeyPress(Key.Enter);
        Require(words.Text == KitConversation.Bell && Replies() == 2, "Bell is a separate recollection");
        await CheckFit();
        KeyPress(Key.Right);
        Require(Topic("Leave").HasFocus(), "Skip unavailable question");
        KeyPress(Key.Enter);
        Require(!panel.Visible && seeker.IsPhysicsProcessing(), "Leave returns control");
        await Visit(laundry);
        Require(reader.Visible, "Tally accepts F independently");
        KeyPress(Key.Escape);
        await Visit(bank);
        Require(panel.Visible && !Topic("Pay").Visible && Replies() == 2, "Front alone is not enough");
        KeyPress(Key.Escape);

        foreach (bool kitFirst in new[] { true, false })
        {
            if (!kitFirst) { Require(snapshots.TryRestoreSerialized(fresh) && Replies() == 0, "Rewind to fresh"); }
            await Visit(laundry);
            KeyPress(Key.Enter);
            Require(reader.Visible && KitConversation.PaymentAnswer(journal.Journal!) is not null, "Reverse unlocks pay");
            KeyPress(Key.Escape);
            string unlocked = Capture();
            Require(snapshots.TryRestoreSerialized(unlocked), "Load before asking");
            await Visit(bank);
            Require(panel.Visible && Topic("Pay").HasFocus() && !reader.Visible, "New question survives load");
            string greeting = words.Text;
            var before = journal.Journal!;
            var items = inventory.Ownerships;
            var clock = time.WorldTime;
            KeyPress(Key.Enter);
            Topic("Pay").EmitSignal(BaseButton.SignalName.Pressed);
            await CheckFit();
            Require(words.Text == KitConversation.PaymentAnswer(before) && Replies() == (kitFirst ? 3 : 1)
                && ReferenceEquals(before.Observations, journal.Journal!.Observations)
                && ReferenceEquals(before.Hypotheses, journal.Journal.Hypotheses)
                && ReferenceEquals(items, inventory.Ownerships) && ReferenceEquals(clock, time.WorldTime),
                "Payment recorded once, no change to evidence, disease hypothesis, inventory or time");
            string answered = Capture();
            Require(snapshots.TryRestoreSerialized(answered) && !panel.Visible && seeker.IsPhysicsProcessing(),
                "Restore closes dialogue");
            await Visit(bank);
            Require(panel.Visible && words.Text != greeting && words.Text.Contains("window", StringComparison.Ordinal)
                && Replies() == (kitFirst ? 3 : 1), "Kit remembers after reload");
            Require(snapshots.TryRestoreSerialized(fresh), "Load before discovery");
            await Visit(bank);
            Require(panel.Visible && !Topic("Pay").Visible && Replies() == 0, "No future knowledge on rewind");
            KeyPress(Key.Escape);
        }
    }

    private async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
}
