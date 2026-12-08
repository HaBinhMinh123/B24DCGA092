using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class ChildhoodArcheryShot : MonoBehaviour
    {
        public Camera shotCamera;
        public float openingSize = 5.0625f;
        public bool autoplay = true;
        public SpriteRenderer currentPose, nextPose;
        public Sprite[] poses = System.Array.Empty<Sprite>();
        public const float Duration = 3.5f;
        float elapsed;

        void OnEnable() { elapsed = 0; Sample(0); }
        void Update()
        {
            if (!autoplay) return;
            elapsed = Mathf.Min(Duration, elapsed + Time.deltaTime);
            Sample(elapsed);
        }

        public void Sample(float seconds)
        {
            float time = Mathf.Clamp(seconds, 0, Duration);
            if (poses.Length > 0 && currentPose && nextPose)
            {
                float pose = Mathf.SmoothStep(0, 1, Mathf.Clamp01(time / 2.9f)) * (poses.Length - 1);
                int index = Mathf.FloorToInt(pose);
                int next = Mathf.Min(index + 1, poses.Length - 1);
                float blend = Mathf.SmoothStep(0, 1, pose - index);
                currentPose.sprite = poses[index];
                nextPose.sprite = poses[next];
                nextPose.color = new Color(1, 1, 1, blend);
            }
            if (!shotCamera) return;
            float push = Mathf.SmoothStep(0, 1, time / Duration);
            shotCamera.orthographicSize = openingSize * Mathf.Lerp(1, .98f, push);
            shotCamera.transform.localPosition = new Vector3(.06f * push, 2.4f + .01f * push, -20);
        }
    }
}
