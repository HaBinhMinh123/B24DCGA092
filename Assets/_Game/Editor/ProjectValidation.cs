using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.UI;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ProjectValidation
{
    static string Output => Environment.GetEnvironmentVariable("MINE_DEMO_VALIDATION_OUTPUT") ??
        Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Validation"));
    static string[] Scenes => EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
    const string SmokeKey = "MineDemo.Validation.PlayModeSmoke";
    static double smokeStarted;
    static int smokeStage;
    static double smokeStageStarted;
    static float smokeVolume;
    static bool smokeMuted, smokeReducedMotion, smokePreferencesCaptured;

    static ProjectValidation()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (!SessionState.GetBool(SmokeKey, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                smokeStarted = EditorApplication.timeSinceStartup;
                smokeStage = 0;
                EditorApplication.update += TickSmoke;
            }
        };
    }
    public static void PlayModeSmoke()
    {
        CheckSceneList();
        Directory.CreateDirectory(Output);
        EditorSceneManager.OpenScene(Scenes[0]);
        SessionState.SetBool(SmokeKey, true);
        smokePreferencesCaptured = false;
        EditorApplication.EnterPlaymode();
    }
    static void TickSmoke()
    {
        double elapsed = EditorApplication.timeSinceStartup - smokeStarted;
        if (elapsed > 30) { FinishSmoke(false, "MainMenu → Hub timed out."); return; }
        if (elapsed < 1 || !EditorApplication.isPlaying) return;
        try
        {
            if (smokeStage == 0)
            {
                smokeVolume=GamePreferences.Volume;smokeMuted=GamePreferences.Muted;smokeReducedMotion=GamePreferences.ReducedMotion;smokePreferencesCaptured=true;
                GamePreferences.SetMuted(false);
                if (SceneManager.GetActiveScene().name != "MainMenuScene") throw new Exception("Incorrect starting scene.");
                UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.name == "Settings Button").onClick.Invoke();
                smokeStage = 1;
            }
            else if (smokeStage == 1)
            {
                if (UnityEngine.Object.FindObjectsByType<MainMenuSettingsUI>(FindObjectsSortMode.None).Length != 1)
                    throw new Exception("Figma Settings did not open.");
                var slider = UnityEngine.Object.FindObjectsByType<Slider>(FindObjectsSortMode.None).Single();
                slider.value = 0.55f;
                if (Mathf.Abs(AudioListener.volume - 0.55f) > 0.01f) throw new Exception("Master volume is not bound.");
                UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.name == "Reduce Motion Toggle").onClick.Invoke();
                if (PanelMotion.ReduceMotion==smokeReducedMotion) throw new Exception("Reduced motion did not toggle.");
                UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.name == "Settings Back").onClick.Invoke();
                smokeStageStarted = EditorApplication.timeSinceStartup;
                smokeStage = 2;
            }
            else if (smokeStage == 2 && EditorApplication.timeSinceStartup - smokeStageStarted > 1.0)
            {
                if (UnityEngine.Object.FindObjectsByType<MainMenuSettingsUI>(FindObjectsSortMode.None).Length != 0)
                    throw new Exception("Figma Settings did not close.");
                UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.name == "Play Button").onClick.Invoke();
                smokeStage = 3;
            }
            else if (smokeStage == 3 && SceneManager.GetActiveScene().name == "HubScene" &&
                UnityEngine.Object.FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None).Length > 0)
            {
                if (UnityEngine.Object.FindObjectsByType<GameSession>(FindObjectsSortMode.None).Length != 1 ||
                    UnityEngine.Object.FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None).Length != 1 ||
                    UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length != 1)
                    throw new Exception("Duplicate/missing runtime owner, Player or EventSystem.");
                FinishSmoke(true, "Editor Play Mode: Figma Settings open/volume/reduced motion/close; MainMenu → PLAY → Hub; one GameSession, Player and EventSystem.");
            }
        }
        catch (Exception e) { FinishSmoke(false, e.ToString()); }
    }
    static void FinishSmoke(bool pass, string message)
    {
        if(smokePreferencesCaptured)
        {GamePreferences.SetVolume(smokeVolume);GamePreferences.SetMuted(smokeMuted);GamePreferences.SetReducedMotion(smokeReducedMotion);GamePreferences.Save();smokePreferencesCaptured=false;}
        SessionState.SetBool(SmokeKey, false);
        EditorApplication.update -= TickSmoke;
        File.WriteAllText(Path.Combine(Output, "EditorPlayMode.txt"), (pass ? "PASS: " : "FAIL: ") + message);
        EditorApplication.Exit(pass ? 0 : 1);
    }
    static void CheckSceneList()
    {
        var names = new[]{"MainMenuScene", "HubScene", "HuntScene", "RestaurantScene", "HomeScene"};
        if (!Scenes.Select(Path.GetFileNameWithoutExtension).SequenceEqual(names))
            throw new Exception("Expected five enabled demo scenes (MainMenu first, HomeScene last).");
        foreach (string path in Scenes) if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
            throw new Exception("Missing build scene: " + path);
    }
    [MenuItem("Game/Validation/Audit Saved Assets")]
    public static void AuditFromMenu()
    {
        for(int i=0;i<SceneManager.sceneCount;i++)
            if(SceneManager.GetSceneAt(i).isDirty)
            {Debug.LogWarning("Save your scene edits before auditing saved assets. No scene was opened or changed.");return;}
        var setup=EditorSceneManager.GetSceneManagerSetup();
        try {Audit();}
        finally {EditorSceneManager.RestoreSceneManagerSetup(setup);}
    }
    public static void Audit()
    {
        CheckSceneList();
        Directory.CreateDirectory(Output);
        var report = new StringBuilder();
        var ownedAssets = Scenes.Concat(AssetDatabase.FindAssets("t:Prefab", new[]{"Assets/_Game"})
            .Concat(AssetDatabase.FindAssets("t:ScriptableObject", new[]{"Assets/_Game"})).Select(AssetDatabase.GUIDToAssetPath)).ToArray();
        foreach (string path in AssetDatabase.GetDependencies(ownedAssets, true))
        {
            if (!File.Exists(path) || !new[]{".unity", ".prefab", ".asset", ".mat", ".controller", ".anim"}.Contains(Path.GetExtension(path))) continue;
            string text = File.ReadAllText(path);
            foreach (Match match in Regex.Matches(text, @"guid: ([0-9a-f]{32})"))
            {
                string guid = match.Groups[1].Value;
                if (!guid.StartsWith("0000000000000000") && string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(guid)))
                    throw new Exception("Unresolved asset GUID: " + path + " → " + guid);
            }
        }
        foreach (string path in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(path);
            foreach (var root in scene.GetRootGameObjects()) InspectHierarchy(root);
            report.AppendLine("PASS: " + path + " — no missing components, prefabs or serialized references.");
        }
        int prefabs = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[]{"Assets/_Game"}))
        {
            InspectHierarchy(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)));
            prefabs++;
        }
        foreach (string guid in AssetDatabase.FindAssets("t:ScriptableObject", new[]{"Assets/_Game"}))
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
                if (asset != null) InspectReferences(asset);
        Resources.Load<GameSessionConfiguration>("GameSessionConfiguration").Validate();
        report.AppendLine("PASS: " + prefabs + " custom prefabs and all custom data asset references.");
        File.WriteAllText(Path.Combine(Output, "AssetAudit.txt"), report.ToString());
        Debug.Log(report.ToString());
    }
    static void InspectHierarchy(GameObject root)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (PrefabUtility.IsPrefabAssetMissing(t.gameObject)) throw new Exception("Missing prefab: " + t.name);
            foreach (var c in t.GetComponents<Component>())
            {
                if (c == null) throw new Exception("Missing script/component: " + t.name);
                InspectReferences(c);
            }
        }
    }
    static void InspectReferences(UnityEngine.Object obj)
    {
        var so = new SerializedObject(obj);
        var p = so.GetIterator();
        while (p.Next(true))
            if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == null && p.objectReferenceInstanceIDValue != 0)
                throw new Exception("Broken serialized reference: " + obj.name + "." + p.propertyPath);
    }
    [MenuItem("Game/Validation/Build Development Demo")]
    public static void BuildDemo() => Build("Delivery", null);
    [MenuItem("Game/Validation/Build Release Game")]
    public static void BuildRelease() => Build("Release", null, "GameSanBan.exe", BuildOptions.None);
    static void Build(string folder, string define, string exe = "MiningDemo.exe", BuildOptions mode = BuildOptions.Development)
    {
        CheckSceneList();
        var options = new BuildPlayerOptions
        {
            scenes = Scenes,
            locationPathName = Path.Combine(Output, folder, exe),
            target = BuildTarget.StandaloneWindows64,
            options = mode,
            extraScriptingDefines = define == null ? Array.Empty<string>() : new[]{define}
        };
        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed: " + report.summary.result);
        Debug.Log("Build " + folder + ": " + report.summary.totalErrors + " errors, " + report.summary.totalWarnings + " warnings.");
    }
}
