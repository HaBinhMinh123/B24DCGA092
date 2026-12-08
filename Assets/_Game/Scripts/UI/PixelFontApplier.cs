using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MineDemo.UI
{
    public sealed class PixelFontApplier : MonoBehaviour
    {
        static PixelFontApplier instance;
        readonly HashSet<int> done = new HashSet<int>();
        float next;
        TMP_FontAsset regular;
        Font legacy, legacyStrong;
        public static int Applied { get; private set; }
        const bool legacyToo = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var lib = FeedbackUILibrary.Instance;
            if (lib == null || lib.pixelRegular == null) return;
            var go = new GameObject("Pixel Font Applier");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PixelFontApplier>();
            instance.regular = lib.pixelRegular; instance.legacy = lib.pixelLegacy; instance.legacyStrong = lib.pixelLegacyStrong != null ? lib.pixelLegacyStrong : lib.pixelLegacy;
            SceneManager.sceneLoaded += (_, __) => { if (instance != null) { instance.FontAll(); instance.Scan(); } };
            instance.FontAll(); instance.Scan();
            Canvas.willRenderCanvases += () => { if (instance != null) instance.FontNewTexts(); };
        }

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + .2f;
            Scan();
        }
        void FontAll() { foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (t != null && fonted.Add(t.GetInstanceID()) && t.font != null && !t.font.name.StartsWith("HunterPixel")) t.font = regular; }

        static readonly HashSet<int> kept = new HashSet<int>();
        public static void Keep(TMP_Text t) { if (t != null) kept.Add(t.GetInstanceID()); }

        public void Scan()
        {
            foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)) Fix(t);
            if (legacy == null || !legacyToo) return;
            foreach (var t in FindObjectsByType<Text>(FindObjectsSortMode.None)) FixLegacy(t);
        }

        readonly Dictionary<int, int> legacyAuthored = new Dictionary<int, int>();
        void FontNewTexts()
        {
            foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
                if (t != null && !kept.Contains(t.GetInstanceID()) && fonted.Add(t.GetInstanceID()) && t.font != null && !t.font.name.StartsWith("HunterPixel")) t.font = regular;
            if (legacy == null || !legacyToo) return;
            foreach (var t in FindObjectsByType<Text>(FindObjectsSortMode.None))
            {
                if (t == null || legacyAuthored.ContainsKey(t.GetInstanceID())) continue;
                legacyAuthored[t.GetInstanceID()] = t.resizeTextForBestFit ? t.resizeTextMaxSize : t.fontSize;
                bool bold = t.fontStyle == FontStyle.Bold || t.fontStyle == FontStyle.BoldAndItalic;
                t.font = bold ? legacyStrong : legacy;
                if (bold) t.fontStyle = FontStyle.Normal;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                if (!t.TryGetComponent<PixelTextLift>(out _)) t.gameObject.AddComponent<PixelTextLift>();
                FixLegacy(t);
            }
        }

        static float ScreenPixels(Canvas canvas, float lossy)
        {
            if (canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay) return lossy;
            var cam = canvas.rootCanvas.worldCamera != null ? canvas.rootCanvas.worldCamera : Camera.main;
            if (cam == null || !cam.orthographic || cam.orthographicSize <= 0) return lossy;
            return lossy * Screen.height / (2 * cam.orthographicSize);
        }

        void FixLegacy(Text t)
        {
            if (t == null || !t.isActiveAndEnabled || !legacyAuthored.TryGetValue(t.GetInstanceID(), out int authored)) return;
            int id = t.GetInstanceID();
            var motion = t.GetComponentInParent<MineDemo.VFX.WindowMotion>();
            float px = Mathf.Abs(t.transform.lossyScale.x);
            if (motion != null && motion.IsRunning && motion.content != null && Mathf.Abs(motion.content.localScale.x) > .05f) px /= Mathf.Abs(motion.content.localScale.x);
            px = ScreenPixels(t.canvas, px);
            if (px < .05f) return;
            int sig = Signature(t.text, t.rectTransform.rect, px);
            if (fittedFor.TryGetValue(id, out int was) && was == sig) return;
            fittedFor[id] = sig; done.Add(id);
            bool ui = t.canvas != null;
            if (ui)
            {
                float ref720 = Screen.height / 720f, step = 8, min = Mathf.Max(16, Mathf.Round(16 * ref720 / step) * step);
                float wanted = authored * px; bool grown = wanted / ref720 < GrowBelow;
                if (wanted / ref720 >= CaptionBelow && grown) wanted = Mathf.Min(wanted * Grow, 24 * ref720);
                float top = Mathf.Max(min, Mathf.Floor(wanted / step + .5f) * step);
                t.resizeTextForBestFit = false;
                float chosen = min; bool found = false; var box = t.rectTransform.rect;
                for (float s = top; s >= min; s -= step)
                {
                    t.fontSize = Mathf.RoundToInt(s / px);
                    var settings = t.GetGenerationSettings(new Vector2(box.width, 0));
                    float w = t.cachedTextGeneratorForLayout.GetPreferredWidth(t.text, settings) / t.pixelsPerUnit;
                    float h = t.cachedTextGeneratorForLayout.GetPreferredHeight(t.text, t.GetGenerationSettings(new Vector2(box.width, 0))) / t.pixelsPerUnit;
                    bool fits = (t.horizontalOverflow == HorizontalWrapMode.Wrap || w <= box.width + 1) && h <= Mathf.Max(s / px * 1.45f, box.height * 1.3f + 4);
                    if (fits) { chosen = s; found = true; break; }
                }
                t.fontSize = Mathf.RoundToInt(chosen / px);
                if (!found && t.horizontalOverflow == HorizontalWrapMode.Wrap && t.text != null && !t.text.Contains("\n") && box.height < chosen / px * 2.2f)
                    t.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            Applied++;
        }

        public static void ApplyNow(Transform root)
        {
            if (instance == null || root == null) return;
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true)) instance.Fix(t);
        }

        readonly HashSet<int> fonted = new HashSet<int>();
        readonly Dictionary<int, (float size, TextOverflowModes overflow)> authored = new Dictionary<int, (float, TextOverflowModes)>();
        readonly Dictionary<int, int> fittedFor = new Dictionary<int, int>();
        const float Grow = 1.25f, CaptionBelow = 13, GrowBelow = 20;
        public static float Lower = .12f;
        readonly Dictionary<int, Vector4> authoredMargin = new Dictionary<int, Vector4>();
        readonly HashSet<TMP_Text> spilling = new HashSet<TMP_Text>();
        public static bool Spills(TMP_Text t) => instance != null && t != null && instance.spilling.Contains(t);
        public static string[] Spilling
        {
            get
            {
                var list = new List<string>();
                if (instance != null) foreach (var x in instance.spilling) if (x != null && x.isActiveAndEnabled) list.Add(Path(x.transform) + " \"" + x.text.Replace('\n', ' ') + "\"");
                return list.ToArray();
            }
        }
        static string Path(Transform t) { string p = t.name; for (int i = 0; i < 3 && t.parent != null; i++) { t = t.parent; p = t.name + "/" + p; } return p; }
        void Fix(TMP_Text t)
        {
            if (t == null) return;
            int id = t.GetInstanceID();
            if (kept.Contains(id)) return;
            if (fonted.Add(id) && t.font != null && !t.font.name.StartsWith("HunterPixel")) t.font = regular;
            if (!t.isActiveAndEnabled) return;
            var motion = t.GetComponentInParent<MineDemo.VFX.WindowMotion>();
            if (motion != null && motion.IsRunning) return;
            float px = Mathf.Abs(t.transform.lossyScale.x);
            if (px < .05f) return;
            bool ui = t.canvas != null && t.canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay;
            if (!ui) { if (done.Add(id)) Applied++; return; }
            if (!authored.TryGetValue(id, out var a)) authored[id] = a = (t.enableAutoSizing ? t.fontSizeMax : t.fontSize, t.overflowMode);
            var box = t.rectTransform.rect;
            int sig = Signature(t.text, box, px);
            if (fittedFor.TryGetValue(id, out int was) && was == sig) return;
            fittedFor[id] = sig;
            float ref720 = Screen.height / 720f, step = 8;
            float min = Mathf.Max(16, Mathf.Round(16 * ref720 / step) * step);
            float wanted = a.size * px;
            bool grown = wanted / ref720 < GrowBelow;
            if (wanted / ref720 >= CaptionBelow && wanted / ref720 < GrowBelow) wanted = Mathf.Min(wanted * Grow, 24 * ref720);
            float top = Mathf.Max(min, Mathf.Floor(wanted / step + .5f) * step);
            t.enableAutoSizing = false;
            float chosen = min; bool fits = false;
            bool tall = false;
            for (float s = top; s >= min; s -= step) if (Fits(t, s / px, box, out tall)) { chosen = s; fits = true; break; }
            t.fontSize = Mathf.Round(chosen / px * 100) / 100;
            if (!authoredMargin.TryGetValue(id, out var m)) authoredMargin[id] = m = t.margin;
            float down = t.fontSize * Lower;
            t.margin = m + new Vector4(0, down, 0, -down);
            bool cuts = a.overflow == TextOverflowModes.Truncate || a.overflow == TextOverflowModes.Ellipsis || a.overflow == TextOverflowModes.Masking;
            t.overflowMode = cuts && (!fits || tall) ? TextOverflowModes.Overflow : a.overflow;
            if (fits)
            {
                t.ForceMeshUpdate(); if (t.isTextOverflowing) { t.margin = m; t.ForceMeshUpdate(); }
                while (t.isTextOverflowing && chosen - step >= min) { chosen -= step; t.fontSize = Mathf.Round(chosen / px * 100) / 100; t.ForceMeshUpdate(); }
            }
            if (fits) spilling.Remove(t); else spilling.Add(t);
            if (done.Add(id)) Applied++;
        }

        static int Signature(string text, Rect box, float px) =>
            ((text != null ? text.GetHashCode() : 0) * 397) ^ Mathf.RoundToInt(box.width * 4) * 31 ^ Mathf.RoundToInt(box.height * 4) * 7919 ^ Mathf.RoundToInt(px * 1000) ^ Screen.height * 104729;

        static bool Fits(TMP_Text t, float size, Rect box, out bool tall)
        {
            tall = false;
            if (string.IsNullOrEmpty(t.text) || box.width < 2) return true;
            float old = t.fontSize; t.fontSize = size;
            bool wraps = t.textWrappingMode != TextWrappingModes.NoWrap;
            var need = t.GetPreferredValues(t.text, wraps ? box.width : 99999, 99999);
            t.fontSize = old;
            tall = box.height >= 2 && need.y > box.height;
            float oneLine = size * 22f / 16f * 1.05f;
            return need.x <= box.width + 1 && (box.height < 2 || need.y <= Mathf.Max(oneLine, box.height * 1.3f + 4));
        }
    }
}
