using System.Collections.Generic;
using MineDemo.Interaction;
using UnityEngine;

namespace MineDemo.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerInteraction : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private bool spriteFacesRight = true;

        [Header("Detection")]
        [SerializeField, Min(0.01f)] private float interactionRange = 0.6f;
        [SerializeField, Min(0.01f)] private float maximumReach = 1.5f;
        [SerializeField] private LayerMask interactableLayer;

        private readonly List<Collider2D> hits = new List<Collider2D>();
        private readonly List<MonoBehaviour> behaviours = new List<MonoBehaviour>();
        private PlayerMovement movement;
        private float pointOffset;
        public IInteractable CurrentTarget { get; private set; }
        public event System.Action Interacted;

        public bool FacingRight => movement != null && movement.TopDownMode
            ? movement.FacingDirection.x >= 0f : spriteRenderer == null || spriteRenderer.flipX != spriteFacesRight;
        public Vector2 FacingDirection => movement != null && movement.TopDownMode ? movement.FacingDirection :
            (FacingRight ? Vector2.right : Vector2.left);

        public IInteractable GetCurrentTarget()
        {
            if (!isActiveAndEnabled) return null;
            RefreshTarget();
            return CurrentTarget;
        }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            pointOffset = interactionPoint != null ? ((Vector2)interactionPoint.localPosition).magnitude : .65f;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (interactionPoint == null || interactionPoint.parent != transform || interactableLayer.value == 0)
            {
                Debug.LogError("Assign an Interaction Point directly under Player and the Interactable Layer.", this);
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            RefreshTarget();
        }

        private void RefreshTarget()
        {
            CurrentTarget = null;
            if (interactionPoint == null) return;
            Vector3 localPosition = interactionPoint.localPosition;
            if (movement != null && movement.TopDownMode)
            {
                Vector2 offset = FacingDirection * pointOffset;
                localPosition.x = offset.x;
                localPosition.y = offset.y;
            }
            else localPosition.x = Mathf.Abs(localPosition.x) * (FacingRight ? 1f : -1f);
            interactionPoint.localPosition = localPosition;

            var filter = new ContactFilter2D();
            filter.SetLayerMask(interactableLayer);
            filter.useTriggers = true;
            hits.Clear();
            Physics2D.OverlapCircle(interactionPoint.position, interactionRange, filter, hits);
            float nearestDistance = maximumReach * maximumReach;
            Vector2 playerPosition = transform.position;
            Vector2 direction = FacingDirection;
            foreach (var hit in hits)
            {
                if (hit == null || hit.transform.IsChildOf(transform)) continue;
                Vector2 targetPosition = hit.ClosestPoint(playerPosition);
                Vector2 difference = targetPosition - playerPosition;
                if (Vector2.Dot(difference, direction) < (movement != null && movement.TopDownMode ? -0.2f : 0f)) continue;
                float distance = difference.sqrMagnitude;
                if (distance > nearestDistance) continue;
                behaviours.Clear();
                hit.GetComponentsInParent(false, behaviours);
                foreach (var behaviour in behaviours)
                {
                    if (!behaviour.isActiveAndEnabled || !(behaviour is IInteractable target)) continue;
                    if (behaviour is MineDemo.World.ScenePortal portal && !portal.CanTarget(gameObject)) continue;
                    CurrentTarget = target;
                    nearestDistance = distance;
                    break;
                }
            }
        }

        public void TryInteract()
        {
            if (!isActiveAndEnabled) return;
            RefreshTarget();
            if (CurrentTarget == null) return;
            CurrentTarget.Interact(gameObject);
            Interacted?.Invoke();
        }

        private void OnDisable()
        {
            CurrentTarget = null;
        }

        private void OnDrawGizmosSelected()
        {
            if (interactionPoint == null) return;
            Vector3 localPosition = interactionPoint.localPosition;
            localPosition.x = Mathf.Abs(localPosition.x) * (FacingRight ? 1f : -1f);
            Vector3 center = transform.TransformPoint(localPosition);
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, center);
            Gizmos.DrawWireSphere(center, interactionRange);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, maximumReach);
        }
    }
}
