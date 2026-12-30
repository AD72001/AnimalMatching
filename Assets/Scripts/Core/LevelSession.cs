using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AnimalMatching.Core
{
    public enum ObjectiveType
    {
        Score,   // reach a score.
        Collect, // clear an amount of one animal.
        Grass,   // remove all layers of grass.
        Crate,   // break crates.
    }

    public sealed class Objective
    {
        public readonly ObjectiveType Type;
        public readonly int Color; // Collect only.
        public readonly int Target;

        public int Current { get; private set; }
        public int Remaining => Mathf.Max(0, Target - Current);
        public bool IsDone => Current >= Target;

        public Objective(ObjectiveType type, int target, int color = Piece.NoColor)
        {
            Type = type;
            Target = target;
            Color = color;
        }

        public void Apply(ClearStep step)
        {
            switch (Type)
            {
                case ObjectiveType.Score: Current += step.Score; break;
                case ObjectiveType.Collect: Current += step.Cleared.Count(cleared => cleared.Piece.Color == Color); break;
                case ObjectiveType.Grass: Current += step.Grass.Count; break;
                case ObjectiveType.Crate: Current += step.Crates.Count(hit => hit.Remaining == 0); break;
            }
        }
    }

    // One try of a level: the board, the moves left, the score and the objectives.
    public sealed class LevelSession
    {
        public readonly BoardModel Board;
        public readonly IReadOnlyList<Objective> Objectives;

        public int MovesLeft { get; private set; }
        public int Score { get; private set; }

        public bool IsWon => Objectives.All(objective => objective.IsDone);
        public bool IsLost => !IsWon && MovesLeft <= 0;

        public LevelSession(BoardModel board, int moves, IReadOnlyList<Objective> objectives)
        {
            Board = board;
            MovesLeft = moves;
            Objectives = objectives;
            Board.FishValue = FishValue;
        }

        public void UseMove() => MovesLeft--;

        public void AddMoves(int amount) => MovesLeft += amount;

        public void Apply(ClearStep step)
        {
            Score += step.Score;
            foreach (var objective in Objectives) objective.Apply(step);
        }

        // The most useful move for the objectives, null if there is none.
        public Move? FindBestMove()
        {
            Move? best = null;
            var bestValue = int.MinValue;

            foreach (var move in Board.Moves())
            {
                var value = move.Value + ObjectiveValue(move);
                if (value <= bestValue) continue;

                best = move;
                bestValue = value;
            }

            return best;
        }

        // The fish go to the cells that help the objectives most.
        private int FishValue(Vector2Int p)
        {
            var cell = Board[p];
            var isSpecial = cell.Piece != null && cell.Piece.IsSpecial;
            var value = isSpecial ? -1 : 0; // leave the power-ups to the player.

            foreach (var objective in Objectives)
            {
                if (objective.IsDone) continue;

                switch (objective.Type)
                {
                    case ObjectiveType.Collect:
                        if (!isSpecial && cell.Piece != null && cell.Piece.Color == objective.Color) value += 1;
                        break;
                    // Harder to reach than an animal.
                    case ObjectiveType.Grass:
                        if (cell.Grass > 0) value += 2;
                        break;
                    case ObjectiveType.Crate:
                        if (cell.Crate > 0) value += 2;
                        break;
                }
            }

            return value;
        }

        private int ObjectiveValue(Move move)
        {
            var value = 0;

            foreach (var objective in Objectives)
            {
                if (objective.IsDone) continue;

                switch (objective.Type)
                {
                    case ObjectiveType.Collect:
                        if (Board[move.A].Piece.Color == objective.Color || Board[move.B].Piece.Color == objective.Color) value += 60;
                        break;
                    case ObjectiveType.Grass:
                        value += 40 * Around(move).Count(p => Board[p].Grass > 0);
                        break;
                    case ObjectiveType.Crate:
                        value += 40 * Around(move).Count(p => Board[p].Crate > 0);
                        break;
                }
            }

            return value;
        }

        private IEnumerable<Vector2Int> Around(Move move)
        {
            foreach (var p in new[] { move.A, move.B })
                for (var y = -1; y <= 1; y++)
                    for (var x = -1; x <= 1; x++)
                        if (Board.Contains(p + new Vector2Int(x, y))) yield return p + new Vector2Int(x, y);
        }
    }
}
