using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class RainyNightBabyShot : MonoBehaviour
    {
        public Camera shotCamera;
        public SpriteRenderer currentPose, nextPose;
        public Sprite[] dinner = System.Array.Empty<Sprite>();
        public Sprite[] doorway = System.Array.Empty<Sprite>();
        public Sprite[] carry = System.Array.Empty<Sprite>();
        public LineRenderer[] rain = System.Array.Empty<LineRenderer>();
        public bool autoplay = true;
        public const float DinnerEnd = 4;
        public const float DoorEnd = 8.5f;
        public const float Duration = 14;
        float elapsed;

        void OnEnable()
        {
            elapsed = 0;
            Sample(0);
        }

        void Update()
        {
            if (!autoplay) return;
            elapsed = Mathf.Min(Duration, elapsed + Time.unscaledDeltaTime);
            Sample(elapsed);
        }

        public void Sample(float seconds)
        {
            float time = Mathf.Clamp(seconds, 0, Duration);
            bool inside = time < DinnerEnd;
            var poses = inside ? dinner : time < DoorEnd ? doorway : carry;
            float local = inside ? time / DinnerEnd : time < DoorEnd
                ? (time - DinnerEnd) / (DoorEnd - DinnerEnd) : (time - DoorEnd) / (Duration - DoorEnd);
            if (poses.Length > 0 && currentPose && nextPose)
            {
                float pose = Mathf.Clamp01(local) * (poses.Length - 1);
                int index = Mathf.FloorToInt(pose);
                currentPose.sprite = poses[index];
                nextPose.sprite = poses[Mathf.Min(index + 1, poses.Length - 1)];
                currentPose.transform.localScale = Vector3.one * (18 / currentPose.sprite.bounds.size.x);
                nextPose.transform.localScale = Vector3.one * (18 / nextPose.sprite.bounds.size.x);
                nextPose.color = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, pose - index));
            }
            Rect rainArea = inside ? new Rect(-3.45f, 3.35f, 1.05f, .82f) : new Rect(-9, -5.05f, 3.8f, 10.1f);
            for (int i = 0; i < rain.Length; i++)
            {
                var streak = rain[i];
                if (!streak) continue;
                streak.enabled = !inside || i < 10;
                float x = rainArea.xMin + Mathf.Repeat(i * .618034f - time * .08f, 1) * rainArea.width;
                float y = rainArea.yMin + (1 - Mathf.Repeat(time * (1.25f + i % 5 * .11f) + i * .719f, 1)) * rainArea.height;
                streak.SetPosition(0, new Vector3(x, y, 0));
                streak.SetPosition(1, new Vector3(Mathf.Max(rainArea.xMin, x - .055f), Mathf.Max(rainArea.yMin, y - .22f), 0));
            }
            if (!shotCamera) return;
            shotCamera.orthographicSize = 5.0625f;
            shotCamera.transform.localPosition = new Vector3(0, 0, -20);
        }
    }
}
