using System;
using UnityEngine;

namespace MineDemo.Progression
{
    [Serializable]
    public struct LampLightSettings
    {
        [SerializeField, Min(0.1f)] private float radius;
        [SerializeField, Min(0)] private float intensity;
        public float Radius => Mathf.Max(0.1f, radius);
        public float Intensity => Mathf.Max(0, intensity);
        public LampLightSettings(float radius, float intensity)
        { this.radius = radius; this.intensity = intensity; }
    }

    [CreateAssetMenu(menuName = "Mine Demo/Lamp Lighting Config")]
    public sealed class LampLightingConfig : ScriptableObject
    {
        [Tooltip("Array entry 0 is Lv1. Keep one entry per Lamp upgrade level.")]
        [SerializeField] private LampLightSettings[] levels =
        {
            new LampLightSettings(3.5f, 0.85f),
            new LampLightSettings(4.5f, 0.90f),
            new LampLightSettings(5.5f, 0.95f),
            new LampLightSettings(6.5f, 1.00f),
            new LampLightSettings(7.5f, 1.05f)
        };
        [SerializeField, Range(0, 1)] private float innerRadiusFraction = 0.45f;
        [SerializeField] private Color lightColor = new Color(1f, 0.94f, 0.82f);
        public int LevelCount => levels == null ? 0 : levels.Length;
        public float InnerRadiusFraction => Mathf.Clamp01(innerRadiusFraction);
        public Color LightColor => lightColor;
        public LampLightSettings GetSettings(int level)
        {
            if (LevelCount == 0) throw new InvalidOperationException("Configure Lamp lighting levels.");
            return levels[Mathf.Clamp(level - 1, 0, LevelCount - 1)];
        }
    }
}
