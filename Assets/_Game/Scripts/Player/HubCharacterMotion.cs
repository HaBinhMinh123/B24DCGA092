using UnityEngine;

namespace MineDemo.Player
{
    public sealed class HubCharacterMotion : MonoBehaviour
    {
        public Transform visual;
        public PlayerMovement movement;
        private Vector3 scale;
        private Vector3 origin;
        private Vector3 previous;
        private bool wasGrounded = true;
        private float landing;
        private void Start() { scale = visual.localScale; origin = visual.localPosition; previous = transform.position; }
        private void LateUpdate()
        {
            if (visual == null) return;
            bool walking = ((Vector2)(transform.position - previous)).sqrMagnitude > .00001f;
            previous = transform.position;
            bool grounded = movement == null || movement.IsGrounded;
            if (grounded && !wasGrounded) landing = .14f;
            wasGrounded = grounded;
            landing = Mathf.Max(0, landing - Time.deltaTime);
            float pulse = landing > 0 ? -.07f * landing / .14f : walking && grounded ? .025f * Mathf.Sin(Time.time * 14) : .008f * Mathf.Sin(Time.time * 2);
            visual.localScale = new Vector3(scale.x * (1-pulse*.5f), scale.y*(1+pulse), scale.z);
            if (movement == null) visual.localPosition = origin + Vector3.up * (.015f * Mathf.Sin(Time.time*2));
        }
    }
}
