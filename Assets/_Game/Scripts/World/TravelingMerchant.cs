using System.Linq;
using MineDemo.Interaction;
using MineDemo.Mining;
using MineDemo.Progression;
using MineDemo.UI;
using UnityEngine;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class TravelingMerchant : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameObject merchant;
        [SerializeField] private TradeUI trade;
        [SerializeField] private HubTimeOfDay clock;
        [SerializeField] private ResourceDefinition[] goods = System.Array.Empty<ResourceDefinition>();

        public int Day => clock != null ? clock.Day : 1;
        public GameObject Visual => merchant;
        public bool IsHere => IsMerchantDay(Day);
        public bool IsMerchantDay(int day) => EarlyGameRules.IsMerchantDay(day);
        public int NextVisit(int day) => EarlyGameRules.NextMerchantDay(day);
        public bool CanSell(ResourceDefinition item) => item != null && item.IsWearable &&
            EarlyGameRules.MerchantCanSell(Day, GameSession.EnsureInstance().Level.Level, item.MerchantFromDay, item.MinimumCharacterLevel);

        private void Update()
        {
            if (merchant != null && merchant.activeSelf != IsHere) merchant.SetActive(IsHere);
        }

        public string InteractionPrompt => IsHere ? "[F] Xem hàng của lái buôn" : $"Lái buôn vắng mặt · quay lại vào ngày {NextVisit(Day + 1)}";

        public void Interact(GameObject interactor)
        {
            if (!IsHere || trade == null) return;
            trade.ShowShop("LÁI BUÔN", $"Quần áo, trang sức ma pháp từ phương xa · chỉ bán hôm nay (ngày {Day}) · lần tới: ngày {NextVisit(Day + 1)}",
                GameSession.EnsureInstance().Configuration.Resources.Where(CanSell)
                    .OrderBy(g => g.Wear).ThenBy(g => g.BuyPrice).Select(g => new TradeUI.Offer { item = g }).ToList());
        }
    }
}
