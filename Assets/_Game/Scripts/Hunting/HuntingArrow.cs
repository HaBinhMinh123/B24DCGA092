using UnityEngine;

namespace MineDemo.Hunting
{
    public sealed class HuntingArrow : MonoBehaviour
    {
        private Vector2 direction;
        private float speed, remaining, damage;
        private Transform owner;
        private bool done;
        private SpriteRenderer sprite;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[8];

        public void Launch(Vector2 dir, float arrowSpeed, float range, float arrowDamage, Transform shooter)
        {
            direction = dir; speed = arrowSpeed; remaining = range; damage = arrowDamage; owner = shooter;
            sprite = GetComponent<SpriteRenderer>();
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }

        private void Update()
        {
            if (done) return;
            float step = Mathf.Min(remaining, speed * Time.deltaTime);
            var filter = new ContactFilter2D { useTriggers = true };
            int n = Physics2D.CircleCast(transform.position, .1f, direction, filter, hits, step);
            float stopAt = step;
            HuntableAnimal target = null;
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (c == null || (owner != null && c.transform.IsChildOf(owner)) || hits[i].distance > stopAt) continue;
                var animal = c.GetComponentInParent<HuntableAnimal>();
                if (animal != null && !animal.IsDead) { target = animal; stopAt = hits[i].distance; }
                else if (animal == null && !c.isTrigger) { target = null; stopAt = hits[i].distance; }
            }
            transform.position += (Vector3)(direction * stopAt);
            remaining -= stopAt;
            if (sprite != null) sprite.sortingOrder = 1000 - Mathf.RoundToInt(transform.position.y * 100f) + 5;
            if (stopAt < step) { if (target != null) target.ReceiveHit(damage, direction, (Vector2)transform.position + direction * .4f); else MineDemo.Audio.GameAudio.Play("Player/ArrowMiss", transform.position); Stop(true); }
            else if (remaining <= .001f) { MineDemo.Audio.GameAudio.Play("Player/ArrowMiss", transform.position, -1, .6f); Stop(false); }
        }

        private void Stop(bool struck)
        {
            done = true;
            if (struck && TryGetComponent<MineDemo.VFX.PixelVfxLifetime>(out var life)) life.Play("ArrowImpact", .5f);
            Destroy(gameObject, .5f);
        }
    }
}
