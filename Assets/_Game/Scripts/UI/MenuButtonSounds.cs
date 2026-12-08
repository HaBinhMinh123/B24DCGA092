using MineDemo.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MineDemo.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class MenuButtonSounds : MonoBehaviour, IPointerEnterHandler, IMoveHandler
    {
        public const string MoveSound = "Ui/MenuMove";
        public const string ConfirmSound = "Ui/MenuConfirm";
        private Button button;

        private void Awake() => button = GetComponent<Button>();
        private void OnEnable() => button.onClick.AddListener(PlayConfirm);
        private void OnDisable() => button.onClick.RemoveListener(PlayConfirm);

        public void OnPointerEnter(PointerEventData data)
        {
            if (button.IsInteractable()) GameAudio.Play(MoveSound);
        }

        public void OnMove(AxisEventData data)
        {
            Selectable next = data.moveDir switch
            {
                MoveDirection.Up => button.FindSelectableOnUp(),
                MoveDirection.Down => button.FindSelectableOnDown(),
                MoveDirection.Left => button.FindSelectableOnLeft(),
                MoveDirection.Right => button.FindSelectableOnRight(),
                _ => null
            };
            if (next != null && next.IsInteractable()) GameAudio.Play(MoveSound);
        }

        private void PlayConfirm() => GameAudio.Play(ConfirmSound);
    }
}
