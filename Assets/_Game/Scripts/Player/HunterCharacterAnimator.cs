using MineDemo.Hunting;
using MineDemo.VFX;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MineDemo.Player
{
    [DisallowMultipleComponent]
    public sealed class HunterCharacterAnimator : MonoBehaviour
    {
        public Animator animator;
        public SpriteRenderer visual;
        public SpriteRenderer shadow;
        public HunterAnimationEvents events;
        [SerializeField, Min(.1f)] private float shootSeconds = .5f;
        [SerializeField, Min(.1f)] private float attackSeconds = .5f;
        [SerializeField, Min(.1f)] private float drawSeconds = .75f;
        [Tooltip("Codex HunterUnarmed Interact_{Dir} (village and home): a quick pick-up after an interaction, when the controller has it.")]
        [SerializeField, Min(.1f)] private float interactSeconds = .4f;
        [Header("Codex Hunter Service carry (CarryBeer_/CarryTray_{Idle,Walk}_{Dir}) while serving in the restaurant")]
        public RuntimeAnimatorController carryBeer;
        public RuntimeAnimatorController carryTray;
        public enum CarryPose { None, Beer, Tray }
        public CarryPose Carry { get; set; }
        private RuntimeAnimatorController hunterController;
        private PlayerMovement movement;
        private HuntingBow bow;
        private HuntCrouch crouch;
        private PlayerHeldItem held;
        private PlayerInteraction interaction;
        private ButcherTiming butcher;
        private Vector3 previousPosition;
        private float lastMotion = -10, actionUntil, drawStarted = -1;
        private Vector2 lastMove = Vector2.down;
        private bool wasDashing;
        [SerializeField, Min(.05f)] private float dashSeconds = .18f;
        private int seenShots, seenSwings;
        private string action, actionDir = "Down";
        private bool repeating;

        public string State { get; private set; }
        public bool KneelingStill => speedNow == 0 && State != null && State.StartsWith("Sneak_");
        private float speedNow = 1;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>(); bow = GetComponent<HuntingBow>(); crouch = GetComponent<HuntCrouch>();
            previousPosition = transform.position;
        }

        private void Start()
        {
            held = GetComponent<PlayerHeldItem>();
            butcher = FindAnyObjectByType<ButcherTiming>();
            if (bow != null) { seenShots = bow.Shots; seenSwings = bow.MeleeSwings; }
            interaction = GetComponent<PlayerInteraction>();
            if (interaction != null) interaction.Interacted += OnInteracted;
        }

        private static string Dir(Vector2 v) => Mathf.Abs(v.x) > Mathf.Abs(v.y) ? (v.x > 0 ? "Right" : "Left") : (v.y > 0 ? "Up" : "Down");

        private void Update()
        {
            if (animator == null || movement == null) return;
            string facing = Dir(movement.FacingDirection);
            if (((Vector2)(transform.position - previousPosition)).sqrMagnitude > .000001f) lastMotion = Time.time;
            previousPosition = transform.position;
            bool moving = movement.MovementInput.sqrMagnitude > .01f && Time.time - lastMotion < .12f;
            if (movement.MovementInput.sqrMagnitude > .01f) lastMove = movement.MovementInput;
            bool dashing = movement.Dashing;
            if (dashing && !wasDashing)
            {
                Vector2 v = movement.PlaneVelocity.sqrMagnitude > .01f ? movement.PlaneVelocity : lastMove;
                string d = Dir8("Dash", v);
                if (animator.HasState(0, Animator.StringToHash("Dash_" + d))) Begin("Dash", d, dashSeconds);
            }
            wasDashing = dashing;

            if (bow != null)
            {
                if (bow.Shots != seenShots) { seenShots = bow.Shots; Begin("Shoot", BowDir("Shoot", bow.LastShotDirection), shootSeconds); }
                if (bow.MeleeSwings != seenSwings) { seenSwings = bow.MeleeSwings; Begin("Attack", Dir(bow.LastMeleeDirection), attackSeconds); }
            }

            string next; float speed = 1; repeating = false;
            var carryController = Carry == CarryPose.Beer ? carryBeer : Carry == CarryPose.Tray ? carryTray : null;
            if (hunterController == null) hunterController = animator.runtimeAnimatorController;
            var wanted = carryController != null ? carryController : hunterController;
            if (animator.runtimeAnimatorController != wanted) { animator.runtimeAnimatorController = wanted; State = null; }
            if (carryController != null)
            {
                next = (Carry == CarryPose.Beer ? "CarryBeer_" : "CarryTray_") + (moving ? "Walk_" : "Idle_") + facing;
                animator.speed = 1; speedNow = 1;
                if (next != State) { State = next; animator.Play(State, 0, 0); }
                if (held != null) held.HiddenByAction = true;
                return;
            }
            bool cutting = butcher != null && butcher.Carcass != null &&
                           (butcher.State == ButcherTiming.PlayState.Cutting || butcher.State == ButcherTiming.PlayState.Timing);
            var plant = HarvestablePlant.Current;
            if (cutting) { next = "Butcher_" + Towards(butcher.Carcass.transform.position, facing); repeating = true; }
            else if (plant != null) { next = "Gather_" + Towards(plant.transform.position, facing); repeating = true; }
            else if (Time.time < actionUntil) next = action + "_" + actionDir;
            else if (bow != null && bow.Charging)
            {
                if (drawStarted < 0) drawStarted = Time.time;
                string clip = Time.time - drawStarted < drawSeconds ? "BowDraw" : "Aim";
                next = clip + "_" + MouseDirection8(clip, facing);
            }
            else if (moving) { string kind = movement.Dashing || movement.Sprinting ? "Run" : crouch != null && crouch.Crouching ? "Sneak" : "Walk"; next = kind + "_" + Dir8(kind, lastMove); }
            else if (crouch != null && crouch.Crouching) { next = "Sneak_" + Dir8("Sneak", lastMove); speed = 0; }
            else next = "Idle_" + Dir8("Idle", lastMove);
            if (bow == null || !bow.Charging) drawStarted = -1;

            animator.speed = speed; speedNow = speed;
            if (next != State)
            {
                string kindNow = next.Split('_')[0];
                bool turn = State != null && (kindNow == "BowDraw" || kindNow == "Aim" || kindNow == "Walk" || kindNow == "Run" || kindNow == "Sneak") && State.Split('_')[0] == kindNow;
                float at = turn ? animator.GetCurrentAnimatorStateInfo(0).normalizedTime : 0;
                State = next; animator.Play(State, 0, turn ? at : 0);
            }
            else if (repeating && animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1) animator.Play(State, 0, 0);
            if (held != null) held.HiddenByAction = State.StartsWith("Shoot") || State.StartsWith("Attack") || State.StartsWith("BowDraw") || State.StartsWith("Aim") ||
                                                    State.StartsWith("Butcher") || State.StartsWith("Gather");
        }

        private void OnInteracted()
        {
            if (animator == null || movement == null || Carry != CarryPose.None) return;
            string facing = Dir(movement.FacingDirection);
            if (animator.HasState(0, Animator.StringToHash("Interact_" + facing))) Begin("Interact", facing, interactSeconds);
        }

        private void OnDestroy() { if (interaction != null) interaction.Interacted -= OnInteracted; }

        private void Begin(string clip, string direction, float seconds) { action = clip; actionDir = direction; actionUntil = Time.time + seconds; }

        private string Towards(Vector3 target, string fallback)
        {
            Vector2 d = target - transform.position;
            return d.sqrMagnitude > .01f ? Dir(d) : fallback;
        }

        private string Dir8(string clip, Vector2 v)
        {
            if (v.sqrMagnitude < .0001f) return Dir(v);
            string d = HunterBow8Display.Directions[HunterBow8Display.DirectionIndex(v)];
            return animator.HasState(0, Animator.StringToHash(clip + "_" + d)) ? d : Dir(v);
        }

        private string BowDir(string clip, Vector2 v)
        {
            string d = Dir8(clip, v);
            if (d != "Up") return d;
            string side = v.x < 0 ? "UpLeft" : "UpRight";
            return animator.HasState(0, Animator.StringToHash(clip + "_" + side)) ? side : d;
        }

        private string MouseDirection8(string clip, string fallback)
        {
            var cam = Camera.main;
            if (cam == null || Mouse.current == null) return fallback;
            Vector2 d = (Vector2)cam.ScreenToWorldPoint(Mouse.current.position.ReadValue()) - ((Vector2)transform.position + Vector2.up * .55f);
            return d.sqrMagnitude > .01f ? BowDir(clip, d) : fallback;
        }

        private string MouseDirection(string fallback)
        {
            var cam = Camera.main;
            if (cam == null || Mouse.current == null) return fallback;
            Vector2 d = (Vector2)cam.ScreenToWorldPoint(Mouse.current.position.ReadValue()) - ((Vector2)transform.position + Vector2.up * .55f);
            return d.sqrMagnitude > .01f ? Dir(d) : fallback;
        }

        private void LateUpdate()
        {
            if (visual == null) return;
            int order = 1000 - Mathf.RoundToInt(transform.position.y * 100);
            visual.sortingOrder = order;
            if (shadow != null) shadow.sortingOrder = order - 1;
        }

        private void OnDisable() { if (held != null) held.HiddenByAction = false; }
    }
}
