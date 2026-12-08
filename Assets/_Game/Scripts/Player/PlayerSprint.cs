using UnityEngine;
using UnityEngine.InputSystem;

namespace MineDemo.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerSprint : MonoBehaviour
    {
        [SerializeField, Min(0)] private float speedBonus = .35f;
        [SerializeField, Min(1)] private float maxBreath = 100;
        [Tooltip("Breath spent per second of running (100 = 6 s of running from full).")]
        [SerializeField, Min(0)] private float drainPerSecond = 16;
        [Tooltip("Breath regained per second while not running (about 8 s from empty).")]
        [SerializeField, Min(0)] private float regenPerSecond = 12;
        [SerializeField, Min(0)] private float regenDelay = .6f;
        [Tooltip("After running dry, running comes back only from this share of the bar.")]
        [SerializeField, Range(0, 1)] private float recoverShare = .25f;
        [Header("Bar under the feet")]
        [SerializeField] private Vector2 barOffset = new Vector2(0, -.22f);
        [SerializeField] private Vector2 barSize = new Vector2(.9f, .09f);

        private PlayerMovement movement;
        private PlayerInputController input;
        private float lastRun = -10, fullSince;
        private Transform bar;
        private SpriteRenderer frame, back, fill;
        private SpriteRenderer body;
        private static Sprite pixel;

        public bool Active { get; private set; }
        public float Breath { get; private set; }
        public float MaxBreath => maxBreath;
        public float Normalized => Breath / maxBreath;
        public float SpeedBonus => speedBonus;
        public bool Running { get; private set; }
        public bool Winded { get; private set; }
        public bool BarShown => bar != null && bar.gameObject.activeSelf && fill != null && fill.color.a > .05f;
        public bool? TestHeld { get; set; }
        public static PlayerSprint Current { get; private set; }

        private bool Held => TestHeld ?? (Keyboard.current != null && Keyboard.current.shiftKey.isPressed);

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>(); input = GetComponent<PlayerInputController>();
            Breath = maxBreath;
        }
        private void OnEnable() => Current = this;
        private void Start()
        {
            Active = FindAnyObjectByType<MineDemo.Hunting.HuntExhaustion>(FindObjectsInactive.Include) == null;
            if (input != null && Active) input.DashEnabled = false;
            if (Active) BuildBar();
        }

        private void Update()
        {
            if (!Active || movement == null) { Stop(); return; }
            bool moving = movement.MovementInput.sqrMagnitude > .01f && (input == null || !input.GameplayBlocked);
            if (Winded && Breath >= maxBreath * recoverShare) Winded = false;
            Running = Held && moving && !Winded && Breath > 0;
            if (Running)
            {
                Breath = Mathf.Max(0, Breath - drainPerSecond * Time.deltaTime); lastRun = Time.time;
                if (Breath <= 0) { Winded = true; Running = false; }
            }
            else if (Time.time - lastRun >= regenDelay) Breath = Mathf.Min(maxBreath, Breath + regenPerSecond * Time.deltaTime);
            movement.Sprinting = Running;
            movement.SetSpeedFactor(this, Running ? 1 + speedBonus : 1);
        }

        private void LateUpdate()
        {
            if (bar == null) return;
            bool full = Breath >= maxBreath;
            if (!full) fullSince = Time.time;
            float alpha = full ? Mathf.Clamp01(1 - (Time.time - fullSince - .4f) / .5f) : 1;
            bar.gameObject.SetActive(alpha > 0);
            if (alpha <= 0) return;
            float p = Mathf.Clamp01(Normalized);
            fill.transform.localScale = new Vector3((barSize.x - .04f) * p, barSize.y - .04f, 1);
            fill.transform.localPosition = new Vector3(-(barSize.x - .04f) * (1 - p) * .5f, 0, 0);
            Color tint = Winded ? new Color(.86f, .36f, .27f) : p < .3f ? new Color(.92f, .7f, .3f) : new Color(.55f, .82f, .45f);
            tint.a = alpha; fill.color = tint;
            frame.color = new Color(.13f, .1f, .07f, alpha * .9f);
            back.color = new Color(.32f, .24f, .17f, alpha * .9f);
            if (body != null)
            {
                frame.sortingLayerID = back.sortingLayerID = fill.sortingLayerID = body.sortingLayerID;
                frame.sortingOrder = body.sortingOrder + 20; back.sortingOrder = body.sortingOrder + 21; fill.sortingOrder = body.sortingOrder + 22;
            }
        }

        private void BuildBar()
        {
            if (pixel == null)
            {
                var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point }; tex.SetPixel(0, 0, Color.white); tex.Apply();
                pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1);
            }
            foreach (var r in GetComponentsInChildren<SpriteRenderer>(true)) if (r.sprite != null && (body == null || r.bounds.size.y > body.bounds.size.y)) body = r;
            bar = new GameObject("Run Breath Bar").transform; bar.SetParent(transform, false); bar.localPosition = barOffset;
            SpriteRenderer Part(string name, Vector2 size)
            {
                var r = new GameObject(name).AddComponent<SpriteRenderer>(); r.sprite = pixel;
                r.transform.SetParent(bar, false); r.transform.localScale = new Vector3(size.x, size.y, 1); return r;
            }
            frame = Part("Frame", barSize + new Vector2(.04f, .04f));
            back = Part("Back", barSize);
            fill = Part("Fill", barSize - new Vector2(.04f, .04f));
            bar.gameObject.SetActive(false);
        }

        private void Stop()
        {
            Running = false;
            if (movement != null) { movement.Sprinting = false; movement.SetSpeedFactor(this, 1); }
        }

        private void OnDisable()
        {
            Stop();
            if (bar != null) bar.gameObject.SetActive(false);
            if (Current == this) Current = null;
        }
    }
}
