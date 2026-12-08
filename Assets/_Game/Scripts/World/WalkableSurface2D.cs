using System.Collections.Generic;
using UnityEngine;

namespace MineDemo.World
{
    [DisallowMultipleComponent, RequireComponent(typeof(PolygonCollider2D))]
    public sealed class WalkableSurface2D : MonoBehaviour
    {
        private static readonly List<WalkableSurface2D> Active = new List<WalkableSurface2D>();
        [SerializeField] private PolygonCollider2D footprint;
        [SerializeField] private float elevation;
        public float Elevation => elevation;

        private void Awake()
        {
            if (footprint == null) footprint = GetComponent<PolygonCollider2D>();
            footprint.isTrigger = true;
        }
        private void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
        private void OnDisable() => Active.Remove(this);

        public static WalkableSurface2D FindAt(Vector2 position)
        {
            WalkableSurface2D best = null;
            foreach (var surface in Active)
            {
                if (surface == null || !surface.isActiveAndEnabled || surface.footprint == null ||
                    !surface.footprint.OverlapPoint(position)) continue;
                if (best == null || surface.elevation > best.elevation) best = surface;
            }
            return best;
        }
    }
}
