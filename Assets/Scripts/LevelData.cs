using System;
using System.Linq;
using AnimalMatching.Core;
using UnityEngine;

// Settings of a level. To add a level: create one of these, then add it to Resources/LevelCatalog.
[CreateAssetMenu(menuName = "AnimalMatching/Level")]
public sealed class LevelData : ScriptableObject
{
    [Serializable]
    public struct ObjectiveData
    {
        public ObjectiveType type;
        [Min(0), Tooltip("Leave 0 for Grass and Crate to require all of them.")] public int amount;
        [Tooltip("Only for Collect.")] public Item animal;
    }

    [Header("Board size, when there is no layout")]
    [Min(3)] public int width = 7;
    [Min(3)] public int height = 7;

    [Header("Layout, one string per row")]
    [Tooltip(". normal   _ hole   g grass   G thick grass   c crate   C reinforced crate")]
    public string[] layout = new string[0];

    [Header("Rules")]
    [Range(3, 6)] public int colorCount = 4;
    [Min(1)] public int moves = 20;
    public ObjectiveData[] objectives = new ObjectiveData[0];
    [Tooltip("Score for 1, 2 and 3 stars. Finishing a level always gives at least 1.")]
    public int[] starScores = { 1000, 2000, 3000 };

    [Header("Shown at the start of the level")]
    [TextArea] public string tip;

    public string[] Layout => layout.Length > 0 ? layout : BoardModel.EmptyLayout(width, height);

    public LevelSession CreateSession(System.Random random, Func<Item, int> colorOf)
    {
        var board = new BoardModel(Layout, colorCount, random);
        var goals = objectives.Select(objective => new Objective(
            objective.type,
            objective.amount > 0 ? objective.amount : CountInLayout(objective.type),
            objective.type == ObjectiveType.Collect ? colorOf(objective.animal) : Piece.NoColor)).ToList();

        return new LevelSession(board, moves, goals);
    }

    private int CountInLayout(ObjectiveType type)
    {
        var symbols = string.Concat(Layout);

        switch (type)
        {
            case ObjectiveType.Grass: return symbols.Count(c => c == 'g') + 2 * symbols.Count(c => c == 'G');
            case ObjectiveType.Crate: return symbols.Count(c => c == 'c' || c == 'C');
            default: return 0;
        }
    }

    public int StarsFor(int score) => Mathf.Max(1, starScores.Count(target => score >= target));
}
