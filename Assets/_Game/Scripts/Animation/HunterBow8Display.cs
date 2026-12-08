using UnityEngine;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class HunterBow8Display : MonoBehaviour
    {
        public enum Pose { BowReady, BowDraw, Aim, Shoot }

        public static readonly string[] Directions =
        {
            "Down", "DownLeft", "Left", "UpLeft", "Up", "UpRight", "Right", "DownRight"
        };

        [SerializeField] Animator animator;
        int direction;
        Pose pose;
        bool initialized;

        public Pose CurrentPose => pose;
        public string CurrentDirection => Directions[direction];

        void Awake()
        {
            if (!animator) animator = GetComponent<Animator>();
        }

        void OnEnable()
        {
            if (!Application.isPlaying) return;
            if (!animator) animator = GetComponent<Animator>();
            initialized = false;
            SetReady(Vector2.down);
        }

        public static int DirectionIndex(Vector2 aim)
        {
            if (!Valid(aim)) return 0;
            float angle = Mathf.Atan2(-aim.x, -aim.y) * Mathf.Rad2Deg;
            return Mathf.FloorToInt(Mathf.Repeat(angle + 22.5f, 360) / 45) % Directions.Length;
        }

        static bool Valid(Vector2 aim) =>
            !float.IsNaN(aim.x) && !float.IsNaN(aim.y) &&
            !float.IsInfinity(aim.x) && !float.IsInfinity(aim.y) && aim.sqrMagnitude > .0001f;

        int Facing(Vector2 aim)
        {
            if (!Valid(aim)) return direction;
            float angle = -direction * 45 * Mathf.Deg2Rad;
            var current = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
            if (initialized && Vector2.Dot(current, aim.normalized) >= Mathf.Cos(26.5f * Mathf.Deg2Rad))
                return direction;
            return DirectionIndex(aim);
        }

        public void SetReady(Vector2 aim) => Play(Pose.BowReady, aim, false);
        public void SetAim(Vector2 aim) => Play(Pose.Aim, aim, false);

        public void SetDraw(Vector2 aim, float progress)
        {
            if (float.IsNaN(progress) || float.IsInfinity(progress)) progress = 0;
            Play(Pose.BowDraw, aim, false);
            animator.speed = 0;
            animator.Play(StateName(Pose.BowDraw, direction), 0, Mathf.Clamp01(progress) * .9999f);
        }

        public void PlayShoot(Vector2 shotDirection) => Play(Pose.Shoot, shotDirection, true);

        void Play(Pose next, Vector2 aim, bool restart)
        {
            int nextDirection = restart && Valid(aim) ? DirectionIndex(aim) : Facing(aim);
            bool samePose = initialized && pose == next;
            if (!restart && samePose && direction == nextDirection) return;
            float phase = samePose && next != Pose.Shoot
                ? animator.GetCurrentAnimatorStateInfo(0).normalizedTime : 0;
            direction = nextDirection;
            pose = next;
            initialized = true;
            animator.speed = 1;
            animator.Play(StateName(pose, direction), 0, phase);
        }

        static string StateName(Pose action, int facing) => action + "_" + Directions[facing];

        void OnDisable()
        {
            if (animator) animator.speed = 1;
            initialized = false;
        }
    }
}
