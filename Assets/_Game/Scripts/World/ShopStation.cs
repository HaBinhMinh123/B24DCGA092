using MineDemo.Interaction;
using MineDemo.Player;
using MineDemo.UI;
using UnityEngine;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class ShopStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private string interactionLabel;
        [SerializeField] private ShopPanelUI panel;
        public string InteractionLabel => interactionLabel;
        public string InteractionPrompt => "[F] " + interactionLabel;
        public void Interact(GameObject interactor)
        {
            if (interactor == null || panel == null) return;
            var input = interactor.GetComponent<PlayerInputController>();
            var interaction = interactor.GetComponent<PlayerInteraction>();
            if (input == null || input != panel.PlayerInput || input.GameplayBlocked || interaction == null ||
                !ReferenceEquals(interaction.GetCurrentTarget(), this)) return;
            panel.TryOpen();
        }
    }
}
