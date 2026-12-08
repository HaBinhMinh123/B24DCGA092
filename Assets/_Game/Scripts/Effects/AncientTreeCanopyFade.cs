using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class AncientTreeCanopyFade : MonoBehaviour
    {
        [SerializeField] SpriteRenderer trunk;
        [SerializeField] SpriteRenderer canopy;
        [SerializeField] Transform target;
        [SerializeField] SpriteRenderer targetVisual;
        [SerializeField, Range(0f, 1f)] float hiddenAlpha = 0.08f;
        [SerializeField, Min(0.01f)] float fadeSeconds = 0.25f;
        [SerializeField] Vector2 targetCenterOffset = new Vector2(0f, 0.7f);
        [SerializeField] Vector2 fallbackTargetSize = new Vector2(0.6f, 1.4f);
        Color originalColor = Color.white;
        bool initialized;

        public void Configure(SpriteRenderer trunkRenderer, SpriteRenderer canopyRenderer)
        {
            trunk = trunkRenderer;
            canopy = canopyRenderer;
            initialized = false;
            CacheColor();
        }

        public void SetTarget(Transform player, SpriteRenderer playerVisual = null)
        {
            target = player;
            targetVisual = playerVisual;
        }

        void Awake() => CacheColor();
        void CacheColor()
        {
            if (initialized || !canopy) return;
            originalColor = canopy.color;
            initialized = true;
        }

        public bool WouldOcclude(Vector3 feet, Bounds visualBounds)
        {
            if (!canopy || feet.y < transform.position.y - 0.1f) return false;
            Bounds crown = canopy.bounds;
            return visualBounds.max.x >= crown.min.x && visualBounds.min.x <= crown.max.x
                && visualBounds.max.y >= crown.min.y && visualBounds.min.y <= crown.max.y;
        }

        void LateUpdate()
        {
            CacheColor();
            if (!canopy) return;
            int order = Mathf.RoundToInt(1000f - transform.position.y * 100f);
            if (trunk) trunk.sortingOrder = order;
            canopy.sortingOrder = order + 1;
            bool occluded = false;
            if (target)
            {
                Bounds body = targetVisual ? targetVisual.bounds : new Bounds(
                    target.position + (Vector3)targetCenterOffset, (Vector3)fallbackTargetSize);
                occluded = WouldOcclude(target.position, body);
            }
            float desired = originalColor.a * (occluded ? hiddenAlpha : 1f);
            Color color = originalColor;
            color.a = Mathf.MoveTowards(canopy.color.a, desired, Time.unscaledDeltaTime / fadeSeconds);
            canopy.color = color;
        }

        void OnDisable()
        {
            if (canopy && initialized) canopy.color = originalColor;
        }
    }
}
