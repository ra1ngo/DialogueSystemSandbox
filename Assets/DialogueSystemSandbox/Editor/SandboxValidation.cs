using System;
using System.IO;
using System.Linq;
using DialogueSandbox;
using DialogueSystem;
using DialogueSystem.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

[InitializeOnLoad]
public static class SandboxValidation
{
    private const string Package = "Packages/com.ra1ngo.dialogue-system/";
    private const string Scene = "Assets/DialogueSystemSandbox/Scenes/DialogueBasic.unity";
    static SandboxValidation()
    {
        EditorApplication.update += Monitor;
        Application.logMessageReceived += (text, trace, type) => {
            if (SessionState.GetBool("DialogueValidationRunning", false) && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
                File.AppendAllText("ValidationResults/errors.txt", text + "\n" + trace + "\n");
        };
    }
    private static void Require(bool condition, string text)
    {
        if (!condition) throw new Exception("ASSET FAIL: " + text);
        Debug.Log("ASSET PASS: " + text);
        File.AppendAllText("ValidationResults/assets.txt", text + "\n");
    }
    private static T Load<T>(string relative) where T : UnityEngine.Object
    {
        var result = AssetDatabase.LoadAssetAtPath<T>(Package + relative);
        Require(result != null, relative + " deserializes as " + typeof(T).Name);
        return result;
    }
    public static void Run()
    {
        Directory.CreateDirectory("ValidationResults");
        File.WriteAllText("ValidationResults/result.txt", "Running");
        SessionState.SetBool("DialogueValidationRuntimePassed", false);
        File.WriteAllText("ValidationResults/assets.txt", "Unity " + Application.unityVersion + "\n");
        File.WriteAllText("ValidationResults/errors.txt", "");
        var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(Package + "package.json");
        var expected = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "DialogueSystem"));
        Require(info != null && info.source == UnityEditor.PackageManager.PackageSource.Local &&
                string.Equals(Path.GetFullPath(info.resolvedPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                    expected, Application.platform == RuntimePlatform.WindowsEditor ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal),
            "UPM resolves adjacent DialogueSystem package");
        Require(typeof(DialogueController).Assembly.GetName().Name == "DialogueSystem.Runtime", "runtime asmdef compiled by Unity");
        var uxml = Load<VisualTreeAsset>("Runtime/Dialogue/DialogueView.uxml");
        Load<StyleSheet>("Runtime/Dialogue/DialogueView.uss");
        var panel = Load<PanelSettings>("Runtime/Dialogue/UI/PanelSettings.asset");
        Load<PanelTextSettings>("Runtime/Dialogue/UI/DialogueTextSettings.asset");
        Load<UnityEngine.TextCore.Text.TextStyleSheet>("Runtime/Dialogue/UI/DialogueTextStyles.asset");
        Load<ThemeStyleSheet>("Runtime/Dialogue/UI/UnityDefaultRuntimeTheme.tss");
        var presentation = Load<DialoguePresentationSettings>("Runtime/Dialogue/Settings/DialoguePresentations.asset");
        var timing = Load<TextTypewriterTimingSettings>("Runtime/Text/Settings/DefaultTypewriterTiming.asset");
        var prefab = Load<GameObject>("Runtime/Dialogue/UI/DialogueUI.prefab");
        Require(prefab.GetComponentsInChildren<Transform>(true).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), "prefab has no missing scripts");
        var pr = new SerializedObject(prefab.GetComponent<PanelRenderer>());
        Require(pr.FindProperty("m_PanelSettings").objectReferenceValue == panel && pr.FindProperty("sourceAsset").objectReferenceValue == uxml, "PanelRenderer references package PanelSettings and UXML");
        Require(new SerializedObject(prefab.GetComponent<DialogueView>()).FindProperty("typewriterTimingSettings").objectReferenceValue == timing, "view references package timing asset");
        foreach (var path in AssetDatabase.GetDependencies(Package + "Runtime/Dialogue/UI/DialogueUI.prefab", true))
            Require(path.StartsWith(Package) || path.StartsWith("Resources/unity_builtin_extra") || path.StartsWith("Library/unity default resources"), "prefab dependency: " + path);
        Require(new DialoguePresentationResolver(presentation).Resolve("system").Typing == DialogueTypingMode.Instant, "presentation values deserialized");
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        var host = new GameObject("Sandbox Composition");
        var input = host.AddComponent<SandboxInputAdapter>();
        var bootstrap = host.AddComponent<SandboxBootstrap>();
        bootstrap.view = instance.GetComponent<DialogueView>();
        bootstrap.presentations = presentation;
        bootstrap.input = input;
        host.AddComponent<SandboxRuntimeValidation>().bootstrap = bootstrap;
        Directory.CreateDirectory(Path.GetDirectoryName(Scene));
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), Scene);
        AssetDatabase.SaveAssets();
        SessionState.SetBool("DialogueValidationRunning", true);
        SessionState.SetFloat("DialogueValidationDeadline", (float)EditorApplication.timeSinceStartup + 180);
        EditorApplication.isPlaying = true;
    }
    private static void Monitor()
    {
        if (!SessionState.GetBool("DialogueValidationRunning", false)) return;
        if (File.Exists("ValidationResults/errors.txt") && new FileInfo("ValidationResults/errors.txt").Length > 0) { Finish(1, "runtime error; see errors.txt"); return; }
        if (EditorApplication.timeSinceStartup > SessionState.GetFloat("DialogueValidationDeadline", 0)) { Finish(2, "PlayMode timeout"); return; }
        if (EditorApplication.isPlaying && SandboxRuntimeValidation.Done)
        {
            SessionState.SetBool("DialogueValidationRuntimePassed", true);
            EditorApplication.isPlaying = false;
        }
        if (!EditorApplication.isPlayingOrWillChangePlaymode && SessionState.GetBool("DialogueValidationRuntimePassed", false))
        {
            SessionState.SetBool("DialogueValidationRunning", false);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = "ValidationResults/Build/DialogueSandbox.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development });
            File.WriteAllText("ValidationResults/build.txt", report.summary.result + " errors=" + report.summary.totalErrors + " warnings=" + report.summary.totalWarnings);
            Finish(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 3, "runtime passed; build " + report.summary.result);
        }
    }
    private static void Finish(int code, string message)
    {
        SessionState.SetBool("DialogueValidationRunning", false);
        SessionState.SetBool("DialogueValidationRuntimePassed", false);
        File.WriteAllText("ValidationResults/result.txt", code + ": " + message);
        EditorApplication.Exit(code);
    }
}
