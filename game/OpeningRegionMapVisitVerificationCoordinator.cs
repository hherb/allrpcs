using Allrpcs.Application.Investigations;
using Allrpcs.Application.Map;
using Allrpcs.Application.Navigation;
using Allrpcs.Domain.Identifiers;
using Godot;
using NumericsVector2 = System.Numerics.Vector2;

namespace Allrpcs.Game;

/// <summary>Coordinates one explicit exact live opening-region map visit verification.</summary>
public partial class OpeningRegionMapVisitVerificationCoordinator : Node
{
    private const float VisitRadiusPixels = 24.0f;
    private const float MarketRadiusPixels = 48.0f;
    private const float GreenRadiusPixels = 140.0f;
    private bool atStall;

    private static float Radius(string id) => id switch
    {
        "redwick" => MarketRadiusPixels,
        "bleach-green" => GreenRadiusPixels,
        _ => VisitRadiusPixels
    };

    private OpeningRegionProjection ProjectionFor(string id) => id is "redwick" or "bleach-green"
        ? projectionSource.TravelProjection : projectionSource.Projection;

    private SeekerMapController map = null!;
    private OpeningRegionInvestigationRouteProgressController routeProgress = null!;
    private OpeningRegionInvestigationRouteObservationRoutingCoordinator routing = null!;
    private OpeningRegionStreamResiduePassiveNoticingCoordinator streamResidue = null!;
    private OpeningRegionProjectionSource projectionSource = null!;
    private TemporarySeekerCharacterSource seekerCharacter = null!;
    private Seeker seeker = null!;

    /// <inheritdoc />
    public override void _Ready()
    {
        map = GetNode<SeekerMapController>("../SeekerMapController");
        routeProgress = GetNode<OpeningRegionInvestigationRouteProgressController>(
            "../OpeningRegionInvestigationRouteProgressController");
        routing = GetNode<OpeningRegionInvestigationRouteObservationRoutingCoordinator>(
            "../OpeningRegionInvestigationRouteObservationRoutingCoordinator");
        streamResidue = GetNode<OpeningRegionStreamResiduePassiveNoticingCoordinator>(
            "../OpeningRegionStreamResiduePassiveNoticingCoordinator");
        projectionSource = GetNode<OpeningRegionProjectionSource>(
            "../OpeningRegionProjectionSource");
        seekerCharacter = GetNode<TemporarySeekerCharacterSource>(
            "../TemporarySeekerCharacterSource");
        seeker = GetNode<Seeker>("../Seeker");
    }

    /// <inheritdoc />
    public override void _PhysicsProcess(double delta)
    {
        _ = delta;
        _ = TryVerifyCurrentVisit();
    }

    /// <summary>Verifies the first not-yet-verified anchor containing the live Seeker.</summary>
    internal bool TryVerifyCurrentVisit()
    {
        bool inside = seeker.Position.DistanceTo(OpeningRegionProjectionSource.Redwick) <= MarketRadiusPixels;
        bool entering = inside && !atStall;
        atStall = inside;
        if (map.Map is null && (entering
            || seeker.Position.DistanceTo(OpeningRegionProjectionSource.BleachGreen) <= GreenRadiusPixels))
        {
            if (!GetNode<SeekerMapOpenCloseInputController>("../SeekerMapOpenCloseInputController")
                .TryPrepareStoryMap()) { return false; }
        }
        if (map.Map is not { } currentMap
            || map.Catalogue is not { } catalogue)
        {
            return false;
        }

        if (entering && currentMap.VerifiedLocations.Any(place => place.Id.Value == "redwick"))
        {
            ShowMarketMessage();
        }
        NumericsVector2 seekerPosition = ToNumerics(seeker.Position);
        foreach (OpeningRegionAnchor anchor in projectionSource.TravelProjection.Anchors)
        {
            string id = anchor.Location.Identity.Id.Value;
            float radius = Radius(id);
            MapLocationDefinition? location = catalogue.Locations.SingleOrDefault(candidate =>
                string.Equals(
                    candidate.Id.Value,
                    anchor.Location.Identity.Id.Value,
                    StringComparison.Ordinal));
            if (location is null
                || currentMap.VerifiedLocations.Any(candidate => ReferenceEquals(candidate, location))
                || NumericsVector2.Distance(seekerPosition, anchor.Position) > radius)
            {
                continue;
            }

            return TryVerifyVisit(
                currentMap,
                seekerCharacter.Character.Identity.Id,
                seekerPosition,
                ProjectionFor(id),
                anchor,
                location);
        }

        return false;
    }

    /// <summary>Verifies one explicitly supplied exact current anchor visit.</summary>
    public bool TryVerifyVisit(
        SeekerMapSnapshot expectedMap,
        CharacterId seekerId,
        NumericsVector2 seekerPosition,
        OpeningRegionProjection projection,
        OpeningRegionAnchor anchor,
        MapLocationDefinition location)
    {
        ArgumentNullException.ThrowIfNull(expectedMap);
        ArgumentNullException.ThrowIfNull(seekerId);
        ArgumentNullException.ThrowIfNull(projection);
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(location);

        string id = anchor.Location.Identity.Id.Value;
        if (!ReferenceEquals(map.Map, expectedMap)
            || !ReferenceEquals(seekerCharacter.Character.Identity.Id, seekerId)
            || !ReferenceEquals(ProjectionFor(id), projection)
            || ToNumerics(seeker.Position) != seekerPosition)
        {
            return false;
        }

        OpeningRegionLocationVisit? visit;
        try
        {
            visit = OpeningRegionLocationVisitProjection.Project(
                projection,
                seekerId,
                anchor,
                seekerPosition,
                Radius(id));
        }
        catch (ArgumentException)
        {
            return false;
        }

        if (visit is null || !map.TryVerifyVisit(expectedMap, projection, visit, location))
        {
            return false;
        }

        if (id == "bleach-green") { return true; }
        if (id == "redwick")
        {
            ShowMarketMessage();
            return true;
        }

        if (routeProgress.Progress is { } expectedRouteProgress
            && map.Map is { } verifiedMap)
        {
            _ = routing.TryRouteVerifiedLocation(
                expectedRouteProgress,
                verifiedMap,
                location);
        }

        // Arriving at the stream (visits verify only once the map exists) is what notices its residue;
        // nothing notices it at boot.
        _ = streamResidue.TryNoticeOnArrival(location.Id);

        return true;
    }

    private void ShowMarketMessage() =>
        ControlSettingsController.SetGuidance(GetNode<Label>("../CommandOverlay/Panel/RecoveryStatus"),
            "Redwick market · A scrap of linen hangs beneath the counter.\n‘For Orin.’ Two knots in a length of red thread. No other words.");

    private static NumericsVector2 ToNumerics(Godot.Vector2 position) =>
        new(position.X, position.Y);
}
