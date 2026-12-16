#if UNITY_EDITOR
// EmeraldCommandRunner.cs - lets the same setup / self-test / build steps that run in batch mode also run
// inside an already-open editor: write one command (setup | selftest | build) into Temp/emerald_cmd.txt
// and the result is written to Temp/emerald_result.txt. Nothing runs unless that file is created.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class EmeraldCommandRunner
{
    static double next;
    static string Cmd => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", "emerald_cmd.txt");
    static string Result => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", "emerald_result.txt");

    static EmeraldCommandRunner()
    {
        if (Application.isBatchMode) return;
        EditorApplication.update += Poll;
    }

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup < next) return;
        next = EditorApplication.timeSinceStartup + 1.0;
        if (!File.Exists(Cmd) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        string cmd = File.ReadAllText(Cmd).Trim();
        File.Delete(Cmd);
        string outp;
        try
        {
            if (cmd == "setup")
            {
                var s = EditorSceneManager.GetActiveScene();
                if (s.isDirty) outp = "REFUSED: the open scene '" + s.name + "' has unsaved changes.";
                else outp = EmeraldArenaSetup.Setup();
            }
            else if (cmd == "selftest") { OthelloTools.RunSelfTestDefault(out outp); }
            else if (cmd == "build") outp = OthelloTools.BuildForRunner();
            else outp = "unknown command " + cmd;
        }
        catch (Exception e) { outp = "EXCEPTION " + e; }
        File.WriteAllText(Result, cmd + "\n" + outp + "\nEND\n");
        Debug.Log("[EmeraldCommandRunner] " + cmd + " finished");
    }
}
#endif
