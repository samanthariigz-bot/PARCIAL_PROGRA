using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class FinalProjectChecks
{
    private const string outputFolder = "C:/Users/Usuario/Documents/Codex/2026-11-02/com/work/final-project";

    [MenuItem("Tools/Final/Check menu")]
    public static void checkMenu()
    {
        MenuUI menu = UnityEngine.Object.FindFirstObjectByType<MenuUI>(FindObjectsInactive.Include);
        string report = "playing=" + EditorApplication.isPlaying + " menu=" + (menu != null);
        if (menu != null)
        {
            report += " enabled=" + menu.enabled + " active=" + menu.gameObject.activeInHierarchy +
                " start=" + menu.startPanel.activeInHierarchy + " connecting=" + menu.connecting +
                " ready=" + menu.lobbyReady + " buttons=" + menu.GetComponentsInChildren<UnityEngine.UI.Button>(true).Length;
        }
        report += " keyboard=" + (UnityEngine.InputSystem.Keyboard.current != null) + " timeScale=" + Time.timeScale;
        File.WriteAllText(outputFolder + "/menu-check.txt", report);
        Debug.Log(report);
    }

    [MenuItem("Tools/Final/Build Windows")]
    public static void buildWindows()
    {
        string target = "C:/Users/Usuario/Documents/Codex/2026-11-02/com/outputs/OldverwatchFinal/Oldverwatch.exe";
        Directory.CreateDirectory(Path.GetDirectoryName(target));
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/SampleScene.unity" },
            locationPathName = target,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        File.WriteAllText(outputFolder + "/build-result.txt", report.summary.result + " errors=" + report.summary.totalErrors);
        Debug.Log("Final build: " + report.summary.result);
    }
}
