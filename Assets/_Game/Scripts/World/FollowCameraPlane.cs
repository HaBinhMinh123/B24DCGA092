using UnityEngine;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class FollowCameraPlane : MonoBehaviour
    {
        [SerializeField] private Camera target;

        private void LateUpdate()
        {
            if (target == null) return;
            var p = target.transform.position;
            transform.position = new Vector3(p.x, p.y, 0);
        }
    }
}
