using MineDemo.Progression;
using UnityEngine;

namespace MineDemo.Hunting
{
    public sealed class EnemyBolt : MonoBehaviour
    {
        private Vector2 direction;
        private float speed, remaining, damage;
        private Transform target;
        private Animator animator;
        private SpriteRenderer sprite;
        private bool done;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[8];

        public bool HitPlayer { get; private set; }

        public void Launch(Vector2 dir, float boltSpeed, float range, float boltDamage, Transform player, GameObject visualPrefab)
        {
            direction = dir.sqrMagnitude > .0001f ? dir.normalized : Vector2.right;
            speed = boltSpeed; remaining = range; damage = boltDamage; target = player;
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            if (visualPrefab != null)
            {
                var visual = Instantiate(visualPrefab, transform);
                visual.transform.localPosition = Vector3.zero;
                animator = visual.GetComponentInChildren<Animator>();
                sprite = visual.GetComponentInChildren<SpriteRenderer>();
                if (animator != null) animator.Play("Fly", 0, 0);
            }
        }

        private void Update()
        {
            if (done) return;
            float step = Mathf.Min(remaining, speed * Time.deltaTime);
            Vector2 at = transform.position;
            if (target != null)
            {
                Vector2 body = (Vector2)target.position + Vector2.up * .6f;
                Vector2 closest = at + direction * Mathf.Clamp(Vector2.Dot(body - at, direction), 0, step);
                if ((body - closest).sqrMagnitude < .45f * .45f) { transform.position = closest; Damage(); Stop(); return; }
            }
            int n = Physics2D.CircleCast(at, .1f, direction, new ContactFilter2D { useTriggers = false }, hits, step);
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (c == null || (target != null && c.transform.IsChildOf(target)) || c.GetComponentInParent<HuntableAnimal>() != null) continue;
                transform.position = at + direction * hits[i].distance; Stop(); return;
            }
            transform.position = at + direction * step;
            remaining -= step;
            if (sprite != null) sprite.sortingOrder = 1000 - Mathf.RoundToInt(transform.position.y * 100f) + 50;
            if (remaining <= .001f) Stop();
        }

        private void Damage()
        {
            HitPlayer = true;
            var game = GameSession.EnsureInstance();
            game.Character.SetHealth(game.Character.Health - damage * (1 - GearStats.DamageReduction(game.Inventory)));
        }

        private void Stop()
        {
            done = true;
            if (animator != null) animator.Play("Impact", 0, 0);
            Destroy(gameObject, .55f);
        }
    }
}
