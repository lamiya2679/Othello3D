// AIPlayerController.cs - gets an AI move. It uses the real Python engine through APIClient when it is
// connected; if Python is offline (or a request fails) it uses the verified C# port of the same
// Minimax + Alpha-Beta search on a background thread. The result always says which engine was used.
using System;
using System.Collections;
using System.Threading.Tasks;
using OthelloCore;
using UnityEngine;

namespace OthelloArena
{
    public class AIResult
    {
        public int square;           // -1 = pass
        public double value;
        public long nodes;
        public double ms;
        public string engine;        // "python" or "csharp"
        public string error;
    }

    public class AIPlayerController : MonoBehaviour
    {
        public static string BoardString(Board b)
        {
            var c = new char[64];
            for (int i = 0; i < 64; i++)
            {
                int v = b.Cell(i);
                c[i] = v == Rules.Black ? 'B' : v == Rules.White ? 'W' : '.';
            }
            return new string(c);
        }

        public IEnumerator Think(Board board, string heuristic, int depth, int seed, Action<AIResult> done)
        {
            var api = APIClient.Instance;
            if (api != null && api.Connected)
            {
                AIResult res = null;
                string err = null;
                var req = new MoveRequest
                {
                    board = BoardString(board),
                    to_move = board.ToMove == Rules.Black ? "B" : "W",
                    heuristic = heuristic, depth = depth, seed = seed,
                };
                yield return api.RequestMove(req,
                    r => res = new AIResult { square = r.square, value = r.value, nodes = r.nodes, ms = r.ms, engine = "python" },
                    e => err = e);
                if (res != null && (res.square == -1 || board.IsLegal(res.square)))
                {
                    done(res);
                    yield break;
                }
                Debug.LogWarning("Python AI failed (" + (err ?? "illegal move") + "), using the C# engine for this move.");
            }
            // C# fallback (same algorithm, verified against the Python reference values)
            var task = Task.Run(() =>
            {
                var agent = new MinimaxAgent(heuristic, depth, seed);
                int sq = agent.ChooseMove(board);
                return new AIResult { square = sq, value = agent.LastValue, nodes = agent.Nodes, ms = agent.TotalTime * 1000.0, engine = "csharp" };
            });
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted)
            {
                done(new AIResult { square = -1, error = task.Exception?.GetBaseException().Message, engine = "csharp" });
                yield break;
            }
            done(task.Result);
        }
    }
}
