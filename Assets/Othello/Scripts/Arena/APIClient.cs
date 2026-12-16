// APIClient.cs - talks to the local Python AI service (Othello_AI/othello_ai/server.py, FastAPI).
// * Checks http://127.0.0.1:8765/health on start.
// * If nothing answers and the Python project is found, starts it:
//       venv\Scripts\python.exe -m uvicorn server:app --host 127.0.0.1 --port 8765
//   (hidden window) and stops it again when the game quits.
// * Status is shown on screen: "Python AI connected" or "C# fallback (Python offline)".
using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;

namespace OthelloArena
{
    public enum BackendState { Checking, Starting, Connected, Offline, Disabled }

    [Serializable]
    public class MoveRequest
    {
        public string board;
        public string to_move;
        public string heuristic;
        public int depth;
        public int seed;
    }

    [Serializable]
    public class MoveResponse
    {
        public int square;
        public string move;
        public double value;
        public long nodes;
        public int depth;
        public double ms;
        public string heuristic;
        public string engine;
    }

    public class APIClient : MonoBehaviour
    {
        public static APIClient Instance { get; private set; }
        public string baseUrl = "http://127.0.0.1:8765";
        public BackendState State { get; private set; } = BackendState.Checking;
        public string Detail { get; private set; } = "";
        public string PythonProjectDir { get; private set; }
        Process serverProcess;
        bool startedByUs;

        public bool Connected => State == BackendState.Connected;

        public string StatusLabel
        {
            get
            {
                switch (State)
                {
                    case BackendState.Connected: return "Python AI connected";
                    case BackendState.Starting: return "Starting Python AI...";
                    case BackendState.Checking: return "Checking Python AI...";
                    case BackendState.Disabled: return "C# engine (Python disabled in Settings)";
                    default: return "C# fallback (Python offline)";
                }
            }
        }

        void Awake()
        {
            Instance = this;
            PythonProjectDir = FindPythonProject();
        }

        void Start() => Reconnect();

        public void Reconnect()
        {
            StopAllCoroutines();
            if (!GameSettings.UsePython) { State = BackendState.Disabled; return; }
            StartCoroutine(ConnectRoutine());
        }

        /// <summary>Look for Othello_AI/othello_ai next to the Unity project (editor) or above the build folder.</summary>
        public static string FindPythonProject()
        {
            string over = GameSettings.PythonDirOverride;
            if (!string.IsNullOrEmpty(over) && File.Exists(Path.Combine(over, "server.py"))) return over;
            string env = Environment.GetEnvironmentVariable("OTHELLO_AI_DIR");
            if (!string.IsNullOrEmpty(env) && File.Exists(Path.Combine(env, "server.py"))) return env;
            try
            {
                var dir = new DirectoryInfo(Application.dataPath);
                for (int i = 0; i < 6 && dir != null; i++, dir = dir.Parent)
                {
                    string cand = Path.Combine(dir.FullName, "Othello_AI", "othello_ai");
                    if (File.Exists(Path.Combine(cand, "server.py"))) return cand;
                }
            }
            catch (Exception) { }
            return null;
        }

        IEnumerator ConnectRoutine()
        {
            State = BackendState.Checking;
            bool ok = false;
            yield return Health(r => ok = r);
            if (ok) { State = BackendState.Connected; Detail = "already running"; yield break; }
            if (PythonProjectDir == null) { State = BackendState.Offline; Detail = "Othello_AI/othello_ai not found"; yield break; }
            string py = Path.Combine(PythonProjectDir, "venv", "Scripts", "python.exe");
            if (!File.Exists(py)) { State = BackendState.Offline; Detail = "venv missing: run run_server.bat once"; yield break; }
            State = BackendState.Starting;
            try
            {
                var psi = new ProcessStartInfo(py, "-m uvicorn server:app --host 127.0.0.1 --port 8765")
                {
                    WorkingDirectory = PythonProjectDir,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                serverProcess = Process.Start(psi);
                startedByUs = true;
            }
            catch (Exception e)
            {
                State = BackendState.Offline; Detail = "could not start Python: " + e.Message; yield break;
            }
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 15f)
            {
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Health(r => ok = r);
                if (ok) { State = BackendState.Connected; Detail = "started by the game"; yield break; }
                if (serverProcess != null && serverProcess.HasExited) break;
            }
            State = BackendState.Offline;
            Detail = "Python service did not answer";
        }

        IEnumerator Health(Action<bool> done)
        {
            using (var req = UnityWebRequest.Get(baseUrl + "/health"))
            {
                req.timeout = 2;
                yield return req.SendWebRequest();
                done(req.result == UnityWebRequest.Result.Success && req.downloadHandler.text.Contains("\"ok\""));
            }
        }

        /// <summary>Ask the Python engine for a move. onError is called if the request fails.</summary>
        public IEnumerator RequestMove(MoveRequest body, Action<MoveResponse> onDone, Action<string> onError)
        {
            string json = JsonUtility.ToJson(body);
            using (var req = new UnityWebRequest(baseUrl + "/move", "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 60;
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    State = BackendState.Offline;
                    Detail = req.error;
                    onError(req.error);
                    yield break;
                }
                MoveResponse r = null;
                try { r = JsonUtility.FromJson<MoveResponse>(req.downloadHandler.text); }
                catch (Exception e) { onError("bad JSON: " + e.Message); yield break; }
                onDone(r);
            }
        }

        void OnApplicationQuit()
        {
            if (startedByUs && serverProcess != null)
            {
                // the venv python.exe is a launcher with a child process, so stop the whole tree
                try
                {
                    if (!serverProcess.HasExited)
                        Process.Start(new ProcessStartInfo("taskkill", "/PID " + serverProcess.Id + " /T /F") { CreateNoWindow = true, UseShellExecute = false });
                }
                catch (Exception e) { Debug.LogWarning(e.Message); }
            }
        }
    }
}
