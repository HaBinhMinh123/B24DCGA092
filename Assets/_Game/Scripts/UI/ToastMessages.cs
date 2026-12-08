using MineDemo.Player;
using MineDemo.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using MineDemo.Mining;
using System.Collections.Generic;

namespace MineDemo.UI
{
    public sealed class ToastMessages : MonoBehaviour
    {
        public TMP_Text toast;
        public PlayerInventory inventory;
        [SerializeField] private UpgradeUI equipmentWorkshop;
        private GameSession game;
        private int previousCoins, previousCount;
        private float shownAt = -10;
        private Vector2 origin;
        private readonly Dictionary<string,int> counts = new Dictionary<string,int>();
        private void Start()
        {
            game = GameSession.EnsureInstance(); previousCoins = game.CurrentCoins;
            game.CoinsChanged += Coins;
            game.Upgrades.Changed += Upgraded;
            if (inventory != null) { previousCount = inventory.UsedCapacity; inventory.Changed += Items; }
            if (toast != null) { origin = toast.rectTransform.anchoredPosition; toast.text = ""; }
        }
        private void Coins() { int delta = game.CurrentCoins - previousCoins; previousCoins = game.CurrentCoins; if (delta > 0) Show("+" + delta + " Coin · Đã nhận tiền", new Color(.95f,.8f,.4f)); }
        private void Items()
        {
            int delta = inventory.UsedCapacity - previousCount; previousCount = inventory.UsedCapacity;
            string name = "đồ";
            foreach(var stack in inventory.Items)
            {
                if(stack.Item==null)continue;
                counts.TryGetValue(stack.Item.Id,out int before);
                if(stack.Quantity>before)name=UiTheme.NameFor(stack.Item);
                counts[stack.Item.Id]=stack.Quantity;
            }
            if (delta > 0) Show("+" + delta + " " + name + " · Balo " + previousCount + " / " + inventory.MaxCapacity, new Color(.65f,.92f,.82f));
        }
        private void Upgraded()
        {
            if(equipmentWorkshop!=null&&equipmentWorkshop.IsOpen)return;
            Show("NÂNG CẤP THÀNH CÔNG · Trang bị đã cải tiến", new Color(.65f,.92f,.55f));
        }
        private void Show(string message, Color color) { if (toast == null) return; toast.transform.SetAsLastSibling();toast.text = message; toast.color = color; shownAt = Time.unscaledTime; }
        private void Update()
        {
            if (toast == null) return;
            if (inventory != null && inventory.IsFull && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame &&
                inventory.GetComponent<PlayerInteraction>()?.GetCurrentTarget() is ResourcePickup &&
                !inventory.GetComponent<PlayerInputController>().GameplayBlocked)
                Show("BALO ĐẦY · thả bớt đồ hoặc về làng", new Color(1,.72f,.4f));
            float age = Time.unscaledTime - shownAt;
            toast.rectTransform.anchoredPosition = origin + (PanelMotion.ReduceMotion ? Vector2.zero : Vector2.up * Mathf.Min(16, age * 32));
            var color = toast.color; color.a = age < 2.5f ? 1 : Mathf.Clamp01((3.0f - age) / .5f); toast.color = color;
        }
        private void OnDestroy()
        {
            if (game != null) { game.CoinsChanged -= Coins; game.Upgrades.Changed -= Upgraded; }
            if (inventory != null) inventory.Changed -= Items;
        }
    }
}
