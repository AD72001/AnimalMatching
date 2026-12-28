using UnityEngine;

/* 
Item in the tiles.
--Key: Name of item.
--Value refers to the score player got after popping the item.
--Type: Ordinary, FourPiece (rocket), DoubleThreePiece (bomb), UniversalPiece (rainbow).
--Sprite: Item sprite.
--Tint: Color of the particles when the item is cleared.
*/ 
[CreateAssetMenu(menuName = "AnimalMatching/Item")]
public sealed class Item : ScriptableObject
{
    public string key;
    public int value;
    public string type;
    public Sprite sprite;
    public Color tint = Color.white;
}
