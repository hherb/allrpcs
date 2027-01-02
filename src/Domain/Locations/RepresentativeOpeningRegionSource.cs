using Allrpcs.Domain.Identifiers;

namespace Allrpcs.Domain.Locations;

/// <summary>Authors the complete location topology required by the opening vertical slice.</summary>
public static class RepresentativeOpeningRegionSource
{
    /// <summary>The drying ground links the stream's north bank to the Redwick road.</summary>
    public static OpeningRegionSnapshot WithBleachGreen(OpeningRegionSnapshot original)
    {
        var villages = WithRedwick(original);
        var stream = villages.Locations.Single(place => place.Identity.Id.Value == "stream");
        var market = villages.Locations.Single(place => place.Identity.Id.Value == "redwick");
        var green = Location("bleach-green", "Bleach Green", "A drying ground on the path around the head of the water.");
        return new OpeningRegionSnapshot(villages.EntryLocation, [.. villages.Locations, green],
            [.. villages.Connections, new(stream, green), new(green, market)]);
    }

    /// <summary>Extends the original scenario without changing its retained location identities.</summary>
    public static OpeningRegionSnapshot WithRedwick(OpeningRegionSnapshot original)
    {
        ArgumentNullException.ThrowIfNull(original);
        Location square = original.Locations.Single(place => place.Identity.Id.Value == "village-square");
        Location garden = original.Locations.Single(place => place.Identity.Id.Value == "healer-garden");
        Location redwick = Location("redwick", "Redwick", "A weaving village with a stall for messages from the road.");
        return new OpeningRegionSnapshot(original.EntryLocation, [.. original.Locations, redwick],
            [.. original.Connections, new(square, redwick), new(redwick, garden)]);
    }

    /// <summary>Creates one fresh continuous multi-route opening-region graph.</summary>
    public static OpeningRegionSnapshot Create()
    {
        Location sickhouse = Location(
            "sickhouse",
            "Sickhouse",
            "A village sickhouse containing the first sleeping patient.");
        Location garden = Location(
            "healer-garden",
            "Healer's Garden",
            "A cultivated remedy garden beside the healer's preparation station.");
        Location square = Location(
            "village-square",
            "Village Square",
            "The central village meeting place and junction between investigation routes.");
        Location edge = Location(
            "village-edge",
            "Village Edge",
            "The outer village path leading toward water and woodland.");
        Location stream = Location(
            "stream",
            "Stream",
            "A flowing boundary connecting the village edge and abandoned laundry.");
        Location laundry = Location(
            "abandoned-laundry",
            "Abandoned Laundry",
            "A disused laundry beside the downstream route.");
        Location clearing = Location(
            "woodland-clearing",
            "Woodland Clearing",
            "A woodland clearing containing a concealed rare specimen.");
        Location shrine = Location(
            "old-shrine",
            "Old Shrine",
            "An old shrine containing layered inscription evidence.");
        Location road = Location(
            "southern-road",
            "Southern Road",
            "The southern route between the village and outer landmarks.");
        Location wagon = Location(
            "abandoned-wagon",
            "Abandoned Wagon",
            "An abandoned wagon beside the southern road.");
        Location closedPath = Location(
            "closed-deeper-forest-path",
            "Closed Forest Path",
            "A closed path marking the boundary toward the deeper forest.");
        Location[] locations =
        [
            sickhouse,
            garden,
            square,
            edge,
            stream,
            laundry,
            clearing,
            shrine,
            road,
            wagon,
            closedPath,
        ];
        OpeningRegionConnection[] connections =
        [
            new(square, sickhouse),
            new(square, garden),
            new(square, edge),
            new(square, road),
            new(edge, stream),
            new(stream, laundry),
            new(edge, clearing),
            new(laundry, clearing),
            new(clearing, shrine),
            new(shrine, road),
            new(road, wagon),
            new(clearing, closedPath),
        ];
        return new OpeningRegionSnapshot(sickhouse, locations, connections);
    }

    private static Location Location(string id, string displayName, string description) => new(
        new LocationIdentity(new LocationId(id), displayName),
        new LocationDescription(description));
}
