using MineDemo.Progression;
using UnityEngine;

namespace MineDemo.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerHeldItem : MonoBehaviour
    {
        [SerializeField] private Vector2 handOffset = new Vector2(.32f, .5f);
        [SerializeField, Min(.1f)] private float size = .5f;
        private SpriteRenderer held, body;
        private PlayerMovement movement;
        private Sprite shown;

        public Sprite Shown => held != null && held.enabled ? held.sprite : null;
        public bool HiddenByAction { get; set; }
        public bool HiddenByScene { get; set; }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>())
                if (sr.name != "Shadow" && (body == null || sr.bounds.size.y > body.bounds.size.y)) body = sr;
            held = new GameObject("Held Item").AddComponent<SpriteRenderer>();
            held.transform.SetParent(transform, false);
            if (body != null) held.sharedMaterial = body.sharedMaterial;
            held.enabled = false;
        }

        private void LateUpdate()
        {
            var game = GameSession.Instance;
            var sprite = game?.Inventory.HeldItem?.Resource?.Sprite;
            if (sprite != shown)
            {
                shown = sprite;
                held.sprite = sprite;
                if (sprite != null) held.transform.localScale = Vector3.one * (size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
            }
            held.enabled = sprite != null && !HiddenByAction && !HiddenByScene;
            held.color = game != null && game.Wear.IsBroken(game.Inventory.HeldItem?.Resource) ? new Color(1, .45f, .4f, .8f) : Color.white;
            if (!held.enabled) return;
            float side = movement != null && movement.FacingDirection.x < -.1f ? -1 : 1;
            held.transform.localPosition = new Vector3(handOffset.x * side, handOffset.y, 0);
            held.flipX = side < 0;
            if (body != null) held.sortingOrder = body.sortingOrder + 1;
        }
    }
}
