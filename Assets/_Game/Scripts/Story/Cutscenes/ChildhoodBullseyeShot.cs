using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class ChildhoodBullseyeShot : MonoBehaviour
    {
        public Camera shotCamera;
        public Transform arrowTip;
        public Vector3 impactPoint = new Vector3(4.3f, .3f, 0);
        public bool autoplay = true;
        public const float Duration = 3.5f;
        public const float LaunchTime = .25f;
        public const float ImpactTime = 1.15f;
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
            float flight = Mathf.Clamp01((time - LaunchTime) / (ImpactTime - LaunchTime));
            if (arrowTip)
            {
                arrowTip.gameObject.SetActive(time >= LaunchTime);
                arrowTip.localPosition = Vector3.Lerp(new Vector3(-10.5f, impactPoint.y, impactPoint.z), impactPoint, flight);
                float after = Mathf.Max(0, time - ImpactTime);
                float quiver = time >= ImpactTime ? Mathf.Sin(after * 55) * Mathf.Exp(-after * 7) * 1.4f : 0;
                arrowTip.localRotation = Quaternion.Euler(0, 0, quiver);
            }
            if (!shotCamera) return;
            float push = Mathf.SmoothStep(0, 1, time / Duration);
            shotCamera.orthographicSize = 5.0625f * Mathf.Lerp(1, .98f, push);
            shotCamera.transform.localPosition = new Vector3(.12f * push, 0, -20);
        }
    }
}
