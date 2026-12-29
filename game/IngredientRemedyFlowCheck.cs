using System.Runtime.CompilerServices;
using System.Text.Json;
using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Navigation;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Diseases;
using Allrpcs.Domain.Identifiers;
using Godot;
using static Allrpcs.Game.MainFlowCheckSteps;

namespace Allrpcs.Game;

/// <summary>
/// Proves slice steps 5 and 7 in Main: the station's unidentified leaves make a wrong remedy that
/// changes nothing; a conditional request makes the Healer examine the herb patch, which
/// identifies moonwort, and gather it on the normal path; a distant Healer's herb never turns a
/// press into the look-alike; the nearby Healer gives it to the Seeker; the inventory survives
/// save and Continue; the Seeker uses it in the remedy that stabilizes; and the cure survives a
/// second save and Continue with the station closed.
/// </summary>
public partial class IngredientRemedyFlowCheck : Node
{
    private const string EnvironmentVariable = "ALLRPCS_INGREDIENT_REMEDY_CHECK";
    private const string Request = "Healer, examine the herb patch and gather the herbs if they are safe.";
    private const string Reply = "I will look closely, and gather them only if they are safe.";

    // Held for the whole run because Main is reloaded: a dropped PackedScene wrapper can be collected while
    // Godot's cache still hands the scene back, logging "Handle is not initialized" (godot#124587, #486).
    private PackedScene? mainScene;

    // Known-good open ground beside the herb patch (also used by the herb-collection audio check).
    private static readonly Vector2 HealerBesidePatch = new(952, 350);
    private static readonly Vector2 SeekerBesidePatch = new(920, 350);

    /// <inheritdoc />
    public override async void _Ready()
    {
        if (OS.GetEnvironment(EnvironmentVariable) != "1") { return; }
        if (!SaveDocumentStorageController.IsIsolatedSmokeCheck())
        {
            GD.PushError("Ingredient checks require disposable storage.");
            GetTree().Quit(1);
            return;
        }
        string path = SaveDocumentStorageController.CurrentFilePath();
        try
        {
            Engine.MaxFps = 60;
            string mode = OS.GetEnvironment("ALLRPCS_LONG_JOURNEY");
            if (mode.Length > 0)
            {
                Require(!File.Exists(path) && !File.Exists(NewGameStartPanelController.RememberedProfilePath()),
                    "Long journeys require empty smoke storage.");
                if (mode == "resume")
                {
                    await ResumeJourney(path);
                    GetTree().Quit();
                    return;
                }
                Require(mode == "write", "Unknown journey mode.");
            }
            DeleteSave(path);
            Node first = await Launch();
            if (mode == "write")
            {
                first.GetNode<NewGameStartPanelController>("SeekerCustomizationOverlay/StartPanel").Begin();
            }
            Customize(first);
            if (mode == "write")
            {
                Require(File.Exists(NewGameStartPanelController.RememberedProfilePath()), "Missing disposable profile.");
            }
            CharacterId seekerId = Seeker(first);
            CharacterId healerId = Healer(first);
            InventoryController inventory = first.GetNode<InventoryController>("InventoryController");
            Require(inventory.InventoryOf(seekerId).ObjectReferences.Select(id => id.Value).SequenceEqual(["field-lens"])
                && inventory.InventoryOf(healerId).ObjectReferences.Count == 0,
                "The Seeker starts with the field lens and the Healer with nothing.");

            // Wrong remedy: with nothing gathered, the station uses its unidentified dried leaves.
            PrepareAtStation(first, 7);
            FirstPatientStateController state = first.GetNode<FirstPatientStateController>("FirstPatientStateController");
            FirstPatientTreatmentContext context = first.GetNode<TemporaryFirstPatientTreatmentContextSource>(
                "TemporaryFirstPatientTreatmentContextSource").Context;
            Require(ReferenceEquals(
                    state.PreparedBatches!.Batches.SingleOrDefault()?.Preparation.Activity.Recipe,
                    context.Scenario.AlternativeRecipes[0]),
                "The station prepared the look-alike batch.");
            Administer(first);
            Require(state.DiseaseTruth!.Infections.Single().CareState == DiseaseCareState.Unassisted
                && state.AdministrationExperiments!.Records.Count == 1
                && state.Experiments!.Records.Single().ObservedOutcome.Contains("does not change", StringComparison.Ordinal)
                && Status(first) == OpeningRegionFirstPatientAdministrationInputCoordinator.NoChangeStatusText,
                "The wrong remedy was given, recorded, and changed nothing.");

            // Conditional collection on the normal path.
            Healer healer = first.GetNode<Healer>("Healer");
            await Until(() => healer.Visible, 60_000, "The Healer returned from the authored errand");
            healer.CommandWait();
            healer.GlobalPosition = HealerBesidePatch;
            first.GetNode<Node2D>("Seeker").GlobalPosition = SeekerBesidePatch;
            await Frames(2);
            ScriptedModel model = new();
            Require(first.GetNode<TemporaryCharacterModelSource>("TemporaryCharacterModelSource").TrySupplyModel(model),
                "The scripted model was supplied.");
            first.GetNode<Button>("SettingsOverlay/DialogueEntry").EmitSignal(BaseButton.SignalName.Pressed);
            LineEdit input = first.GetNode<LineEdit>("DialogueOverlay/Panel/Input");
            input.Text = Request;
            input.EmitSignal(LineEdit.SignalName.TextSubmitted, Request);
            HerbExaminationActionController action =
                first.GetNode<HerbExaminationActionController>("HerbExaminationActionController");
            CharacterTurnActivityController turns =
                first.GetNode<CharacterTurnActivityController>("CharacterTurnActivityController");
            await Until(() => action.LastResult is not null || (!action.Running && action.Status.Contains("cannot", StringComparison.Ordinal)),
                30_000, () => $"The Healer examined the herb patch (model calls {model.CallCount}, turn "
                    + $"{turns.Activity?.State.Value ?? "none"}, action '{action.Status}', healer {healer.GlobalPosition})");
            Require(model.CallCount == 1 && action.LastResult?.Safety == CharacterExaminationSafety.SafeToCollect,
                "The conditional request produced one safe examination: " + action.Status);
            Require(action.LastCollectionOccurrence is not null
                && action.Status.Contains("moonwort", StringComparison.Ordinal)
                && action.Status.Contains("Gathered", StringComparison.Ordinal)
                && inventory.Carries(healerId, InventoryController.MoonwortLeaves),
                "The examination identified moonwort and the Healer gathered it: " + action.Status);
            first.GetNode<CanvasLayer>("DialogueOverlay").Visible = false;

            // A distant Healer's moonwort: the press waits for the Healer instead of the look-alike.
            OpeningRegionRemedyPreparationSceneBinding station = first.GetNode<OpeningRegionRemedyPreparationSceneSource>(
                "OpeningRegionRemedyPreparationSceneSource").Binding!;
            first.GetNode<Node2D>("Seeker").GlobalPosition = new(station.StationPosition.X, station.StationPosition.Y);
            healer.GlobalPosition = new(station.StationPosition.X + 300, station.StationPosition.Y);
            Press(first, "OpeningRegionRemedyPreparationInputCoordinator", "remedy_prepare");
            Require(first.GetNode<FirstPatientPreparationController>("FirstPatientPreparationController").Activity is null
                && inventory.Carries(healerId, InventoryController.MoonwortLeaves)
                && Status(first) == OpeningRegionRemedyPreparationInputCoordinator.HealerCarryingStatusText,
                "A distant Healer's moonwort kept the station waiting: " + Status(first));

            // Give: at the station, the nearby Healer hands the moonwort to the Seeker.
            healer.GlobalPosition = new(station.StationPosition.X + 60, station.StationPosition.Y);
            Press(first, "OpeningRegionRemedyPreparationInputCoordinator", "remedy_prepare");
            Require(inventory.Carries(seekerId, InventoryController.MoonwortLeaves)
                && !inventory.Carries(healerId, InventoryController.MoonwortLeaves)
                && Status(first) == OpeningRegionRemedyPreparationInputCoordinator.CarryingStatusText,
                "The Healer gave the moonwort to the Seeker.");

            InitializeMap(first);
            if (mode == "write")
            {
                await SaveJourney(first, path);
                GetTree().Quit();
                return;
            }
            first.GetNode<Button>("CommandOverlay/SaveLoadPanel/Save").EmitSignal(BaseButton.SignalName.Pressed);
            Require(first.GetNode<Label>("CommandOverlay/SaveLoadPanel/Status").Text == SaveLoadInputController.SavedStatusText,
                "The first session saved.");
            using (JsonDocument saved = JsonDocument.Parse(File.ReadAllText(path)))
            {
                Require(saved.RootElement.GetProperty("schemaVersion").GetInt32() == 11
                    && saved.RootElement.GetProperty("inventory").GetRawText().Contains(
                        "{\"objectId\":\"moonwort-leaves\",\"ownerCharacterId\":\"" + seekerId.Value + "\"}",
                        StringComparison.Ordinal),
                    "The save records that the Seeker carries the moonwort.");
            }

            first.QueueFree();
            await Frames(4);

            // Continue, then use the moonwort in the remedy.
            Node second = await Launch();
            NewGameStartPanelController start = second.GetNode<NewGameStartPanelController>("SeekerCustomizationOverlay/StartPanel");
            start.Begin();
            start.GetNode<Button>("Continue").EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(2);
            inventory = second.GetNode<InventoryController>("InventoryController");
            state = second.GetNode<FirstPatientStateController>("FirstPatientStateController");
            Require(!start.Visible
                && !second.GetNode<Control>("SeekerCustomizationOverlay/Panel").Visible
                && inventory.Carries(seekerId, InventoryController.MoonwortLeaves)
                && inventory.InventoryOf(seekerId).ObjectReferences.Any(id => id.Value == "field-lens")
                && state.AdministrationExperiments!.Records.Count == 1,
                "Continue restored the inventory and the wrong dose.");
            PrepareAtStation(second, 7);
            context = second.GetNode<TemporaryFirstPatientTreatmentContextSource>(
                "TemporaryFirstPatientTreatmentContextSource").Context;
            Require(ReferenceEquals(
                    state.PreparedBatches!.Batches.SingleOrDefault()?.Preparation.Activity.Recipe,
                    context.Scenario.Remedy.Recipe)
                && !inventory.Carries(seekerId, InventoryController.MoonwortLeaves),
                "The remedy batch used up the moonwort: " + Status(second) + " batches="
                    + state.PreparedBatches.Batches.Count + " recipe="
                    + second.GetNode<FirstPatientPreparationController>("FirstPatientPreparationController")
                        .Activity?.Recipe.RecipeId.Value);
            Administer(second);
            Require(state.DiseaseTruth!.Infections.Single().CareState == DiseaseCareState.Stabilized
                && state.AdministrationExperiments!.Records.Count == 2
                && Status(second) == OpeningRegionFirstPatientAdministrationInputCoordinator.AdministeredStatusText,
                "The second dose, the remedy, stabilized the patient.");
            PrepareAtStation(second, 1);
            Require(Status(second) == OpeningRegionRemedyPreparationInputCoordinator.RemedyGivenStatusText,
                "After the cure the station says the remedy was given: " + Status(second));
            second.GetNode<Button>("CommandOverlay/SaveLoadPanel/Save").EmitSignal(BaseButton.SignalName.Pressed);
            Require(second.GetNode<Label>("CommandOverlay/SaveLoadPanel/Status").Text == SaveLoadInputController.SavedStatusText,
                "The cured session saved.");
            second.QueueFree();
            await Frames(4);

            // Continue the cured save: the stabilization, both doses and the used-up herb restore.
            Node third = await Launch();
            start = third.GetNode<NewGameStartPanelController>("SeekerCustomizationOverlay/StartPanel");
            start.Begin();
            start.GetNode<Button>("Continue").EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(2);
            inventory = third.GetNode<InventoryController>("InventoryController");
            state = third.GetNode<FirstPatientStateController>("FirstPatientStateController");
            Require(!start.Visible
                && state.DiseaseTruth!.Infections.Single().CareState == DiseaseCareState.Stabilized
                && state.AdministrationExperiments!.Records.Count == 2
                && !inventory.Carries(seekerId, InventoryController.MoonwortLeaves)
                && !inventory.Carries(healerId, InventoryController.MoonwortLeaves),
                "Continue restored the cure, both doses and the used-up moonwort.");
            PrepareAtStation(third, 1);
            Require(Status(third) == OpeningRegionRemedyPreparationInputCoordinator.RemedyGivenStatusText,
                "The restored station stays closed after the cure: " + Status(third));
            third.QueueFree();
            await Frames(2);
            DeleteSave(path);
            GD.Print("PASS: ingredient remedy flow");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            DeleteSave(path);
            GetTree().Quit(1);
        }
    }

    private static string Handoff(string file) =>
        Path.Combine(Path.GetTempPath(), $"journey-{file}.json");

    private async Task SaveJourney(Node main, string path)
    {
        Node2D body = main.GetNode<Node2D>("Seeker");
        body.GlobalPosition = new(2260, 1010);
        string backup = Allrpcs.Infrastructure.Persistence.FileSaveDocumentStore.BackupPathFor(path);
        string? last = null;
        float distance = 0;
        for (int cycle = 1; cycle <= 100; cycle++)
        {
            GetViewport().GuiGetFocusOwner()?.ReleaseFocus();
            await Frames(2);
            Require(body.IsPhysicsProcessing() && ControlInputContext.WorldAllowed(body),
                $"Movement blocked at {cycle}: physics={body.IsPhysicsProcessing()}, focus={GetViewport().GuiGetFocusOwner()}");
            Vector2 before = body.GlobalPosition;
            string action = cycle % 2 == 1 ? "move_right" : "move_left";
            Input.ActionPress(action);
            for (int tick = 0; tick < 12; tick++)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            }
            Input.ActionRelease(action);
            await Frames(2);
            float moved = before.DistanceTo(body.GlobalPosition);
            Require(moved > 0, $"No travel at cycle {cycle} ({before}).");
            distance += moved;
            Press(main, "SeekerMapOpenCloseInputController", "map_toggle");
            Require(main.GetNode<CanvasLayer>("SeekerMapPanel").Visible, $"Map did not open at {cycle}.");
            Press(main, "SeekerMapOpenCloseInputController", "map_toggle");
            Require(!main.GetNode<CanvasLayer>("SeekerMapPanel").Visible, $"Map did not close at {cycle}.");
            main.GetNode<Button>("CommandOverlay/SaveLoadPanel/Save").EmitSignal(BaseButton.SignalName.Pressed);
            // The first Save initializes the journal. Compare before another frame can run.
            string? live = main.GetNode<SaveSnapshotJsonController>("SaveSnapshotJsonController").CaptureSerialized();
            string saved = File.ReadAllText(path);
            Require(main.GetNode<Label>("CommandOverlay/SaveLoadPanel/Status").Text == SaveLoadInputController.SavedStatusText
                && saved == live && saved != last, $"Primary mismatch at cycle {cycle}.");
            Require(last is null ? !File.Exists(backup) : File.ReadAllText(backup) == last,
                $"Backup mismatch at cycle {cycle}.");
            last = saved;
            if (cycle % 10 == 0) { GD.Print($"Cycle {cycle}: {distance} px travelled"); }
        }
        File.Copy(path, Handoff("save"));
        File.Copy(NewGameStartPanelController.RememberedProfilePath(), Handoff("profile"));
        main.QueueFree();
        await Frames(4);
        GD.Print("PASS: 100 saves, 99 backup comparisons");
    }

    private async Task ResumeJourney(string path)
    {
        File.Copy(Handoff("save"), path);
        File.Copy(Handoff("profile"), NewGameStartPanelController.RememberedProfilePath());
        string saved = File.ReadAllText(path);
        Node main = await Launch();
        var start = main.GetNode<NewGameStartPanelController>("SeekerCustomizationOverlay/StartPanel");
        start.Begin();
        Require(start.Visible, "No title panel.");
        start.GetNode<Button>("Continue").EmitSignal(BaseButton.SignalName.Pressed);
        var snapshots = main.GetNode<SaveSnapshotJsonController>("SaveSnapshotJsonController");
        string? atLoad = snapshots.CaptureSerialized();
        Require(atLoad == saved, "Full checkpoint mismatch before the first physics frame.");
        GD.Print("PASS: exact snapshot at Continue");
        await Frames(2);
        Require(!start.Visible && main.GetNode<Node2D>("Seeker").IsPhysicsProcessing()
            && !main.GetNode<Control>("SeekerCustomizationOverlay/Panel").Visible, "Continue did not resume.");
        var inventory = main.GetNode<InventoryController>("InventoryController");
        Require(inventory.Carries(Seeker(main), InventoryController.MoonwortLeaves)
            && inventory.InventoryOf(Seeker(main)).ObjectReferences.Any(id => id.Value == "field-lens")
            && main.GetNode<FirstPatientStateController>("FirstPatientStateController")
                .AdministrationExperiments!.Records.Count == 1, "Missing inventory or treatment history.");
        string resumed = snapshots.CaptureSerialized()
            ?? throw new InvalidOperationException("No restored snapshot.");
        using var original = JsonDocument.Parse(saved);
        using var restored = JsonDocument.Parse(resumed);
        GD.Print("World events: ", original.RootElement.GetProperty("worldEvents").GetRawText());
        foreach (var section in original.RootElement.EnumerateObject())
        {
            var current = restored.RootElement.GetProperty(section.Name);
            if (section.Name == "continuation")
            {
                var positions = section.Value.GetProperty("characterPositions");
                var now = current.GetProperty("characterPositions");
                GD.Print($"Positions at Continue: {positions}; after two frames: {now}");
                Require(section.Value.GetProperty("seekerProfile").GetRawText() == current.GetProperty("seekerProfile").GetRawText()
                    && positions[0].GetRawText() == now[0].GetRawText(), "Seeker changed after two frames.");
                continue;
            }
            Require(section.Value.GetRawText() == current.GetRawText(), $"Changed after two frames: {section.Name}");
        }
        Require(File.ReadAllText(path) == saved, "Continue rewrote the checkpoint.");
        main.QueueFree();
        await Frames(4);
        GD.Print("PASS: fresh process restored the complete checkpoint");
    }

    private async Task<Node> Launch()
    {
        mainScene ??= GD.Load<PackedScene>("res://Main.tscn");
        Node main = mainScene.Instantiate();
        AddChild(main);
        await Frames(4);
        return main;
    }

    private static CharacterId Seeker(Node main) =>
        main.GetNode<TemporarySeekerCharacterSource>("TemporarySeekerCharacterSource").Character.Identity.Id;

    private static CharacterId Healer(Node main) =>
        main.GetNode<TemporaryHealerCharacterSource>("TemporaryHealerCharacterSource").Character.Identity.Id;

    private static string Status(Node main) => main.GetNode<Label>("CommandOverlay/Panel/RecoveryStatus").Text;

    private Task Until(Func<bool> condition, int milliseconds, string message) =>
        Until(condition, milliseconds, () => message);

    private async Task Until(Func<bool> condition, int milliseconds, Func<string> message)
    {
        ulong deadline = Time.GetTicksMsec() + (ulong)milliseconds;
        while (!condition())
        {
            Require(Time.GetTicksMsec() < deadline, message());
            await Frames(1);
        }
    }

    private async Task Frames(int count)
    {
        for (int index = 0; index < count; index++) { await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
    }

    // Answers the conditional request with a conditionally accepted examination of the herb patch.
    private sealed class ScriptedModel : ICharacterModel
    {
        public int CallCount { get; private set; }

        public async IAsyncEnumerable<CharacterModelStreamUpdate> StreamResponseAsync(
            CharacterModelGenerationRequest request,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CallCount++;
            CharacterTurnResponse response = new(
                request.TurnRequest,
                CharacterTurnDisposition.ConditionallyAccept,
                new DialogueDelivery(
                    new DialogueUtterance(request.TurnRequest.RespondingCharacterId, Reply),
                    DialogueDeliveryMode.OrdinarySpeech),
                new CharacterIntention(CharacterIntentionType.ExamineObject, new ObjectId("herb-patch")),
                [],
                []);
            await Task.CompletedTask;
            yield return new CharacterModelTextDelta(Reply);
            yield return new CharacterModelStreamTermination(
                CharacterModelStreamTerminationStatus.Completed,
                response,
                null);
        }
    }
}
