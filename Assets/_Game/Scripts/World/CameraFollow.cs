using UnityEngine;

namespace MineDemo.World
{
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector2 minimum = new Vector2(-2, -23);
        [SerializeField] private Vector2 maximum = new Vector2(69, 8);
        [SerializeField] private Vector2 offset = new Vector2(0, 1.2f);
        [SerializeField, Min(0.01f)] private float smoothTime = 0.15f;
        private Camera view;
        private Vector3 velocity;

        private void Awake() { view = GetComponent<Camera>(); Snap(); }
        public Transform Target { get => target; set => target = value; }
        public void Snap()
        {
            if (view == null) view = GetComponent<Camera>();
            if (target != null) transform.position = DesiredPosition();
            velocity = Vector3.zero;
        }
        private Vector3 DesiredPosition()
        {
            float halfHeight = view.orthographicSize;
            float halfWidth = halfHeight * view.aspect;
            return new Vector3(
                ClampToView(target.position.x + offset.x, minimum.x, maximum.x, halfWidth),
                ClampToView(target.position.y + offset.y, minimum.y, maximum.y, halfHeight),
                transform.position.z);
        }
        private static float ClampToView(float value, float min, float max, float halfView) =>
            max - min <= halfView * 2 ? (min + max) * .5f : Mathf.Clamp(value, min + halfView, max - halfView);
        private void LateUpdate()
        {
            if (target != null) transform.position = Vector3.SmoothDamp(transform.position, DesiredPosition(), ref velocity, smoothTime);
        }
    }
}
