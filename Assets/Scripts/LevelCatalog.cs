using UnityEngine;

// All levels in the order they are played, and the one that is being played.
[CreateAssetMenu(menuName = "AnimalMatching/Level Catalog")]
public sealed class LevelCatalog : ScriptableObject
{
    public LevelData[] levels;

    private static LevelCatalog _instance;

    public static LevelCatalog Instance =>
        _instance != null ? _instance : _instance = Resources.Load<LevelCatalog>("LevelCatalog");

    // Index of the level picked in the menu. The first level when GameScene is started directly from the editor.
    public static int SelectedIndex { get; set; }

    public static LevelData Selected => Instance.levels[SelectedIndex];
    public static bool HasNext => SelectedIndex + 1 < Instance.levels.Length;
}
