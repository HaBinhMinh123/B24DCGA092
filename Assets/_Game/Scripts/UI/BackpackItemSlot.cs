using MineDemo.Mining;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;

namespace MineDemo.UI
{
    public sealed class BackpackItemSlot : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text displayNameText;
        [SerializeField] private TMP_Text quantityText;
        [SerializeField] private Button dropButton;
        [SerializeField] private Button selectionButton;
        [SerializeField] private GameObject selectionMarker;
        public void SetSelected(bool selected) { if (selectionMarker != null) selectionMarker.SetActive(selected); }
        private BackpackUI dropOwner;
        public ResourceDefinition Resource { get; private set; }
        public Button DropButton => dropButton;
        public event Action<BackpackItemSlot> Selected;

        private void OnEnable()
        {
            if (dropButton != null) dropButton.onClick.AddListener(OpenDrop);
            if (selectionButton != null) selectionButton.onClick.AddListener(Select);
        }
        private void OnDisable()
        {
            if (dropButton != null) dropButton.onClick.RemoveListener(OpenDrop);
            if (selectionButton != null) selectionButton.onClick.RemoveListener(Select);
        }
        private void Select()
        {
            if (Resource == null) return;
            if (dropOwner != null) dropOwner.SelectResource(Resource);
            Selected?.Invoke(this);
        }
        private void OpenDrop()
        {
            if (dropOwner != null && Resource != null && dropButton.interactable) dropOwner.ShowDrop(Resource);
        }
        public void Bind(ResourceDefinition item, int quantity, BackpackUI owner)
        {
            Bind(item, quantity);
            Resource = item;
            dropOwner = owner;
            if (dropButton != null) dropButton.interactable = owner != null && quantity > 0;
            if (selectionButton != null) selectionButton.interactable = owner != null && quantity > 0;
        }

        public void Bind(ResourceDefinition item, int quantity)
        {
            var theme = UiTheme.Instance;
            Bind(theme != null ? theme.IconFor(item) : item.Sprite, UiTheme.NameFor(item), quantity);
            Resource = item;
            if (selectionButton != null) selectionButton.interactable = true;
        }

        public void Bind(Sprite sprite, string displayName, int quantity)
        {
            Resource = null;
            dropOwner = null;
            if (dropButton != null) dropButton.interactable = false;
            if (selectionButton != null) selectionButton.interactable = false;
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            displayNameText.text = displayName;
            quantityText.text = "x" + quantity;
        }
        public void BindEmpty()
        {
            Resource=null;dropOwner=null;icon.enabled=false;displayNameText.text="";quantityText.text="";
            if(dropButton!=null)dropButton.interactable=false;
            if(selectionButton!=null)selectionButton.interactable=false;
            SetSelected(false);
        }
    }
}
