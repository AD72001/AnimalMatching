using System.Collections.Generic;
using UnityEngine;

namespace AnimalMatching.Core
{
    public enum PieceKind
    {
        Normal,
        RocketH, // clears its row.
        RocketV, // clears its column.
        Bomb,    // clears the 3x3 area around it.
        Rainbow, // clears every piece of one color. Has no color itself.
        Fish,    // clears the cells next to it, then swims to a cell that helps the objectives.
    }

    // An animal on the board. Color is the index of the animal, NoColor for the rainbow piece.
    public sealed class Piece
    {
        public const int NoColor = -1;

        public int Color;
        public PieceKind Kind;

        public Piece(int color, PieceKind kind = PieceKind.Normal)
        {
            Color = kind == PieceKind.Rainbow ? NoColor : color;
            Kind = kind;
        }

        public bool IsSpecial => Kind != PieceKind.Normal;
    }

    public sealed class Cell
    {
        public bool IsHole; // not a part of the board.
        public int Crate;   // hits left until the crate breaks. A crate takes the place of a piece.
        public int Grass;   // times a piece must be cleared here until the grass is gone.
        public Piece Piece;

        public bool CanHoldPiece => !IsHole && Crate == 0;
    }

    // ---- What happened during a step, in the order the view has to show it. Delays are in seconds. ----

    public struct ClearedPiece
    {
        public Piece Piece;
        public Vector2Int Position;
        public float Delay;
        public int Score;
    }

    // A crate or a grass that was hit.
    public struct LayerHit
    {
        public Vector2Int Position;
        public int Remaining;
        public float Delay;
        public int Score;
    }

    // A power-up made by a match, and the cells of the match.
    public struct CreatedPiece
    {
        public Piece Piece;
        public Vector2Int Position;
        public List<Vector2Int> Sources;
    }

    // A normal piece that turned into a power-up.
    public struct Conversion
    {
        public Piece Piece;
        public Vector2Int Position;
        public float Delay;
    }

    public enum BlastShape { Row, Column, Area, Rainbow, Fish }

    public struct Blast
    {
        public BlastShape Shape;
        public Vector2Int Position;
        public int Radius;               // Area only.
        public List<Vector2Int> Targets; // Rainbow, and the one cell a Fish swims to.
        public float Delay;
    }

    public sealed class ClearStep
    {
        public readonly List<ClearedPiece> Cleared = new List<ClearedPiece>();
        public readonly List<LayerHit> Crates = new List<LayerHit>();
        public readonly List<LayerHit> Grass = new List<LayerHit>();
        public readonly List<CreatedPiece> Created = new List<CreatedPiece>();
        public readonly List<Conversion> Conversions = new List<Conversion>();
        public readonly List<Blast> Blasts = new List<Blast>();
        public int Score;
        public float Duration; // the largest delay.
    }

    // The way of a piece during a fall. A piece is at Path[i].Position at the tick Path[i].Tick.
    public sealed class Fall
    {
        public Piece Piece;
        public bool IsNew;
        public readonly List<(int Tick, Vector2Int Position)> Path = new List<(int, Vector2Int)>();
    }

    // Something the player can do. A tap (A == B) detonates a power-up without swapping it.
    public struct Move
    {
        public Vector2Int A, B;
        public int Value; // how good the move is, only useful to compare moves.

        public bool IsTap => A == B;
    }
}
