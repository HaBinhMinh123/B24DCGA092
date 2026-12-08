using TMPro;
using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class TenYearsLetterShot : MonoBehaviour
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
            "Ông đã có nhà hàng và muốn đón\nhai bà cháu mình.",
            "Ông còn nhắc đến chiếc vòng cổ\ncủa cháu sao?",
            "Vâng. Mình sang gặp ông và\ntìm hiểu nhé, bà?",
            "Ừ. Hai bà cháu mình\nsẽ sang với ông."
        };
        public bool autoplay = true;
        public const float ContextEnd = 4;
        public const float LetterEnd = 16;
        public const float Duration = 28;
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
            bool reading = time >= ContextEnd && time < LetterEnd;
            bool talking = time >= LetterEnd;
            int first = 4, second = 4;
            float blend = 0;
            if (time < ContextEnd)
            {
                float pose = time / ContextEnd * 2;
                first = Mathf.FloorToInt(pose); second = Mathf.Min(first + 1, 2);
                blend = Mathf.SmoothStep(0, 1, pose - first);
            }
            int line = Mathf.Clamp(Mathf.FloorToInt((time - LetterEnd) / 3), 0, 3);
            float local = time - LetterEnd - line * 3;
            if (talking)
            {
                int target = line == 3 ? 8 : line % 2 == 0 ? 6 : 7;
                first = line == 0 ? 6 : line == 1 ? 6 : line == 2 ? 7 : 6;
                second = target;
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
                underline.gameObject.SetActive(reading && time >= 7);
                underline.sizeDelta = new Vector2(underlineWidth * Mathf.Clamp01((time - 7) / .45f), 3);
            }
            if (bubbleGroup)
            {
                bubbleGroup.gameObject.SetActive(talking);
                if (talking)
                {
                    bool protagonist = line % 2 == 0;
                    ((RectTransform)bubbleGroup.transform).anchoredPosition = new Vector2(protagonist ? -170 : 170, 197);
                    bubbleGroup.alpha = Mathf.Clamp01(local / .12f);
                    if (bubble)
                    {
                        bubble.tailPosition = protagonist ? .5f : .6f;
                        bubble.SetAllDirty();
                    }
                    if (speakerLabel) PixelText.Set(speakerLabel, protagonist ? "CHÁU" : "BÀ");
                    if (dialogueLabel && dialogue.Length > line) PixelText.Set(dialogueLabel, dialogue[line]);
                }
            }
            if (!shotCamera) return;
            shotCamera.orthographicSize = 5.0625f;
            shotCamera.transform.localPosition = new Vector3(0, 0, -20);
        }
    }
}
