using System.Collections.Generic;
using MineDemo.Restaurant;
using MineDemo.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.World
{
    public sealed class RecipeUnlockCards : MonoBehaviour
    {
        static RecipeUnlockCards instance;
        readonly Queue<(RecipeDefinition recipe, string source)> waiting = new Queue<(RecipeDefinition, string)>();
        RecipeUnlockDisplay view;
        public static RecipeUnlockDisplay View => instance != null ? instance.view : null;
        public static int Waiting => instance != null ? instance.waiting.Count : 0;
        public static readonly List<string> Shown = new List<string>();

        public static void Show(RecipeDefinition recipe, string source)
        {
            if (recipe == null) return;
            if (instance == null)
            {
                var go = new GameObject("Recipe Unlock Cards", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                DontDestroyOnLoad(go);
                var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 31500;
                var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
                instance = go.AddComponent<RecipeUnlockCards>();
            }
            instance.waiting.Enqueue((recipe, source));
        }

        void Update()
        {
            if (waiting.Count == 0 || !SafeNow) return;
            if (view == null)
            {
                var lib = MineDemo.UI.FeedbackUILibrary.Instance;
                if (lib == null || lib.recipeUnlocked == null) { waiting.Clear(); return; }
                var go = Instantiate(lib.recipeUnlocked, transform, false); go.name = "Recipe Unlocked";
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
                rt.anchoredPosition = new Vector2(0, 150);
                foreach (var g in go.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
                view = go.GetComponentInChildren<RecipeUnlockDisplay>(true);
                if (view == null) { Destroy(go); waiting.Clear(); return; }
            }
            while (waiting.Count > 0)
            {
                var (recipe, source) = waiting.Dequeue();
                if (view.Enqueue(recipe.Id, recipe.DisplayName, recipe.Dish, string.IsNullOrEmpty(source) ? "Đã thêm vào sổ công thức" : source)) Shown.Add(recipe.Id);
            }
        }

        static bool SafeNow
        {
            get
            {
                if (SceneTransition.IsLoading) return false;
                var curtain = SceneTransitionCurtain.Instance;
                if (curtain != null && (curtain.IsBusy || curtain.Opacity > .01f)) return false;
                var tutorial = FindAnyObjectByType<IslandTutorial>();
                return tutorial == null || !tutorial.Talking && !tutorial.Cinematic;
            }
        }
    }
}
