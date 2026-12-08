using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.UI
{
    public static class ButtonOrder
    {
        public static void ConfirmRight(Button confirm, Button cancel)
        {
            if (confirm == null || cancel == null) return;
            var a = (RectTransform)confirm.transform; var b = (RectTransform)cancel.transform;
            if (a.parent != b.parent || a.anchoredPosition.x > b.anchoredPosition.x) { Navigate(cancel, confirm); return; }
            Swap(a, b);
            Swap(a.parent.Find(a.name + " shadow") as RectTransform, a.parent.Find(b.name + " shadow") as RectTransform);
            Navigate(cancel, confirm);
        }

        static void Swap(RectTransform confirm, RectTransform cancel)
        {
            if (confirm == null || cancel == null) return;
            float W(RectTransform r) => r.rect.width * r.localScale.x;
            float Left(RectTransform r) => r.anchoredPosition.x - W(r) * r.pivot.x;
            float left = Mathf.Min(Left(confirm), Left(cancel)), right = Mathf.Max(Left(confirm) + W(confirm), Left(cancel) + W(cancel));
            cancel.anchoredPosition = new Vector2(left + W(cancel) * cancel.pivot.x, cancel.anchoredPosition.y);
            confirm.anchoredPosition = new Vector2(right - W(confirm) * (1 - confirm.pivot.x), confirm.anchoredPosition.y);
        }

        static void Navigate(Button left, Button right)
        {
            var n = left.navigation; if (n.mode != Navigation.Mode.Explicit) return;
            n.selectOnRight = right; n.selectOnLeft = right; left.navigation = n;
            var m = right.navigation; m.selectOnLeft = left; m.selectOnRight = left; right.navigation = m;
        }
    }
}
