using System.Linq;
using MineDemo.Interaction;
using MineDemo.Mining;
using MineDemo.Progression;
using MineDemo.UI;
using UnityEngine;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class BlacksmithCounter : MonoBehaviour, IInteractable
    {
        [SerializeField] private TradeUI trade;
        [SerializeField] private ShopPanelUI workshop;
        [SerializeField] private ResourceDefinition[] weapons = System.Array.Empty<ResourceDefinition>();
        [SerializeField] private string[] comingSoon = { "Thương", "Đao lớn" };

        public string InteractionPrompt => "[F] Nói chuyện với thợ rèn";

        [Tooltip("Codex Visual_BlacksmithChoice: the services window (0 weapons and backpack workshop, 2 buy weapons; 1 hidden).")]
        public GameObject choicePrefab;
        [Tooltip("Codex Visual_WeaponWorkshop: repair and upgrade the owned weapons in one window.")]
        public GameObject workshopPrefab;

        public void Interact(GameObject interactor)
        {
            if (trade == null) return;
            if (choicePrefab != null && workshopPrefab != null)
            {
                trade.ShowBlacksmith(choicePrefab, "THỢ RÈN", "Rèn thêm sức mạnh, sửa vũ khí hay sắm vũ khí mới?",
                    ("Nâng cấp & sửa trang bị", "Cung, dao, kiếm và balo: độ bền và cấp mới", (System.Action)OpenWeaponWorkshop, true),
                    ("", "", (System.Action)null, false),
                    ("Mua vũ khí", "Vũ khí mới đầy độ bền", (System.Action)OpenWeaponShop, true));
                return;
            }
            if (choicePrefab != null)
            {
                trade.ShowBlacksmith(choicePrefab, "THỢ RÈN", "Rèn thêm sức mạnh, sửa vũ khí hay sắm vũ khí mới?",
                    ("Nâng cấp trang bị", "Cung, dao, kiếm và balo mạnh hơn", (System.Action)OpenWorkshop, true),
                    ("Sửa vũ khí", "Khôi phục độ bền vũ khí", (System.Action)OpenRepair, trade.CodexRepairAvailable),
                    ("Mua vũ khí", "Vũ khí mới đầy độ bền", (System.Action)OpenWeaponShop, true));
                return;
            }
            if (trade.CodexRepairAvailable)
                trade.ShowChoice("THỢ RÈN", "Rèn thêm sức mạnh, sửa vũ khí hay sắm vũ khí mới?",
                    ("NÂNG CẤP TRANG BỊ", OpenWorkshop), ("SỬA VŨ KHÍ", OpenRepair), ("MUA VŨ KHÍ", OpenWeaponShop));
            else
                trade.ShowChoice("THỢ RÈN", "Muốn rèn thêm sức mạnh hay sắm vũ khí mới?",
                    ("NÂNG CẤP & SỬA VŨ KHÍ", OpenWorkshop),
                    ("MUA VŨ KHÍ", OpenWeaponShop));
        }

        public void OpenWeaponWorkshop() { if (!trade.ShowWorkshop(workshopPrefab)) OpenWorkshop(); }

        public void OpenWorkshop()
        {
            if (workshop == null || !workshop.TryOpen()) return;
            if (!trade.CodexRepairAvailable) trade.ShowRepair(workshop);
        }

        public void OpenRepair() => trade.ShowRepairWindow();

        public void OpenWeaponShop()
        {
            var arrows = GameSession.EnsureInstance().Configuration.FindResource(MineDemo.Hunting.HuntingBow.ArrowId);
            trade.ShowShop("VŨ KHÍ CỦA THỢ RÈN", "Vũ khí mới đầy độ bền, tên 10 vàng một mũi. Thương và đao lớn đang được rèn.",
                weapons.Where(w => w != null).Select(w => new TradeUI.Offer { item = w })
                    .Concat(arrows != null ? new[] { new TradeUI.Offer { item = arrows } } : System.Array.Empty<TradeUI.Offer>())
                    .Concat(comingSoon.Select(n => new TradeUI.Offer { comingSoon = n })).ToList());
        }
    }
}
