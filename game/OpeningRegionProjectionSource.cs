using Allrpcs.Application.Navigation;
using Allrpcs.Domain.Locations;
using Godot;
using NumericsVector2 = System.Numerics.Vector2;

namespace Allrpcs.Game;

/// <summary>Projects the exact opening topology through scene-owned gameplay-scale anchors.</summary>
public partial class OpeningRegionProjectionSource : Node2D
{
    /// <summary>Gets the SHA-256 of the exact approved proposal implemented by this scene.</summary>
    public const string ApprovedProposalSha256 = OpeningRegionLayoutGeometry.ProposalSha256;

    /// <summary>Gets the authored gameplay-scale world width in pixels.</summary>
    public const float WorldWidthPixels = OpeningRegionLayoutGeometry.WorldWidthPixels;

    /// <summary>Gets the authored gameplay-scale world height in pixels.</summary>
    public const float WorldHeightPixels = OpeningRegionLayoutGeometry.WorldHeightPixels;

    /// <summary>Gets the free-space radius required around each route endpoint.</summary>
    public const float MinimumPathClearancePixels = 24.0f;

    /// <summary>Gets the minimum direct separation between landmark anchors.</summary>
    public const float MinimumLandmarkClearancePixels = 120.0f;

    private static readonly NavigationWorldBounds WorldBounds =
        new(0.0f, 0.0f, WorldWidthPixels, WorldHeightPixels);

    /// <summary>Gets the validated projection created from the exact topology and scene anchors.</summary>
    public OpeningRegionProjection Projection { get; private set; } = null!;

    // Scenario and audio bindings own the original eleven anchors. Travel adds the
    // eastern village and drying ground without rebinding those owners.
    internal OpeningRegionProjection TravelProjection { get; private set; } = null!;
    internal static readonly Vector2 Redwick = new(2864, 900);
    internal static readonly Vector2 BleachGreen = new(2672, 352);
    // Validate the wider spacing on the travel graph itself. Its drying ground
    // needs a visit radius covering both work stations, not just a doorway.
    private const float TravelLandmarkClearancePixels = 288.0f;

    /// <inheritdoc />
    public override void _Ready()
    {
        OpeningRegionSnapshot topology = RepresentativeOpeningRegionSource.Create();
        Dictionary<string, Location> locationsById = topology.Locations.ToDictionary(
            location => location.Identity.Id.Value,
            StringComparer.Ordinal);
        List<OpeningRegionAnchor> anchors = [];
        foreach (Node child in GetChildren())
        {
            if (child is not Marker2D marker
                || !locationsById.TryGetValue(marker.Name.ToString(), out Location? location))
            {
                throw new InvalidOperationException(
                    "Opening-region scene anchors must be markers named for exact topology locations.");
            }

            if (!OpeningRegionLayoutGeometry.Anchors.TryGetValue(
                    marker.Name.ToString(),
                    out Vector2 expectedPosition)
                || marker.Position != expectedPosition)
            {
                throw new InvalidOperationException(
                    "Opening-region scene anchors must match the explicitly approved proposal.");
            }

            anchors.Add(new OpeningRegionAnchor(location, ToNumerics(marker.Position)));
        }

        Projection = new OpeningRegionProjection(
            topology,
            WorldBounds,
            MinimumPathClearancePixels,
            MinimumLandmarkClearancePixels,
            anchors);
        var travel = RepresentativeOpeningRegionSource.WithBleachGreen(topology);
        OpeningRegionAnchor At(string id, Vector2 point) => new(
            travel.Locations.Single(place => place.Identity.Id.Value == id), ToNumerics(point));
        TravelProjection = new OpeningRegionProjection(travel, WorldBounds, MinimumPathClearancePixels,
            TravelLandmarkClearancePixels, [.. anchors, At("redwick", Redwick), At("bleach-green", BleachGreen)]);
    }

    private static NumericsVector2 ToNumerics(Vector2 position) =>
        new(position.X, position.Y);
}
