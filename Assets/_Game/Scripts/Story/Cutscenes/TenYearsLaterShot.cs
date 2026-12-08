using TMPro;
using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class TenYearsLaterShot : MonoBehaviour
    {
        public Camera shotCamera;
        public TMP_Text title;
        public bool autoplay = true;
        public const float Duration = 5;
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
            float fadeIn = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.3f, 1.2f, time));
            float fadeOut = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.7f, 4.5f, time));
            if (title) title.color = new Color(1, 1, 1, Mathf.Min(fadeIn, fadeOut));
            if (!shotCamera) return;
            shotCamera.backgroundColor = Color.black;
            shotCamera.orthographicSize = 5.0625f;
            shotCamera.transform.localPosition = new Vector3(0, 0, -20);
        }
    }
}
