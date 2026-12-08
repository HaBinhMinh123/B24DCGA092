using UnityEngine;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent]
    public sealed class HunterBrandLayout : MonoBehaviour
    {
        bool adjusting;
        void OnEnable() => RefreshLayout();
        void OnRectTransformDimensionsChange() => RefreshLayout();

        public void RefreshLayout()
        {
            if (adjusting || !(transform.parent is RectTransform parent)) return;
            var rect = (RectTransform)transform;
            float scale = Mathf.Min(parent.rect.height / 1080, (parent.rect.width * .56f - 64) / 720);
            if (scale <= 0) return;
            adjusting = true;
            rect.anchorMin = rect.anchorMax = new Vector2(.72f, .62f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(720, 240);
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = new Vector3(scale, scale, 1);
            adjusting = false;
        }
    }
}
