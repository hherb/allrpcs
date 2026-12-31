using Allrpcs.Application.Inventory;
using Allrpcs.Domain.Diseases;
using Allrpcs.Domain.Identifiers;
using Godot;
using static Allrpcs.Game.MainFlowCheckSteps;

namespace Allrpcs.Game;

/// <summary>Checks Main's actual reading surfaces against its event and errand owners.</summary>
public partial class ExplorationReadingPauseSmokeCheck : Node
{
    private Main main = null!;
    private CharacterIndependentTaskStepClockController clock = null!;
    private CharacterSabotageTurnOpportunitySchedulingCoordinator scheduler = null!;
    private FirstPatientStateController patient = null!;
    private WorldEventController world = null!;

    /// <inheritdoc />
    public override async void _Ready()
    {
        if (OS.GetEnvironment("ALLRPCS_EXPLORATION_READING_PAUSE_CHECK") != "1") { return; }
        try
        {
            await Frames(6);
            main = GetParent<Main>();
            clock = main.GetNode<CharacterIndependentTaskStepClockController>("CharacterIndependentTaskStepClockController");
            scheduler = main.GetNode<CharacterSabotageTurnOpportunitySchedulingCoordinator>(
                "CharacterSabotageTurnOpportunitySchedulingCoordinator");
            patient = main.GetNode<FirstPatientStateController>("FirstPatientStateController");
            world = main.GetNode<WorldEventController>("WorldEventController");
            main.GetNode<FirstPatientStakesController>("FirstPatientStakesController").Active = true;
            Require(!main.ReadingPause.Active && clock.Clock!.ElapsedTowardNextStep > TimeSpan.Zero
                && scheduler.IsProcessing(), "Ordinary play starts unheld");
            await CheckEncounters();
            await CheckDecisions();
            GD.Print("PASS: reading and dialogue hold: encounters, inventory, restore, nested readers, disease and decisions");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private async Task CheckEncounters()
    {
        var seeker = main.GetNode<Seeker>("Seeker");
        var snapshots = main.GetNode<SaveSnapshotJsonController>("SaveSnapshotJsonController");
        var inventory = main.GetNode<InventoryController>("InventoryController");
        var player = main.GetNode<TemporarySeekerCharacterSource>("TemporarySeekerCharacterSource").Character.Identity.Id;
        async Task Visit(Vector2 position)
        {
            seeker.GlobalPosition = position;
            await Frames(3);
            Toggle("focused_search_start");
        }

        await Visit(new(2904, 904));
        const string options = "SeraEncounter/Encounter/Shade/Card/Options/";
        Click(options + "Examine");
        Require(main.GetNode<Button>(options + "Keep").IsVisibleInTree(), "Notebook inventory decision");
        await Held("notebook");
        Click(options + "Keep");
        Require(inventory.Carries(player, RiversideNotebook.Book), "An explicit choice still takes the book");
        Click(options + "Close");
        Require(!main.ReadingPause.Active, "Leaving Sera resumes play");
        await Visit(new(1550, 222));
        await Held("laundry tally");
        Click("LaundryTally/Reader/Shade/Card/Leave");
        Require(!main.ReadingPause.Active, "Leaving the tally resumes play");
        var saved = snapshots.CaptureSerialized() ?? throw new InvalidOperationException("No in-memory checkpoint");
        await Visit(new(1790, 398));
        Click("KitNorthBank/Conversation/Shade/Card/Topics/Shirt");
        await Held("Kit");
        Require(snapshots.TryRestoreSerialized(saved) && !main.ReadingPause.Active && scheduler.IsProcessing(),
            "Restoring out of Kit's conversation releases the last view");
        await Frames(2);
    }

    private async Task CheckDecisions()
    {
        var decisions = main.GetNode<CharacterSabotageTurnOpportunityController>("CharacterSabotageTurnOpportunityController");
        var notice = main.GetNode<Label>("CommandOverlay/Panel/ReadingHold");
        Toggle("dialogue_open");
        Require(main.GetNode<LineEdit>("DialogueOverlay/Panel/Input").HasFocus(), "Dialogue owns typing");
        Require(world.TryOccur(new WorldEventId("herb-patch-identified"))
            && world.TryOccur(new WorldEventId("healer-examined-herb-patch")), "Two explicit events");
        var before = clock.Clock!.ElapsedTowardNextStep;
        await Held("dialogue", 420);
        Require(notice.Visible && decisions.Opportunity is null && !ReferenceEquals(scheduler.ObservedWorldTime, world.WorldTime),
            "No opportunity scheduled over more than two travel intervals");
        Click("DialogueOverlay/Panel/Close");
        await Frames(3);
        var elapsed = clock.Clock!.ElapsedTowardNextStep - before;
        var opportunity = decisions.Opportunity;
        Require(!main.ReadingPause.Active && !notice.Visible && elapsed > TimeSpan.Zero
            && elapsed < TimeSpan.FromSeconds(0.1) && opportunity is not null
            && ReferenceEquals(scheduler.ObservedWorldTime, world.WorldTime), "One decision, only fresh frame time");

        Toggle("map_toggle");
        await Held("map");
        Click("SeekerMapPanel/Panel/Close");
        Require(!main.ReadingPause.Active, "Map released");
        Toggle("journal_toggle");
        Require(world.TryOccur(new WorldEventId("healer-collected-herb-patch")), "Third event reaches illness threshold");
        await Held("journal");
        var review = main.GetNode<ItemList>("TemporaryCharacterDialogueMisquotationEvidenceReviewPanel/Statements");
        var evidence = main.GetNode<CanvasLayer>("TemporaryCharacterDialogueMisquotationEvidencePresentationPanel");
        var route = main.GetNode<CanvasLayer>("OpeningRegionInvestigationRouteCompletionPanel");
        // Exercise view hand-offs without manufacturing witness evidence or completing the route.
        review.Show();
        Click("JournalSectionPanel/Panel/Close");
        await Held("remaining witness list");
        evidence.Show();
        review.Hide();
        await Held("witness comparison");
        route.Show();
        evidence.Hide();
        await Held("route summary");
        Require(patient.DiseaseTruth!.Infections.Single().Stage == DiseaseStage.DeepSleep, "Still asleep");
        route.Hide();
        await Frames(3);
        var truth = patient.DiseaseTruth;
        Require(!main.ReadingPause.Active && truth.Infections.Single().Stage == DiseaseStage.Wasting
            && ReferenceEquals(scheduler.ObservedWorldTime, world.WorldTime), "Last close applies the due stage");
        main.GetNode<CanvasLayer>("SettingsOverlay").Show();
        var prior = clock.Clock;
        await Frames(8);
        Require(!main.ReadingPause.Active && !ReferenceEquals(prior, clock.Clock)
            && ReferenceEquals(truth, patient.DiseaseTruth) && ReferenceEquals(opportunity, decisions.Opportunity),
            "Settings do not hold play; no duplicate decision or extra stage");
    }

    private async Task Held(string view, int frames = 6)
    {
        var prior = clock.Clock;
        var truth = patient.DiseaseTruth;
        var time = world.WorldTime;
        Require(main.ReadingPause.Active && !GetTree().Paused && main.CanProcess(), view + " holds without tree pause");
        await Frames(frames);
        Require(main.ReadingPause.Active && !scheduler.IsProcessing() && ReferenceEquals(prior, clock.Clock)
            && ReferenceEquals(truth, patient.DiseaseTruth) && ReferenceEquals(time, world.WorldTime),
            view + " keeps the errand clock, disease and event time unchanged");
    }

    private void Click(string path) => main.GetNode<Button>(path).EmitSignal(BaseButton.SignalName.Pressed);

    private void Toggle(string action)
    {
        foreach (bool pressed in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventAction { Action = action, Pressed = pressed }, true);
        }
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    }
}
