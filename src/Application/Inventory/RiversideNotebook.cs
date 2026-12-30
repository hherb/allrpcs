using Allrpcs.Domain.Characters;
using Allrpcs.Domain.Identifiers;
using Allrpcs.Domain.Inventory;

namespace Allrpcs.Application.Inventory;

/// <summary>Until someone takes the book off the counter, neither character carries it.</summary>
public static class RiversideNotebook
{
    /// <summary>The washer's single field notebook.</summary>
    public static ObjectId Book { get; } = new("sera-field-notebook");
    /// <summary>The authored riverside hermit, not a new ordinary conversation participant.</summary>
    public static CharacterId Washer { get; } = new("riverside-hermit");

    /// <summary>Only the Seeker or Sera can carry the notebook. Sera carries nothing else.</summary>
    public static bool CanCarry(CharacterId character, ObjectId item) =>
        item == Book ? character == Washer || character.Value == SeekerCustomizationProfile.SeekerCharacterIdValue
            : character != Washer;

    /// <summary>Includes the optional market object only when it has left the counter.</summary>
    public static IReadOnlyCollection<ObjectId> Gathered(InventoryOwnershipSnapshot saved, ObjectId? herb)
    {
        ArgumentNullException.ThrowIfNull(saved);
        if (saved.Entries.Any(entry => !CanCarry(entry.OwnerCharacterId, entry.ObjectId)))
        {
            throw new InvalidOperationException("Invalid notebook or washer inventory.");
        }

        List<ObjectId> items = [];
        if (herb is not null) { items.Add(herb); }
        if (saved.Entries.Any(entry => entry.ObjectId == Book)) { items.Add(Book); }
        return items;
    }
}
