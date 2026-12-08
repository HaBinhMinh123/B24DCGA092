using MineDemo.Interaction;
using MineDemo.Mining;
using MineDemo.Player;
using UnityEngine;

namespace MineDemo.Hunting
{
    [DisallowMultipleComponent]
    public sealed class ForageSpot : MonoBehaviour, IInteractable
    {
        [SerializeField] private ResourceDefinition resource;
        [SerializeField, Min(1)] private int amount = 1;
        [SerializeField] private string searchLabel = "Lục bụi cây";
        [SerializeField] private SpriteRenderer hint;
        public bool Taken { get; private set; }
        public ResourceDefinition Resource => resource;
        public string InteractionPrompt => Taken ? null : "[F] " + searchLabel;

        public void Interact(GameObject interactor)
        {
            if (Taken || resource == null || interactor == null) return;
            var input = interactor.GetComponent<PlayerInputController>();
            var inventory = interactor.GetComponent<PlayerInventory>();
            if (input == null || input.GameplayBlocked || inventory == null) return;
            int got = inventory.AddItem(resource, amount);
            if (got == 0)
            {
                Debug.Log("Backpack Full\n" + inventory.UsedCapacity + " / " + inventory.MaxCapacity, inventory);
                return;
            }
            Taken = true;
            MineDemo.UI.ScreenFeedback.ItemReceived(resource, got);
            HuntingVfx.Play(v => v.lootPickup, transform.position, HuntingVfx.OrderAt(transform.position, 5));
            MineDemo.Progression.CharacterLevel.Award(resource.GatherXp);
            if (hint != null) hint.enabled = false;
            var trigger = GetComponent<Collider2D>();
            if (trigger != null) trigger.enabled = false;
        }
    }
}
