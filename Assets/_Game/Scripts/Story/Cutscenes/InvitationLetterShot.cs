using TMPro;
using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class InvitationLetterShot : MonoBehaviour
    {
        public Camera shotCamera;
        public SpriteRenderer currentPose, nextPose;
        public Sprite[] poses = System.Array.Empty<Sprite>();
        public GameObject letterGroup;
        public RectTransform underline;
        public float underlineWidth;
        public CanvasGroup bubbleGroup;
        public StorySpeechBubble bubble;
        public TMP_Text speakerLabel, dialogueLabel;
        [TextArea] public string[] dialogue = {
            "Họ có manh mối về gốc gác\ncủa cháu...",
            "Ông định vượt biển thật sao?",
            "Ừ. Cháu xứng đáng được biết\nmình từ đâu đến.",
            "Vậy ông phải trở về bình an.\nTôi và cháu sẽ đợi."
        };
        public bool autoplay = true;
        public const float ReceiveEnd = 3;
        public const float LetterEnd = 12;
        public const float Duration = 24;
        float elapsed;

        void OnEnable() { elapsed = 0; Sample(0); }
        void Update()
        {
            if (!autoplay) return;
            elapsed = Mathf.Min(Duration, elapsed + Time.unscaledDeltaTime);
            Sample(elapsed);
        }

        public void Sample(float seconds)
        {
            float time = Mathf.Clamp(seconds, 0, Duration);
            bool reading = time >= ReceiveEnd && time < LetterEnd;
            bool talking = time >= LetterEnd;
            int first = 4, second = 4;
            float blend = 0;
            if (time < ReceiveEnd)
            {
                float pose = time / ReceiveEnd * 2;
                first = Mathf.FloorToInt(pose); second = Mathf.Min(first + 1, 2);
                blend = Mathf.SmoothStep(0, 1, pose - first);
            }
            int line = Mathf.Clamp(Mathf.FloorToInt((time - LetterEnd) / 3), 0, 3);
            float local = time - LetterEnd - line * 3;
            if (talking)
            {
                first = line == 0 ? 6 : line % 2 == 0 ? 8 : 7;
                second = line % 2 == 0 ? 7 : 8;
                blend = Mathf.SmoothStep(0, 1, Mathf.Clamp01(local / .22f));
            }
            if (poses.Length == 9 && currentPose && nextPose)
            {
                currentPose.sprite = poses[first]; nextPose.sprite = poses[second];
                nextPose.color = new Color(1, 1, 1, blend);
            }
            if (letterGroup) letterGroup.SetActive(reading);
            if (underline)
            {
                underline.gameObject.SetActive(reading && time >= 5);
                underline.sizeDelta = new Vector2(underlineWidth * Mathf.Clamp01((time - 5) / .45f), 3);
            }
            if (bubbleGroup)
            {
                bubbleGroup.gameObject.SetActive(talking);
                if (talking)
                {
                    bool grandfather = line % 2 == 0;
                    ((RectTransform)bubbleGroup.transform).anchoredPosition = new Vector2(grandfather ? -170 : 170, 197);
                    bubbleGroup.alpha = Mathf.Clamp01(local / .12f);
                    if (bubble)
                    {
                        bubble.tailPosition = grandfather ? .5f : .6f;
                        bubble.SetAllDirty();
                    }
                    if (speakerLabel) PixelText.Set(speakerLabel, grandfather ? "ÔNG" : "BÀ");
                    if (dialogueLabel && dialogue.Length > line) PixelText.Set(dialogueLabel, dialogue[line]);
                }
            }
            if (!shotCamera) return;
            shotCamera.orthographicSize = 5.0625f;
            shotCamera.transform.localPosition = new Vector3(0, 0, -20);
        }
    }
}
