using MineDemo.Dialogue;
using MineDemo.Interaction;
using MineDemo.Player;
using MineDemo.UI;
using UnityEngine;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class NpcInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private NpcDefinition definition;
        [SerializeField] private DialogueUI dialogueUI;
        public NpcDefinition Definition => definition;
        public string InteractionPrompt => "[F] Talk" + (definition != null ? " — " + definition.DisplayName : "");
        public void Interact(GameObject interactor)
        {
            if (definition == null || dialogueUI == null || interactor == null) return;
            var input = interactor.GetComponent<PlayerInputController>();
            var interaction = interactor.GetComponent<PlayerInteraction>();
            if (input == null || input != dialogueUI.PlayerInput || input.GameplayBlocked || interaction == null ||
                !ReferenceEquals(interaction.GetCurrentTarget(), this)) return;
            var look = GetComponentInChildren<SpriteRenderer>();
            if(dialogueUI.TryShow(definition.DisplayName, definition.DefaultDialogue, look != null ? look.sprite : null))
                MineDemo.Progression.GameSession.EnsureInstance().MarkVillageConversation();
        }
    }
}
