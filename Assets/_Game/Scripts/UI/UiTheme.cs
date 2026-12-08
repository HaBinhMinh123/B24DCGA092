using System;
using MineDemo.Mining;
using UnityEngine;

namespace MineDemo.UI
{
    [CreateAssetMenu(menuName = "Mine Demo/Figma UI Theme")]
    public sealed class UiTheme : ScriptableObject
    {
        [Serializable] private sealed class IconEntry
        {
            public string resourceId;
            public Sprite icon;
        }

        [SerializeField] private IconEntry[] resourceIcons;
        private static UiTheme instance;
        public static UiTheme Instance => instance != null ? instance : instance = Resources.Load<UiTheme>("UiTheme");
        public Sprite IconFor(ResourceDefinition resource) =>
            resource == null ? null : IconFor(resource.Id, resource.Sprite);
        public static string ReasonFor(string reason)
        {
            if (string.IsNullOrEmpty(reason)) return "";
            if (reason.Contains("Not Enough Coins")) return "Không đủ Coin để nâng cấp.";
            if (reason.Contains("Not Enough Resources")) return "Không đủ nguyên liệu.";
            if (reason.Contains("MAX LEVEL")) return "Đã đạt cấp tối đa.";
            if (reason.Contains("Out of Stock")) return "Thiếu hàng trên quầy. Bạn có thể mời khách rời đi.";
            if (reason.Contains("No customer")) return "Chưa có khách chờ thanh toán.";
            if (reason.Contains("Stand near")) return "Hãy đứng gần quầy để thanh toán.";
            if (reason.Contains("no longer")) return "Đơn hàng đã thay đổi. Hãy mở lại quầy.";
            return reason;
        }
        public static string NameFor(ResourceDefinition resource)
        {
            if (resource == null) return "";
            switch (resource.Id)
            {
                case "coal": return "Than";
                case "copper": return "Quặng đồng";
                case "iron": return "Quặng sắt";
                case "quartz": return "Thạch anh";
                case "silver": return "Bạc";
                default: return resource.DisplayName;
            }
        }
        public Sprite IconFor(string resourceId, Sprite fallback)
        {
            if (resourceIcons != null)
                foreach (var entry in resourceIcons)
                    if (entry.resourceId == resourceId && entry.icon != null) return entry.icon;
            return fallback;
        }
    }
}
