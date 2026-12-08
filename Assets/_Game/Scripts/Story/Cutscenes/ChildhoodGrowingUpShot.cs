using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class ChildhoodGrowingUpShot : MonoBehaviour
    {
        public Camera shotCamera;
        public SpriteRenderer currentPose, nextPose;
        public Sprite[] care = System.Array.Empty<Sprite>();
        public Sprite[] archery = System.Array.Empty<Sprite>();
        public bool autoplay = true;
        public const float Duration = 6;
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
            bool forest = time >= 4;
            var poses = forest ? archery : care;
            if (poses.Length > 0 && currentPose && nextPose)
            {
                float pose;
                int last;
                if (forest)
                {
                    float originalTime = (time - 4) / 2 * 3.5f;
                    pose = Mathf.SmoothStep(0, 1, Mathf.Clamp01(originalTime / 2.9f)) * (poses.Length - 1);
                    last = poses.Length - 1;
                }
                else
                {
                    int first = time < 1.4f ? 0 : time < 2.8f ? 3 : 6;
                    float start = first == 0 ? 0 : first == 3 ? 1.4f : 2.8f;
                    float length = first == 6 ? 1.2f : 1.4f;
                    pose = first + Mathf.Clamp01((time - start) / length) * 2;
                    last = Mathf.Min(first + 2, poses.Length - 1);
                }
                int index = Mathf.Clamp(Mathf.FloorToInt(pose), 0, last);
                currentPose.sprite = poses[index];
                nextPose.sprite = poses[Mathf.Min(index + 1, last)];
                currentPose.transform.localScale = Vector3.one * (18 / currentPose.sprite.bounds.size.x);
                nextPose.transform.localScale = Vector3.one * (18 / nextPose.sprite.bounds.size.x);
                nextPose.color = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, pose - index));
            }
            if (!shotCamera) return;
            float push = forest ? Mathf.SmoothStep(0, 1, (time - 4) / 2) : 0;
            shotCamera.orthographicSize = 5.0625f * Mathf.Lerp(1, .98f, push);
            shotCamera.transform.localPosition = new Vector3(.06f * push, forest ? 2.4f + .01f * push : 0, -20);
        }
    }
}
