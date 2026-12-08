using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class EditorLightRegistryGuard
{
    static readonly List<Light2D> lights = typeof(Light2D).Assembly
        .GetType("UnityEngine.Rendering.Universal.Light2DManager")?
        .GetProperty("lights",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static)?
        .GetValue(null) as List<Light2D>;
    static double nextCheck;

    static EditorLightRegistryGuard()
    {
        EditorApplication.delayCall += Check;
        EditorApplication.update += Tick;
        EditorApplication.hierarchyChanged += Check;
        EditorSceneManager.sceneOpened += SceneOpened;
        EditorSceneManager.sceneClosed += SceneClosed;
        EditorApplication.playModeStateChanged += PlayModeChanged;
        RenderPipelineManager.beginContextRendering += BeforeRender;
    }
    static void Tick()
    {
        if(EditorApplication.timeSinceStartup<nextCheck)return;
        nextCheck=EditorApplication.timeSinceStartup+.25;
        Check();
    }
    static void SceneOpened(Scene scene,OpenSceneMode mode)=>Check();
    static void SceneClosed(Scene scene)=>Check();
    static void PlayModeChanged(PlayModeStateChange state)=>Check();
    static void BeforeRender(ScriptableRenderContext context,List<Camera> cameras)=>Check();
    static void Check()=>PruneDestroyedLights();

    public static int PruneDestroyedLights()
    {
        if(lights==null)return 0;
        int removed=0;
        for(int i=lights.Count-1;i>=0;i--)
            if(lights[i]==null){lights.RemoveAt(i);removed++;}
        if(removed>0)Debug.Log("URP 2D Editor: removed "+removed+" destroyed light reference(s) before culling.");
        return removed;
    }
}
