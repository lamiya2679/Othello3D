#if UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using OthelloCore;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Editor helpers for Othello 3D:
///  * opens the Othello scene when the project is opened on an empty "Untitled" scene
///  * Tools > Othello > Run Self-Test   (also batch: -executeMethod OthelloTools.SelfTestBatch)
///  * Tools > Othello > Build Windows Player (also batch: -executeMethod OthelloTools.BuildWindowsBatch)
/// </summary>
[InitializeOnLoad]
public static class OthelloTools
{
    const string ScenePath = "Assets/Othello/Scenes/EmeraldArena.unity";      // Emerald Strategy Arena (main game)
    const string OldScenePath = "Assets/Othello/Scenes/Othello3D.unity";     // first IMGUI version, kept

    static OthelloTools()
    {
        if (Application.isBatchMode) return;
        EditorApplication.delayCall += OpenOthelloSceneOnce;
    }

    static void OpenOthelloSceneOnce()
    {
        if (SessionState.GetBool("Othello.SceneOpened", false)) return;
        SessionState.SetBool("Othello.SceneOpened", true);
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var active = EditorSceneManager.GetActiveScene();
        string scene = File.Exists(ScenePath) ? ScenePath : OldScenePath;
        if (string.IsNullOrEmpty(active.path) && !active.isDirty && File.Exists(scene))
            EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
    }

    // ------------------------------------------------------------------ self-test
    [MenuItem("Tools/Othello/Run Self-Test", priority = 20)]
    public static void SelfTestMenu()
    {
        bool ok = RunSelfTest(DefaultReference, out string report);
        Debug.Log(report);
        EditorUtility.DisplayDialog("Othello self-test", ok ? "All checks passed. Details are in the Console." : "Some checks FAILED. See the Console.", "OK");
    }

    public static bool RunSelfTestDefault(out string report) => RunSelfTest(DefaultReference, out report);

    public static string BuildForRunner()
    {
        string path = BuildWindows(out string summary);
        return summary;
    }

    public static void SelfTestBatch()
    {
        string reference = DefaultReference;
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-othelloReference") reference = args[i + 1];
        bool ok = RunSelfTest(reference, out string report);
        Debug.Log(report);
        EditorApplication.Exit(ok ? 0 : 3);
    }

    /// <summary>Written by Othello_AI/othello_ai/tests/gen_reference.py (100 positions x H1, H2, H3, H4, H4v1).</summary>
    static string DefaultReference => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Tools", "python_reference.txt");

    static readonly int[,] Dirs = { { -1, -1 }, { -1, 0 }, { -1, 1 }, { 0, -1 }, { 0, 1 }, { 1, -1 }, { 1, 0 }, { 1, 1 } };

    /// <summary>Slow, obvious flip finder (same idea as tests/test_rules.py).</summary>
    static List<int> NaiveFlips(Board b, int player, int r, int c)
    {
        var outList = new List<int>();
        if (b.Cell(r * 8 + c) != Rules.Empty) return outList;
        int opp = Rules.Opponent(player);
        for (int d = 0; d < 8; d++)
        {
            var line = new List<int>();
            int rr = r + Dirs[d, 0], cc = c + Dirs[d, 1];
            while (rr >= 0 && rr < 8 && cc >= 0 && cc < 8 && b.Cell(rr * 8 + cc) == opp)
            {
                line.Add(rr * 8 + cc);
                rr += Dirs[d, 0]; cc += Dirs[d, 1];
            }
            if (line.Count > 0 && rr >= 0 && rr < 8 && cc >= 0 && cc < 8 && b.Cell(rr * 8 + cc) == player)
                outList.AddRange(line);
        }
        return outList;
    }

    public static bool RunSelfTest(string referencePath, out string report)
    {
        var sb = new StringBuilder();
        bool allOk = true;
        sb.AppendLine("=== OTHELLO SELF-TEST ===");

        // 1) rules vs naive implementation on random games
        var rng = new System.Random(0);
        int games = 300, plies = 0, passes = 0, mismatches = 0;
        for (int g = 0; g < games; g++)
        {
            Board b = Board.Initial;
            while (!b.IsGameOver)
            {
                int p = b.ToMove;
                var naive = new List<int>();
                for (int sq = 0; sq < 64; sq++)
                    if (NaiveFlips(b, p, sq / 8, sq % 8).Count > 0) naive.Add(sq);
                List<int> fast = b.LegalMoves();
                if (naive.Count != fast.Count || !new HashSet<int>(naive).SetEquals(fast)) { mismatches++; break; }
                if (naive.Count == 0) { b = b.PassTurn(); passes++; continue; }
                int move = naive[rng.Next(naive.Count)];
                List<int> expected = NaiveFlips(b, p, move / 8, move % 8);
                Board nb = b.Play(move);
                foreach (int f in expected)
                    if (nb.Cell(f) != p) mismatches++;
                if (nb.BlackCount + nb.WhiteCount != b.BlackCount + b.WhiteCount + 1) mismatches++;
                if (Rules.PopCount(b.FlipsFor(move)) != expected.Count) mismatches++;
                b = nb;
                plies++;
            }
        }
        bool rulesOk = mismatches == 0;
        allOk &= rulesOk;
        sb.AppendLine($"[{(rulesOk ? "PASS" : "FAIL")}] Rules vs naive implementation: {games} random games, {plies} moves, {passes} passes, {mismatches} mismatches");

        // 2) C# port vs the Python program (heuristic values and depth-3 root values)
        if (!string.IsNullOrEmpty(referencePath) && File.Exists(referencePath))
        {
            int rows = 0, evalBad = 0, rootBad = 0, movesBad = 0;
            var perH = new SortedDictionary<string, int>();
            foreach (string line in File.ReadAllLines(referencePath))
            {
                string[] p = line.Split(' ');
                if (p.Length < 7) continue;
                ulong black = ulong.Parse(p[0], NumberStyles.HexNumber);
                ulong white = ulong.Parse(p[1], NumberStyles.HexNumber);
                int toMove = int.Parse(p[2]);
                string h = p[3];
                double pyEval = double.Parse(p[4], CultureInfo.InvariantCulture);
                double pyRoot = double.Parse(p[5], CultureInfo.InvariantCulture);
                ulong pyMoves = ulong.Parse(p[6], NumberStyles.HexNumber);
                var b = new Board(black, white, toMove);
                b.OwnOpp(toMove, out ulong own, out ulong opp);
                if (Rules.LegalMoves(own, opp) != pyMoves) movesBad++;
                double ev = Heuristics.Get(h)(own, opp);
                if (System.Math.Abs(ev - pyEval) > 1e-9) evalBad++;
                var agent = new MinimaxAgent(h, 3, 1);
                agent.ChooseMove(b);
                if (System.Math.Abs(agent.LastValue - pyRoot) > 1e-9)
                {
                    rootBad++;
                    if (rootBad <= 3) sb.AppendLine($"   root mismatch {h}: C# {agent.LastValue} vs Python {pyRoot}");
                }
                rows++;
                perH[h] = perH.TryGetValue(h, out int n) ? n + 1 : 1;
            }
            bool refOk = rows > 0 && evalBad == 0 && rootBad == 0 && movesBad == 0;
            allOk &= refOk;
            sb.AppendLine($"[{(refOk ? "PASS" : "FAIL")}] C# vs Python reference: {rows} rows; legal-move mismatches {movesBad}, heuristic mismatches {evalBad}, depth-3 Minimax value mismatches {rootBad}");
            sb.Append("       rows per heuristic:");
            foreach (var kv in perH) sb.Append($" {kv.Key}={kv.Value}");
            sb.AppendLine();
        }
        else
        {
            sb.AppendLine("[SKIP] C# vs Python reference (no -othelloReference file given)");
        }

        // 3) short AI vs AI tournament, depth 3, every pairing, both colours
        string[] ids = Heuristics.Ids;
        var wins = new Dictionary<string, int>();
        foreach (string id in ids) wins[id] = 0;
        int draws = 0, aiGames = 0;
        bool aiOk = true;
        var tot = System.Diagnostics.Stopwatch.StartNew();
        var timeSum = new Dictionary<string, double>();
        var moveSum = new Dictionary<string, int>();
        foreach (string id in ids) { timeSum[id] = 0; moveSum[id] = 0; }
        for (int i = 0; i < ids.Length; i++)
            for (int j = 0; j < ids.Length; j++)
            {
                if (i == j) continue;
                var black = new MinimaxAgent(ids[i], 3, 1000 + i * 10 + j);
                var white = new MinimaxAgent(ids[j], 3, 2000 + i * 10 + j);
                Board b = Board.Initial;
                int guard = 0;
                while (!b.IsGameOver && guard++ < 200)
                {
                    MinimaxAgent ag = b.ToMove == Rules.Black ? black : white;
                    int mv = ag.ChooseMove(b);
                    if (mv < 0) { b = b.PassTurn(); continue; }
                    if (!b.IsLegal(mv)) { aiOk = false; break; }
                    b = b.Play(mv);
                }
                if (!b.IsGameOver) aiOk = false;
                aiGames++;
                if (b.Winner == Rules.Black) wins[ids[i]]++;
                else if (b.Winner == Rules.White) wins[ids[j]]++;
                else draws++;
                timeSum[ids[i]] += black.TotalTime; moveSum[ids[i]] += black.MovesMade;
                timeSum[ids[j]] += white.TotalTime; moveSum[ids[j]] += white.MovesMade;
            }
        tot.Stop();
        allOk &= aiOk;
        sb.Append($"[{(aiOk ? "PASS" : "FAIL")}] AI vs AI: {aiGames} games at depth 3 finished with only legal moves in {tot.Elapsed.TotalSeconds:0.0} s. Wins:");
        foreach (string id in ids) sb.Append($" {id}={wins[id]}");
        sb.AppendLine($" draws={draws}");
        sb.Append("       Average time per move:");
        foreach (string id in ids) sb.Append($" {id}={(moveSum[id] > 0 ? timeSum[id] / moveSum[id] * 1000.0 : 0):0.0} ms");
        sb.AppendLine();

        // 4) depth-4 speed check from the start position (default game depth)
        var d4 = new MinimaxAgent("H4", 4, 7);
        Board mid = Board.Initial;
        var r2 = new System.Random(5);
        for (int k = 0; k < 20 && !mid.IsGameOver; k++)
        {
            var lm = mid.LegalMoves();
            mid = lm.Count == 0 ? mid.PassTurn() : mid.Play(lm[r2.Next(lm.Count)]);
        }
        d4.ChooseMove(mid);
        sb.AppendLine($"[INFO] Depth-4 H4 move in a 20-ply middlegame: {d4.TotalTime * 1000.0:0.0} ms, {d4.Nodes} nodes");

        sb.AppendLine(allOk ? "OTHELLO SELF-TEST RESULT: PASS" : "OTHELLO SELF-TEST RESULT: FAIL");
        report = sb.ToString();
        return allOk;
    }

    // ------------------------------------------------------------------ build
    [MenuItem("Tools/Othello/Build Windows Player", priority = 21)]
    public static void BuildWindowsMenu()
    {
        string path = BuildWindows(out string summary);
        Debug.Log(summary);
        if (path != null) EditorUtility.RevealInFinder(path);
    }

    public static void BuildWindowsBatch()
    {
        string path = BuildWindows(out string summary);
        Debug.Log(summary);
        EditorApplication.Exit(path != null ? 0 : 4);
    }

    static string BuildWindows(out string summary)
    {
        string project = Path.GetDirectoryName(Application.dataPath);
        string exe = Path.Combine(project, "Build", "EmeraldArena", "Othello3D.exe");   // the first build in Build/Windows is kept
        PlayerSettings.productName = "Othello 3D - Emerald Strategy Arena";
        EmeraldArenaSetup.CopyResultsToStreamingAssets();
        PlayerSettings.companyName = "CSE4383";
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.resizableWindow = true;
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = exe,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        summary = "OTHELLO BUILD: " + report.summary.result + ", " + report.summary.totalErrors + " errors, " +
                  (report.summary.totalSize / (1024 * 1024)) + " MB, " + exe;
        return report.summary.result == BuildResult.Succeeded ? exe : null;
    }
}
#endif
