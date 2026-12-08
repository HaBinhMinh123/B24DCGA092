using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MineDemo.World
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class HubPropMotion : MonoBehaviour
    {
        public bool sortByFeet = true;
        public Light2D warmLight;
        public float lightIntensity = .45f;
        private SpriteRenderer[] sprites;
        private void OnEnable() { sprites = GetComponentsInChildren<SpriteRenderer>(); ApplySort(); }
        private void ApplySort()
        {
            if (!sortByFeet || sprites == null) return;
            int order = 1000 - Mathf.RoundToInt(transform.position.y * 100);
            for (int i = 0; i < sprites.Length; i++) sprites[i].sortingOrder = order + i;
        }
        private void LateUpdate()
        {
            ApplySort();
            if (Application.isPlaying && warmLight != null)
                warmLight.intensity = lightIntensity * (1 + .06f * Mathf.Sin(Time.time * 2.7f + transform.position.x));
        }
    }
}
