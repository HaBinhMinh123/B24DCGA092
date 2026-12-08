using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent]
    public sealed class BlacksmithChoiceDisplay : MonoBehaviour
    {
        public TMP_Text speaker, message;
        public Image portrait;
        public Button[] choices = new Button[3];
        public TMP_Text[] choiceLabels = new TMP_Text[3], choiceDetails = new TMP_Text[3];
        public Button close;
        public WindowMotion motion;
        [Tooltip("Two visible options; legacy service ids stay 0=workshop, 2=buy. Repair id 1 is hidden.")]
        public bool combinedWorkshop;
        public event Action<int> ChoiceRequested;
        public event Action CloseRequested;
        UnityAction[] handlers;
        bool bound, pending;

        void OnEnable() => Bind();
        void OnDisable() => Unbind();

        public void Bind()
        {
            if (bound || !close || !motion || choices.Length != 3 || Array.Exists(choices, b => !b)) return;
            handlers = new UnityAction[3];
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                handlers[i] = () => RequestChoice(index);
                choices[i].onClick.AddListener(handlers[i]);
            }
            close.onClick.AddListener(RequestClose);
            bound = true; pending = false;
            Navigation(); SelectFirst();
        }

        public void Unbind()
        {
            if (!bound) return;
            for (int i = 0; i < choices.Length; i++) if (choices[i]) choices[i].onClick.RemoveListener(handlers[i]);
            if (close) close.onClick.RemoveListener(RequestClose);
            if (EventSystem.current && EventSystem.current.currentSelectedGameObject &&
                EventSystem.current.currentSelectedGameObject.transform.IsChildOf(transform))
                EventSystem.current.SetSelectedGameObject(null);
            bound = pending = false;
        }

        public void Show(string name, string line)
        {
            if (speaker) speaker.text = name;
            if (message) message.text = combinedWorkshop ? "Nâng cấp, sửa độ bền hoặc chọn một vũ khí mới?" : line;
            gameObject.SetActive(true);
            Bind(); pending = false; motion.Show(); SelectFirst();
        }

        public void SetChoice(int index, string label, string detail, bool available = true)
        {
            if (index < 0 || index >= 3) throw new ArgumentOutOfRangeException(nameof(index));
            if (combinedWorkshop && index == 0) { label = "Nâng cấp vũ khí"; detail = "Nâng cấp và sửa độ bền trong cùng cửa sổ"; }
            if (combinedWorkshop && index == 1) choices[index].gameObject.SetActive(false);
            choiceLabels[index].text = label; choiceDetails[index].text = detail;
            choiceLabels[index].color = available ? new Color32(230, 213, 179, 255) : new Color32(156, 150, 132, 255);
            choices[index].interactable = available;
            Navigation();
            if (!available && gameObject.activeInHierarchy && EventSystem.current && EventSystem.current.currentSelectedGameObject == choices[index].gameObject) SelectFirst();
        }

        void Navigation()
        {
            if (!close) return;
            var nodes = new System.Collections.Generic.List<Button>(4);
            foreach (var button in choices) if (button && button.interactable && button.gameObject.activeSelf) nodes.Add(button);
            nodes.Add(close);
            for (int i = 0; i < nodes.Count; i++)
            {
                var navigation = nodes[i].navigation; navigation.mode = UnityEngine.UI.Navigation.Mode.Explicit;
                navigation.selectOnUp = nodes[(i + nodes.Count - 1) % nodes.Count];
                navigation.selectOnDown = nodes[(i + 1) % nodes.Count];
                nodes[i].navigation = navigation;
            }
        }

        void SelectFirst()
        {
            if (!gameObject.activeInHierarchy || !EventSystem.current) return;
            foreach (var button in choices) if (button && button.interactable && button.gameObject.activeSelf)
            { EventSystem.current.SetSelectedGameObject(button.gameObject); return; }
            EventSystem.current.SetSelectedGameObject(close.gameObject);
        }

        public void RequestChoice(int index)
        {
            if (!bound || pending || index < 0 || index >= choices.Length || !choices[index].gameObject.activeInHierarchy || !choices[index].IsInteractable()) return;
            pending = true;
            motion.Hide(() =>
            {
                gameObject.SetActive(false);
                ChoiceRequested?.Invoke(index);
            });
        }

        public void RequestClose()
        {
            if (!bound || pending || motion.IsClosing) return;
            pending = true;
            motion.Hide(() =>
            {
                gameObject.SetActive(false);
                CloseRequested?.Invoke();
            });
        }

        void Update()
        {
            if (bound && !pending && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) RequestClose();
        }
    }
}
