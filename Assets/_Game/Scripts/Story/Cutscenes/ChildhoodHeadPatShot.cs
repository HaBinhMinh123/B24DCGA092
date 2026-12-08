using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class ChildhoodHeadPatShot : MonoBehaviour
    {
        public Camera shotCamera;
        public SpriteRenderer currentPose, nextPose;
        public Sprite[] poses = System.Array.Empty<Sprite>();
        public bool autoplay = true;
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
                float pose = Mathf.Clamp01(time / 3f) * (poses.Length - 1);
                int index = Mathf.FloorToInt(pose);
                currentPose.sprite = poses[index];
                nextPose.sprite = poses[Mathf.Min(index + 1, poses.Length - 1)];
                nextPose.color = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, pose - index));
            }
            if (!shotCamera) return;
            float push = Mathf.SmoothStep(0, 1, time / Duration);
            shotCamera.orthographicSize = 5.0625f * Mathf.Lerp(1, .98f, push);
            shotCamera.transform.localPosition = new Vector3(.03f * push, .01f * push, -20);
        }
    }
}
