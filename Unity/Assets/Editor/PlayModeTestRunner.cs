using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
internal static class PlayModeTestRunner
{
    private const string State = "PlayModeTest.State";
    private const string Result = "PlayModeTest.Result";
    private const string Screenshot = "Assets/PlayModeWargridCheck.png";
    private static int _frames;
    private static bool _started;
    private static Component _match;
    private static string _summary;
    private static bool _hadBots;
    private static bool _hadLevel;
    private static int _bots;
    private static int _level;

    static PlayModeTestRunner()
    {
        string state = SessionState.GetString(State, "Idle");
        if (state == "WaitingForCompile") EditorApplication.delayCall += () => {
            SessionState.SetString(State, "EnteringPlayMode");
            EditorApplication.playModeStateChanged += OnMode;
            EditorApplication.isPlaying = true;
        };
        else if (state == "EnteringPlayMode") {
            if (EditorApplication.isPlaying) StartTick();
            else EditorApplication.playModeStateChanged += OnMode;
        }
    }

    private static void OnMode(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode) return;
        EditorApplication.playModeStateChanged -= OnMode;
        StartTick();
    }

    private static void StartTick()
    {
        SessionState.SetString(State, "InPlayMode");
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        try {
            ++_frames;
            if (_frames == 4) {
                var root = GameObject.Find("Treino - Alto da Bola");
                _match = root ? root.GetComponent("Wargrid.Match") : null;
                if (!_match) throw new Exception("Match da cena AltoDaBola não encontrado");
                _hadBots = PlayerPrefs.HasKey("bots"); _bots = PlayerPrefs.GetInt("bots");
                _hadLevel = PlayerPrefs.HasKey("level"); _level = PlayerPrefs.GetInt("level");
                _started = true;
                _match.GetType().GetMethod("Begin").Invoke(_match, new object[] { 7, 1 });
            }
            if (_frames == 12) {
                var actors = (IList)_match.GetType().GetField("actors").GetValue(_match);
                int blue = 0, red = 0, mismatches = 0;
                foreach (Component actor in actors) {
                    int team = (int)actor.GetType().GetField("team", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(actor);
                    var visual = actor.transform.Find(team == 0 ? "OperadorWargrid_Animated(Clone)" : "Rubro_Animated(Clone)");
                    var skin = visual ? visual.GetComponentInChildren<SkinnedMeshRenderer>() : null;
                    if (!skin || !skin.enabled || !skin.gameObject.activeInHierarchy || !skin.sharedMesh) mismatches++;
                    else if (team == 0) blue++;
                    else red++;
                }
                _summary = "Azul (OperadorWargrid)=" + blue + "; Rubro (Rubro)=" + red + "; sem visual correto=" + mismatches + "; total=" + actors.Count;
                Debug.Log("[Test] " + _summary);
                SessionState.SetString("PlayModeTest.ScreenshotPath", Screenshot);
                ScreenCapture.CaptureScreenshot(Screenshot);
            }
            if (_frames >= 16) Finish(_summary ?? "Sem resultado");
        }
        catch (Exception e) { Finish(e.ToString()); }
    }

    private static void Finish(string summary)
    {
        EditorApplication.update -= Tick;
        if (_started) {
            if (_hadBots) PlayerPrefs.SetInt("bots", _bots); else PlayerPrefs.DeleteKey("bots");
            if (_hadLevel) PlayerPrefs.SetInt("level", _level); else PlayerPrefs.DeleteKey("level");
        }
        SessionState.SetString(Result, summary);
        SessionState.SetString(State, "Done");
        EditorApplication.isPlaying = false;
    }
}
