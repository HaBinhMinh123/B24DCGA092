using MineDemo.Mining;
using MineDemo.Progression;
using MineDemo.VFX;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.UI
{
    public static class ScreenFeedback
    {
        private static HarvestProgressDisplay progress;
        private static RectTransform progressRoot;
        private static Canvas progressCanvas;
        private static ItemReceivedDisplay received;
        public const float ProgressScale = .42f, PopupScale = .65f;

        public static bool ProgressVisible { get; private set; }
        public static float ProgressValue { get; private set; }
        public static string ProgressLabel { get; private set; }
        public static int ItemsShown { get; private set; }
        public static string LastItem { get; private set; }

        public static bool ShowProgress(string label, Vector3 worldAnchor)
        {
            if (!EnsureProgress()) return false;
            progress.Show(label); ProgressLabel = label; ProgressVisible = true; ProgressValue = 0;
            Place(worldAnchor);
            return true;
        }

        public static void SetProgress(float value, Vector3 worldAnchor)
        {
            if (progress == null || !ProgressVisible) return;
            ProgressValue = Mathf.Clamp01(value); progress.SetProgress(ProgressValue); Place(worldAnchor);
        }

        public static void HideProgress()
        {
            ProgressVisible = false;
            if (progress != null) progress.Hide();
        }

        private static bool EnsureProgress()
        {
            if (progress != null) return true;
            var prefab = FeedbackUILibrary.Instance != null ? FeedbackUILibrary.Instance.harvestProgress : null;
            if (prefab == null) return false;
            var go = new GameObject("Task Progress Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            progressCanvas = go.GetComponent<Canvas>(); progressCanvas.renderMode = RenderMode.ScreenSpaceOverlay; progressCanvas.sortingOrder = 205;
            var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720) / ProgressScale; scaler.matchWidthOrHeight = .5f;
            progress = Object.Instantiate(prefab, go.transform, false).GetComponent<HarvestProgressDisplay>();
            progressRoot = (RectTransform)progress.transform;
            progressRoot.anchorMin = progressRoot.anchorMax = progressRoot.pivot = new Vector2(.5f, 0);
            progress.Hide();
            return progress != null;
        }

        private static void Place(Vector3 world)
        {
            var cam = Camera.main;
            if (cam == null || progressRoot == null) return;
            var canvasRect = (RectTransform)progressCanvas.transform;
            Vector2 screen = cam.WorldToScreenPoint(world);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out var local)) return;
            var half = canvasRect.rect.size * .5f; var size = progressRoot.rect.size;
            local.x = Mathf.Clamp(local.x, -half.x + size.x * .5f + 8, half.x - size.x * .5f - 8);
            local.y = Mathf.Clamp(local.y, -half.y + 8, half.y - size.y - 8);
            progressRoot.anchorMin = progressRoot.anchorMax = new Vector2(.5f, .5f);
            progressRoot.anchoredPosition = local;
        }

        public static Vector3 Head(Transform player) => player != null ? player.position + Vector3.up * 1.5f : Vector3.zero;

        public static void ItemReceived(ResourceDefinition item, int count)
        {
            if (item == null || count <= 0) return;
            if (received == null)
            {
                var prefab = FeedbackUILibrary.Instance != null ? FeedbackUILibrary.Instance.itemReceived : null;
                if (prefab == null) return;
                received = Object.Instantiate(prefab).GetComponentInChildren<ItemReceivedDisplay>(true);
                if (received == null) return;
                received.worldCamera = Camera.main;
                received.headOffset = new Vector3(0, 2.3f, 0);
                var popupScaler = received.GetComponentInParent<CanvasScaler>(true);
                if (popupScaler != null && popupScaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize) popupScaler.referenceResolution /= PopupScale;
                else if (received.canvas != null) received.canvas.scaleFactor *= PopupScale;
            }
            var player = Object.FindAnyObjectByType<MineDemo.Player.PlayerInputController>();
            var theme = UiTheme.Instance;
            var icon = theme != null ? theme.IconFor(item) : item.Sprite;
            string name = UiTheme.NameFor(item);
            var anchor = player != null ? player.transform : null;
            received.Show(icon != null ? icon : item.Sprite, name, count, anchor, anchor != null ? anchor.position : Vector3.zero);
            ItemsShown++; LastItem = name + " x" + count;
        }
    }
}
