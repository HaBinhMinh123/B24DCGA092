using UnityEngine;

namespace MineDemo.Interaction
{
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        void Interact(GameObject interactor);
    }
}
