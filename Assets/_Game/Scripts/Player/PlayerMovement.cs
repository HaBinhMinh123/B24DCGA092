using UnityEngine;

namespace MineDemo.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Transform groundCheck;

        [Header("Movement")]
        [Tooltip("Walking/running speed (the user, 2026-12-08: 15 % slower, 5 → 4.25).")]
        [SerializeField, Min(0f)] private float movementSpeed = 4.25f;
        [SerializeField, Min(0.01f)] private float jumpForce = 8f;
        [SerializeField] private bool spriteFacesRight = true;

        [Header("2.5D ground movement")]
        [SerializeField] private bool topDownMode;
        [SerializeField] private Transform visualRoot;
        [SerializeField, Min(0.1f)] private float jumpHeight = 1.15f;
        [SerializeField, Min(0.1f)] private float jumpDuration = 0.75f;
        [SerializeField, Min(0f)] private float stepHeight = 0.12f;

        [Header("Ground Check")]
        [SerializeField, Min(0.01f)] private float groundCheckRadius = 0.12f;
        [SerializeField] private LayerMask groundLayer;
        [SerializeField, Range(0.01f, 1f)] private float minimumGroundNormalY = 0.5f;

        private readonly Collider2D[] groundHits = new Collider2D[1];
        private readonly ContactPoint2D[] groundContacts = new ContactPoint2D[16];
        private ContactFilter2D groundFilter;
        private float moveInput;
        private Vector2 planeInput;
        private bool jumpRequested;
        private float visualBaseY;
        private float verticalSpeed;
        private float groundElevation;
        private Vector2 lastSafePosition;
        private bool hasSafePosition;

        [Header("Dash (stamina cost is PlayerStamina's)")]
        [SerializeField, Min(1f)] private float dashSpeed = 14f;
        [SerializeField, Min(.05f)] private float dashDuration = .18f;
        [SerializeField, Min(0f)] private float dashCooldown = .35f;
        private float dashTimer, nextDash;
        private Vector2 dashDirection;
        private readonly System.Collections.Generic.Dictionary<Object, float> speedFactors = new System.Collections.Generic.Dictionary<Object, float>();
        public float SpeedMultiplier { get; private set; } = 1f;
        public float CurrentSpeed => movementSpeed * SpeedMultiplier;
        public bool Dashing => dashTimer > 0f;
        public bool Sprinting { get; set; }
        public bool CanDash => !Dashing && Time.time >= nextDash && (topDownMode ? IsGrounded && VisualHeight <= 0f : true);

        public void SetSpeedFactor(Object owner, float factor)
        {
            if (owner == null) return;
            if (Mathf.Approximately(factor, 1f)) speedFactors.Remove(owner); else speedFactors[owner] = Mathf.Max(0f, factor);
            float m = 1f; foreach (var f in speedFactors.Values) m *= f;
            SpeedMultiplier = m;
        }

        public bool TryDash()
        {
            if (!isActiveAndEnabled || !CanDash) return false;
            Vector2 dir = planeInput.sqrMagnitude > .01f ? planeInput.normalized : FacingDirection;
            if (!topDownMode) dir = new Vector2(Mathf.Abs(moveInput) > .01f ? Mathf.Sign(moveInput) : (FacingDirection.x < 0 ? -1f : 1f), 0f);
            dashDirection = dir;
            dashTimer = dashDuration;
            nextDash = Time.time + dashDuration + dashCooldown;
            return true;
        }

        public bool IsGrounded { get; private set; }
        public bool TopDownMode => topDownMode;
        public Vector2 MovementInput => planeInput;
        public float VisualHeight { get; private set; }
        public Vector2 FacingDirection { get; private set; } = Vector2.down;
        public Vector2 PlaneVelocity => topDownMode ? body.linearVelocity : new Vector2(body.linearVelocity.x, 0f);

        private void Reset()
        {
            body = GetComponent<Rigidbody2D>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void Awake()
        {
            if (body == null)
            {
                body = GetComponent<Rigidbody2D>();
            }

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (!topDownMode && (groundCheck == null || groundLayer.value == 0))
            {
                Debug.LogError("Assign Ground Check and a non-empty Ground Layer on PlayerMovement.", this);
                enabled = false;
            }
            if (topDownMode)
            {
                body.gravityScale = 0f;
                body.freezeRotation = true;
                if (visualRoot != null) visualBaseY = visualRoot.localPosition.y;
                lastSafePosition = body.position;
            }
        }

        public void SetMoveInput(float horizontalInput)
        {
            moveInput = Mathf.Clamp(horizontalInput, -1f, 1f);
            planeInput = new Vector2(moveInput, 0f);
        }

        public void SetMoveInput(Vector2 input)
        {
            planeInput = Vector2.ClampMagnitude(input, 1f);
            moveInput = planeInput.x;
        }

        public void RequestJump()
        {
            jumpRequested = false;
        }

        public void ClearInput()
        {
            moveInput = 0f;
            planeInput = Vector2.zero;
            jumpRequested = false;
        }

        private void FixedUpdate()
        {
            if (topDownMode)
            {
                UpdateGroundPlane();
                return;
            }
            IsGrounded = CheckGrounded();

            Vector2 velocity = body.linearVelocity;
            velocity.x = Dashing ? dashDirection.x * dashSpeed * SpeedMultiplier : moveInput * CurrentSpeed;
            if (Dashing) dashTimer -= Time.fixedDeltaTime;
            body.linearVelocity = velocity;

            if (jumpRequested && IsGrounded)
            {
                velocity.y = 0f;
                body.linearVelocity = velocity;
                body.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
                IsGrounded = false;
            }

            jumpRequested = false;
            UpdateFacing();
        }

        private void UpdateGroundPlane()
        {
            float dt = Time.fixedDeltaTime;
            if (!hasSafePosition)
            {
                var spawnSurface = MineDemo.World.WalkableSurface2D.FindAt(body.position);
                if (spawnSurface != null)
                {
                    groundElevation = spawnSurface.Elevation;
                    lastSafePosition = body.position;
                    hasSafePosition = true;
                    IsGrounded = true;
                }
            }
            Vector2 step = Dashing ? dashDirection * dashSpeed * SpeedMultiplier : planeInput * CurrentSpeed;
            if (Dashing) dashTimer -= dt;
            Vector2 candidate = body.position + step * dt;
            var candidateSurface = MineDemo.World.WalkableSurface2D.FindAt(candidate);
            float absoluteHeight = groundElevation + VisualHeight;
            bool canStep = candidateSurface != null && candidateSurface.Elevation <= absoluteHeight + stepHeight;
            if (canStep || (!IsGrounded && VisualHeight > 0f)) body.MovePosition(candidate);
            else body.linearVelocity = Vector2.zero;

            if (planeInput.sqrMagnitude > .01f)
            {
                if (Mathf.Abs(planeInput.x) >= Mathf.Abs(planeInput.y))
                    FacingDirection = planeInput.x >= 0 ? Vector2.right : Vector2.left;
                else FacingDirection = planeInput.y >= 0 ? Vector2.up : Vector2.down;
            }

            if (jumpRequested && IsGrounded)
            {
                verticalSpeed = 4f * jumpHeight / jumpDuration;
                IsGrounded = false;
            }
            jumpRequested = false;

            if (!IsGrounded)
            {
                verticalSpeed -= 8f * jumpHeight / (jumpDuration * jumpDuration) * dt;
                VisualHeight += verticalSpeed * dt;
                var surface = MineDemo.World.WalkableSurface2D.FindAt(body.position);
                if (verticalSpeed <= 0f && surface != null &&
                    groundElevation + VisualHeight <= surface.Elevation)
                {
                    groundElevation = surface.Elevation;
                    VisualHeight = 0f;
                    verticalSpeed = 0f;
                    IsGrounded = true;
                }
                else if (VisualHeight < -jumpHeight)
                {
                    body.position = lastSafePosition;
                    VisualHeight = 0f;
                    verticalSpeed = 0f;
                    IsGrounded = true;
                }
            }
            else if (candidateSurface != null)
            {
                groundElevation = candidateSurface.Elevation;
                lastSafePosition = body.position;
                hasSafePosition = true;
            }
            else if (!hasSafePosition)
            {
                lastSafePosition = body.position;
            }
            if (visualRoot != null)
            {
                Vector3 local = visualRoot.localPosition;
                local.y = visualBaseY + VisualHeight;
                visualRoot.localPosition = local;
            }
        }

        private bool CheckGrounded()
        {
            if (body.linearVelocity.y > 0f)
            {
                return false;
            }

            groundFilter.SetLayerMask(groundLayer);
            groundFilter.useTriggers = false;

            if (Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius,
                    groundFilter, groundHits) == 0)
            {
                return false;
            }

            int contactCount = body.GetContacts(groundFilter, groundContacts);
            for (int i = 0; i < contactCount; i++)
            {
                if (groundContacts[i].normal.y >= minimumGroundNormalY)
                {
                    return true;
                }
            }

            return false;
        }

        private void UpdateFacing()
        {
            if (spriteRenderer == null || Mathf.Approximately(moveInput, 0f))
            {
                return;
            }

            bool movingRight = moveInput > 0f;
            spriteRenderer.flipX = movingRight != spriteFacesRight;
        }

        private void OnDisable()
        {
            ClearInput();
            IsGrounded = false;
            VisualHeight = 0f;
        }

        private void OnDrawGizmosSelected()
        {
            if (groundCheck == null)
            {
                return;
            }

            Gizmos.color = IsGrounded ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}
