using MineDemo.Interaction;
using UnityEngine;

namespace MineDemo.Restaurant
{
    [DisallowMultipleComponent]
    public sealed class PassCounter : MonoBehaviour, IInteractable
    {
        [SerializeField] private RestaurantService service;

        public string InteractionPrompt => service != null ? service.PassPrompt : null;

        public void Interact(GameObject interactor)
        {
            if (service == null) return;
            if (service.State == ServiceState.Closed) service.RequestMenu();
            else service.TakeFromPass();
        }
    }
}
