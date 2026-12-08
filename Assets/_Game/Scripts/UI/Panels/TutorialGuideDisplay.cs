using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class TutorialGuideDisplay : MonoBehaviour
    {
        public enum Step { Movement, Follow, OpenChest, Transfer, Complete }
        public TMP_Text title, detail, progress, actionKey, footer;
        public GameObject movementKeys, action;
        public Image[] keyFaces;
        public Image progressFill;

        public void Show(Step step, int current, int total)
        {
            total = Mathf.Max(1, total);
            current = Mathf.Clamp(current, 1, total);
            progress.text = current + " / " + total;
            progressFill.fillAmount = (float)current / total;
            movementKeys.SetActive(step == Step.Movement);
            action.SetActive(step != Step.Movement);
            SetPressed(false, false, false, false);
            switch (step)
            {
                case Step.Movement:
                    SetContent("Di chuyển", "Dùng W A S D để di chuyển.\nĐi tới chỗ ông lão.", "", "Ông đang chờ ở phía trước.");
                    break;
                case Step.Follow:
                    SetContent("Theo ông lão", "Đi theo ông tới căn nhà phía trước.\nÔng sẽ chờ nếu cháu đi chậm.", "WASD", "Đi tới cửa để vào nhà.");
                    break;
                case Step.OpenChest:
                    SetContent("Mở rương đồ", "Đến gần chiếc rương bên phải phòng,\nrồi nhấn F để mở.", "F", "Ông đã để sẵn đồ dùng cho cháu trong rương.");
                    break;
                case Step.Transfer:
                    SetContent("Lấy đồ vào túi", "Kéo vật phẩm từ rương\nsang một ô trống trong túi.", "KÉO", "ESC · Đóng rương sau khi lấy đồ.");
                    break;
                default:
                    SetContent("Đã nhận được đồ", "Đồ dùng đã nằm trong túi của cháu.\nPhần hướng dẫn đã hoàn thành.", "XONG", "Chào mừng cháu đến Đảo Sương.");
                    break;
            }
        }

        public void SetContent(string heading, string message, string key, string hint)
        {
            title.text = heading;
            detail.text = message;
            actionKey.text = key;
            footer.text = hint;
        }

        public void SetPressed(bool w, bool a, bool s, bool d)
        {
            bool[] pressed = { w, a, s, d };
            for (int i = 0; i < keyFaces.Length && i < pressed.Length; i++)
                keyFaces[i].color = pressed[i] ? new Color(.9f, .76f, .45f) : new Color(.5f, .39f, .24f);
        }
    }
}
