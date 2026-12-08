using MineDemo.Interaction;
using TMPro;
using UnityEngine;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class HomeKitchen : MonoBehaviour, IInteractable
    {
        [SerializeField] private TextMeshPro note;
        [SerializeField, Min(.5f)] private float noteSeconds = 2.5f;
        private float hideAt;

        public event System.Action<GameObject> Opened;
        public bool NoteVisible => note != null && note.gameObject.activeSelf;

        public string InteractionPrompt => "[F] Bếp nấu ăn";

        public void Interact(GameObject interactor)
        {
            if (Opened != null) { Opened(interactor); return; }
            if (note == null) return;
            note.gameObject.SetActive(true);
            hideAt = Time.time + noteSeconds;
        }

        private void Update()
        {
            if (NoteVisible && Time.time >= hideAt) note.gameObject.SetActive(false);
        }
    }
}
