// MatchHistory.cs - every finished game is saved (persistentDataPath/match_history.json) so it can be
// replayed later; Human vs AI results are also appended to human_vs_ai.csv with the same 12 columns
// as the Python GUI (gui.py), so analyze.py can include them in the report.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace OthelloArena
{
    [Serializable]
    public class MatchRecord
    {
        public string timestamp;
        public string mode;            // "Human vs AI" / "AI vs AI"
        public string blackName, whiteName;
        public string blackAgent, whiteAgent;   // heuristic id or "Human"
        public int depth;
        public List<int> moves = new List<int>();   // -1 = pass
        public int blackDiscs, whiteDiscs;
        public string result;          // e.g. "Black (H4) wins"
        public float seconds;
        public int undos;
        public string engine;          // "python" / "csharp" / "mixed"
        public double blackAvgMs, whiteAvgMs;
        public long blackNodes, whiteNodes;
    }

    [Serializable]
    class MatchList { public List<MatchRecord> items = new List<MatchRecord>(); }

    public static class MatchHistory
    {
        static MatchList cache;
        static string FilePath => Path.Combine(Application.persistentDataPath, "match_history.json");

        public static List<MatchRecord> All
        {
            get
            {
                if (cache == null)
                {
                    cache = new MatchList();
                    try { if (File.Exists(FilePath)) cache = JsonUtility.FromJson<MatchList>(File.ReadAllText(FilePath)) ?? new MatchList(); }
                    catch (Exception e) { Debug.LogWarning("history read failed: " + e.Message); }
                }
                return cache.items;
            }
        }

        public static void Add(MatchRecord r)
        {
            All.Add(r);
            while (cache.items.Count > 200) cache.items.RemoveAt(0);
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(cache, true)); }
            catch (Exception e) { Debug.LogWarning("history write failed: " + e.Message); }
        }

        /// <summary>Folder for human_vs_ai.csv: the Python project's results/ when found, else persistentDataPath/Results.</summary>
        public static string ResultsDir
        {
            get
            {
                string py = APIClient.FindPythonProject();
                return py != null ? Path.Combine(py, "results") : Path.Combine(Application.persistentDataPath, "Results");
            }
        }

        public const string HumanCsvHeader = "timestamp,player,ai_heuristic,depth,human_color,human_discs,ai_discs,result,total_moves,undos,ai_avg_move_ms,moves";

        /// <summary>Append one REAL finished Human vs AI game (never called for unfinished games).</summary>
        public static string AppendHumanCsv(string player, string heuristic, int depth, string humanColor, int humanDiscs, int aiDiscs,
                                            string result, int totalMoves, int undos, double aiAvgMs, string moves)
        {
            string dir = ResultsDir;
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "human_vs_ai.csv");
            bool header = !File.Exists(path);
            var sb = new StringBuilder();
            if (header) sb.AppendLine(HumanCsvHeader);
            string Esc(string s) => s.Contains(",") || s.Contains("\"") ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
            sb.AppendLine(string.Join(",", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", System.Globalization.CultureInfo.InvariantCulture), Esc(player), heuristic, depth, humanColor,
                humanDiscs, aiDiscs, result, totalMoves, undos, Math.Round(aiAvgMs, 1).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), Esc(moves)));
            File.AppendAllText(path, sb.ToString());
            return path;
        }
    }
}
