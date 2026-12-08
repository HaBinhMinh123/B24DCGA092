using MineDemo.Interaction;
using MineDemo.Player;
using UnityEngine;

namespace MineDemo.Mining
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
    public sealed class ResourcePickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private ResourceDefinition definition;
        [SerializeField, Min(1)] private int amount = 1;
        private bool collected;
        private SpriteRenderer spriteRenderer;
        private BoxCollider2D trigger;
        private string interactionPrompt = "";
        public ResourceDefinition Definition => definition;
        public int Amount => amount;
        public string InteractionPrompt => interactionPrompt;

        private void Awake()
        {
            SetInteractionLayer();
            CachePresentation();
            trigger.isTrigger = true;
            if (definition != null) RefreshPresentation();
        }
        public void Initialize(ResourceDefinition resource, int quantity)
        {
            definition = resource; amount = Mathf.Max(1, quantity); collected = false;
            SetInteractionLayer(); RefreshPresentation();
        }
        private void SetInteractionLayer()
        {
            int layer = LayerMask.NameToLayer("Interactable");
            if (layer >= 0) gameObject.layer = layer;
            else Debug.LogError("ResourcePickup requires the existing Interactable layer.", this);
        }
        private void RefreshPresentation()
        {
            if (definition == null) return;
            CachePresentation();
            spriteRenderer.sprite = definition.Sprite;
            spriteRenderer.sortingOrder = 1000 - Mathf.RoundToInt(transform.position.y * 100f);
            if (definition.WorldMaterial != null) spriteRenderer.sharedMaterial = definition.WorldMaterial;
            gameObject.name = definition.DisplayName + " Resource x" + amount;
            interactionPrompt = "[F] Pick Up " + definition.DisplayName + " x" + amount;
            trigger.isTrigger = true;
            if (definition.Sprite != null) { trigger.size = definition.Sprite.bounds.size; trigger.offset = definition.Sprite.bounds.center; }
        }
        private void CachePresentation()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (trigger == null) trigger = GetComponent<BoxCollider2D>();
        }
        public void Interact(GameObject interactor)
        {
            if (!isActiveAndEnabled || collected || definition == null || amount <= 0 || interactor == null) return;
            var inventory = interactor.GetComponent<PlayerInventory>();
            var input = interactor.GetComponent<PlayerInputController>();
            var interaction = interactor.GetComponent<PlayerInteraction>();
            if (inventory == null || !inventory.isActiveAndEnabled || input == null || input.GameplayBlocked || interaction == null ||
                inventory.gameObject.scene != gameObject.scene || !ReferenceEquals(interaction.GetCurrentTarget(), this)) return;
            int accepted = inventory.AddItem(definition, amount);
            if (accepted == 0)
            {
                Debug.Log("Backpack Full\n" + inventory.UsedCapacity + " / " + inventory.MaxCapacity, inventory);
                return;
            }
            MineDemo.UI.ScreenFeedback.ItemReceived(definition, accepted);
            amount -= accepted;
            if (amount == 0)
            {
                collected = true;
                MineDemo.Hunting.HuntingVfx.Play(v => v.lootPickup, transform.position, MineDemo.Hunting.HuntingVfx.OrderAt(transform.position, 5));
                trigger.enabled = false;
                spriteRenderer.enabled = false;
                Destroy(gameObject);
            }
            else RefreshPresentation();
        }
    }
}
