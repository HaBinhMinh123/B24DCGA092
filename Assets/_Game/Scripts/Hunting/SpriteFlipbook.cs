using UnityEngine;

namespace MineDemo.Hunting
{
    [DisallowMultipleComponent, RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteFlipbook : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField, Min(.1f)] private float framesPerSecond = 8;
        private SpriteRenderer spriteRenderer;
        private float offset;

        private void Awake() { spriteRenderer = GetComponent<SpriteRenderer>(); offset = Mathf.Abs(transform.position.x * .37f); }

        private void Update()
        {
            if (frames == null || frames.Length == 0) return;
            spriteRenderer.sprite = frames[(int)((Time.time + offset) * framesPerSecond) % frames.Length];
        }
    }
}
