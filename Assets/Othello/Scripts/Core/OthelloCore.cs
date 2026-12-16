// OthelloCore.cs - Othello rules, heuristics and Minimax + Alpha-Beta search.
// A direct C# port of the Python project (othello/board.py, heuristics.py, ai.py).
// Pure C#: no UnityEngine types, so the AI can run on a background thread.
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace OthelloCore
{
    public static class Rules
    {
        public const int Empty = 0, Black = 1, White = 2;   // BLACK always moves first

        const ulong Full = 0xFFFFFFFFFFFFFFFFUL;
        const ulong NotAFile = 0xFEFEFEFEFEFEFEFEUL;   // every square except column 0
        const ulong NotHFile = 0x7F7F7F7F7F7F7F7FUL;   // every square except column 7

        // (shift amount, wrap mask) for the 8 directions: E, W, S, N, SE, SW, NE, NW
        static readonly int[] Shifts = { +1, -1, +8, -8, +9, +7, -7, -9 };
        static readonly ulong[] Masks = { NotAFile, NotHFile, Full, Full, NotAFile, NotHFile, NotAFile, NotHFile };

        public static int Opponent(int player) => player == Black ? White : Black;

        static ulong Shift(ulong bb, int d, ulong mask) => d > 0 ? (bb << d) & mask : (bb >> -d) & mask;

        /// <summary>Bitboard of every legal move for the player owning `own`.</summary>
        public static ulong LegalMoves(ulong own, ulong opp)
        {
            ulong empty = ~(own | opp);
            ulong moves = 0;
            for (int i = 0; i < 8; i++)
            {
                int d = Shifts[i];
                ulong m = Masks[i];
                ulong x = Shift(own, d, m) & opp;
                for (int k = 0; k < 5; k++)   // a line can hold at most 6 opponent discs
                    x |= Shift(x, d, m) & opp;
                moves |= Shift(x, d, m) & empty;
            }
            return moves;
        }

        /// <summary>Bitboard of opponent discs flipped by playing on `square`.</summary>
        public static ulong Flips(ulong own, ulong opp, int square)
        {
            ulong move = 1UL << square;
            ulong flips = 0;
            for (int i = 0; i < 8; i++)
            {
                int d = Shifts[i];
                ulong m = Masks[i];
                ulong line = 0;
                ulong f = Shift(move, d, m);
                while ((f & opp) != 0)
                {
                    line |= f;
                    f = Shift(f, d, m);
                }
                if ((f & own) != 0)
                    flips |= line;
            }
            return flips;
        }

        public static int PopCount(ulong x)
        {
            x -= (x >> 1) & 0x5555555555555555UL;
            x = (x & 0x3333333333333333UL) + ((x >> 2) & 0x3333333333333333UL);
            x = (x + (x >> 4)) & 0x0F0F0F0F0F0F0F0FUL;
            return (int)((x * 0x0101010101010101UL) >> 56);
        }

        /// <summary>Index of the lowest set bit (bb must not be 0).</summary>
        public static int LowestBit(ulong bb)
        {
            int i = 0;
            if ((bb & 0xFFFFFFFFUL) == 0) { bb >>= 32; i += 32; }
            if ((bb & 0xFFFFUL) == 0) { bb >>= 16; i += 16; }
            if ((bb & 0xFFUL) == 0) { bb >>= 8; i += 8; }
            if ((bb & 0xFUL) == 0) { bb >>= 4; i += 4; }
            if ((bb & 0x3UL) == 0) { bb >>= 2; i += 2; }
            if ((bb & 0x1UL) == 0) { i += 1; }
            return i;
        }

        /// <summary>Squares of all set bits, lowest first (same order as Python's bits()).</summary>
        public static List<int> BitList(ulong bb)
        {
            var list = new List<int>(PopCount(bb));
            while (bb != 0)
            {
                list.Add(LowestBit(bb));
                bb &= bb - 1;
            }
            return list;
        }

        public static string SquareName(int sq) => "abcdefgh"[sq % 8].ToString() + (sq / 8 + 1);
        public static string ColorName(int player) => player == Black ? "Black" : "White";
    }

    /// <summary>Immutable Othello position. Square index = row * 8 + col (row 0 = top).</summary>
    public readonly struct Board
    {
        public readonly ulong BlackBits, WhiteBits;
        public readonly int ToMove;

        public Board(ulong black, ulong white, int toMove)
        {
            BlackBits = black; WhiteBits = white; ToMove = toMove;
        }

        /// <summary>Standard start: d5, e4 black / d4, e5 white; Black to move.</summary>
        public static Board Initial => new Board((1UL << 28) | (1UL << 35), (1UL << 27) | (1UL << 36), Rules.Black);

        public ulong Discs(int player) => player == Rules.Black ? BlackBits : WhiteBits;

        public void OwnOpp(int player, out ulong own, out ulong opp)
        {
            if (player == Rules.Black) { own = BlackBits; opp = WhiteBits; }
            else { own = WhiteBits; opp = BlackBits; }
        }

        public ulong LegalMovesBits(int player)
        {
            OwnOpp(player, out ulong own, out ulong opp);
            return Rules.LegalMoves(own, opp);
        }

        public List<int> LegalMoves() => Rules.BitList(LegalMovesBits(ToMove));
        public bool HasMoves(int player) => LegalMovesBits(player) != 0;
        public bool IsLegal(int square) => square >= 0 && square < 64 && (LegalMovesBits(ToMove) >> square & 1UL) != 0;

        public ulong FlipsFor(int square)
        {
            OwnOpp(ToMove, out ulong own, out ulong opp);
            return Rules.Flips(own, opp, square);
        }

        /// <summary>New board after the side to move plays `square` (must be legal).</summary>
        public Board Play(int square)
        {
            OwnOpp(ToMove, out ulong own, out ulong opp);
            ulong f = Rules.Flips(own, opp, square);
            if (f == 0)
                throw new InvalidOperationException("Illegal move " + Rules.SquareName(square));
            own |= f | (1UL << square);
            opp &= ~f;
            return ToMove == Rules.Black
                ? new Board(own, opp, Rules.White)
                : new Board(opp, own, Rules.Black);
        }

        public Board PassTurn() => new Board(BlackBits, WhiteBits, Rules.Opponent(ToMove));
        public bool IsGameOver => !HasMoves(Rules.Black) && !HasMoves(Rules.White);
        public int BlackCount => Rules.PopCount(BlackBits);
        public int WhiteCount => Rules.PopCount(WhiteBits);

        public int Winner
        {
            get
            {
                int b = BlackCount, w = WhiteCount;
                return b > w ? Rules.Black : w > b ? Rules.White : 0;   // 0 = draw
            }
        }

        public int Cell(int square)
        {
            if ((BlackBits >> square & 1UL) != 0) return Rules.Black;
            if ((WhiteBits >> square & 1UL) != 0) return Rules.White;
            return Rules.Empty;
        }
    }

    /// <summary>The four evaluation functions. h(own, opp): higher = better for own.</summary>
    public static class Heuristics
    {
        /// <summary>The four tournament agents (H4 = Adaptive Hybrid, version 2).</summary>
        public static readonly string[] Ids = { "H1", "H2", "H3", "H4" };
        public static readonly string[] Names = { "Piece Count", "Mobility", "Corner Control & Safety", "Adaptive Hybrid" };
        /// <summary>Every heuristic the engine knows, including the original H4 kept as H4v1.</summary>
        public static readonly string[] AllIds = { "H1", "H2", "H3", "H4", "H4v1" };

        const ulong Corners = (1UL << 0) | (1UL << 7) | (1UL << 56) | (1UL << 63);
        static readonly int[] CornerSquares = { 0, 7, 56, 63 };
        // For each corner: the X-square (diagonal) and C-squares (edge neighbours)
        static readonly ulong[] CornerNeighbours =
        {
            (1UL << 9) | (1UL << 1) | (1UL << 8),
            (1UL << 14) | (1UL << 6) | (1UL << 15),
            (1UL << 49) | (1UL << 57) | (1UL << 48),
            (1UL << 54) | (1UL << 62) | (1UL << 55),
        };

        // Classic positional weight table
        static readonly int[] Weights =
        {
            100, -20, 10,  5,  5, 10, -20, 100,
            -20, -50, -2, -2, -2, -2, -50, -20,
             10,  -2, -1, -1, -1, -1,  -2,  10,
              5,  -2, -1, -1, -1, -1,  -2,   5,
              5,  -2, -1, -1, -1, -1,  -2,   5,
             10,  -2, -1, -1, -1, -1,  -2,  10,
            -20, -50, -2, -2, -2, -2, -50, -20,
            100, -20, 10,  5,  5, 10, -20, 100,
        };

        public static string Describe(string id)
        {
            if (id == "H4v1") return "H4v1 (Positional Weights, original H4)";
            int i = Array.IndexOf(Ids, id);
            return i < 0 ? id : id + " (" + Names[i] + ")";
        }

        public static Func<ulong, ulong, double> Get(string id)
        {
            switch (id)
            {
                case "H1": return H1PieceCount;
                case "H2": return H2Mobility;
                case "H3": return H3CornerControl;
                case "H4": return H4Adaptive;
                case "H4v1": return H4Positional;
                default: throw new ArgumentException("Unknown heuristic " + id);
            }
        }

        /// <summary>H1: disc difference, normalised to [-100, 100].</summary>
        public static double H1PieceCount(ulong own, ulong opp)
        {
            int a = Rules.PopCount(own), b = Rules.PopCount(opp);
            if (a + b == 0) return 0.0;
            return 100.0 * (a - b) / (a + b);
        }

        /// <summary>H2: difference in number of legal moves, normalised.</summary>
        public static double H2Mobility(ulong own, ulong opp)
        {
            int a = Rules.PopCount(Rules.LegalMoves(own, opp));
            int b = Rules.PopCount(Rules.LegalMoves(opp, own));
            if (a + b == 0) return 0.0;
            return 100.0 * (a - b) / (a + b);
        }

        /// <summary>H3: +25 per corner owned, +10 per corner reachable next move,
        /// -8 per disc on an X/C square next to an EMPTY corner.</summary>
        public static double H3CornerControl(ulong own, ulong opp)
        {
            int score = 25 * (Rules.PopCount(own & Corners) - Rules.PopCount(opp & Corners));
            ulong myMoves = Rules.LegalMoves(own, opp);
            ulong opMoves = Rules.LegalMoves(opp, own);
            score += 10 * (Rules.PopCount(myMoves & Corners) - Rules.PopCount(opMoves & Corners));
            ulong occupied = own | opp;
            for (int i = 0; i < 4; i++)
            {
                if ((occupied >> CornerSquares[i] & 1UL) == 0)
                    score -= 8 * (Rules.PopCount(own & CornerNeighbours[i]) - Rules.PopCount(opp & CornerNeighbours[i]));
            }
            return Math.Max(-100, Math.Min(100, score));
        }

        /// <summary>H4: sum of square weights (own - opp), divided by 4.</summary>
        public static double H4Positional(ulong own, ulong opp)
        {
            int s = 0;
            for (int i = 0; i < 64; i++)
            {
                ulong bit = 1UL << i;
                if ((own & bit) != 0) s += Weights[i];
                else if ((opp & bit) != 0) s -= Weights[i];
            }
            return s / 4.0;
        }

        // ------------------------------------------------------------------
        // H4 (v2) Adaptive Hybrid - port of heuristics.py h4_adaptive
        // ------------------------------------------------------------------
        const ulong FullBits = 0xFFFFFFFFFFFFFFFFUL;
        const ulong NotA = 0xFEFEFEFEFEFEFEFEUL, NotH = 0x7F7F7F7F7F7F7F7FUL;
        static readonly int[] Dirs = { +1, -1, +8, -8, +9, +7, -7, -9 };
        static ulong MaskOf(int d)
        {
            switch (d)
            {
                case 1: case 9: case -7: return NotA;
                case -1: case 7: case -9: return NotH;
                default: return FullBits;
            }
        }
        static ulong Sh(ulong bb, int d, ulong mask) => d > 0 ? (bb << d) & mask : (bb >> -d) & mask;
        /// <summary>Bit s set if square s+d (neighbour in direction d) is set in bb.</summary>
        static ulong FromNeighbour(ulong bb, int d) => Sh(bb, -d, MaskOf(-d));
        static ulong Edge(int d) => FullBits & ~FromNeighbour(FullBits, d);
        static readonly int[,] Axes = { { 1, -1 }, { 8, -8 }, { 9, -9 }, { 7, -7 } };

        static ulong[] FullAxes(ulong occupied)
        {
            var outp = new ulong[4];
            for (int a = 0; a < 4; a++)
            {
                ulong both = FullBits;
                for (int k = 0; k < 2; k++)
                {
                    int d = Axes[a, k];
                    ulong e = Edge(d);
                    ulong r = occupied & e;
                    for (int it = 0; it < 7; it++) r = occupied & (e | FromNeighbour(r, d));
                    both &= r;
                }
                outp[a] = both;
            }
            return outp;
        }

        /// <summary>Corner-anchored stable discs of `own` (0 when no corner is occupied).</summary>
        public static ulong StableDiscs(ulong own, ulong opp)
        {
            ulong occupied = own | opp;
            if ((occupied & Corners) == 0) return 0;
            ulong[] full = FullAxes(occupied);
            ulong stable = 0;
            while (true)
            {
                ulong cand = own;
                for (int a = 0; a < 4; a++)
                {
                    int d1 = Axes[a, 0], d2 = Axes[a, 1];
                    ulong ok = full[a] | Edge(d1) | Edge(d2) | FromNeighbour(stable, d1) | FromNeighbour(stable, d2);
                    cand &= ok;
                }
                ulong nw = stable | cand;
                if (nw == stable) return stable;
                stable = nw;
            }
        }

        public static ulong FrontierDiscs(ulong own, ulong occupied)
        {
            ulong empty = FullBits & ~occupied;
            ulong adj = 0;
            foreach (int d in Dirs) adj |= FromNeighbour(empty, d);
            return own & adj;
        }

        static double Ratio(int a, int b) => a + b != 0 ? 100.0 * (a - b) / (a + b) : 0.0;

        // weights: positional, mobility, corners, stability, frontier, discs
        public static readonly string[] PhaseNames = { "opening", "midgame", "endgame" };
        static readonly int[] PhaseLimit = { 20, 44, 64 };
        static readonly double[][] PhaseWeights =
        {
            new[] { 1.0, 1.0, 1.5, 0.5, 1.0, 0.0 },
            new[] { 0.7, 0.8, 1.5, 1.0, 0.6, 0.1 },
            new[] { 0.3, 0.3, 1.0, 1.5, 0.1, 1.0 },
        };

        public static int Phase(ulong own, ulong opp)
        {
            int n = Rules.PopCount(own | opp);
            for (int i = 0; i < 3; i++) if (n <= PhaseLimit[i]) return i;
            return 2;
        }

        public static double[] H4Components(ulong own, ulong opp)
        {
            ulong occupied = own | opp;
            return new[]
            {
                H4Positional(own, opp),
                Ratio(Rules.PopCount(Rules.LegalMoves(own, opp)), Rules.PopCount(Rules.LegalMoves(opp, own))),
                25.0 * (Rules.PopCount(own & Corners) - Rules.PopCount(opp & Corners)),
                Ratio(Rules.PopCount(StableDiscs(own, opp)), Rules.PopCount(StableDiscs(opp, own))),
                -Ratio(Rules.PopCount(FrontierDiscs(own, occupied)), Rules.PopCount(FrontierDiscs(opp, occupied))),
                Ratio(Rules.PopCount(own), Rules.PopCount(opp)),
            };
        }

        /// <summary>H4 Adaptive Hybrid: phase-weighted mean of six features.</summary>
        public static double H4Adaptive(ulong own, ulong opp)
        {
            double[] w = PhaseWeights[Phase(own, opp)];
            double[] x = H4Components(own, opp);
            double total = 0.0, sw = 0.0;
            for (int i = 0; i < 6; i++) total += w[i] * x[i];
            for (int i = 0; i < 6; i++) sw += w[i];
            return total / sw;
        }
    }

    /// <summary>Minimax search with Alpha-Beta pruning (port of ai.py MinimaxAgent).</summary>
    public class MinimaxAgent
    {
        public const double WinScore = 10000.0;   // value of a won game (bigger than any heuristic)

        public readonly string Name;
        public readonly int Depth;
        readonly Func<ulong, ulong, double> evalFn;
        readonly Random rng;

        // statistics
        public long Nodes;
        public double TotalTime;       // seconds
        public int MovesMade;
        public double LastValue;

        public MinimaxAgent(string heuristic = "H4", int depth = 4, int? seed = null)
        {
            Name = heuristic;
            evalFn = Heuristics.Get(heuristic);
            Depth = depth;
            rng = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public double AvgTime => MovesMade > 0 ? TotalTime / MovesMade : 0.0;

        /// <summary>Best square for the side to move, or -1 if it must pass.</summary>
        public int ChooseMove(Board board)
        {
            board.OwnOpp(board.ToMove, out ulong own, out ulong opp);
            List<int> moves = Rules.BitList(Rules.LegalMoves(own, opp));
            if (moves.Count == 0)
                return -1;
            var sw = Stopwatch.StartNew();
            for (int i = moves.Count - 1; i > 0; i--)      // random tie-break between equal moves
            {
                int j = rng.Next(i + 1);
                int t = moves[i]; moves[i] = moves[j]; moves[j] = t;
            }
            int bestMove = moves[0];
            double bestVal = double.NegativeInfinity;
            double alpha = double.NegativeInfinity, beta = double.PositiveInfinity;
            foreach (int sq in moves)
            {
                ulong f = Rules.Flips(own, opp, sq);
                ulong nOwn = own | f | (1UL << sq), nOpp = opp & ~f;
                // after our move it is the opponent's turn -> MIN node
                double val = Minimax(nOpp, nOwn, Depth - 1, alpha, beta, false);
                if (val > bestVal) { bestVal = val; bestMove = sq; }
                alpha = Math.Max(alpha, bestVal);
            }
            sw.Stop();
            TotalTime += sw.Elapsed.TotalSeconds;
            MovesMade++;
            LastValue = bestVal;
            return bestMove;
        }

        double Minimax(ulong mover, ulong other, int depth, double alpha, double beta, bool maximizing)
        {
            Nodes++;
            ulong me = maximizing ? mover : other;
            ulong them = maximizing ? other : mover;

            ulong movesBb = Rules.LegalMoves(mover, other);
            if (movesBb == 0)
            {
                if (Rules.LegalMoves(other, mover) == 0)          // game over
                {
                    int diff = Rules.PopCount(me) - Rules.PopCount(them);
                    if (diff > 0) return WinScore + diff;
                    if (diff < 0) return -WinScore + diff;
                    return 0;
                }
                // side to move must pass -> opponent moves, depth still decreases
                if (depth == 0) return evalFn(me, them);
                return Minimax(other, mover, depth - 1, alpha, beta, !maximizing);
            }

            if (depth == 0) return evalFn(me, them);

            if (maximizing)
            {
                double value = double.NegativeInfinity;
                ulong bb = movesBb;
                while (bb != 0)
                {
                    int sq = Rules.LowestBit(bb);
                    bb &= bb - 1;
                    ulong f = Rules.Flips(mover, other, sq);
                    value = Math.Max(value, Minimax(other & ~f, mover | f | (1UL << sq), depth - 1, alpha, beta, false));
                    alpha = Math.Max(alpha, value);
                    if (alpha >= beta) break;           // beta cut-off
                }
                return value;
            }
            else
            {
                double value = double.PositiveInfinity;
                ulong bb = movesBb;
                while (bb != 0)
                {
                    int sq = Rules.LowestBit(bb);
                    bb &= bb - 1;
                    ulong f = Rules.Flips(mover, other, sq);
                    value = Math.Min(value, Minimax(other & ~f, mover | f | (1UL << sq), depth - 1, alpha, beta, true));
                    beta = Math.Min(beta, value);
                    if (alpha >= beta) break;           // alpha cut-off
                }
                return value;
            }
        }
    }
}
