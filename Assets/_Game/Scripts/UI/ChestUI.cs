using System;
using MineDemo.Mining;
using MineDemo.Player;
using MineDemo.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.UI
{
    [DisallowMultipleComponent]
    public sealed class ChestUI : MonoBehaviour
    {
        [SerializeField] private SlotInventoryUI window;
        [SerializeField] private GameObject backdrop;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text title, subtitle, stockCaption, depositHint;
        private ResourceStock stock;
        private Func<ResourceDefinition, bool> accepts;
        private string refusal;
        private PlayerInputController player;

        public bool IsOpen => window != null && window.gameObject.activeSelf;
        public string LastMessage => window != null ? window.Status : "";
        public ResourceStock Stock => stock;
        public SlotInventoryUI Window => window;
        public event Action Closed;
        private GameSession Game => GameSession.EnsureInstance();

        public static bool HomeAccepts(ResourceDefinition r) => r != null && !r.IsFood;
        public static bool PantryAccepts(ResourceDefinition r) => r != null && r.IsFood;

        public void ShowHome() => Show("RƯƠNG ĐỒ", "Cất vũ khí, quần áo, trang sức, đồ linh tinh · Đồ ăn cất ở nhà hàng", "ĐỒ TRONG RƯƠNG",
            "Kéo sang phải để cất vào rương  →", Game.HomeChest, HomeAccepts, "Đồ ăn cất ở kho thực phẩm của nhà hàng.");
        public void ShowPantry() => Show("KHO THỰC PHẨM", "Thịt, nấm, rau và quả rừng cho bếp nhà hàng", "NGUYÊN LIỆU TRONG KHO",
            "Kéo sang phải để cất vào kho  →", Game.Pantry, PantryAccepts, "Kho thực phẩm chỉ nhận đồ ăn; đồ khác cất ở rương nhà.");

        public void Show(string heading, string text, string caption, string hint, ResourceStock target, Func<ResourceDefinition, bool> filter, string refuse)
        {
            if (window == null) { Debug.LogError("ChestUI has no window; rebuild the scene.", this); return; }
            stock = target; accepts = filter; refusal = refuse;
            if (title != null) title.text = heading;
            if (subtitle != null) subtitle.text = text;
            if (stockCaption != null) stockCaption.text = caption;
            if (depositHint != null) depositHint.text = hint;
            if (!IsOpen && Player != null) Player.SetGameplayBlocked(this, true);
            window.UseChest(stock, accepts, refusal);
            if (backdrop != null) backdrop.SetActive(true);
            window.gameObject.SetActive(true);
            window.Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            window.EndDrag(); window.HideInfo();
            window.gameObject.SetActive(false);
            if (backdrop != null) backdrop.SetActive(false);
            if (Player != null) Player.SetGameplayBlocked(this, false);
            Closed?.Invoke();
        }

        private PlayerInputController Player => player != null ? player : player = FindAnyObjectByType<PlayerInputController>();

        public bool Deposit(ResourceDefinition r)
        {
            if (r == null || stock == null) return false;
            if (!accepts(r)) return Say(refusal);
            int n = Game.Inventory.GetQuantity(r.Id);
            if (n <= 0) return Say("Không có " + r.DisplayName + " trong túi.");
            if (!Game.Inventory.TryMoveTo(stock, r.Id, n)) return Say("Không cất được " + r.DisplayName + ".");
            return Said($"Đã cất {n} {r.DisplayName}.");
        }

        public bool Withdraw(ResourceDefinition r)
        {
            if (r == null || stock == null) return false;
            for (int n = stock.GetQuantity(r.Id); n > 0; n--)
                if (Game.Inventory.TryMoveFrom(stock, r.Id, n)) return Said($"Đã lấy {n} {r.DisplayName}.");
            return Say("Túi đầy, không lấy thêm được.");
        }

        private bool Say(string text) { if (window != null && window.statusText != null) window.statusText.text = text; return false; }
        private bool Said(string text) { Say(text); return true; }

        private void OnEnable() { if (closeButton != null) closeButton.onClick.AddListener(Close); }
        private void OnDisable() { if (closeButton != null) closeButton.onClick.RemoveListener(Close); }
        private void Awake() { if (window != null) window.gameObject.SetActive(false); if (backdrop != null) backdrop.SetActive(false); }

        private void Update()
        {
            if (IsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
        }

        private void OnDestroy() => Close();
    }
}
