using Godot;

namespace Allrpcs.Game;

/// <summary>Scene-local hold for background decisions. Never pauses the tree or player responses.</summary>
public partial class ExplorationReadingPause : Node
{
    private CanvasLayer[] layers = [];
    private ItemList statements = null!;
    private Label notice = null!;
    private CanvasLayer dialogue = null!;
    private Healer healer = null!;
    private readonly List<Node> suspended = [];

    internal bool Active { get; private set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        dialogue = GetNode<CanvasLayer>("../DialogueOverlay");
        healer = GetNode<Healer>("../Healer");
        notice = GetNode<Label>("../CommandOverlay/Panel/ReadingHold");
        statements = GetNode<ItemList>("../TemporaryCharacterDialogueMisquotationEvidenceReviewPanel/Statements");
        layers =
        [
            dialogue,
            GetNode<CanvasLayer>("../JournalSectionPanel"),
            GetNode<CanvasLayer>("../SeekerMapPanel"),
            GetNode<CanvasLayer>("../OpeningRegionInvestigationRouteCompletionPanel"),
            GetNode<CanvasLayer>("../TemporaryCharacterDialogueMisquotationEvidencePresentationPanel"),
            GetNode<CanvasLayer>("../SeraEncounter/Encounter"),
            GetNode<CanvasLayer>("../LaundryTally/Reader"),
            GetNode<CanvasLayer>("../KitNorthBank/Conversation"),
            GetNode<CanvasLayer>("../NellWages"),
            GetNode<CanvasLayer>("../SquareOrder/Reader"),
            GetNode<CanvasLayer>("../ShrineBasket/Reader"),
            GetNode<CanvasLayer>("../ValeRoadBook/Reader"),
            GetNode<CanvasLayer>("../BleachGreen/Reader"),
            GetNode<CanvasLayer>("../ClerksWindow/Conversation"),
        ];
        foreach (var layer in layers) { layer.VisibilityChanged += Refresh; }
        // Only the list is a reading view; its parent also hosts the always-present Review button.
        statements.VisibilityChanged += Refresh;
        Refresh();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        foreach (var layer in layers) { layer.VisibilityChanged -= Refresh; }
        statements.VisibilityChanged -= Refresh;
        ResumeDecisions();
    }

    private void Refresh()
    {
        // Recompute the union rather than balancing open/close calls. Loads and nested
        // overlays may close in either order, or hide a view without pressing its button.
        bool held = statements.IsVisibleInTree() || layers.Any(layer => layer.Visible);
        notice.Text = !held ? string.Empty : dialogue.Visible && !healer.Visible
            ? "Illness and errands paused. Close dialogue to let the Healer return."
            : "Illness and errands paused.";
        if (held == Active) { return; }
        Active = held;
        if (!held) { ResumeDecisions(); return; }

        // Completed asynchronous decisions stay with their original owners until release.
        // Do not stop the model stream, speaking turns, hypothesis proposals or UI callbacks.
        foreach (var child in GetParent().GetChildren())
        {
            if (!child.IsProcessing() || !IsBackgroundDecision(child)) { continue; }
            child.SetProcess(false);
            suspended.Add(child);
        }
    }

    private void ResumeDecisions()
    {
        foreach (var child in suspended)
        {
            if (IsInstanceValid(child) && child.IsInsideTree()) { child.SetProcess(true); }
        }
        suspended.Clear();
    }

    private static bool IsBackgroundDecision(Node node) => node is
        OpeningRegionFirstPatientStabilizationTestimonyCoordinator
        or CharacterSabotageTurnOpportunitySchedulingCoordinator or CharacterSabotageActionTaskController
        or CharacterObjectSabotageMoveTaskController or CharacterObjectSabotageConcealmentTaskController
        or CharacterObjectSabotageSubstitutionTaskController or CharacterObjectSabotageContaminationTaskController
        or CharacterTargetSabotageDelayTaskController or CharacterTargetSabotageDelayRecoveryTaskController
        or CharacterTargetSabotageInfluenceTaskController or CharacterTargetSabotageInfluenceRecoveryTaskController
        or CharacterTargetSabotageDelayResolutionCoordinator or CharacterTargetSabotageDelayRecoveryResolutionCoordinator
        or CharacterTargetSabotageInfluenceResolutionCoordinator or CharacterTargetSabotageInfluenceRecoveryResolutionCoordinator
        or CharacterDialogueMisquotationEvidenceTaskController or CharacterDialogueMisquotationEvidenceExposureCoordinator;
}
