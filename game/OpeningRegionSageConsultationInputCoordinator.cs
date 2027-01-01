using Allrpcs.Application.Dialogue;
using Allrpcs.Application.Journal;
using Allrpcs.Application.Navigation;
using Allrpcs.Domain.Characters;
using Allrpcs.Domain.Dialogue;
using Allrpcs.Domain.Diseases;
using Allrpcs.Domain.Identifiers;
using Allrpcs.Domain.Ingredients;
using Godot;
using NumericsVector2 = System.Numerics.Vector2;

namespace Allrpcs.Game;

/// <summary>Occurs one fixed provider-neutral sage consultation from mapped player input.</summary>
public partial class OpeningRegionSageConsultationInputCoordinator : Node
{
    internal const string TestimonyRequiredStatusText =
        "Consultation: hear the patient testimony first.";
    internal const string MoveCloserStatusText =
        "Consultation: move closer to the village sage.";
    internal const string ConsultedStatusText = "Sage consulted. Press Q to save.";

    internal const float ConsultationRangePixels = 64.0f;
    private const float WhisperHearingRangePixels = 24.0f;
    private static readonly StringName ConsultationAction = new("sage_consult");

    private DialogueEventController dialogue = null!;
    private FirstPatientStateController firstPatientState = null!;
    private TemporaryOrdinaryCharacterParticipantSource participants = null!;
    private OpeningRegionFirstPatientSceneSource patientScene = null!;
    private Marker2D sagePosition = null!;
    private CharacterBody2D seekerBody = null!;
    private TemporarySeekerCharacterSource seekerSource = null!;
    private Label status = null!;
    private OpeningRegionFirstPatientStabilizationTestimonyCoordinator testimony = null!;

    /// <summary>Gets the exact one-shot sage consultation occurrence, if completed.</summary>
    public DialogueEvent? Consultation { get; private set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        dialogue = GetNode<DialogueEventController>("../DialogueEventController");
        firstPatientState = GetNode<FirstPatientStateController>(
            "../FirstPatientStateController");
        participants = GetNode<TemporaryOrdinaryCharacterParticipantSource>(
            "../TemporaryOrdinaryCharacterParticipantSource");
        patientScene = GetNode<OpeningRegionFirstPatientSceneSource>(
            "../OpeningRegionFirstPatientSceneSource");
        sagePosition = GetNode<Marker2D>("../SageHearingPosition");
        seekerBody = GetNode<CharacterBody2D>("../Seeker");
        seekerSource = GetNode<TemporarySeekerCharacterSource>(
            "../TemporarySeekerCharacterSource");
        status = GetNode<Label>("../CommandOverlay/Panel/RecoveryStatus");
        testimony = GetNode<OpeningRegionFirstPatientStabilizationTestimonyCoordinator>(
            "../OpeningRegionFirstPatientStabilizationTestimonyCoordinator");
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!ControlInputContext.WorldAllowed(this)) { return; }
        ArgumentNullException.ThrowIfNull(@event);

        if (!ControlInputMatcher.Pressed(@event, ConsultationAction))
        {
            return;
        }

        if (seekerBody.GlobalPosition.DistanceTo(sagePosition.GlobalPosition) > ConsultationRangePixels)
        {
            ControlSettingsController.SetGuidance(status, MoveCloserStatusText);
            GetViewport().SetInputAsHandled();
            return;
        }

        if (testimony.Testimony is not { } patientTestimony)
        {
            if (!GetNode<NellWagesPanel>("../NellWages").TryOpen(TellLastLoad)) { TellLastLoad(); }
            GetViewport().SetInputAsHandled();
            return;
        }

        if (firstPatientState.DiseaseTruth is not { } diseaseTruth
            || firstPatientState.AdministrationExperiments is not { } administrationExperiments)
        {
            ControlSettingsController.SetGuidance(status, TestimonyRequiredStatusText);
            GetViewport().SetInputAsHandled();
            return;
        }

        Character sage = participants.Participants[1];
        CharacterId seekerId = seekerSource.Character.Identity.Id;
        FirstPatientTreatmentContext? context = patientScene.Binding?.TreatmentContext;
        if (context is null)
        {
            ControlSettingsController.SetGuidance(status, TestimonyRequiredStatusText);
            GetViewport().SetInputAsHandled();
            return;
        }

        NumericsVector2 seekerPosition = ToNumerics(seekerBody.GlobalPosition);
        NumericsVector2 currentSagePosition = ToNumerics(sagePosition.Position);
        if (TryConsult(
                sage,
                context,
                patientTestimony,
                seekerId,
                diseaseTruth,
                administrationExperiments,
                seekerPosition,
                currentSagePosition))
        {
            ControlSettingsController.SetGuidance(status, ConsultedStatusText);
        }

        GetViewport().SetInputAsHandled();
    }

    // Orin's account is hearsay, not a cure, a verified visit or the formal consultation.
    private void TellLastLoad()
    {
        var journal = GetNode<JournalController>("../JournalController");
        var map = GetNode<SeekerMapController>("../SeekerMapController");
        var routes = GetNode<OpeningRegionInvestigationRouteProgressController>(
            "../OpeningRegionInvestigationRouteProgressController");
        CharacterId seeker = seekerSource.Character.Identity.Id;
        CharacterId orin = participants.Participants[1].Identity.Id;
        if (journal.Journal is null && !GetNode<RepresentativeJournalCompositionCoordinator>(
            "../RepresentativeJournalCompositionCoordinator").TryComposeAndInitialize())
        {
            return;
        }

        if (!GetNode<SeekerMapOpenCloseInputController>("../SeekerMapOpenCloseInputController")
            .TryPrepareStoryMap()) { return; }
        var catalogue = map.Catalogue!;

        var before = journal.Journal!;
        var clues = routes.Progress!.Entries.SelectMany(entry => entry.RecordedEvidenceIds)
            .Select(id => id.Value).ToHashSet(StringComparer.Ordinal);
        // The player can have searched the wagon before opening the map.
        bool strap = clues.Contains("tool-gated-clue") || GetNode<FocusedSearchActivityController>(
            "../Seeker/FocusedSearchActivityController").Perception!.Entries.Any(entry =>
                entry.ObjectId.Value == "wagon-clue" && entry.VisibilityState == Allrpcs.Domain.Perception.VisibilityState.Identified);
        bool heard = HeardLastLoad(before, orin);
        bool news = map.Map!.VerifiedLocations.Any(place => place.Id.Value == "redwick")
            && !before.Testimony!.Entries.Any(entry => entry.SpeakerCharacterId == orin && entry.Text == RedwickReply);
        string line = !heard ? LastLoad : news ? RedwickReply : (clues.Contains("residue"), strap) switch
        {
            (true, true) => "I tied the sickhouse sheets with that strap. I sent him to wash them.\nThey barred my boy from the village. I never told them it was my order.",
            (true, false) => "Red thread in that stain? I used the last of mine on his harness.\nTake your lens to the wagon on the south road. Check the lashings.",
            (false, true) => "I stitched that strap myself. Red was all I had.\nTry the stream by the laundry. He always rinsed the cart there.",
            _ => "North to the stream, south to the wagon, east to Redwick market.\nTake your lens. Come back and tell me what you find.",
        };
        var delivery = new DialogueDelivery(new DialogueUtterance(orin, line), DialogueDeliveryMode.OrdinarySpeech);
        if (!dialogue.TryOccur(delivery, ToNumerics(sagePosition.GlobalPosition), ConsultationRangePixels,
            WhisperHearingRangePixels, [new DialogueHearingCandidate(seeker, ToNumerics(seekerBody.GlobalPosition))])
            || dialogue.LastOccurredEvent is not { } speech || !speech.Audience.ListenerCharacterIds.Contains(seeker))
        {
            return;
        }

        var updated = HeardTestimonyTransition.Record(before, speech);
        if (!ReferenceEquals(before, updated) && !journal.TryReplace(before, updated)) { return; }
        ControlSettingsController.SetGuidance(status, "Orin: " + line);
        if (line != LastLoad) { return; }
        var testimonySection = updated.Testimony!;
        var source = testimonySection.Entries.First(entry => entry.SpeakerCharacterId == orin && entry.Text == line);
        var reporting = GetNode<SeekerMapTestimonyReportingCoordinator>("../SeekerMapTestimonyReportingCoordinator");
        foreach (var place in catalogue.Locations.Where(place =>
            place.Id.Value is "stream" or "abandoned-laundry" or "abandoned-wagon" or "redwick"))
        {
            if (map.Map!.VerifiedLocations.Contains(place) || map.Map.ReportedLocations.Contains(place)) { continue; }
            _ = reporting.TryReport(map.Map, updated, testimonySection, seeker, source, place);
        }
    }

    private const string LastLoad =
        "My son took a load from the laundry by the stream.\nHis wagon came back without him. It's on the south road.\nTry Redwick, the village east of here. He leaves word at the stall.";

    private const string RedwickReply =
        "Two knots? I taught him that when he was too small to write.\nIt means ‘I'm safe’. All this time I thought he'd drowned.";

    private static bool HeardLastLoad(JournalSnapshot journal, CharacterId orin) =>
        journal.Testimony!.Entries.Any(entry => entry.SpeakerCharacterId == orin && entry.Text == LastLoad);

    // Only reveal a detail after the corresponding discovery has succeeded.
    internal void DescribeFind(bool atStream)
    {
        if (testimony.Testimony is not null || GetNode<JournalController>("../JournalController").Journal is not { } journal
            || !HeardLastLoad(journal, participants.Participants[1].Identity.Id)) { return; }
        ControlSettingsController.SetGuidance(status, atStream
            ? "A twist of red thread clings to the grey stain on the bank.\nOne end is still knotted."
            : "Under the lens, three crooked red stitches cross the broken strap.\nThe last stitch has pulled free.");
    }

    /// <summary>Occurs fixed guidance only from exact current stabilization and testimony.</summary>
    public bool TryConsult(
        Character requestedSage,
        FirstPatientTreatmentContext requestedContext,
        DialogueEvent requestedPatientTestimony,
        CharacterId requestedSeekerId,
        DiseaseTruthSnapshot requestedDiseaseTruth,
        IngredientExperimentJournalSnapshot requestedAdministrationExperiments,
        NumericsVector2 requestedSeekerPosition,
        NumericsVector2 requestedSagePosition)
    {
        ArgumentNullException.ThrowIfNull(requestedSage);
        ArgumentNullException.ThrowIfNull(requestedContext);
        ArgumentNullException.ThrowIfNull(requestedPatientTestimony);
        ArgumentNullException.ThrowIfNull(requestedSeekerId);
        ArgumentNullException.ThrowIfNull(requestedDiseaseTruth);
        ArgumentNullException.ThrowIfNull(requestedAdministrationExperiments);

        Character currentSage = participants.Participants[1];
        FirstPatientTreatmentContext? currentContext = patientScene.Binding?.TreatmentContext;
        if (Consultation is not null
            || currentContext is null
            || !ReferenceEquals(requestedSage, currentSage)
            || !ReferenceEquals(requestedContext, currentContext)
            || !ReferenceEquals(requestedPatientTestimony, testimony.Testimony)
            || !ReferenceEquals(requestedSeekerId, seekerSource.Character.Identity.Id)
            || !ReferenceEquals(requestedDiseaseTruth, firstPatientState.DiseaseTruth)
            || !ReferenceEquals(
                requestedAdministrationExperiments,
                firstPatientState.AdministrationExperiments)
            || requestedSeekerPosition != ToNumerics(seekerBody.GlobalPosition)
            || requestedSagePosition != ToNumerics(sagePosition.Position)
            || NumericsVector2.Distance(requestedSeekerPosition, requestedSagePosition)
                > ConsultationRangePixels)
        {
            return false;
        }

        CharacterDiseaseState? infection = requestedDiseaseTruth.Infections.SingleOrDefault(
            candidate => ReferenceEquals(candidate.CharacterId, requestedContext.Scenario.PatientId)
                && ReferenceEquals(candidate.Disease, requestedContext.Scenario.Remedy.Disease));
        IngredientAdministrationExperimentRecord? latestAdministration =
            requestedAdministrationExperiments.Records.Count == 0
                ? null
                : requestedAdministrationExperiments.Records[^1];
        if (infection is null
            || !ReferenceEquals(infection.CareState, DiseaseCareState.Stabilized)
            || latestAdministration is null
            || !ReferenceEquals(
                latestAdministration.Administration.PatientId,
                requestedContext.Scenario.PatientId)
            || !ReferenceEquals(
                latestAdministration.Administration.Dosage.Preparation.Activity.Recipe,
                requestedContext.Scenario.Remedy.Recipe))
        {
            return false;
        }

        try
        {
            DialogueDelivery delivery = OpeningRegionSageConsultationProjection.Project(
                requestedSage,
                requestedContext,
                requestedPatientTestimony,
                requestedSeekerId);
            if (!dialogue.TryOccur(
                    delivery,
                    requestedSagePosition,
                    ConsultationRangePixels,
                    WhisperHearingRangePixels,
                    [new DialogueHearingCandidate(requestedSeekerId, requestedSeekerPosition)]))
            {
                return false;
            }

            DialogueEvent? occurred = dialogue.LastOccurredEvent;
            if (occurred is null
                || !ReferenceEquals(occurred.Delivery, delivery)
                || occurred.Audience.ListenerCharacterIds.Count != 1
                || !ReferenceEquals(
                    occurred.Audience.ListenerCharacterIds[0],
                    requestedSeekerId))
            {
                return false;
            }

            Consultation = occurred;
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private static NumericsVector2 ToNumerics(Vector2 position) =>
        new(position.X, position.Y);

    internal void InstallPreparedRestoration(DialogueEvent? value) => Consultation = value;

    internal void InstallRestored(DialogueEvent? consultation)
    {
        Consultation = consultation;
        PresentRestoredState();
    }

    internal void PresentRestoredState()
    {
        if (Consultation is not null)
        {
            ControlSettingsController.SetGuidance(status, ConsultedStatusText);
        }
    }
}
