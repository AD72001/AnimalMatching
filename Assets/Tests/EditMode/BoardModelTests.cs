using System.Linq;
using AnimalMatching.Core;
using NUnit.Framework;
using UnityEngine;

namespace AnimalMatching.Tests
{
    public class BoardModelTests
    {
        // Builds a board with these colors. '.' is an empty cell, '#' keeps what the layout has there.
        private static BoardModel Board(string[] colors, string[] layout = null, int seed = 1)
        {
            var board = new BoardModel(layout ?? BoardModel.EmptyLayout(colors[0].Length, colors.Length), 6, new System.Random(seed));

            foreach (var p in board.Positions())
            {
                var symbol = colors[p.y][p.x];
                if (symbol == '#') continue;
                board[p].Piece = symbol == '.' ? null : new Piece(symbol - '0');
            }

            return board;
        }

        private static Vector2Int P(int x, int y) => new Vector2Int(x, y);

        [Test]
        public void NewBoardHasNoMatchButAMove([Values(4, 5, 6)] int colors)
        {
            for (var seed = 0; seed < 50; seed++)
            {
                var board = new BoardModel(BoardModel.EmptyLayout(7, 7), colors, new System.Random(seed));
                Assert.IsFalse(board.HasMatch());
                Assert.IsTrue(board.HasMove());
            }
        }

        [Test]
        public void SwapWithoutMatchChangesNothing()
        {
            var board = Board(new[] { "0123", "1230", "2301" });
            var piece = board[0, 0].Piece;

            Assert.IsNull(board.Swap(P(0, 0), P(1, 0)));
            Assert.AreSame(piece, board[0, 0].Piece);
        }

        [Test]
        public void MatchOfThreeClearsThreePieces()
        {
            var board = Board(new[] { "0012", "2304", "3451" });
            var step = board.Swap(P(2, 1), P(2, 0));

            Assert.AreEqual(3, step.Cleared.Count);
            Assert.AreEqual(0, step.Created.Count);
            Assert.AreEqual(60, step.Score);
        }

        [Test]
        public void MatchOfFourCreatesRocketWhereThePlayerMoved()
        {
            var board = Board(new[] { "00103", "23041", "34512" });
            var step = board.Swap(P(2, 1), P(2, 0));

            Assert.AreEqual(1, step.Created.Count);
            Assert.AreEqual(PieceKind.RocketV, step.Created[0].Piece.Kind);
            Assert.AreEqual(P(2, 0), step.Created[0].Position);
            Assert.AreSame(step.Created[0].Piece, board[2, 0].Piece);
        }

        [Test]
        public void MatchOfFiveCreatesRainbow()
        {
            var board = Board(new[] { "00100", "23041", "34512" });
            Assert.AreEqual(PieceKind.Rainbow, board.Swap(P(2, 1), P(2, 0)).Created.Single().Piece.Kind);
        }

        [Test]
        public void CrossingLinesCreateBomb()
        {
            // The 0 on the right of the crossing moves into it and completes a row and a column.
            var board = Board(new[] { "12034", "23051", "00102", "34123" });
            var step = board.Swap(P(3, 2), P(2, 2));

            Assert.IsNotNull(step);
            Assert.AreEqual(PieceKind.Bomb, step.Created.Single().Piece.Kind);
            Assert.AreEqual(P(2, 2), step.Created.Single().Position);
            Assert.AreEqual(5, step.Cleared.Count);
        }

        [Test]
        public void RocketClearsRowAndTriggersOtherPowerUps()
        {
            var board = Board(new[] { "0123", "1230", "2301" });
            board[0, 1].Piece = new Piece(1, PieceKind.RocketH);
            board[3, 1].Piece = new Piece(0, PieceKind.RocketV);

            var step = board.Detonate(P(0, 1));

            Assert.AreEqual(4 + 2, step.Cleared.Count);
            Assert.AreEqual(2, step.Blasts.Count);
        }

        [Test]
        public void EachPieceIsClearedOnlyOnce()
        {
            var board = Board(new[] { "01234", "12345", "23450", "34501", "45012" });
            foreach (var p in board.Positions()) board[p].Piece.Kind = PieceKind.Bomb;

            var step = board.Detonate(P(2, 2));

            Assert.AreEqual(25, step.Cleared.Count);
            Assert.AreEqual(25, step.Cleared.Select(cleared => cleared.Piece).Distinct().Count());
        }

        [Test]
        public void RainbowClearsTheSwappedColor()
        {
            var board = Board(new[] { "0123", "1230", "2301" });
            board[0, 0].Piece = new Piece(0, PieceKind.Rainbow);

            var step = board.Swap(P(0, 0), P(1, 0));

            Assert.AreEqual(1 + 3, step.Cleared.Count); // the rainbow piece, and every 1.
            Assert.IsFalse(board.Positions().Any(p => board[p].Piece?.Color == 1));
        }

        [Test]
        public void PowerUpCombos()
        {
            var colors = new[] { "0123450", "1234501", "2345012", "3450123", "4501234", "5012345", "0123450" };

            int Cleared(PieceKind a, PieceKind b)
            {
                var board = Board(colors);
                board[3, 3].Piece.Kind = a;
                board[4, 3].Piece.Kind = b;
                return board.Swap(P(4, 3), P(3, 3)).Cleared.Count;
            }

            Assert.AreEqual(13, Cleared(PieceKind.RocketH, PieceKind.RocketH)); // a cross.
            Assert.AreEqual(33, Cleared(PieceKind.RocketH, PieceKind.Bomb));    // a cross, three cells wide.
            Assert.AreEqual(25, Cleared(PieceKind.Bomb, PieceKind.Bomb));       // 5x5.
            Assert.AreEqual(49, Cleared(PieceKind.Rainbow, PieceKind.Rainbow)); // everything.
        }

        [Test]
        public void RainbowWithRocketConvertsTheColor()
        {
            var board = Board(new[] { "0123", "1230", "2301" });
            board[0, 0].Piece = new Piece(0, PieceKind.Rainbow);
            board[1, 0].Piece.Kind = PieceKind.RocketH;

            var step = board.Swap(P(0, 0), P(1, 0));

            Assert.AreEqual(2, step.Conversions.Count);
            Assert.IsTrue(step.Blasts.Count >= 4); // the rainbow and three rockets.
        }

        [Test]
        public void MatchHitsCratesNextToItAndGrassBelow()
        {
            var board = Board(new[] { "#012", "0034", "3405" }, new[] { "C...", "gG..", "...." });
            var step = board.Swap(P(2, 2), P(2, 1));

            Assert.AreEqual(3, step.Cleared.Count);
            Assert.AreEqual(1, board[0, 0].Crate);
            Assert.AreEqual(0, board[0, 1].Grass);
            Assert.AreEqual(1, board[1, 1].Grass);
        }

        [Test]
        public void FallFillsEveryReachableCell()
        {
            var layout = new[] { "...._", ".cc..", ".....", "_...." };

            for (var seed = 0; seed < 30; seed++)
            {
                var board = new BoardModel(layout, 5, new System.Random(seed));
                foreach (var p in board.Positions()) board[p].Piece = null;

                board.Fall();

                foreach (var p in board.Positions())
                    Assert.AreEqual(board[p].CanHoldPiece, board[p].Piece != null, $"{p}, seed {seed}");
            }
        }

        [Test]
        public void FallKeepsTheOrderOfPieces()
        {
            var board = Board(new[] { "012", "...", "345" });
            var piece = board[1, 0].Piece;

            var falls = board.Fall();

            Assert.AreSame(piece, board[1, 1].Piece);
            Assert.AreEqual(6, falls.Count);
            Assert.AreEqual(3, falls.Count(fall => fall.IsNew));
        }

        [Test]
        public void ShuffleKeepsPowerUpsAndLeavesAMove()
        {
            for (var seed = 0; seed < 30; seed++)
            {
                var board = new BoardModel(BoardModel.EmptyLayout(6, 6), 5, new System.Random(seed));
                var bomb = board[2, 2].Piece;
                bomb.Kind = PieceKind.Bomb;

                board.Shuffle();

                Assert.AreSame(bomb, board[2, 2].Piece);
                Assert.IsFalse(board.HasMatch());
                Assert.IsTrue(board.HasMove());
            }
        }

        [Test]
        public void FreeSwapKeepsThePiecesSwappedWithoutAMatch()
        {
            var board = Board(new[] { "0123", "1230", "2301" });
            var piece = board[0, 0].Piece;

            Assert.IsNull(board.FreeSwap(P(0, 0), P(1, 0)));
            Assert.AreSame(piece, board[1, 0].Piece);
        }

        [Test]
        public void FreeSwapStillMakesMatchesAndCombos()
        {
            Assert.AreEqual(3, Board(new[] { "0012", "2304", "3451" }).FreeSwap(P(2, 1), P(2, 0)).Cleared.Count);

            var board = Board(new[] { "0123", "1230", "2301" });
            board[1, 1].Piece.Kind = PieceKind.RocketH;
            board[2, 1].Piece.Kind = PieceKind.RocketV;
            Assert.AreEqual(4 + 3 - 1, board.FreeSwap(P(1, 1), P(2, 1)).Cleared.Count); // a row and a column.
        }

        [Test]
        public void FreeSwapNeedsTwoDifferentNeighbors()
        {
            var board = Board(new[] { "#012", "0034", "3405" }, new[] { "c...", "....", "...." });

            Assert.IsTrue(board.CanFreeSwap(P(1, 1), P(2, 1)));
            Assert.IsFalse(board.CanFreeSwap(P(0, 1), P(1, 1))); // the same animal.
            Assert.IsFalse(board.CanFreeSwap(P(0, 1), P(0, 0))); // a crate.
            Assert.IsFalse(board.CanFreeSwap(P(1, 1), P(3, 1))); // too far away.

            board[0, 1].Piece.Kind = PieceKind.Bomb;
            Assert.IsTrue(board.CanFreeSwap(P(0, 1), P(1, 1)));
        }

        [Test]
        public void EnchantMakesARainbowPieceOutOfAnAnimalOnly()
        {
            var board = Board(new[] { "#123", "1230", "2301" }, new[] { "c...", "....", "...." });

            Assert.IsFalse(board.CanEnchant(P(0, 0)));
            Assert.IsTrue(board.CanEnchant(P(1, 1)));

            var conversion = board.Enchant(P(1, 1));

            Assert.AreSame(conversion.Piece, board[1, 1].Piece);
            Assert.AreEqual(PieceKind.Rainbow, board[1, 1].Piece.Kind);
            Assert.AreEqual(Piece.NoColor, board[1, 1].Piece.Color);
            Assert.IsFalse(board.CanEnchant(P(1, 1)));
        }

        [Test]
        public void FishHelpTheObjectivesThatAreNotDone()
        {
            var board = Board(new[] { "#123", "1230", "2301" }, new[] { "C...", "....", ".g.." });
            var crate = new Objective(ObjectiveType.Crate, 1);
            var grass = new Objective(ObjectiveType.Grass, 1);
            var collect = new Objective(ObjectiveType.Collect, 1, 0);
            var session = new LevelSession(board, 5, new[] { crate, grass, collect });

            var targets = board.FindFishTargets(3);
            var isUsefulAnimal = board[targets[2]].Piece?.Color == 0;

            CollectionAssert.AreEquivalent(new[] { P(0, 0), P(1, 2) }, targets.Take(2));
            Assert.IsTrue(isUsefulAnimal);

            var step = board.HitAll(targets, 0.1f);
            session.Apply(step);

            Assert.AreEqual(2, step.Cleared.Count);
            Assert.AreEqual(1, board[0, 0].Crate);
            Assert.IsTrue(grass.IsDone);
            Assert.IsTrue(collect.IsDone);
            Assert.AreEqual(P(0, 0), board.FindFishTargets(1).Single()); // the crate is the only thing left.
        }

        [Test]
        public void FishNeverShareATarget()
        {
            var board = Board(new[] { "01.", "...", "..." });

            CollectionAssert.AreEquivalent(new[] { P(0, 0), P(1, 0) }, board.FindFishTargets(3));
        }

        [Test]
        public void SquareCreatesFishWhereThePlayerMoved()
        {
            var board = Board(new[] { "0012", "0304", "3451" }); // the 0 in the third column completes the square.
            var step = board.Swap(P(2, 1), P(1, 1));

            Assert.AreEqual(4, step.Cleared.Count);
            Assert.AreEqual(PieceKind.Fish, step.Created.Single().Piece.Kind);
            Assert.AreEqual(P(1, 1), step.Created.Single().Position);
        }

        [Test]
        public void SquareWithALine()
        {
            // A line of three with a square is a fish, a line of four with a square is a rocket.
            var three = Board(new[] { "00123", "04053", "10234" }).Swap(P(1, 2), P(1, 1));
            var four = Board(new[] { "00123", "04005", "10234" }).Swap(P(1, 2), P(1, 1));

            Assert.AreEqual(PieceKind.Fish, three.Created.Single().Piece.Kind);
            Assert.AreEqual(5, three.Cleared.Count);
            Assert.AreEqual(PieceKind.RocketV, four.Created.Single().Piece.Kind);
            Assert.AreEqual(6, four.Cleared.Count);
        }

        [Test]
        public void FishClearsItsNeighborsAndHelpsAnObjective()
        {
            var board = Board(new[] { "0123", "1230", "230#" }, new[] { "....", "....", "...c" });
            var crate = new Objective(ObjectiveType.Crate, 1);
            var session = new LevelSession(board, 5, new[] { crate });

            board[1, 1].Piece.Kind = PieceKind.Fish;
            var step = board.Detonate(P(1, 1));
            session.Apply(step);

            Assert.AreEqual(5, step.Cleared.Count);
            Assert.AreEqual(P(3, 2), step.Blasts.Single().Targets.Single());
            Assert.IsTrue(crate.IsDone);
        }

        [Test]
        public void FishCombos()
        {
            var colors = new[] { "0123450", "1234501", "2345012", "3450123", "4501234", "5012345", "0123450" };

            ClearStep Combo(PieceKind a, PieceKind b)
            {
                var board = Board(colors);
                board.FishValue = p => p == P(0, 0) ? 1 : 0;
                board[3, 3].Piece.Kind = a;
                board[4, 3].Piece.Kind = b;
                return board.Swap(P(4, 3), P(3, 3));
            }

            // Both power-ups and the three other neighbors, then what the fish do.
            Assert.AreEqual(5 + 3, Combo(PieceKind.Fish, PieceKind.Fish).Cleared.Count);
            Assert.AreEqual(5 + 7, Combo(PieceKind.Fish, PieceKind.RocketH).Cleared.Count);
            Assert.AreEqual(5 + 4, Combo(PieceKind.Bomb, PieceKind.Fish).Cleared.Count); // in the corner.

            var rainbow = Combo(PieceKind.Rainbow, PieceKind.Fish);
            Assert.IsTrue(rainbow.Conversions.Count > 0 && rainbow.Conversions.All(c => c.Piece.Kind == PieceKind.Fish));
        }

        // Plays whole games with every kind of cell, and checks that the board stays valid.
        [Test]
        public void RandomGamesStayValid()
        {
            var layout = new[] { "_......_", "...cc...", "..gGGg..", ".CggggC.", "........", "...__...", "........", "_......_" };

            for (var seed = 0; seed < 25; seed++)
            {
                var random = new System.Random(seed);
                var board = new BoardModel(layout, 4 + seed % 3, random);

                for (var turn = 0; turn < 30; turn++)
                {
                    if (!board.HasMove()) board.Shuffle();

                    var moves = board.Moves().ToList();
                    var move = moves[random.Next(moves.Count)];
                    var step = move.IsTap ? board.Detonate(move.A) : board.Swap(move.A, move.B);

                    Assert.IsNotNull(step, "Every move that is offered must do something.");

                    for (var cascade = 0; step != null; cascade++)
                    {
                        Assert.Less(cascade, 200);
                        Assert.IsTrue(board.Fall().All(fall => fall.Path.Count >= 2));
                        step = board.ResolveCascade();
                    }

                    var pieces = board.Positions().Where(p => board[p].Piece != null).Select(p => board[p].Piece).ToList();
                    Assert.AreEqual(pieces.Count, pieces.Distinct().Count());
                    Assert.IsTrue(board.Positions().All(p => board[p].CanHoldPiece == (board[p].Piece != null)));
                }
            }
        }

        [Test]
        public void ObjectivesCountTheirOwnThings()
        {
            var board = Board(new[] { "0012", "2304", "3451" }, new[] { "g...", "....", "...." });
            var collect = new Objective(ObjectiveType.Collect, 3, 0);
            var grass = new Objective(ObjectiveType.Grass, 1);
            var crate = new Objective(ObjectiveType.Crate, 1);
            var session = new LevelSession(board, 1, new[] { collect, grass, crate });

            session.UseMove();
            session.Apply(board.Swap(P(2, 1), P(2, 0)));

            Assert.IsTrue(collect.IsDone);
            Assert.IsTrue(grass.IsDone);
            Assert.IsFalse(crate.IsDone);
            Assert.IsTrue(session.IsLost);
        }
    }
}
