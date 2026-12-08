using UnityEngine;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class VillagerWalker : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private SpriteRenderer shadow;
        [SerializeField] private Sprite[] walkFrames = System.Array.Empty<Sprite>();
        [SerializeField] private Sprite[] idleFrames = System.Array.Empty<Sprite>();
        [SerializeField] private Vector2[] waypoints = System.Array.Empty<Vector2>();
        [SerializeField, Min(.1f)] private float speed = 1.3f;
        [SerializeField, Min(1)] private float framesPerSecond = 9;
        [SerializeField] private Vector2 pauseRange = new Vector2(1.5f, 4f);
        private int target;
        private float pause, phase;

        public bool IsWalking { get; private set; }

        private void OnEnable()
        {
            phase = Random.value * 10;
            pause = Random.Range(0, pauseRange.y);
        }

        private void Update()
        {
            IsWalking = false;
            if (waypoints.Length > 1)
            {
                if (pause > 0) pause -= Time.deltaTime;
                else
                {
                    Vector2 position = transform.position, goal = waypoints[target];
                    Vector2 next = Vector2.MoveTowards(position, goal, speed * Time.deltaTime);
                    if (Mathf.Abs(next.x - position.x) > .0001f) visual.flipX = next.x < position.x;
                    transform.position = new Vector3(next.x, next.y, transform.position.z);
                    IsWalking = true;
                    if ((next - goal).sqrMagnitude < .0001f)
                    {
                        target = (target + 1) % waypoints.Length;
                        pause = Random.Range(pauseRange.x, pauseRange.y);
                    }
                }
            }
            var frames = IsWalking && walkFrames.Length > 0 ? walkFrames : idleFrames;
            if (frames.Length > 0) visual.sprite = frames[(int)((Time.time + phase) * framesPerSecond) % frames.Length];
            visual.sortingOrder = 1000 - Mathf.RoundToInt(transform.position.y * 100f);
            if (shadow != null) shadow.sortingOrder = visual.sortingOrder - 1;
        }
    }
}
