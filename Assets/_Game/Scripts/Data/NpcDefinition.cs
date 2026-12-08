using UnityEngine;

namespace MineDemo.Dialogue
{
    [CreateAssetMenu(menuName = "Mine Demo/NPC Definition")]
    public sealed class NpcDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private DialogueDefinition defaultDialogue;
        public string Id => id;
        public string DisplayName => displayName;
        public DialogueDefinition DefaultDialogue => defaultDialogue;
    }
}
