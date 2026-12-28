using System.Linq;
using AnimalMatching.Core;
using UnityEngine;

// Connects the pieces of the board model with the item assets.
public static class ItemDatabase
{
    // The animals, sorted by name. The color of a piece is an index in this array.
    // A level with N colors uses the first N animals.
    public static Item[] OrdinaryItems { get; private set; }
    public static Item UniversalItem { get; private set; }
    public static Item[] FourPieceItems { get; private set; } // rockets
    public static Item[] DoubleThreeItems { get; private set; } // bombs

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        // Select by type, so the result doesn't depend on the order the assets are loaded in.
        var items = Resources.LoadAll<Item>(path: "Items/Ordinary/");

        OrdinaryItems = items.Where(item => item.type == "Ordinary")
                             .OrderBy(item => item.key, System.StringComparer.Ordinal).ToArray();
        UniversalItem = items.FirstOrDefault(item => item.type == "UniversalPiece");
        FourPieceItems = Resources.LoadAll<Item>(path: "Items/FourPiece/");
        DoubleThreeItems = Resources.LoadAll<Item>(path: "Items/DoubleThree/");
    }

    // Returns the item of the given animal, or null if that animal has none.
    public static Item FindByKey(Item[] items, string key) => items.FirstOrDefault(item => item.key == key);

    public static int ColorOf(Item animal) => System.Array.FindIndex(OrdinaryItems, item => item.key == animal.key);

    public static Item ItemOf(Piece piece)
    {
        if (piece.Kind == PieceKind.Rainbow) return UniversalItem;

        var animal = OrdinaryItems[piece.Color];

        switch (piece.Kind)
        {
            case PieceKind.RocketH:
            case PieceKind.RocketV: return FindByKey(FourPieceItems, animal.key) ?? animal;
            case PieceKind.Bomb: return FindByKey(DoubleThreeItems, animal.key) ?? animal;
            default: return animal;
        }
    }
}
