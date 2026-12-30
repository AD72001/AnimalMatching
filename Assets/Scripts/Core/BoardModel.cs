using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AnimalMatching.Core
{
    // The rules of the board, without anything visual, so they can be tested and simulated.
    // (0, 0) is the top left cell and y grows downwards.
    public sealed class BoardModel
    {
        // Points, before the cascade multiplier.
        public int PieceScore = 20;
        public int RocketScore = 80;
        public int BombScore = 100;
        public int RainbowScore = 150;
        public int FishScore = 60;
        public int CrateScore = 50;
        public int GrassScore = 30;

        private const float RocketCellDelay = 0.035f;
        private const float BombDelay = 0.06f;
        public const float FishTime = 0.6f; // how long a fish swims.

        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down
        };

        private readonly Cell[,] _cells;
        private readonly int _colorCount;
        private readonly System.Random _random;

        public int Width { get; }
        public int Height { get; }

        // Multiplies the score. 1 for the player's move, and one more for each match caused by falling pieces.
        public int Cascade { get; private set; }

        // How much a hit on a cell helps, so the fish know where to go. Set by the level.
        public Func<Vector2Int, int> FishValue { get; set; } = _ => 0;

        public Cell this[int x, int y] => _cells[x, y];
        public Cell this[Vector2Int p] => _cells[p.x, p.y];

        /*
        Layout has one string per row, one character per cell:
            .  normal cell          _  hole
            g  grass                G  thick grass (2 layers)
            c  crate                C  reinforced crate (2 hits)
        */
        public BoardModel(IReadOnlyList<string> layout, int colorCount, System.Random random)
        {
            if (colorCount < 3) throw new ArgumentException("A board needs at least 3 colors.", nameof(colorCount));

            Height = layout.Count;
            Width = layout.Max(row => row.Length);
            _colorCount = colorCount;
            _random = random;
            _cells = new Cell[Width, Height];

            foreach (var p in Positions())
            {
                var symbol = p.x < layout[p.y].Length ? layout[p.y][p.x] : '_';
                _cells[p.x, p.y] = CreateCell(symbol);
            }

            Fill();
        }

        public static string[] EmptyLayout(int width, int height) =>
            Enumerable.Repeat(new string('.', width), height).ToArray();

        private static Cell CreateCell(char symbol)
        {
            switch (symbol)
            {
                case '.': return new Cell();
                case '_': return new Cell { IsHole = true };
                case 'g': return new Cell { Grass = 1 };
                case 'G': return new Cell { Grass = 2 };
                case 'c': return new Cell { Crate = 1 };
                case 'C': return new Cell { Crate = 2 };
                default: throw new ArgumentException($"Unknown layout symbol '{symbol}'.");
            }
        }

        public IEnumerable<Vector2Int> Positions()
        {
            for (var y = 0; y < Height; y++)
                for (var x = 0; x < Width; x++)
                    yield return new Vector2Int(x, y);
        }

        public IEnumerable<Vector2Int> PositionsInRandomOrder() => Positions().OrderBy(_ => _random.Next());

        public bool Contains(Vector2Int p) => p.x >= 0 && p.y >= 0 && p.x < Width && p.y < Height;

        private Piece PieceAt(int x, int y) => Contains(new Vector2Int(x, y)) ? _cells[x, y].Piece : null;

        private int ColorAt(int x, int y) => PieceAt(x, y)?.Color ?? Piece.NoColor;

        // ---------------------------------------------------------------- Filling and shuffling

        // Fills the board with random pieces: no match yet, and at least one possible move.
        private void Fill()
        {
            for (var attempt = 0; attempt < 500; attempt++)
            {
                foreach (var p in Positions())
                {
                    if (!this[p].CanHoldPiece) continue;

                    this[p].Piece = null;

                    var colors = Enumerable.Range(0, _colorCount).Where(color => !MakesMatch(p, color)).ToList();
                    this[p].Piece = new Piece(colors[_random.Next(colors.Count)]);
                }

                if (HasMove()) return;
            }
        }

        // Only looks at the cells that are filled before p: 2 to the left, 2 to the top.
        private bool MakesMatch(Vector2Int p, int color) =>
            (ColorAt(p.x - 1, p.y) == color && ColorAt(p.x - 2, p.y) == color) ||
            (ColorAt(p.x, p.y - 1) == color && ColorAt(p.x, p.y - 2) == color) ||
            (ColorAt(p.x - 1, p.y) == color && ColorAt(p.x, p.y - 1) == color && ColorAt(p.x - 1, p.y - 1) == color);

        // Moves the normal pieces to random places until there is no match and a possible move. Power-ups stay.
        public void Shuffle()
        {
            var places = Positions().Where(p => this[p].Piece != null && !this[p].Piece.IsSpecial).ToList();
            var pieces = places.Select(p => this[p].Piece).ToList();

            for (var attempt = 0; attempt < 500; attempt++)
            {
                for (var i = pieces.Count - 1; i > 0; i--)
                {
                    var j = _random.Next(i + 1);
                    (pieces[i], pieces[j]) = (pieces[j], pieces[i]);
                }

                // The pieces at hand may not have any solution, so start to recolor them after some time.
                if (attempt >= 200)
                {
                    foreach (var piece in pieces) piece.Color = _random.Next(_colorCount);
                }

                for (var i = 0; i < places.Count; i++) this[places[i]].Piece = pieces[i];

                if (!HasMatch() && HasMove()) return;
            }
        }

        // ---------------------------------------------------------------- Moves

        public bool CanSwap(Vector2Int a, Vector2Int b) =>
            Contains(a) && Contains(b) && (a - b).sqrMagnitude == 1 && this[a].Piece != null && this[b].Piece != null;

        private void SwapPieces(Vector2Int a, Vector2Int b) =>
            (this[a].Piece, this[b].Piece) = (this[b].Piece, this[a].Piece);

        // Swaps the pieces and returns the first step, or returns null and changes nothing if the swap does nothing.
        // The player moves the piece from a to b.
        public ClearStep Swap(Vector2Int a, Vector2Int b)
        {
            if (!CanSwap(a, b)) return null;

            Cascade = 1;
            SwapPieces(a, b);

            var step = IsCombo(this[a].Piece, this[b].Piece) ? ResolveCombo(a, b) : ResolveMatches(b, a);

            if (step == null) SwapPieces(a, b);

            return step;
        }

        // Two power-ups, or the rainbow piece with anything.
        private static bool IsCombo(Piece p, Piece q) =>
            p.Kind == PieceKind.Rainbow || q.Kind == PieceKind.Rainbow || (p.IsSpecial && q.IsSpecial);

        // Detonates a power-up where it is.
        public ClearStep Detonate(Vector2Int p)
        {
            if (!Contains(p) || this[p].Piece == null || !this[p].Piece.IsSpecial) return null;

            return HitOne(p);
        }

        // Hits a single cell, for the hammer booster.
        public ClearStep Smash(Vector2Int p)
        {
            if (!Contains(p) || this[p].IsHole || (this[p].Piece == null && this[p].Crate == 0)) return null;

            return HitOne(p);
        }

        private ClearStep HitOne(Vector2Int p) => HitAll(new[] { p }, 0);

        // The cells where a fish helps most, random ones if every cell is the same.
        public List<Vector2Int> FindFishTargets(int count) =>
            PositionsInRandomOrder().Where(p => this[p].Piece != null || this[p].Crate > 0)
                                    .OrderByDescending(FishValue).Take(count).ToList();

        // Hits these cells one after another, but nothing falls in between. Used by the fish booster.
        public ClearStep HitAll(IReadOnlyList<Vector2Int> cells, float interval)
        {
            Cascade = 1;

            var resolver = new Resolver(this);
            for (var i = 0; i < cells.Count; i++) resolver.Hit(cells[i], i * interval);
            return resolver.Finish();
        }

        // For the free swap booster. Two animals of the same kind would only waste it.
        public bool CanFreeSwap(Vector2Int a, Vector2Int b) =>
            CanSwap(a, b) && (this[a].Piece.IsSpecial || this[b].Piece.IsSpecial || this[a].Piece.Color != this[b].Piece.Color);

        // Swaps the pieces even if that does nothing. In that case they stay swapped and the result is null.
        public ClearStep FreeSwap(Vector2Int a, Vector2Int b)
        {
            var step = Swap(a, b);

            if (step == null && CanSwap(a, b)) SwapPieces(a, b);

            return step;
        }

        public bool CanEnchant(Vector2Int p) => Contains(p) && this[p].Piece != null && !this[p].Piece.IsSpecial;

        // Turns an animal into the rainbow piece, for the wand booster.
        public Conversion Enchant(Vector2Int p)
        {
            Convert(this[p].Piece, PieceKind.Rainbow);
            return new Conversion { Piece = this[p].Piece, Position = p };
        }

        // Detonates every power-up at once, null if there is none. Used for the bonus at the end of a level.
        public ClearStep DetonateAll()
        {
            var specials = Positions().Where(p => this[p].Piece != null && this[p].Piece.IsSpecial).ToList();
            return specials.Count == 0 ? null : HitAll(specials, 0.07f);
        }

        // Turns random normal pieces into power-ups.
        public List<Conversion> ConvertRandom(IEnumerable<PieceKind> kinds, float interval = 0.08f)
        {
            var places = Positions().Where(p => this[p].Piece != null && !this[p].Piece.IsSpecial).ToList();
            var result = new List<Conversion>();

            foreach (var kind in kinds)
            {
                if (places.Count == 0) break;

                var index = _random.Next(places.Count);
                var p = places[index];
                places.RemoveAt(index);

                Convert(this[p].Piece, kind);
                result.Add(new Conversion { Piece = this[p].Piece, Position = p, Delay = result.Count * interval });
            }

            return result;
        }

        private static void Convert(Piece piece, PieceKind kind)
        {
            piece.Kind = kind;
            if (kind == PieceKind.Rainbow) piece.Color = Piece.NoColor;
        }

        public PieceKind RandomRocket() => _random.Next(2) == 0 ? PieceKind.RocketH : PieceKind.RocketV;

        // ---------------------------------------------------------------- Finding moves

        public bool HasMove() => Moves().Any();

        // Every move that does something.
        public IEnumerable<Move> Moves()
        {
            foreach (var p in Positions())
            {
                if (this[p].Piece == null) continue;

                foreach (var direction in new[] { Vector2Int.right, Vector2Int.up }) // up is y + 1, the cell below.
                {
                    var value = SwapValue(p, p + direction);
                    if (value > 0) yield return new Move { A = p, B = p + direction, Value = value };
                }

                if (this[p].Piece.IsSpecial) yield return new Move { A = p, B = p, Value = 50 };
            }
        }

        private int SwapValue(Vector2Int a, Vector2Int b)
        {
            if (!CanSwap(a, b)) return 0;

            var p = this[a].Piece;
            var q = this[b].Piece;

            if (IsCombo(p, q)) return p.IsSpecial && q.IsSpecial ? 900 : 600;
            if (p.Color == q.Color) return 0;

            SwapPieces(a, b);
            var value = MatchValue(a) + MatchValue(b);
            SwapPieces(a, b);

            return value;
        }

        // How good the match through this cell is, 0 if there is none.
        private int MatchValue(Vector2Int p)
        {
            var horizontal = 1 + CountSame(p, Vector2Int.left) + CountSame(p, Vector2Int.right);
            var vertical = 1 + CountSame(p, Vector2Int.up) + CountSame(p, Vector2Int.down);

            if (horizontal >= 5 || vertical >= 5) return 500;
            if (horizontal >= 3 && vertical >= 3) return 350;
            if (horizontal == 4 || vertical == 4) return 250;
            if (IsInSquare(p)) return 180;
            return horizontal == 3 || vertical == 3 ? 100 : 0;
        }

        private bool IsInSquare(Vector2Int p) =>
            IsSquare(p) || IsSquare(p + Vector2Int.left) || IsSquare(p - Vector2Int.up) || IsSquare(p - Vector2Int.one);

        // True if this cell is the top left of 2x2 pieces with the same color.
        private bool IsSquare(Vector2Int p)
        {
            var color = ColorAt(p.x, p.y);

            return color != Piece.NoColor && ColorAt(p.x + 1, p.y) == color &&
                   ColorAt(p.x, p.y + 1) == color && ColorAt(p.x + 1, p.y + 1) == color;
        }

        private int CountSame(Vector2Int p, Vector2Int direction)
        {
            var color = this[p].Piece.Color;
            var count = 0;

            if (color == Piece.NoColor) return 0;

            for (var q = p + direction; ColorAt(q.x, q.y) == color; q += direction) count++;

            return count;
        }

        // ---------------------------------------------------------------- Matches

        private sealed class Run
        {
            public int Color;
            public bool IsHorizontal;
            public bool IsSquare; // 2x2 instead of a line.
            public List<Vector2Int> Cells;
        }

        public bool HasMatch() => FindRuns().Count > 0;

        // Every line of three or more pieces with the same color, and every 2x2 square.
        private List<Run> FindRuns()
        {
            var runs = new List<Run>();

            foreach (var p in Positions())
            {
                if (ColorAt(p.x, p.y) == Piece.NoColor) continue;

                AddRun(runs, p, Vector2Int.right);
                AddRun(runs, p, Vector2Int.up);

                if (IsSquare(p))
                {
                    runs.Add(new Run
                    {
                        Color = ColorAt(p.x, p.y),
                        IsSquare = true,
                        Cells = new List<Vector2Int> { p, p + Vector2Int.right, p + Vector2Int.up, p + Vector2Int.one }
                    });
                }
            }

            return runs;
        }

        private void AddRun(List<Run> runs, Vector2Int start, Vector2Int direction)
        {
            var color = ColorAt(start.x, start.y);
            var before = start - direction;

            if (ColorAt(before.x, before.y) == color) return; // not the start of the line.

            var length = 1 + CountSame(start, direction);
            if (length < 3) return;

            runs.Add(new Run
            {
                Color = color,
                IsHorizontal = direction == Vector2Int.right,
                Cells = Enumerable.Range(0, length).Select(i => start + direction * i).ToList()
            });
        }

        // Runs that share a cell are one group: L, T and cross shapes, or a square with a line.
        private static List<List<Run>> GroupRuns(List<Run> runs)
        {
            var groups = new List<List<Run>>();

            foreach (var run in runs)
            {
                var touching = groups.Where(group =>
                    group.Any(other => other.Color == run.Color && other.Cells.Intersect(run.Cells).Any())).ToList();

                var merged = new List<Run> { run };

                foreach (var group in touching)
                {
                    merged.AddRange(group);
                    groups.Remove(group);
                }

                groups.Add(merged);
            }

            return groups;
        }

        // Clears the matches caused by falling pieces, null if there is none.
        public ClearStep ResolveCascade()
        {
            Cascade++;
            return ResolveMatches();
        }

        // Clears every match on the board, null if there is none.
        // Power-ups are created on one of the preferred cells if it is a part of the match.
        private ClearStep ResolveMatches(params Vector2Int[] preferred)
        {
            var groups = GroupRuns(FindRuns());
            if (groups.Count == 0) return null;

            var resolver = new Resolver(this);
            var created = new List<CreatedPiece>();

            foreach (var group in groups)
            {
                var cells = group.SelectMany(run => run.Cells).Distinct().ToList();

                if (TryGetReward(group, out var kind))
                {
                    created.Add(new CreatedPiece
                    {
                        Piece = new Piece(group[0].Color, kind),
                        Position = RewardPosition(group, cells, preferred),
                        Sources = cells
                    });
                }

                foreach (var cell in cells) resolver.HitByMatch(cell);
            }

            return resolver.Finish(created);
        }

        private static bool TryGetReward(List<Run> group, out PieceKind kind)
        {
            var lines = group.Where(run => !run.IsSquare).OrderByDescending(run => run.Cells.Count).ToList();
            var length = lines.Count > 0 ? lines[0].Cells.Count : 0;

            if (length >= 5) kind = PieceKind.Rainbow;
            else if (lines.Any(run => run.IsHorizontal) && lines.Any(run => !run.IsHorizontal)) kind = PieceKind.Bomb;
            else if (length == 4) kind = lines[0].IsHorizontal ? PieceKind.RocketV : PieceKind.RocketH;
            else if (lines.Count < group.Count) kind = PieceKind.Fish;
            else kind = PieceKind.Normal;

            return kind != PieceKind.Normal;
        }

        private static Vector2Int RewardPosition(List<Run> group, List<Vector2Int> cells, Vector2Int[] preferred)
        {
            foreach (var p in preferred)
            {
                if (cells.Contains(p)) return p;
            }

            // The crossing of the lines, otherwise the middle of the longest line.
            var longest = group.OrderByDescending(run => run.Cells.Count).First();

            foreach (var p in longest.Cells)
            {
                if (group.Count(run => run.Cells.Contains(p)) > 1) return p;
            }

            return longest.Cells[longest.Cells.Count / 2];
        }

        // ---------------------------------------------------------------- Combos

        // The piece that the player moved is on b.
        private ClearStep ResolveCombo(Vector2Int a, Vector2Int b)
        {
            var moved = this[b].Piece;
            var other = this[a].Piece;
            var resolver = new Resolver(this);

            if (moved.Kind == PieceKind.Rainbow && other.Kind == PieceKind.Rainbow)
            {
                resolver.Consume(a);
                resolver.Consume(b);
                resolver.HitBoard(b);
            }
            else if (moved.Kind == PieceKind.Rainbow || other.Kind == PieceKind.Rainbow)
            {
                var rainbowPosition = moved.Kind == PieceKind.Rainbow ? b : a;
                var partner = moved.Kind == PieceKind.Rainbow ? other : moved;

                resolver.Consume(rainbowPosition);

                if (partner.IsSpecial) resolver.ConvertColor(rainbowPosition, partner);
                else resolver.HitColor(rainbowPosition, partner.Color, 0);
            }
            else if (moved.Kind == PieceKind.Fish || other.Kind == PieceKind.Fish)
            {
                resolver.Consume(a);
                resolver.Consume(b);
                resolver.HitNeighbors(b, 0);

                // Two fish call a third one, otherwise the fish takes the other power-up along.
                if (moved.Kind == other.Kind)
                {
                    for (var i = 0; i < 3; i++) resolver.LaunchFish(b, PieceKind.Normal, i * 0.1f);
                }
                else
                {
                    resolver.LaunchFish(b, moved.Kind == PieceKind.Fish ? other.Kind : moved.Kind, 0);
                }
            }
            else
            {
                var bombs = (moved.Kind == PieceKind.Bomb ? 1 : 0) + (other.Kind == PieceKind.Bomb ? 1 : 0);

                resolver.Consume(a);
                resolver.Consume(b);

                if (bombs == 2)
                {
                    resolver.HitArea(b, 2, 0);
                }
                else
                {
                    // Two rockets make a cross, a rocket and a bomb make a cross that is three cells wide.
                    for (var offset = -bombs; offset <= bombs; offset++)
                    {
                        resolver.HitRow(b + new Vector2Int(0, offset), 0);
                        resolver.HitColumn(b + new Vector2Int(offset, 0), 0);
                    }
                }
            }

            return resolver.Finish();
        }

        // Collects everything that is cleared in one step, and triggers the power-ups that are hit.
        private sealed class Resolver
        {
            private readonly BoardModel _board;
            private readonly ClearStep _step = new ClearStep();
            private readonly HashSet<Vector2Int> _hitCrates = new HashSet<Vector2Int>();
            private readonly HashSet<Vector2Int> _hitGrass = new HashSet<Vector2Int>();
            private readonly Queue<(Piece Piece, Vector2Int Position, float Delay)> _triggered =
                new Queue<(Piece, Vector2Int, float)>();
            private readonly Queue<(Vector2Int From, PieceKind Cargo, float Delay)> _fish =
                new Queue<(Vector2Int, PieceKind, float)>();

            public Resolver(BoardModel board) => _board = board;

            public ClearStep Finish(List<CreatedPiece> created = null)
            {
                while (_triggered.Count > 0 || _fish.Count > 0)
                {
                    // The fish choose last, so they don't go to a cell that is hit by something else anyway.
                    if (_triggered.Count > 0)
                    {
                        var (piece, position, delay) = _triggered.Dequeue();
                        Trigger(piece, position, delay);
                    }
                    else
                    {
                        var (from, cargo, delay) = _fish.Dequeue();
                        Swim(from, cargo, delay);
                    }
                }

                if (created != null)
                {
                    foreach (var item in created)
                    {
                        _board[item.Position].Piece = item.Piece;
                        _step.Created.Add(item);
                        _step.Score += _board.ScoreOf(item.Piece.Kind);
                    }
                }

                return _step;
            }

            private void Trigger(Piece piece, Vector2Int p, float delay)
            {
                switch (piece.Kind)
                {
                    case PieceKind.RocketH: HitRow(p, delay); break;
                    case PieceKind.RocketV: HitColumn(p, delay); break;
                    case PieceKind.Bomb: HitArea(p, 1, delay + BombDelay); break;
                    case PieceKind.Rainbow: HitColor(p, _board.MostCommonColor(), delay); break;
                    case PieceKind.Fish:
                        HitNeighbors(p, delay);
                        LaunchFish(p, PieceKind.Normal, delay);
                        break;
                }
            }

            public void HitNeighbors(Vector2Int p, float delay)
            {
                foreach (var direction in Directions) Hit(p + direction, delay);
            }

            // The cargo is a power-up that goes off where the fish arrives, Normal if there is none.
            public void LaunchFish(Vector2Int from, PieceKind cargo, float delay) => _fish.Enqueue((from, cargo, delay));

            private void Swim(Vector2Int from, PieceKind cargo, float delay)
            {
                // A crate can't be hit twice in one step.
                var targets = _board.FindFishTargets(int.MaxValue).Where(p => !_hitCrates.Contains(p)).Take(1).ToList();
                if (targets.Count == 0) return;

                var target = targets[0];
                var arrival = delay + FishTime;

                _step.Blasts.Add(new Blast { Shape = BlastShape.Fish, Position = from, Targets = targets, Delay = delay });

                switch (cargo)
                {
                    case PieceKind.RocketH: HitRow(target, arrival); break;
                    case PieceKind.RocketV: HitColumn(target, arrival); break;
                    case PieceKind.Bomb: HitArea(target, 1, arrival); break;
                    default: Hit(target, arrival); break;
                }
            }

            // Hits whatever is in the cell. Crates and grass lose at most one layer per step.
            public void Hit(Vector2Int p, float delay)
            {
                if (!_board.Contains(p) || _board[p].IsHole) return;

                if (_board[p].Crate > 0 || _hitCrates.Contains(p))
                {
                    HitCrate(p, delay);
                    return;
                }

                HitGrass(p, delay);

                var piece = _board[p].Piece;
                if (piece == null) return;

                Clear(piece, p, delay);
                if (piece.IsSpecial) _triggered.Enqueue((piece, p, delay));
            }

            // Matches also hit the crates next to them.
            public void HitByMatch(Vector2Int p)
            {
                Hit(p, 0);

                foreach (var direction in Directions)
                {
                    var next = p + direction;
                    if (_board.Contains(next) && _board[next].Crate > 0) HitCrate(next, 0);
                }
            }

            // Removes a power-up that is used by a combo, without triggering it.
            public void Consume(Vector2Int p)
            {
                HitGrass(p, 0);
                Clear(_board[p].Piece, p, 0);
            }

            private void Clear(Piece piece, Vector2Int p, float delay)
            {
                var score = _board.ScoreOf(piece.Kind) * _board.Cascade;

                _board[p].Piece = null;
                _step.Cleared.Add(new ClearedPiece { Piece = piece, Position = p, Delay = delay, Score = score });
                Count(score, delay);
            }

            private void HitCrate(Vector2Int p, float delay)
            {
                if (!_hitCrates.Add(p)) return;

                var remaining = --_board[p].Crate;
                _step.Crates.Add(new LayerHit { Position = p, Remaining = remaining, Delay = delay, Score = _board.CrateScore });
                Count(_board.CrateScore, delay);
            }

            private void HitGrass(Vector2Int p, float delay)
            {
                if (_board[p].Grass == 0 || !_hitGrass.Add(p)) return;

                var remaining = --_board[p].Grass;
                _step.Grass.Add(new LayerHit { Position = p, Remaining = remaining, Delay = delay, Score = _board.GrassScore });
                Count(_board.GrassScore, delay);
            }

            private void Count(int score, float delay)
            {
                _step.Score += score;
                _step.Duration = Mathf.Max(_step.Duration, delay);
            }

            public void HitRow(Vector2Int p, float delay)
            {
                if (p.y < 0 || p.y >= _board.Height) return;

                _step.Blasts.Add(new Blast { Shape = BlastShape.Row, Position = p, Delay = delay });

                for (var x = 0; x < _board.Width; x++)
                    Hit(new Vector2Int(x, p.y), delay + Mathf.Abs(x - p.x) * RocketCellDelay);
            }

            public void HitColumn(Vector2Int p, float delay)
            {
                if (p.x < 0 || p.x >= _board.Width) return;

                _step.Blasts.Add(new Blast { Shape = BlastShape.Column, Position = p, Delay = delay });

                for (var y = 0; y < _board.Height; y++)
                    Hit(new Vector2Int(p.x, y), delay + Mathf.Abs(y - p.y) * RocketCellDelay);
            }

            public void HitArea(Vector2Int p, int radius, float delay)
            {
                _step.Blasts.Add(new Blast { Shape = BlastShape.Area, Position = p, Radius = radius, Delay = delay });

                for (var y = -radius; y <= radius; y++)
                    for (var x = -radius; x <= radius; x++)
                        Hit(p + new Vector2Int(x, y), delay + Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) * 0.03f);
            }

            public void HitBoard(Vector2Int center)
            {
                _step.Blasts.Add(new Blast
                {
                    Shape = BlastShape.Area, Position = center, Radius = Mathf.Max(_board.Width, _board.Height)
                });

                foreach (var p in _board.Positions()) Hit(p, 0.1f + Vector2Int.Distance(p, center) * 0.06f);
            }

            public void HitColor(Vector2Int from, int color, float delay)
            {
                var targets = _board.PositionsOfColor(color);

                _step.Blasts.Add(new Blast
                {
                    Shape = BlastShape.Rainbow, Position = from, Targets = targets, Delay = delay
                });

                foreach (var p in targets) Hit(p, delay + 0.35f);
            }

            // Turns every piece with the partner's color into the partner's kind, then detonates them one by one.
            public void ConvertColor(Vector2Int from, Piece partner)
            {
                var targets = _board.PositionsOfColor(partner.Color);
                var isRocket = partner.Kind == PieceKind.RocketH || partner.Kind == PieceKind.RocketV;

                _step.Blasts.Add(new Blast { Shape = BlastShape.Rainbow, Position = from, Targets = targets });

                foreach (var p in targets)
                {
                    var piece = _board[p].Piece;
                    if (piece.IsSpecial) continue;

                    Convert(piece, isRocket ? _board.RandomRocket() : partner.Kind);
                    _step.Conversions.Add(new Conversion { Piece = piece, Position = p, Delay = 0.3f });
                }

                for (var i = 0; i < targets.Count; i++) Hit(targets[i], 0.7f + i * 0.06f);
            }
        }

        private int ScoreOf(PieceKind kind)
        {
            switch (kind)
            {
                case PieceKind.RocketH:
                case PieceKind.RocketV: return RocketScore;
                case PieceKind.Bomb: return BombScore;
                case PieceKind.Rainbow: return RainbowScore;
                case PieceKind.Fish: return FishScore;
                default: return PieceScore;
            }
        }

        private List<Vector2Int> PositionsOfColor(int color) =>
            Positions().Where(p => this[p].Piece != null && color != Piece.NoColor && this[p].Piece.Color == color).ToList();

        private int MostCommonColor()
        {
            var colors = Positions().Select(p => ColorAt(p.x, p.y)).Where(color => color != Piece.NoColor).ToList();

            return colors.Count == 0
                ? Piece.NoColor
                : colors.GroupBy(color => color).OrderByDescending(group => group.Count()).First().Key;
        }

        // ---------------------------------------------------------------- Falling

        // Lets the pieces fall into the empty cells, and new ones in from the top.
        // Cells that are covered by a crate are filled diagonally from the columns next to them.
        public List<Fall> Fall()
        {
            var falls = new Dictionary<Piece, Fall>();

            for (var tick = 1; tick < 500; tick++)
            {
                var moved = new HashSet<Piece>();

                // From the bottom up, so a whole column moves at the same time.
                for (var y = Height - 1; y >= 0; y--)
                    for (var x = 0; x < Width; x++)
                        FallStraight(new Vector2Int(x, y), tick, falls, moved);

                for (var y = Height - 1; y >= 0; y--)
                    for (var x = 0; x < Width; x++)
                        FallDiagonal(new Vector2Int(x, y), tick, falls, moved);

                if (moved.Count == 0) break;
            }

            return falls.Values.ToList();
        }

        private bool IsEmpty(Vector2Int p) => this[p].CanHoldPiece && this[p].Piece == null;

        private void FallStraight(Vector2Int p, int tick, Dictionary<Piece, Fall> falls, HashSet<Piece> moved)
        {
            if (!IsEmpty(p)) return;

            var above = p.y - 1;
            while (above >= 0 && _cells[p.x, above].IsHole) above--; // pieces fall through holes.

            if (above < 0)
            {
                var piece = new Piece(_random.Next(_colorCount));
                falls[piece] = new Fall { Piece = piece, IsNew = true };
                falls[piece].Path.Add((tick - 1, new Vector2Int(p.x, p.y - 1)));
                Place(piece, p, tick, falls, moved);
            }
            else
            {
                MovePiece(new Vector2Int(p.x, above), p, tick, falls, moved);
            }
        }

        private void FallDiagonal(Vector2Int p, int tick, Dictionary<Piece, Fall> falls, HashSet<Piece> moved)
        {
            if (p.y == 0 || !IsEmpty(p) || !IsCovered(p)) return;

            var side = (tick + p.x) % 2 == 0 ? 1 : -1;

            foreach (var x in new[] { p.x + side, p.x - side })
            {
                var from = new Vector2Int(x, p.y - 1);
                if (!Contains(from)) continue;

                // Pieces that can still fall straight have to do so.
                if (this[from].Piece != null && IsEmpty(new Vector2Int(x, p.y))) continue;

                if (MovePiece(from, p, tick, falls, moved)) return;
            }
        }

        // True if a crate keeps pieces from falling into this cell from above.
        private bool IsCovered(Vector2Int p)
        {
            for (var y = p.y - 1; y >= 0; y--)
            {
                if (_cells[p.x, y].Crate > 0) return true;
                if (_cells[p.x, y].Piece != null) return false;
            }

            return false;
        }

        private bool MovePiece(Vector2Int from, Vector2Int to, int tick, Dictionary<Piece, Fall> falls, HashSet<Piece> moved)
        {
            var piece = this[from].Piece;
            if (piece == null || moved.Contains(piece)) return false;

            if (!falls.TryGetValue(piece, out var fall))
            {
                fall = new Fall { Piece = piece };
                falls[piece] = fall;
            }

            // Stays where it is until it starts to move.
            if (fall.Path.Count == 0 || fall.Path[fall.Path.Count - 1].Tick < tick - 1) fall.Path.Add((tick - 1, from));

            this[from].Piece = null;
            Place(piece, to, tick, falls, moved);
            return true;
        }

        private void Place(Piece piece, Vector2Int p, int tick, Dictionary<Piece, Fall> falls, HashSet<Piece> moved)
        {
            this[p].Piece = piece;
            falls[piece].Path.Add((tick, p));
            moved.Add(piece);
        }
    }
}
