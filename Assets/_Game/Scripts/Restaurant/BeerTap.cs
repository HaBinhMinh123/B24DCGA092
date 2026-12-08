using MineDemo.Interaction;
using UnityEngine;

namespace MineDemo.Restaurant
{
    [DisallowMultipleComponent]
    public sealed class BeerTap : MonoBehaviour, IInteractable
    {
        [SerializeField] private RestaurantService service;

        public string InteractionPrompt => service != null ? service.TapPrompt : null;

        public void Interact(GameObject interactor) { if (service != null) service.StartPour(); }
    }
}
