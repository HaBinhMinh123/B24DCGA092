using System.Collections.Generic;
using MineDemo.VFX;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.UI
{
    public static class ShopMenu
    {
        public static void Bind(CommercePanelDisplay view, CommercePanelDisplay.Item[] items)
        {
            view.items = items;
            var buttons = new List<Button>(view.itemButtons); var frames = new List<Image>(view.selectionFrames);
            var template = buttons.Count > 0 ? buttons[0] : null;
            if (template == null) return;
            var content = (RectTransform)template.transform.parent;
            while (buttons.Count < items.Length)
            {
                var copy = Object.Instantiate(template.gameObject, content, false); copy.name = "Card " + buttons.Count;
                buttons.Add(copy.GetComponent<Button>()); frames.Add(copy.GetComponent<Image>());
            }
            view.itemButtons = buttons.ToArray(); view.selectionFrames = frames.ToArray();
            int rows = 1;
            for (int i = 0; i < view.itemButtons.Length; i++)
            {
                var rt = (RectTransform)view.itemButtons[i].transform;
                rt.anchoredPosition = view.selling ? new Vector2(-364 + i % 8 * 104, 68 - i / 8 * 68) : new Vector2(-318 + i * 212, 0);
                if (view.selling) rows = Mathf.Max(rows, i / 8 + 1);
                if (i < items.Length) Card(rt, items[i], view.selling);
            }
            if (view.selling) content.sizeDelta = new Vector2(content.sizeDelta.x, Mathf.Max(208, rows * 68 + 4));
            else content.sizeDelta = new Vector2(Mathf.Max(848, items.Length * 212 + 4), content.sizeDelta.y);
        }

        private static void Card(RectTransform card, CommercePanelDisplay.Item item, bool selling)
        {
            foreach (var t in card.GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "Item icon": if (t.TryGetComponent(out Image icon)) { icon.sprite = item.icon; icon.enabled = item.icon != null; } break;
                    case "Item name": Set(t, item.name); break;
                    case "Stock": Set(t, item.status); if (t.TryGetComponent(out TMP_Text s)) s.color = item.available ? new Color(.67f, .74f, .57f) : new Color(.82f, .61f, .51f); break;
                    case "Price": Set(t, item.unitPrice.ToString("N0")); break;
                    case "Quantity": if (selling) Set(t, item.quantityLimit.ToString()); break;
                    case "Unavailable stamp": t.gameObject.SetActive(!item.available); break;
                    case "Stamp": t.gameObject.SetActive(!item.available); Set(t, item.status.ToUpperInvariant()); break;
                }
            }
        }

        private static void Set(Transform t, string text) { if (t.TryGetComponent(out TMP_Text label)) label.text = text; }
    }
}
