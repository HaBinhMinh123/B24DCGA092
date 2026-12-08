using MineDemo.Mining;
using MineDemo.Progression;
using UnityEngine;

namespace MineDemo.Player
{
    [DisallowMultipleComponent, DefaultExecutionOrder(-50)]
    public sealed class HunterEquipmentPose : MonoBehaviour
    {
        public HunterCharacterAnimator driver;
        public Animator animator;
        public SpriteRenderer pose;
        [Tooltip("Codex BowCrouch (Animations/Player/BowCrouch): crouching with the bow in hand. Crouched still: BowCrouchIdle, crouch-walking: BowSneak, getting down / up: BowCrouchDown / BowCrouchUp. Optional; without it the bow kneel (BowKneelShoot) stays.")]
        public Animator crouchAnimator;
        public SpriteRenderer crouchPose;
        [Tooltip("Codex HunterKnife (Animations/Player/HunterKnife): the knife in hand standing, walking and running (KnifeHeld / KnifeWalk / KnifeRun, 8 directions). Optional.")]
        public Animator knifeAnimator;
        public SpriteRenderer knifePose;
        [SerializeField, Min(.1f)] private float transitionSeconds = .6f;
        private PlayerHeldItem held;
        private string playing, settled;
        private float transitionUntil;
        private bool showing;

        public string State => showing ? playing : null;

        private void Start()
        {
            held = GetComponent<PlayerHeldItem>();
            if (pose != null) pose.enabled = false;
            if (animator != null) animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (crouchPose != null) crouchPose.enabled = false;
            if (knifePose != null) knifePose.enabled = false;
            if (knifeAnimator != null) knifeAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (crouchAnimator != null) crouchAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        private void LateUpdate()
        {
            if (driver == null || animator == null || pose == null || driver.visual == null) return;
            var game = GameSession.Instance;
            string state = driver.State ?? "";
            int cut = state.IndexOf('_');
            string kind = cut > 0 ? state.Substring(0, cut) : state;
            string dir = cut > 0 ? state.Substring(cut + 1) : "Down";
            string target = game != null ? Target(game.Inventory, kind, driver.KneelingStill, HasCrouch, HasKnife) : null;
            showing = target != null;
            if (!showing) { settled = null; playing = null; transitionUntil = 0; animator.speed = 1; return; }

            if ((kind == "Walk" || kind == "Run") && playing != null && (playing.Contains("Equip_") || playing.Contains("Stow_"))) transitionUntil = 0;
            if (target == "BowSneak" && playing != null && playing.StartsWith("BowCrouchDown")) transitionUntil = 0;
            string from = settled != null ? settled.Substring(0, settled.IndexOf('_')) : null;
            if (from != null && settled != target + "_" + dir && Time.time >= transitionUntil)
            {
                string weapon = target.StartsWith("Bow") ? "Bow" : target.StartsWith("Knife") ? "Knife" : "Sword";
                bool standing = IsStanding(target) && IsStanding(from) && weapon != "Knife";
                if (standing && target == weapon + "Held" && from != weapon + "Held") Play(weapon + "Equip_" + dir, true);
                else if (standing && target != weapon + "Held" && from == weapon + "Held") Play(weapon + "Stow_" + dir, true);
                else if (target == "SwordKneelIdle" && from != "SwordKneelIdle") Play("SwordKneel_" + dir, true);
                else if (from == "SwordKneelIdle" && target == "SwordHeld") Play("SwordRise_" + dir, true);
                else if (target == "BowCrouchIdle" && !IsCrouch(from)) Play("BowCrouchDown_" + dir, true);
                else if (IsCrouch(from) && !IsCrouch(target) && target.StartsWith("Bow")) Play("BowCrouchUp_" + dir, true);
            }
            if (Time.time >= transitionUntil) Play(target + "_" + dir, false);
            animator.speed = playing != null && playing.StartsWith("BowKneelShoot") ? 0 : 1;
            settled = target + "_" + dir;
            var source = IsCrouch(playing) && crouchPose != null ? crouchPose : IsKnife(playing) && knifePose != null ? knifePose : pose;
            if (source.sprite != null) driver.visual.sprite = source.sprite;
            if (held != null) held.HiddenByAction = true;
        }

        static bool IsStanding(string pose) => pose.EndsWith("Held") || pose.EndsWith("Stowed");
        static bool IsCrouch(string state) => state != null && (state.StartsWith("BowCrouch") || state.StartsWith("BowSneak"));
        static bool IsKnife(string state) => state != null && state.StartsWith("Knife");
        bool HasKnife => knifeAnimator != null && knifePose != null && knifeAnimator.runtimeAnimatorController != null;
        bool HasCrouch => crouchAnimator != null && crouchPose != null && crouchAnimator.runtimeAnimatorController != null;

        private static string Target(CarriedInventory bag, string kind, bool kneelingStill, bool crouchSet, bool knifeSet)
        {
            var hand = bag.HeldTool;
            if (hand == HandTool.Knife && knifeSet && (kind == "Idle" || kind == "Walk" || kind == "Run")) return kind == "Idle" ? "KnifeHeld" : "Knife" + kind;
            string weapon = hand == HandTool.Bow ? "Bow" : hand == HandTool.Sword ? "Sword" : null;
            switch (kind)
            {
                case "Idle":
                    if (weapon != null) return weapon + "Held";
                    if (bag.SlotOf(HandTool.Bow) >= 0) return "BowStowed";
                    if (bag.SlotOf(HandTool.Sword) >= 0) return "SwordStowed";
                    return null;
                case "Dash":
                    return weapon != null ? weapon + "Dash" : null;
                case "Walk":
                case "Run":
                    return weapon != null ? weapon + kind : null;
                case "Sneak":
                    if (weapon == "Bow" && crouchSet) return kneelingStill ? "BowCrouchIdle" : "BowSneak";
                    return kneelingStill && weapon != null ? (weapon == "Bow" ? "BowKneelShoot" : "SwordKneelIdle") : null;
                default:
                    return null;
            }
        }

        private void Play(string state, bool transition)
        {
            var target = IsCrouch(state) && crouchAnimator != null ? crouchAnimator : IsKnife(state) && knifeAnimator != null ? knifeAnimator : animator;
            state = Existing(target, state);
            if (state == playing) return;
            string kindNow = state.Split('_')[0];
            bool keep = playing != null && playing.Split('_')[0] == kindNow && (kindNow.EndsWith("Walk") || kindNow.EndsWith("Run") || kindNow.EndsWith("Sneak"));
            float at = keep ? target.GetCurrentAnimatorStateInfo(0).normalizedTime : 0;
            playing = state;
            target.speed = 1; target.Play(state, 0, at); target.Update(0);
            transitionUntil = transition ? Time.time + transitionSeconds : 0;
        }

        private static string Existing(Animator target, string state)
        {
            if (target == null || target.HasState(0, Animator.StringToHash(state))) return state;
            int cut = state.LastIndexOf('_');
            if (cut < 0) return state;
            string dir = state.Substring(cut + 1);
            string four = dir.EndsWith("Left") ? "Left" : dir.EndsWith("Right") ? "Right" : dir;
            return state.Substring(0, cut + 1) + four;
        }
    }
}
