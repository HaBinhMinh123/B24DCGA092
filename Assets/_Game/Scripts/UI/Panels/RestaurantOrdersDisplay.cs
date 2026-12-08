using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class RestaurantOrdersDisplay : MonoBehaviour
    {
        public enum Stage { Waiting, Cooking, Ready, Pour, Carrying }

        public struct Order
        {
            public string recipeId, name;
            public Sprite icon;
            public int quantity;
            public bool drink;
            public Stage stage;
        }

        [Serializable]
        public sealed class Row
        {
            public GameObject root;
            public Image icon, stripe, progress;
            public TMP_Text dish, status, quantity;
        }

        public GameObject board;
        public TMP_Text count, overflow;
        public Sprite beerIcon, boarSteakIcon;
        public Row[] rows;
        public const int Header = 41;
        public const int RowStep = 45;
        bool hasOrders, pourOpen;

        static readonly (string Text, Color32 Color)[] Stages =
        {
            ("Chờ bếp", new Color32(197, 173, 132, 255)),
            ("Đang nấu", new Color32(245, 184, 99, 255)),
            ("Ở quầy", new Color32(163, 204, 130, 255)),
            ("Cần rót", new Color32(227, 185, 105, 255)),
            ("Đang mang", new Color32(146, 200, 189, 255))
        };

        public void SetOrders(bool serving, IReadOnlyList<Order> orders)
        {
            int visible = 0;
            long total = 0, remaining = 0;
            if (serving && orders != null)
            {
                for (int i = 0; i < orders.Count; i++)
                {
                    var order = orders[i];
                    if (order.quantity <= 0) continue;
                    total += order.quantity;
                    if (visible < rows.Length) Show(rows[visible++], order);
                    else remaining += order.quantity;
                }
            }
            for (int i = visible; i < rows.Length; i++) rows[i].root.SetActive(false);

            hasOrders = total > 0;
            count.text = total.ToString();
            overflow.gameObject.SetActive(remaining > 0);
            if (remaining > 0)
            {
                overflow.text = $"+{remaining} món đang chờ";
                overflow.rectTransform.anchoredPosition = new Vector2(10, -Header - visible * RowStep);
            }
            float height = Header + visible * RowStep + 5 + (remaining > 0 ? 24 : 0);
            ((RectTransform)board.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            RefreshVisibility();
        }

        public void SetPourOpen(bool open)
        {
            if (pourOpen == open) return;
            pourOpen = open;
            RefreshVisibility();
        }

        void RefreshVisibility() => board.SetActive(hasOrders && !pourOpen);

        void Show(Row row, Order order)
        {
            row.root.SetActive(true);
            row.icon.sprite = order.drink || order.stage == Stage.Pour ? beerIcon :
                order.recipeId == "boar_steak" && boarSteakIcon ? boarSteakIcon : order.icon;
            row.icon.enabled = row.icon.sprite != null;
            row.dish.text = order.name;
            row.quantity.text = order.quantity > 1 ? $"×{order.quantity}" : "";
            int index = (int)order.stage;
            var style = Stages[index >= 0 && index < Stages.Length ? index : 0];
            row.status.text = style.Text;
            row.status.color = row.stripe.color = style.Color;
            row.progress.transform.parent.gameObject.SetActive(order.stage == Stage.Cooking);
            row.progress.fillAmount = 0;
        }

        public void SetCookingProgress(float progress)
        {
            float fraction = float.IsNaN(progress) ? 0 : Mathf.Clamp01(progress);
            foreach (var row in rows)
            {
                if (row.root.activeSelf && row.progress.transform.parent.gameObject.activeSelf)
                    row.progress.fillAmount = fraction;
            }
        }
    }
}
