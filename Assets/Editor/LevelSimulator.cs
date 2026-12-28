using System.Linq;
using System.Text;
using AnimalMatching.Core;
using UnityEditor;
using UnityEngine;

// Lets a bot play the levels many times, to see how hard they are and how to set the star scores.
public static class LevelSimulator
{
    private const int GameCount = 150;

    [MenuItem("AnimalMatching/Simulate Levels")]
    private static void Run() => Debug.Log(Report(GameCount));

    // The bot picks the best move with a chance of skill, and a random one otherwise.
    public static string Report(int gameCount, double skill = 0.6, int first = 0, int count = int.MaxValue)
    {
        var colors = Resources.LoadAll<Item>("Items/Ordinary/").Where(item => item.type == "Ordinary")
                              .OrderBy(item => item.key, System.StringComparer.Ordinal).Select(item => item.key).ToList();
        var report = new StringBuilder("Level: win rate | moves left in won games | score 25% / 50% / 75%\n");
        var levels = LevelCatalog.Instance.levels;

        for (var index = first; index < levels.Length && index - first < count; index++)
        {
            var results = Enumerable.Range(0, gameCount)
                                    .Select(seed => Play(levels[index], seed, skill, item => colors.IndexOf(item.key))).ToList();
            var won = results.Where(result => result.IsWon).ToList();

            report.Append($"{levels[index].name}: {100 * won.Count / gameCount}%");

            if (won.Count > 0)
            {
                var scores = won.Select(result => result.Score).OrderBy(score => score).ToList();
                report.Append($" | {won.Average(result => result.MovesLeft):0.0}");
                report.Append($" | {scores[scores.Count / 4]} / {scores[scores.Count / 2]} / {scores[scores.Count * 3 / 4]}");
            }

            report.AppendLine();
        }

        return report.ToString();
    }

    private static (bool IsWon, int MovesLeft, int Score) Play(LevelData level, int seed, double skill, System.Func<Item, int> colorOf)
    {
        var random = new System.Random(seed);
        var session = level.CreateSession(random, colorOf);
        var board = session.Board;

        while (!session.IsWon && !session.IsLost)
        {
            if (!board.HasMove()) board.Shuffle();

            Move move;

            if (random.NextDouble() < skill)
            {
                move = session.FindBestMove().Value;
            }
            else
            {
                var moves = board.Moves().ToList();
                move = moves[random.Next(moves.Count)];
            }

            session.UseMove();
            Resolve(session, move.IsTap ? board.Detonate(move.A) : board.Swap(move.A, move.B));
        }

        var movesLeft = session.MovesLeft;

        if (session.IsWon)
        {
            // The same bonus as at the end of a real level.
            board.ConvertRandom(Enumerable.Range(0, movesLeft).Select(_ => board.RandomRocket()));
            for (var step = board.DetonateAll(); step != null; step = board.DetonateAll()) Resolve(session, step);
        }

        return (session.IsWon, movesLeft, session.Score);
    }

    private static void Resolve(LevelSession session, ClearStep step)
    {
        for (; step != null; step = session.Board.ResolveCascade())
        {
            session.Apply(step);
            session.Board.Fall();
        }
    }
}
