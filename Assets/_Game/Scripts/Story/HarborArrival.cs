using System.Collections;
using System.Collections.Generic;
using MineDemo.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class HarborArrival : MonoBehaviour
    {
        public Transform ship;
        public Transform boarding;
        public Transform bowStand;
        public Transform shoreEntry;
        public Vector3 mooredPosition;
        public Vector2 sailFrom = new Vector2(26, 0);
        public float zoomFrom = 2.2f;
        public float sailSeconds = 11;
        public Collider2D sea;
        public BoxCollider2D pierArea;
        [Tooltip("Where the companion stands on the bow, from the Player's spot (the ship sails in bow first, to the west).")]
        public Vector2 companionOnBow = new Vector2(.7f, .22f);
        [Tooltip("Where the companion walks on the pier, from the Player (a step behind, on the far side).")]
        public Vector2 companionOnPier = new Vector2(.6f, .3f);
        public Transform Companion { get; set; }

        public bool Playing { get; private set; }
        public bool Played { get; private set; }
        public bool Skipped { get; private set; }
        public float Progress { get; private set; }
        public Vector3 LandingPoint => shoreEntry != null ? shoreEntry.position + Vector3.left * 1.6f : transform.position;

        readonly List<Collider2D> ignoring = new List<Collider2D>();
        Collider2D[] playerColliders;
        float bobPhase;

        void Start()
        {
            if (!Playing && ship != null) ship.position = mooredPosition;
        }

        void Update()
        {
            if (ship != null && !Playing) ship.position = mooredPosition + new Vector3(0, Mathf.Sin((bobPhase += Time.deltaTime) * 1.3f) * .04f, 0);
        }

        void OnTriggerEnter2D(Collider2D other) => Walk(other, true);
        void OnTriggerStay2D(Collider2D other) => Walk(other, true);
        void OnTriggerExit2D(Collider2D other) => Walk(other, false);

        void Walk(Collider2D other, bool onPier)
        {
            if (sea == null || other == null || other.isTrigger || other.attachedRigidbody == null) return;
            if (other.attachedRigidbody.GetComponent<PlayerMovement>() == null) return;
            if (onPier == ignoring.Contains(other)) return;
            Physics2D.IgnoreCollision(other, sea, onPier);
            if (onPier) ignoring.Add(other); else ignoring.Remove(other);
        }

        void SetPassThrough(GameObject player, bool through)
        {
            if (sea == null) return;
            playerColliders ??= player.GetComponentsInChildren<Collider2D>();
            foreach (var c in playerColliders) if (c != null && !c.isTrigger) Physics2D.IgnoreCollision(c, sea, through || ignoring.Contains(c));
        }

        public IEnumerator Play(PlayerInputController player)
        {
            Playing = true; Skipped = false;
            var move = player.GetComponent<PlayerMovement>();
            var body = player.GetComponent<Rigidbody2D>();
            var cameraFollow = FindAnyObjectByType<CameraFollow>();
            var renderers = player.GetComponentsInChildren<SpriteRenderer>();
            var shown = new Dictionary<SpriteRenderer, bool>();
            foreach (var r in renderers) { shown[r] = r.enabled; if (bowStand == null) r.enabled = false; }
            bool inputWas = player.enabled; player.enabled = false;
            if (body != null) body.simulated = false;
            if (move != null) { move.SetMoveInput(Vector2.left); yield return null; move.ClearInput(); }
            Transform followed = cameraFollow != null ? cameraFollow.Target : null;
            if (cameraFollow != null) { cameraFollow.Target = ship; }

            Vector3 from = mooredPosition + (Vector3)sailFrom;
            ship.position = from;
            var cam = cameraFollow != null ? cameraFollow.GetComponent<Camera>() : null;
            float baseSize = cam != null ? cam.orthographicSize : 0;
            var view = new GameObject("Harbor Arrival View").transform;
            Vector3 wide = (shoreEntry.position + mooredPosition) * .5f;
            view.position = wide;
            if (cameraFollow != null) { cameraFollow.Target = view; if (cam != null) cam.orthographicSize = baseSize * zoomFrom; cameraFollow.Snap(); }
            for (float t = 0; t < sailSeconds && !SkipPressed(); t += Time.deltaTime)
            {
                float k = t / sailSeconds; Progress = k * .6f;
                float eased = 1 - Mathf.Pow(1 - k, 2.2f);
                ship.position = Vector3.LerpUnclamped(from, mooredPosition, eased) + new Vector3(0, Mathf.Sin(t * 1.3f) * .06f, 0);
                float zoom = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.3f, .95f, k));
                view.position = Vector3.Lerp(wide, ship.position + Vector3.left * 3f, zoom);
                if (cam != null) cam.orthographicSize = baseSize * Mathf.Lerp(zoomFrom, 1, zoom);
                Place(body, player.transform, bowStand != null ? bowStand.position : boarding.position);
                PlaceCompanion(player.transform, (Vector3)companionOnBow, 0);
                yield return null;
            }
            ship.position = mooredPosition;
            if (cam != null) cam.orthographicSize = baseSize;
            Destroy(view.gameObject);

            if (bowStand != null && !Skipped)
            {
                Vector3 a = bowStand.position, z = boarding.position + Vector3.left * .3f;
                Vector3 c0 = a + (Vector3)companionOnBow, c1 = z + (Vector3)companionOnPier;
                for (float h = 0; h < .45f; h += Time.deltaTime)
                {
                    float u = h / .45f, hop = Mathf.Sin(u * Mathf.PI) * .35f;
                    Place(body, player.transform, Vector3.Lerp(a, z, u) + Vector3.up * hop);
                    float v = Mathf.Clamp01(u * 1.15f - .15f);
                    if (Companion != null) { Companion.position = Vector3.Lerp(c0, c1, v) + Vector3.up * Mathf.Sin(v * Mathf.PI) * .3f; SortCompanion(player.transform); }
                    yield return null;
                }
            }
            Place(body, player.transform, boarding.position + Vector3.left * .3f);
            if (body != null) body.simulated = true;
            foreach (var r in renderers) if (r != null) r.enabled = shown[r];
            if (cameraFollow != null) cameraFollow.Target = followed != null ? followed : player.transform;
            SetPassThrough(player.gameObject, true);
            if (!Skipped)
            {
                yield return new WaitForSeconds(.35f);
                move.SetMoveInput(Vector2.left);
                float goal = LandingPoint.x;
                for (float t = 0; t < 9 && player.transform.position.x > goal && !SkipPressed(); t += Time.deltaTime)
                {
                    Progress = .6f + .4f * Mathf.InverseLerp(boarding.position.x, goal, player.transform.position.x);
                    float dy = shoreEntry.position.y - player.transform.position.y;
                    move.SetMoveInput(new Vector2(-1, Mathf.Clamp(dy * 2, -.5f, .5f)));
                    PlaceCompanion(player.transform, (Vector3)companionOnPier, 3.2f);
                    yield return null;
                }
                move.ClearInput();
            }
            if (Skipped || player.transform.position.x > LandingPoint.x + .2f) Place(body, player.transform, LandingPoint);
            if (Companion != null) { Companion.position = player.transform.position + (Vector3)companionOnPier; Companion.localScale = Vector3.one; SortCompanion(player.transform); }
            SetPassThrough(player.gameObject, false);
            if (cameraFollow != null) cameraFollow.Snap();
            player.enabled = inputWas;
            Progress = 1; Playing = false; Played = true;
        }

        bool SkipPressed()
        {
            var k = Keyboard.current;
            if (k != null && (k.spaceKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)) Skipped = true;
            return Skipped;
        }

        void PlaceCompanion(Transform player, Vector3 offset, float speed)
        {
            if (Companion == null) return;
            Vector3 goal = player.position + offset;
            if (speed <= 0) { Companion.position = goal; Companion.localScale = Vector3.one; }
            else
            {
                Vector3 was = Companion.position;
                Vector3 eased = Vector3.Lerp(was, goal, 1 - Mathf.Exp(-14 * Time.deltaTime));
                Companion.position = Vector3.MoveTowards(eased, goal, speed * Time.deltaTime);
                companionBob = (Companion.position - was).sqrMagnitude > 1e-6f ? companionBob + Time.deltaTime * 10 : 0;
                Companion.localScale = new Vector3(1, 1 + Mathf.Abs(Mathf.Sin(companionBob)) * .04f, 1);
            }
            SortCompanion(player);
        }
        float companionBob;

        void SortCompanion(Transform player)
        {
            SpriteRenderer body = null;
            foreach (var r in player.GetComponentsInChildren<SpriteRenderer>()) if (body == null || r.bounds.size.y > body.bounds.size.y) body = r;
            if (body == null) return;
            int order = body.sortingOrder + (Companion.position.y > player.position.y ? -1 : 1);
            foreach (var r in Companion.GetComponentsInChildren<SpriteRenderer>(true)) { r.sortingLayerID = body.sortingLayerID; r.sortingOrder = order; }
        }

        public void Skip() => Skipped = true;

        static void Place(Rigidbody2D body, Transform t, Vector3 at)
        {
            t.position = at;
            if (body != null) { body.position = at; body.linearVelocity = Vector2.zero; }
        }
    }
}
