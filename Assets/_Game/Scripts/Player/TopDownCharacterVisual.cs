using UnityEngine;

namespace MineDemo.Player
{
    [DisallowMultipleComponent]
    public sealed class TopDownCharacterVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite front;
        [SerializeField] private Sprite back;
        [SerializeField] private Sprite side;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private SpriteRenderer shadow;
        private Vector3 previousPosition;
        private Vector2 lastFacing = Vector2.down;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (playerMovement == null) playerMovement = GetComponent<PlayerMovement>();
            previousPosition = transform.position;
        }
        private void LateUpdate()
        {
            if (spriteRenderer == null) return;
            Vector2 direction = playerMovement != null ? playerMovement.FacingDirection :
                (Vector2)(transform.position - previousPosition);
            if (direction.sqrMagnitude > .001f) lastFacing = direction;
            if (Mathf.Abs(lastFacing.x) > Mathf.Abs(lastFacing.y))
            {
                spriteRenderer.sprite = side != null ? side : front;
                spriteRenderer.flipX = lastFacing.x < 0;
            }
            else
            {
                spriteRenderer.sprite = lastFacing.y > 0 ? back : front;
                spriteRenderer.flipX = false;
            }
            spriteRenderer.sortingOrder = 1000 - Mathf.RoundToInt(transform.position.y * 100f);
            if (shadow != null) shadow.sortingOrder = spriteRenderer.sortingOrder - 1;
            previousPosition = transform.position;
        }
    }
}
